namespace AiApiApp.Views;

public partial class ResultDetailsPage : ContentPage
{
    public ResultDetailsPage()
    {
        InitializeComponent();
    }

    private async void OnShareClicked(object sender, EventArgs e)
    {
        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Text = "Check out this result from AI Content Extractor!",
            Title = "Share Result"
        });
    }

    private async void OnFavoriteClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Added", "Result added to favorites", "OK");
    }

    private async void OnOpenSourceClicked(object sender, EventArgs e)
    {
        // Bind source URL from ViewModel
        await Launcher.OpenAsync("https://example.com");
    }

    private async void OnOpenOriginalClicked(object sender, EventArgs e)
    {
        // Bind source URL from ViewModel
        await Launcher.OpenAsync("https://example.com");
    }
}
