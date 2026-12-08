using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.Ui;

/// <summary>The view of a side window, under the header its pane makes (docs/side-panels.md): any bars along its top (a
/// filter, a form) over a hairline each, then what it lists, in the one row's look (<see cref="ListRow.Content"/>,
/// <see cref="PanelSection"/>). Every side window's view is one: the dock refuses any other.</summary>
public class PanelView : DockPanel
{
    private int bars;

    protected override Type StyleKeyOverride => typeof(DockPanel);

    /// <summary>Puts <paramref name="content"/> in a bar of its own along the top, under those already there: in from the
    /// sides as a filter field is, a hairline under it. The bar is returned, to be hidden while it has nothing to do.</summary>
    public Border AddBar(Control content)
    {
        content.Margin = Insets.Filter;
        content.VerticalAlignment = VerticalAlignment.Center;
        Border bar = new() { MinHeight = Sizes.FilterRow, BorderThickness = Hairlines.Below, Child = content, [DockProperty] = Dock.Top };
        bar.Bind(Border.BorderBrushProperty, bar.GetResourceObservable(BrushKeys.BorderLine));
        // The bars stand before what fills the rest, whenever that was put in.
        Children.Insert(bars++, bar);
        return bar;
    }
}
