using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>One side of the window: a pane, or two with a divider between them where a window stands in each half.</summary>
internal sealed class SideArea : Grid
{
    private readonly HairlineSplitter divider = new() { ResizeDirection = GridResizeDirection.Rows, Height = Gaps.Tight, IsVisible = false };

    public SideArea()
    {
        RowDefinitions = new RowDefinitions("*,0,0");
        divider.Bind(HairlineSplitter.BackgroundProperty, divider.GetResourceObservable(BrushKeys.Panel));
        SetRow(divider, 1);
        SetRow(Lower, 2);
        Lower.IsVisible = false;
        Children.Add(Upper);
        Children.Add(divider);
        Children.Add(Lower);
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
}
