using System.Collections.ObjectModel;
using System.Windows.Input;
using AiApiApp.Models;
using AiApiApp.Services;

namespace AiApiApp.ViewModels;

/// <summary>
/// ViewModel for the Requests List page — lists all extraction requests
/// and provides commands to navigate, delete, and toggle their active state.
/// </summary>
public class RequestsViewModel : BaseViewModel
{
    private readonly IDatabaseService _db;
    private ObservableCollection<ExtractionRequest> _requests = [];
    private int _activeCount;
    private int _totalCount;

    public RequestsViewModel(IDatabaseService db)
    {
        _db = db;
        Title = "Requests";

        LoadRequestsCommand = new Command(async () => await LoadRequestsAsync());
        DeleteRequestCommand = new Command<ExtractionRequest>(async r => await DeleteRequestAsync(r));
        ToggleActiveCommand = new Command<ExtractionRequest>(async r => await ToggleActiveAsync(r));
    }

    /// <summary>Collection of all extraction requests.</summary>
    public ObservableCollection<ExtractionRequest> Requests
    {
        get => _requests;
        set
        {
            SetProperty(ref _requests, value);
            OnPropertyChanged(nameof(IsEmpty));
        }
    }

    /// <summary>True when no requests exist.</summary>
    public bool IsEmpty => Requests.Count == 0;

    /// <summary>Number of active (enabled) requests.</summary>
    public int ActiveCount
    {
        get => _activeCount;
        set => SetProperty(ref _activeCount, value);
    }

    /// <summary>Total number of requests.</summary>
    public int TotalCount
    {
        get => _totalCount;
        set => SetProperty(ref _totalCount, value);
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand LoadRequestsCommand { get; }
    public ICommand DeleteRequestCommand { get; }
    public ICommand ToggleActiveCommand { get; }

    // ── Methods ───────────────────────────────────────────────────────────────

    /// <summary>Loads all requests from the database.</summary>
    public async Task LoadRequestsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ClearError();

        try
        {
            var items = await _db.Requests.GetAllAsync();
            var list = items.OrderByDescending(r => r.CreatedAt).ToList();

            Requests = new ObservableCollection<ExtractionRequest>(list);
            TotalCount = list.Count;
            ActiveCount = list.Count(r => r.IsActive);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load requests: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DeleteRequestAsync(ExtractionRequest request)
    {
        await _db.Requests.DeleteAsync(request.Id);
        Requests.Remove(request);
        TotalCount--;
        if (request.IsActive) ActiveCount--;
    }

    private async Task ToggleActiveAsync(ExtractionRequest request)
    {
        request.IsActive = !request.IsActive;
        request.LastModified = DateTime.UtcNow;
        await _db.Requests.UpdateAsync(request);

        // Refresh counter
        ActiveCount = Requests.Count(r => r.IsActive);
    }
}
