using Avalonia;
using Avalonia.Media;

namespace Nibbles.App;

/// <summary>The icon and colour a file or folder is shown with.</summary>
internal static class FileLook
{
    private static readonly IBrush Blue = Brush.Parse("#4C8DFF");
    private static readonly IBrush Cyan = Brush.Parse("#2BB3C0");
    private static readonly IBrush Green = Brush.Parse("#4CAF6A");
    private static readonly IBrush Yellow = Brush.Parse("#C9A227");
    private static readonly IBrush Red = Brush.Parse("#E0646E");
    private static readonly IBrush Purple = Brush.Parse("#A878E0");
    private static readonly IBrush Grey = Brush.Parse("#8A94A3");
    private static readonly IBrush FolderTint = Brush.Parse("#9AA5BA");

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
