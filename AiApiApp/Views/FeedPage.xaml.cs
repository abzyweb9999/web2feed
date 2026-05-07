using AiApiApp.ViewModels;

namespace AiApiApp.Views;

public partial class FeedPage : ContentPage
{
    private readonly FeedViewModel _vm;

    public FeedPage(FeedViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    /// <summary>Reload results every time the page becomes visible.</summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.LoadResultsCommand.Execute(null);
    }

    private async void OnAddSourceClicked(object sender, EventArgs e) =>
        await Shell.Current.GoToAsync($"/{nameof(AddSourcePage)}");

    private async void OnFeedItemTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is AiApiApp.Models.ExtractionResult result)
            await Shell.Current.GoToAsync(
                $"{nameof(ResultDetailsPage)}?resultId={result.Id}");
    }
}
