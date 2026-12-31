using System.Collections.ObjectModel;
using System.Windows.Input;
using AiApiApp.Models;
using AiApiApp.Services;

namespace AiApiApp.ViewModels;

/// <summary>
/// ViewModel for the Result Details page.
/// Loads a single ExtractionResult, its source request, and related sibling results.
/// </summary>
public class ResultDetailsViewModel : BaseViewModel
{
    private readonly IDatabaseService _db;
    private readonly IHtmlViewBuilderService _viewBuilder;

    private ExtractionResult? _result;
    private ExtractionRequest? _sourceRequest;
    private ObservableCollection<ExtractionResult> _relatedResults = [];
    private ObservableCollection<FieldItem> _additionalFields = [];
    private List<HtmlContentBlock> _structuredContent = [];

    public ResultDetailsViewModel(IDatabaseService db, IHtmlViewBuilderService viewBuilder)
    {
        _db = db;
        _viewBuilder = viewBuilder;
        _structuredContent = new List<HtmlContentBlock>();
        Title = "Result Details";

        LoadCommand = new Command<int>(async id => await LoadAsync(id));
        ToggleFavoriteCommand = new Command(async () => await ToggleFavoriteAsync_Public());
        OpenSourceCommand = new Command(async () => await OpenSourceAsync());
        OpenOriginalCommand = new Command(async () => await OpenOriginalAsync());
    }

    // ── Bound Properties ─────────────────────────────────────────────────────

    public ExtractionResult? Result
    {
        get => _result;
        set
        {
            SetProperty(ref _result, value);
            // Raise all computed properties that depend on the result
            OnPropertyChanged(nameof(ResultTitle));
            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(ExtractedAt));
            OnPropertyChanged(nameof(Status));
            OnPropertyChanged(nameof(StatusColor));
            OnPropertyChanged(nameof(ConfidenceScore));
            OnPropertyChanged(nameof(ConfidenceColor));
            OnPropertyChanged(nameof(SourceUrl));
            OnPropertyChanged(nameof(HasOriginalLink));
            OnPropertyChanged(nameof(HasSourceLink));
        }
    }

    /// <summary>Title text of the extracted result.</summary>
    public string ResultTitle => _result?.Title ?? "Untitled";

    public string? Description => _result?.Description;
    public DateTime ExtractedAt => _result?.ExtractedAt ?? DateTime.UtcNow;

    // ── Source info (from the linked request) ────────────────────────────────

    public string SourceName
    {
        get
        {
            if (_sourceRequest is null) return "Unknown Source";
            var uri = Uri.TryCreate(_sourceRequest.WebsiteUrl, UriKind.Absolute, out var u) ? u : null;
            return uri?.Host ?? _sourceRequest.WebsiteUrl;
        }
    }

    public string SourceUrl => _result?.Link ?? _sourceRequest?.WebsiteUrl ?? string.Empty;

    public bool HasOriginalLink => !string.IsNullOrWhiteSpace(_result?.Link) || !string.IsNullOrWhiteSpace(_sourceRequest?.WebsiteUrl);
    public bool HasSourceLink => !string.IsNullOrWhiteSpace(SourceUrl);

    /// <summary>Accent colour for the source indicator bar — cycles based on RequestId.</summary>
    public Color SourceColor
    {
        get
        {
            string[] palette = ["#6C63FF", "#FF6584", "#43CBFF", "#43E97B", "#F7971E"];
            int idx = (_result?.RequestId ?? 0) % palette.Length;
            return Color.FromArgb(palette[idx]);
        }
    }

    // ── Status & quality ─────────────────────────────────────────────────────

    public string Status => _result is null ? "—"
        : _result.IsNew ? "NEW"
        : _result.IsRead ? "READ"
        : "UNREAD";

    public Color StatusColor => _result?.IsNew == true
        ? Color.FromArgb("#4CAF50")
        : Color.FromArgb("#9E9E9E");

    /// <summary>0.0–1.0 fraction — formatted with {0:P} in XAML.</summary>
    public double ConfidenceScore => (_result?.ConfidenceScore ?? 100) / 100.0;

    public Color ConfidenceColor => ConfidenceScore >= 0.8
        ? Color.FromArgb("#4CAF50")
        : ConfidenceScore >= 0.5
            ? Color.FromArgb("#FF9800")
            : Color.FromArgb("#F44336");

    // ── Additional dynamic fields ─────────────────────────────────────────────

    public ObservableCollection<FieldItem> AdditionalFields
    {
        get => _additionalFields;
        set => SetProperty(ref _additionalFields, value);
    }

    public List<HtmlContentBlock> StructuredBlocks
    {
        get => _structuredContent;
        set
        {
            SetProperty(ref _structuredContent, value);
            OnPropertyChanged(nameof(HasStructuredBlocks));
        }
    }

    public bool HasStructuredBlocks => _structuredContent.Count > 0;

    // ── Related results ───────────────────────────────────────────────────────

    public ObservableCollection<ExtractionResult> RelatedResults
    {
        get => _relatedResults;
        set
        {
            SetProperty(ref _relatedResults, value);
            OnPropertyChanged(nameof(HasRelatedResults));
        }
    }

    public bool HasRelatedResults => _relatedResults.Count > 0;

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand LoadCommand { get; }
    public ICommand ToggleFavoriteCommand { get; }
    public ICommand OpenSourceCommand { get; }
    public ICommand OpenOriginalCommand { get; }
    public ICommand RelatedResultSelectedCommand =>
        new Command<ExtractionResult>(async r =>
        {
            if (r is not null)
                await Shell.Current.GoToAsync($"{nameof(Views.ResultDetailsPage)}?resultId={r.Id}");
        });

    // ── Methods ───────────────────────────────────────────────────────────────

    /// <summary>Loads the result plus its source request and siblings.</summary>
    public async Task LoadAsync(int resultId)
    {
        if (IsBusy) return;
        IsBusy = true;
        ClearError();

        try
        {
            Result = await _db.Results.GetByIdAsync(resultId);
            if (Result is null)
            {
                ErrorMessage = "Result not found.";
                return;
            }

            // Load the parent request for source metadata
            _sourceRequest = await _db.Requests.GetByIdAsync(Result.RequestId);
            OnPropertyChanged(nameof(SourceName));
            OnPropertyChanged(nameof(SourceUrl));
            OnPropertyChanged(nameof(SourceColor));

            // Build additional display fields from optional model properties
            var fields = new List<FieldItem>();
            if (!string.IsNullOrWhiteSpace(Result.Content))
                fields.Add(new FieldItem { Label = "CONTENT", Value = Result.Content });
            if (!string.IsNullOrWhiteSpace(Result.Link))
                fields.Add(new FieldItem { Label = "LINK", Value = Result.Link });
            if (!string.IsNullOrWhiteSpace(Result.Tags))
                fields.Add(new FieldItem { Label = "TAGS", Value = Result.Tags });
            if (!string.IsNullOrWhiteSpace(Result.UserNotes))
                fields.Add(new FieldItem { Label = "NOTES", Value = Result.UserNotes });
            AdditionalFields = new ObservableCollection<FieldItem>(fields);

            // Load StructuredContent blocks
            StructuredBlocks = _viewBuilder.DeserializeBlocks(Result.StructuredContent);

            // Sibling results (same request, not a duplicate, newest first, max 5)
            var siblings = await _db.Results.GetByRequestIdAsync(Result.RequestId);
            RelatedResults = new ObservableCollection<ExtractionResult>(
                siblings
                    .Where(r => r.Id != resultId && !r.IsDuplicate)
                    .OrderByDescending(r => r.ExtractedAt)
                    .Take(5));

            // Mark as read
            if (!Result.IsRead)
            {
                Result.IsRead = true;
                Result.IsNew = false;
                await _db.Results.UpdateAsync(Result);
                OnPropertyChanged(nameof(Status));
                OnPropertyChanged(nameof(StatusColor));
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load result: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Toggles the favourite flag and persists the change. Public so the code-behind can await it directly.</summary>
    public async Task ToggleFavoriteAsync_Public()
    {
        if (Result is null) return;
        Result.IsFavorited = !Result.IsFavorited;
        await _db.Results.UpdateAsync(Result);
        OnPropertyChanged(nameof(Result));
    }

    private async Task OpenSourceAsync()
    {
        await OpenUrlAsync(SourceUrl);
    }

    private async Task OpenOriginalAsync()
    {
        await OpenUrlAsync(_result?.Link ?? SourceUrl);
    }

    private async Task OpenUrlAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        try
        {
            // If it's a relative URL, try to make it absolute using the source request URL
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase) && _sourceRequest != null)
            {
                if (Uri.TryCreate(_sourceRequest.WebsiteUrl, UriKind.Absolute, out var baseUri))
                {
                    if (Uri.TryCreate(baseUri, url, out var combinedUri))
                    {
                        url = combinedUri.ToString();
                    }
                }
            }

            if (Uri.TryCreate(url, UriKind.Absolute, out var finalUri))
            {
                // Try Browser first (better for web), fallback to Launcher if not supported or fails
                try 
                {
                    await Browser.Default.OpenAsync(finalUri, BrowserLaunchMode.External);
                }
                catch (Exception ex) when (ex is NotSupportedException || ex is PlatformNotSupportedException)
                {
                    await Launcher.Default.OpenAsync(finalUri);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to open URL: {ex.Message}");
        }
    }
}

/// <summary>Simple key-value pair used to display dynamic extraction fields.</summary>
public class FieldItem
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
