using System.Windows.Input;
using AiApiApp.Models;
using AiApiApp.Services;

namespace AiApiApp.ViewModels;

/// <summary>
/// ViewModel for the Add Source / Create New Request wizard page.
/// Validates user inputs and persists a new ExtractionRequest to the database.
/// </summary>
public class AddRequestViewModel : BaseViewModel
{
    private readonly IDatabaseService _db;

    private string _websiteUrl = string.Empty;
    private string _description = string.Empty;
    private string _schedule = "daily";
    private string _notes = string.Empty;
    private bool _saveSucceeded;

    public AddRequestViewModel(IDatabaseService db)
    {
        _db = db;
        Title = "New Source";

        SaveCommand = new Command(async () => await SaveAsync(), CanSave);
        ClearCommand = new Command(Clear);
    }

    // ── Bound Properties ─────────────────────────────────────────────────────

    public string WebsiteUrl
    {
        get => _websiteUrl;
        set
        {
            SetProperty(ref _websiteUrl, value);
            (SaveCommand as Command)?.ChangeCanExecute();
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            SetProperty(ref _description, value);
            (SaveCommand as Command)?.ChangeCanExecute();
        }
    }

    /// <summary>Schedule string: "hourly", "daily", "weekly", or a cron expression.</summary>
    public string Schedule
    {
        get => _schedule;
        set => SetProperty(ref _schedule, value);
    }

    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    /// <summary>Set to true after a successful save — Views can navigate away on this.</summary>
    public bool SaveSucceeded
    {
        get => _saveSucceeded;
        set => SetProperty(ref _saveSucceeded, value);
    }

    /// <summary>The saved request ID — available after a successful save.</summary>
    public int NewRequestId { get; private set; }

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand SaveCommand { get; }
    public ICommand ClearCommand { get; }

    // ── Methods ───────────────────────────────────────────────────────────────

    private bool CanSave() =>
        !string.IsNullOrWhiteSpace(WebsiteUrl) &&
        !string.IsNullOrWhiteSpace(Description) &&
        !IsBusy;

    /// <summary>
    /// Validates inputs and saves a new ExtractionRequest to the database.
    /// Sets SaveSucceeded = true on success so the View can navigate away.
    /// </summary>
    public async Task SaveAsync()
    {
        if (!CanSave()) return;

        IsBusy = true;
        ClearError();
        SaveSucceeded = false;

        try
        {
            // Basic URL validation
            if (!Uri.TryCreate(WebsiteUrl.Trim(), UriKind.Absolute, out var uri) ||
                (uri.Scheme != "http" && uri.Scheme != "https"))
            {
                ErrorMessage = "Please enter a valid URL (starting with http:// or https://).";
                return;
            }

            var request = new ExtractionRequest
            {
                WebsiteUrl = WebsiteUrl.Trim(),
                Description = Description.Trim(),
                Schedule = Schedule.Trim(),
                Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
                CreatedAt = DateTime.UtcNow,
                LastModified = DateTime.UtcNow,
                IsActive = true
            };

            NewRequestId = await _db.Requests.AddAsync(request);
            SaveSucceeded = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not save request: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Resets all form fields.</summary>
    public void Clear()
    {
        WebsiteUrl = string.Empty;
        Description = string.Empty;
        Schedule = "daily";
        Notes = string.Empty;
        ClearError();
        SaveSucceeded = false;
    }
}
