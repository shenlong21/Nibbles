using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.Lsp;
using Nibbles.Core.Text;

namespace Nibbles.Ui;

/// <summary>A card over the editor, every one alike: a diagnostic's message, a hover's documentation, a signature. Code is
/// drawn as the editor draws it, prose in the interface's font with its code spans and strong words, a problem with its
/// severity's mark. As wide as what it holds, up to the popups' Medium. It takes the pointer, and its words are selectable,
/// so they can be copied.</summary>
public sealed class InfoCard : Border
{
    private readonly StackPanel parts = new() { Spacing = Gaps.Small };

    public InfoCard()
    {
        Classes.Add(StyleClasses.Popup);
        Classes.Add(StyleClasses.Card);
        // A card held to a height (a long documentation beside a short editor) scrolls; its words wrap to its width.
        Child = new ScrollViewer { Content = parts, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    }

    protected override Type StyleKeyOverride => typeof(Border);

    public bool HasContent => parts.Children.Count > 0;

    public void Clear() => parts.Children.Clear();

    /// <summary>A problem: its severity's mark, its message, and where it comes from, set back.</summary>
    public void AddProblem(Diagnostic problem)
    {
        Ellipse mark = new()
        {
            Width = Sizes.Dot,
            Height = Sizes.Dot,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, Gaps.Small, Gaps.Normal, 0),
        };
        mark.Bind(Shape.FillProperty, mark.GetResourceObservable(Underlines.BrushKey(problem.Severity)));
        SelectableTextBlock words = new() { TextWrapping = TextWrapping.Wrap };
        words.Inlines!.Add(new Run(problem.Message));
        if (problem.Origin is { } origin)
        {
            words.Inlines.Add(new Run($"  {origin}") { FontSize = TextSizes.Small, Foreground = Theming.Brush(this, BrushKeys.Muted) });
        }
        DockPanel row = new() { LastChildFill = true };
        DockPanel.SetDock(mark, Dock.Left);
        row.Children.Add(mark);
        row.Children.Add(words);
        parts.Children.Add(row);
    }

    /// <summary>A hover's Markdown: its code in boxes, its prose as paragraphs.</summary>
    public void AddMarkdown(string markdown, bool plain = false)
    {
        foreach (HoverBlock block in HoverMarkdown.Blocks(markdown, plain))
        {
            parts.Children.Add(block.Code ? Code(block.Text) : Prose(block.Text));
        }
    }

    private SelectableTextBlock Prose(string text)
    {
        SelectableTextBlock block = new() { TextWrapping = TextWrapping.Wrap };
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            foreach (HoverSpan span in HoverMarkdown.Spans(lines[i]))
            {
                Run run = new(span.Text);
                if (span.Code)
                {
                    run.FontFamily = Theming.Find<FontFamily>(this, ResourceKeys.CodeFont) ?? FontFamily.Default;
                    run.Foreground = Theming.Brush(this, BrushKeys.MarkdownCode);
                }
                if (span.Strong)
                {
                    run.FontWeight = FontWeight.SemiBold;
                }
                block.Inlines!.Add(run);
            }
            if (i < lines.Length - 1)
            {
                block.Inlines!.Add(new LineBreak());
            }
        }
        return block;
    }

    private Border Code(string text)
    {
        SelectableTextBlock block = new() { Text = text, TextWrapping = TextWrapping.Wrap, Classes = { StyleClasses.Code, StyleClasses.Caption } };
        block.Bind(TextBlock.ForegroundProperty, block.GetResourceObservable(BrushKeys.EditorText));
        Border box = new() { Padding = Insets.Small, Child = block };
        box.Bind(Border.CornerRadiusProperty, box.GetResourceObservable(ResourceKeys.RadiusControl));
        box.Bind(BackgroundProperty, box.GetResourceObservable(BrushKeys.Editor));
        return box;
    }
}
