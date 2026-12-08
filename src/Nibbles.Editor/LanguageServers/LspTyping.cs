using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Nibbles.Core.Lsp;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor.LanguageServers;

/// <summary>What the language server offers while the user types: a list of completions under the caret (as a word is typed,
/// after a character the server names, or on Ctrl+Space) and the signature of the call being typed.</summary>
public sealed class LspTyping
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(180);

    private readonly CodeEditor editor;
    private readonly LspDocument document;
    private readonly HoverHost hover;
    private readonly DispatcherTimer pause = new() { Interval = Pause };
    private readonly CompletionList list;
    private CancellationTokenSource? asking;
    private char? triggered;

    public LspTyping(CodeEditor editor, LspDocument document, HoverHost hover, CompletionList list)
    {
        this.list = list;
        this.editor = editor;
        this.document = document;
        this.hover = hover;
        editor.Typed += OnTyped;
        pause.Tick += (_, _) =>
        {
            pause.Stop();
            _ = CompleteAsync(triggered, manual: false);
        };
    }

    /// <summary>Ctrl+Space: the list, at the caret, now.</summary>
    public void Invoke() => _ = CompleteAsync(null, manual: true);

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c is '_' or '-' or '$';

    /// <summary>Stops listening, for a server that is being started again.</summary>
    public void Detach()
    {
        editor.Typed -= OnTyped;
        pause.Stop();
        list.Close();
    }

    private void OnTyped(object? sender, string text)
    {
        if (text is not { Length: 1 } typed || document.State != LspState.Ready)
        {
            return;
        }
        char c = typed[0];
        if (document.Session is { } session)
        {
            if (session.Triggers("signatureHelpProvider").Contains(c) || session.Triggers("signatureHelpProvider", "retriggerCharacters").Contains(c))
            {
                _ = SignatureAsync();
            }
            if (session.Triggers("completionProvider").Contains(c))
            {
                triggered = c;
                pause.Stop();
                pause.Start();
                return;
            }
        }
        if (IsWordChar(c) && !list.IsOpen)
        {
            triggered = null;
            pause.Stop();
            pause.Start();
        }
    }

    private async Task CompleteAsync(char? trigger, bool manual)
    {
        asking?.Cancel();
        asking = new CancellationTokenSource();
        CancellationToken cancel = asking.Token;
        int caret = editor.CaretOffset;
        try
        {
            IReadOnlyList<LspCompletionItem> items = await document.CompleteAsync(caret, trigger, cancel);
            // The caret moved on while the server thought: the list is of another place.
            if (cancel.IsCancellationRequested || editor.CaretOffset < caret || items.Count == 0 || editor.CaretOffset - caret > 1)
            {
                return;
            }
            Show(items, manual);
        }
        catch (Exception failed) when (failed is OperationCanceledException or LspException or IOException)
        {
            // No list this time.
        }
    }

    private void Show(IReadOnlyList<LspCompletionItem> items, bool manual)
    {
        list.Close();
        // Where the typed word begins: what the server's edits replace, or the word's start before the caret.
        int start = items[0].Edit is { } range ? document.OffsetAt(range.Start) : WordStart(editor.CaretOffset);
        if (start > editor.CaretOffset)
        {
            return;
        }
        list.Open([.. items.GroupBy(i => i.Label).Select(g => g.First())
            .OrderBy(i => i.SortText, StringComparer.OrdinalIgnoreCase).Take(300)
            .Select(item => new LspCompletion(item, document))], start, manual);
    }

    private int WordStart(int offset)
    {
        int start = offset;
        while (start > 0 && IsWordChar(editor.Document.Snapshot[start - 1]))
        {
            start--;
        }
        return start;
    }

    private async Task SignatureAsync()
    {
        try
        {
            using CancellationTokenSource limit = new(TimeSpan.FromSeconds(3));
            int caret = editor.CaretOffset;
            LspSignature? signature = await document.SignatureAsync(caret, limit.Token);
            if (signature is null)
            {
                return;
            }
            StringBuilder words = new();
            words.Append("```\n").Append(signature.Label).Append("\n```");
            if (signature.Active >= 0 && signature.Active < signature.Parameters.Count && signature.Parameters[signature.Active].Length > 0)
            {
                words.Append("\n**").Append(signature.Parameters[signature.Active]).Append("**");
            }
            if (!string.IsNullOrWhiteSpace(signature.Documentation))
            {
                words.Append("\n\n").Append(signature.Documentation);
            }
            hover.ShowInfo(new HoverInfo(Math.Max(0, caret - 1), 1, [], words.ToString()));
        }
        catch (Exception failed) when (failed is OperationCanceledException or LspException or IOException)
        {
            // No help this time.
        }
    }
}

/// <summary>One line of the completion list, as Passenger's: its kind's badge, its name in the code's font and the server's
/// detail at its end; and what it puts in the text.</summary>
public sealed class LspCompletion(LspCompletionItem item, LspDocument document) : ICompletion
{
    public string Filter => item.FilterText;

    public Control Row()
    {
        (string letter, string brush) = KindBadges.Of(item.Kind);
        Border badge = Tags.Kind(letter, brush);
        badge.Margin = new Thickness(0, 0, Gaps.Normal, 0);
        DockPanel.SetDock(badge, Dock.Left);
        TextBlock detail = ListRow.DetailText();
        detail.Text = item.Detail?.ReplaceLineEndings(" ");
        detail.MaxWidth = Sizes.CompletionDetail;
        TextBlock label = new()
        {
            Text = item.Label,
            Classes = { StyleClasses.Code },
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        return new DockPanel { Children = { badge, detail, label } };
    }

    /// <summary>The chosen item's card, as a hover's: the server's detail as code, then its documentation.</summary>
    public Control? Card()
    {
        InfoCard card = new();
        if (!string.IsNullOrWhiteSpace(item.Detail))
        {
            card.AddMarkdown($"```\n{item.Detail.Trim()}\n```");
        }
        if (!string.IsNullOrWhiteSpace(item.Documentation))
        {
            card.AddMarkdown(item.Documentation.Length > Limits.Hint ? item.Documentation[..Limits.Hint] + "…" : item.Documentation);
        }
        return card.HasContent ? card : null;
    }

    public void Take(CodeEditor editor, int start, int caret)
    {
        int end = caret;
        if (item.Edit is { } range)
        {
            start = document.OffsetAt(range.Start);
            end = Math.Max(end, document.OffsetAt(range.End));
        }
        PlainSnippet? plain = item.Snippet ? Snippets.Plain(item.InsertText) : null;
        string text = plain?.Text ?? item.InsertText;
        end = Math.Min(end, editor.Document.Snapshot.Length);
        editor.ApplyEdits([new TextEdit(start, end - start, text)], SelectionSet.Single(start + (plain?.Caret ?? text.Length)));
    }
}
