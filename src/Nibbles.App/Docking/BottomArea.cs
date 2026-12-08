using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>The panel under the editor: one window across it, or two side by side with a divider between them.</summary>
internal sealed class BottomArea : Grid
{
    private readonly Panel left = new();
    private readonly Panel right = new();
    private readonly HairlineSplitter divider = new() { ResizeDirection = GridResizeDirection.Columns, Width = Gaps.Tight, IsVisible = false };

    public BottomArea()
    {
        ColumnDefinitions = new ColumnDefinitions("*,0,0");
        divider.Bind(HairlineSplitter.BackgroundProperty, divider.GetResourceObservable(BrushKeys.Panel));
        SetColumn(divider, 1);
        SetColumn(right, 2);
        ThemeBackdrop picture = new(BackdropPlaces.ToolWindows) { ZIndex = 1 };
        SetColumnSpan(picture, 3);
        Children.Add(left);
        Children.Add(divider);
        Children.Add(right);
        Children.Add(picture);
    }

    /// <summary>Puts a window's view in its half, out of wherever it was.</summary>
    public void Put(Control view, bool atRight)
    {
        Panel half = atRight ? right : left;
        if (view.Parent == half)
        {
            return;
        }
        (view.Parent as Panel)?.Children.Remove(view);
        half.Children.Add(view);
    }

    /// <summary>Gives each half its room; one alone takes the whole panel.</summary>
    public void Lay(bool atLeft, bool atRight)
    {
        bool both = atLeft && atRight;
        if (both != divider.IsVisible || !both)
        {
            ColumnDefinitions[0].Width = atLeft ? GridLength.Star : new GridLength(0);
            ColumnDefinitions[1].Width = new GridLength(both ? Gaps.Tight : 0);
            ColumnDefinitions[2].Width = atRight ? GridLength.Star : new GridLength(0);
            divider.IsVisible = both;
        }
        left.IsVisible = atLeft;
        right.IsVisible = atRight;
    }
}
