using Avalonia.Controls;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>Finds a theme's brush for a control, as the theme the control is shown in has it.</summary>
public static class Theming
{
    public static IBrush Brush(Control control, string key) =>
        control.TryFindResource(key, control.ActualThemeVariant, out object? found) && found is IBrush brush ? brush : Brushes.Gray;

    public static T? Find<T>(Control control, string key) where T : class =>
        control.TryFindResource(key, control.ActualThemeVariant, out object? found) ? found as T : null;

    /// <summary>A palette's colour as Avalonia draws it.</summary>
    public static Color Avalonia(Colour colour) => Color.FromArgb(colour.A, colour.R, colour.G, colour.B);
}
