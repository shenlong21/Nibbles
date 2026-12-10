using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>Every form (Settings, a connection), laid out one way, as Passenger's FormRows: the labels in one column at the
/// rows' left, as wide as the form's longest and wrapping past <see cref="Sizes.FormLabel"/>, each field filling the rest,
/// named by its label for a screen reader, its notes under it.</summary>
public static class FormRows
{
    /// <summary>The labels' column, shared by every row of a page.</summary>
    private const string Labels = "FormLabels";

    /// <summary>A choice to tick that stands by itself, outside a form's rows (a commit's Amend).</summary>
    public static CheckBox Option(string words) => new() { Content = words, MinWidth = 0 };

    /// <summary>A form's page: its rows, whose labels share one column.</summary>
    public static StackPanel Page(params Control[] rows)
    {
        StackPanel page = new() { Spacing = Gaps.Wide };
        Grid.SetIsSharedSizeScope(page, true);
        page.Children.AddRange(rows);
        return page;
    }

    /// <summary>A row: a label (none for what says itself, a tick box) and its field, with notes under the field.</summary>
    public static Grid Row(string? label, Control field, params TextBlock[] notes) => Row(label, field, out _, notes);

    /// <summary>A row, and its label, whose words a form may change.</summary>
    public static Grid Row(string? label, Control field, out TextBlock name, params TextBlock[] notes)
    {
        name = new TextBlock
        {
            Text = label ?? string.Empty,
            MaxWidth = Sizes.FormLabel,
            Margin = new Thickness(0, 0, Gaps.Wide, 0),
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid row = new()
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto) { SharedSizeGroup = Labels }, new ColumnDefinition(GridLength.Star) },
            RowDefinitions = { new RowDefinition(GridLength.Auto) { MinHeight = Sizes.Control } },
        };
        row.Children.Add(name);
        if (label is not null)
        {
            AutomationProperties.SetLabeledBy(field, name);
        }
        // A choice is as wide as the other fields, not as its longest answer.
        if (field is ComboBox)
        {
            field.HorizontalAlignment = HorizontalAlignment.Stretch;
        }
        field.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(field, 1);
        row.Children.Add(field);
        foreach (TextBlock note in notes)
        {
            row.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            note.Margin = new Thickness(0, Gaps.Tight, 0, 0);
            Grid.SetColumn(note, 1);
            Grid.SetRow(note, row.RowDefinitions.Count - 1);
            row.Children.Add(note);
        }
        return row;
    }

    /// <summary>An option's row on an options page (<see cref="OptionPages{T}"/>): its label, its editor and its note, with
    /// room under for why it is greyed, what a folder's files set over it, and a link that gives it its default back.</summary>
    public static OptionRow Setting(string label, Control editor, string? note = null) => new(label, editor, note);

    /// <summary>A field's note, under it: muted, at the caption's size, wrapping.</summary>
    public static TextBlock Note(string? words = null) => new()
    {
        Classes = { StyleClasses.Muted, StyleClasses.Caption },
        Text = words,
        TextWrapping = TextWrapping.Wrap,
    };

    /// <summary>A field filled by choosing (a file's path), with its button after it.</summary>
    public static DockPanel Browse(Control field, Button browse)
    {
        browse.Margin = new Thickness(Gaps.Small, 0, 0, 0);
        DockPanel.SetDock(browse, Dock.Right);
        return new DockPanel { Children = { browse, field } };
    }
}
