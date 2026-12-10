using Avalonia;

namespace Nibbles.Ui;

/// <summary>The corner radii: what a thing is decides its radius, never a number of its own.</summary>
public static class Radii
{
    /// <summary>A small mark: a key chip, a close button, a check box.</summary>
    public static readonly CornerRadius Small = new(4);

    /// <summary>A control, a menu item, a code block, a list row.</summary>
    public static readonly CornerRadius Control = new(6);

    /// <summary>A button of a toolbar, a stripe or a widget.</summary>
    public static readonly CornerRadius Tool = new(8);

    /// <summary>A popup, a card, a menu and the palette.</summary>
    public static readonly CornerRadius Card = new(10);

    /// <summary>A tab: a pill on its strip.</summary>
    public static readonly CornerRadius Tab = new(7);

    /// <summary>A count's badge: round.</summary>
    public static readonly CornerRadius Count = new(Sizes.Count / 2);

    /// <summary>A scrollbar's thumb.</summary>
    public static readonly CornerRadius Thumb = new(4);

    /// <summary>None: a caption button, which fills its corner.</summary>
    public static readonly CornerRadius None = new(0);
}
