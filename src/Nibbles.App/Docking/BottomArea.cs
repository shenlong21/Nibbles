using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>The panel under the editor: one window across it, or two side by side with a divider between them. Each half is a
/// <see cref="ToolPane"/>, as each half of a side is.</summary>
internal sealed class BottomArea : Grid
{
    private readonly HairlineSplitter divider = new() { ResizeDirection = GridResizeDirection.Columns, Width = Gaps.Tight, IsVisible = false };

    public BottomArea()
    {
        ColumnDefinitions = new ColumnDefinitions("*,0,0");
        divider.Bind(HairlineSplitter.BackgroundProperty, divider.GetResourceObservable(BrushKeys.Panel));
        SetColumn(divider, 1);
        SetColumn(Right, 2);
        Right.IsVisible = false;
        Children.Add(Left);
        Children.Add(divider);
        Children.Add(Right);
    }

    /// <summary>The left half, which has the whole panel while the right has no window.</summary>
    public ToolPane Left { get; } = new();

    public ToolPane Right { get; } = new();

    /// <summary>Gives each half its window, if it has one; one alone takes the whole panel.</summary>
    public void Lay(ToolWindow? atLeft, ToolWindow? atRight)
    {
        bool both = atLeft is not null && atRight is not null;
        if (both != divider.IsVisible || !both)
        {
            ColumnDefinitions[0].Width = atLeft is not null ? GridLength.Star : new GridLength(0);
            ColumnDefinitions[1].Width = new GridLength(both ? Gaps.Tight : 0);
            ColumnDefinitions[2].Width = atRight is not null ? GridLength.Star : new GridLength(0);
            divider.IsVisible = both;
        }
        Left.IsVisible = atLeft is not null;
        Right.IsVisible = atRight is not null;
        if (atLeft is not null)
        {
            Left.Show(atLeft);
        }
        if (atRight is not null)
        {
            Right.Show(atRight);
        }
    }
}
