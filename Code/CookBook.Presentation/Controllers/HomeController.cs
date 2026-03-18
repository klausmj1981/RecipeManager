using CookBook.Data.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CookBook.Presentation.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IRecipeRepository _recipeRepository;

    public HomeController(IRecipeRepository recipeRepository)
    {
        _recipeRepository = recipeRepository;
    }

    public async Task<IActionResult> Index()
    {
        var recipes = await _recipeRepository.GetAllAsync();
        return View(recipes);
    }
}
