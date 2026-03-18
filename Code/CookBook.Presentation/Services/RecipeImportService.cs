using System.Text.Json;
using System.Text.RegularExpressions;
using RecipeManager.Presentation.ViewModels;
using HtmlAgilityPack;

namespace RecipeManager.Presentation.Services;

public class RecipeImportService
{
    private readonly HttpClient _http;

    public RecipeImportService(HttpClient http)
    {
        _http = http;
    }

    public async Task<ImportedRecipeDto> ImportAsync(string url)
    {
        string html;
        try
        {
            html = await _http.GetStringAsync(url);
        }
        catch (Exception ex)
        {
            return new ImportedRecipeDto { Error = $"Could not fetch page: {ex.Message}" };
        }

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var result = TryParseJsonLd(doc, url);
        if (result != null) return result;

        // Fallback to Open Graph / meta tags
        return ParseMetaTags(doc, url);
    }

    // ── JSON-LD ───────────────────────────────────────────────────

    private ImportedRecipeDto? TryParseJsonLd(HtmlDocument doc, string sourceUrl)
    {
        var scripts = doc.DocumentNode.SelectNodes("//script[@type='application/ld+json']");
        if (scripts == null) return null;

        foreach (var script in scripts)
        {
            try
            {
                using var jsonDoc = JsonDocument.Parse(script.InnerText);
                var root = jsonDoc.RootElement;

                if (root.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in root.EnumerateArray())
                    {
                        var r = ExtractRecipe(item, sourceUrl);
                        if (r != null) return r;
                    }
                }
                else if (root.ValueKind == JsonValueKind.Object)
                {
                    var r = ExtractRecipe(root, sourceUrl);
                    if (r != null) return r;

                    // Some sites wrap everything in @graph
                    if (root.TryGetProperty("@graph", out var graph) && graph.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in graph.EnumerateArray())
                        {
                            r = ExtractRecipe(item, sourceUrl);
                            if (r != null) return r;
                        }
                    }
                }
            }
            catch { /* ignore malformed JSON */ }
        }
        return null;
    }

    private ImportedRecipeDto? ExtractRecipe(JsonElement el, string sourceUrl)
    {
        if (el.ValueKind != JsonValueKind.Object) return null;
        if (!IsRecipeType(el)) return null;

        var dto = new ImportedRecipeDto { Source = sourceUrl };

        if (el.TryGetProperty("name", out var nameProp))
            dto.Title = HtmlDecode(nameProp.GetString());

        if (el.TryGetProperty("description", out var descProp))
            dto.Description = HtmlDecode(descProp.GetString());

        if (el.TryGetProperty("prepTime", out var prepProp))
            dto.PrepTimeMinutes = ParseIsoDuration(prepProp.GetString());

        if (el.TryGetProperty("cookTime", out var cookProp))
            dto.CookTimeMinutes = ParseIsoDuration(cookProp.GetString());

        if (el.TryGetProperty("image", out var imageProp))
            dto.ImageUrl = ExtractImageUrl(imageProp);

        if (el.TryGetProperty("recipeInstructions", out var instrProp))
            dto.Steps = ParseInstructions(instrProp);

        if (el.TryGetProperty("recipeIngredient", out var ingProp) && ingProp.ValueKind == JsonValueKind.Array)
        {
            dto.Ingredients = ingProp.EnumerateArray()
                .Select(i => i.GetString()?.Trim())
                .Where(i => !string.IsNullOrWhiteSpace(i))
                .Select(i => i!)
                .ToList();
        }

        dto.SuggestedTags = ExtractTags(el);

        return string.IsNullOrWhiteSpace(dto.Title) ? null : dto;
    }

    private static bool IsRecipeType(JsonElement el)
    {
        if (!el.TryGetProperty("@type", out var typeProp)) return false;

        if (typeProp.ValueKind == JsonValueKind.String)
            return typeProp.GetString()?.Equals("Recipe", StringComparison.OrdinalIgnoreCase) == true;

        if (typeProp.ValueKind == JsonValueKind.Array)
            return typeProp.EnumerateArray()
                .Any(t => t.GetString()?.Contains("Recipe", StringComparison.OrdinalIgnoreCase) == true);

        return false;
    }

    private static List<string> ParseInstructions(JsonElement el)
    {
        var steps = new List<string>();

        switch (el.ValueKind)
        {
            case JsonValueKind.String:
                // Some sites put all steps in one string, newline-separated
                steps.AddRange(el.GetString()!
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => HtmlDecode(s.Trim()))
                    .Where(s => s.Length > 0));
                break;

            case JsonValueKind.Array:
                foreach (var item in el.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        var t = HtmlDecode(item.GetString()?.Trim() ?? "");
                        if (!string.IsNullOrEmpty(t)) steps.Add(t);
                    }
                    else if (item.ValueKind == JsonValueKind.Object)
                    {
                        if (item.TryGetProperty("@type", out var tp) && tp.GetString() == "HowToSection")
                        {
                            // Recurse into section's itemListElement
                            if (item.TryGetProperty("itemListElement", out var sectionItems))
                                steps.AddRange(ParseInstructions(sectionItems));
                        }
                        else
                        {
                            // HowToStep — prefer "text" over "name"
                            string? text = null;
                            if (item.TryGetProperty("text", out var textProp))
                                text = textProp.GetString();
                            else if (item.TryGetProperty("name", out var nProp))
                                text = nProp.GetString();

                            var decoded = HtmlDecode(text?.Trim() ?? "");
                            if (!string.IsNullOrEmpty(decoded)) steps.Add(decoded);
                        }
                    }
                }
                break;
        }

        return steps;
    }

    private static string? ExtractImageUrl(JsonElement imageProp) => imageProp.ValueKind switch
    {
        JsonValueKind.String => imageProp.GetString(),
        JsonValueKind.Array => imageProp.EnumerateArray()
            .Select(ExtractImageUrl)
            .FirstOrDefault(u => u != null),
        JsonValueKind.Object => imageProp.TryGetProperty("url", out var u) ? u.GetString() : null,
        _ => null
    };

    private static List<string> ExtractTags(JsonElement el)
    {
        var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddFromProp(string propName)
        {
            if (!el.TryGetProperty(propName, out var prop)) return;
            if (prop.ValueKind == JsonValueKind.String)
            {
                foreach (var t in prop.GetString()!.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries))
                    tags.Add(t.Trim());
            }
            else if (prop.ValueKind == JsonValueKind.Array)
            {
                foreach (var t in prop.EnumerateArray())
                    if (t.GetString()?.Trim() is { Length: > 0 } s) tags.Add(s);
            }
        }

        AddFromProp("keywords");
        AddFromProp("recipeCategory");
        AddFromProp("recipeCuisine");

        return [.. tags];
    }

    // ── Fallback: meta / Open Graph ───────────────────────────────

    private static ImportedRecipeDto ParseMetaTags(HtmlDocument doc, string sourceUrl)
    {
        return new ImportedRecipeDto
        {
            Source = sourceUrl,
            Title = HtmlDecode(GetMeta(doc, "og:title")
                ?? doc.DocumentNode.SelectSingleNode("//title")?.InnerText?.Trim()),
            Description = HtmlDecode(GetMeta(doc, "og:description") ?? GetMeta(doc, "description")),
            ImageUrl = GetMeta(doc, "og:image")
        };
    }

    private static string? GetMeta(HtmlDocument doc, string name)
    {
        var node = doc.DocumentNode.SelectSingleNode(
            $"//meta[@property='{name}' or @name='{name}']");
        return node?.GetAttributeValue("content", null);
    }

    // ── Helpers ───────────────────────────────────────────────────

    /// <summary>Parses ISO 8601 durations like PT30M, PT1H, PT1H30M.</summary>
    private static int ParseIsoDuration(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return 0;
        try
        {
            return (int)System.Xml.XmlConvert.ToTimeSpan(value).TotalMinutes;
        }
        catch
        {
            // Fallback regex: grab H and M portions after the T
            var hours = Regex.Match(value, @"(\d+)H").Groups[1];
            var mins  = Regex.Match(value, @"T.*?(\d+)M").Groups[1];
            return (hours.Success ? int.Parse(hours.Value) : 0) * 60
                 + (mins.Success  ? int.Parse(mins.Value)  : 0);
        }
    }

    private static string HtmlDecode(string? s) =>
        string.IsNullOrEmpty(s) ? string.Empty : System.Net.WebUtility.HtmlDecode(s);
}
