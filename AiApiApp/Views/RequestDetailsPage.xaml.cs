using AiApiApp.Services;
using AiApiApp.ViewModels;

namespace AiApiApp.Views;

[QueryProperty(nameof(RequestId), "requestId")]
public partial class RequestDetailsPage : ContentPage
{
    private readonly RequestDetailsViewModel _vm;
    private readonly IRssExportService _rssExport;

    public RequestDetailsPage(RequestDetailsViewModel vm, IRssExportService rssExport)
    {
        InitializeComponent();
        _vm = vm;
        _rssExport = rssExport;
        BindingContext = vm;

        // Handle request type picker changes
        RequestTypePicker.SelectedIndexChanged += (s, e) =>
        {
            if (RequestTypePicker.SelectedIndex >= 0 && _vm.Request != null)
            {
                _vm.Request.Type = (Models.RequestType)RequestTypePicker.SelectedIndex;
            }
        };

        // Navigate back when the VM signals a successful delete
        vm.PropertyChanged += async (_, e) =>
        {
            if (e.PropertyName == nameof(RequestDetailsViewModel.DeleteSucceeded) && vm.DeleteSucceeded)
                await Shell.Current.GoToAsync("..");
            
            if (e.PropertyName == nameof(RequestDetailsViewModel.Request) && vm.Request != null)
            {
                RequestTypePicker.SelectedIndex = (int)vm.Request.Type;
            }
        };
    }

    /// <summary>
    /// Shell passes the "requestId" query parameter here.
    /// The setter triggers a full load of the request in the VM.
    /// </summary>
    public int RequestId
    {
        set => _vm.LoadCommand.Execute(value);
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        await _vm.SaveAsync();
        if (!_vm.HasError)
            await DisplayAlert("Saved", "Request updated successfully.", "OK");
    }

    private async void OnRunExtractionClicked(object sender, EventArgs e)
    {
        if (_vm.RunNowCommand.CanExecute(null))
        {
            await _vm.RunNowAsync();
            if (!_vm.HasError)
                await DisplayAlert("Complete", "Extraction finished successfully.", "OK");
        }
    }

    private async void OnExportSourceRssClicked(object sender, EventArgs e)
    {
        if (_vm.Request is null) return;

        try
        {
            var filePath = await _rssExport.ExportRequestAsync(_vm.Request.Id);
            var (shared, path) = await _rssExport.ShareRssFileAsync(filePath, "Export Source RSS 2.0");
            if (!shared)
            {
                await DisplayAlert("RSS Exported", $"Source RSS 2.0 feed saved to:\n{path}", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("RSS Export Failed", ex.Message, "OK");
        }
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        bool confirmed = await DisplayAlert(
            "Confirm Delete",
            "Are you sure you want to delete this request? All its results will also be removed.",
            "Delete", "Cancel");

        if (confirmed)
            _vm.DeleteCommand.Execute(null);
    }
}
