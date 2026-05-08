using System.Windows.Input;

namespace AiApiApp.ViewModels;

public class SettingsViewModel : BaseViewModel
{
    private const string ApiKeyStorageKey = "gemini_api_key";
    private string _apiKey = string.Empty;
    private bool _saveSucceeded;

    public SettingsViewModel()
    {
        Title = "Settings";
        SaveCommand = new Command(async () => await SaveAsync());
        LoadCommand = new Command(async () => await LoadAsync());
        
        // Initial load
        LoadCommand.Execute(null);
    }

    public string ApiKey
    {
        get => _apiKey;
        set => SetProperty(ref _apiKey, value);
    }

    public bool SaveSucceeded
    {
        get => _saveSucceeded;
        set => SetProperty(ref _saveSucceeded, value);
    }

    public ICommand SaveCommand { get; }
    public ICommand LoadCommand { get; }

    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            ApiKey = await SecureStorage.Default.GetAsync(ApiKeyStorageKey) ?? string.Empty;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SaveAsync()
    {
        if (IsBusy) return;

        IsBusy = true;
        ClearError();
        SaveSucceeded = false;

        try
        {
            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                SecureStorage.Default.Remove(ApiKeyStorageKey);
            }
            else
            {
                await SecureStorage.Default.SetAsync(ApiKeyStorageKey, ApiKey.Trim());
            }
            SaveSucceeded = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to save API key: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
