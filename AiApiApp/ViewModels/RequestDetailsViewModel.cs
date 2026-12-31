using System.Collections.ObjectModel;
using System.Windows.Input;
using AiApiApp.Models;
using AiApiApp.Services;

namespace AiApiApp.ViewModels;

/// <summary>
/// ViewModel for the Request Details page.
/// Loads a single request with its results and execution logs,
/// and allows the user to edit, save, and manually run extraction.
/// </summary>
public class RequestDetailsViewModel : BaseViewModel
{
    private readonly IDatabaseService _db;
    private readonly IExtractionService _extractionService;

    private ExtractionRequest? _request;
    private ObservableCollection<ExtractionResult> _results = [];
    private ObservableCollection<ExecutionLog> _logs = [];
    private int _resultCount;
    private int _successCount;

    public RequestDetailsViewModel(IDatabaseService db, IExtractionService extractionService)
    {
        _db = db;
        _extractionService = extractionService;
        Title = "Request Details";

        LoadCommand = new Command<int>(async id => await LoadAsync(id));
        SaveCommand = new Command(async () => await SaveAsync(), CanSave);
        DeleteCommand = new Command(async () => await DeleteAsync());
        ToggleActiveCommand = new Command(async () => await ToggleActiveAsync());
        RunNowCommand = new Command(async () => await RunNowAsync(), CanRunNow);
    }

    // ── Bound Properties ─────────────────────────────────────────────────────

    /// <summary>The full ExtractionRequest being viewed/edited.</summary>
    public ExtractionRequest? Request
    {
        get => _request;
        set
        {
            SetProperty(ref _request, value);
            (SaveCommand as Command)?.ChangeCanExecute();
            (RunNowCommand as Command)?.ChangeCanExecute();
            // Recompute all display properties that depend on Request
            OnPropertyChanged(nameof(Status));
            OnPropertyChanged(nameof(StatusColor));
            OnPropertyChanged(nameof(LastRunRelative));
        }
    }

    /// <summary>Results produced by this request.</summary>
    public ObservableCollection<ExtractionResult> Results
    {
        get => _results;
        set => SetProperty(ref _results, value);
    }

    /// <summary>Execution logs for this request.</summary>
    public ObservableCollection<ExecutionLog> Logs
    {
        get => _logs;
        set
        {
            SetProperty(ref _logs, value);
            OnPropertyChanged(nameof(ExecutionHistory));
        }
    }

    public int ResultCount
    {
        get => _resultCount;
        set => SetProperty(ref _resultCount, value);
    }

    /// <summary>Alias used by XAML binding ResultsCount.</summary>
    public int ResultsCount => ResultCount;

    public int SuccessCount
    {
        get => _successCount;
        set => SetProperty(ref _successCount, value);
    }

    // ── Computed display properties ───────────────────────────────────────────

    /// <summary>Human-readable active status text.</summary>
    public string Status => Request?.IsActive == true ? "Active" : "Paused";

    /// <summary>Colour of the status indicator dot.</summary>
    public Color StatusColor => Request?.IsActive == true
        ? Color.FromArgb("#4CAF50")
        : Color.FromArgb("#9E9E9E");

    /// <summary>Relative time since the last extraction run.</summary>
    public string LastRunRelative
    {
        get
        {
            if (Request?.LastRun is null) return "Never run";
            var diff = DateTime.UtcNow - Request.LastRun.Value;
            if (diff.TotalMinutes < 2)  return "Just now";
            if (diff.TotalHours   < 1)  return $"{(int)diff.TotalMinutes}m ago";
            if (diff.TotalDays    < 1)  return $"{(int)diff.TotalHours}h ago";
            return $"{(int)diff.TotalDays}d ago";
        }
    }

    /// <summary>Alias for Logs — used by the ExecutionHistory CollectionView in XAML.</summary>
    public System.Collections.ObjectModel.ObservableCollection<Models.ExecutionLog> ExecutionHistory => Logs;

    /// <summary>True after a successful delete — the View should navigate back.</summary>
    public bool DeleteSucceeded { get; private set; }

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand LoadCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand ToggleActiveCommand { get; }
    public ICommand RunNowCommand { get; }

    // ── Methods ───────────────────────────────────────────────────────────────

    /// <summary>Loads the request plus its results and logs by ID.</summary>
    public async Task LoadAsync(int requestId)
    {
        if (IsBusy) return;
        IsBusy = true;
        ClearError();

        try
        {
            System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.LoadAsync] Loading request with ID: {requestId}");
            Request = await _db.Requests.GetByIdAsync(requestId);
            System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.LoadAsync] Loaded request: Id={Request?.Id}, Url={Request?.WebsiteUrl}");

            if (Request is null)
            {
                System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.LoadAsync] Request not found for ID {requestId}");
                ErrorMessage = "Request not found.";
                return;
            }

            System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.LoadAsync] Request successfully loaded. ID: {Request.Id}, Description: {Request.Description}");
            await RefreshHistoryAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.LoadAsync] Error loading request: {ex}");
            ErrorMessage = $"Failed to load details: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RefreshHistoryAsync()
    {
        if (Request == null) return;

        var reqResults = await _db.Results.GetByRequestIdAsync(Request.Id);
        Results = new ObservableCollection<ExtractionResult>(reqResults.OrderByDescending(r => r.ExtractedAt));
        ResultCount = reqResults.Count();
        OnPropertyChanged(nameof(ResultsCount));

        var reqLogs = await _db.Logs.GetByRequestIdAsync(Request.Id);
        Logs = new ObservableCollection<ExecutionLog>(reqLogs.OrderByDescending(l => l.StartTime));
        SuccessCount = reqLogs.Count(l => l.Status == "SUCCESS");
        OnPropertyChanged(nameof(LastRunRelative));
    }

    private bool CanSave() => Request is not null && !IsBusy;

    /// <summary>Persists changes to the current request.</summary>
    public async Task SaveAsync()
    {
        if (!CanSave() || Request is null) return;
        IsBusy = true;
        ClearError();

        try
        {
            Request.LastModified = DateTime.UtcNow;
            Request.RecoveryFailCount = 0; // Reset auto-recovery limit after manual edit/save
            await _db.Requests.UpdateAsync(Request);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not save changes: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DeleteAsync()
    {
        if (Request is null) return;
        await _db.Requests.DeleteAsync(Request.Id);
        DeleteSucceeded = true;
        OnPropertyChanged(nameof(DeleteSucceeded));
    }

    private async Task ToggleActiveAsync()
    {
        if (Request is null) return;
        Request.IsActive = !Request.IsActive;
        Request.LastModified = DateTime.UtcNow;
        await _db.Requests.UpdateAsync(Request);
        OnPropertyChanged(nameof(Request));
    }

    private bool CanRunNow() => Request is not null && !IsBusy;

    public async Task RunNowAsync()
    {
        if (!CanRunNow() || Request is null) return;

        System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.RunNowAsync] Starting extraction for Request ID: {Request.Id}");
        System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.RunNowAsync] Request details: Id={Request.Id}, Url={Request.WebsiteUrl}, Description={Request.Description}");

        IsBusy = true;
        ClearError();

        try
        {
            System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.RunNowAsync] Calling _extractionService.RunAsync with Request.Id={Request.Id}");
            await _extractionService.RunAsync(Request);
            System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.RunNowAsync] Extraction completed successfully");
            await RefreshHistoryAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[RequestDetailsViewModel.RunNowAsync] Extraction failed: {ex}");
            ErrorMessage = $"Extraction failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
