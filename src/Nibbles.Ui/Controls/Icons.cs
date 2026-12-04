using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>An icon's geometry by its key in Icons.axaml.</summary>
public static class Icons
{
    public static Geometry Get(string key) =>
        Application.Current!.TryGetResource(key, null, out object? found) && found is Geometry glyph
            ? glyph
            : throw new KeyNotFoundException(key);
}
