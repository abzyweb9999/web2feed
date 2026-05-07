using System.Collections.ObjectModel;
using System.Windows.Input;
using AiApiApp.Models;
using AiApiApp.Services;

namespace AiApiApp.ViewModels;

/// <summary>
/// ViewModel for the Feed page — shows all extracted results in reverse-chronological order.
/// </summary>
public class FeedViewModel : BaseViewModel
{
    private readonly IDatabaseService _db;
    private ObservableCollection<ExtractionResult> _results = [];
    private bool _isEmpty;

    public FeedViewModel(IDatabaseService db)
    {
        _db = db;
        Title = "Feed";

        LoadResultsCommand = new Command(async () => await LoadResultsAsync());
        ToggleFavoriteCommand = new Command<ExtractionResult>(async r => await ToggleFavoriteAsync(r));
        MarkReadCommand = new Command<ExtractionResult>(async r => await MarkReadAsync(r));
    }

    /// <summary>Live collection of results displayed in the feed.</summary>
    public ObservableCollection<ExtractionResult> Results
    {
        get => _results;
        set
        {
            SetProperty(ref _results, value);
            OnPropertyChanged(nameof(IsEmpty));
        }
    }

    /// <summary>True when there are no results to show — drives empty-state UI.</summary>
    public bool IsEmpty => Results.Count == 0;

    // ── Commands ─────────────────────────────────────────────────────────────

    public ICommand LoadResultsCommand { get; }
    public ICommand ToggleFavoriteCommand { get; }
    public ICommand MarkReadCommand { get; }

    // ── Methods ───────────────────────────────────────────────────────────────

    /// <summary>Fetches all non-duplicate results ordered newest first.</summary>
    public async Task LoadResultsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ClearError();

        try
        {
            var items = await _db.Results.GetAllAsync();
            var ordered = items
                .Where(r => !r.IsDuplicate)
                .OrderByDescending(r => r.ExtractedAt)
                .ToList();

            Results = new ObservableCollection<ExtractionResult>(ordered);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load feed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ToggleFavoriteAsync(ExtractionResult result)
    {
        result.IsFavorited = !result.IsFavorited;
        await _db.Results.UpdateAsync(result);
    }

    private async Task MarkReadAsync(ExtractionResult result)
    {
        if (result.IsRead) return;
        result.IsRead = true;
        result.IsNew = false;
        await _db.Results.UpdateAsync(result);
    }
}
