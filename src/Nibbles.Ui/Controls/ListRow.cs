using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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

    /// <summary>Where what a side window's row shows starts, from the row's own start, at a level of a tree: past the
    /// level's indent and the chevron's place, as the Explorer's icons stand. What lists in a panel starts here.</summary>
    public static double ContentStart(int level) =>
        (level * Sizes.TreeIndent) + Insets.TreeChevron.Left + Sizes.IconTiny + Insets.TreeChevron.Right + Insets.TreeIcon.Left;

    /// <summary>What a row of a side window's list shows (the list has the rows class): a lead text where the row's facts come
    /// first (<paramref name="before"/>, in the code's typeface, muted, as <c>ls -la</c>'s columns), an icon, a name, a detail set back
    /// after it, at the end a mark (a status letter), and before the mark the row's buttons, which show under the pointer
    /// and on the chosen row. A detail that is code (<paramref name="detailIsCode"/>) is in the code's typeface, muted, cut at
    /// its end, set back a wide step, and the name before it is strong. It stands at <see cref="ContentStart"/> of its level.</summary>
    public static DockPanel Content(Geometry? glyph, IBrush? tint, string name, string? detail = null, int level = 0,
        Control? mark = null, bool detailIsPath = false, bool detailIsCode = false, string? before = null, params Button[] actions)
    {
        DockPanel row = new()
        {
            Background = Brushes.Transparent,
            Height = Height,
            Margin = new Thickness(ContentStart(level) - Insets.TreeRow.Left, 0, 0, 0),
        };
        if (mark is not null)
        {
            mark.VerticalAlignment = VerticalAlignment.Center;
            mark.Margin = new Thickness(Gaps.Small, 0, 0, 0);
            DockPanel.SetDock(mark, Dock.Right);
            row.Children.Add(mark);
        }
        foreach (Button action in actions.Reverse())
        {
            action.Classes.Add(StyleClasses.RowAction);
            DockPanel.SetDock(action, Dock.Right);
            row.Children.Add(action);
        }
        if (before is not null)
        {
            TextBlock lead = new()
            {
                Text = before,
                Classes = { StyleClasses.Code, StyleClasses.Muted },
                Margin = new Thickness(0, 0, Gaps.Normal, 0),
                VerticalAlignment = VerticalAlignment.Center,
                [DockPanel.DockProperty] = Dock.Left,
            };
            row.Children.Add(lead);
        }
        PathIcon icon = new() { Data = glyph!, Margin = new Thickness(0, 0, Gaps.Tight, 0) };
        if (tint is not null)
        {
            icon.Foreground = tint;
        }
        Say(row, icon, name, detail, detailIsPath, detailIsCode);
        return row;
    }

    /// <summary>A row of a side window's list that starts with a mark of its own (a kind's badge) in place of an icon.</summary>
    public static DockPanel Marked(Control lead, string name, string? detail = null, int level = 0)
    {
        DockPanel row = new()
        {
            Background = Brushes.Transparent,
            Height = Height,
            Margin = new Thickness(ContentStart(level) - Insets.TreeRow.Left, 0, 0, 0),
        };
        lead.Margin = new Thickness(0, 0, Gaps.Small, 0);
        Say(row, lead, name, detail, detailIsPath: false);
        return row;
    }

    private static void Say(DockPanel row, Control lead, string name, string? detail, bool detailIsPath, bool detailIsCode = false)
    {
        DockPanel.SetDock(lead, Dock.Left);
        row.Children.Add(lead);
        // The name keeps its room; the detail takes what is left and is cut first.
        // A row that is a place with its code after it (a bookmark's File.cs:5) says the place in the strong weight.
        TextBlock title = new() { Text = name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        if (detailIsCode)
        {
            title.Classes.Add(StyleClasses.Strong);
        }
        DockPanel.SetDock(title, Dock.Left);
        row.Children.Add(title);
        // Always there, so that it, not the name, takes what room is left.
        row.Children.Add(new TextBlock
        {
            Text = detail,
            Classes = { StyleClasses.Muted, detailIsCode ? StyleClasses.Code : StyleClasses.Caption },
            Margin = new Thickness(detailIsCode ? Gaps.Wide : Gaps.Normal, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = detailIsPath ? TextTrimming.PrefixCharacterEllipsis : TextTrimming.CharacterEllipsis,
        });
    }

    /// <summary>A row of a tree kept in a list (Source Control's changed files): the tree's chevron in the tree's place
    /// where the row opens (<paramref name="open"/> is null for one that does not), its tick box where it has one, an icon,
    /// a name, a detail set back after it and a mark at the end. Rows of one level line up whether they open or not.</summary>
    public static DockPanel Tree(bool? open, CheckBox? box, (Geometry Glyph, IBrush Tint)? icon, string name,
        string? detail = null, int level = 0, Control? mark = null, bool detailIsPath = false)
    {
        DockPanel row = new()
        {
            Background = Brushes.Transparent,
            Height = Height,
            Margin = new Thickness((level * Sizes.TreeIndent) + Insets.TreeChevron.Left - Insets.TreeRow.Left, 0, 0, 0),
        };
        if (mark is not null)
        {
            mark.VerticalAlignment = VerticalAlignment.Center;
            mark.Margin = new Thickness(Gaps.Small, 0, 0, 0);
            DockPanel.SetDock(mark, Dock.Right);
            row.Children.Add(mark);
        }
        Panel slot = new() { Width = Sizes.IconTiny, Margin = new Thickness(0, 0, Insets.TreeChevron.Right + Insets.TreeIcon.Left, 0) };
        if (open is { } opened)
        {
            slot.Children.Add(new ToggleButton { Classes = { StyleClasses.TreeChevron }, IsChecked = opened, IsHitTestVisible = false, Focusable = false });
        }
        DockPanel.SetDock(slot, Dock.Left);
        row.Children.Add(slot);
        if (box is not null)
        {
            box.Margin = new Thickness(0, 0, Gaps.Tight, 0);
            DockPanel.SetDock(box, Dock.Left);
            row.Children.Add(box);
        }
        Control lead = icon is { } shown
            ? new PathIcon { Data = shown.Glyph, Foreground = shown.Tint, Margin = new Thickness(0, 0, Gaps.Tight, 0) }
            : new Panel();
        Say(row, lead, name, detail, detailIsPath);
        return row;
    }

    /// <summary>A row's own tick box, as small as the row allows: whether what the row names is taken.</summary>
    public static CheckBox Check() => new() { Classes = { StyleClasses.RowCheck }, VerticalAlignment = VerticalAlignment.Center, Focusable = false };

    /// <summary>A row's detail: muted at the caption's size, docked at the row's end (<see cref="Detail"/>), cut with an
    /// ellipsis where the row has no room for it.</summary>
    public static TextBlock DetailText()
    {
        TextBlock detail = new()
        {
            Classes = { StyleClasses.Muted, StyleClasses.Caption },
            VerticalAlignment = VerticalAlignment.Center,
            Margin = Detail,
            TextTrimming = TextTrimming.CharacterEllipsis,
            [DockPanel.DockProperty] = Dock.Right,
        };
        return detail;
    }
}
