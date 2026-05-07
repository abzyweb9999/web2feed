using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiApiApp.Services;

public class GeminiService
{
    private readonly HttpClient _httpClient;
    private const string ApiKey = "<YOUR_GEMINI_API_KEY>"; // Keep from original for now
    private const string Url = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";

    public GeminiService()
    {
        _httpClient = new HttpClient();
    }

    /// <summary>
    /// Sends a basic text prompt to Gemini and returns the string response.
    /// </summary>
    public async Task<string?> GenerateTextAsync(string prompt)
    {
        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            }
        };

        return await SendRequestAsync(requestBody);
    }

    /// <summary>
    /// Sends a prompt to Gemini and requests a structured JSON response matching the provided schema.
    /// </summary>
    public async Task<T?> GenerateStructuredContentAsync<T>(string prompt, object jsonSchema)
    {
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

        var jsonResponse = await SendRequestAsync(requestBody);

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
            Console.WriteLine($"Error deserializing response: {ex.Message}");
            return default;
        }
    }

    private async Task<string?> SendRequestAsync(object requestBody)
    {
        var jsonContent = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        var requestMessage = new HttpRequestMessage(HttpMethod.Post, Url);
        requestMessage.Headers.Add("X-goog-api-key", ApiKey);
        requestMessage.Content = content;

        try
        {
            var response = await _httpClient.SendAsync(requestMessage);
            
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Error from Gemini API: {response.StatusCode} - {error}");
                return null;
            }

            var responseString = await response.Content.ReadAsStringAsync();
            return ExtractTextFromResponse(responseString);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"HTTP Request failed: {ex.Message}");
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
            Console.WriteLine($"Failed to parse Gemini response: {ex.Message}");
        }

        return null;
    }
}
