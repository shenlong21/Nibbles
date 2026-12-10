namespace Nibbles.Editor;

/// <summary>What the settings put on every editor of code (<see cref="CodeEditors.Apply"/>).</summary>
/// <param name="Size">The font size.</param>
/// <param name="LineSpacing">How many times the font's height a line takes.</param>
/// <param name="Ligatures">Whether the font may join characters.</param>
/// <param name="LineNumbers">Whether the gutter shows line numbers.</param>
/// <param name="WheelZoom">Whether Ctrl+wheel asks for another size rather than scrolling.</param>
/// <param name="Wrap">Whether long lines wrap.</param>
public sealed record EditorLook(double Size, double LineSpacing, bool Ligatures, bool LineNumbers, bool WheelZoom, bool Wrap);
