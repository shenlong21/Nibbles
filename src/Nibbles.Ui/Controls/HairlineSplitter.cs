using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>The divider between two panes: a hairline, with a few pixels either side to grab it by, that turns the accent's
/// colour under the pointer and while it is dragged, so it is plain where it is and plain that it moves.</summary>
public sealed class HairlineSplitter : GridSplitter
{
    private bool dragging;

    static HairlineSplitter() => AffectsRender<HairlineSplitter>(BackgroundProperty);

    public HairlineSplitter()
    {
        Background = Brushes.Transparent;
        // The theme's template paints the ground over what the control draws, which hid the line: it is given nothing to
        // paint, and the ground and the line are both drawn here.
        Template = new FuncControlTemplate<GridSplitter>((_, _) => new Panel());
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    protected override Type StyleKeyOverride => typeof(GridSplitter);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        dragging = true;
        base.OnPointerPressed(e);
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        dragging = false;
        base.OnPointerReleased(e);
        InvalidateVisual();
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Background ?? Brushes.Transparent, new Rect(Bounds.Size));
        bool lit = dragging || IsPointerOver;
        IBrush line = Theming.Brush(this, lit ? BrushKeys.Accent : BrushKeys.BorderLine);
        bool vertical = Bounds.Height > Bounds.Width;
        Rect rect = vertical
            ? new Rect((Bounds.Width - Hairlines.Width) / 2, 0, lit ? Hairlines.Thick : Hairlines.Width, Bounds.Height)
            : new Rect(0, (Bounds.Height - Hairlines.Width) / 2, Bounds.Width, lit ? Hairlines.Thick : Hairlines.Width);
        context.FillRectangle(line, rect);
    }
}
