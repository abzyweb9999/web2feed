using AiApiApp.Models;
using Microsoft.Extensions.Logging;

namespace AiApiApp.Services;

/// <summary>
/// Service responsible for managing background extraction schedules.
/// </summary>
public interface ISchedulingService
{
    /// <summary>
    /// Checks all active requests and runs those that are due based on their schedule.
    /// </summary>
    Task RunDueExtractionsAsync(CancellationToken ct = default);

    /// <summary>
    /// Starts the background scheduling timer (useful while the app is in foreground).
    /// </summary>
    void Start();

    /// <summary>
    /// Stops the background scheduling timer.
    /// </summary>
    void Stop();
}

public class SchedulingService(
    IDatabaseService db,
    IExtractionService extractionService,
    ILogger<SchedulingService> logger) : ISchedulingService
{
    private static readonly TimeSpan FailedRetryBackoff = TimeSpan.FromHours(1);

    private readonly IDatabaseService _db = db;
    private readonly IExtractionService _extractionService = extractionService;
    private readonly ILogger<SchedulingService> _logger = logger;
    private readonly SemaphoreSlim _runLock = new(1, 1);
    private readonly object _timerLock = new();
    private Timer? _timer;

    public void Start()
    {
        lock (_timerLock)
        {
            _timer?.Dispose();
            _logger.LogInformation("Starting scheduling service timer.");
            // Check every 15 minutes
            _timer = new Timer(_ =>
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await RunDueExtractionsAsync();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Unhandled error in scheduled timer callback.");
                    }
                });
            }, null, TimeSpan.Zero, TimeSpan.FromMinutes(15));
        }
    }

    public void Stop()
    {
        lock (_timerLock)
        {
            _logger.LogInformation("Stopping scheduling service timer.");
            _timer?.Dispose();
            _timer = null;
        }
    }

    public async Task RunDueExtractionsAsync(CancellationToken ct = default)
    {
        if (!await _runLock.WaitAsync(0, ct))
            return;

        _logger.LogInformation("Checking for due extractions...");
        System.Diagnostics.Debug.WriteLine($"[SchedulingService] Checking for due extractions...");

        try
        {
            // Guarantee schema creation & migrations are finished before querying
            await _db.InitialiseAsync();

            var requests = await _db.Requests.GetAllAsync();
            var activeRequests = requests.Where(r => r.IsActive).ToList();
            System.Diagnostics.Debug.WriteLine($"[SchedulingService] Found {requests.Count} total requests, {activeRequests.Count} active.");

            foreach (var request in activeRequests)
            {
                if (ct.IsCancellationRequested) break;

                bool due = IsDue(request);
                System.Diagnostics.Debug.WriteLine($"[SchedulingService] Request {request.Id} (Schedule: {request.Schedule}, LastRun: {request.LastRun}, LastSuccessRun: {request.LastSuccessRun}): IsDue = {due}");

                if (due)
                {
                    _logger.LogInformation("Request {Id} is due. Running extraction...", request.Id);
                    await _extractionService.RunAsync(request, ct);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during scheduled extraction run.");
        }
        finally
        {
            _runLock.Release();
        }
    }

    private bool IsDue(ExtractionRequest request)
    {
        if (request.LastRun == null) return true;

        var now = DateTime.UtcNow;

        // If the most recent run failed, retry after a short backoff instead of waiting a full daily/weekly interval
        if (request.LastSuccessRun == null || request.LastRun.Value > request.LastSuccessRun.Value)
        {
            return (now - request.LastRun.Value) >= FailedRetryBackoff;
        }

        var diff = now - request.LastSuccessRun.Value;

        return request.Schedule.ToLowerInvariant() switch
        {
            "hourly" => diff.TotalHours >= 1,
            "daily" => diff.TotalDays >= 1,
            "weekly" => diff.TotalDays >= 7,
            _ => false // Default to false for custom/unrecognized schedules
        };
    }
}
