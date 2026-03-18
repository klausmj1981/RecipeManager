namespace RecipeManager.Data.Models;

public class RecipeIngredient
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public int SortOrder { get; set; }
    public string Text { get; set; } = string.Empty;
}
