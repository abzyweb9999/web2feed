using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AiApiApp.Models;
using Fizzler.Systems.HtmlAgilityPack;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;

namespace AiApiApp.Services;

public enum ScrapingBlockKind
{
    None,
    HttpBlocked,
    RateLimited,
    AntiBotChallenge,
    JavaScriptRequired,
    NetworkError,
    Timeout
}

/// <summary>
/// Exception thrown when fetching HTML fails or returns a bot-protection / JS-only shell.
/// Never attempts to bypass CAPTCHAs or access restrictions.
/// </summary>
public class ScrapingFetchException : Exception
{
    public int? HttpStatusCode { get; }
    public ScrapingBlockKind BlockKind { get; }
    public bool IsPermanentBlock => BlockKind is
        ScrapingBlockKind.HttpBlocked or
        ScrapingBlockKind.RateLimited or
        ScrapingBlockKind.AntiBotChallenge or
        ScrapingBlockKind.JavaScriptRequired;

    public ScrapingFetchException(
        string message,
        ScrapingBlockKind blockKind,
        int? httpStatusCode = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        BlockKind = blockKind;
        HttpStatusCode = httpStatusCode;
    }
}

public record FetchHtmlResult(string Html, int StatusCode, string FinalUrl);

/// <summary>
/// Service for fetching HTML and applying extraction rules via a tool-based pipeline.
/// </summary>
public interface IWebScrapingService
{
    /// <summary>Fetches the raw HTML content of a URL.</summary>
    Task<string> FetchHtmlAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>Fetches raw HTML along with HTTP status code and resolved final URL.</summary>
    Task<FetchHtmlResult> FetchHtmlWithMetadataAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies the tool-based extraction pipeline to a raw HTML string.
    /// </summary>
    Task<RuleEngineResult> ApplyRulesAsync(
        string html,
        ExtractionWorkflow workflow,
        CancellationToken cancellationToken = default,
        string? baseUrl = null);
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
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private static readonly string[] AntiBotMarkers =
    [
        "cf-browser-verification",
        "cf-challenge",
        "challenge-platform",
        "__cf_chl_",
        "attention required! | cloudflare",
        "just a moment...",
        "checking your browser before accessing",
        "verify you are human",
        "cf-turnstile",
        "g-recaptcha",
        "h-captcha",
        "px-captcha",
        "datadome",
        "incapsula incident id"
    ];

    private static readonly string[] JsRequiredMarkers =
    [
        "enable javascript",
        "javascript is required",
        "you need to enable javascript",
        "please turn on javascript",
        "javascript muss aktiviert",
        "bitte aktivieren sie javascript"
    ];

    private static readonly HashSet<string> UrlAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        "href", "src", "data-src", "data-href", "poster"
    };

    private static readonly HashSet<string> UrlFieldNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "link", "url", "image", "imageurl"
    };

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IDatabaseService _db = db;
    private readonly ILogger<WebScrapingService> _logger = logger;

    /// <inheritdoc/>
    public async Task<string> FetchHtmlAsync(string url, CancellationToken cancellationToken = default)
    {
        var result = await FetchHtmlWithMetadataAsync(url, cancellationToken);
        return result.Html;
    }

    /// <inheritdoc/>
    public async Task<FetchHtmlResult> FetchHtmlWithMetadataAsync(string url, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching HTML from {Url}", url);

        // Do not dispose HttpClient instances created by IHttpClientFactory
        var client = _httpClientFactory.CreateClient("scraper");

        try
        {
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseContentRead, cancellationToken);
            var statusCode = (int)response.StatusCode;
            var finalUrl = response.RequestMessage?.RequestUri?.ToString() ?? url;
            var html = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    throw new ScrapingFetchException(
                        $"Zugriff blockiert (HTTP {statusCode}). Diese Website erlaubt keinen automatisierten Abruf (Login oder Bot-Schutz).",
                        ScrapingBlockKind.HttpBlocked,
                        statusCode);
                }

                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    throw new ScrapingFetchException(
                        "Anfrage limitiert (HTTP 429 — Rate Limit). Bitte später erneut versuchen.",
                        ScrapingBlockKind.RateLimited,
                        statusCode);
                }

                if (response.StatusCode == HttpStatusCode.ServiceUnavailable &&
                    DetectContentBlock(html, out var challengeReason) == ScrapingBlockKind.AntiBotChallenge)
                {
                    throw new ScrapingFetchException(
                        challengeReason ?? "Zugriff durch Bot-Schutz/Challenge blockiert (HTTP 503).",
                        ScrapingBlockKind.AntiBotChallenge,
                        statusCode);
                }

                throw new ScrapingFetchException(
                    $"Website lieferte HTTP {statusCode} ({response.ReasonPhrase ?? "Error"}).",
                    statusCode >= 500 ? ScrapingBlockKind.NetworkError : ScrapingBlockKind.HttpBlocked,
                    statusCode);
            }

            var contentBlock = DetectContentBlock(html, out var blockReason);
            if (contentBlock != ScrapingBlockKind.None)
            {
                throw new ScrapingFetchException(
                    blockReason ?? "Seite konnte ohne Browser/Entsperrung nicht ausgelesen werden.",
                    contentBlock,
                    statusCode);
            }

            _logger.LogDebug("Fetched {ByteCount} bytes (HTTP {StatusCode}) from {Url}",
                Encoding.UTF8.GetByteCount(html), statusCode, finalUrl);

            return new FetchHtmlResult(html, statusCode, finalUrl);
        }
        catch (ScrapingFetchException)
        {
            throw;
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ScrapingFetchException(
                "Zeitüberschreitung beim Laden der Website (Timeout).",
                ScrapingBlockKind.Timeout,
                innerException: ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ScrapingFetchException(
                $"Netzwerkfehler beim Abrufen der Website: {ex.Message}",
                ScrapingBlockKind.NetworkError,
                innerException: ex);
        }
    }

    /// <summary>
    /// Detects anti-bot/CAPTCHA challenges and pure client-side JS/SPA shells from HTML content.
    /// Does not bypass any protection; only surfaces honest error states.
    /// </summary>
    public static ScrapingBlockKind DetectContentBlock(string? html, out string? reason)
    {
        reason = null;
        if (string.IsNullOrWhiteSpace(html))
            return ScrapingBlockKind.None;

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var title = HtmlEntity.DeEntitize(doc.DocumentNode.SelectSingleNode("//title")?.InnerText ?? string.Empty).Trim();
        var noscriptText = string.Join(" ",
            (doc.DocumentNode.SelectNodes("//noscript") ?? Enumerable.Empty<HtmlNode>())
            .Select(n => HtmlEntity.DeEntitize(n.InnerText)));

        // Remove scripts/styles/noscript before measuring substantive visible text
        var clone = doc.DocumentNode.CloneNode(deep: true);
        var noise = clone.SelectNodes(".//script | .//style | .//noscript | .//svg | .//comment()");
        if (noise != null)
        {
            foreach (var n in noise.ToList())
                n.Remove();
        }
        var visibleText = Regex.Replace(HtmlEntity.DeEntitize(clone.InnerText ?? string.Empty), @"\s+", " ").Trim();
        var rawLower = html.ToLowerInvariant();
        var titleLower = title.ToLowerInvariant();

        // 1. Anti-Bot / Cloudflare / CAPTCHA challenge pages
        bool titleLooksLikeChallenge =
            titleLower.Contains("just a moment") ||
            titleLower.Contains("attention required") ||
            titleLower.Contains("checking your browser") ||
            titleLower.Contains("access denied") ||
            titleLower.Contains("are you a robot") ||
            titleLower.Contains("verify you are human");

        bool hasAntiBotMarker = AntiBotMarkers.Any(m => rawLower.Contains(m, StringComparison.Ordinal));
        if (titleLooksLikeChallenge || (hasAntiBotMarker && visibleText.Length < 1_200))
        {
            reason = "Zugriff blockiert (Bot-Schutz/CAPTCHA-Challenge erkannt). Keine automatische Umgehung.";
            return ScrapingBlockKind.AntiBotChallenge;
        }

        // 2. Client-side JS / SPA shells
        var spaMountNode = doc.DocumentNode.SelectSingleNode(
            "//*[@id='root' or @id='app' or @id='__next' or @id='__nuxt' or local-name()='app-root']");
        bool hasEmptySpaMount = spaMountNode != null &&
                                string.IsNullOrWhiteSpace(Regex.Replace(HtmlEntity.DeEntitize(spaMountNode.InnerText ?? string.Empty), @"\s+", " "));

        bool noscriptRequiresJs = JsRequiredMarkers.Any(m => noscriptText.Contains(m, StringComparison.OrdinalIgnoreCase));

        // Sharpened <script>-dominated SPA heuristic (never blocks short static pages like example.com with 0 scripts)
        var scriptNodes = doc.DocumentNode.SelectNodes("//script");
        int inlineScriptChars = 0;
        int externalScriptCount = 0;
        if (scriptNodes != null)
        {
            foreach (var script in scriptNodes)
            {
                var typeAttr = script.GetAttributeValue("type", string.Empty).Trim();
                bool isNonExecutable =
                    !string.IsNullOrEmpty(typeAttr) &&
                    !typeAttr.Contains("javascript", StringComparison.OrdinalIgnoreCase) &&
                    !typeAttr.Equals("module", StringComparison.OrdinalIgnoreCase) &&
                    !typeAttr.Equals("text/ecmascript", StringComparison.OrdinalIgnoreCase);

                if (isNonExecutable)
                    continue;

                var srcAttr = script.GetAttributeValue("src", string.Empty).Trim();
                if (!string.IsNullOrEmpty(srcAttr))
                    externalScriptCount++;
                else
                    inlineScriptChars += (script.InnerText ?? string.Empty).Trim().Length;
            }
        }

        bool scriptDominatedPage =
            (inlineScriptChars >= 400 && visibleText.Length < 350 && inlineScriptChars > visibleText.Length * 2) ||
            (externalScriptCount >= 1 && visibleText.Length < 60 && inlineScriptChars >= 0 && doc.DocumentNode.SelectSingleNode("//h1") == null);

        if ((hasEmptySpaMount && visibleText.Length < 250) ||
            (noscriptRequiresJs && visibleText.Length < 400) ||
            scriptDominatedPage)
        {
            reason = "Seite benötigt JavaScript (SPA/Client-Rendering) — ohne Headless-Browser nicht auslesbar.";
            return ScrapingBlockKind.JavaScriptRequired;
        }

        return ScrapingBlockKind.None;
    }

    /// <inheritdoc/>
    public async Task<RuleEngineResult> ApplyRulesAsync(
        string html,
        ExtractionWorkflow workflow,
        CancellationToken cancellationToken = default,
        string? baseUrl = null)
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
            var pipeline = JsonSerializer.Deserialize<ExtractionPipeline>(workflow.ExtractionRules, JsonOptions);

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
                            ruleResult.Results = ExecuteCssSelector(doc, step.Parameters, baseUrl, out var selectorError);
                            if (!string.IsNullOrEmpty(selectorError))
                            {
                                ruleResult.FailedTool = step.Tool;
                                ruleResult.FailedStepIndex = i;
                                ruleResult.ErrorMessage = selectorError;
                                return ruleResult;
                            }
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
                    throw;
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
        var p = JsonSerializer.Deserialize<ChangeDetectorParams>(parameters.GetRawText(), JsonOptions);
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

        var logs = await _db.Logs.GetByRequestIdAsync(requestId);
        var lastSuccess = logs.OrderByDescending(l => l.StartTime).FirstOrDefault(l => l.Status == "SUCCESS");

        if (lastSuccess == null || string.IsNullOrEmpty(lastSuccess.ContentHash))
        {
            _logger.LogInformation("No previous successful log with hash found. Treating as changed.");
            return (true, currentHash);
        }

        bool hasChanged = lastSuccess.ContentHash != currentHash;
        _logger.LogInformation("Change detected: {Changed}", hasChanged);

        return (hasChanged, currentHash);
    }

    private List<Dictionary<string, string>> ExecuteCssSelector(
        HtmlDocument doc,
        JsonElement parameters,
        string? baseUrl,
        out string? errorMessage)
    {
        errorMessage = null;
        var p = JsonSerializer.Deserialize<CssSelectorParams>(parameters.GetRawText(), JsonOptions);
        if (p == null || string.IsNullOrWhiteSpace(p.Container))
        {
            errorMessage = "Invalid or empty container selector in css_selector tool.";
            _logger.LogWarning("{Error}", errorMessage);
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
            errorMessage = $"Invalid container CSS selector '{p.Container}': {ex.Message}";
            _logger.LogWarning(ex, "{Error}", errorMessage);
            return new List<Dictionary<string, string>>();
        }

        Uri? baseUri = null;
        if (!string.IsNullOrWhiteSpace(baseUrl))
            Uri.TryCreate(baseUrl, UriKind.Absolute, out baseUri);

        var results = new List<Dictionary<string, string>>();
        var invalidFieldErrors = new List<string>();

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
                        var fieldErr = $"Invalid selector '{field.Value.Selector}' for field '{field.Key}': {ex.Message}";
                        if (!invalidFieldErrors.Contains(fieldErr))
                            invalidFieldErrors.Add(fieldErr);
                        _logger.LogWarning(ex, "{Error}", fieldErr);
                    }
                }

                if (node != null)
                {
                    string value;
                    if (string.IsNullOrEmpty(field.Value.Attribute))
                    {
                        value = Regex.Replace(HtmlEntity.DeEntitize(node.InnerText ?? string.Empty), @"\s+", " ").Trim();
                    }
                    else
                    {
                        value = HtmlEntity.DeEntitize(node.GetAttributeValue(field.Value.Attribute, string.Empty) ?? string.Empty).Trim();
                        if (!string.IsNullOrEmpty(value) &&
                            baseUri != null &&
                            (UrlAttributes.Contains(field.Value.Attribute) || UrlFieldNames.Contains(field.Key)))
                        {
                            value = ResolveAbsoluteUrl(baseUri, value);
                        }
                    }
                    item[field.Key] = value;
                }
                else
                {
                    item[field.Key] = string.Empty;
                }
            }

            // Discard completely empty item dictionaries
            if (item.Values.Any(v => !string.IsNullOrWhiteSpace(v)))
                results.Add(item);
        }

        if (invalidFieldErrors.Count > 0 && results.Count == 0)
        {
            errorMessage = string.Join(" | ", invalidFieldErrors);
        }
        else if (invalidFieldErrors.Count > 0)
        {
            _logger.LogWarning("Some field selectors were invalid: {Errors}", string.Join(" | ", invalidFieldErrors));
            errorMessage = string.Join(" | ", invalidFieldErrors);
        }

        return results;
    }

    public static string ResolveAbsoluteUrl(Uri baseUri, string rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl)) return rawUrl;
        if (rawUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            rawUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            rawUrl.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            rawUrl.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
        {
            return rawUrl;
        }

        return Uri.TryCreate(baseUri, rawUrl, out var resolved) ? resolved.ToString() : rawUrl;
    }

    public static string ComputeHash(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
