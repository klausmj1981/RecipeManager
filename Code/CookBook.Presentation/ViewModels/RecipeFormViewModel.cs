using System.ComponentModel.DataAnnotations;
using RecipeManager.Data.Models;

namespace RecipeManager.Presentation.ViewModels;

public class RecipeFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    public IFormFile? Image { get; set; }
    public string? ExistingImagePath { get; set; }
    /// <summary>External image URL populated by the URL import feature; downloaded server-side on POST.</summary>
    public string? ImportedImageUrl { get; set; }

    [Display(Name = "Prep Time (minutes)")]
    [Range(0, 9999)]
    public int PrepTimeMinutes { get; set; }

    [Display(Name = "Cook Time (minutes)")]
    [Range(0, 9999)]
    public int CookTimeMinutes { get; set; }

    public string? Description { get; set; }

    [MaxLength(500)]
    public string? Source { get; set; }

    public string? Notes { get; set; }

    public List<int> SelectedTagIds { get; set; } = new();
    public List<string> Ingredients { get; set; } = new();
    public List<string> Steps { get; set; } = new();

    // Populated from the database for the form dropdowns
    public List<Tag> AvailableTags { get; set; } = new();
}
