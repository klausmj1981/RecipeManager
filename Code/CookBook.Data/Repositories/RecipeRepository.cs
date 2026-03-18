using RecipeManager.Data.Models;
using Dapper;
using Microsoft.Data.SqlClient;

namespace RecipeManager.Data.Repositories;

public class RecipeRepository : IRecipeRepository
{
    private readonly string _connectionString;

    public RecipeRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<IEnumerable<Recipe>> GetAllAsync()
    {
        using var connection = new SqlConnection(_connectionString);

        const string sql = @"
            SELECT r.Id, r.Title, r.ImagePath, r.PrepTimeMinutes, r.CookTimeMinutes,
                   r.Description, r.Source, r.Notes, r.CreatedAt, r.UpdatedAt,
                   t.Id, t.Name
            FROM Recipes r
            LEFT JOIN RecipeTags rt ON r.Id = rt.RecipeId
            LEFT JOIN Tags t ON rt.TagId = t.Id
            ORDER BY r.CreatedAt DESC, r.Id";

        var recipeDictionary = new Dictionary<int, Recipe>();

        await connection.QueryAsync<Recipe, Tag, Recipe>(
            sql,
            (recipe, tag) =>
            {
                if (!recipeDictionary.TryGetValue(recipe.Id, out var existingRecipe))
                {
                    existingRecipe = recipe;
                    recipeDictionary[recipe.Id] = existingRecipe;
                }
                if (tag != null && tag.Id > 0)
                    existingRecipe.Tags.Add(tag);
                return existingRecipe;
            },
            splitOn: "Id");

        return recipeDictionary.Values;
    }

    public async Task<Recipe?> GetByIdAsync(int id)
    {
        using var connection = new SqlConnection(_connectionString);

        var recipe = await connection.QueryFirstOrDefaultAsync<Recipe>(
            "SELECT * FROM Recipes WHERE Id = @Id", new { Id = id });

        if (recipe == null) return null;

        recipe.Tags = (await connection.QueryAsync<Tag>(@"
            SELECT t.* FROM Tags t
            INNER JOIN RecipeTags rt ON t.Id = rt.TagId
            WHERE rt.RecipeId = @RecipeId",
            new { RecipeId = id })).ToList();

        recipe.Ingredients = (await connection.QueryAsync<RecipeIngredient>(@"
            SELECT * FROM RecipeIngredients WHERE RecipeId = @RecipeId ORDER BY SortOrder",
            new { RecipeId = id })).ToList();

        recipe.Steps = (await connection.QueryAsync<RecipeStep>(@"
            SELECT * FROM RecipeSteps WHERE RecipeId = @RecipeId ORDER BY StepNumber",
            new { RecipeId = id })).ToList();

        return recipe;
    }

    public async Task<int> CreateAsync(Recipe recipe, List<int> tagIds, List<string> steps, List<string> ingredients)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        try
        {
            var now = DateTime.UtcNow;
            var id = await connection.QuerySingleAsync<int>(@"
                INSERT INTO Recipes (Title, ImagePath, PrepTimeMinutes, CookTimeMinutes, Description, Source, Notes, CreatedAt, UpdatedAt)
                VALUES (@Title, @ImagePath, @PrepTimeMinutes, @CookTimeMinutes, @Description, @Source, @Notes, @CreatedAt, @UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new
                {
                    recipe.Title, recipe.ImagePath, recipe.PrepTimeMinutes, recipe.CookTimeMinutes,
                    recipe.Description, recipe.Source, recipe.Notes,
                    CreatedAt = now, UpdatedAt = now
                }, transaction);

            foreach (var tagId in tagIds)
                await connection.ExecuteAsync(
                    "INSERT INTO RecipeTags (RecipeId, TagId) VALUES (@RecipeId, @TagId)",
                    new { RecipeId = id, TagId = tagId }, transaction);

            for (var i = 0; i < ingredients.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(ingredients[i]))
                    await connection.ExecuteAsync(@"
                        INSERT INTO RecipeIngredients (RecipeId, SortOrder, Text)
                        VALUES (@RecipeId, @SortOrder, @Text)",
                        new { RecipeId = id, SortOrder = i, Text = ingredients[i].Trim() }, transaction);
            }

            for (var i = 0; i < steps.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(steps[i]))
                    await connection.ExecuteAsync(@"
                        INSERT INTO RecipeSteps (RecipeId, StepNumber, Instruction)
                        VALUES (@RecipeId, @StepNumber, @Instruction)",
                        new { RecipeId = id, StepNumber = i + 1, Instruction = steps[i] }, transaction);
            }

            await transaction.CommitAsync();
            return id;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateAsync(Recipe recipe, List<int> tagIds, List<string> steps, List<string> ingredients)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        try
        {
            await connection.ExecuteAsync(@"
                UPDATE Recipes
                SET Title = @Title, ImagePath = @ImagePath, PrepTimeMinutes = @PrepTimeMinutes,
                    CookTimeMinutes = @CookTimeMinutes, Description = @Description,
                    Source = @Source, Notes = @Notes, UpdatedAt = @UpdatedAt
                WHERE Id = @Id",
                new
                {
                    recipe.Title, recipe.ImagePath, recipe.PrepTimeMinutes, recipe.CookTimeMinutes,
                    recipe.Description, recipe.Source, recipe.Notes,
                    UpdatedAt = DateTime.UtcNow, recipe.Id
                }, transaction);

            await connection.ExecuteAsync("DELETE FROM RecipeTags WHERE RecipeId = @RecipeId",
                new { RecipeId = recipe.Id }, transaction);

            foreach (var tagId in tagIds)
                await connection.ExecuteAsync(
                    "INSERT INTO RecipeTags (RecipeId, TagId) VALUES (@RecipeId, @TagId)",
                    new { RecipeId = recipe.Id, TagId = tagId }, transaction);

            await connection.ExecuteAsync("DELETE FROM RecipeIngredients WHERE RecipeId = @RecipeId",
                new { RecipeId = recipe.Id }, transaction);

            for (var i = 0; i < ingredients.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(ingredients[i]))
                    await connection.ExecuteAsync(@"
                        INSERT INTO RecipeIngredients (RecipeId, SortOrder, Text)
                        VALUES (@RecipeId, @SortOrder, @Text)",
                        new { RecipeId = recipe.Id, SortOrder = i, Text = ingredients[i].Trim() }, transaction);
            }

            await connection.ExecuteAsync("DELETE FROM RecipeSteps WHERE RecipeId = @RecipeId",
                new { RecipeId = recipe.Id }, transaction);

            for (var i = 0; i < steps.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(steps[i]))
                    await connection.ExecuteAsync(@"
                        INSERT INTO RecipeSteps (RecipeId, StepNumber, Instruction)
                        VALUES (@RecipeId, @StepNumber, @Instruction)",
                        new { RecipeId = recipe.Id, StepNumber = i + 1, Instruction = steps[i] }, transaction);
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateNotesAsync(int id, string? notes)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync(
            "UPDATE Recipes SET Notes = @Notes, UpdatedAt = @UpdatedAt WHERE Id = @Id",
            new { Notes = notes, UpdatedAt = DateTime.UtcNow, Id = id });
    }

    public async Task DeleteAsync(int id)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync("DELETE FROM Recipes WHERE Id = @Id", new { Id = id });
    }
}
