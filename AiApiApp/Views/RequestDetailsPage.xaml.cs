namespace AiApiApp.Views;

public partial class RequestDetailsPage : ContentPage
{
    public RequestDetailsPage()
    {
        InitializeComponent();
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        // Save changes to the request
        await DisplayAlert("Success", "Request updated successfully", "OK");
    }

    private async void OnRunExtractionClicked(object sender, EventArgs e)
    {
        // Trigger manual extraction
        await DisplayAlert("Running", "Extraction started. Check your feed for results.", "OK");
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Confirm Delete", "Are you sure you want to delete this request?", "Yes", "No");
        if (confirm)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
