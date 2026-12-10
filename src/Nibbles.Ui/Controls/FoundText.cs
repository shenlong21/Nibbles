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
}
