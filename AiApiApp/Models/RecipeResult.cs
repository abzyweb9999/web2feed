namespace AiApiApp.Models;

public class RecipeResult
{
    public string? Title { get; set; }
    public List<string>? Ingredients { get; set; }
    public int PrepTimeMinutes { get; set; }
}
