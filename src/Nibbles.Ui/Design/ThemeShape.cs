using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>How round and how tall a theme makes the window: its corners, its tabs, its tool windows' headers and its popups'
/// edge. A palette names one of these (<c>"shape"</c>); the one a palette that names none has is the tokens' own
/// (<see cref="Radii"/>, <see cref="Sizes"/>, <see cref="Insets"/>).</summary>
public sealed record ThemeShape
{
    public CornerRadius Small { get; init; } = Radii.Small;

    public CornerRadius Control { get; init; } = Radii.Control;

    /// <summary>A chosen or hovered row's corners, which are the shape's controls' unless it names its own.</summary>
    public CornerRadius Row => RowCorners ?? Control;

    private CornerRadius? RowCorners { get; init; }

    /// <summary>The room a list's or tree's rows keep from its sides.</summary>
    public Thickness RowInset { get; init; } = Insets.Tree;

    public CornerRadius Tool { get; init; } = Radii.Tool;

    public CornerRadius Card { get; init; } = Radii.Card;

    public CornerRadius Count { get; init; } = Radii.Count;

    public CornerRadius Tab { get; init; } = Radii.Tab;

    public Thickness TabInset { get; init; } = Insets.Tab;

    public Thickness TabLabel { get; init; } = Insets.TabLabel;

    public double TabStrip { get; init; } = Sizes.TabStrip;

    public double Header { get; init; } = Sizes.Header;

    public Thickness ToolTitle { get; init; } = Insets.ToolTitle;

    public Thickness PopupEdge { get; init; } = Hairlines.Popup;

    /// <summary>Which edge of the open tab its mark runs along.</summary>
    public VerticalAlignment TabMark { get; init; } = VerticalAlignment.Bottom;

    /// <summary>How far the open tab's shadow falls and spreads; 0 and 0 is none.</summary>
    private double ShadowFall { get; init; } = 1;

    private double ShadowSpread { get; init; } = 2;

    /// <summary>How tall a tab's inside is: its strip's height less the room round it.</summary>
    public double TabHeight => TabStrip - TabInset.Top - TabInset.Bottom;

    public BoxShadows Shadow(Color colour) =>
        ShadowSpread == 0 ? default : new(new BoxShadow { OffsetY = ShadowFall, Blur = ShadowSpread, Color = colour });

    private static readonly ThemeShape Pill = new();

    /// <summary>The default's corners, with tabs that are flat on their strip.</summary>
    private static readonly ThemeShape Flat = Pill with { Tab = Radii.None, TabInset = Insets.None, ShadowFall = 0, ShadowSpread = 0 };

    private static readonly ThemeShape Square = Cornered(2) with
    {
        TabStrip = 30, Header = 30, ToolTitle = new(10, 0, 0, 0), TabMark = VerticalAlignment.Top,
    };

    private static readonly ThemeShape Stark = Cornered(4) with
    {
        TabStrip = 34, Header = 34, TabLabel = new(12, 0, 8, 0), ToolTitle = new(12, 0, 0, 0), PopupEdge = new(Hairlines.Thick),
    };

    private static readonly ThemeShape Glass = Cornered(0) with
    {
        TabStrip = 32, Header = 32, TabLabel = new(12, 0, 8, 0), ToolTitle = new(10, 0, 0, 0),
    };

    private static readonly ThemeShape Cards = Pill with
    {
        Control = new(8), Card = new(12), Tab = new(10, 10, 0, 0), TabInset = new(1, 6, 1, 0), TabLabel = new(14, 0, 8, 0),
        TabStrip = 40, PopupEdge = Hairlines.Round, ShadowFall = 0, ShadowSpread = 0,
    };

    private static readonly ThemeShape Soft = Pill with
    {
        Control = new(10), Tool = new(12), Card = new(16), Tab = new(99), TabInset = new(3, 6, 3, 6), TabLabel = new(14, 0, 8, 0),
        TabStrip = 40, Header = 40, ToolTitle = new(16, 0, 0, 0), PopupEdge = Hairlines.Round, ShadowFall = 2, ShadowSpread = 6,
    };

    private static ThemeShape Cornered(double radius) => Flat with
    {
        Small = new(radius), Control = new(radius), Tool = new(radius), Card = new(radius), Count = new(radius),
        PopupEdge = Hairlines.Round,
    };

    /// <summary>The shape of a name a palette gives (<c>ThemePalette.Shapes</c>).</summary>
    public static ThemeShape Of(string name) => name switch
    {
        "flat" => Flat,
        "square" => Square,
        "stark" => Stark,
        "glass" => Glass,
        "card" => Cards,
        "soft" => Soft,
        _ => Pill,
    };
}
