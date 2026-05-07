using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AiApiApp.ViewModels;

/// <summary>
/// Base ViewModel providing INotifyPropertyChanged and common state properties.
/// All ViewModels in the app should inherit from this class.
/// </summary>
public class BaseViewModel : INotifyPropertyChanged
{
    private bool _isBusy;
    private string _title = string.Empty;
    private string _errorMessage = string.Empty;

    /// <summary>
    /// Indicates whether an async operation is currently running.
    /// Used to drive loading spinners and disable buttons.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
                OnPropertyChanged(nameof(IsNotBusy));
        }
    }

    /// <summary>Inverse of IsBusy, convenient for button IsEnabled bindings.</summary>
    public bool IsNotBusy => !_isBusy;

    /// <summary>Page/section title shown in the UI header.</summary>
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    /// <summary>
    /// Holds the last error message to display to the user.
    /// Empty string means no error.
    /// </summary>
    public string ErrorMessage
    {
        get => _errorMessage;
        set
        {
            SetProperty(ref _errorMessage, value);
            OnPropertyChanged(nameof(HasError));
        }
    }

    /// <summary>True when ErrorMessage is non-empty — drives error banner visibility.</summary>
    public bool HasError => !string.IsNullOrEmpty(_errorMessage);

    // ── INotifyPropertyChanged ──────────────────────────────────────────────

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Sets a backing field and raises PropertyChanged when the value changes.
    /// Returns true if the value actually changed.
    /// </summary>
    protected bool SetProperty<T>(
        ref T backingStore,
        T value,
        [CallerMemberName] string propertyName = "")
    {
        if (EqualityComparer<T>.Default.Equals(backingStore, value))
            return false;

        backingStore = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string propertyName = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    // ── Helpers ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Clears the current error message.
    /// </summary>
    protected void ClearError() => ErrorMessage = string.Empty;
}
