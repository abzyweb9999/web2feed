using System.Text.Json;
using AiApiApp.Models;
using Fizzler.Systems.HtmlAgilityPack;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;

namespace AiApiApp.Services;

/// <summary>
/// Orchestrates the full extraction lifecycle for a single ExtractionRequest.
/// </summary>
public interface IExtractionService
{
    /// <summary>Runs the full extraction pipeline for the given request and persists results.</summary>
    Task<ExecutionLog> RunAsync(ExtractionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Triggers error-recovery: asks Gemini to update the workflow (reusing already fetched HTML when provided).</summary>
    Task RecoverAsync(ExtractionRequest request, ExecutionLog failedLog, string? html = null, CancellationToken cancellationToken = default);

    /// <summary>Runs the full extraction pipeline WITHOUT persisting to the database.</summary>
    Task<TestResultPackage> TestRunAsync(ExtractionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Persists a successful test run package to the database.</summary>
    Task CommitTestRunAsync(TestResultPackage package, CancellationToken cancellationToken = default);
}

public sealed record NormalizedExtractedItem(
    string? Title,
    string? Description,
    string? Content,
    string? Link,
    string? ImageUrl);

/// <inheritdoc/>
public class ExtractionService : IExtractionService
{
    public const int MaxRecoveryFailures = 2;
    public const string ZeroItemsWarningMessage =
        "0 items extracted — page may render content via JavaScript (not supported without a headless browser) or matched no items.";

    private static readonly string[] TitlePreferredKeys =
        ["title", "headline", "heading", "name", "subject", "author", "quote"];

    private static readonly string[] DescriptionPreferredKeys =
        ["description", "summary", "content", "text", "quote", "body"];

    private static readonly string[] LinkPreferredKeys =
        ["link", "url", "href"];

    private static readonly string[] ImagePreferredKeys =
        ["image", "imageurl", "img", "src", "thumbnail"];

    private static readonly HashSet<string> NonTextKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "link", "url", "href", "image", "imageurl", "img", "src", "thumbnail"
    };

    private readonly IDatabaseService _db;
    private readonly IWebScrapingService _scraper;
    private readonly IGeminiIntegrationService _gemini;
    private readonly IHtmlViewBuilderService _viewBuilder;
    private readonly ILogger<ExtractionService> _logger;

    public ExtractionService(
        IDatabaseService db,
        IWebScrapingService scraper,
        IGeminiIntegrationService gemini,
        IHtmlViewBuilderService viewBuilder,
        ILogger<ExtractionService> logger)
    {
        _db = db;
        _scraper = scraper;
        _gemini = gemini;
        _viewBuilder = viewBuilder;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<ExecutionLog> RunAsync(
        ExtractionRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting extraction run for Request {RequestId}, Type: {Type}", request.Id, request.Type);

        var log = new ExecutionLog
        {
            RequestId = request.Id,
            StartTime = DateTime.UtcNow,
            IsScheduled = true
        };

        try
        {
            // 1. Fetch HTML with metadata (HTTP status code + SPA/Anti-Bot detection)
            var fetchResult = await _scraper.FetchHtmlWithMetadataAsync(request.WebsiteUrl, cancellationToken);
            log.HttpStatusCode = fetchResult.StatusCode;
            log.ResponseSizeBytes = System.Text.Encoding.UTF8.GetByteCount(fetchResult.Html);

            // 2. Branch based on request type
            if (request.Type == RequestType.ChangeDetection)
            {
                return await RunChangeDetectionAsync(request, fetchResult.Html, log, cancellationToken);
            }

            return await RunAIAssistedExtractionAsync(request, fetchResult.Html, fetchResult.FinalUrl, log, cancellationToken);
        }
        catch (ScrapingFetchException sfe)
        {
            // Never trigger auto-recovery / Gemini calls for HTTP 403/429, Anti-Bot or JS-SPA blocks
            _logger.LogWarning("Fetch blocked/failed for Request {RequestId} ({BlockKind}, HTTP {StatusCode}): {Message}",
                request.Id, sfe.BlockKind, sfe.HttpStatusCode, sfe.Message);
            log.HttpStatusCode = sfe.HttpStatusCode;
            log.Status = "FAILED";
            log.ErrorMessage = sfe.Message;
            log.Notes = sfe.IsPermanentBlock ? $"Blocked ({sfe.BlockKind}) — no auto-recovery triggered." : null;
            return log;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Extraction run failed for Request {RequestId}", request.Id);
            log.Status = "FAILED";
            log.ErrorMessage = ex.Message;
            log.ErrorStackTrace = ex.StackTrace;
            return log;
        }
        finally
        {
            log.EndTime = DateTime.UtcNow;
            if (request.Id > 0)
            {
                await _db.Logs.AddAsync(log);
                request.LastRun = log.EndTime;
                if (string.Equals(log.Status, "SUCCESS", StringComparison.OrdinalIgnoreCase))
                {
                    request.LastSuccessRun = log.EndTime;
                }
                await _db.Requests.UpdateAsync(request);
            }
        }
    }

    private async Task<ExecutionLog> RunAIAssistedExtractionAsync(
        ExtractionRequest request,
        string html,
        string baseUrl,
        ExecutionLog log,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 2. Ensure we have extraction rules
            var workflow = await _db.Workflows.GetActiveByRequestIdAsync(request.Id);

            if (workflow is null)
            {
                _logger.LogInformation("No active workflow found for Request {RequestId}. Generating new one.", request.Id);
                workflow = await _gemini.GenerateWorkflowAsync(request, html, cancellationToken);
                workflow.Id = await _db.Workflows.AddAsync(workflow);
            }

            log.WorkflowVersion = workflow.Version;

            // 3. Apply rules (with baseUrl for resolving relative href/src links)
            var ruleResult = await _scraper.ApplyRulesAsync(html, workflow, cancellationToken, baseUrl);
            log.ContentHash = ruleResult.ContentHash;
            log.FailedTool = ruleResult.FailedTool;
            log.FailedStepIndex = ruleResult.FailedStepIndex;

            bool needsRecovery =
                (!string.IsNullOrEmpty(ruleResult.ErrorMessage) && ruleResult.FailedTool == "css_selector") ||
                (ruleResult.Results.Count == 0 && string.IsNullOrEmpty(ruleResult.ErrorMessage) && ruleResult.FailedTool == null && !ruleResult.StoppedByTool);

            if (needsRecovery && request.Id > 0)
            {
                if (request.RecoveryFailCount >= MaxRecoveryFailures)
                {
                    _logger.LogWarning(
                        "Skipping auto-recovery for Request {RequestId}: persistent RecoveryFailCount ({Count}) reached limit ({Max}).",
                        request.Id, request.RecoveryFailCount, MaxRecoveryFailures);

                    log.Status = "FAILED";
                    log.ErrorMessage = string.IsNullOrEmpty(ruleResult.ErrorMessage)
                        ? $"0 results found. Auto-recovery paused after {MaxRecoveryFailures} failed attempts (save/edit request to reset)."
                        : $"{ruleResult.ErrorMessage} (Auto-recovery paused after {MaxRecoveryFailures} failed attempts.)";
                    return log;
                }

                if (!string.IsNullOrEmpty(ruleResult.ErrorMessage))
                {
                    log.ErrorMessage = ruleResult.ErrorMessage;
                }

                _logger.LogWarning("Extraction issue for Request {RequestId}. Attempting single auto-recovery (fail count {FailCount}/{Max})...",
                    request.Id, request.RecoveryFailCount, MaxRecoveryFailures);

                try
                {
                    await RecoverAsync(request, log, html, cancellationToken);

                    workflow = await _db.Workflows.GetActiveByRequestIdAsync(request.Id);
                    if (workflow != null)
                    {
                        log.WorkflowVersion = workflow.Version;
                        ruleResult = await _scraper.ApplyRulesAsync(html, workflow, cancellationToken, baseUrl);
                        log.ContentHash = ruleResult.ContentHash;
                        log.FailedTool = ruleResult.FailedTool;
                        log.FailedStepIndex = ruleResult.FailedStepIndex;

                        if (!string.IsNullOrEmpty(ruleResult.ErrorMessage) || ruleResult.Results.Count == 0)
                        {
                            request.RecoveryFailCount++;
                            if (!string.IsNullOrEmpty(ruleResult.ErrorMessage))
                            {
                                log.Status = "FAILED";
                                log.ErrorMessage = ruleResult.ErrorMessage;
                                return log;
                            }
                            _logger.LogWarning("Recovery produced 0 results for Request {RequestId} (fail count {Count}/{Max}).",
                                request.Id, request.RecoveryFailCount, MaxRecoveryFailures);
                        }
                        else
                        {
                            request.RecoveryFailCount = 0;
                        }
                    }
                }
                catch (Exception ex)
                {
                    request.RecoveryFailCount++;
                    _logger.LogError(ex, "Recovery attempt failed for Request {RequestId} (fail count {Count}/{Max}).",
                        request.Id, request.RecoveryFailCount, MaxRecoveryFailures);
                    log.ErrorMessage = $"Recovery attempt failed: {ex.Message}";
                    log.Status = "FAILED";
                    return log;
                }
            }
            else if (!string.IsNullOrEmpty(ruleResult.ErrorMessage))
            {
                log.Status = "FAILED";
                log.ErrorMessage = ruleResult.ErrorMessage;
                return log;
            }

            if (ruleResult.StoppedByTool)
            {
                _logger.LogInformation("Extraction stopped by tool (e.g. change_detector).");
                log.Status = "SUCCESS";
                log.Notes = "Execution stopped by change detector (no changes).";
                return log;
            }

            // 4. Persist results
            var existingResults = await _db.Results.GetByRequestIdAsync(request.Id);
            int newCount = 0;
            foreach (var raw in ruleResult.Results)
            {
                var normalized = NormalizeExtractedItem(raw, baseUrl);
                var title = normalized.Title;
                var link = normalized.Link;

                bool isDuplicate = false;
                if (!string.IsNullOrEmpty(link))
                {
                    isDuplicate = existingResults.Any(r => r.Link == link);
                }
                else if (!string.IsNullOrEmpty(title))
                {
                    isDuplicate = existingResults.Any(r => r.Title == title);
                }

                var contentHtml = normalized.Content;
                var structuredBlocks = _viewBuilder.ParseHtml(contentHtml, baseUrl);
                var structuredContent = structuredBlocks.Any()
                    ? JsonSerializer.Serialize(structuredBlocks)
                    : null;

                var result = new ExtractionResult
                {
                    RequestId = request.Id,
                    ResultType = "AI_EXTRACTED",
                    ExtractedData = JsonSerializer.Serialize(raw),
                    Title = title,
                    Description = normalized.Description,
                    Content = contentHtml,
                    StructuredContent = structuredContent,
                    Link = link,
                    ImageUrl = normalized.ImageUrl,
                    ExtractedAt = DateTime.UtcNow,
                    IsNew = !isDuplicate,
                    IsDuplicate = isDuplicate
                };
                await _db.Results.AddAsync(result);
                if (!isDuplicate)
                {
                    newCount++;
                }
            }

            if (ruleResult.Results.Count > 0)
            {
                request.RecoveryFailCount = 0;
                log.Status = "SUCCESS";
            }
            else
            {
                log.Status = "WARNING";
                log.ErrorMessage = ZeroItemsWarningMessage;
                log.Notes = ZeroItemsWarningMessage;
            }

            log.ResultsCount = ruleResult.Results.Count;
            log.NewResultsCount = newCount;
            return log;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI-assisted extraction failed for Request {RequestId}", request.Id);
            log.Status = "FAILED";
            log.ErrorMessage = ex.Message;
            log.ErrorStackTrace = ex.StackTrace;
            throw;
        }
    }

    private async Task<ExecutionLog> RunChangeDetectionAsync(
        ExtractionRequest request,
        string html,
        ExecutionLog log,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Scope HTML if CssSelector is configured, then extract newline-preserving comparable text
            var scopedHtml = ExtractScopedHtml(html, request.CssSelector);
            var comparableText = _gemini.ExtractComparableText(scopedHtml);
            var currentHash = WebScrapingService.ComputeHash(comparableText);
            log.ContentHash = currentHash;

            // 2. Compare against last successful log hash
            var logs = await _db.Logs.GetByRequestIdAsync(request.Id);
            var lastSuccess = logs
                .Where(l => l.Status == "SUCCESS" && l.Id != log.Id && !string.IsNullOrEmpty(l.ContentHash))
                .OrderByDescending(l => l.StartTime)
                .FirstOrDefault();

            bool isFirstSuccess = lastSuccess == null;
            bool hasChanged = isFirstSuccess || !string.Equals(lastSuccess!.ContentHash, currentHash, StringComparison.Ordinal);

            if (!hasChanged)
            {
                _logger.LogInformation("No changes detected for Request {RequestId}.", request.Id);
                log.Status = "SUCCESS";
                log.Notes = "No changes detected.";
                return log;
            }

            _logger.LogInformation("Changes detected for Request {RequestId}. IsFirstSuccess: {IsFirstSuccess}", request.Id, isFirstSuccess);

            string diffText = string.Empty;
            if (!isFirstSuccess)
            {
                // Always diff against the LAST real snapshot (never against "" or a previous diff!)
                var previousResults = await _db.Results.GetByRequestIdAsync(request.Id);
                var previousSnapshot = previousResults
                    .OrderByDescending(r => r.ExtractedAt)
                    .Select(r => !string.IsNullOrEmpty(r.ComparisonSnapshot) ? r.ComparisonSnapshot : r.Content)
                    .FirstOrDefault(s => !string.IsNullOrEmpty(s));

                if (!string.IsNullOrEmpty(previousSnapshot))
                {
                    diffText = GenerateDiff(previousSnapshot, comparableText);
                }
            }

            var displayContent = isFirstSuccess ? string.Empty : diffText;
            var description = isFirstSuccess
                ? $"Baseline established for {request.WebsiteUrl}."
                : BuildChangeSummary(request.WebsiteUrl, diffText);

            var result = new ExtractionResult
            {
                RequestId = request.Id,
                ResultType = isFirstSuccess ? "BASELINE" : "CHANGE_DETECTED",
                Title = isFirstSuccess ? "Initial Website Snapshot" : "Website Content Changed",
                Description = description,
                Content = displayContent,
                ComparisonSnapshot = comparableText,
                Link = request.WebsiteUrl,
                ExtractedAt = DateTime.UtcNow,
                IsNew = true,
                ConfidenceScore = 100,
                ExtractedData = JsonSerializer.Serialize(new
                {
                    status = isFirstSuccess ? "baseline" : "change_detected",
                    hash = currentHash
                })
            };
            await _db.Results.AddAsync(result);

            log.ResultsCount = 1;
            log.NewResultsCount = 1;
            log.Status = "SUCCESS";
            log.Notes = isFirstSuccess ? "Baseline established." : "Change detected and recorded.";
            return log;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Change detection failed for Request {RequestId}", request.Id);
            log.Status = "FAILED";
            log.ErrorMessage = ex.Message;
            log.ErrorStackTrace = ex.StackTrace;
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<TestResultPackage> TestRunAsync(
        ExtractionRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting TEST extraction run for {Url}, Type: {Type}", request.WebsiteUrl, request.Type);

        var package = new TestResultPackage
        {
            Request = request,
            Log = new ExecutionLog { StartTime = DateTime.UtcNow, Status = "TEST" }
        };

        try
        {
            var fetchResult = await _scraper.FetchHtmlWithMetadataAsync(request.WebsiteUrl, cancellationToken);
            package.Log.HttpStatusCode = fetchResult.StatusCode;
            package.Log.ResponseSizeBytes = System.Text.Encoding.UTF8.GetByteCount(fetchResult.Html);
            package.Trace.Add($"Fetched HTTP {fetchResult.StatusCode} ({package.Log.ResponseSizeBytes} bytes).");

            if (request.Type == RequestType.ChangeDetection)
            {
                return await TestRunChangeDetectionAsync(request, fetchResult.Html, package, cancellationToken);
            }

            return await TestRunAIAssistedExtractionAsync(request, fetchResult.Html, fetchResult.FinalUrl, package, cancellationToken);
        }
        catch (ScrapingFetchException sfe)
        {
            _logger.LogWarning("Test fetch blocked/failed for {Url} ({BlockKind}, HTTP {StatusCode}): {Message}",
                request.WebsiteUrl, sfe.BlockKind, sfe.HttpStatusCode, sfe.Message);
            package.Log.HttpStatusCode = sfe.HttpStatusCode;
            package.Log.Status = "FAILED";
            package.Log.ErrorMessage = sfe.Message;
            package.Trace.Add($"Blocked ({sfe.BlockKind}): {sfe.Message}");
            package.Log.EndTime = DateTime.UtcNow;
            return package;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Test extraction run failed for {Url}", request.WebsiteUrl);
            package.Log.Status = "FAILED";
            package.Log.ErrorMessage = ex.Message;
            package.Trace.Add($"Error: {ex.Message}");
            package.Log.EndTime = DateTime.UtcNow;
            return package;
        }
    }

    private async Task<TestResultPackage> TestRunAIAssistedExtractionAsync(
        ExtractionRequest request,
        string html,
        string baseUrl,
        TestResultPackage package,
        CancellationToken cancellationToken = default)
    {
        try
        {
            package.Workflow = await _gemini.GenerateWorkflowAsync(request, html, cancellationToken);

            var ruleResult = await _scraper.ApplyRulesAsync(html, package.Workflow, cancellationToken, baseUrl);
            package.Results = ruleResult.Results;
            package.Log.ContentHash = ruleResult.ContentHash;
            package.Log.FailedTool = ruleResult.FailedTool;
            package.Log.FailedStepIndex = ruleResult.FailedStepIndex;

            bool needsRecovery =
                (!string.IsNullOrEmpty(ruleResult.ErrorMessage) && ruleResult.FailedTool == "css_selector") ||
                (ruleResult.Results.Count == 0 && string.IsNullOrEmpty(ruleResult.ErrorMessage) && ruleResult.FailedTool == null);

            if (needsRecovery && package.Log.RetryCount < 1)
            {
                package.Log.RetryCount++;
                package.Log.ErrorMessage = ruleResult.ErrorMessage;
                package.Trace.Add(string.IsNullOrEmpty(ruleResult.ErrorMessage)
                    ? "CSS selector returned 0 results. Attempting 1 recovery with Gemini..."
                    : $"CSS selector failed ({ruleResult.ErrorMessage}). Attempting 1 recovery with Gemini...");

                try
                {
                    var tempRequest = new ExtractionRequest
                    {
                        WebsiteUrl = request.WebsiteUrl,
                        Description = request.Description
                    };
                    var recovered = await _gemini.RecoverWorkflowAsync(tempRequest, package.Workflow, package.Log, html, cancellationToken);
                    package.Workflow = recovered;

                    ruleResult = await _scraper.ApplyRulesAsync(html, recovered, cancellationToken, baseUrl);
                    package.Results = ruleResult.Results;
                    package.Log.ContentHash = ruleResult.ContentHash;
                    package.Log.FailedTool = ruleResult.FailedTool;
                    package.Log.FailedStepIndex = ruleResult.FailedStepIndex;

                    if (!string.IsNullOrEmpty(ruleResult.ErrorMessage))
                    {
                        package.Log.Status = "FAILED";
                        package.Log.ErrorMessage = ruleResult.ErrorMessage;
                        package.Trace.Add($"Recovery failed: {ruleResult.ErrorMessage}");
                        package.Log.EndTime = DateTime.UtcNow;
                        return package;
                    }

                    package.Trace.Add($"Recovery succeeded! Found {ruleResult.Results.Count} items.");
                }
                catch (Exception ex)
                {
                    package.Log.Status = "FAILED";
                    package.Log.ErrorMessage = $"Recovery attempt failed: {ex.Message}";
                    package.Trace.Add($"Recovery failed: {ex.Message}");
                    package.Log.EndTime = DateTime.UtcNow;
                    return package;
                }
            }
            else if (!string.IsNullOrEmpty(ruleResult.ErrorMessage))
            {
                package.Log.Status = "FAILED";
                package.Log.ErrorMessage = ruleResult.ErrorMessage;
                package.Trace.Add($"Tool '{ruleResult.FailedTool}' failed: {ruleResult.ErrorMessage}");
                package.Log.EndTime = DateTime.UtcNow;
                return package;
            }

            if (ruleResult.StoppedByTool)
                package.Trace.Add("Execution stopped by tool (e.g. change_detector).");

            package.Log.ResultsCount = package.Results.Count;
            if (package.Results.Count > 0)
            {
                package.Log.Status = "SUCCESS";
                package.Trace.Add($"Successfully extracted {package.Results.Count} items.");
            }
            else
            {
                package.Log.Status = "WARNING";
                package.Log.ErrorMessage = ZeroItemsWarningMessage;
                package.Trace.Add(ZeroItemsWarningMessage);
            }

            package.Log.EndTime = DateTime.UtcNow;
            return package;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Test AI-assisted extraction failed for {Url}", request.WebsiteUrl);
            package.Log.Status = "FAILED";
            package.Log.ErrorMessage = ex.Message;
            package.Trace.Add($"Error: {ex.Message}");
            package.Log.EndTime = DateTime.UtcNow;
            throw;
        }
    }

    private Task<TestResultPackage> TestRunChangeDetectionAsync(
        ExtractionRequest request,
        string html,
        TestResultPackage package,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var scopedHtml = ExtractScopedHtml(html, request.CssSelector);
            var comparableText = _gemini.ExtractComparableText(scopedHtml);
            var hash = WebScrapingService.ComputeHash(comparableText);

            package.Workflow = new ExtractionWorkflow
            {
                ExtractionRules = JsonSerializer.Serialize(new
                {
                    Pipeline = new[]
                    {
                        new
                        {
                            Tool = "change_detector",
                            Parameters = new
                            {
                                Mode = "text_hash",
                                ScopeSelector = request.CssSelector ?? "body"
                            }
                        }
                    },
                    Confidence = 100,
                    CanProcess = true
                }),
                ConfidenceScore = 100,
                IsActive = true
            };

            package.Log.ContentHash = hash;
            package.Trace.Add("Change detection prepared (newline-preserving text snapshot).");
            package.Trace.Add($"Content hash: {hash}");
            package.Results = new List<Dictionary<string, string>>
            {
                new()
                {
                    { "status", "baseline" },
                    { "title", "Initial Website Snapshot" },
                    { "description", $"Establishing baseline for {request.WebsiteUrl}. (Test Run)" },
                    { "content", comparableText.Length > 1000 ? comparableText[..1000] + "..." : comparableText }
                }
            };

            package.Log.ResultsCount = package.Results.Count;
            package.Log.Status = "SUCCESS";
            package.Log.EndTime = DateTime.UtcNow;
            return Task.FromResult(package);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Test change detection failed for {Url}", request.WebsiteUrl);
            package.Log.Status = "FAILED";
            package.Log.ErrorMessage = ex.Message;
            package.Trace.Add($"Error: {ex.Message}");
            package.Log.EndTime = DateTime.UtcNow;
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task CommitTestRunAsync(TestResultPackage package, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Committing test run results to database for {Url}, Type: {Type}", package.Request.WebsiteUrl, package.Request.Type);

        int requestId = await _db.Requests.AddAsync(package.Request);
        package.Request.Id = requestId;

        if (package.Request.Type != RequestType.ChangeDetection)
        {
            package.Workflow.RequestId = requestId;
            int workflowId = await _db.Workflows.AddAsync(package.Workflow);
            package.Workflow.Id = workflowId;

            int newCount = 0;
            var seenLinks = new HashSet<string>(StringComparer.Ordinal);
            var seenTitles = new HashSet<string>(StringComparer.Ordinal);

            foreach (var raw in package.Results)
            {
                var normalized = NormalizeExtractedItem(raw, package.Request.WebsiteUrl);
                var title = normalized.Title;
                var link = normalized.Link;

                bool isDuplicate = false;
                if (!string.IsNullOrEmpty(link))
                {
                    isDuplicate = !seenLinks.Add(link);
                }
                else if (!string.IsNullOrEmpty(title))
                {
                    isDuplicate = !seenTitles.Add(title);
                }

                var contentHtml = normalized.Content;
                var structuredBlocks = _viewBuilder.ParseHtml(contentHtml, package.Request.WebsiteUrl);
                var structuredContent = structuredBlocks.Any()
                    ? JsonSerializer.Serialize(structuredBlocks)
                    : null;

                var result = new ExtractionResult
                {
                    RequestId = requestId,
                    ResultType = "AI_EXTRACTED",
                    ExtractedData = JsonSerializer.Serialize(raw),
                    Title = title,
                    Description = normalized.Description,
                    Content = contentHtml,
                    StructuredContent = structuredContent,
                    Link = link,
                    ImageUrl = normalized.ImageUrl,
                    ExtractedAt = DateTime.UtcNow,
                    IsNew = !isDuplicate,
                    IsDuplicate = isDuplicate
                };
                await _db.Results.AddAsync(result);
                if (!isDuplicate)
                {
                    newCount++;
                }
            }

            package.Log.ResultsCount = package.Results.Count;
            package.Log.NewResultsCount = newCount;
        }

        package.Log.RequestId = requestId;
        await _db.Logs.AddAsync(package.Log);
    }

    /// <inheritdoc/>
    public async Task RecoverAsync(
        ExtractionRequest request,
        ExecutionLog failedLog,
        string? html = null,
        CancellationToken cancellationToken = default)
    {
        if (request.Id == 0)
        {
            _logger.LogWarning("Cannot recover: Request {RequestId} has not been saved yet.", request.Id);
            return;
        }

        var workflow = await _db.Workflows.GetActiveByRequestIdAsync(request.Id);
        if (workflow is null) return;

        failedLog.ErrorRecoveryTriggered = true;
        failedLog.RetryCount++;
        if (failedLog.Id > 0)
        {
            await _db.Logs.UpdateAsync(failedLog);
        }

        _logger.LogInformation("Triggering recovery for Request {RequestId}, workflow {WorkflowId}, attempt {Attempt}",
            request.Id, workflow.Id, failedLog.RetryCount);

        // Reuse already downloaded HTML to avoid double-fetching
        var targetHtml = html ?? await _scraper.FetchHtmlAsync(request.WebsiteUrl, cancellationToken);

        // Ask Gemini for a new valid workflow FIRST — never deactivate old workflow until the replacement is valid!
        var recovered = await _gemini.RecoverWorkflowAsync(request, workflow, failedLog, targetHtml, cancellationToken);
        recovered.RequestId = request.Id;
        recovered.IsActive = true;

        // Only deactivate previous workflow after recovery succeeded and passed validation
        if (workflow.Id > 0)
        {
            workflow.IsActive = false;
            workflow.LastErrorInfo = failedLog.ErrorMessage;
            workflow.UpdatedAt = DateTime.UtcNow;
            await _db.Workflows.UpdateAsync(workflow);
        }

        recovered.Id = await _db.Workflows.AddAsync(recovered);
        _logger.LogInformation("Recovery successful for Request {RequestId}. New workflow version: {Version}",
            request.Id, recovered.Version);
    }

    private string ExtractScopedHtml(string html, string? cssSelector)
    {
        if (string.IsNullOrWhiteSpace(cssSelector))
            return html;

        try
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            var node = doc.DocumentNode.QuerySelector(cssSelector);
            return node != null ? node.OuterHtml : html;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Invalid scope selector '{Selector}' for Change Detection; falling back to full document.", cssSelector);
            return html;
        }
    }

    /// <summary>
    /// Dynamically maps arbitrary Gemini-chosen field names (e.g. author/quote, title/price, heading/text)
    /// into normalized Title, Description, Content, Link and ImageUrl values for preview, storage and RSS export.
    /// </summary>
    public static NormalizedExtractedItem NormalizeExtractedItem(
        IDictionary<string, string>? raw,
        string? sourceUrl = null)
    {
        if (raw == null || raw.Count == 0)
            return new NormalizedExtractedItem(null, null, null, null, null);

        var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in raw)
        {
            if (!string.IsNullOrWhiteSpace(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value))
                lookup[kv.Key.Trim()] = kv.Value.Trim();
        }

        var link = FindFirst(lookup, LinkPreferredKeys).Value;
        var imageUrl = FindFirst(lookup, ImagePreferredKeys).Value;
        var content = FindFirst(lookup, ["content", "html"]).Value;

        // 1. Title: preferred keys first, otherwise first short non-URL text field
        var (titleKey, title) = FindFirst(lookup, TitlePreferredKeys);
        if (string.IsNullOrWhiteSpace(title))
        {
            var shortCandidate = lookup.FirstOrDefault(kv =>
                !NonTextKeys.Contains(kv.Key) &&
                !kv.Key.Equals("content", StringComparison.OrdinalIgnoreCase) &&
                !kv.Key.Equals("html", StringComparison.OrdinalIgnoreCase) &&
                kv.Value.Length <= 160);

            if (!string.IsNullOrWhiteSpace(shortCandidate.Value))
            {
                titleKey = shortCandidate.Key;
                title = shortCandidate.Value;
            }
            else
            {
                var anyTextCandidate = lookup.FirstOrDefault(kv => !NonTextKeys.Contains(kv.Key));
                if (!string.IsNullOrWhiteSpace(anyTextCandidate.Value))
                {
                    titleKey = anyTextCandidate.Key;
                    title = anyTextCandidate.Value.Length > 160
                        ? anyTextCandidate.Value[..157].TrimEnd() + "…"
                        : anyTextCandidate.Value;
                }
            }
        }

        // 2. Description: preferred keys first (skipping whatever was already used for Title)
        string? description = null;
        string? descriptionKey = null;
        foreach (var key in DescriptionPreferredKeys)
        {
            if (lookup.TryGetValue(key, out var val) &&
                !string.Equals(key, titleKey, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(val, title, StringComparison.Ordinal))
            {
                descriptionKey = key;
                description = val;
                break;
            }
        }

        // Fallback: combine all remaining non-empty non-URL fields (e.g. price, date, availability)
        if (string.IsNullOrWhiteSpace(description))
        {
            var extras = lookup
                .Where(kv =>
                    !NonTextKeys.Contains(kv.Key) &&
                    !string.Equals(kv.Key, titleKey, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(kv.Value, title, StringComparison.Ordinal))
                .Select(kv => kv.Value)
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (extras.Count > 0)
            {
                description = string.Join(" · ", extras);
            }
        }
        else if (!string.IsNullOrWhiteSpace(descriptionKey))
        {
            // Keep content-only duplicates neat: no change needed if description already filled
        }

        return new NormalizedExtractedItem(
            Title: string.IsNullOrWhiteSpace(title) ? null : title,
            Description: string.IsNullOrWhiteSpace(description) ? null : description,
            Content: string.IsNullOrWhiteSpace(content) ? null : content,
            Link: string.IsNullOrWhiteSpace(link) ? null : link,
            ImageUrl: string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl);
    }

    private static (string? Key, string? Value) FindFirst(
        IReadOnlyDictionary<string, string> lookup,
        IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            if (lookup.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val))
                return (key, val);
        }
        return (null, null);
    }

    private static string BuildChangeSummary(string url, string diffText)
    {
        if (string.IsNullOrWhiteSpace(diffText))
            return $"Changes were detected at {url}.";

        var preview = diffText.Length > 220 ? diffText[..220] + "..." : diffText;
        return $"Changes detected at {url}:\n{preview}";
    }

    /// <summary>
    /// Generates a readable multi-line Vorher/Nachher diff between two newline-preserving snapshots.
    /// </summary>
    public static string GenerateDiff(string oldContent, string newContent)
    {
        if (string.IsNullOrEmpty(oldContent) && string.IsNullOrEmpty(newContent))
            return string.Empty;

        var oldLines = (oldContent ?? string.Empty)
            .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None)
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrEmpty(l))
            .ToArray();

        var newLines = (newContent ?? string.Empty)
            .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None)
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrEmpty(l))
            .ToArray();

        var changes = new List<string>();
        int i = 0, j = 0;

        while ((i < oldLines.Length || j < newLines.Length) && changes.Count < 40)
        {
            if (i < oldLines.Length && j < newLines.Length && oldLines[i] == newLines[j])
            {
                i++;
                j++;
                continue;
            }

            // Look ahead slightly to align simple insertions or deletions cleanly
            int foundInNew = (i < oldLines.Length) ? Array.IndexOf(newLines, oldLines[i], j, Math.Min(5, newLines.Length - j)) : -1;
            int foundInOld = (j < newLines.Length) ? Array.IndexOf(oldLines, newLines[j], i, Math.Min(5, oldLines.Length - i)) : -1;

            if (foundInNew >= 0 && (foundInOld < 0 || (foundInNew - j) <= (foundInOld - i)))
            {
                while (j < foundInNew && changes.Count < 40)
                {
                    changes.Add($"Nachher: {newLines[j]}");
                    j++;
                }
            }
            else if (foundInOld >= 0)
            {
                while (i < foundInOld && changes.Count < 40)
                {
                    changes.Add($"Vorher: {oldLines[i]}");
                    i++;
                }
            }
            else
            {
                if (i < oldLines.Length)
                {
                    changes.Add($"Vorher: {oldLines[i]}");
                    i++;
                }
                if (j < newLines.Length && changes.Count < 40)
                {
                    changes.Add($"Nachher: {newLines[j]}");
                    j++;
                }
            }

            if (changes.Count > 0 && changes[^1] != string.Empty && changes.Count < 40)
                changes.Add(string.Empty);
        }

        return string.Join("\n", changes).Trim();
    }
}
