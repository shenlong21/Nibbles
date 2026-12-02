using Avalonia;

namespace Nibbles.App;

/// <summary>The line weights a border or a rule draws, and the sides it stands on: a BorderThickness or a stroke is one of
/// these, never a number of its own.</summary>
public static class Hairlines
{
    /// <summary>A line between areas or round a box.</summary>
    public const double Width = 1;

    /// <summary>The underline of the active tab, the ring that shows where a drag would land, a focus ring.</summary>
    public const double Thick = 2;

    /// <summary>The bar down the side of a selected row or a quotation.</summary>
    public const double Marker = 3;

    /// <summary>A line along the foot, under a header or a row.</summary>
    public static readonly Thickness Below = new(0, 0, 0, Width);

    /// <summary>A line along the top, over a footer.</summary>
    public static readonly Thickness Above = new(0, Width, 0, 0);

    /// <summary>A line down the left, between a page and the list before it.</summary>
    public static readonly Thickness Before = new(Width, 0, 0, 0);

    /// <summary>A line down the right.</summary>
    public static readonly Thickness After = new(0, 0, Width, 0);

    /// <summary>A line round all four sides.</summary>
    public static readonly Thickness Round = new(Width);

    /// <summary>The underline of the active tab.</summary>
    public static readonly Thickness Underline = new(0, 0, 0, Thick);

    /// <summary>The bar down the left of a selected row or a quotation.</summary>
    public static readonly Thickness Bar = new(Marker, 0, 0, 0);

    /// <summary>A popup's edge: a line round it, the crown along its top.</summary>
    public static readonly Thickness Popup = new(Width, Marker, Width, Width);

    /// <summary>The ring round a drop target.</summary>
    public static readonly Thickness Ring = new(Thick);
}
