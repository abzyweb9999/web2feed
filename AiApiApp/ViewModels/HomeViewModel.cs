using System.Collections.ObjectModel;
using System.Windows.Input;
using AiApiApp.Services;

namespace AiApiApp.ViewModels;

/// <summary>
/// Display model for a single entry in the dashboard's Recent Activity list.
/// </summary>
public sealed class DashboardActivityItem
{
    public Color ActivityTypeColor { get; init; } = Color.FromArgb("#9E9E9E");
    public string Description { get; init; } = string.Empty;
    public string Details { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
}

/// <summary>
/// ViewModel for the Dashboard (HomePage) — computes KPIs and recent execution logs.
/// </summary>
public class HomeViewModel : BaseViewModel
{
    private readonly IDatabaseService _db;

    private int _totalRequests;
    private int _activeRequests;
    private int _totalResults;
    private double _successRate;
    private ObservableCollection<DashboardActivityItem> _recentActivity = [];
    private DateTime? _lastSyncTime;

    public HomeViewModel(IDatabaseService db)
    {
        _db = db;
        Title = "Dashboard";

        LoadDashboardCommand = new Command(async () => await LoadDashboardAsync());
    }

    public int TotalRequests
    {
        get => _totalRequests;
        set => SetProperty(ref _totalRequests, value);
    }

    public int ActiveRequests
    {
        get => _activeRequests;
        set => SetProperty(ref _activeRequests, value);
    }

    public int TotalResults
    {
        get => _totalResults;
        set => SetProperty(ref _totalResults, value);
    }

    public double SuccessRate
    {
        get => _successRate;
        set => SetProperty(ref _successRate, value);
    }

    public ObservableCollection<DashboardActivityItem> RecentActivity
    {
        get => _recentActivity;
        set
        {
            if (SetProperty(ref _recentActivity, value))
                OnPropertyChanged(nameof(IsActivityEmpty));
        }
    }

    public bool IsActivityEmpty => RecentActivity.Count == 0;

    public DateTime? LastSyncTime
    {
        get => _lastSyncTime;
        set => SetProperty(ref _lastSyncTime, value);
    }

    public ICommand LoadDashboardCommand { get; }

    public async Task LoadDashboardAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ClearError();

        try
        {
            await _db.InitialiseAsync();

            var requests = await _db.Requests.GetAllAsync();
            var results = await _db.Results.GetAllAsync();
            var logs = await _db.Logs.GetAllAsync();

            TotalRequests = requests.Count;
            ActiveRequests = requests.Count(r => r.IsActive);
            TotalResults = results.Count(r => !r.IsDuplicate);

            SuccessRate = logs.Count == 0
                ? 0.0
                : logs.Count(l => string.Equals(l.Status, "SUCCESS", StringComparison.OrdinalIgnoreCase))
                  * 100.0 / logs.Count;

            var requestsById = requests.ToDictionary(r => r.Id, r => r.WebsiteUrl);
            var orderedLogs = logs.OrderByDescending(l => l.EndTime).ToList();

            LastSyncTime = orderedLogs.Count > 0
                ? orderedLogs[0].EndTime.ToLocalTime()
                : null;

            var activityItems = orderedLogs
                .Take(5)
                .Select(log =>
                {
                    var label = requestsById.TryGetValue(log.RequestId, out var url) && !string.IsNullOrWhiteSpace(url)
                        ? url
                        : $"Request #{log.RequestId}";

                    var details = (string.Equals(log.Status, "FAILED", StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(log.Status, "WARNING", StringComparison.OrdinalIgnoreCase))
                                  && !string.IsNullOrWhiteSpace(log.ErrorMessage)
                        ? log.ErrorMessage!
                        : $"{log.ResultsCount} result(s) ({log.NewResultsCount} new)";

                    return new DashboardActivityItem
                    {
                        ActivityTypeColor = MapStatusColor(log.Status),
                        Description = $"{label} — {log.Status}",
                        Details = details,
                        Timestamp = log.EndTime.ToLocalTime()
                    };
                });

            RecentActivity = new ObservableCollection<DashboardActivityItem>(activityItems);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load dashboard: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static Color MapStatusColor(string? status) =>
        status?.ToUpperInvariant() switch
        {
            "SUCCESS" => Color.FromArgb("#4CAF50"),
            "FAILED"  => Color.FromArgb("#F44336"),
            "PARTIAL" => Color.FromArgb("#FF9800"),
            "WARNING" => Color.FromArgb("#FF9800"),
            _         => Color.FromArgb("#9E9E9E"),
        };
}
