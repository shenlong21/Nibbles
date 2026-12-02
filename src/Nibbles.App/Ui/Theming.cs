using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace Nibbles.App;

/// <summary>Finds a theme's brush for a control, as the theme the control is shown in has it.</summary>
internal static class Theming
{
    public static IBrush Brush(Control control, string key) =>
        control.TryFindResource(key, control.ActualThemeVariant, out object? found) && found is IBrush brush ? brush : Brushes.Gray;

    public static T? Find<T>(Control control, string key) where T : class =>
        control.TryFindResource(key, control.ActualThemeVariant, out object? found) ? found as T : null;
}
