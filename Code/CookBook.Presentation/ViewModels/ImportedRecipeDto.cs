namespace RecipeManager.Presentation.ViewModels;

public class ImportedRecipeDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int PrepTimeMinutes { get; set; }
    public int CookTimeMinutes { get; set; }
    public List<string> Ingredients { get; set; } = new();
    public List<string> Steps { get; set; } = new();
    public string? Notes { get; set; }
    public string? Source { get; set; }
    public string? ImageUrl { get; set; }
    public List<string> SuggestedTags { get; set; } = new();
    public string? Error { get; set; }
}
