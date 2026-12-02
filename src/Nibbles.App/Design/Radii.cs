using Avalonia;

namespace Nibbles.App;

/// <summary>The corner radii: what a thing is decides its radius, never a number of its own.</summary>
public static class Radii
{
    /// <summary>A small mark: a key chip, a close button, a check box.</summary>
    public static readonly CornerRadius Small = new(4);

    /// <summary>A control, a menu item, a code block, a strip button.</summary>
    public static readonly CornerRadius Control = new(6);

    /// <summary>A popup, a card, a menu and the palette.</summary>
    public static readonly CornerRadius Card = new(10);

    /// <summary>A tab: rounded above, square where the underline is.</summary>
    public static readonly CornerRadius Tab = new(6, 6, 0, 0);

    /// <summary>None: a caption button, which fills its corner.</summary>
    public static readonly CornerRadius None = new(0);
}
