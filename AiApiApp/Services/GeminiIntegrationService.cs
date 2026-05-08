using System.Text;
using System.Text.Json;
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

    private static string BuildGeneratePrompt(ExtractionRequest request, string html)
    {
        const int MaxHtmlLength = 20_000;
        var trimmedHtml = html.Length > MaxHtmlLength
            ? html[..MaxHtmlLength] + "\n<!-- [HTML TRUNCATED] -->"
            : html;

        return $$"""
            You are a web-scraping expert. Analyse the HTML below and the user's intent,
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
            - If the user intent involves extracting specific data (like news, prices, or list items), you MUST include a 'css_selector' tool in the pipeline.
            - A pipeline consisting ONLY of a 'change_detector' is considered a failure. Use the 'change_detector' as a PRE-CHECK (step 0) followed by a 'css_selector' (step 1).
            - All CSS selectors MUST be valid and MUST NOT be empty strings. If you cannot find a selector for a field, omit that field from the response.

            HTML:
            {{trimmedHtml}}

            Create a full, multi-step pipeline that best fulfills the user intent.
            """;
    }

    private static object GetPipelineSchema()
    {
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
                        type = "object",
                        properties = new
                        {
                            tool = new { type = "string", @enum = new[] { "css_selector", "change_detector" } },
                            parameters = new { type = "object" }
                        },
                        required = new[] { "tool", "parameters" }
                    }
                },
                confidence = new { type = "integer" },
                notes = new { type = "string" }
            },
            required = new[] { "pipeline", "confidence", "notes" }
        };
    }

    private static string BuildRecoveryPrompt(
        ExtractionRequest request,
        ExtractionWorkflow broken,
        ExecutionLog log,
        string html)
    {
        const int MaxHtmlLength = 15_000;
        var trimmedHtml = html.Length > MaxHtmlLength ? html[..MaxHtmlLength] : html;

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
        var prompt = BuildGeneratePrompt(request, html);
        _logger.LogInformation("Requesting new workflow from Gemini for Request {Id}", request.Id);
        
        var pipeline = await _gemini.GenerateStructuredContentAsync<ExtractionPipeline>(prompt, GetPipelineSchema());

        if (pipeline != null)
        {
            var json = JsonSerializer.Serialize(pipeline, new JsonSerializerOptions { WriteIndented = true });
            _logger.LogInformation("Gemini generated pipeline:\n{PipelineJson}", json);
        }
        else
        {
            _logger.LogWarning("Gemini returned null or invalid pipeline for Request {Id}", request.Id);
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
        // Add retry limit logic
        if (failedLog.RetryCount >= 3)
        {
            throw new Exception("Maximum recovery attempts reached for this workflow.");
        }

        var prompt = BuildRecoveryPrompt(request, brokenWorkflow, failedLog, html);
        _logger.LogInformation("Requesting workflow RECOVERY from Gemini for Request {Id}, Version {Version}", request.Id, brokenWorkflow.Version);
        
        var pipeline = await _gemini.GenerateStructuredContentAsync<ExtractionPipeline>(prompt, GetPipelineSchema());

        if (pipeline != null)
        {
            var json = JsonSerializer.Serialize(pipeline, new JsonSerializerOptions { WriteIndented = true });
            _logger.LogInformation("Gemini generated RECOVERY pipeline:\n{PipelineJson}", json);
        }
        else
        {
            _logger.LogWarning("Gemini returned null or invalid recovery pipeline for Request {Id}", request.Id);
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
