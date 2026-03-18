using CookBook.Data.Models;

namespace CookBook.Presentation.ViewModels;

public class TagViewModel
{
    public List<Tag> Tags { get; set; } = new();
    public string NewTagName { get; set; } = string.Empty;
}
