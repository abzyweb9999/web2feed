using AiApiApp.Models;

namespace AiApiApp.Services;

/// <summary>
/// Orchestrates the full extraction lifecycle for a single ExtractionRequest:
///   1. Fetch HTML via WebScrapingService
///   2. Ask GeminiService for extraction rules (if none exist yet)
///   3. Apply rules to HTML
///   4. Persist results and an ExecutionLog via DatabaseService
///   5. Trigger error-recovery if extraction fails
/// Phase 1: skeleton wired to real dependencies.
/// Phases 2–4 will fill in the AI and HTML parsing bodies.
/// </summary>
public interface IExtractionService
{
    /// <summary>Runs the full extraction pipeline for the given request.</summary>
    Task<ExecutionLog> RunAsync(ExtractionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Manually triggers error-recovery: asks Gemini to update the workflow.</summary>
    Task RecoverAsync(ExtractionRequest request, ExecutionLog failedLog, CancellationToken cancellationToken = default);
}

/// <inheritdoc/>
public class ExtractionService(
    IDatabaseService db,
    IWebScrapingService scraper,
    IGeminiIntegrationService gemini) : IExtractionService
{
    private readonly IDatabaseService _db = db;
    private readonly IWebScrapingService _scraper = scraper;
    private readonly IGeminiIntegrationService _gemini = gemini;

    /// <inheritdoc/>
    public async Task<ExecutionLog> RunAsync(
        ExtractionRequest request,
        CancellationToken cancellationToken = default)
    {
        var log = new ExecutionLog
        {
            RequestId = request.Id,
            StartTime = DateTime.UtcNow,
            IsScheduled = true
        };

        try
        {
            // 1. Fetch HTML
            var html = await _scraper.FetchHtmlAsync(request.WebsiteUrl, cancellationToken);
            log.ResponseSizeBytes = System.Text.Encoding.UTF8.GetByteCount(html);

            // 2. Ensure we have extraction rules
            var workflow = await _db.Workflows.GetActiveByRequestIdAsync(request.Id);
            if (workflow is null)
            {
                // Phase 2: generate rules via Gemini
                workflow = await _gemini.GenerateWorkflowAsync(request, html, cancellationToken);
                await _db.Workflows.AddAsync(workflow);
            }

            // 3. Apply rules
            var rawResults = await _scraper.ApplyRulesAsync(html, workflow, cancellationToken);

            // 4. Persist results
            int newCount = 0;
            foreach (var raw in rawResults)
            {
                var result = new ExtractionResult
                {
                    RequestId = request.Id,
                    ExtractedData = System.Text.Json.JsonSerializer.Serialize(raw),
                    Title = raw.GetValueOrDefault("title"),
                    Description = raw.GetValueOrDefault("description"),
                    Content = raw.GetValueOrDefault("content"),
                    Link = raw.GetValueOrDefault("link"),
                    ImageUrl = raw.GetValueOrDefault("image"),
                    ExtractedAt = DateTime.UtcNow,
                    IsNew = true
                };
                await _db.Results.AddAsync(result);
                newCount++;
            }

            log.ResultsCount = rawResults.Count;
            log.NewResultsCount = newCount;
            log.Status = "SUCCESS";
        }
        catch (Exception ex)
        {
            log.Status = "FAILED";
            log.ErrorMessage = ex.Message;
            log.ErrorStackTrace = ex.StackTrace;
        }
        finally
        {
            log.EndTime = DateTime.UtcNow;
            await _db.Logs.AddAsync(log);

            // Update last run timestamp on the request
            request.LastRun = log.EndTime;
            await _db.Requests.UpdateAsync(request);
        }

        return log;
    }

    /// <inheritdoc/>
    public async Task RecoverAsync(
        ExtractionRequest request,
        ExecutionLog failedLog,
        CancellationToken cancellationToken = default)
    {
        var workflow = await _db.Workflows.GetActiveByRequestIdAsync(request.Id);
        if (workflow is null) return;

        // Deactivate the broken workflow
        workflow.IsActive = false;
        workflow.LastErrorInfo = failedLog.ErrorMessage;
        await _db.Workflows.UpdateAsync(workflow);

        // Ask Gemini for an updated workflow (Phase 2 will implement this)
        var html = await _scraper.FetchHtmlAsync(request.WebsiteUrl, cancellationToken);
        var recovered = await _gemini.RecoverWorkflowAsync(request, workflow, failedLog, html, cancellationToken);
        await _db.Workflows.AddAsync(recovered);
    }
}
