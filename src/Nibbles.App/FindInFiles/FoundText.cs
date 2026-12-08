using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.Files;

namespace Nibbles.App.FindInFiles;

/// <summary>A found line's text as every list of them shows it: in the code's typeface, every match on it bold.</summary>
internal static class FoundText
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
}
