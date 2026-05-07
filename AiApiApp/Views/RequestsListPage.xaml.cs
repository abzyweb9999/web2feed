namespace AiApiApp.Views;

public partial class RequestsListPage : ContentPage
{
    public RequestsListPage()
    {
        InitializeComponent();
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        // Navigate to Add Request page
        await Shell.Current.GoToAsync($"/{nameof(AddSourcePage)}");
    }

    private async void OnCreateClicked(object sender, EventArgs e)
    {
        // Navigate to Add Request page
        await Shell.Current.GoToAsync($"/{nameof(AddSourcePage)}");
    }
}
