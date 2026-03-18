using RecipeManager.Data;
using RecipeManager.Data.Identity;
using RecipeManager.Data.Models;
using RecipeManager.Data.Repositories;
using RecipeManager.Presentation.Services;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Run database migrations
DatabaseMigrator.MigrateDatabase(connectionString);

// MVC
builder.Services.AddControllersWithViews();

// Identity with Dapper store
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 1;
        options.Password.RequiredUniqueChars = 0;
    })
    .AddDefaultTokenProviders();

builder.Services.AddScoped<IUserStore<ApplicationUser>>(
    _ => new DapperUserStore(connectionString));

builder.Services.AddScoped<IRoleStore<IdentityRole>, NoOpRoleStore>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/Login";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

// Repositories
builder.Services.AddScoped<IRecipeRepository>(_ => new RecipeRepository(connectionString));
builder.Services.AddScoped<ITagRepository>(_ => new TagRepository(connectionString));

// Recipe import service – typed HttpClient with browser-like User-Agent
builder.Services.AddHttpClient<RecipeImportService>(client =>
{
    client.DefaultRequestHeaders.Add("User-Agent",
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
        "(KHTML, like Gecko) Chrome/124.0 Safari/537.36");
    client.Timeout = TimeSpan.FromSeconds(20);
});

// Generic named client for downloading imported images in the controller
builder.Services.AddHttpClient("image-download", client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();

// Seed default user
await SeedUserAsync(app);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Ensure uploads directory exists
var uploadsDir = Path.Combine(app.Environment.WebRootPath, "uploads", "recipes");
Directory.CreateDirectory(uploadsDir);

app.Run();

static async Task SeedUserAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    const string username = "Klausmj";
    var existing = await userManager.FindByNameAsync(username);
    if (existing == null)
    {
        var user = new ApplicationUser { UserName = username };
        var result = await userManager.CreateAsync(user, "B");
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new Exception($"Failed to seed user: {errors}");
        }
    }
}

// Minimal no-op role store (roles not used but required by AddIdentity)
public class NoOpRoleStore : IRoleStore<IdentityRole>
{
    public Task<IdentityResult> CreateAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(IdentityResult.Success);
    public Task<IdentityResult> DeleteAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(IdentityResult.Success);
    public Task<IdentityRole?> FindByIdAsync(string roleId, CancellationToken ct) => Task.FromResult<IdentityRole?>(null);
    public Task<IdentityRole?> FindByNameAsync(string normalizedRoleName, CancellationToken ct) => Task.FromResult<IdentityRole?>(null);
    public Task<string?> GetNormalizedRoleNameAsync(IdentityRole role, CancellationToken ct) => Task.FromResult<string?>(role.NormalizedName);
    public Task<string> GetRoleIdAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(role.Id);
    public Task<string?> GetRoleNameAsync(IdentityRole role, CancellationToken ct) => Task.FromResult<string?>(role.Name);
    public Task SetNormalizedRoleNameAsync(IdentityRole role, string? normalizedName, CancellationToken ct) { role.NormalizedName = normalizedName; return Task.CompletedTask; }
    public Task SetRoleNameAsync(IdentityRole role, string? roleName, CancellationToken ct) { role.Name = roleName; return Task.CompletedTask; }
    public Task<IdentityResult> UpdateAsync(IdentityRole role, CancellationToken ct) => Task.FromResult(IdentityResult.Success);
    public void Dispose() { }
}
