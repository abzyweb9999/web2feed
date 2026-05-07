using AiApiApp.Models;
using AiApiApp.ViewModels;

namespace AiApiApp.Views;

public partial class RequestsListPage : ContentPage
{
    private readonly RequestsViewModel _vm;

    public RequestsListPage(RequestsViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    /// <summary>Reload the list every time the page becomes visible.</summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.LoadRequestsCommand.Execute(null);
    }

    // FAB and empty-state button both navigate to the Add Source page
    private async void OnAddClicked(object sender, EventArgs e) =>
        await Shell.Current.GoToAsync($"/{nameof(AddSourcePage)}");

    private async void OnCreateClicked(object sender, EventArgs e) =>
        await Shell.Current.GoToAsync($"/{nameof(AddSourcePage)}");

    // Swipe-left "Delete" — asks for confirmation then delegates to the VM
    private async void OnSwipeDeleteClicked(object sender, EventArgs e)
    {
        if (sender is not SwipeItem { CommandParameter: ExtractionRequest request }) return;

        bool confirmed = await DisplayAlert(
            "Delete Request",
            $"Delete monitoring for {request.WebsiteUrl}?",
            "Delete", "Cancel");

        if (confirmed)
            _vm.DeleteRequestCommand.Execute(request);
    }

    // Tap on a request card → navigate to its detail page
    private async void OnRequestTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is ExtractionRequest request)
            await Shell.Current.GoToAsync(
                $"{nameof(RequestDetailsPage)}?requestId={request.Id}");
    }
}
