using System.Collections.ObjectModel;
using System.Windows.Input;
using AiApiApp.Models;
using AiApiApp.Services;

namespace AiApiApp.ViewModels;

/// <summary>
/// ViewModel for the Add Source / Create New Request wizard page.
/// Now follows a "Test-then-Save" flow to ensure rules work before persistence.
/// </summary>
public class AddRequestViewModel : BaseViewModel
{
    private readonly IDatabaseService _db;
    private readonly IExtractionService _extractionService;

    private string _websiteUrl = string.Empty;
    private string _description = string.Empty;
    private string _schedule = "daily";
    private string _notes = string.Empty;
    private bool _saveSucceeded;
    private bool _isTested;
    private TestResultPackage? _lastTestResult;
    private ObservableCollection<Dictionary<string, string>> _testResultsPreview = new();
    private string _testStatus = string.Empty;
    private bool _isTestWarning;
    private bool _showDebug;
    private string _rawJsonPipeline = string.Empty;
    private string _executionTrace = string.Empty;
    private RequestType _selectedType = RequestType.AIAssistedExtraction;
    private string _cssSelector = string.Empty;

    public AddRequestViewModel(IDatabaseService db, IExtractionService extractionService)
    {
        _db = db;
        _extractionService = extractionService;
        Title = "New Source";

        TestCommand = new Command(async () => await TestAsync(), CanTest);
        SaveCommand = new Command(async () => await SaveAsync(), CanSave);
        ClearCommand = new Command(Clear);
        ToggleDebugCommand = new Command(() => ShowDebug = !ShowDebug);
    }

    // ── Bound Properties ─────────────────────────────────────────────────────

    public string WebsiteUrl
    {
        get => _websiteUrl;
        set
        {
            SetProperty(ref _websiteUrl, value);
            IsTested = false;
            (TestCommand as Command)?.ChangeCanExecute();
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            SetProperty(ref _description, value);
            IsTested = false;
            (TestCommand as Command)?.ChangeCanExecute();
        }
    }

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

    public bool IsTested
    {
        get => _isTested;
        set
        {
            SetProperty(ref _isTested, value);
            OnPropertyChanged(nameof(IsNotTested));
            (SaveCommand as Command)?.ChangeCanExecute();
        }
    }

    public bool IsNotTested => !IsTested;

    public string TestStatus
    {
        get => _testStatus;
        set => SetProperty(ref _testStatus, value);
    }

    public bool IsTestWarning
    {
        get => _isTestWarning;
        set
        {
            if (SetProperty(ref _isTestWarning, value))
                OnPropertyChanged(nameof(IsTestNormal));
        }
    }

    public bool IsTestNormal => !IsTestWarning;

    public ObservableCollection<Dictionary<string, string>> TestResultsPreview
    {
        get => _testResultsPreview;
        set => SetProperty(ref _testResultsPreview, value);
    }

    public bool SaveSucceeded
    {
        get => _saveSucceeded;
        set => SetProperty(ref _saveSucceeded, value);
    }

    public bool ShowDebug
    {
        get => _showDebug;
        set => SetProperty(ref _showDebug, value);
    }

    public string RawJsonPipeline
    {
        get => _rawJsonPipeline;
        set => SetProperty(ref _rawJsonPipeline, value);
    }

    public string ExecutionTrace
    {
        get => _executionTrace;
        set => SetProperty(ref _executionTrace, value);
    }

    public RequestType SelectedType
    {
        get => _selectedType;
        set
        {
            SetProperty(ref _selectedType, value);
            IsTested = false;
            (TestCommand as Command)?.ChangeCanExecute();
        }
    }

    public string CssSelector
    {
        get => _cssSelector;
        set => SetProperty(ref _cssSelector, value);
    }

    public int NewRequestId { get; private set; }

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand TestCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand ToggleDebugCommand { get; }

    // ── Methods ───────────────────────────────────────────────────────────────

    private bool CanTest()
    {
        if (string.IsNullOrWhiteSpace(WebsiteUrl) || IsBusy)
            return false;

        // AIAssistedExtraction requires a description; ChangeDetection does not
        if (SelectedType == RequestType.AIAssistedExtraction)
            return !string.IsNullOrWhiteSpace(Description);

        return true;
    }

    private bool CanSave() => IsTested && !IsBusy;

    /// <summary>
    /// Performs a trial extraction without saving to the database.
    /// Shows results to the user for validation.
    /// </summary>
    public async Task TestAsync()
    {
        if (!CanTest()) return;

        IsBusy = true;
        (TestCommand as Command)?.ChangeCanExecute();
        (SaveCommand as Command)?.ChangeCanExecute();

        ClearError();
        IsTestWarning = false;
        TestStatus = SelectedType == RequestType.ChangeDetection
            ? "Preparing change detector..."
            : "Analysing website and generating rules...";
        TestResultsPreview.Clear();
        IsTested = false;

        try
        {
            if (!ValidateUrl(out _)) return;

            var request = new ExtractionRequest
            {
                WebsiteUrl = WebsiteUrl.Trim(),
                Description = Description.Trim(),
                Schedule = Schedule.Trim(),
                Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
                Type = SelectedType,
                CssSelector = string.IsNullOrWhiteSpace(CssSelector) ? null : CssSelector.Trim()
            };

            _lastTestResult = await _extractionService.TestRunAsync(request);

            if (_lastTestResult.Workflow != null)
            {
                RawJsonPipeline = _lastTestResult.Workflow.ExtractionRules;
            }
            if (_lastTestResult.Trace != null)
            {
                ExecutionTrace = string.Join("\n", _lastTestResult.Trace);
            }

            if (_lastTestResult.Log.Status == "SUCCESS")
            {
                if (SelectedType == RequestType.ChangeDetection)
                {
                    IsTested = true;
                    IsTestWarning = false;
                    TestStatus = "Change detector ready! Save to enable monitoring.";
                }
                else if (_lastTestResult.Results.Count == 0)
                {
                    IsTested = false;
                    IsTestWarning = true;
                    TestStatus = ExtractionService.ZeroItemsWarningMessage;
                }
                else
                {
                    IsTested = true;
                    IsTestWarning = false;
                    TestStatus = $"Success! Found {_lastTestResult.Results.Count} items.";
                    foreach (var item in _lastTestResult.Results.Take(5))
                    {
                        var normalized = ExtractionService.NormalizeExtractedItem(item, request.WebsiteUrl);
                        TestResultsPreview.Add(new Dictionary<string, string>
                        {
                            ["title"] = normalized.Title ?? string.Empty,
                            ["description"] = normalized.Description ?? string.Empty,
                            ["link"] = normalized.Link ?? string.Empty
                        });
                    }
                }
            }
            else if (_lastTestResult.Log.Status == "WARNING")
            {
                IsTested = false;
                IsTestWarning = true;
                TestStatus = !string.IsNullOrWhiteSpace(_lastTestResult.Log.ErrorMessage)
                    ? _lastTestResult.Log.ErrorMessage!
                    : ExtractionService.ZeroItemsWarningMessage;
            }
            else
            {
                IsTestWarning = false;
                ErrorMessage = _lastTestResult.Log.ErrorMessage ?? "Test run failed.";
                TestStatus = "Test failed.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Test failed: {ex.Message}";
            TestStatus = "Error during test.";
        }
        finally
        {
            IsBusy = false;
            (TestCommand as Command)?.ChangeCanExecute();
            (SaveCommand as Command)?.ChangeCanExecute();
        }
    }

    /// <summary>
    /// Persists the successful test result to the database.
    /// </summary>
    public async Task SaveAsync()
    {
        if (!CanSave() || _lastTestResult == null) return;

        IsBusy = true;
        (TestCommand as Command)?.ChangeCanExecute();
        (SaveCommand as Command)?.ChangeCanExecute();
        
        ClearError();
        SaveSucceeded = false;

        try
        {
            await _extractionService.CommitTestRunAsync(_lastTestResult);
            NewRequestId = _lastTestResult.Request.Id;
            SaveSucceeded = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not save request: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            (TestCommand as Command)?.ChangeCanExecute();
            (SaveCommand as Command)?.ChangeCanExecute();
        }
    }

    private bool ValidateUrl(out Uri? uri)
    {
        if (!Uri.TryCreate(WebsiteUrl.Trim(), UriKind.Absolute, out uri) ||
            (uri.Scheme != "http" && uri.Scheme != "https"))
        {
            ErrorMessage = "Please enter a valid URL (starting with http:// or https://).";
            return false;
        }
        return true;
    }

    public void Clear()
    {
        WebsiteUrl = string.Empty;
        Description = string.Empty;
        Schedule = "daily";
        Notes = string.Empty;
        SelectedType = RequestType.AIAssistedExtraction;
        CssSelector = string.Empty;
        IsTested = false;
        _lastTestResult = null;
        TestResultsPreview.Clear();
        TestStatus = string.Empty;
        IsTestWarning = false;
        RawJsonPipeline = string.Empty;
        ExecutionTrace = string.Empty;
        ShowDebug = false;
        ClearError();
        SaveSucceeded = false;
    }
}
