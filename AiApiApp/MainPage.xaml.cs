using AiApiApp.Models;
using AiApiApp.Services;

namespace AiApiApp
{
    public partial class MainPage : ContentPage
    {
        int count = 0;

        public MainPage()
        {
            InitializeComponent();
        }

        private void OnCounterClicked(object sender, EventArgs e)
        {
            count++;

            if (count == 1)
                CounterBtn.Text = $"Clicked {count} time";
            else
                CounterBtn.Text = $"Clicked {count} times";

            SemanticScreenReader.Announce(CounterBtn.Text);
        }

        private async void OnGeminiClicked(object sender, EventArgs e)
        {
            GeminiBtn.IsEnabled = false;
            ResultLabel.Text = "Generating recipe...";

            var geminiService = new GeminiService();
            string prompt = "Give me a quick recipe for classic pancakes.";

            var schema = new
            {
                type = "object",
                properties = new
                {
                    title = new { type = "string" },
                    ingredients = new 
                    { 
                        type = "array", 
                        items = new { type = "string" } 
                    },
                    prepTimeMinutes = new { type = "integer" }
                }
            };

            var result = await geminiService.GenerateStructuredContentAsync<RecipeResult>(prompt, schema);

            if (result != null)
            {
                ResultLabel.Text = $"Recipe: {result.Title}\n" +
                                   $"Time: {result.PrepTimeMinutes} minutes\n\n" +
                                   $"Ingredients:\n- {string.Join("\n- ", result.Ingredients)}";
            }
            else
            {
                ResultLabel.Text = "Failed to generate recipe.";
            }

            GeminiBtn.IsEnabled = true;
        }
    }
}
