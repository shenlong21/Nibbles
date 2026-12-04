using Avalonia.Media;
using Nibbles.Core.Files;

namespace Nibbles.Ui;

/// <summary>The icon and colour a file or folder is shown with.</summary>
public static class FileLook
{
    // Brushes that are kept and recoloured when the theme changes, so that every tab and row that holds one follows.
    private static readonly SolidColorBrush Blue = new(), Cyan = new(), Green = new(), Yellow = new(), Red = new(), Purple = new(),
        Grey = new(), FolderTint = new();

    /// <summary>The grey of what has no colour of its own (an archive, a terminal's tab).</summary>
    public static IBrush Plain => Grey;

    /// <summary>Takes the colours of the theme in place.</summary>
    public static void Use(ThemeColours theme)
    {
        Blue.Color = Theming.Avalonia(theme.Solid(BrushKeys.File("blue")));
        Cyan.Color = Theming.Avalonia(theme.Solid(BrushKeys.File("cyan")));
        Green.Color = Theming.Avalonia(theme.Solid(BrushKeys.File("green")));
        Yellow.Color = Theming.Avalonia(theme.Solid(BrushKeys.File("yellow")));
        Red.Color = Theming.Avalonia(theme.Solid(BrushKeys.File("red")));
        Purple.Color = Theming.Avalonia(theme.Solid(BrushKeys.File("purple")));
        Grey.Color = Theming.Avalonia(theme.Solid(BrushKeys.FileGrey));
        FolderTint.Color = Theming.Avalonia(theme.Solid(BrushKeys.FileFolder));
    }

    public static Geometry Icon(string key) => Icons.Get(key);

    public static (Geometry Glyph, IBrush Tint) Folder(bool open) =>
        (Icon(open ? IconKeys.FolderOpen : IconKeys.Explorer), FolderTint);

    /// <summary>A file's icon and colour: its language's (<see cref="Languages"/>), a licence's or a readme's by its name,
    /// else a plain file's.</summary>
    public static (Geometry Glyph, IBrush Tint) File(string path)
    {
        string name = Path.GetFileName(path).ToLowerInvariant();
        (string key, IBrush tint) = Languages.ByName(path) ? Of(Languages.Of(path)!)
            : name.StartsWith("license", StringComparison.Ordinal) ? ("Law", Blue)
            : name.StartsWith("readme", StringComparison.Ordinal) ? ("Book", Blue)
            : Languages.Of(path) is { } language ? Of(language)
            : ("File", Grey);
        return (Icon($"FileIcon.{key}"), tint);
    }

    private static (string Key, IBrush Tint) Of(Language language) => (language.Icon, language.Tint switch
    {
        "blue" => Blue,
        "cyan" => Cyan,
        "green" => Green,
        "yellow" => Yellow,
        "red" => Red,
        "purple" => Purple,
        _ => Grey,
    });
}
