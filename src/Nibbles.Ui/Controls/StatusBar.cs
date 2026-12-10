using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>The window's status bar, as Passenger's: what was last said (or the file's path) at its left, and its items at its
/// right, each declared once by <see cref="Add"/> in the order they stand. It is a <see cref="ToolbarRow"/>: the words keep
/// up to <see cref="Sizes.StatusSaidLeast"/> of room, then an item that goes whole (the branch) goes, then the words are cut
/// with an ellipsis; the other items keep their room.</summary>
public sealed class StatusBar : Border
{
    private readonly TextBlock said = new()
    {
        Classes = { StyleClasses.Caption, StyleClasses.Muted },
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
        [ShrinkingRow.LeastProperty] = Sizes.StatusSaidLeast,
    };

    private readonly ShrinkingRow items = new() { Spacing = Gaps.Tight, VerticalAlignment = VerticalAlignment.Center, [DockPanel.DockProperty] = Dock.Right };

    private readonly Dictionary<StatusItem, Thickness> margins = [];

    private StatusItem? last;

    public StatusBar()
    {
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Frame).ToBinding();
        Height = Sizes.StatusBar;
        Child = new ToolbarRow
        {
            Margin = Insets.StatusBar,
            Children = { items, new ShrinkingRow { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Children = { said } } },
        };
    }

    /// <summary>What the bar says: the last thing done, or the file's path.</summary>
    public string? Said
    {
        get => said.Text;
        set => said.Text = value;
    }

    /// <summary>Puts an item at the bar's end, after those added before it. A click runs <paramref name="click"/>; with none it
    /// only reads. One <paramref name="apart"/> has room after it, from the items that follow; one that
    /// <paramref name="goesWhole"/> goes when the bar is too narrow for every item, before the words are cut. A <paramref name="name"/>
    /// lets a test find the item without its place in the bar.</summary>
    public StatusItem Add(string tip, string? keys = null, Action? click = null, string? icon = null, bool apart = false, bool goesWhole = false, string? name = null)
    {
        StatusItem item = new(icon, keys) { Changes = click is not null, Name = name };
        Tips.Set(item, tip, keys);
        if (click is not null)
        {
            item.Click += (_, _) => click();
        }
        // Every item keeps its width but one that goes whole: whole, or gone.
        ShrinkingRow.SetGoesWhole(item, goesWhole);
        ShrinkingRow.SetKeepsWidth(item, !goesWhole);
        margins[item] = apart ? Insets.StatusGroup : default;
        if (last is not null)
        {
            last.Margin = margins[last];
        }
        // The last item's words reach the bar's end, its padding left over it.
        item.Margin = Insets.StatusEnd;
        last = item;
        items.Children.Add(item);
        return item;
    }
}
