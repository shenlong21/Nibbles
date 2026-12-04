using Avalonia.Styling;
using TextMateSharp.Themes;

namespace Nibbles.Editor;

/// <summary>What the editor takes from the window's theme: word when it changes, and the code's colours for a variant. The
/// window's theme loader gives both (its <c>Themes.Changed</c> is this event, so every listener stays in one list).</summary>
public static class EditorTheme
{
    /// <summary>Raised when the theme changes, after its colours are in place.</summary>
    public static event Action? Changed;

    /// <summary>The code's colours (a TextMate theme) for a light or dark variant.</summary>
    public static Func<ThemeVariant, IRawTheme> Syntax { get; set; } =
        _ => throw new InvalidOperationException("The window has not given the editor its theme.");

    /// <summary>Tells every listener the theme changed.</summary>
    public static void RaiseChanged() => Changed?.Invoke();
}
