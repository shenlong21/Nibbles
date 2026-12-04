using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>A row a person picks from, laid out by hand (a popup's results): one height with every list's and tree's
/// (<see cref="Sizes.Row"/>), the room at its sides, and the detail at its end (a file and line, a folder, keys) as every
/// row shows it.</summary>
public static class ListRow
{
    /// <summary>A row's height: a list's or a tree's.</summary>
    public const double Height = Sizes.Row;

    /// <summary>A row's own room at its sides.</summary>
    public static readonly Thickness Inset = new(Gaps.Tight, 0);

    /// <summary>A row's detail at its end: a wide step from the words before it, a tight one from the row's end.</summary>
    public static readonly Thickness Detail = new(Gaps.Wide, 0, Gaps.Tight, 0);

    /// <summary>A row's detail: muted at the caption's size, docked at the row's end (<see cref="Detail"/>), cut with an
    /// ellipsis where the row has no room for it.</summary>
    public static TextBlock DetailText()
    {
        TextBlock detail = new()
        {
            FontSize = TextSizes.Caption,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = Detail,
            TextTrimming = TextTrimming.CharacterEllipsis,
            [DockPanel.DockProperty] = Dock.Right,
        };
        detail.Bind(TextBlock.ForegroundProperty, detail.GetResourceObservable(BrushKeys.Muted));
        return detail;
    }
}
