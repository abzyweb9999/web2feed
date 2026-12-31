using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AiApiApp.Models;
using HtmlAgilityPack;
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

    /// <summary>
    /// Cleans HTML using HtmlAgilityPack by removing scripts, styles, comments,
    /// and noisy attributes while keeping header/footer content.
    /// </summary>
    string CleanHtml(string html);

    /// <summary>
    /// Extracts readable, entity-decoded plain text with preserved block line breaks
    /// for reliable Change Detection snapshots and multi-line diffs.
    /// </summary>
    string ExtractComparableText(string html);
}

/// <summary>
/// Wraps the low-level <see cref="GeminiService"/> and turns its structured
/// responses into typed <see cref="ExtractionWorkflow"/> domain objects.
/// </summary>
public class GeminiIntegrationService(
    GeminiService geminiService,
    ILogger<GeminiIntegrationService> logger) : IGeminiIntegrationService
{
    private static readonly string[] RemovableTags =
    [
        "script", "style", "svg", "noscript", "iframe", "canvas", "video", "audio", "template", "meta", "link", "base"
    ];

    private static readonly HashSet<string> BlockTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "div", "section", "article", "header", "footer", "main", "aside", "nav",
        "h1", "h2", "h3", "h4", "h5", "h6", "li", "tr", "td", "th", "table", "blockquote", "pre", "hr", "br"
    };

    private static readonly JsonSerializerOptions IndentedJsonOptions = new() { WriteIndented = true };

    private readonly GeminiService _gemini = geminiService;
    private readonly ILogger<GeminiIntegrationService> _logger = logger;

    /// <inheritdoc/>
    public string CleanHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // Remove non-content elements (explicitly keeps <header> and <footer> for opening hours/notices)
        var xpath = string.Join(" | ", RemovableTags.Select(t => $"//{t}"));
        var nodesToRemove = doc.DocumentNode.SelectNodes(xpath);
        if (nodesToRemove != null)
        {
            foreach (var node in nodesToRemove.ToList())
                node.Remove();
        }

        // Remove HTML comments
        var comments = doc.DocumentNode.SelectNodes("//comment()");
        if (comments != null)
        {
            foreach (var comment in comments.ToList())
                comment.Remove();
        }

        // Strip noisy attributes (inline styles, event handlers, data URIs, aria/role)
        var elements = doc.DocumentNode.SelectNodes("//*");
        if (elements != null)
        {
            foreach (var element in elements)
            {
                if (!element.HasAttributes) continue;

                var attrsToRemove = element.Attributes
                    .Where(a =>
                        a.Name.Equals("style", StringComparison.OrdinalIgnoreCase) ||
                        a.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase) ||
                        a.Name.StartsWith("aria-", StringComparison.OrdinalIgnoreCase) ||
                        a.Name.Equals("role", StringComparison.OrdinalIgnoreCase) ||
                        (a.Value != null && a.Value.TrimStart().StartsWith("data:", StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                foreach (var attr in attrsToRemove)
                    element.Attributes.Remove(attr);
            }
        }

        var cleaned = doc.DocumentNode.OuterHtml;
        cleaned = Regex.Replace(cleaned, @"\s+", " ");
        return cleaned.Trim();
    }

    /// <inheritdoc/>
    public string ExtractComparableText(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // Remove non-content tags and comments
        var xpath = string.Join(" | ", RemovableTags.Select(t => $"//{t}"));
        var nodesToRemove = doc.DocumentNode.SelectNodes(xpath);
        if (nodesToRemove != null)
        {
            foreach (var node in nodesToRemove.ToList())
                node.Remove();
        }

        var comments = doc.DocumentNode.SelectNodes("//comment()");
        if (comments != null)
        {
            foreach (var comment in comments.ToList())
                comment.Remove();
        }

        var sb = new StringBuilder();
        var body = doc.DocumentNode.SelectSingleNode("//body") ?? doc.DocumentNode;
        AppendTextWithBreaks(body, sb);

        var lines = sb.ToString()
            .Split('\n')
            .Select(line => Regex.Replace(line, @"[ \t\r]+", " ").Trim())
            .Where(line => !string.IsNullOrEmpty(line));

        return string.Join("\n", lines);
    }

    private static void AppendTextWithBreaks(HtmlNode node, StringBuilder sb)
    {
        if (node.NodeType == HtmlNodeType.Text)
        {
            var decoded = HtmlEntity.DeEntitize(node.InnerText);
            if (!string.IsNullOrEmpty(decoded))
            {
                sb.Append(decoded);
                sb.Append(' ');
            }
            return;
        }

        if (node.NodeType != HtmlNodeType.Element) return;

        bool isBlock = BlockTags.Contains(node.Name);
        if (isBlock && sb.Length > 0 && sb[^1] != '\n')
            sb.Append('\n');

        foreach (var child in node.ChildNodes)
            AppendTextWithBreaks(child, sb);

        if (isBlock && sb.Length > 0 && sb[^1] != '\n')
            sb.Append('\n');
    }

    private string BuildGeneratePrompt(ExtractionRequest request, string html)
    {
        const int MaxHtmlLength = 50_000;
        var cleanedHtml = CleanHtml(html);
        var trimmedHtml = cleanedHtml.Length > MaxHtmlLength
            ? cleanedHtml[..MaxHtmlLength] + "\n[HTML TRUNCATED...]"
            : cleanedHtml;

        _logger.LogInformation("Prepared HTML for Gemini ({Length} chars after cleaning).", trimmedHtml.Length);

        return $$"""
            You are a web-scraping expert. Analyse the simplified HTML provided below and the user's intent,
            then produce an extraction pipeline using the available tools.

            USER INTENT: {{request.Description}}
            WEBSITE URL: {{request.WebsiteUrl}}

            AVAILABLE TOOLS:
            1. 'css_selector': Use this to extract repeating structured data.
               Parameters: { 
                 "container": "VALID non-empty CSS selector for repeating item", 
                 "fields": { 
                   "field_name": { "selector": "VALID non-empty CSS selector", "attribute": "attr_name"|null } 
                 } 
               }

            PIPELINE RULES:
            - Note: Provide a natural language explanation or direct response to the user's request.
            - CanProcess: A boolean confirming if you successfully translated the request into a valid pipeline. If the request is outside app capabilities or requires clarification, set CanProcess to false, and put the reasoning/question in the Note.
            - You MUST include a 'css_selector' tool in the pipeline to extract specific data (like news, prices, opening hours, notices, or list items).
            - All CSS selectors MUST be valid and MUST NOT be empty strings. If you cannot find a selector for a field, omit that field from the response.
            - A classic article 'title' field is optional if the page has other structured text (e.g. description/content/link). Include at least one meaningful field.
            - CSS SELECTOR ENGINE LIMITATIONS: The engine supports basic selectors and ONLY the following pseudo-classes: :first-child, :last-child, :only-child, :empty. 
            - DO NOT USE: :first-of-type, :nth-child, :nth-of-type, or other complex pseudo-classes.

            FEW-SHOT PATTERN (List Item Selection):
            [ { "tool": "css_selector", "parameters": { "container": ".news-item", "fields": { "title": { "selector": "h2", "attribute": null }, "link": { "selector": "a", "attribute": "href" } } } } ]

            HTML:
            {{trimmedHtml}}

            Create a full pipeline that best fulfills the user intent.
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
                        type = "object",
                        properties = new
                        {
                            tool = new { type = "string", @enum = new[] { "css_selector" } },
                            parameters = new
                            {
                                type = "object",
                                properties = new
                                {
                                    container = new { type = "string", description = "CSS selector for repeating item" },
                                    fields = new
                                    {
                                        type = "object",
                                        properties = new
                                        {
                                            title = fieldSchema,
                                            link = fieldSchema,
                                            description = fieldSchema,
                                            content = fieldSchema,
                                            image = fieldSchema
                                        }
                                        // Do not hard-require "title" — some pages (e.g. opening hours, notices) lack classic headings
                                    }
                                },
                                required = new[] { "container", "fields" }
                            }
                        },
                        required = new[] { "tool", "parameters" }
                    }
                },
                confidence = new { type = "integer" },
                note = new { type = "string" },
                canProcess = new { type = "boolean" }
            },
            required = new[] { "pipeline", "confidence", "note", "canProcess" }
        };
    }

    private string BuildRecoveryPrompt(
        ExtractionRequest request,
        ExtractionWorkflow broken,
        ExecutionLog log,
        string html)
    {
        const int MaxHtmlLength = 40_000;
        var cleanedHtml = CleanHtml(html);
        var trimmedHtml = cleanedHtml.Length > MaxHtmlLength ? cleanedHtml[..MaxHtmlLength] : cleanedHtml;

        _logger.LogInformation("Prepared recovery HTML for Gemini ({Length} chars after cleaning).", trimmedHtml.Length);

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

    /// <inheritdoc/>
    public async Task<ExtractionWorkflow> GenerateWorkflowAsync(
        ExtractionRequest request,
        string html,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(html))
            _logger.LogWarning("GenerateWorkflowAsync called with empty HTML for Request {Id}", request.Id);

        var prompt = BuildGeneratePrompt(request, html);
        _logger.LogInformation("Requesting new workflow from Gemini for Request {Id}", request.Id);

        var pipeline = await _gemini.GenerateStructuredContentAsync<ExtractionPipeline>(
            prompt, GetPipelineSchema(), cancellationToken);

        ValidatePipeline(pipeline, isRecovery: false, request.Id);
        return CreateWorkflowFromPipeline(request.Id, pipeline!, version: 1);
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
            _logger.LogWarning("RecoverWorkflowAsync called with empty HTML for Request {Id}", request.Id);

        var prompt = BuildRecoveryPrompt(request, brokenWorkflow, failedLog, html);
        _logger.LogInformation("Requesting workflow RECOVERY from Gemini for Request {Id}, Version {Version}", request.Id, brokenWorkflow.Version);

        var pipeline = await _gemini.GenerateStructuredContentAsync<ExtractionPipeline>(
            prompt, GetPipelineSchema(), cancellationToken);

        ValidatePipeline(pipeline, isRecovery: true, request.Id);
        return CreateWorkflowFromPipeline(request.Id, pipeline!, version: brokenWorkflow.Version + 1);
    }

    private void ValidatePipeline(ExtractionPipeline? pipeline, bool isRecovery, int requestId)
    {
        var label = isRecovery ? "recovery " : string.Empty;

        if (pipeline == null)
        {
            _logger.LogWarning("Gemini returned null or invalid {Label}pipeline for Request {Id}", label, requestId);
            throw new Exception($"Failed to generate a valid {label}extraction pipeline from AI.");
        }

        var json = JsonSerializer.Serialize(pipeline, IndentedJsonOptions);
        _logger.LogInformation("Gemini generated {Label}pipeline:\n{PipelineJson}", label, json);

        if (!pipeline.CanProcess)
        {
            _logger.LogWarning("Gemini reported CanProcess = false ({Label}). Note: {Note}", label, pipeline.Note);
            throw new Exception($"AI could not {(isRecovery ? "recover the workflow" : "process the request")}: {pipeline.Note}");
        }

        var cssTools = pipeline.Pipeline.Where(t => t.Tool == "css_selector").ToList();
        if (cssTools.Count == 0)
            throw new Exception($"Validation failed: The AI generated a {label}pipeline without a 'css_selector' step.");

        foreach (var tool in cssTools)
        {
            if (tool.Parameters.ValueKind != JsonValueKind.Object)
                throw new Exception("Validation failed: 'css_selector' parameters must be a JSON object.");

            if (!tool.Parameters.TryGetProperty("container", out var container) ||
                string.IsNullOrWhiteSpace(container.GetString()))
            {
                throw new Exception("Validation failed: 'css_selector' has an empty container selector.");
            }

            if (!tool.Parameters.TryGetProperty("fields", out var fields) ||
                fields.ValueKind != JsonValueKind.Object ||
                !fields.EnumerateObject().Any())
            {
                throw new Exception($"Validation failed: The AI generated a {label}'css_selector' tool without any extraction fields.");
            }
        }
    }

    private static ExtractionWorkflow CreateWorkflowFromPipeline(int requestId, ExtractionPipeline pipeline, int version)
    {
        string rulesJson = JsonSerializer.Serialize(pipeline);
        int confidence = pipeline.Confidence;

        return new ExtractionWorkflow
        {
            RequestId = requestId,
            ExtractionRules = rulesJson,
            AiResponse = rulesJson,
            Version = version,
            ConfidenceScore = confidence,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }
}
