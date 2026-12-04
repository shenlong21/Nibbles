using Avalonia.Media;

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

    public static (Geometry Glyph, IBrush Tint) File(string path)
    {
        string name = Path.GetFileName(path).ToLowerInvariant();
        (string key, IBrush tint) = name switch
        {
            ".gitignore" or ".gitattributes" or ".gitmodules" => ("Git", Red),
            _ when name.StartsWith("license") => ("Law", Blue),
            _ when name.StartsWith("readme") => ("Book", Blue),
            _ => Path.GetExtension(name) switch
            {
                ".ps1" or ".psm1" or ".psd1" => ("PowerShell", Blue),
                ".sh" or ".bash" or ".cmd" or ".bat" => ("Terminal", Green),
                ".md" or ".markdown" => ("Markdown", Blue),
                ".json" or ".jsonc" => ("Json", Cyan),
                ".yml" or ".yaml" => ("Yaml", Red),
                ".cs" => ("CSharp", Blue),
                ".csproj" or ".props" or ".targets" or ".sln" or ".slnx" => ("Stack", Purple),
                ".toml" or ".ini" or ".env" or ".config" => ("Config", Yellow),
                ".xml" or ".axaml" or ".xaml" or ".html" or ".js" or ".ts" or ".py" => ("Code", Yellow),
                ".png" or ".jpg" or ".jpeg" or ".gif" or ".ico" or ".svg" => ("Image", Purple),
                ".zip" or ".gz" or ".7z" or ".nupkg" => ("Archive", Grey),
                ".exe" or ".dll" or ".pdb" => ("Binary", Grey),
                ".lock" => ("Lock", Grey),
                _ => ("File", Grey),
            },
        };
        return (Icon($"FileIcon.{key}"), tint);
    }
}
