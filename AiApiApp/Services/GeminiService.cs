using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace AiApiApp.Services;

/// <summary>
/// Exception thrown by <see cref="GeminiService"/> with user-understandable error messages
/// (never containing API keys).
/// </summary>
public class GeminiApiException : Exception
{
    public int? StatusCode { get; }
    public bool IsRetryable { get; }

    public GeminiApiException(string message, int? statusCode = null, bool isRetryable = false, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        IsRetryable = isRetryable;
    }
}

public class GeminiService
{
    public const string ApiKeyStorageKey = "gemini_api_key";
    public const string ModelPreferenceKey = "gemini_model_name";
    public const string DefaultModel = "gemini-3.5-flash-lite";

    private static readonly Regex ValidModelPattern = new("^[a-zA-Z0-9._-]+$", RegexOptions.Compiled);
    private static readonly JsonSerializerOptions DeserializeOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GeminiService> _logger;

    public GeminiService(IHttpClientFactory httpClientFactory, ILogger<GeminiService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public static string NormalizeModelName(string? modelName)
    {
        var trimmed = modelName?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || !ValidModelPattern.IsMatch(trimmed))
            return DefaultModel;

        return trimmed;
    }

    public static string BuildEndpointUrl(string? modelName = null)
    {
        var model = NormalizeModelName(modelName);
        return $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
    }

    private string GetConfiguredModel()
    {
        try
        {
            var saved = Preferences.Default.Get(ModelPreferenceKey, DefaultModel);
            return NormalizeModelName(saved);
        }
        catch
        {
            return DefaultModel;
        }
    }

    private async Task<string> GetApiKeyOrThrowAsync()
    {
        string? apiKey;
        try
        {
            apiKey = await SecureStorage.Default.GetAsync(ApiKeyStorageKey);
        }
        catch (Exception ex)
        {
            _logger.LogError("Could not read Gemini API key from SecureStorage ({ExceptionType}).", ex.GetType().Name);
            throw new GeminiApiException(
                "Gemini API key could not be read from device SecureStorage. Please re-enter it in Settings.");
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning("Gemini API key is missing. Please set it in Settings.");
            throw new GeminiApiException(
                "Gemini API key is missing. Please enter your own API key in Settings.");
        }

        return apiKey.Trim();
    }

    /// <summary>
    /// Sends a basic text prompt to Gemini and returns the string response.
    /// </summary>
    public async Task<string?> GenerateTextAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var apiKey = await GetApiKeyOrThrowAsync();
        var model = GetConfiguredModel();

        _logger.LogInformation("Sending text prompt to Gemini model {Model}.", model);
        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            }
        };

        return await SendRequestAsync(requestBody, apiKey, model, cancellationToken);
    }

    /// <summary>
    /// Sends a prompt to Gemini and requests a structured JSON response matching the provided schema.
    /// </summary>
    public async Task<T?> GenerateStructuredContentAsync<T>(
        string prompt,
        object jsonSchema,
        CancellationToken cancellationToken = default)
    {
        var apiKey = await GetApiKeyOrThrowAsync();
        var model = GetConfiguredModel();

        _logger.LogInformation("Sending structured content request to Gemini model {Model}.", model);
        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            generationConfig = new
            {
                response_mime_type = "application/json",
                response_schema = jsonSchema
            }
        };

        var jsonResponse = await SendRequestAsync(requestBody, apiKey, model, cancellationToken);

        if (string.IsNullOrWhiteSpace(jsonResponse))
            throw new GeminiApiException("Gemini returned an empty response.");

        try
        {
            return JsonSerializer.Deserialize<T>(jsonResponse, DeserializeOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error deserializing Gemini structured JSON response.");
            throw new GeminiApiException("Gemini returned invalid JSON that could not be parsed.", innerException: ex);
        }
    }

    private async Task<string> SendRequestAsync(
        object requestBody,
        string apiKey,
        string model,
        CancellationToken cancellationToken)
    {
        var endpointUrl = BuildEndpointUrl(model);
        var jsonContent = JsonSerializer.Serialize(requestBody);

        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, endpointUrl)
        {
            Content = new StringContent(jsonContent, Encoding.UTF8, "application/json")
        };
        requestMessage.Headers.Add("X-goog-api-key", apiKey);

        var httpClient = _httpClientFactory.CreateClient("gemini");

        try
        {
            using var response = await httpClient.SendAsync(requestMessage, cancellationToken);
            var responseString = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                var safeSummary = ExtractSafeApiErrorMessage(responseString);
                _logger.LogError("Gemini API error {StatusCode} for model {Model}: {Summary}", statusCode, model, safeSummary);

                throw response.StatusCode switch
                {
                    HttpStatusCode.BadRequest => new GeminiApiException(
                        $"Gemini rejected the request (HTTP 400). Check model name '{model}' and API key format. {safeSummary}".Trim(),
                        statusCode,
                        isRetryable: false),
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => new GeminiApiException(
                        $"Gemini access denied (HTTP {statusCode}). Check that your API key is valid and (in EEA/CH/UK) that Cloud Billing / Paid tier is enabled.",
                        statusCode,
                        isRetryable: false),
                    HttpStatusCode.TooManyRequests => new GeminiApiException(
                        "Gemini rate limit or quota exceeded (HTTP 429). Please wait and try again later.",
                        statusCode,
                        isRetryable: true),
                    _ when statusCode >= 500 => new GeminiApiException(
                        $"Gemini service is temporarily unavailable (HTTP {statusCode}). Please try again later.",
                        statusCode,
                        isRetryable: true),
                    _ => new GeminiApiException(
                        $"Gemini API request failed (HTTP {statusCode}). {safeSummary}".Trim(),
                        statusCode,
                        isRetryable: false)
                };
            }

            return ExtractTextFromResponse(responseString);
        }
        catch (GeminiApiException)
        {
            throw;
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Gemini request timed out.");
            throw new GeminiApiException("Gemini request timed out. Please try again.", isRetryable: true, innerException: ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Network error while calling Gemini API.");
            throw new GeminiApiException($"Network error contacting Gemini API: {ex.Message}", isRetryable: true, innerException: ex);
        }
    }

    /// <summary>
    /// Extracts the first non-thinking text part from a Gemini generateContent JSON response
    /// and verifies finishReason / promptFeedback.
    /// </summary>
    public static string ExtractTextFromResponse(string responseJson)
    {
        if (string.IsNullOrWhiteSpace(responseJson))
            throw new GeminiApiException("Gemini returned an empty response body.");

        try
        {
            using var document = JsonDocument.Parse(responseJson);
            var root = document.RootElement;

            if (!root.TryGetProperty("candidates", out var candidates) || candidates.ValueKind != JsonValueKind.Array || candidates.GetArrayLength() == 0)
            {
                if (root.TryGetProperty("promptFeedback", out var feedback) &&
                    feedback.TryGetProperty("blockReason", out var blockReason) &&
                    !string.IsNullOrWhiteSpace(blockReason.GetString()))
                {
                    throw new GeminiApiException($"Gemini blocked the prompt ({blockReason.GetString()}).");
                }

                throw new GeminiApiException("Gemini returned no candidate response.");
            }

            var firstCandidate = candidates[0];
            if (firstCandidate.TryGetProperty("finishReason", out var finishReasonProp))
            {
                var finishReason = finishReasonProp.GetString();
                if (!string.IsNullOrWhiteSpace(finishReason) &&
                    !string.Equals(finishReason, "STOP", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(finishReason, "MAX_TOKENS", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new GeminiApiException("Gemini response was truncated (MAX_TOKENS). Try narrowing the request.");
                    }

                    throw new GeminiApiException($"Gemini could not complete the response (finishReason: {finishReason}).");
                }
            }

            if (firstCandidate.TryGetProperty("content", out var content) &&
                content.TryGetProperty("parts", out var parts) &&
                parts.ValueKind == JsonValueKind.Array)
            {
                foreach (var part in parts.EnumerateArray())
                {
                    // Skip internal thinking parts emitted by thinking-capable Gemini models
                    if (part.TryGetProperty("thought", out var thoughtProp) &&
                        thoughtProp.ValueKind == JsonValueKind.True)
                    {
                        continue;
                    }

                    if (part.TryGetProperty("text", out var textProp) &&
                        textProp.ValueKind == JsonValueKind.String)
                    {
                        var text = textProp.GetString();
                        if (!string.IsNullOrWhiteSpace(text))
                            return text;
                    }
                }
            }

            throw new GeminiApiException("Gemini response contained no usable text content.");
        }
        catch (GeminiApiException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            throw new GeminiApiException("Failed to parse Gemini API response JSON.", innerException: ex);
        }
    }

    private static string ExtractSafeApiErrorMessage(string errorBody)
    {
        if (string.IsNullOrWhiteSpace(errorBody)) return string.Empty;

        try
        {
            using var doc = JsonDocument.Parse(errorBody);
            if (doc.RootElement.TryGetProperty("error", out var errorObj) &&
                errorObj.TryGetProperty("message", out var msgProp) &&
                msgProp.ValueKind == JsonValueKind.String)
            {
                var msg = msgProp.GetString() ?? string.Empty;
                // Redact any accidental key-like substring before surfacing or logging
                msg = Regex.Replace(msg, @"AIza[0-9A-Za-z_-]{20,}", "[REDACTED]");
                return msg.Length > 200 ? msg[..200] + "..." : msg;
            }
        }
        catch
        {
            // Non-JSON error body
        }

        return string.Empty;
    }
}
