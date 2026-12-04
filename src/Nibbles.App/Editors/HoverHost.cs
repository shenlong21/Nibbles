using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using Nibbles.Core.Text;

namespace Nibbles.App.Editors;

/// <summary>What a hover says of a range of the text: the problems there, and any documentation (Markdown, as a language
/// server writes it).</summary>
internal sealed record HoverInfo(int Start, int Length, IReadOnlyList<Diagnostic> Problems, string? Markdown = null, bool Plain = false);

/// <summary>Where a hover's words come from. The editor asks each source in turn and shows the first that has something to
/// say; a language server is another source.</summary>
internal interface IHoverSource
{
    Task<HoverInfo?> HoverAsync(int offset, CancellationToken cancel);
}

/// <summary>The problems under an offset, from the editor's diagnostics.</summary>
internal sealed class DiagnosticHover(DiagnosticMarks marks) : IHoverSource
{
    public Task<HoverInfo?> HoverAsync(int offset, CancellationToken cancel)
    {
        List<Diagnostic> here = [.. marks.At(offset)];
        if (here.Count == 0 || marks.Range(here[0]) is not var (start, length))
        {
            return Task.FromResult<HoverInfo?>(null);
        }
        return Task.FromResult<HoverInfo?>(new HoverInfo(start, length, here));
    }
}

/// <summary>The card that shows when the pointer rests on a word, or when asked for at the caret. It shows after the pointer
/// has rested (<see cref="Timing.HoverRest"/>), stays while the pointer is on the word or the card, so the card's words can be
/// selected and copied, and goes a moment after the pointer leaves both (<see cref="Timing.HoverLeave"/>), at a key, a
/// scroll or an edit.</summary>
internal sealed class HoverHost
{
    private readonly TextEditor editor;
    private readonly TextView view;
    private readonly Panel layer;
    private readonly InfoCard card = new();
    private readonly Popup popup = new();
    private readonly DispatcherTimer rest = new() { Interval = Timing.HoverRest };
    private readonly DispatcherTimer leave = new() { Interval = Timing.HoverLeave };
    private CancellationTokenSource? asking;
    private int pending = -1;

    /// <summary>The offset whose card was dismissed by the pointer leaving, so that a pointer that comes to rest there again
    /// (a card that opens under a resting pointer takes it from the text, and gives it back when it closes) does not open
    /// the card afresh, round and round.</summary>
    private int dismissed = -1;
    private (int Start, int End)? shown;

    public HoverHost(TextEditor editor, Panel layer)
    {
        this.editor = editor;
        view = editor.TextArea.TextView;
        this.layer = layer;
        // The room round the card is where its shadow falls: the popup's window is as large as the card and this.
        card.Margin = Insets.Page;
        popup.Child = card;
        popup.PlacementTarget = view;
        popup.Placement = PlacementMode.AnchorAndGravity;
        popup.PlacementAnchor = PopupAnchor.BottomLeft;
        popup.PlacementGravity = PopupGravity.BottomRight;
        popup.IsLightDismissEnabled = false;
        layer.Children.Add(popup);

        view.PointerMoved += (_, e) => Moved(e.GetPosition(view));
        view.PointerExited += (_, _) => Left();
        card.PointerEntered += (_, _) => leave.Stop();
        card.PointerExited += (_, _) => Left();
        editor.TextArea.AddHandler(InputElement.KeyDownEvent, (_, _) => Hide(), Avalonia.Interactivity.RoutingStrategies.Tunnel);
        view.ScrollOffsetChanged += (_, _) => Hide();
        editor.TextChanged += (_, _) => Hide();
        rest.Tick += (_, _) =>
        {
            rest.Stop();
            _ = Ask(pending, atCaret: false);
        };
        leave.Tick += (_, _) =>
        {
            leave.Stop();
            if (card.IsPointerOver)
            {
                return;
            }
            dismissed = lastOffset;
            Hide();
        };
    }

    /// <summary>The sources of what a card says, asked in order.</summary>
    public List<IHoverSource> Sources { get; } = [];

    /// <summary>Shows the card for the caret now (Quick Information).</summary>
    public void ShowAtCaret()
    {
        dismissed = -1;
        _ = Ask(editor.CaretOffset, atCaret: true);
    }

    public void Hide()
    {
        rest.Stop();
        leave.Stop();
        asking?.Cancel();
        pending = -1;
        shown = null;
        popup.IsOpen = false;
    }

    private void Left()
    {
        rest.Stop();
        pending = -1;
        if (popup.IsOpen && !card.IsPointerOver)
        {
            leave.Stop();
            leave.Start();
        }
    }

    private int lastOffset = -1;

    private void Moved(Point at)
    {
        int offset = OffsetAt(at);
        if (offset != dismissed)
        {
            dismissed = -1;
        }
        else if (!popup.IsOpen)
        {
            return;
        }
        lastOffset = offset;
        if (offset >= 0 && shown is var (start, end) && offset >= start && offset <= end)
        {
            leave.Stop();
            return;
        }
        if (offset == pending)
        {
            return;
        }
        pending = offset;
        rest.Stop();
        if (popup.IsOpen)
        {
            leave.Stop();
            leave.Start();
        }
        if (offset >= 0)
        {
            rest.Start();
        }
    }

    /// <summary>The offset of the character under a point, or -1 where the point is not on one (past a line's end).</summary>
    private int OffsetAt(Point at)
    {
        if (!view.VisualLinesValid || view.GetPositionFloor(at) is not { } position)
        {
            return -1;
        }
        int offset = editor.Document.GetOffset(position.Location);
        if (offset >= editor.Document.TextLength)
        {
            return -1;
        }
        TextSegment character = new() { StartOffset = offset, Length = 1 };
        return BackgroundGeometryBuilder.GetRectsForSegment(view, character).Any(rect => rect.Contains(at)) ? offset : -1;
    }

    private async Task Ask(int offset, bool atCaret)
    {
        if (offset < 0 || Sources.Count == 0)
        {
            return;
        }
        asking?.Cancel();
        asking = new CancellationTokenSource();
        CancellationToken cancel = asking.Token;
        try
        {
            // Every source is heard: the problems of one and the documentation of another make one card.
            HoverInfo? info = null;
            foreach (IHoverSource source in Sources)
            {
                HoverInfo? said = await source.HoverAsync(offset, cancel);
                info = Combine(info, said);
            }
            if (info is null || cancel.IsCancellationRequested)
            {
                return;
            }
            Show(info, atCaret);
        }
        catch (OperationCanceledException)
        {
            // The pointer moved on.
        }
    }

    private static HoverInfo? Combine(HoverInfo? first, HoverInfo? second)
    {
        if (first is null || second is null)
        {
            return first ?? second;
        }
        // The words' range is the documentation's where there is some: it is the word, where a problem's may be the line's end.
        HoverInfo ranged = second.Markdown is not null && first.Markdown is null ? second : first;
        return new HoverInfo(ranged.Start, ranged.Length, [.. first.Problems, .. second.Problems],
            first.Markdown ?? second.Markdown, first.Markdown is not null ? first.Plain : second.Plain);
    }

    /// <summary>Shows a card now for a place in the text (a signature as it is typed).</summary>
    public void ShowInfo(HoverInfo info) => Show(info, atCaret: true);

    private void Show(HoverInfo info, bool atCaret)
    {
        card.Clear();
        foreach (Diagnostic problem in info.Problems)
        {
            card.AddProblem(problem);
        }
        if (info.Markdown is { } markdown)
        {
            card.AddMarkdown(markdown, info.Plain);
        }
        if (!card.HasContent)
        {
            return;
        }
        TextSegment range = new() { StartOffset = info.Start, Length = Math.Max(1, info.Length) };
        Rect? place = BackgroundGeometryBuilder.GetRectsForSegment(view, range).Cast<Rect?>().FirstOrDefault();
        popup.PlacementRect = place ?? new Rect(0, 0, 1, 1);
        shown = (info.Start, info.Start + info.Length);
        popup.IsOpen = true;
        if (atCaret)
        {
            leave.Stop();
        }
    }
}
