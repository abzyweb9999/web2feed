using AiApiApp.ViewModels;

namespace AiApiApp.Views;

[QueryProperty(nameof(ResultId), "resultId")]
public partial class ResultDetailsPage : ContentPage
{
    private readonly ResultDetailsViewModel _vm;

    public ResultDetailsPage(ResultDetailsViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    /// <summary>
    /// Shell passes the "resultId" query parameter here.
    /// The setter triggers a full load of the result in the VM.
    /// </summary>
    public int ResultId
    {
        set => _vm.LoadCommand.Execute(value);
    }

    private async void OnShareClicked(object sender, EventArgs e)
    {
        var text = string.IsNullOrWhiteSpace(_vm.Result?.Description)
            ? _vm.ResultTitle
            : $"{_vm.ResultTitle}\n\n{_vm.Result.Description}";

        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Text = text,
            Title = "Share Result"
        });
    }

    private async void OnFavoriteClicked(object sender, EventArgs e)
    {
        // Command wraps an async lambda — call the VM method directly so we
        // can reliably await completion before showing the alert.
        await _vm.ToggleFavoriteAsync_Public();
        string msg = _vm.Result?.IsFavorited == true
            ? "Added to favourites."
            : "Removed from favourites.";
        await DisplayAlert("Favourites", msg, "OK");
    }

    private void OnOpenSourceClicked(object sender, EventArgs e) =>
        _vm.OpenSourceCommand.Execute(null);

    private void OnOpenOriginalClicked(object sender, EventArgs e) =>
        _vm.OpenOriginalCommand.Execute(null);
}
