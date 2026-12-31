using AiApiApp.Models;
using Microsoft.Extensions.Logging;

namespace AiApiApp.Services;

/// <summary>
/// Orchestrates the full extraction lifecycle for a single ExtractionRequest.
/// </summary>
public interface IExtractionService
{
    /// <summary>Runs the full extraction pipeline for the given request and persists results.</summary>
    Task<ExecutionLog> RunAsync(ExtractionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Manually triggers error-recovery: asks Gemini to update the workflow.</summary>
    Task RecoverAsync(ExtractionRequest request, ExecutionLog failedLog, CancellationToken cancellationToken = default);

    /// <summary>Runs the full extraction pipeline WITHOUT persisting to the database.</summary>
    Task<TestResultPackage> TestRunAsync(ExtractionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Persists a successful test run package to the database.</summary>
    Task CommitTestRunAsync(TestResultPackage package, CancellationToken cancellationToken = default);
}

/// <inheritdoc/>
public class ExtractionService : IExtractionService
{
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
        System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAsync] Starting extraction run");
        System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAsync] Request object: Id={request?.Id}, Url={request?.WebsiteUrl}, Type={request.Type}");

        _logger.LogInformation("Starting extraction run for Request {RequestId}, Type: {Type}", request.Id, request.Type);

        var log = new ExecutionLog
        {
            RequestId = request.Id,
            StartTime = DateTime.UtcNow,
            IsScheduled = true
        };

        System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAsync] Created ExecutionLog with RequestId={log.RequestId}");

        try
        {
            // 1. Fetch HTML
            var html = await _scraper.FetchHtmlAsync(request.WebsiteUrl, cancellationToken);
            log.ResponseSizeBytes = System.Text.Encoding.UTF8.GetByteCount(html);

            // 2. Branch based on request type
            if (request.Type == RequestType.ChangeDetection)
            {
                return await RunChangeDetectionAsync(request, html, log, cancellationToken);
            }
            else
            {
                return await RunAIAssistedExtractionAsync(request, html, log, cancellationToken);
            }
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
            await _db.Logs.AddAsync(log);
            request.LastRun = log.EndTime;
            await _db.Requests.UpdateAsync(request);
        }
    }

    private async Task<ExecutionLog> RunAIAssistedExtractionAsync(
        ExtractionRequest request,
        string html,
        ExecutionLog log,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 2. Ensure we have extraction rules
            var workflow = await _db.Workflows.GetActiveByRequestIdAsync(request.Id);
            System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAIAssistedExtractionAsync] GetActiveByRequestIdAsync returned: workflow={workflow?.Id ?? 0}, requestId={request.Id}");

            if (workflow is null)
            {
                System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAIAssistedExtractionAsync] No active workflow found for Request {request.Id}. Generating new one.");
                _logger.LogInformation("No active workflow found for Request {RequestId}. Generating new one.", request.Id);
                workflow = await _gemini.GenerateWorkflowAsync(request, html, cancellationToken);
                System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAIAssistedExtractionAsync] Generated workflow, now saving to database");
                workflow.Id = await _db.Workflows.AddAsync(workflow);
                System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAIAssistedExtractionAsync] Workflow saved with ID: {workflow.Id}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAIAssistedExtractionAsync] Using existing workflow with ID: {workflow.Id}");
            }

            // 3. Apply rules
            var ruleResult = await _scraper.ApplyRulesAsync(html, workflow, cancellationToken);
            log.ContentHash = ruleResult.ContentHash;
            log.FailedTool = ruleResult.FailedTool;
            log.FailedStepIndex = ruleResult.FailedStepIndex;
            System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAIAssistedExtractionAsync] Applied rules. Results count: {ruleResult.Results.Count}, ErrorMessage: '{ruleResult.ErrorMessage}', FailedTool: '{ruleResult.FailedTool}'");

            if (!string.IsNullOrEmpty(ruleResult.ErrorMessage))
            {
                log.Status = "FAILED";
                log.ErrorMessage = ruleResult.ErrorMessage;

                // Attempt recovery when CSS selector fails (only if request is persisted)
                if (ruleResult.FailedTool == "css_selector" && log.RetryCount < 3 && request.Id > 0)
                {
                    _logger.LogWarning("CSS selector failed for Request {RequestId}. Attempting recovery...", request.Id);
                    try
                    {
                        await RecoverAsync(request, log, cancellationToken);
                        _logger.LogInformation("Recovery triggered for Request {RequestId}. Retrying extraction...", request.Id);

                        // Re-fetch workflow after recovery
                        workflow = await _db.Workflows.GetActiveByRequestIdAsync(request.Id);
                        if (workflow != null)
                        {
                            ruleResult = await _scraper.ApplyRulesAsync(html, workflow, cancellationToken);
                            log.ContentHash = ruleResult.ContentHash;
                            log.FailedTool = ruleResult.FailedTool;
                            log.FailedStepIndex = ruleResult.FailedStepIndex;

                            if (string.IsNullOrEmpty(ruleResult.ErrorMessage))
                            {
                                _logger.LogInformation("Recovery successful. Continuing extraction...");
                                // Continue with extracted data
                            }
                            else
                            {
                                _logger.LogError("Recovery failed. Error: {Error}", ruleResult.ErrorMessage);
                                log.Status = "FAILED";
                                log.ErrorMessage = ruleResult.ErrorMessage;
                                return log;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Recovery attempt failed for Request {RequestId}", request.Id);
                        log.ErrorMessage = $"Recovery attempt failed: {ex.Message}";
                        log.Status = "FAILED";
                        return log;
                    }
                }
                else
                {
                    return log;
                }
            }

            // Detect CSS selector silently returning zero results (only attempt recovery if request is persisted)
            if (ruleResult.Results.Count == 0 &&
                string.IsNullOrEmpty(ruleResult.ErrorMessage) &&
                ruleResult.FailedTool == null &&
                log.RetryCount < 3 &&
                request.Id > 0)
            {
                _logger.LogWarning("CSS selector returned 0 results for Request {RequestId}. Attempting recovery...", request.Id);
                try
                {
                    await RecoverAsync(request, log, cancellationToken);
                    _logger.LogInformation("Recovery triggered for Request {RequestId}. Retrying extraction...", request.Id);

                    // Re-fetch workflow after recovery
                    workflow = await _db.Workflows.GetActiveByRequestIdAsync(request.Id);
                    if (workflow != null)
                    {
                        ruleResult = await _scraper.ApplyRulesAsync(html, workflow, cancellationToken);
                        log.ContentHash = ruleResult.ContentHash;
                        log.FailedTool = ruleResult.FailedTool;
                        log.FailedStepIndex = ruleResult.FailedStepIndex;

                        if (!string.IsNullOrEmpty(ruleResult.ErrorMessage))
                        {
                            _logger.LogError("Recovery failed. Error: {Error}", ruleResult.ErrorMessage);
                            log.Status = "FAILED";
                            log.ErrorMessage = ruleResult.ErrorMessage;
                            return log;
                        }

                        if (ruleResult.Results.Count == 0)
                        {
                            _logger.LogWarning("Recovery produced 0 results again for Request {RequestId}. Continuing anyway.", request.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Recovery attempt failed for Request {RequestId}", request.Id);
                    log.ErrorMessage = $"Recovery attempt failed: {ex.Message}";
                    log.Status = "FAILED";
                    return log;
                }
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
            System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAIAssistedExtractionAsync] Persisting {ruleResult.Results.Count} results to DB for Request {request.Id}...");
            int newCount = 0;
            foreach (var raw in ruleResult.Results)
            {
                var title = raw.GetValueOrDefault("title");
                var link = raw.GetValueOrDefault("link");

                bool isDuplicate = false;
                if (!string.IsNullOrEmpty(link))
                {
                    isDuplicate = existingResults.Any(r => r.Link == link);
                }
                else if (!string.IsNullOrEmpty(title))
                {
                    isDuplicate = existingResults.Any(r => r.Title == title);
                }

                System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAIAssistedExtractionAsync] Processing result: Title='{title}', Link='{link}', IsDuplicate={isDuplicate}");

                var contentHtml = raw.GetValueOrDefault("content");
                var structuredBlocks = _viewBuilder.ParseHtml(contentHtml, request.WebsiteUrl);
                var structuredContent = structuredBlocks.Any() 
                    ? System.Text.Json.JsonSerializer.Serialize(structuredBlocks) 
                    : null;

                var result = new ExtractionResult
                {
                    RequestId = request.Id,
                    ResultType = "AI_EXTRACTED",
                    ExtractedData = System.Text.Json.JsonSerializer.Serialize(raw),
                    Title = title,
                    Description = raw.GetValueOrDefault("description"),
                    Content = contentHtml,
                    StructuredContent = structuredContent,
                    Link = link,
                    ImageUrl = raw.GetValueOrDefault("image"),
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

            log.ResultsCount = ruleResult.Results.Count;
            log.NewResultsCount = newCount;
            log.Status = "SUCCESS";
            System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunAIAssistedExtractionAsync] Successfully persisted {newCount} new results.");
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
            // 1. Clean HTML using Gemini's cleanup logic
            var cleanedHtml = _gemini.CleanHtml(html);

            // 2. Construct minimal workflow with change_detector tool
            var workflow = new ExtractionWorkflow
            {
                RequestId = request.Id,
                ExtractionRules = System.Text.Json.JsonSerializer.Serialize(new
                {
                    Pipeline = new[]
                    {
                        new
                        {
                            Tool = "change_detector",
                            Parameters = new
                            {
                                Mode = "hash",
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

            // 3. Apply rules to detect changes
            var ruleResult = await _scraper.ApplyRulesAsync(cleanedHtml, workflow, cancellationToken);
            log.ContentHash = ruleResult.ContentHash;

            System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunChangeDetectionAsync] Change detection completed. HasChanged: {!ruleResult.StoppedByTool}");

            if (ruleResult.StoppedByTool)
            {
                _logger.LogInformation("No changes detected for Request {RequestId}.", request.Id);
                log.Status = "SUCCESS";
                log.Notes = "No changes detected.";
                return log;
            }

            // 4. Determine if this is the first run (baseline) or a change
            var logs = await _db.Logs.GetByRequestIdAsync(request.Id);
            bool isFirstSuccess = !logs.Any(l => l.Status == "SUCCESS" && l.Id != log.Id);

            _logger.LogInformation("Changes detected for Request {RequestId}. Creating result entry. IsFirstSuccess: {IsFirstSuccess}", request.Id, isFirstSuccess);

            string contentForResult = "";
            if (!isFirstSuccess)
            {
                // For CHANGE_DETECTED entries, generate diff against previous baseline
                var previousResults = await _db.Results.GetByRequestIdAsync(request.Id);
                var lastContent = previousResults
                    .OrderByDescending(r => r.ExtractedAt)
                    .FirstOrDefault()?.Content;

                if (!string.IsNullOrEmpty(lastContent))
                {
                    contentForResult = GenerateDiff(lastContent, cleanedHtml);
                }
            }

            var structuredBlocks = _viewBuilder.ParseHtml(contentForResult, request.WebsiteUrl);
            var structuredContent = structuredBlocks.Any()
                ? System.Text.Json.JsonSerializer.Serialize(structuredBlocks)
                : null;

            var result = new ExtractionResult
            {
                RequestId = request.Id,
                ResultType = isFirstSuccess ? "BASELINE" : "CHANGE_DETECTED",
                Title = isFirstSuccess ? "Initial Website Snapshot" : "Website Content Changed",
                Description = isFirstSuccess
                    ? $"Baseline established for {request.WebsiteUrl}."
                    : $"Changes were detected at {request.WebsiteUrl}.",
                Content = isFirstSuccess ? "" : contentForResult,
                StructuredContent = structuredContent,
                ExtractedAt = DateTime.UtcNow,
                IsNew = true,
                ConfidenceScore = 100,
                ExtractedData = System.Text.Json.JsonSerializer.Serialize(new { status = isFirstSuccess ? "baseline" : "change_detected", hash = ruleResult.ContentHash })
            };
            await _db.Results.AddAsync(result);

            log.ResultsCount = 1;
            log.NewResultsCount = 1;
            log.Status = "SUCCESS";
            log.Notes = isFirstSuccess ? "Baseline established." : "Change detected and recorded.";

            System.Diagnostics.Debug.WriteLine($"[ExtractionService.RunChangeDetectionAsync] Change detection result persisted.");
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

        var package = new TestResultPackage { Request = request };
        package.Log = new ExecutionLog { StartTime = DateTime.UtcNow, Status = "TEST" };

        try
        {
            // 1. Fetch HTML
            var html = await _scraper.FetchHtmlAsync(request.WebsiteUrl, cancellationToken);
            package.Log.ResponseSizeBytes = System.Text.Encoding.UTF8.GetByteCount(html);

            // 2. Branch based on request type
            if (request.Type == RequestType.ChangeDetection)
            {
                return await TestRunChangeDetectionAsync(request, html, package, cancellationToken);
            }
            else
            {
                return await TestRunAIAssistedExtractionAsync(request, html, package, cancellationToken);
            }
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
        TestResultPackage package,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 2. Generate workflow (always generate for test)
            package.Workflow = await _gemini.GenerateWorkflowAsync(request, html, cancellationToken);

            // 3. Apply rules
            var ruleResult = await _scraper.ApplyRulesAsync(html, package.Workflow, cancellationToken);
            package.Results = ruleResult.Results;
            package.Log.ContentHash = ruleResult.ContentHash;
            package.Log.FailedTool = ruleResult.FailedTool;
            package.Log.FailedStepIndex = ruleResult.FailedStepIndex;

            if (!string.IsNullOrEmpty(ruleResult.ErrorMessage))
            {
                package.Log.Status = "FAILED";
                package.Log.ErrorMessage = ruleResult.ErrorMessage;
                package.Trace.Add($"Tool '{ruleResult.FailedTool}' failed: {ruleResult.ErrorMessage}");

                // Attempt recovery when CSS selector fails
                if (ruleResult.FailedTool == "css_selector" && package.Log.RetryCount < 3)
                {
                    _logger.LogWarning("CSS selector failed during test. Attempting recovery...");
                    package.Trace.Add("CSS selector failed. Attempting recovery with Gemini...");
                    try
                    {
                        var tempRequest = new ExtractionRequest
                        {
                            WebsiteUrl = request.WebsiteUrl,
                            Description = request.Description
                        };
                        var recovered = await _gemini.RecoverWorkflowAsync(tempRequest, package.Workflow, package.Log, html, cancellationToken);
                        package.Workflow = recovered;
                        package.Trace.Add("Recovery successful. Retrying extraction...");

                        ruleResult = await _scraper.ApplyRulesAsync(html, recovered, cancellationToken);
                        package.Results = ruleResult.Results;
                        package.Log.ContentHash = ruleResult.ContentHash;
                        package.Log.FailedTool = ruleResult.FailedTool;
                        package.Log.FailedStepIndex = ruleResult.FailedStepIndex;

                        if (string.IsNullOrEmpty(ruleResult.ErrorMessage))
                        {
                            _logger.LogInformation("Recovery successful for test run.");
                            package.Trace.Add("Recovery succeeded. Continuing with extracted data.");
                        }
                        else
                        {
                            _logger.LogError("Recovery failed. Error: {Error}", ruleResult.ErrorMessage);
                            package.Log.ErrorMessage = ruleResult.ErrorMessage;
                            package.Log.EndTime = DateTime.UtcNow;
                            return package;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Recovery attempt failed during test");
                        package.Log.ErrorMessage = $"Recovery attempt failed: {ex.Message}";
                        package.Trace.Add($"Recovery failed: {ex.Message}");
                        package.Log.EndTime = DateTime.UtcNow;
                        return package;
                    }
                }
                else
                {
                    package.Log.EndTime = DateTime.UtcNow;
                    return package;
                }
            }

            // Detect CSS selector silently returning zero results
            if (ruleResult.Results.Count == 0 &&
                string.IsNullOrEmpty(ruleResult.ErrorMessage) &&
                ruleResult.FailedTool == null &&
                package.Log.RetryCount < 3)
            {
                _logger.LogWarning("CSS selector returned 0 results during test. Attempting recovery...");
                package.Trace.Add("CSS selector returned 0 results. Attempting recovery with Gemini...");
                try
                {
                    var tempRequest = new ExtractionRequest
                    {
                        WebsiteUrl = request.WebsiteUrl,
                        Description = request.Description
                    };
                    var recovered = await _gemini.RecoverWorkflowAsync(tempRequest, package.Workflow, package.Log, html, cancellationToken);
                    package.Workflow = recovered;
                    package.Trace.Add("Recovery successful. Retrying extraction...");

                    ruleResult = await _scraper.ApplyRulesAsync(html, recovered, cancellationToken);
                    package.Results = ruleResult.Results;
                    package.Log.ContentHash = ruleResult.ContentHash;
                    package.Log.FailedTool = ruleResult.FailedTool;
                    package.Log.FailedStepIndex = ruleResult.FailedStepIndex;

                    if (!string.IsNullOrEmpty(ruleResult.ErrorMessage))
                    {
                        _logger.LogError("Recovery failed. Error: {Error}", ruleResult.ErrorMessage);
                        package.Log.ErrorMessage = ruleResult.ErrorMessage;
                        package.Log.EndTime = DateTime.UtcNow;
                        return package;
                    }

                    if (ruleResult.Results.Count == 0)
                    {
                        _logger.LogWarning("Recovery produced 0 results again. Continuing anyway.");
                        package.Trace.Add("Recovery produced 0 results. Continuing with empty set.");
                    }
                    else
                    {
                        package.Trace.Add($"Recovery succeeded! Found {ruleResult.Results.Count} items.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Recovery attempt failed during test");
                    package.Log.ErrorMessage = $"Recovery attempt failed: {ex.Message}";
                    package.Trace.Add($"Recovery failed: {ex.Message}");
                    package.Log.EndTime = DateTime.UtcNow;
                    return package;
                }
            }

            if (ruleResult.StoppedByTool)
            {
                package.Trace.Add("Execution stopped by tool (e.g. change_detector).");
            }

            package.Log.ResultsCount = package.Results.Count;
            package.Log.Status = "SUCCESS";

            if (package.Results.Count > 0)
            {
                package.Trace.Add($"Successfully extracted {package.Results.Count} items.");
            }
            else
            {
                package.Trace.Add("No items were extracted. The AI might need better instructions or the selectors might be incorrect.");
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

    private async Task<TestResultPackage> TestRunChangeDetectionAsync(
        ExtractionRequest request,
        string html,
        TestResultPackage package,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Clean HTML using Gemini's cleanup logic
            var cleanedHtml = _gemini.CleanHtml(html);

            // 2. Construct minimal workflow with change_detector tool
            package.Workflow = new ExtractionWorkflow
            {
                ExtractionRules = System.Text.Json.JsonSerializer.Serialize(new
                {
                    Pipeline = new[]
                    {
                        new
                        {
                            Tool = "change_detector",
                            Parameters = new
                            {
                                Mode = "hash",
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

            // 3. Apply rules to detect changes
            var ruleResult = await _scraper.ApplyRulesAsync(cleanedHtml, package.Workflow, cancellationToken);
            package.Log.ContentHash = ruleResult.ContentHash;

            package.Trace.Add("Change detection prepared. In production, this will run on a schedule to detect changes.");
            package.Trace.Add($"Content hash: {ruleResult.ContentHash}");

            if (ruleResult.StoppedByTool)
            {
                package.Trace.Add("Change detector ready. First run will establish baseline.");
                package.Results = new List<Dictionary<string, string>>();
            }
            else
            {
                package.Trace.Add("Change detected! First run would store baseline.");
                package.Results = new List<Dictionary<string, string>>
                {
                    new Dictionary<string, string> 
                    { 
                        { "status", "baseline" },
                        { "title", "Initial Website Snapshot" },
                        { "description", $"Establishing baseline for {request.WebsiteUrl}. (Test Run)" },
                        { "content", cleanedHtml }
                    }
                };
            }

            package.Log.ResultsCount = package.Results.Count;
            package.Log.Status = "SUCCESS";
            package.Log.EndTime = DateTime.UtcNow;
            return package;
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

        // 1. Save Request
        int requestId = await _db.Requests.AddAsync(package.Request);
        package.Request.Id = requestId;

        // 2. For ChangeDetection, we don't need to save workflow yet (will be constructed on-the-fly)
        // For AIAssistedExtraction, save the generated workflow
        if (package.Request.Type == RequestType.ChangeDetection)
        {
            _logger.LogInformation("Request {RequestId} is ChangeDetection type - workflow will be generated during scheduled runs.", requestId);
        }
        else
        {
            package.Workflow.RequestId = requestId;
            int workflowId = await _db.Workflows.AddAsync(package.Workflow);
            package.Workflow.Id = workflowId;
        }

        // 3. Save Results (only for AI-assisted extraction, not for change detection)
        // For ChangeDetection, BASELINE entry will be created on first actual run
        if (package.Request.Type != RequestType.ChangeDetection)
        {
            foreach (var raw in package.Results)
            {
                var contentHtml = raw.GetValueOrDefault("content");
                var structuredBlocks = _viewBuilder.ParseHtml(contentHtml, package.Request.WebsiteUrl);
                var structuredContent = structuredBlocks.Any() 
                    ? System.Text.Json.JsonSerializer.Serialize(structuredBlocks) 
                    : null;
                var result = new ExtractionResult
                {
                    RequestId = requestId,
                    ResultType = "AI_EXTRACTED",
                    ExtractedData = System.Text.Json.JsonSerializer.Serialize(raw),
                    Title = raw.GetValueOrDefault("title"),
                    Description = raw.GetValueOrDefault("description"),
                    Content = contentHtml,
                    StructuredContent = structuredContent,
                    Link = raw.GetValueOrDefault("link"),
                    ImageUrl = raw.GetValueOrDefault("image"),
                    ExtractedAt = DateTime.UtcNow,
                    IsNew = true
                };
                await _db.Results.AddAsync(result);
            }
        }

        // 4. Save Log
        package.Log.RequestId = requestId;
        await _db.Logs.AddAsync(package.Log);

        _logger.LogInformation("Committed Request {RequestId} with type {Type}.", requestId, package.Request.Type);
    }

    /// <inheritdoc/>
    public async Task RecoverAsync(
        ExtractionRequest request,
        ExecutionLog failedLog,
        CancellationToken cancellationToken = default)
    {
        // Skip recovery if request hasn't been persisted yet (test flow)
        if (request.Id == 0)
        {
            _logger.LogWarning("Cannot recover: Request {RequestId} has not been saved yet.", request.Id);
            return;
        }

        var workflow = await _db.Workflows.GetActiveByRequestIdAsync(request.Id);
        if (workflow is null) return;

        // Only deactivate if workflow has been persisted (has a PK)
        if (workflow.Id > 0)
        {
            workflow.IsActive = false;
            workflow.LastErrorInfo = failedLog.ErrorMessage;
            await _db.Workflows.UpdateAsync(workflow);
        }

        // Update log to indicate recovery attempt
        if (failedLog.Id > 0)
        {
            failedLog.ErrorRecoveryTriggered = true;
            failedLog.RetryCount++;
            await _db.Logs.UpdateAsync(failedLog);
        }
        else
        {
            failedLog.ErrorRecoveryTriggered = true;
            failedLog.RetryCount++;
        }

        _logger.LogInformation("Triggering recovery for Request {RequestId}, failed workflow {WorkflowId}, attempt {Attempt}",
            request.Id, workflow.Id, failedLog.RetryCount);

        try
        {
            // Ask Gemini for an updated workflow
            var html = await _scraper.FetchHtmlAsync(request.WebsiteUrl, cancellationToken);
            var recovered = await _gemini.RecoverWorkflowAsync(request, workflow, failedLog, html, cancellationToken);
            await _db.Workflows.AddAsync(recovered);

            _logger.LogInformation("Recovery successful for Request {RequestId}. New workflow version: {Version}",
                request.Id, recovered.Version);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Recovery failed for Request {RequestId}", request.Id);
            throw;
        }
    }

    private string GenerateDiff(string oldContent, string newContent)
    {
        if (string.IsNullOrEmpty(oldContent) || string.IsNullOrEmpty(newContent))
            return "";

        var oldLines = oldContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        var newLines = newContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

        var changes = new List<string>();
        int maxLines = Math.Max(oldLines.Length, newLines.Length);

        for (int i = 0; i < maxLines; i++)
        {
            var oldLine = i < oldLines.Length ? oldLines[i].Trim() : "";
            var newLine = i < newLines.Length ? newLines[i].Trim() : "";

            if (oldLine != newLine && (!string.IsNullOrEmpty(oldLine) || !string.IsNullOrEmpty(newLine)))
            {
                if (!string.IsNullOrEmpty(oldLine))
                    changes.Add($"Vorher: {oldLine}");
                if (!string.IsNullOrEmpty(newLine))
                    changes.Add($"Nachher: {newLine}");
                changes.Add("");
            }

            if (changes.Count > 30)
                break;
        }

        return string.Join("\n", changes);
    }
}
