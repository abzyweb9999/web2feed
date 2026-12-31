using System.Windows.Input;
using AiApiApp.Services;

namespace AiApiApp.ViewModels;

public class SettingsViewModel : BaseViewModel
{
    private const string ApiKeyStorageKey = GeminiService.ApiKeyStorageKey;
    private string _apiKey = string.Empty;
    private string _modelName = GeminiService.DefaultModel;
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

    public string ModelName
    {
        get => _modelName;
        set => SetProperty(ref _modelName, value);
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
        ClearError();
        try
        {
            var savedModel = Preferences.Default.Get(GeminiService.ModelPreferenceKey, GeminiService.DefaultModel);
            ModelName = GeminiService.NormalizeModelName(savedModel);

            ApiKey = await SecureStorage.Default.GetAsync(ApiKeyStorageKey) ?? string.Empty;
        }
        catch (Exception ex)
        {
            // Android Keystore can become invalid after backup/restore or lock-screen reset
            System.Diagnostics.Debug.WriteLine($"[SettingsViewModel] SecureStorage read failed: {ex.GetType().Name}");
            try
            {
                SecureStorage.Default.Remove(ApiKeyStorageKey);
            }
            catch
            {
                // Ignore cleanup errors when keystore itself is inaccessible
            }

            ApiKey = string.Empty;
            ErrorMessage = "Stored API key could not be read (device keystore reset or backup restore). Please re-enter your Gemini API key.";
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
            var normalizedModel = GeminiService.NormalizeModelName(ModelName);
            ModelName = normalizedModel;
            Preferences.Default.Set(GeminiService.ModelPreferenceKey, normalizedModel);

            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                try
                {
                    SecureStorage.Default.Remove(ApiKeyStorageKey);
                }
                catch (Exception removeEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[SettingsViewModel] SecureStorage remove failed: {removeEx.GetType().Name}");
                }
            }
            else
            {
                await SecureStorage.Default.SetAsync(ApiKeyStorageKey, ApiKey.Trim());
            }

            SaveSucceeded = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsViewModel] SecureStorage save failed: {ex.GetType().Name}");
            ErrorMessage = "Failed to save API key securely on this device. Please check device lock-screen/keystore settings and try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
