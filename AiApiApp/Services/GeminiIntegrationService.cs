using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AiApiApp.Models;
using Microsoft.Extensions.Logging;

namespace AiApiApp.Services;

/// <summary>
/// Higher-level Gemini contract used by ExtractionService.
/// Focuses on domain operations (generate/recover workflows) using a tool-based pipeline.
/// </summary>
public interface IGeminiIntegrationService
{
    /// <summary>
    /// Asks Gemini to analyse the website HTML and the user's description,
    /// then returns a new ExtractionWorkflow containing a tool-based pipeline.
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
/// Wraps the low-level <see cref="GeminiService"/> and turns its structured
/// responses into typed <see cref="ExtractionWorkflow"/> domain objects.
/// </summary>
public class GeminiIntegrationService(
    GeminiService geminiService,
    ILogger<GeminiIntegrationService> logger) : IGeminiIntegrationService
{
    private readonly GeminiService _gemini = geminiService;
    private readonly ILogger<GeminiIntegrationService> _logger = logger;

    // ─── Prompt Templates ────────────────────────────────────────────────────

    private static string CleanHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return html;

        var cleaned = html;

        // Remove elements that don't contain extractable data
        cleaned = Regex.Replace(cleaned, @"<(script|style|svg|noscript|header|footer|iframe|canvas|video|audio|template)[^>]*?>.*?</\1>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        
        // Remove comments
        cleaned = Regex.Replace(cleaned, @"<!--.*?-->", "", RegexOptions.Singleline);
        
        // Remove standalone tags that add no value
        cleaned = Regex.Replace(cleaned, @"<(meta|link|base)[^>]*?/?>", "", RegexOptions.IgnoreCase);

        // Remove SVG inner tags that might be left behind
        cleaned = Regex.Replace(cleaned, @"</?(path|g|defs|symbol|use)[^>]*>", "", RegexOptions.IgnoreCase);

        // Remove inline style attributes
        cleaned = Regex.Replace(cleaned, @"\sstyle\s*=\s*(""[^""]*""|'[^']*')", "", RegexOptions.IgnoreCase);

        // Remove inline event handlers (e.g., onclick, onhover)
        cleaned = Regex.Replace(cleaned, @"\son[a-z]+\s*=\s*(""[^""]*""|'[^']*')", "", RegexOptions.IgnoreCase);

        // Remove base64 data URIs (e.g., huge inline images)
        cleaned = Regex.Replace(cleaned, @"\s[a-z\-]+\s*=\s*(""data:[^""]*""|'data:[^']*')", "", RegexOptions.IgnoreCase);

        // Remove aria and role attributes to reduce token count
        cleaned = Regex.Replace(cleaned, @"\s(aria-[a-z\-]+|role)\s*=\s*(""[^""]*""|'[^']*')", "", RegexOptions.IgnoreCase);

        // Collapse whitespace
        cleaned = Regex.Replace(cleaned, @"\s+", " ");
        
        return cleaned.Trim();
    }

    private static string BuildGeneratePrompt(ExtractionRequest request, string html, ILogger logger)
    {
        const int MaxHtmlLength = 50_000;
        var cleanedHtml = CleanHtml(html);
        var trimmedHtml = cleanedHtml.Length > MaxHtmlLength
            ? cleanedHtml[..MaxHtmlLength] + "\n[HTML TRUNCATED...]"
            : cleanedHtml;

        logger.LogInformation("HTML sent to Gemini ({Length} chars after cleaning):\n{Html}", trimmedHtml.Length, trimmedHtml);

        return $$"""
            You are a web-scraping expert. Analyse the simplified HTML provided below and the user's intent,
            then produce an extraction pipeline using the available tools.

            USER INTENT: {{request.Description}}
            WEBSITE URL: {{request.WebsiteUrl}}

            AVAILABLE TOOLS:
            1. 'change_detector': Use this to check if the content has changed before performing expensive extraction.
               Parameters: { "mode": "hash"|"content", "scope_selector": "CSS selector" }
            2. 'css_selector': Use this to extract repeating structured data.
               Parameters: { 
                 "container": "VALID non-empty CSS selector for repeating item", 
                 "fields": { 
                   "field_name": { "selector": "VALID non-empty CSS selector", "attribute": "attr_name"|null } 
                 } 
               }

            PIPELINE RULES:
            - Note: Provide a natural language explanation or direct response to the user's request.
            - CanProcess: A boolean confirming if you successfully translated the request into a valid pipeline. If the request is outside app capabilities or requires clarification, set CanProcess to false, and put the reasoning/question in the Note.
            - If the user intent involves extracting specific data (like news, prices, or list items), you MUST include a 'css_selector' tool in the pipeline.
            - METADATA FILTERING HEURISTICS: Use 'css_selector' prior to 'change_detector' whenever possible. This ensures dynamic metadata (e.g., "Page last updated at...") doesn't trigger false positive change alerts. The change detector can evaluate the result of the previous tool.
            - A pipeline consisting ONLY of a 'change_detector' is considered a failure. Use the 'change_detector' combined with a 'css_selector'.
            - All CSS selectors MUST be valid and MUST NOT be empty strings. If you cannot find a selector for a field, omit that field from the response.
            - CSS SELECTOR ENGINE LIMITATIONS: The engine supports basic selectors and ONLY the following pseudo-classes: :first-child, :last-child, :only-child, :empty. 
            - DO NOT USE: :first-of-type, :nth-child, :nth-of-type, or other complex pseudo-classes.

            FEW-SHOT PATTERNS:
            Pattern 1 (List Item Selection):
            [ { "tool": "css_selector", "parameters": { "container": ".news-item", "fields": { "title": { "selector": "h2", "attribute": null }, "link": { "selector": "a", "attribute": "href" } } } } ]
            
            Pattern 2 (Extractor -> Detector):
            [ { "tool": "css_selector", "parameters": { "container": ".price-list li", "fields": { "price": { "selector": ".amount", "attribute": null } } } }, { "tool": "change_detector", "parameters": { "mode": "hash", "scope_selector": "body" } } ]

            HTML:
            {{trimmedHtml}}

            Create a full, multi-step pipeline that best fulfills the user intent.
            """;
    }

    private static object GetPipelineSchema()
    {
        var fieldSchema = new
        {
            type = "object",
            properties = new
            {
                selector = new { type = "string", description = "CSS selector relative to container" },
                attribute = new { type = "string", description = "HTML attribute name (e.g. 'href'). Use null for inner text.", nullable = true }
            },
            required = new[] { "selector" }
        };

        return new
        {
            type = "object",
            properties = new
            {
                pipeline = new
                {
                    type = "array",
                    items = new
                    {
                        anyOf = new object[]
                        {
                            new {
                                type = "object",
                                properties = new {
                                    tool = new { type = "string", @enum = new[] { "css_selector" } },
                                    parameters = new {
                                        type = "object",
                                        properties = new {
                                            container = new { type = "string", description = "CSS selector for repeating item" },
                                            fields = new {
                                                type = "object",
                                                properties = new {
                                                    title = fieldSchema,
                                                    link = fieldSchema,
                                                    description = fieldSchema,
                                                    content = fieldSchema,
                                                    image = fieldSchema
                                                },
                                                required = new[] { "title" } // Force at least title
                                            }
                                        },
                                        required = new[] { "container", "fields" }
                                    }
                                },
                                required = new[] { "tool", "parameters" }
                            },
                            new {
                                type = "object",
                                properties = new {
                                    tool = new { type = "string", @enum = new[] { "change_detector" } },
                                    parameters = new {
                                        type = "object",
                                        properties = new {
                                            mode = new { type = "string", @enum = new[] { "hash", "content" } },
                                            scope_selector = new { type = "string", description = "CSS selector for area to monitor" }
                                        },
                                        required = new[] { "mode", "scope_selector" }
                                    }
                                },
                                required = new[] { "tool", "parameters" }
                            }
                        }
                    }
                },
                confidence = new { type = "integer" },
                note = new { type = "string" },
                canProcess = new { type = "boolean" }
            },
            required = new[] { "pipeline", "confidence", "note", "canProcess" }
        };
    }

    private static string BuildRecoveryPrompt(
        ExtractionRequest request,
        ExtractionWorkflow broken,
        ExecutionLog log,
        string html,
        ILogger logger)
    {
        const int MaxHtmlLength = 40_000;
        var cleanedHtml = CleanHtml(html);
        var trimmedHtml = cleanedHtml.Length > MaxHtmlLength ? cleanedHtml[..MaxHtmlLength] : cleanedHtml;

        logger.LogInformation("Recovery HTML sent to Gemini ({Length} chars after cleaning):\n{Html}", trimmedHtml.Length, trimmedHtml);

        var errorContext = log.FailedTool != null 
            ? $"Tool '{log.FailedTool}' failed at step {log.FailedStepIndex}. ERROR: {log.ErrorMessage}"
            : $"ERROR: {log.ErrorMessage}";

        return $$"""
            The following extraction pipeline FAILED. Fix it.

            USER INTENT: {{request.Description}}
            WEBSITE URL:  {{request.WebsiteUrl}}
            BROKEN PIPELINE: {{broken.ExtractionRules}}
            FAILURE CONTEXT: {{errorContext}}

            CURRENT HTML:
            {{trimmedHtml}}

            Respond with a corrected pipeline using the same schema.
            """;
    }

    // ─── Interface Implementations ───────────────────────────────────────────

    /// <inheritdoc/>
    public async Task<ExtractionWorkflow> GenerateWorkflowAsync(
        ExtractionRequest request,
        string html,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            _logger.LogWarning("GenerateWorkflowAsync called with empty HTML for Request {Id}", request.Id);
        }

        var prompt = BuildGeneratePrompt(request, html, _logger);
        _logger.LogInformation("Requesting new workflow from Gemini for Request {Id}", request.Id);
        
        var pipeline = await _gemini.GenerateStructuredContentAsync<ExtractionPipeline>(prompt, GetPipelineSchema());

        if (pipeline != null)
        {
            var json = JsonSerializer.Serialize(pipeline, new JsonSerializerOptions { WriteIndented = true });
            _logger.LogInformation("Gemini generated pipeline:\n{PipelineJson}", json);

            if (!pipeline.CanProcess)
            {
                _logger.LogWarning("Gemini reported CanProcess = false. Note: {Note}", pipeline.Note);
                throw new Exception($"AI could not process the request: {pipeline.Note}");
            }

            // Validation: Ensure at least one css_selector exists AND it has fields
            var cssTools = pipeline.Pipeline.Where(t => t.Tool == "css_selector").ToList();
            if (cssTools.Count == 0)
            {
                throw new Exception("Server-side validation failed: The AI generated a pipeline without a grounding 'css_selector'.");
            }

            foreach (var tool in cssTools)
            {
                // Basic check to see if fields is empty in the raw JSON
                if (tool.Parameters.ValueKind == JsonValueKind.Object && 
                    tool.Parameters.TryGetProperty("fields", out var fields) && 
                    fields.ValueKind == JsonValueKind.Object && 
                    fields.EnumerateObject().Count() == 0)
                {
                    throw new Exception("Server-side validation failed: The AI generated a 'css_selector' tool but provided no fields to extract.");
                }
            }
        }
        else
        {
            _logger.LogWarning("Gemini returned null or invalid pipeline for Request {Id}", request.Id);
            throw new Exception("Failed to generate a valid extraction pipeline from AI.");
        }

        return CreateWorkflowFromPipeline(request.Id, pipeline, version: 1);
    }

    /// <inheritdoc/>
    public async Task<ExtractionWorkflow> RecoverWorkflowAsync(
        ExtractionRequest request,
        ExtractionWorkflow brokenWorkflow,
        ExecutionLog failedLog,
        string html,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            _logger.LogWarning("RecoverWorkflowAsync called with empty HTML for Request {Id}", request.Id);
        }

        // Add retry limit logic
        if (failedLog.RetryCount >= 3)
        {
            throw new Exception("Maximum recovery attempts reached for this workflow.");
        }

        var prompt = BuildRecoveryPrompt(request, brokenWorkflow, failedLog, html, _logger);
        _logger.LogInformation("Requesting workflow RECOVERY from Gemini for Request {Id}, Version {Version}", request.Id, brokenWorkflow.Version);

        var pipeline = await _gemini.GenerateStructuredContentAsync<ExtractionPipeline>(prompt, GetPipelineSchema());

        if (pipeline == null)
        {
            _logger.LogWarning("Gemini returned null recovery pipeline for Request {Id}", request.Id);
            throw new Exception("Failed to generate a valid recovery pipeline from AI.");
        }

        var json = JsonSerializer.Serialize(pipeline, new JsonSerializerOptions { WriteIndented = true });
        _logger.LogInformation("Gemini generated RECOVERY pipeline:\n{PipelineJson}", json);

        if (!pipeline.CanProcess)
        {
            _logger.LogWarning("Gemini reported CanProcess = false in recovery. Note: {Note}", pipeline.Note);
            throw new Exception($"AI could not recover the workflow: {pipeline.Note}");
        }

        // Validation: Ensure at least one css_selector exists AND it has fields
        var cssTools = pipeline.Pipeline.Where(t => t.Tool == "css_selector").ToList();
        if (cssTools.Count == 0)
        {
            throw new Exception("Server-side validation failed: The AI generated a recovery pipeline without a grounding 'css_selector'.");
        }

        foreach (var tool in cssTools)
        {
            if (tool.Parameters.ValueKind == JsonValueKind.Object &&
                tool.Parameters.TryGetProperty("fields", out var fields) &&
                fields.ValueKind == JsonValueKind.Object &&
                fields.EnumerateObject().Count() == 0)
            {
                throw new Exception("Server-side validation failed: The AI generated a recovery 'css_selector' tool but provided no fields to extract.");
            }
        }

        return CreateWorkflowFromPipeline(request.Id, pipeline, version: brokenWorkflow.Version + 1);
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static ExtractionWorkflow CreateWorkflowFromPipeline(int requestId, ExtractionPipeline? pipeline, int version)
    {
        string rulesJson = pipeline != null ? JsonSerializer.Serialize(pipeline) : "{}";
        int confidence = pipeline?.Confidence ?? 0;

        return new ExtractionWorkflow
        {
            RequestId = requestId,
            ExtractionRules = rulesJson,
            AiResponse = rulesJson, // Store the JSON as the AI response too
            Version = version,
            ConfidenceScore = confidence,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }
}
