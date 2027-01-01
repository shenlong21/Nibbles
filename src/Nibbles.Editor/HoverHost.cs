using Avalonia;
using Avalonia.Input;
using Avalonia.Threading;
using Nibbles.Core.Text;
using Passenger.Editor;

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
/// has rested (as long as the editor takes that to be), stays while the pointer is on the word or the card, so the card's words can be
/// selected and copied, and goes a moment after the pointer leaves both (<see cref="Timing.HoverLeave"/>), at a key, a
/// scroll or an edit. It lies on the editor's layer (<see cref="EditorLayer"/>).</summary>
public sealed class HoverHost
{
    private readonly CodeEditor editor;
    private readonly EditorLayer layer;
    private readonly InfoCard card = new() { IsVisible = false };
    private readonly DispatcherTimer leave = new() { Interval = Timing.HoverLeave };
    private CancellationTokenSource? asking;
    private (int Start, int End)? shown;

    /// <summary>Where the words began as the card was placed by them.</summary>
    private Point placed;

    public HoverHost(CodeEditor editor, EditorLayer layer)
    {
        this.editor = editor;
        this.layer = layer;
        layer.Children.Add(card);

        editor.Hovered += (_, e) =>
        {
            if (shown is not var (start, end) || e.Offset < start || e.Offset >= end)
            {
                _ = Ask(e.Offset, atCaret: false);
            }
        };
        editor.HoverEnded += (_, _) => asking?.Cancel();
        editor.PointerMoved += (_, e) => Moved(e.GetPosition(layer));
        editor.PointerExited += (_, _) => Left();
        card.PointerEntered += (_, _) =>
        {
            // The pointer has reached the card: it stays, and nothing else is asked for on the way there.
            leave.Stop();
            asking?.Cancel();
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
        editor.AddHandler(InputElement.KeyDownEvent, (_, _) => Hide(), Avalonia.Interactivity.RoutingStrategies.Tunnel);
        // The editor also says so as its folds are read again, with nothing moved.
        editor.ScrollChanged += (_, _) =>
        {
            if (shown is not var (start, _) || start > editor.Document.Snapshot.Length || layer.Of(start, 1).Position != placed)
            {
                Hide();
            }
        };
        editor.Document.Changed += (_, _) => Hide();
        // The card was placed for the editor as it was: resized or left, it goes.
        layer.SizeChanged += (_, _) => Hide();
        layer.DetachedFromVisualTree += (_, _) => Hide();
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
        asking?.Cancel();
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
            editor.Focus();
        }
    }

    private void Left()
    {
        if (card.IsVisible && !card.IsPointerOver)
        {
            leave.Stop();
            leave.Start();
        }
    }

    private void Moved(Point at)
    {
        if (shown is not var (start, end) || !card.IsVisible)
        {
            return;
        }
        if (layer.Of(start, end - start).Contains(at))
        {
            leave.Stop();
        }
        // Off the word the card goes after a moment, in which the pointer may reach it; moving on does not put that off.
        else if (!leave.IsEnabled)
        {
            leave.Start();
        }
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
        shown = (info.Start, info.Start + info.Length);
        Rect words = layer.Of(info.Start, info.Length);
        placed = words.Position;
        layer.Place(card, words, PopupFrame.Medium);
        if (atCaret)
        {
            leave.Stop();
        }
    }
}
