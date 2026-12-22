using Avalonia;
using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>One side of the window: a pane, or two with a divider between them where a window stands in each half.</summary>
internal sealed class SideArea : Grid
{
    private readonly HairlineSplitter divider = new() { ResizeDirection = GridResizeDirection.Rows, Height = Gaps.Tight, IsVisible = false };
    private double? slideWidth;

    public SideArea()
    {
        ClipToBounds = true;
        RowDefinitions = new RowDefinitions("*,0,0");
        divider.Bind(HairlineSplitter.BackgroundProperty, divider.GetResourceObservable(BrushKeys.Panel));
        SetRow(divider, 1);
        SetRow(Lower, 2);
        Lower.IsVisible = false;
        Children.Add(Upper);
        Children.Add(divider);
        Children.Add(Lower);
    }

    /// <summary>Whether the side slides in from the left edge (else the right), keeping its content pinned to the moving edge.</summary>
    public bool FromLeft { get; set; } = true;

    /// <summary>The full width to lay out children at while the side slides open or shut, so content clips instead of reflowing.</summary>
    public double? SlideWidth
    {
        get => slideWidth;
        set
        {
            if (slideWidth != value)
            {
                slideWidth = value;
                InvalidateMeasure();
                InvalidateArrange();
            }
        }
    }

    /// <summary>The upper half, which has the whole side while the lower has no window.</summary>
    public ToolPane Upper { get; } = new();

    public ToolPane Lower { get; } = new();

    /// <summary>Shows each half's window, if it has one; one alone takes the whole side.</summary>
    public void Lay(ToolWindow? upper, ToolWindow? lower)
    {
        bool both = upper is not null && lower is not null;
        // A divider that was dragged keeps its place while both halves stay.
        if (both != divider.IsVisible || !both)
        {
            RowDefinitions[0].Height = upper is not null ? GridLength.Star : new GridLength(0);
            RowDefinitions[1].Height = new GridLength(both ? Gaps.Tight : 0);
            RowDefinitions[2].Height = lower is not null ? GridLength.Star : new GridLength(0);
            divider.IsVisible = both;
        }
        Upper.IsVisible = upper is not null;
        Lower.IsVisible = lower is not null;
        if (upper is not null)
        {
            Upper.Show(upper);
        }
        if (lower is not null)
        {
            Lower.Show(lower);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (slideWidth is not { } target)
        {
            return base.MeasureOverride(availableSize);
        }
        Size measured = base.MeasureOverride(new Size(target, availableSize.Height));
        return new Size(Math.Min(measured.Width, availableSize.Width), measured.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (slideWidth is not { } target)
        {
            return base.ArrangeOverride(finalSize);
        }
        base.ArrangeOverride(new Size(target, finalSize.Height));
        if (FromLeft && finalSize.Width < target)
        {
            double shift = finalSize.Width - target;
            foreach (Control child in Children)
            {
                if (child.IsVisible)
                {
                    child.Arrange(new Rect(child.Bounds.X + shift, child.Bounds.Y, child.Bounds.Width, child.Bounds.Height));
                }
            }
        }
        return finalSize;
    }
}
