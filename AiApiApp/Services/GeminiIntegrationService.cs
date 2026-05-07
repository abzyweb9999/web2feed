using System.Text;
using System.Text.Json;
using AiApiApp.Models;

namespace AiApiApp.Services;

/// <summary>
/// Higher-level Gemini contract used by ExtractionService.
/// Focuses on domain operations (generate/recover workflows) rather than raw HTTP.
/// The low-level GeminiService handles the actual API transport.
/// </summary>
public interface IGeminiIntegrationService
{
    /// <summary>
    /// Asks Gemini to analyse the website HTML and the user's description,
    /// then returns a new ExtractionWorkflow containing CSS-selector rules.
    /// </summary>
    Task<ExtractionWorkflow> GenerateWorkflowAsync(
        ExtractionRequest request,
        string html,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Given a failed workflow and its error context, asks Gemini to produce
    /// a corrected ExtractionWorkflow (error-recovery / self-healing).
    /// </summary>
    Task<ExtractionWorkflow> RecoverWorkflowAsync(
        ExtractionRequest request,
        ExtractionWorkflow brokenWorkflow,
        ExecutionLog failedLog,
        string html,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Wraps the low-level <see cref="GeminiService"/> and turns its raw text/JSON
/// responses into typed <see cref="ExtractionWorkflow"/> domain objects.
/// Phase 2 will expand the prompt templates and parsing logic here.
/// </summary>
public class GeminiIntegrationService(GeminiService geminiService) : IGeminiIntegrationService
{
    private readonly GeminiService _gemini = geminiService;

    // ─── Prompt Templates ────────────────────────────────────────────────────

    private static string BuildGeneratePrompt(ExtractionRequest request, string html)
    {
        // Trim HTML to avoid exceeding context limits
        const int MaxHtmlLength = 20_000;
        var trimmedHtml = html.Length > MaxHtmlLength
            ? html[..MaxHtmlLength] + "\n<!-- [HTML TRUNCATED] -->"
            : html;

        return $$"""
            You are a web-scraping expert. Analyse the HTML below and the user's intent,
            then produce extraction rules as a JSON object.

            USER INTENT: {{request.Description}}
            WEBSITE URL: {{request.WebsiteUrl}}

            HTML:
            {{trimmedHtml}}

            Respond ONLY with a valid JSON object in this exact format:
            {
              "extraction_rules": [
                {
                  "type": "css_selector",
                  "container": "<CSS selector for the repeating item>",
                  "fields": {
                    "title": "<CSS selector for the title within the container>",
                    "description": "<CSS selector for description>",
                    "link": "<CSS selector or attribute for URL>",
                    "date": "<CSS selector for date, if present>",
                    "image": "<CSS selector for image src, if present>"
                  }
                }
              ],
              "confidence": <integer 0-100>,
              "notes": "<any caveats about the rules>"
            }
            """;
    }

    private static string BuildRecoveryPrompt(
        ExtractionRequest request,
        ExtractionWorkflow broken,
        ExecutionLog log,
        string html)
    {
        const int MaxHtmlLength = 15_000;
        var trimmedHtml = html.Length > MaxHtmlLength ? html[..MaxHtmlLength] : html;

        return $$"""
            The following extraction rules FAILED. Fix them.

            USER INTENT: {{request.Description}}
            WEBSITE URL:  {{request.WebsiteUrl}}
            BROKEN RULES: {{broken.ExtractionRules}}
            ERROR:        {{log.ErrorMessage}}

            CURRENT HTML:
            {{trimmedHtml}}

            Respond ONLY with a corrected JSON object in the same format as before.
            """;
    }

    // ─── Interface Implementations ───────────────────────────────────────────

    /// <inheritdoc/>
    public async Task<ExtractionWorkflow> GenerateWorkflowAsync(
        ExtractionRequest request,
        string html,
        CancellationToken cancellationToken = default)
    {
        var prompt = BuildGeneratePrompt(request, html);
        var responseJson = await _gemini.GenerateTextAsync(prompt);

        return ParseWorkflowResponse(request.Id, responseJson, version: 1);
    }

    /// <inheritdoc/>
    public async Task<ExtractionWorkflow> RecoverWorkflowAsync(
        ExtractionRequest request,
        ExtractionWorkflow brokenWorkflow,
        ExecutionLog failedLog,
        string html,
        CancellationToken cancellationToken = default)
    {
        var prompt = BuildRecoveryPrompt(request, brokenWorkflow, failedLog, html);
        var responseJson = await _gemini.GenerateTextAsync(prompt);

        return ParseWorkflowResponse(request.Id, responseJson, version: brokenWorkflow.Version + 1);
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static ExtractionWorkflow ParseWorkflowResponse(int requestId, string? responseJson, int version)
    {
        int confidence = 70;
        string rulesJson = "{}";

        if (!string.IsNullOrWhiteSpace(responseJson))
        {
            try
            {
                // Gemini sometimes wraps the JSON in markdown fences — strip them
                var cleaned = responseJson
                    .Replace("```json", "").Replace("```", "").Trim();

                using var doc = JsonDocument.Parse(cleaned);
                var root = doc.RootElement;

                if (root.TryGetProperty("confidence", out var conf))
                    confidence = conf.GetInt32();

                rulesJson = cleaned;
            }
            catch
            {
                // Parsing failed — store raw response as-is; ExtractionService will retry
            }
        }

        return new ExtractionWorkflow
        {
            RequestId = requestId,
            ExtractionRules = rulesJson,
            AiResponse = responseJson,
            Version = version,
            ConfidenceScore = confidence,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }
}
