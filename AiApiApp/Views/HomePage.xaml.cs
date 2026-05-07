namespace AiApiApp.Views;

public partial class HomePage : ContentPage
{
    public HomePage()
    {
        InitializeComponent();
    }

    private async void OnCreateRequestClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("addsource");
    }

    private async void OnViewResultsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("feed");
    }
}
