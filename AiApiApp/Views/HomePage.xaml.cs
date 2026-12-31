using AiApiApp.ViewModels;

namespace AiApiApp.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _vm;

    public HomePage(HomeViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    /// <summary>Refresh KPIs and recent activity whenever the dashboard appears.</summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.LoadDashboardCommand.Execute(null);
    }

    private async void OnCreateRequestClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(AddSourcePage));
    }

    private async void OnViewResultsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//feed");
    }
}
