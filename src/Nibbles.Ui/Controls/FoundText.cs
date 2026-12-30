using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.Files;

namespace Nibbles.Ui;

/// <summary>A found line as every list of them shows it (Find in Files, Usages, the Find window): its text in the code's
/// typeface with every match on it bold, and as a whole row with its file and line.</summary>
public static class FoundText
{
    public static TextBlock Of(SearchLine line)
    {
        TextBlock text = new() { Classes = { StyleClasses.Code }, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        int at = 0;
        foreach (SearchSpan span in line.Spans)
        {
            text.Inlines!.Add(new Run(line.Text[at..span.Start]));
            text.Inlines.Add(new Run(line.Text.Substring(span.Start, span.Length)) { FontWeight = FontWeight.Bold });
            at = span.Start + span.Length;
        }
        text.Inlines!.Add(new Run(line.Text[at..]));
        return text;
    }

    /// <summary>A line's row, Find in Files': its text with its matches bold, and its file's name and line at its end, muted,
    /// with the file's path from <paramref name="folder"/> as its tip.</summary>
    public static Control Row(SearchLine line, string folder)
    {
        TextBlock where = ListRow.DetailText();
        where.Text = $"{Path.GetFileName(line.File)} {line.Line}";
        DockPanel row = new() { Height = ListRow.Height, Children = { where, Of(line) } };
        Tips.Text(row, Path.GetRelativePath(folder, line.File));
        return row;
    }

    /// <summary>A usage's row, Passenger's: the file's icon and <c>file:line</c> first, then the code with its match bold, and
    /// at the end the kind of use (Declaration, Read, Write) muted where the server said it, else nothing. The file's path from
    /// <paramref name="folder"/>, or whole where that is null, is its tip.</summary>
    public static Control UsageRow(SearchLine line, string? folder, string? kind = null)
    {
        (Geometry glyph, IBrush tint) = FileLook.File(line.File);
        PathIcon icon = new() { Data = glyph, Foreground = tint, Margin = new Thickness(0, 0, Gaps.Tight, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(icon, Dock.Left);
        TextBlock where = ListRow.DetailText();
        where.Text = $"{Path.GetFileName(line.File)}:{line.Line}";
        where.Margin = new Thickness(0, 0, Gaps.Wide, 0);
        DockPanel.SetDock(where, Dock.Left);
        DockPanel row = new() { Height = ListRow.Height, Children = { icon, where } };
        if (!string.IsNullOrEmpty(kind))
        {
            TextBlock use = ListRow.DetailText();
            use.Text = kind;
            row.Children.Add(use);
        }
        row.Children.Add(Of(line));
        Tips.Text(row, folder is null ? line.File : Path.GetRelativePath(folder, line.File));
        return row;
    }
}
