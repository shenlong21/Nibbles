using Avalonia;
using Avalonia.Media;
using Nibbles.Core.Theming;

namespace Nibbles.App;

/// <summary>The icon and colour a file or folder is shown with.</summary>
internal static class FileLook
{
    // Brushes that are kept and recoloured when the theme changes, so that every tab and row that holds one follows.
    private static readonly SolidColorBrush Blue = new(), Cyan = new(), Green = new(), Yellow = new(), Red = new(), Purple = new(),
        Grey = new(), FolderTint = new();

    /// <summary>Takes the colours of the theme in place.</summary>
    public static void Use(ThemeColours theme)
    {
        Blue.Color = Themes.Avalonia(theme.Solid("File.blue"));
        Cyan.Color = Themes.Avalonia(theme.Solid("File.cyan"));
        Green.Color = Themes.Avalonia(theme.Solid("File.green"));
        Yellow.Color = Themes.Avalonia(theme.Solid("File.yellow"));
        Red.Color = Themes.Avalonia(theme.Solid("File.red"));
        Purple.Color = Themes.Avalonia(theme.Solid("File.purple"));
        Grey.Color = Themes.Avalonia(theme.Solid("File.grey"));
        FolderTint.Color = Themes.Avalonia(theme.Solid("File.folder"));
    }

    public static Geometry Icon(string key) =>
        Application.Current!.TryGetResource(key, null, out object? found) && found is Geometry glyph
            ? glyph
            : throw new KeyNotFoundException(key);

    public static (Geometry Glyph, IBrush Tint) Folder(bool open) =>
        (Icon(open ? "Icon.FolderOpen" : "Icon.Explorer"), FolderTint);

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
