using System.ComponentModel;
using AiApiApp.ViewModels;
using AiApiApp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AiApiApp.Views;

[QueryProperty(nameof(ResultId), "resultId")]
public partial class ResultDetailsPage : ContentPage
{
    private readonly ResultDetailsViewModel _vm;
    private ResultDetailsViewModel? _subscribedVm;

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

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        if (_subscribedVm != null)
        {
            _subscribedVm.PropertyChanged -= OnVmPropertyChanged;
            _subscribedVm = null;
        }

        if (BindingContext is ResultDetailsViewModel vm)
        {
            _subscribedVm = vm;
            _subscribedVm.PropertyChanged += OnVmPropertyChanged;

            if (vm.HasStructuredBlocks)
            {
                MainThread.BeginInvokeOnMainThread(() => UpdateContent(vm));
            }
        }
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is ResultDetailsViewModel vm && e.PropertyName == nameof(ResultDetailsViewModel.StructuredBlocks))
        {
            MainThread.BeginInvokeOnMainThread(() => UpdateContent(vm));
        }
    }

    private void UpdateContent(ResultDetailsViewModel vm)
    {
        ContentContainer.Children.Clear();
        if (vm.StructuredBlocks == null || !vm.StructuredBlocks.Any()) return;

        // Use the view builder from the ViewModel's private field (we need to make it accessible or use DI)
        // Since we are in the View, we can also resolve it from the ServiceProvider if needed,
        // but the ViewModel having it is fine if we expose it or a method.
        // For simplicity, I'll use the service from the container.
        var builder = Handler?.MauiContext?.Services.GetService<IHtmlViewBuilderService>();
        if (builder != null)
        {
            var views = builder.BuildViews(vm.StructuredBlocks);
            foreach (var view in views)
            {
                ContentContainer.Children.Add(view);
            }
        }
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
