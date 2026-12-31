using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace AiApiApp.Services;

public class GeminiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GeminiService> _logger;
    private const string ApiKeyStorageKey = "gemini_api_key";
    // <YOUR_GEMINI_API_KEY>
    private const string Url = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";

    public GeminiService(ILogger<GeminiService> logger)
    {
        _httpClient = new HttpClient();
        _logger = logger;
    }

    private async Task<string?> GetApiKeyAsync()
    {
        return await SecureStorage.Default.GetAsync(ApiKeyStorageKey);
    }

    /// <summary>
    /// Sends a basic text prompt to Gemini and returns the string response.
    /// </summary>
    public async Task<string?> GenerateTextAsync(string prompt)
    {
        var apiKey = await GetApiKeyAsync();
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogError("Gemini API Key is missing. Please set it in Settings.");
            return null;
        }

        _logger.LogInformation("Sending text prompt to Gemini.");
        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            }
        };

        return await SendRequestAsync(requestBody, apiKey);
    }

    /// <summary>
    /// Sends a prompt to Gemini and requests a structured JSON response matching the provided schema.
    /// </summary>
    public async Task<T?> GenerateStructuredContentAsync<T>(string prompt, object jsonSchema)
    {
        var apiKey = await GetApiKeyAsync();
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogError("Gemini API Key is missing. Please set it in Settings.");
            return default;
        }

        _logger.LogInformation("Sending structured content request to Gemini.");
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

        var jsonResponse = await SendRequestAsync(requestBody, apiKey);

        if (string.IsNullOrEmpty(jsonResponse))
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>(jsonResponse, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            });
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error deserializing Gemini response.");
            return default;
        }
    }

    private async Task<string?> SendRequestAsync(object requestBody, string apiKey)
    {
        var jsonContent = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        var requestMessage = new HttpRequestMessage(HttpMethod.Post, Url);
        requestMessage.Headers.Add("X-goog-api-key", apiKey);
        requestMessage.Content = content;

        try
        {
            var response = await _httpClient.SendAsync(requestMessage);
            
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError("Gemini API Error: {StatusCode} - {Error}", response.StatusCode, error);
                return null;
            }

            var responseString = await response.Content.ReadAsStringAsync();
            return ExtractTextFromResponse(responseString);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "HTTP Request to Gemini failed.");
            return null;
        }
    }

    private string? ExtractTextFromResponse(string responseJson)
    {
        try
        {
            using var document = JsonDocument.Parse(responseJson);
            var root = document.RootElement;
            
            if (root.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0)
            {
                var text = candidates[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();

                return text;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse Gemini response JSON.");
        }

        return null;
    }
}
