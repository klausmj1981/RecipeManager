using RecipeManager.Data.Models;

namespace RecipeManager.Data.Repositories;

public interface ITagRepository
{
    Task<IEnumerable<Tag>> GetAllAsync();
    Task<Tag?> GetByIdAsync(int id);
    Task<int> CreateAsync(string name);
    Task DeleteAsync(int id);
}
