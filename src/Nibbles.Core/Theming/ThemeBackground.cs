using System.Text.Json.Nodes;

namespace Nibbles.Core.Theming;

/// <summary>The areas of the window a theme's picture can lie over.</summary>
[Flags]
public enum BackdropPlaces
{
    None = 0,
    Editor = 1,
    ToolWindows = 2,
    Frame = 4,
    Welcome = 8,
}

/// <summary>How a picture is fitted to its area.</summary>
public enum BackdropFit
{
    Cover,
    Contain,
    Tile,
    Centre,
}

/// <summary>A theme's background picture: the file's name (beside the theme's own file), how much of it shows, where, and how
/// it is fitted and placed (<paramref name="AlignX"/> and <paramref name="AlignY"/> from 0, the left or top, to 1).</summary>
public sealed record ThemeBackground(string Image, double Opacity, BackdropPlaces Places, BackdropFit Fit, double AlignX, double AlignY)
{
    /// <summary>The most a picture shows: every glyph keeps at least 70% of its contrast whatever the picture holds.</summary>
    public const double MostOpacity = 0.3;

    /// <summary>Whether it shows anywhere: a picture with no opacity or no place is none.</summary>
    public bool IsDrawn => Opacity > 0 && Places != BackdropPlaces.None;

    /// <summary>The picture of each variant a palette's <c>"background"</c> gives; its <c>"dark"</c> and <c>"light"</c> say what
    /// differs under one, or <c>"none"</c> for no picture there.</summary>
    /// <exception cref="PaletteException">The part is not a background; the message says why.</exception>
    public static (ThemeBackground? Dark, ThemeBackground? Light) Read(JsonNode? part) => part switch
    {
        null => (null, null),
        JsonObject whole => (Variant(whole, "dark"), Variant(whole, "light")),
        _ => throw new PaletteException("\"background\" is an object."),
    };

    private static ThemeBackground? Variant(JsonObject whole, string variant)
    {
        JsonObject? own = null;
        if (whole[variant] is { } differs)
        {
            if (differs is JsonValue none && none.TryGetValue(out string? word) && word == "none")
            {
                return null;
            }
            own = differs as JsonObject ?? throw new PaletteException($"\"background\".\"{variant}\" is an object or \"none\".");
        }
        JsonNode? Of(string key) => own?[key] ?? whole[key];
        string? Word(string key) => Of(key) is JsonValue value && value.TryGetValue(out string? text) ? text : null;

        string image = Word("image") ?? throw new PaletteException("\"background\" needs an \"image\".");
        // A file beside the theme's own: a theme file does not reach elsewhere.
        if (!image.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.') || image.StartsWith('.')
            || !(image.EndsWith(".png") || image.EndsWith(".jpg") || image.EndsWith(".jpeg") || image.EndsWith(".webp")))
        {
            throw new PaletteException("\"background\".\"image\" is the name of a PNG, JPEG or WebP file beside the theme's.");
        }
        double opacity = 0.15;
        if (Of("opacity") is { } given)
        {
            opacity = given is JsonValue number && number.TryGetValue(out double at) && at is >= 0 and <= MostOpacity
                ? at
                : throw new PaletteException($"\"background\".\"opacity\" is a number from 0 to {MostOpacity}.");
        }
        BackdropPlaces places = BackdropPlaces.Editor;
        if (Of("places") is JsonArray named)
        {
            places = BackdropPlaces.None;
            foreach (JsonNode? name in named)
            {
                places |= name?.ToString() switch
                {
                    "editor" => BackdropPlaces.Editor,
                    "toolWindows" => BackdropPlaces.ToolWindows,
                    "frame" => BackdropPlaces.Frame,
                    "welcome" => BackdropPlaces.Welcome,
                    _ => throw new PaletteException("\"background\".\"places\" are editor, toolWindows, frame and welcome."),
                };
            }
        }
        BackdropFit fit = (Word("fit") ?? "cover") switch
        {
            "cover" => BackdropFit.Cover,
            "contain" => BackdropFit.Contain,
            "tile" => BackdropFit.Tile,
            "centre" => BackdropFit.Centre,
            _ => throw new PaletteException("\"background\".\"fit\" is cover, contain, tile or centre."),
        };
        double x = 0.5, y = 0.5;
        foreach (string side in (Word("align") ?? "centre").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            (x, y) = side switch
            {
                "left" => (0, y),
                "right" => (1, y),
                "top" => (x, 0),
                "bottom" => (x, 1),
                "centre" => (x, y),
                _ => throw new PaletteException("\"background\".\"align\" is centre, top, bottom, left, right, or one of each."),
            };
        }
        return new ThemeBackground(image, opacity, places, fit, x, y);
    }
}
