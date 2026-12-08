using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Block = Markdig.Syntax.Block;
using Inline = Markdig.Syntax.Inlines.Inline;

namespace Nibbles.Editor;

/// <summary>A rendered Markdown document, drawn with the app's own controls: no browser, and no HTML. Nothing is
/// fetched from a network for being looked at.</summary>
public sealed class MarkdownView : ScrollViewer
{
    private const long LargestImage = 10 * 1024 * 1024;

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseTaskLists()
        .UseEmphasisExtras()
        .UseAutoLinks()
        .DisableHtml()
        .Build();

    private readonly StackPanel body = new() { Spacing = Gaps.Wide, Margin = new Thickness(Gaps.Screen, Gaps.Page), MaxWidth = Sizes.Reading };
    private string folder = string.Empty;
    private string markdown = string.Empty;
    private double size = 14;

    public MarkdownView()
    {
        Focusable = true;
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
        Content = body;
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Editor).ToBinding();
        // Code colours are made for one theme, so the other draws again.
        ActualThemeVariantChanged += (_, _) => Draw();
        AttachedToVisualTree += (_, _) => EditorTheme.Changed += Draw;
        DetachedFromVisualTree += (_, _) => EditorTheme.Changed -= Draw;
    }

    protected override Type StyleKeyOverride => typeof(ScrollViewer);

    /// <summary>Raised for a link to a file beside the document.</summary>
    public event Action<string>? FileRequested;

    public void Show(string text, string documentFolder, double fontSize)
    {
        (markdown, folder, size) = (text, documentFolder, fontSize);
        Draw();
    }

    private void Draw()
    {
        body.Children.Clear();
        foreach (Block block in Markdown.Parse(markdown, Pipeline))
        {
            Add(body.Children, block, 0);
        }
    }

    private void Add(Avalonia.Controls.Controls into, Block block, int depth)
    {
        if (depth > 20)
        {
            return;
        }
        switch (block)
        {
            case HeadingBlock heading:
                double step = heading.Level switch { 1 => TextSizes.HeadingOne, 2 => TextSizes.HeadingTwo, _ => TextSizes.Prose };
                SelectableTextBlock title = Text(heading.Inline, size * step / TextSizes.Prose);
                title.FontWeight = FontWeight.SemiBold;
                into.Add(heading.Level <= 2 ? Ruled(title) : title);
                break;
            case ParagraphBlock paragraph:
                into.Add(Text(paragraph.Inline, size));
                break;
            case CodeBlock code:
                into.Add(Code(code));
                break;
            case ThematicBreakBlock:
                into.Add(Line(2));
                break;
            case QuoteBlock quote:
                into.Add(Quote(quote, depth));
                break;
            case ListBlock list:
                into.Add(List(list, depth));
                break;
            case Table table:
                into.Add(Grid(table, depth));
                break;
            case ContainerBlock container:
                foreach (Block child in container)
                {
                    Add(into, child, depth + 1);
                }
                break;
        }
    }

    private SelectableTextBlock Text(ContainerInline? inlines, double fontSize)
    {
        SelectableTextBlock text = new() { FontSize = fontSize, TextWrapping = TextWrapping.Wrap, LineHeight = fontSize * TextSizes.ProseLeading };
        Writing writing = new();
        if (inlines is not null)
        {
            Fill(text.Inlines!, inlines, writing, 0);
        }
        // A line holding a picture takes the picture's height.
        if (writing.HasPicture)
        {
            text.LineHeight = double.NaN;
        }
        if (writing.Links.Count > 0)
        {
            Listen(text, writing.Links);
        }
        return text;
    }

    /// <summary>How far a block's text has got, and where its links are in it.</summary>
    private sealed class Writing
    {
        public int Length;
        public bool HasPicture;
        public List<(int Start, int End, string Url)> Links { get; } = [];
    }

    private void Listen(SelectableTextBlock text, List<(int Start, int End, string Url)> links)
    {
        string? At(PointerEventArgs e)
        {
            var hit = text.TextLayout.HitTestPoint(e.GetPosition(text));
            return hit.IsInside
                ? links.FirstOrDefault(link => hit.TextPosition >= link.Start && hit.TextPosition < link.End).Url
                : null;
        }

        text.PointerMoved += (_, e) =>
        {
            string? url = At(e);
            text.Cursor = new Cursor(url is null ? StandardCursorType.Ibeam : StandardCursorType.Hand);
            Tips.Text(text, url);
        };
        // On release, and with nothing selected, so that dragging across a link selects it. The text block marks the
        // event handled for its selection.
        text.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left && text.SelectionStart == text.SelectionEnd && At(e) is { } url)
            {
                Follow(url);
            }
        }, Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void Fill(InlineCollection into, ContainerInline from, Writing writing, int depth)
    {
        void Write(Run run)
        {
            writing.Length += run.Text?.Length ?? 0;
            into.Add(run);
        }

        void Linked(string words, string url)
        {
            int start = writing.Length;
            Write(new Run(words.Length > 0 ? words : url) { Foreground = Resource(BrushKeys.SyntaxLink), TextDecorations = TextDecorations.Underline });
            writing.Links.Add((start, writing.Length, url));
        }

        foreach (Inline inline in from)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    string words = literal.Content.ToString();
                    // The space after a task's box is part of the box.
                    Write(new Run(literal.PreviousSibling is TaskList ? words.TrimStart() : words));
                    break;
                case CodeInline code:
                    Write(new Run(code.Content) { FontFamily = Font(), Foreground = Resource(BrushKeys.MarkdownCode) });
                    break;
                case LineBreakInline broken:
                    if (broken.IsHard)
                    {
                        writing.Length += Environment.NewLine.Length;
                        into.Add(new LineBreak());
                    }
                    else
                    {
                        Write(new Run(" "));
                    }
                    break;
                case TaskList:
                    // Drawn where a list's marks are.
                    break;
                case EmphasisInline emphasis when depth < 20:
                    Span span = emphasis.DelimiterChar switch
                    {
                        '~' => new Span { TextDecorations = TextDecorations.Strikethrough },
                        _ when emphasis.DelimiterCount == 2 => new Bold(),
                        _ => new Italic(),
                    };
                    Fill(span.Inlines, emphasis, writing, depth + 1);
                    into.Add(span);
                    break;
                case LinkInline { IsImage: true } image:
                    if (Picture(image) is { } picture)
                    {
                        writing.Length++;
                        writing.HasPicture = true;
                        into.Add(picture);
                    }
                    else
                    {
                        string name = Plain(image);
                        Linked($"[image: {(name.Length > 0 ? name : image.Url)}]", image.Url ?? string.Empty);
                    }
                    break;
                case LinkInline link:
                    Linked(Plain(link), link.Url ?? string.Empty);
                    break;
                case AutolinkInline auto:
                    Linked(auto.Url, auto.IsEmail ? "mailto:" + auto.Url : auto.Url);
                    break;
                case HtmlEntityInline entity:
                    Write(new Run(entity.Transcoded.ToString()));
                    break;
                case ContainerInline container when depth < 20:
                    Fill(into, container, writing, depth + 1);
                    break;
            }
        }
    }

    private static string Plain(ContainerInline container) => string.Concat(container.Descendants().Select(inline => inline switch
    {
        LiteralInline literal => literal.Content.ToString(),
        CodeInline code => code.Content,
        _ => string.Empty,
    }));

    /// <summary>Web and mail addresses open outside; a file beside the document opens here; nothing else does.</summary>
    private async void Follow(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? address) && address.Scheme is "http" or "https" or "mailto")
        {
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                await top.Launcher.LaunchUriAsync(address);
            }
        }
        else if (LocalFile(url) is { } file)
        {
            FileRequested?.Invoke(file);
        }
    }

    /// <summary>The file a relative address names, if it is there. Never a network share: opening one would hand the
    /// share's server the user's sign-in.</summary>
    private string? LocalFile(string url)
    {
        int cut = url.IndexOfAny(['#', '?']);
        string name = Uri.UnescapeDataString(cut >= 0 ? url[..cut] : url);
        if (name.Length == 0 || name.Contains(':') || name.StartsWith("//") || name.StartsWith(@"\\"))
        {
            return null;
        }
        try
        {
            string path = Path.GetFullPath(name.TrimStart('/', '\\'), folder);
            return !path.StartsWith(@"\\") && File.Exists(path) ? path : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>A picture from beside the document, or null where there is none to draw.</summary>
    private InlineUIContainer? Picture(LinkInline image)
    {
        string words = Plain(image);
        if (LocalFile(image.Url ?? string.Empty) is { } file && new FileInfo(file).Length <= LargestImage)
        {
            try
            {
                Bitmap bitmap = new(file);
                Image picture = new()
                {
                    Source = bitmap,
                    Stretch = Stretch.Uniform,
                    StretchDirection = StretchDirection.DownOnly,
                    MaxWidth = Math.Min(Sizes.Reading, bitmap.Size.Width),
                };
                Tips.Text(picture, words.Length > 0 ? words : null);
                Avalonia.Automation.AutomationProperties.SetName(picture, words);
                return new InlineUIContainer(picture);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException
                or InvalidOperationException or NotSupportedException)
            {
                // Not a picture that can be drawn; its words stand in.
            }
        }
        return null;
    }

    private Control Code(CodeBlock code)
    {
        string text = code.Lines.ToString().TrimEnd('\n', '\r').Replace("\r", string.Empty);
        SelectableTextBlock block = new() { FontFamily = Font(), FontSize = size * TextSizes.CodeScale, LineHeight = size * TextSizes.CodeLeading };
        foreach (Run run in CodeColours.Runs(text, (code as FencedCodeBlock)?.Info, ActualThemeVariant))
        {
            block.Inlines!.Add(run);
        }
        // As Passenger's: in a box of the field's edge, rounded as a control, on the editor's ground its colours are read on.
        return Rounded(new Border
        {
            Background = Resource(BrushKeys.Editor),
            BorderBrush = Resource(BrushKeys.FieldBorder),
            BorderThickness = new Thickness(Hairlines.Width),
            Padding = new Thickness(Gaps.Normal, Gaps.Small),
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                Content = block,
            },
        }, ResourceKeys.RadiusControl);
    }

    /// <summary>A border with the corners the theme gives such a thing.</summary>
    private static Border Rounded(Border border, string radius)
    {
        border.Bind(Border.CornerRadiusProperty, border.GetResourceObservable(radius));
        return border;
    }

    private Control Quote(QuoteBlock quote, int depth)
    {
        StackPanel inside = new() { Spacing = Gaps.Normal, Opacity = Fades.Soft };
        foreach (Block child in quote)
        {
            Add(inside.Children, child, depth + 1);
        }
        // As Passenger's: a bar in the rules' colour, the words set back.
        return new Border
        {
            BorderBrush = Resource(BrushKeys.PopupBorder),
            BorderThickness = Hairlines.Bar,
            Padding = new Thickness(Gaps.Group, Gaps.Hair),
            Child = inside,
        };
    }

    private Control List(ListBlock list, int depth)
    {
        StackPanel items = new() { Spacing = Gaps.Tight };
        int number = int.TryParse(list.OrderedStart, out int start) ? start : 1;
        foreach (Block item in list)
        {
            if (item is not ListItemBlock entry)
            {
                continue;
            }
            TaskList? task = (entry.FirstOrDefault() as ParagraphBlock)?.Inline?.FirstChild as TaskList;
            DockPanel row = new();
            Control mark = task is not null ? Box(task.Checked) : new TextBlock
            {
                Text = list.IsOrdered ? $"{number++}." : "•",
                Width = Sizes.Control,
                FontSize = size,
                LineHeight = size * TextSizes.ProseLeading,
                TextAlignment = TextAlignment.Right,
                Padding = new Thickness(0, 0, Gaps.Normal, 0),
                VerticalAlignment = VerticalAlignment.Top,
            };
            DockPanel.SetDock(mark, Dock.Left);
            row.Children.Add(mark);
            StackPanel content = new() { Spacing = Gaps.Tight };
            foreach (Block child in entry)
            {
                Add(content.Children, child, depth + 1);
            }
            row.Children.Add(content);
            items.Children.Add(row);
        }
        return items;
    }

    private Control Box(bool done)
    {
        Border box = new()
        {
            Width = Sizes.IconSmall,
            Height = Sizes.IconSmall,
            BorderThickness = Hairlines.Round,
            BorderBrush = Resource(done ? BrushKeys.Accent : BrushKeys.Muted),
            Background = done ? Resource(BrushKeys.Accent) : null,
            Margin = new Thickness(Gaps.Small, (size * TextSizes.ProseLeading - Sizes.IconSmall) / 2, Gaps.Normal, 0), // design-rule: drawn (centres the box on the first line)
            VerticalAlignment = VerticalAlignment.Top,
            Child = done
                ? new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse("M2.5,6 L5,8.5 L9.5,3.5"), Stroke = Brushes.White, StrokeThickness = Hairlines.Thick }
                : null,
        };
        Rounded(box, ResourceKeys.RadiusSmall);
        Avalonia.Automation.AutomationProperties.SetName(box, done ? "Done" : "Not done");
        return box;
    }

    private Control Grid(Table table, int depth)
    {
        List<TableRow> rows = [.. table.OfType<TableRow>()];
        int columns = rows.Count == 0 ? 0 : rows.Max(row => row.Count);
        Grid grid = new() { HorizontalAlignment = HorizontalAlignment.Left };
        for (int c = 0; c < columns; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        }
        for (int r = 0; r < rows.Count; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (int c = 0; c < rows[r].Count; c++)
            {
                StackPanel content = new() { MaxWidth = Sizes.Cell };
                foreach (Block child in (TableCell)rows[r][c])
                {
                    Add(content.Children, child, depth + 1);
                }
                TableColumnAlign? align = c < table.ColumnDefinitions.Count ? table.ColumnDefinitions[c].Alignment : null;
                content.HorizontalAlignment = align switch
                {
                    TableColumnAlign.Center => HorizontalAlignment.Center,
                    TableColumnAlign.Right => HorizontalAlignment.Right,
                    _ => HorizontalAlignment.Left,
                };
                if (rows[r].IsHeader)
                {
                    content.SetValue(TextElement.FontWeightProperty, FontWeight.SemiBold);
                }
                // The rules between cells only: the table's frame draws its edges.
                bool beforeAnother = c < columns - 1;
                bool aboveAnother = r < rows.Count - 1;
                Border cell = new()
                {
                    BorderBrush = Resource(BrushKeys.PopupBorder),
                    BorderThickness = new Thickness(0, 0, beforeAnother ? Hairlines.Width : 0, aboveAnother ? Hairlines.Width : 0),
                    Padding = new Thickness(Gaps.Normal, Gaps.Small),
                    Background = rows[r].IsHeader ? Resource(BrushKeys.Hover) : null,
                    Child = content,
                };
                Avalonia.Controls.Grid.SetRow(cell, r);
                Avalonia.Controls.Grid.SetColumn(cell, c);
                grid.Children.Add(cell);
            }
        }
        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            // As Passenger's: a frame round the table, rounded as a control, its header row on the hover's tint.
            Content = Rounded(new Border
            {
                BorderBrush = Resource(BrushKeys.PopupBorder),
                BorderThickness = new Thickness(Hairlines.Width),
                ClipToBounds = true,
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = grid,
            }, ResourceKeys.RadiusControl),
        };
    }

    private Control Ruled(Control heading) => new StackPanel { Spacing = Gaps.Small, Children = { heading, Line(Hairlines.Width) } };

    private Border Line(double thickness) => new() { Height = thickness, Background = Resource(BrushKeys.PopupBorder) };

    private IBrush? Resource(string key) =>
        this.TryFindResource(key, ActualThemeVariant, out object? found) ? found as IBrush : null;

    private FontFamily Font() =>
        this.TryFindResource(ResourceKeys.CodeFont, out object? found) && found is FontFamily font ? font : FontFamily.Default;
}
