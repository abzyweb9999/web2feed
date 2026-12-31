using AiApiApp.Services;
using AiApiApp.ViewModels;

namespace AiApiApp.Views;

public partial class FeedPage : ContentPage
{
    private readonly FeedViewModel _vm;
    private readonly IRssExportService _rssExport;

    public FeedPage(FeedViewModel vm, IRssExportService rssExport)
    {
        InitializeComponent();
        _vm = vm;
        _rssExport = rssExport;
        BindingContext = vm;
    }

    /// <summary>Reload results every time the page becomes visible.</summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.LoadResultsCommand.Execute(null);
    }

    private async void OnAddSourceClicked(object sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(AddSourcePage));

    private async void OnExportRssClicked(object sender, EventArgs e)
    {
        try
        {
            var filePath = await _rssExport.ExportAllAsync();
            var (shared, path) = await _rssExport.ShareRssFileAsync(filePath, "Export Web2Feed RSS 2.0");
            if (!shared)
            {
                await DisplayAlert("RSS Exported", $"RSS 2.0 feed saved to:\n{path}", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("RSS Export Failed", ex.Message, "OK");
        }
    }

    private async void OnFeedItemTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is AiApiApp.Models.ExtractionResult result)
            await Shell.Current.GoToAsync(
                $"{nameof(ResultDetailsPage)}?resultId={result.Id}");
    }
}
