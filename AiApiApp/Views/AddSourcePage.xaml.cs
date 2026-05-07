namespace AiApiApp.Views;

public partial class AddSourcePage : ContentPage
{
	public AddSourcePage()
	{
		InitializeComponent();
	}

	private async void OnGenerateClicked(object sender, EventArgs e)
	{
		// Logic to call Gemini would go here
		await DisplayAlert("Processing", "Gemini is analyzing the website structure...", "OK");
		await Navigation.PopAsync();
	}
}
