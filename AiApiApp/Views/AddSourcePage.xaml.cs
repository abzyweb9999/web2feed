using AiApiApp.ViewModels;

namespace AiApiApp.Views;

public partial class AddSourcePage : ContentPage
{
    private readonly AddRequestViewModel _vm;

    public AddSourcePage(AddRequestViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;

        // Navigate back automatically when the VM signals a successful save
        vm.PropertyChanged += async (_, e) =>
        {
            if (e.PropertyName == nameof(AddRequestViewModel.SaveSucceeded) && vm.SaveSucceeded)
            {
                vm.Clear(); // reset the form for next use
                await Shell.Current.GoToAsync("..");
            }
        };
    }
}
