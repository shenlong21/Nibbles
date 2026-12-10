using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>The mark beside what is chosen: a bar <see cref="Hairlines.Marker"/> broad, with rounded ends, along one side of
/// its host and kept clear of the host's corners (<see cref="Corners"/>, which a template binds to the host's own). It spans
/// its host whole, takes no room, and shows only while a style says so (Styles.axaml: a chosen row, the open stripe button,
/// the header of the window that has the keys). Its brush is <c>ChosenMarkBrush</c>, given by the style.</summary>
public sealed class ChosenMark : Control
{
    public static readonly StyledProperty<IBrush?> FillProperty = AvaloniaProperty.Register<ChosenMark, IBrush?>(nameof(Fill));

    /// <summary>The host's edge the bar runs along.</summary>
    public static readonly StyledProperty<Dock> SideProperty = AvaloniaProperty.Register<ChosenMark, Dock>(nameof(Side), Dock.Left);

    /// <summary>The host's corners, which the bar keeps clear of.</summary>
    public static readonly StyledProperty<CornerRadius> CornersProperty = AvaloniaProperty.Register<ChosenMark, CornerRadius>(nameof(Corners));

    static ChosenMark()
    {
        AffectsRender<ChosenMark>(FillProperty, SideProperty, CornersProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<ChosenMark>(false);
    }

    public IBrush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public Dock Side
    {
        get => GetValue(SideProperty);
        set => SetValue(SideProperty, value);
    }

    public CornerRadius Corners
    {
        get => GetValue(CornersProperty);
        set => SetValue(CornersProperty, value);
    }

    /// <summary>The bar, in the mark's own coordinates (its host's): along its side, between the corners there. Empty when
    /// the host is too small for it.</summary>
    public Rect Bar
    {
        get
        {
            Size size = Bounds.Size;
            CornerRadius corners = Corners;
            const double breadth = Hairlines.Marker;
            Rect bar = Side switch
            {
                Dock.Top => new Rect(corners.TopLeft, 0, size.Width - corners.TopLeft - corners.TopRight, breadth),
                Dock.Bottom => new Rect(corners.BottomLeft, size.Height - breadth, size.Width - corners.BottomLeft - corners.BottomRight, breadth),
                Dock.Right => new Rect(size.Width - breadth, corners.TopRight, breadth, size.Height - corners.TopRight - corners.BottomRight),
                _ => new Rect(0, corners.TopLeft, breadth, size.Height - corners.TopLeft - corners.BottomLeft),
            };
            return bar.Width >= breadth && bar.Height >= breadth ? bar : default;
        }
    }

    protected override Size MeasureOverride(Size availableSize) => default;

    public override void Render(DrawingContext context)
    {
        if (Fill is { } fill && Bar is { Width: > 0 } bar)
        {
            context.DrawRectangle(fill, null, bar, Hairlines.Marker / 2, Hairlines.Marker / 2);
        }
    }
}
