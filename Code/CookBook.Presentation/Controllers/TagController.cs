using RecipeManager.Data.Repositories;
using RecipeManager.Presentation.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RecipeManager.Presentation.Controllers;

[Authorize]
public class TagController : Controller
{
    private readonly ITagRepository _tagRepository;

    public TagController(ITagRepository tagRepository)
    {
        _tagRepository = tagRepository;
    }

    // GET /Tag
    public async Task<IActionResult> Index()
    {
        var tags = await _tagRepository.GetAllAsync();
        var model = new TagViewModel { Tags = tags.ToList() };
        return View(model);
    }

    // POST /Tag/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
            await _tagRepository.CreateAsync(name.Trim());

        return RedirectToAction("Index");
    }

    // POST /Tag/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _tagRepository.DeleteAsync(id);
        return RedirectToAction("Index");
    }
}
