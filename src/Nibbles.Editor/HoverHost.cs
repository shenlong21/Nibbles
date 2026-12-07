using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using Nibbles.Core.Text;

namespace Nibbles.Editor;

/// <summary>What a hover says of a range of the text: the problems there, and any documentation (Markdown, as a language
/// server writes it).</summary>
public sealed record HoverInfo(int Start, int Length, IReadOnlyList<Diagnostic> Problems, string? Markdown = null, bool Plain = false);

/// <summary>Where a hover's words come from. The editor asks each source in turn and shows the first that has something to
/// say; a language server is another source.</summary>
public interface IHoverSource
{
    Task<HoverInfo?> HoverAsync(int offset, CancellationToken cancel);
}

/// <summary>The problems under an offset, from the editor's diagnostics.</summary>
public sealed class DiagnosticHover(DiagnosticMarks marks) : IHoverSource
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
/// scroll or an edit.
///
/// The card is drawn inside the window, over the editor, and never in a popup window of its own: such a window takes the
/// pointer from the text wherever it covers it, its shadow's room included, which closed the card as it was being read.</summary>
public sealed class HoverHost
{
    private readonly TextEditor editor;
    private readonly TextView view;

    /// <summary>Where the card lies, over the editor: it takes no pointer where there is no card.</summary>
    private readonly Canvas layer = new() { ZIndex = 1 };

    private readonly InfoCard card = new() { IsVisible = false };
    private readonly DispatcherTimer rest = new() { Interval = Timing.HoverRest };
    private readonly DispatcherTimer leave = new() { Interval = Timing.HoverLeave };
    private CancellationTokenSource? asking;
    private int pending = -1;
    private (int Start, int End)? shown;

    public HoverHost(TextEditor editor, Panel host)
    {
        this.editor = editor;
        view = editor.TextArea.TextView;
        layer.Children.Add(card);
        host.Children.Add(layer);

        view.PointerMoved += (_, e) => Moved(e.GetPosition(view));
        view.PointerExited += (_, _) => Left();
        card.PointerEntered += (_, _) =>
        {
            // The pointer has reached the card: it stays, and nothing else is asked for on the way there.
            leave.Stop();
            rest.Stop();
            asking?.Cancel();
            pending = -1;
        };
        card.PointerExited += (_, _) => Left();
        card.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Hide();
                e.Handled = true;
            }
        };
        editor.TextArea.AddHandler(InputElement.KeyDownEvent, (_, _) => Hide(), Avalonia.Interactivity.RoutingStrategies.Tunnel);
        view.ScrollOffsetChanged += (_, _) => Hide();
        editor.TextChanged += (_, _) => Hide();
        // The card was placed for the editor as it was: resized or left, it goes.
        layer.SizeChanged += (_, _) => Hide();
        layer.DetachedFromVisualTree += (_, _) => Hide();
        rest.Tick += (_, _) =>
        {
            rest.Stop();
            _ = Ask(pending, atCaret: false);
        };
        leave.Tick += (_, _) =>
        {
            leave.Stop();
            if (!card.IsPointerOver)
            {
                // The card only: where the pointer now rests may be about to bring its own.
                Close();
            }
        };
    }

    /// <summary>The sources of what a card says, asked in order.</summary>
    public List<IHoverSource> Sources { get; } = [];

    /// <summary>Shows the card for the caret now (Quick Information).</summary>
    public void ShowAtCaret() => _ = Ask(editor.CaretOffset, atCaret: true);

    public void Hide()
    {
        rest.Stop();
        asking?.Cancel();
        pending = -1;
        Close();
    }

    private void Close()
    {
        leave.Stop();
        shown = null;
        // Hidden with the keys on it (its words were being copied), it gives them back to the text.
        bool keys = card.IsKeyboardFocusWithin;
        card.IsVisible = false;
        if (keys)
        {
            editor.TextArea.Focus();
        }
    }

    private void Left()
    {
        rest.Stop();
        pending = -1;
        if (card.IsVisible && !card.IsPointerOver)
        {
            leave.Stop();
            leave.Start();
        }
    }

    private void Moved(Point at)
    {
        int offset = OffsetAt(at);
        if (offset >= 0 && shown is var (start, end) && offset >= start && offset <= end)
        {
            leave.Stop();
            rest.Stop();
            pending = -1;
            return;
        }
        // Off the word the card goes after a moment, in which the pointer may reach it; moving on does not put that off.
        if (card.IsVisible && !leave.IsEnabled)
        {
            leave.Start();
        }
        if (offset == pending)
        {
            return;
        }
        pending = offset;
        rest.Stop();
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
        shown = (info.Start, info.Start + info.Length);
        Place(place ?? new Rect(0, 0, 1, 1));
        if (atCaret)
        {
            leave.Stop();
        }
    }

    /// <summary>Puts the card just under a range of the text (given in the view's coordinates), or over it where there is
    /// more room there, inside the editor and never over the range itself; too tall for that room, it scrolls.</summary>
    private void Place(Rect range)
    {
        Point at = view.TranslatePoint(range.TopLeft, layer) ?? range.TopLeft;
        Size room = layer.Bounds.Size;
        double under = at.Y + range.Height + Gaps.Hair;
        double roomUnder = Math.Max(0, room.Height - under);
        double roomOver = Math.Max(0, at.Y - Gaps.Hair);
        card.IsVisible = true;
        card.MaxWidth = Math.Min(PopupFrame.Medium, room.Width);
        card.MaxHeight = double.PositiveInfinity;
        card.Measure(Size.Infinity);
        bool below = card.DesiredSize.Height <= roomUnder || roomUnder >= roomOver;
        card.MaxHeight = below ? roomUnder : roomOver;
        card.Measure(Size.Infinity);
        Size size = card.DesiredSize;
        Canvas.SetLeft(card, Math.Clamp(at.X, 0, Math.Max(0, room.Width - size.Width)));
        Canvas.SetTop(card, below ? under : at.Y - Gaps.Hair - size.Height);
    }
}
