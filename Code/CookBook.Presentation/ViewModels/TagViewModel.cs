using RecipeManager.Data.Models;

namespace RecipeManager.Presentation.ViewModels;

public class TagViewModel
{
    public List<Tag> Tags { get; set; } = new();
    public string NewTagName { get; set; } = string.Empty;
}
