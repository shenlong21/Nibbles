using System.Text.Json;
using System.Text.Json.Nodes;

namespace Nibbles.Core.Theming;

/// <summary>A palette that is not right: a colour that is not one, or a part that is missing. The message says which.</summary>
public sealed class PaletteException(string message) : Exception(message);

/// <summary>The few colours a theme is made from, for one of its two variants. Every colour the window paints is worked out
/// from them (<see cref="ThemeBuilder"/>), so a palette is a handful of colours and not a hundred.</summary>
public sealed record PaletteVariant(
    Colour Ground, Colour Text, Colour Muted, Colour Accent, Colour Glance,
    IReadOnlyDictionary<string, Colour> Hues,
    IReadOnlyDictionary<string, Fill> Overrides)
{
    /// <summary>The hue names a palette gives (member, string, number and method are optional).</summary>
    public static readonly string[] HueNames = ["red", "orange", "yellow", "green", "cyan", "blue", "purple", "pink", "comment", "member", "string", "number", "method"];

    /// <summary>The hues a file's icon is drawn in.</summary>
    public static readonly string[] IconHues = ["red", "orange", "yellow", "green", "cyan", "blue", "purple", "pink"];

    /// <summary>The code's kinds a palette may fix one by one (<c>code.constant</c>); the plain text is <c>editorText</c>.</summary>
    public static readonly string[] CodeKinds =
        ["keyword", "comment", "docComment", "string", "escape", "number", "preprocessor", "type", "struct", "method", "variable", "constant", "event",
         "tag", "attribute", "jsonKey", "yamlKey", "heading", "code", "quote", "link"];

    /// <summary>The colours a palette may fix instead of having them worked out.</summary>
    public static readonly string[] OverridableRoles =
        ["frame", "panel", "field", "list", "button", "popup", "popupBorder", "fieldBorder", "divider", "titleBar", "popupCrown", "popupShadow", "tile", "tileBorder", "chip", "chipIcon",
         "icon", "hover", "row", "chosenMark", "stripe", "stripeIcon", "stripeRule", "tab", "textSelection",
         "line", "lineNumber", "searchMatch", "searchCurrent", "brace", "usageRead", "usageWrite", "diffAdded", "diffRemoved", "folder", "modified",
         "accentText", "accentHover", "accentPressed", "buttonHover", "buttonPressed", "pressed", "banner", "titleText", "titleHover", "thumb", "thumbHover",
         "error", "warning", "run", "added", "deleted", "conflict", "bookmark", "editorText", "lineNumberCurrent", "caret",
         .. Enumerable.Range(0, 16).Select(n => $"ansi{n}"),
         .. IconHues.Select(hue => $"icon.{hue}"), "icon.grey",
         .. CodeKinds.Select(kind => $"code.{kind}")];

    /// <summary>A hue by name; one a palette leaves out is borrowed from a neighbour (string from green, member from blue,
    /// number from purple, method from yellow).</summary>
    public Colour Hue(string name) =>
        Hues.TryGetValue(name, out Colour found) ? found
        : name == "string" ? Hues["green"]
        : name == "member" ? Hues["blue"]
        : name == "number" ? Hues["purple"]
        : name == "method" ? Hues["yellow"]
        : throw new PaletteException($"The palette has no hue \"{name}\".");
}

/// <summary>One colour, or a sweep from one to another (the title bar's).</summary>
public readonly record struct Fill(Colour First, Colour? Second = null)
{
    public static implicit operator Fill(Colour colour) => new(colour);

    public bool IsGradient => Second is not null;
}

/// <summary>The typefaces a theme asks for, used where they are installed; the user's own size wins over its size.</summary>
public sealed record ThemeFonts(string? Code = null, double? CodeSize = null, string? Window = null);

/// <summary>A theme: a name and a palette for each of its variants, and which hue the code's kinds take. A palette with no
/// light variant is dark whatever the window's setting says.
/// <paramref name="HighContrast"/> holds every word to 7:1 and every mark to 4.5:1. <paramref name="Scopes"/> gives a TextMate
/// scope a hue of its own, over the code's (a Markdown heading, a JSON key). <paramref name="Shape"/> is one of
/// <see cref="Shapes"/>: how round the window's corners are and how its tabs stand.</summary>
public sealed record ThemePalette(
    string Name, string Description, PaletteVariant Dark, PaletteVariant? Light, IReadOnlyDictionary<string, string> Code, bool ItalicComments,
    string Shape, bool HighContrast, IReadOnlyDictionary<string, string> Scopes, ThemeFonts Fonts,
    ThemeBackground? DarkBackground, ThemeBackground? LightBackground, ThemeLayout Layout)
{
    public static readonly string[] Shapes = ["pill", "card", "soft", "flat", "square", "stark", "glass"];

    /// <summary>Whether either variant draws a picture (a variant with no light part is drawn as the dark one).</summary>
    public bool HasPicture => DarkBackground is { IsDrawn: true } || (Light is not null && LightBackground is { IsDrawn: true });

    /// <summary>Whether the shape's tabs lie flat on their strip, so the open one joins the editor.</summary>
    public bool FlatTabs => Shape is "flat" or "square" or "stark" or "glass";

    public static readonly string[] CodeRoles =
        ["keyword", "string", "escape", "number", "type", "struct", "method", "member", "event", "tag", "attribute", "heading"];

    private static readonly Dictionary<string, string> DefaultCode = new()
    {
        ["keyword"] = "blue", ["string"] = "orange", ["escape"] = "yellow", ["number"] = "purple", ["type"] = "cyan",
        ["struct"] = "cyan", ["method"] = "yellow", ["member"] = "member", ["event"] = "pink", ["tag"] = "blue",
        ["attribute"] = "cyan", ["heading"] = "yellow",
    };

    /// <summary>Reads a palette from its JSON.</summary>
    /// <exception cref="PaletteException">The JSON is not a palette; the message says why.</exception>
    public static ThemePalette Parse(string json)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException failed)
        {
            // .NET's own message names its reader's state ("Expected depth to be zero"); say only where it broke.
            throw new PaletteException(failed.LineNumber is { } line
                ? $"The JSON is broken at line {line + 1}, column {(failed.BytePositionInLine ?? 0) + 1}."
                : "The JSON is broken.");
        }
        if (root is not JsonObject obj)
        {
            throw new PaletteException("A palette is a JSON object.");
        }
        string name = Text(obj, "name") ?? throw new PaletteException("A palette needs a \"name\".");
        if (name.Length is 0 or > 64)
        {
            throw new PaletteException("A palette's name is 1 to 64 characters.");
        }
        PaletteVariant dark = Variant(obj["dark"] as JsonObject ?? throw new PaletteException("A palette needs a \"dark\" part."), "dark");
        PaletteVariant? light = obj["light"] is JsonObject lightPart ? Variant(lightPart, "light") : null;
        Dictionary<string, string> code = new(DefaultCode);
        if (obj["code"] is JsonObject roles)
        {
            foreach ((string role, JsonNode? hue) in roles)
            {
                if (!CodeRoles.Contains(role))
                {
                    throw new PaletteException($"\"code\" has no role \"{role}\" (the roles are {string.Join(", ", CodeRoles)}).");
                }
                string chosen = hue?.GetValue<string>() ?? string.Empty;
                if (chosen != "text" && !PaletteVariant.HueNames.Contains(chosen))
                {
                    throw new PaletteException($"\"code\".\"{role}\" names a hue \"{chosen}\" the palette does not have.");
                }
                code[role] = chosen;
            }
        }
        string tabs = Text(obj, "tabs") ?? "rounded";
        if (tabs is not ("rounded" or "flat"))
        {
            throw new PaletteException("\"tabs\" is \"rounded\" or \"flat\".");
        }
        // "tabs" is what a theme file said before it could name a shape.
        string shape = Text(obj, "shape") ?? (tabs == "flat" ? "flat" : "pill");
        if (!Shapes.Contains(shape))
        {
            throw new PaletteException($"\"shape\" is one of {string.Join(", ", Shapes)}.");
        }
        string contrast = Text(obj, "contrast") ?? "normal";
        if (contrast is not ("normal" or "high"))
        {
            throw new PaletteException("\"contrast\" is \"normal\" or \"high\".");
        }
        Dictionary<string, string> scopes = [];
        if (obj["scopes"] is JsonObject named)
        {
            foreach ((string scope, JsonNode? hue) in named)
            {
                string chosen = hue?.GetValue<string>() ?? string.Empty;
                scopes[scope] = PaletteVariant.HueNames.Contains(chosen)
                    ? chosen
                    : throw new PaletteException($"\"scopes\".\"{scope}\" names a hue \"{chosen}\" the palette does not have.");
            }
        }
        (ThemeBackground? darkBackground, ThemeBackground? lightBackground) = ThemeBackground.Read(obj["background"]);
        return new ThemePalette(name, Text(obj, "description") ?? string.Empty, dark, light, code, obj["italicComments"]?.GetValue<bool>() ?? false,
            shape, contrast == "high", scopes, ReadFonts(obj["fonts"] as JsonObject), darkBackground, lightBackground, ThemeLayout.Read(obj["layout"]));
    }

    private static ThemeFonts ReadFonts(JsonObject? part)
    {
        JsonObject? code = part?["code"] as JsonObject, window = part?["window"] as JsonObject;
        double? size = null;
        if (code?["size"] is JsonValue given)
        {
            size = given.TryGetValue(out double points) && points is >= 8 and <= 32
                ? points
                : throw new PaletteException("\"fonts\".\"code\".\"size\" is a number from 8 to 32.");
        }
        return new ThemeFonts(Family(code, "code"), size, Family(window, "window"));
    }

    /// <summary>A font's name alone: a theme file does not point at a file or an address.</summary>
    private static string? Family(JsonObject? part, string where)
    {
        if (part is null || Text(part, "family") is not { } name)
        {
            return null;
        }
        return name.Length is > 0 and <= 64 && name.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-')
            ? name
            : throw new PaletteException($"\"fonts\".\"{where}\".\"family\" is a font's name.");
    }

    private static string? Text(JsonObject obj, string key) => obj[key] is JsonValue value && value.TryGetValue(out string? text) ? text : null;

    private static Colour ReadColour(JsonObject part, string key, string where)
    {
        string? text = Text(part, key) ?? throw new PaletteException($"\"{where}\" needs a \"{key}\" colour.");
        return Theming.Colour.TryParse(text, out Colour colour)
            ? colour
            : throw new PaletteException($"\"{where}\".\"{key}\" is \"{text}\", which is not a colour (#RRGGBB).");
    }

    private static PaletteVariant Variant(JsonObject part, string where)
    {
        Dictionary<string, Colour> hues = [];
        foreach (string hue in PaletteVariant.HueNames)
        {
            bool optional = hue is "member" or "string" or "number" or "method";
            if (part.ContainsKey(hue))
            {
                hues[hue] = ReadColour(part, hue, where);
            }
            else if (!optional)
            {
                throw new PaletteException($"\"{where}\" needs a \"{hue}\" colour.");
            }
        }
        Dictionary<string, Fill> overrides = [];
        if (part["override"] is JsonObject fixedOnes)
        {
            foreach ((string role, JsonNode? value) in fixedOnes)
            {
                if (!PaletteVariant.OverridableRoles.Contains(role))
                {
                    throw new PaletteException($"\"{where}\".\"override\" has no role \"{role}\" (the roles are {string.Join(", ", PaletteVariant.OverridableRoles)}).");
                }
                overrides[role] = value switch
                {
                    JsonValue single when single.TryGetValue(out string? one) && Theming.Colour.TryParse(one, out Colour c) => new Fill(c),
                    JsonArray { Count: 2 } pair when Theming.Colour.TryParse(pair[0]?.GetValue<string>(), out Colour a)
                        && Theming.Colour.TryParse(pair[1]?.GetValue<string>(), out Colour b) => new Fill(a, b),
                    _ => throw new PaletteException($"\"{where}\".\"override\".\"{role}\" is a colour, or two colours for a sweep."),
                };
            }
        }
        return new PaletteVariant(
            ReadColour(part, "ground", where), ReadColour(part, "text", where), ReadColour(part, "muted", where), ReadColour(part, "accent", where),
            ReadColour(part, "glance", where), hues, overrides);
    }
}
