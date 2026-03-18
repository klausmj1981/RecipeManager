using RecipeManager.Data.Models;
using Dapper;
using Microsoft.Data.SqlClient;

namespace RecipeManager.Data.Repositories;

public class TagRepository : ITagRepository
{
    private readonly string _connectionString;

    public TagRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<IEnumerable<Tag>> GetAllAsync()
    {
        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<Tag>("SELECT * FROM Tags ORDER BY Name");
    }

    public async Task<Tag?> GetByIdAsync(int id)
    {
        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryFirstOrDefaultAsync<Tag>(
            "SELECT * FROM Tags WHERE Id = @Id", new { Id = id });
    }

    public async Task<int> CreateAsync(string name)
    {
        using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleAsync<int>(@"
            INSERT INTO Tags (Name) VALUES (@Name);
            SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new { Name = name });
    }

    public async Task DeleteAsync(int id)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync("DELETE FROM Tags WHERE Id = @Id", new { Id = id });
    }
}
