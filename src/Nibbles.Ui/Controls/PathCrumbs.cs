using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.Ui;

/// <summary>One step of a path: its name, and what a click on it does, given the button so a menu can open under it.</summary>
public sealed record Crumb(string Name, Action<Control> Open);

/// <summary>A path as a line of buttons (<c>Button.crumb</c>) with a mark between, as Passenger's PathCrumbs: every part
/// whole where the room holds them; else the longest shortened first, to an ellipsis, but never narrower than
/// <see cref="Sizes.CrumbLeast"/>; and where even that is too much, the outermost parts give way, so the file stays.</summary>
public sealed class PathCrumbs : Panel
{
    public PathCrumbs() => ClipToBounds = true;

    public void Show(IEnumerable<Crumb> path)
    {
        Children.Clear();
        foreach (Crumb crumb in path)
        {
            if (Children.Count > 0)
            {
                Children.Add(new TextBlock { Text = "›", Classes = { StyleClasses.Muted }, VerticalAlignment = VerticalAlignment.Center });
            }
            Button button = new() { Content = crumb.Name, Classes = { StyleClasses.Crumb }, Focusable = false };
            button.Click += (_, _) => crumb.Open(button);
            Children.Add(button);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (Control child in Children)
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
        }
        double width = Children.Sum(child => child.DesiredSize.Width);
        double height = Children.Count == 0 ? 0 : Children.Max(child => child.DesiredSize.Height);
        return new Size(Math.Min(width, availableSize.Width), height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double[] widths = [.. Children.Select(child => child.DesiredSize.Width)];
        // The widest a button may be for the line to fit: lowered from the widest to the least it may be.
        double Line(double cap) => Children.Select((child, i) => child is Button ? Math.Min(widths[i], cap) : widths[i]).Sum();
        double most = widths.DefaultIfEmpty(0).Max();
        while (most > Sizes.CrumbLeast && Line(most) > finalSize.Width)
        {
            most--;
        }
        for (int i = 0; i < widths.Length; i++)
        {
            if (Children[i] is Button)
            {
                widths[i] = Math.Min(widths[i], most);
            }
        }
        // A part and the mark after it give way together, from the start.
        double over = widths.Sum() - finalSize.Width;
        for (int i = 0; over > 0 && i + 2 < widths.Length; i += 2)
        {
            over -= widths[i] + widths[i + 1];
            widths[i] = widths[i + 1] = 0;
        }
        double at = 0;
        for (int i = 0; i < widths.Length; i++)
        {
            Children[i].IsVisible = true;
            Children[i].IsHitTestVisible = widths[i] > 0;
            Children[i].Opacity = widths[i] > 0 ? 1 : 0;
            Children[i].Arrange(new Rect(at, 0, widths[i], finalSize.Height));
            at += widths[i];
        }
        return finalSize;
    }
}
