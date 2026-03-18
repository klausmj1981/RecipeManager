using RecipeManager.Data.Models;
using RecipeManager.Data.Repositories;
using RecipeManager.Presentation.Services;
using RecipeManager.Presentation.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RecipeManager.Presentation.Controllers;

[Authorize]
public class RecipeController : Controller
{
    private readonly IRecipeRepository _recipeRepository;
    private readonly ITagRepository _tagRepository;
    private readonly IWebHostEnvironment _env;
    private readonly RecipeImportService _importService;
    private readonly IHttpClientFactory _httpClientFactory;

    public RecipeController(
        IRecipeRepository recipeRepository,
        ITagRepository tagRepository,
        IWebHostEnvironment env,
        RecipeImportService importService,
        IHttpClientFactory httpClientFactory)
    {
        _recipeRepository = recipeRepository;
        _tagRepository = tagRepository;
        _env = env;
        _importService = importService;
        _httpClientFactory = httpClientFactory;
    }

    // GET /Recipe/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var recipe = await _recipeRepository.GetByIdAsync(id);
        if (recipe == null) return NotFound();
        return View(recipe);
    }

    // GET /Recipe/Create
    public async Task<IActionResult> Create()
    {
        var model = new RecipeFormViewModel
        {
            AvailableTags = (await _tagRepository.GetAllAsync()).ToList()
        };
        return View(model);
    }

    // POST /Recipe/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RecipeFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.AvailableTags = (await _tagRepository.GetAllAsync()).ToList();
            return View(model);
        }

        string? imagePath;
        if (model.Image != null)
            imagePath = await SaveImageAsync(model.Image);
        else if (!string.IsNullOrEmpty(model.ImportedImageUrl))
            imagePath = await DownloadImageAsync(model.ImportedImageUrl);
        else
            imagePath = null;

        var recipe = new Recipe
        {
            Title = model.Title,
            ImagePath = imagePath,
            PrepTimeMinutes = model.PrepTimeMinutes,
            CookTimeMinutes = model.CookTimeMinutes,
            Description = model.Description,
            Source = model.Source,
            Notes = model.Notes
        };

        var steps = model.Steps ?? new List<string>();
        var ingredients = model.Ingredients ?? new List<string>();
        var id = await _recipeRepository.CreateAsync(recipe, model.SelectedTagIds ?? new List<int>(), steps, ingredients);
        return RedirectToAction("Details", new { id });
    }

    // GET /Recipe/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var recipe = await _recipeRepository.GetByIdAsync(id);
        if (recipe == null) return NotFound();

        var model = new RecipeFormViewModel
        {
            Id = recipe.Id,
            Title = recipe.Title,
            ExistingImagePath = recipe.ImagePath,
            PrepTimeMinutes = recipe.PrepTimeMinutes,
            CookTimeMinutes = recipe.CookTimeMinutes,
            Description = recipe.Description,
            Source = recipe.Source,
            Notes = recipe.Notes,
            SelectedTagIds = recipe.Tags.Select(t => t.Id).ToList(),
            Ingredients = recipe.Ingredients.OrderBy(i => i.SortOrder).Select(i => i.Text).ToList(),
            Steps = recipe.Steps.OrderBy(s => s.StepNumber).Select(s => s.Instruction).ToList(),
            AvailableTags = (await _tagRepository.GetAllAsync()).ToList()
        };

        return View(model);
    }

    // POST /Recipe/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RecipeFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.AvailableTags = (await _tagRepository.GetAllAsync()).ToList();
            return View(model);
        }

        var existing = await _recipeRepository.GetByIdAsync(id);
        if (existing == null) return NotFound();

        var imagePath = model.Image != null
            ? await SaveImageAsync(model.Image)
            : model.ExistingImagePath;

        if (model.Image != null && !string.IsNullOrEmpty(model.ExistingImagePath))
            DeleteImage(model.ExistingImagePath);

        var recipe = new Recipe
        {
            Id = id,
            Title = model.Title,
            ImagePath = imagePath,
            PrepTimeMinutes = model.PrepTimeMinutes,
            CookTimeMinutes = model.CookTimeMinutes,
            Description = model.Description,
            Source = model.Source,
            Notes = model.Notes
        };

        var steps = model.Steps ?? new List<string>();
        var ingredients = model.Ingredients ?? new List<string>();
        await _recipeRepository.UpdateAsync(recipe, model.SelectedTagIds ?? new List<int>(), steps, ingredients);
        return RedirectToAction("Details", new { id });
    }

    // POST /Recipe/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var recipe = await _recipeRepository.GetByIdAsync(id);
        if (recipe != null && !string.IsNullOrEmpty(recipe.ImagePath))
            DeleteImage(recipe.ImagePath);

        await _recipeRepository.DeleteAsync(id);
        return RedirectToAction("Index", "Home");
    }

    // POST /Recipe/ImportFromUrl  (AJAX – returns JSON)
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> ImportFromUrl([FromBody] ImportUrlRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.Url) ||
            !Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return BadRequest(new ImportedRecipeDto { Error = "Please enter a valid http/https URL." });
        }

        var result = await _importService.ImportAsync(request.Url);
        return Ok(result);
    }

    // POST /Recipe/SaveNotes  (AJAX – auto-save from Details page)
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> SaveNotes([FromBody] SaveNotesRequest request)
    {
        if (request.Id <= 0) return BadRequest();
        await _recipeRepository.UpdateNotesAsync(request.Id, request.Notes);
        return Ok();
    }

    // ── Helpers ────────────────────────────────────────────────────

    private async Task<string?> SaveImageAsync(IFormFile? file)
    {
        if (file == null || file.Length == 0) return null;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }.Contains(ext)) return null;

        var fileName = $"{Guid.NewGuid()}{ext}";
        var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "recipes");
        Directory.CreateDirectory(uploadDir);

        var filePath = Path.Combine(uploadDir, fileName);
        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/recipes/{fileName}";
    }

    private async Task<string?> DownloadImageAsync(string imageUrl)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("image-download");
            var response = await client.GetAsync(imageUrl);
            if (!response.IsSuccessStatusCode) return null;

            var contentType = response.Content.Headers.ContentType?.MediaType ?? "";
            var ext = contentType switch
            {
                "image/jpeg" => ".jpg",
                "image/png"  => ".png",
                "image/gif"  => ".gif",
                "image/webp" => ".webp",
                _            => Path.GetExtension(new Uri(imageUrl).AbsolutePath).ToLowerInvariant()
            };

            if (string.IsNullOrEmpty(ext) || ext == ".") return null;

            var fileName = $"{Guid.NewGuid()}{ext}";
            var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "recipes");
            Directory.CreateDirectory(uploadDir);

            var filePath = Path.Combine(uploadDir, fileName);
            await using var stream = new FileStream(filePath, FileMode.Create);
            await response.Content.CopyToAsync(stream);

            return $"/uploads/recipes/{fileName}";
        }
        catch { return null; }
    }

    private void DeleteImage(string? relativePath)
    {
        if (string.IsNullOrEmpty(relativePath)) return;
        var fullPath = Path.Combine(_env.WebRootPath, relativePath.TrimStart('/'));
        if (System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }
}

public record ImportUrlRequest(string? Url);
public record SaveNotesRequest(int Id, string? Notes);
