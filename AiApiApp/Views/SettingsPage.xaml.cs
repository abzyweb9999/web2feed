using AiApiApp.ViewModels;

namespace AiApiApp.Views;

public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _vm;

    public SettingsPage(SettingsViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;

        vm.PropertyChanged += async (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.SaveSucceeded) && vm.SaveSucceeded)
            {
                await DisplayAlert("Saved", "Settings updated successfully.", "OK");
            }
        };
    }
}
