using System.Text;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Nibbles.Core.Features;
using Nibbles.Core.Files;
using Nibbles.Core.State;
using Nibbles.Editor;
using Nibbles.Editor.Colouring;
using TextMateSharp.Internal.Themes.Reader;
using TextMateSharp.Themes;

namespace Nibbles.App;

/// <summary>The themes: palettes (the few colours a theme is made from), the built-in ones carried with the app and the user's,
/// found as files in the themes folder. Choosing one works every colour out (<see cref="ThemeBuilder"/>) and puts them
/// where the window reads them, as the resources of the dark and the light variants.</summary>
internal static class Themes
{
    /// <summary>The theme a new install has, and the one a name no theme has comes to.</summary>
    public const string Default = "Passenger";

    /// <summary>The names themes had before, and what each is called now: a kept setting still finds its theme.</summary>
    private static readonly Dictionary<string, string> Renamed = new(StringComparer.OrdinalIgnoreCase) { ["Nocturne"] = "Dracula" };

    /// <summary>The theme the system's high contrast takes.</summary>
    public const string HighContrast = "High Contrast";

    /// <summary>Whether the system asks for high contrast (a Windows contrast theme). A test answers for it.</summary>
    public static Func<Application, bool> SystemAsksContrast { get; set; } =
        app => app.PlatformSettings?.GetColorValues().ContrastPreference == ColorContrastPreference.High;

    /// <summary>The typeface Nibbles carries for code, and what stands in for a glyph it lacks.</summary>
    private const string CodeFonts = "avares://nibbles/Assets/Fonts#JetBrains Mono, Cascadia Mono, Consolas";

    /// <summary>The family Nibbles carries for code, which a font list names first.</summary>
    public const string CarriedCodeFont = "JetBrains Mono";

    private static string? chosenCode;
    private static string? chosenTerminal;

    /// <summary>The largest picture of a user's theme that is read.</summary>
    private const long MostPictureBytes = 8 * 1024 * 1024;

    private static readonly List<ThemePalette> All = [];
    private static readonly HashSet<string> Users = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Bitmap?> Pictures = new(Paths.Comparer);
    private static readonly List<string> Failed = [];
    private static readonly Dictionary<bool, IRawTheme> Syntaxes = [];
    private static ThemeColours dark = null!, light = null!;
    private static ThemePalette current = null!;

    /// <summary>Raised when another theme has been put in place: what is drawn from colours it read once draws again.</summary>
    /// <summary>Raised when the theme changes. It is the editor's own event (<see cref="EditorTheme.Changed"/>), so every
    /// listener, the editor's and the window's, stays in the one list it joined.</summary>
    public static event Action? Changed
    {
        add => EditorTheme.Changed += value;
        remove => EditorTheme.Changed -= value;
    }

    public static IReadOnlyList<ThemePalette> Palettes => All;

    /// <summary>Why a theme file of the user's was not used, one line each.</summary>
    public static IReadOnlyList<string> Problems => Failed;

    public static ThemePalette Current => current;

    /// <summary>Where the user's own themes are: a palette per JSON file.</summary>
    public static string UserFolder { get; } = DataFolder.Of("themes");

    /// <summary>Reads the palettes: those the app carries, then the user's (a user's palette of a built-in's name replaces it).</summary>
    public static void Load()
    {
        EditorTheme.Syntax = Syntax;
        All.Clear();
        Failed.Clear();
        Users.Clear();
        Pictures.Clear();
        foreach (Uri asset in AssetLoader.GetAssets(new Uri("avares://nibbles/Themes/palettes/"), null).Where(u => u.AbsolutePath.EndsWith(".json")))
        {
            using StreamReader reader = new(AssetLoader.Open(asset));
            Add(reader.ReadToEnd(), asset.Segments[^1]);
        }
        if (Directory.Exists(UserFolder))
        {
            foreach (string file in Directory.GetFiles(UserFolder, "*.json").Order())
            {
                try
                {
                    if (Add(File.ReadAllText(file), Path.GetFileName(file)) is { } name)
                    {
                        Users.Add(name);
                    }
                }
                catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
                {
                    Failed.Add($"{Path.GetFileName(file)}: {failed.Message}");
                }
            }
        }
        All.Sort((a, b) => a.Name == Default ? -1 : b.Name == Default ? 1 : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
    }

    private static string? Add(string json, string file)
    {
        try
        {
            ThemePalette palette = ThemePalette.Parse(json);
            All.RemoveAll(existing => string.Equals(existing.Name, palette.Name, StringComparison.OrdinalIgnoreCase));
            All.Add(palette);
            return palette.Name;
        }
        catch (PaletteException failed)
        {
            Failed.Add($"{file}: {failed.Message}");
            return null;
        }
    }

    /// <summary>A theme's picture: one the app carries for a theme it carries, else the file beside the user's theme. One that
    /// cannot be read is said among the themes' problems, and the theme goes without it.</summary>
    private static BackdropPicture? Picture(ThemePalette theme, ThemeBackground? background)
    {
        // Off, its file is not so much as read.
        if (!AppFeatures.BackgroundPicture.IsOn || background is not { IsDrawn: true })
        {
            return null;
        }
        bool users = Users.Contains(theme.Name);
        string from = users ? Path.Combine(UserFolder, background.Image) : "avares://nibbles/Themes/pictures/" + background.Image;
        if (!Pictures.TryGetValue(from, out Bitmap? picture))
        {
            try
            {
                if (users && new FileInfo(from).Length > MostPictureBytes)
                {
                    throw new IOException("The picture is over 8 MB.");
                }
                using Stream stream = users ? File.OpenRead(from) : AssetLoader.Open(new Uri(from));
                picture = new Bitmap(stream);
            }
            // Skia says a file that is no picture with a plain ArgumentException or InvalidOperationException.
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
            {
                Failed.Add($"{theme.Name}: {background.Image}: {failed.Message}");
            }
            Pictures[from] = picture;
        }
        return picture is null ? null : new BackdropPicture(picture, background);
    }

    private static (BackdropPicture? Dark, BackdropPicture? Light) PicturesOf(ThemePalette theme) =>
        (Picture(theme, theme.DarkBackground), Picture(theme, theme.Light is null ? theme.DarkBackground : theme.LightBackground));

    /// <summary>The picture's switch was turned: only the pictures of the theme in place are put anew.</summary>
    private static void PutPicturesAnew()
    {
        if (following is null)
        {
            return;
        }
        (BackdropPicture? night, BackdropPicture? day) = PicturesOf(current);
        ((ResourceDictionary)following.Resources.ThemeDictionaries[ThemeVariant.Dark])[ResourceKeys.Backdrop] = night;
        ((ResourceDictionary)following.Resources.ThemeDictionaries[ThemeVariant.Light])[ResourceKeys.Backdrop] = day;
    }

    public static ThemePalette Find(string? name) => Named(name) ?? All.First(p => p.Name == Default);

    /// <summary>The name a kept theme goes by now: its own, unless it was renamed and no theme of the user's has the old name.</summary>
    public static string NameNow(string name) => Named(name) is { } found && !string.Equals(found.Name, name, StringComparison.OrdinalIgnoreCase) ? found.Name : name;

    private static ThemePalette? Named(string? name)
    {
        ThemePalette? Of(string? wanted) => All.FirstOrDefault(p => string.Equals(p.Name, wanted, StringComparison.OrdinalIgnoreCase));
        return Of(name) ?? (name is not null && Renamed.TryGetValue(name, out string? now) ? Of(now) : null);
    }

    /// <summary>Puts a theme in place: its colours as the resources of the dark and light variants, and the variant as asked
    /// ("System", "Dark" or "Light"). A <paramref name="shape"/> (one of <see cref="ThemePalette.Shapes"/>) stands in for the
    /// theme's own.</summary>
    public static void Apply(Application app, string theme, string appearance, string? shape = null)
    {
        ThemePalette found = Find(theme);
        // In the palette itself, so that the colours which hang on the form of the tabs follow.
        current = shape is null ? found : found with { Shape = shape };
        dark = ThemeBuilder.Build(current.Dark, current, dark: true);
        // A theme with no light variant is dark whatever is asked, as Passenger's of one variant are.
        light = current.Light is { } day ? ThemeBuilder.Build(day, current, dark: false) : dark;
        Syntaxes.Clear();

        ThemeShape form = ThemeShape.Of(current.Shape);
        (BackdropPicture? night, BackdropPicture? lit) = PicturesOf(current);
        app.Resources.ThemeDictionaries[ThemeVariant.Dark] = Resources(dark, form, current.ItalicComments, night);
        app.Resources.ThemeDictionaries[ThemeVariant.Light] = Resources(light, form, current.ItalicComments, lit);
        // Once, however many apps a test run makes.
        AppFeatures.BackgroundPicture.Changed -= PutPicturesAnew;
        AppFeatures.BackgroundPicture.Changed += PutPicturesAnew;
        UseFonts(app, current.Fonts, chosenCode, chosenTerminal);
        app.RequestedThemeVariant = current.Light is null ? ThemeVariant.Dark : appearance switch
        {
            "Dark" => ThemeVariant.Dark,
            "Light" => ThemeVariant.Light,
            _ => ThemeVariant.Default,
        };
        UseLive(app);
        if (following != app)
        {
            following = app;
            app.ActualThemeVariantChanged += (_, _) =>
            {
                UseLive(app);
                EditorTheme.RaiseChanged();
            };
        }
        EditorTheme.RaiseChanged();
    }

    /// <summary>The application whose change between dark and light is followed: a test run makes one after another.</summary>
    private static Application? following;

    /// <summary>The fonts the user chose for code and for the terminal (null: the theme's, and the code's), put ahead of the
    /// theme's. A theme applied later keeps them.</summary>
    public static void UseFonts(Application app, string? code, string? terminal)
    {
        ChooseFonts(code, terminal);
        UseFonts(app, Current.Fonts, code, terminal);
    }

    /// <summary>Takes the chosen fonts for the next theme put in place.</summary>
    public static void ChooseFonts(string? code, string? terminal)
    {
        chosenCode = code;
        chosenTerminal = terminal;
    }

    /// <summary>The theme's typefaces, or the chosen ones before them, ahead of Nibbles' own, which takes their place where
    /// they are not installed.</summary>
    private static void UseFonts(Application app, ThemeFonts fonts, string? chosen, string? terminal)
    {
        string? family = chosen ?? fonts.Code;
        FontFamily code = new(family is null or CarriedCodeFont ? CodeFonts : $"{family}, {CodeFonts}");
        app.Resources[ResourceKeys.CodeFont] = code;
        app.Resources[ResourceKeys.EditorPartsFont] = code;
        app.Resources[ResourceKeys.TerminalFont] = terminal is null ? code : new FontFamily($"{terminal}, {CodeFonts}");
        if (fonts.Window is null)
        {
            app.Resources.Remove(ResourceKeys.WindowFont);
        }
        else
        {
            app.Resources[ResourceKeys.WindowFont] = new FontFamily($"{fonts.Window}, fonts:Inter#Inter");
        }
    }

    /// <summary>Recolours what is drawn from brushes kept for good (file icons, Git marks) with the variant in force.</summary>
    private static void UseLive(Application app)
    {
        ThemeColours theme = app.ActualThemeVariant == ThemeVariant.Light ? light : dark;
        FileLook.Use(theme);
        GitLook.Use(theme);
    }

    /// <summary>Colours as a variant's resources, and the shape the theme chooses.</summary>
    private static ResourceDictionary Resources(ThemeColours colours, ThemeShape shape, bool italicComments, BackdropPicture? picture)
    {
        ResourceDictionary resources = [];
        foreach ((string key, Fill fill) in colours.Brushes)
        {
            resources[key] = Brush(fill);
        }
        resources[ResourceKeys.PopupShadow] = Shadows.Popup(Avalonia(colours.Brushes[BrushKeys.PopupShadow].First));
        resources[ResourceKeys.TabShadow] = shape.Shadow(Avalonia(colours.Brushes[BrushKeys.TabShadow].First));
        resources[ResourceKeys.RadiusSmall] = shape.Small;
        resources[ResourceKeys.RadiusControl] = resources[ResourceKeys.ControlCorner] = shape.Control;
        resources[ResourceKeys.RowCorner] = shape.Row;
        resources[ResourceKeys.RowInset] = shape.RowInset;
        resources[ResourceKeys.RadiusTool] = shape.Tool;
        resources[ResourceKeys.RadiusCard] = resources[ResourceKeys.OverlayCorner] = shape.Card;
        resources[ResourceKeys.RadiusCount] = shape.Count;
        resources[ResourceKeys.RadiusTab] = resources[ResourceKeys.TabCorner] = shape.Tab;
        resources[ResourceKeys.TabInset] = shape.TabInset;
        resources[ResourceKeys.TabLabel] = shape.TabLabel;
        resources[ResourceKeys.TabStripHeight] = shape.TabStrip;
        resources[ResourceKeys.TabHeight] = shape.TabHeight;
        resources[ResourceKeys.TabMarkSide] = shape.TabMark;
        resources[ResourceKeys.HeaderHeight] = shape.Header;
        resources[ResourceKeys.ToolTitle] = shape.ToolTitle;
        resources[ResourceKeys.PopupEdge] = shape.PopupEdge;
        resources[ResourceKeys.Backdrop] = picture;
        PassengerTheme.AddTo(resources, colours, italicComments);
        return resources;
    }

    public static Color Avalonia(Colour colour) => Theming.Avalonia(colour);

    private static IBrush Brush(Fill fill)
    {
        if (fill.Second is not { } second)
        {
            return new SolidColorBrush(Avalonia(fill.First));
        }
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops = [new GradientStop(Avalonia(fill.First), 0), new GradientStop(Avalonia(second), 1)],
        };
    }

    /// <summary>The TextMate colour scheme of a variant: the palette's code colours under the scopes the grammars name.</summary>
    public static IRawTheme Syntax(ThemeVariant variant)
    {
        bool isDark = variant != ThemeVariant.Light;
        if (!Syntaxes.TryGetValue(isDark, out IRawTheme? known))
        {
            ThemeColours colours = isDark ? dark : light;
            using StreamReader reader = new(new MemoryStream(Encoding.UTF8.GetBytes(TextMateJson(colours, current.ItalicComments))));
            Syntaxes[isDark] = known = ThemeReader.ReadThemeSync(reader);
        }
        return known;
    }

    private static string TextMateJson(ThemeColours colours, bool italicComments)
    {
        IReadOnlyDictionary<string, Colour> s = colours.Syntax;
        using MemoryStream stream = new();
        using (Utf8JsonWriter json = new(stream))
        {
            json.WriteStartObject();
            json.WriteString("name", "Nibbles");
            json.WriteStartObject("colors");
            json.WriteString("editor.foreground", s["text"].ToString());
            json.WriteEndObject();
            json.WriteStartArray("tokenColors");
            void Rule(string[] scopes, string kind, string? style = null)
            {
                json.WriteStartObject();
                if (scopes.Length > 0)
                {
                    json.WriteStartArray("scope");
                    foreach (string scope in scopes)
                    {
                        json.WriteStringValue(scope);
                    }
                    json.WriteEndArray();
                }
                json.WriteStartObject("settings");
                if (kind.Length > 0)
                {
                    json.WriteString("foreground", s[kind].ToString());
                }
                if (style is not null)
                {
                    json.WriteString("fontStyle", style);
                }
                json.WriteEndObject();
                json.WriteEndObject();
            }
            string comments = italicComments ? "italic" : "";
            Rule([], "text");
            Rule(["keyword", "storage", "constant.language", "keyword.control"], "keyword");
            Rule(["keyword.operator", "punctuation"], "text");
            Rule(["comment", "punctuation.definition.comment"], "comment", comments);
            Rule(["comment.documentation", "comment.block.documentation"], "docComment", comments);
            Rule(["string", "punctuation.definition.string"], "string");
            Rule(["constant.character.escape"], "escape");
            Rule(["constant.numeric"], "number");
            Rule(["meta.preprocessor", "keyword.control.directive"], "preprocessor");
            Rule(["entity.name.type", "support.class", "support.type"], "type");
            Rule(["entity.name.function", "support.function", "entity.name.command", "support.function.builtin.shell"], "method");
            Rule(["variable", "variable.other", "punctuation.definition.variable", "support.variable"], "variable");
            Rule(["constant.other", "support.constant"], "constant");
            Rule(["entity.name.tag", "punctuation.definition.tag"], "tag");
            Rule(["entity.other.attribute-name"], "attribute");
            Rule(["support.type.property-name.json", "support.type.property-name.json punctuation"], "jsonKey");
            Rule(["entity.name.tag.yaml"], "yamlKey");
            Rule(["markup.heading", "markup.heading entity.name", "punctuation.definition.heading"], "heading");
            Rule(["markup.inline.raw", "markup.fenced_code"], "code");
            Rule(["markup.quote"], "quote");
            Rule(["markup.underline.link"], "link");
            Rule(["markup.bold"], string.Empty, "bold");
            Rule(["markup.italic"], string.Empty, "italic");
            foreach ((string scope, Colour own) in colours.Scopes)
            {
                json.WriteStartObject();
                json.WriteString("scope", scope);
                json.WriteStartObject("settings");
                json.WriteString("foreground", own.ToString());
                json.WriteEndObject();
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>The brush of a key, of the theme in place, as it is in a variant.</summary>
    public static IBrush? Brush(string key, ThemeVariant variant) =>
        (variant == ThemeVariant.Light ? light : dark).Brushes.TryGetValue(key, out Fill fill) ? Brush(fill) : null;
}
