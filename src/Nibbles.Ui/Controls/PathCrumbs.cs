using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Nibbles.Ui;

/// <summary>One step of a path: its name, and what a click on it does, given the button so a menu can open under it.</summary>
public sealed record Crumb(string Name, Action<Control> Open);

/// <summary>A path as a line of buttons (<c>Button.crumb</c>) with a mark between, as Passenger's PathCrumbs: every part
/// whole where the room holds them; else the longest shortened first, to an ellipsis, but never narrower than
/// <see cref="Sizes.CrumbLeast"/>; and where even that is too much, the outermost parts give way, so the file stays.</summary>
public sealed class PathCrumbs : Panel
{
    /// <summary>The name a screen reader says for the field a typed path goes in.</summary>
    public const string PathName = "Path";

    private Func<string>? current;
    private Action<string>? go;
    private TextBox? entry;

    public PathCrumbs() => ClipToBounds = true;

    /// <summary>Whether the crumbs are given back to a typed path: the field stands in their place.</summary>
    public bool IsTyping => entry is not null;

    /// <summary>Lets a path be typed in place of the crumbs: a click on the empty end, or <see cref="BeginTyping"/>, puts a
    /// search field holding <paramref name="current"/>'s text there. Enter runs <paramref name="go"/> with what was typed;
    /// Escape, or leaving the field, gives the crumbs back.</summary>
    public void Typing(Func<string> current, Action<string> go)
    {
        this.current = current;
        this.go = go;
        Background = Brushes.Transparent;
    }

    /// <summary>Puts the field in the crumbs' place now (a key for it, Ctrl+L, calls this), where <see cref="Typing"/> was given.</summary>
    public void BeginTyping()
    {
        if (current is null || entry is not null)
        {
            return;
        }
        TextBox box = SearchBox.Of(PathName);
        box.Text = current();
        box.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.KeyModifiers == KeyModifiers.None && e.Key is Key.Enter or Key.Escape)
            {
                string typed = box.Text ?? "";
                bool enter = e.Key == Key.Enter;
                EndTyping();
                if (enter)
                {
                    go!(typed);
                }
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
        box.LostFocus += (_, _) => EndTyping();
        entry = box;
        Children.Add(box);
        Dispatcher.UIThread.Post(() =>
        {
            box.Focus();
            box.SelectAll();
        });
    }

    private void EndTyping()
    {
        if (entry is { } box)
        {
            entry = null;
            Children.Remove(box);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (current is not null && entry is null && ReferenceEquals(e.Source, this) && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginTyping();
            e.Handled = true;
        }
    }

    public void Show(IEnumerable<Crumb> path)
    {
        foreach (Control old in Children.Where(child => child != entry).ToList())
        {
            Children.Remove(old);
        }
        bool first = true;
        foreach (Crumb crumb in path)
        {
            if (!first)
            {
                Children.Add(new TextBlock { Text = "›", Classes = { StyleClasses.Muted }, VerticalAlignment = VerticalAlignment.Center });
            }
            first = false;
            Button button = new() { Content = crumb.Name, Classes = { StyleClasses.Crumb }, Focusable = false };
            button.Click += (_, _) => crumb.Open(button);
            Children.Add(button);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (entry is not null)
        {
            entry.Measure(availableSize);
            foreach (Control child in Children.Where(child => child != entry))
            {
                child.IsVisible = false;
            }
            return new Size(double.IsInfinity(availableSize.Width) ? entry.DesiredSize.Width : availableSize.Width, entry.DesiredSize.Height);
        }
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
        if (entry is not null)
        {
            entry.Arrange(new Rect(finalSize));
            return finalSize;
        }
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
