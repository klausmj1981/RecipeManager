using RecipeManager.Data.Models;

namespace RecipeManager.Data.Repositories;

public interface IRecipeRepository
{
    Task<IEnumerable<Recipe>> GetAllAsync();
    Task<Recipe?> GetByIdAsync(int id);
    Task<int> CreateAsync(Recipe recipe, List<int> tagIds, List<string> steps, List<string> ingredients);
    Task UpdateAsync(Recipe recipe, List<int> tagIds, List<string> steps, List<string> ingredients);
    Task UpdateNotesAsync(int id, string? notes);
    Task DeleteAsync(int id);
}
