using System.Text;
using Nibbles.Core.Theming;

namespace Nibbles.Tests;

/// <summary>The site's colours, worked out from the app's own palettes by the app's own <see cref="ThemeBuilder"/>: the text of
/// <c>site/themes.css</c>. Written by <c>scripts/site-themes.ps1</c>; <see cref="SiteRulesTests"/> fails when the file is
/// behind the palettes.</summary>
internal static class SiteThemes
{
    /// <summary>What WCAG AA asks of words, and of marks and edges that say something.</summary>
    public const double Words = 4.5, Marks = 3;

    private const string First = "passenger";

    /// <summary>One look of the site: a theme by its palette's file name, in one of its variants.</summary>
    public sealed record Look(string Slug, string Name, bool Dark, IReadOnlyDictionary<string, Colour> Colours);

    /// <summary>The grounds words stand on, and the words.</summary>
    public static readonly string[] Grounds = ["page", "band", "surface"], Read = ["text", "muted", "link", "good", "warn", "bad", "cyan", "yellow", "purple"];

    public static IReadOnlyList<(string Slug, ThemePalette Palette)> Palettes(string root) =>
    [
        .. Directory.EnumerateFiles(Path.Combine(root, "src", "Nibbles.App", "Themes", "palettes"), "*.json")
            .Select(file => (Path.GetFileNameWithoutExtension(file), ThemePalette.Parse(File.ReadAllText(file))))
            .OrderBy(each => each.Item1 != First).ThenBy(each => each.Item1, StringComparer.Ordinal)
    ];

    public static IReadOnlyList<Look> Looks(string root)
    {
        List<Look> looks = [];
        foreach ((string slug, ThemePalette palette) in Palettes(root))
        {
            looks.Add(new Look(slug, palette.Name, true, Colours(palette.Dark, palette, true)));
            if (palette.Light is { } light)
            {
                looks.Add(new Look(slug, palette.Name, false, Colours(light, palette, false)));
            }
        }
        return looks;
    }

    /// <summary>The few brushes the page takes. A colour that does not read on all three grounds, which the app may never put
    /// it on, is moved in lightness until it does.</summary>
    private static Dictionary<string, Colour> Colours(PaletteVariant variant, ThemePalette palette, bool dark)
    {
        ThemeColours made = ThemeBuilder.Build(variant, palette, dark);
        Colour page = made.Solid(BrushKeys.Editor);
        Colour Opaque(string key) => made.Solid(key).Over(page);
        Colour[] grounds = [page, Opaque(BrushKeys.Frame), Opaque(BrushKeys.Panel)];
        Colour accentText = Opaque(BrushKeys.AccentText);
        // The words on the accent are kept as they are, and the accent moved away from them.
        Colour Under(string key) => Opaque(key).Legible(Words, accentText.Luminance < 0.5, accentText);
        return new Dictionary<string, Colour>
        {
            ["page"] = page,
            ["band"] = grounds[1],
            ["surface"] = grounds[2],
            ["text"] = Opaque(BrushKeys.Text).Legible(grounds, Words, dark),
            ["muted"] = Opaque(BrushKeys.Muted).Legible(grounds, Words, dark),
            ["link"] = Opaque(BrushKeys.SyntaxLink).Legible(grounds, Words, dark),
            ["accent"] = Under(BrushKeys.Accent),
            ["accent-hover"] = Under(BrushKeys.AccentHover),
            ["accent-text"] = accentText,
            ["edge"] = Opaque(BrushKeys.FieldBorder).Legible(grounds, Marks, dark),
            ["mark"] = Opaque(BrushKeys.ChosenMark).Legible(grounds, Marks, dark),
            ["good"] = Opaque(BrushKeys.GitAdded).Legible(grounds, Words, dark),
            ["warn"] = Opaque(BrushKeys.DiagnosticWarning).Legible(grounds, Words, dark),
            ["bad"] = Opaque(BrushKeys.DiagnosticError).Legible(grounds, Words, dark),
            ["cyan"] = variant.Hue("cyan").Over(page).Legible(grounds, Words, dark),
            ["yellow"] = variant.Hue("yellow").Over(page).Legible(grounds, Words, dark),
            ["purple"] = variant.Hue("purple").Over(page).Legible(grounds, Words, dark),
        };
    }

    public static string Css(string root)
    {
        StringBuilder css = new();
        css.Append("/* Made by scripts/site-themes.ps1 from src/Nibbles.App/Themes/palettes. Do not edit: change the palette and run it. */\n");
        IReadOnlyList<Look> looks = Looks(root);
        Look dark = looks.First(look => look.Slug == First && look.Dark);
        Look light = looks.First(look => look.Slug == First && !look.Dark);
        // With no JavaScript no attribute is set, and the page is Passenger's, light or dark as the system asks.
        Rule(css, ":root", dark, string.Empty);
        css.Append("@media (prefers-color-scheme: light) {\n");
        Rule(css, "  :root", light, "  ");
        css.Append("}\n");
        foreach (Look look in looks)
        {
            Rule(css, $"[data-theme=\"{look.Slug}\"][data-mode=\"{(look.Dark ? "dark" : "light")}\"]", look, string.Empty);
        }
        return css.ToString();
    }

    private static void Rule(StringBuilder css, string selector, Look look, string indent)
    {
        css.Append(selector).Append(" {\n").Append(indent).Append("  color-scheme: ").Append(look.Dark ? "dark" : "light").Append(";\n");
        foreach ((string name, Colour colour) in look.Colours)
        {
            css.Append(indent).Append("  --").Append(name).Append(": ").Append(colour).Append(";\n");
        }
        css.Append(indent).Append("}\n");
    }
}
