using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AiApiApp.Models;
using HtmlAgilityPack;
using Fizzler.Systems.HtmlAgilityPack;
using Microsoft.Extensions.Logging;

namespace AiApiApp.Services;

/// <summary>
/// Service for fetching HTML and applying extraction rules via a tool-based pipeline.
/// </summary>
public interface IWebScrapingService
{
    /// <summary>Fetches the raw HTML content of a URL.</summary>
    Task<string> FetchHtmlAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies the tool-based extraction pipeline to a raw HTML string.
    /// </summary>
    Task<RuleEngineResult> ApplyRulesAsync(
        string html,
        ExtractionWorkflow workflow,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of the tool-based rule engine execution.
/// </summary>
public class RuleEngineResult
{
    public List<Dictionary<string, string>> Results { get; set; } = new();
    public string? ContentHash { get; set; }
    public bool StoppedByTool { get; set; }
    public string? FailedTool { get; set; }
    public int? FailedStepIndex { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Implementation using HtmlAgilityPack and Fizzler for CSS selectors.
/// </summary>
public class WebScrapingService(
    IHttpClientFactory httpClientFactory,
    IDatabaseService db,
    ILogger<WebScrapingService> logger) : IWebScrapingService
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IDatabaseService _db = db;
    private readonly ILogger<WebScrapingService> _logger = logger;

    /// <inheritdoc/>
    public async Task<string> FetchHtmlAsync(string url, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching HTML from {Url}", url);
        using var client = _httpClientFactory.CreateClient("scraper");
        client.Timeout = TimeSpan.FromSeconds(30);
        var response = await client.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogDebug("Fetched {ByteCount} bytes from {Url}", Encoding.UTF8.GetByteCount(html), url);
        return html;
    }

    /// <inheritdoc/>
    public async Task<RuleEngineResult> ApplyRulesAsync(
        string html,
        ExtractionWorkflow workflow,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Applying rules for Request {RequestId}, Workflow {WorkflowId}", workflow.RequestId, workflow.Id);
        
        var ruleResult = new RuleEngineResult();

        if (string.IsNullOrWhiteSpace(workflow.ExtractionRules))
        {
            _logger.LogWarning("No extraction rules found in workflow {WorkflowId}", workflow.Id);
            return ruleResult;
        }

        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var pipeline = JsonSerializer.Deserialize<ExtractionPipeline>(workflow.ExtractionRules, options);

            if (pipeline == null || pipeline.Pipeline == null || pipeline.Pipeline.Count == 0)
            {
                _logger.LogWarning("Empty or invalid pipeline in workflow {WorkflowId}", workflow.Id);
                return ruleResult;
            }

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            bool shouldContinue = true;

            for (int i = 0; i < pipeline.Pipeline.Count; i++)
            {
                var step = pipeline.Pipeline[i];
                if (!shouldContinue) 
                {
                    ruleResult.StoppedByTool = true;
                    break;
                }

                _logger.LogInformation("Executing tool {Index}: {Tool}", i, step.Tool);

                try
                {
                    switch (step.Tool.ToLowerInvariant())
                    {
                        case "change_detector":
                            var (changed, hash) = await ExecuteChangeDetector(doc, step.Parameters, workflow.RequestId, cancellationToken);
                            ruleResult.ContentHash = hash;
                            shouldContinue = changed;
                            break;

                        case "css_selector":
                            ruleResult.Results = ExecuteCssSelector(doc, step.Parameters);
                            break;

                        default:
                            _logger.LogWarning("Unknown tool: {Tool}", step.Tool);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Tool '{Tool}' failed at step {Index}", step.Tool, i);
                    ruleResult.FailedTool = step.Tool;
                    ruleResult.FailedStepIndex = i;
                    ruleResult.ErrorMessage = ex.Message;
                    throw; // Re-throw to be caught by the outer catch
                }
            }

            _logger.LogInformation("Pipeline execution completed. {Count} items found.", ruleResult.Results.Count);
            return ruleResult;
        }
        catch (Exception ex)
        {
            if (string.IsNullOrEmpty(ruleResult.ErrorMessage))
                ruleResult.ErrorMessage = ex.Message;
            
            _logger.LogError(ex, "Error executing extraction pipeline for workflow {WorkflowId}", workflow.Id);
            return ruleResult;
        }
    }

    private async Task<(bool Changed, string Hash)> ExecuteChangeDetector(HtmlDocument doc, JsonElement parameters, int requestId, CancellationToken ct)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var p = JsonSerializer.Deserialize<ChangeDetectorParams>(parameters.GetRawText(), options);
        if (p == null) return (true, string.Empty);

        HtmlNode? targetNode = null;
        if (!string.IsNullOrWhiteSpace(p.ScopeSelector))
        {
            try
            {
                targetNode = doc.DocumentNode.QuerySelector(p.ScopeSelector);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Invalid scope selector: {Selector}", p.ScopeSelector);
            }
        }
        
        targetNode ??= doc.DocumentNode;
        var content = p.Mode == "hash" ? targetNode.InnerHtml : targetNode.InnerText;
        var currentHash = ComputeHash(content);

        // Find the last successful log to compare hash
        var logs = await _db.Logs.GetByRequestIdAsync(requestId);
        var lastSuccess = logs.OrderByDescending(l => l.StartTime).FirstOrDefault(l => l.Status == "SUCCESS");

        if (lastSuccess == null || string.IsNullOrEmpty(lastSuccess.ContentHash))
        {
            _logger.LogInformation("No previous successful log with hash found. Treating as changed.");
            return (true, currentHash);
        }

        bool hasChanged = lastSuccess.ContentHash != currentHash;
        _logger.LogInformation("Change detected: {Changed} (Current: {CurrentHash}, Previous: {PreviousHash})", 
            hasChanged, currentHash, lastSuccess.ContentHash);
        
        return (hasChanged, currentHash);
    }

    private List<Dictionary<string, string>> ExecuteCssSelector(HtmlDocument doc, JsonElement parameters)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var p = JsonSerializer.Deserialize<CssSelectorParams>(parameters.GetRawText(), options);
        if (p == null || string.IsNullOrWhiteSpace(p.Container)) 
        {
            _logger.LogWarning("Invalid or empty container selector in css_selector tool.");
            return new List<Dictionary<string, string>>();
        }

        _logger.LogInformation("Executing css_selector: Container='{Container}', FieldsCount={Count}", p.Container, p.Fields.Count);

        List<HtmlNode> containers;
        try
        {
            containers = doc.DocumentNode.QuerySelectorAll(p.Container).ToList();
            _logger.LogInformation("css_selector: Found {Count} containers with selector '{Selector}'", containers.Count, p.Container);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Invalid container selector: {Selector}", p.Container);
            return new List<Dictionary<string, string>>();
        }

        var results = new List<Dictionary<string, string>>();

        foreach (var container in containers)
        {
            var item = new Dictionary<string, string>();
            foreach (var field in p.Fields)
            {
                HtmlNode? node = null;
                if (!string.IsNullOrWhiteSpace(field.Value.Selector))
                {
                    try
                    {
                        node = container.QuerySelector(field.Value.Selector);
                        if (node == null)
                        {
                            _logger.LogDebug("css_selector: Field '{Field}' not found with selector '{Selector}'", field.Key, field.Value.Selector);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Invalid field selector: {Selector} for field {Field}", field.Value.Selector, field.Key);
                    }
                }

                if (node != null)
                {
                    string value = string.Empty;
                    if (string.IsNullOrEmpty(field.Value.Attribute))
                    {
                        value = node.InnerText?.Trim() ?? string.Empty;
                    }
                    else
                    {
                        value = node.GetAttributeValue(field.Value.Attribute, "")?.Trim() ?? string.Empty;
                    }
                    item[field.Key] = value;
                }
                else
                {
                    item[field.Key] = string.Empty;
                }
            }
            results.Add(item);
        }

        return results;
    }

    private static string ComputeHash(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
