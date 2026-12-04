using System.Text;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.CodeCompletion;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using Nibbles.Core.Lsp;
using Nibbles.App.Editors;

namespace Nibbles.App.Editors.LanguageServers;

/// <summary>What the language server offers while the user types: a list of completions under the caret (as a word is typed,
/// after a character the server names, or on Ctrl+Space) and the signature of the call being typed.</summary>
internal sealed class LspTyping
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(180);

    private readonly TextEditor editor;
    private readonly LspDocument document;
    private readonly HoverHost hover;
    private readonly DispatcherTimer pause = new() { Interval = Pause };
    private CompletionWindow? window;
    private CancellationTokenSource? asking;
    private char? triggered;

    public LspTyping(TextEditor editor, LspDocument document, HoverHost hover)
    {
        this.editor = editor;
        this.document = document;
        this.hover = hover;
        editor.TextArea.TextEntered += OnEntered;
        pause.Tick += (_, _) =>
        {
            pause.Stop();
            _ = CompleteAsync(triggered, manual: false);
        };
    }

    /// <summary>Ctrl+Space: the list, at the caret, now.</summary>
    public void Invoke() => _ = CompleteAsync(null, manual: true);

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c is '_' or '-' or '$';

    private void OnEntered(object? sender, TextInputEventArgs e)
    {
        if (e.Text is not { Length: 1 } typed || document.State != LspState.Ready)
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
        if (IsWordChar(c) && window is null)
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
        window?.Close();
        // Where the typed word begins: what the server's edits replace, or the word's start before the caret.
        int start = items[0].Edit is { } range ? document.OffsetAt(range.Start) : WordStart(editor.CaretOffset);
        int caret = editor.CaretOffset;
        if (start > caret)
        {
            return;
        }
        string typed = editor.Document.GetText(start, caret - start);
        CompletionWindow shown = new(editor.TextArea) { StartOffset = start, CloseWhenCaretAtBeginning = !manual };
        foreach (LspCompletionItem item in items.GroupBy(i => i.Label).Select(g => g.First())
            .OrderBy(i => i.SortText, StringComparer.OrdinalIgnoreCase).Take(300))
        {
            if (typed.Length == 0 || item.Label.Contains(typed, StringComparison.OrdinalIgnoreCase))
            {
                shown.CompletionList.CompletionData.Add(new LspCompletionData(item, document));
            }
        }
        if (shown.CompletionList.CompletionData.Count == 0)
        {
            return;
        }
        if (typed.Length > 0)
        {
            shown.CompletionList.SelectItem(typed);
        }
        window = shown;
        shown.Closed += (_, _) =>
        {
            if (window == shown)
            {
                window = null;
            }
        };
        shown.Show();
    }

    private int WordStart(int offset)
    {
        int start = offset;
        while (start > 0 && IsWordChar(editor.Document.GetCharAt(start - 1)))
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

/// <summary>One line of the completion list: what it shows, and what it puts in the text.</summary>
internal sealed class LspCompletionData(LspCompletionItem item, LspDocument document) : ICompletionData
{
    public IImage? Image => null;

    public string Text => item.Label;

    public object Content => item.Label;

    /// <summary>What the list tells of the chosen item beside it: the server's detail, then its documentation.</summary>
    public object? Description
    {
        get
        {
            string words = string.Join(Environment.NewLine + Environment.NewLine,
                new[] { item.Detail, item.Documentation }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (words.Length == 0)
            {
                return null;
            }
            return new TextBlock
            {
                Text = words.Length > Limits.Hint ? words[..Limits.Hint] + "…" : words,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = PopupFrame.Narrow,
            };
        }
    }

    public double Priority => 0;

    public void Complete(TextArea textArea, ISegment completionSegment, EventArgs insertionRequestEventArgs)
    {
        int start = completionSegment.Offset;
        int end = completionSegment.EndOffset;
        if (item.Edit is { } range)
        {
            start = document.OffsetAt(range.Start);
            end = Math.Max(end, document.OffsetAt(range.End));
        }
        textArea.Document.Replace(start, end - start, Plain(item.InsertText, item.Snippet));
    }

    /// <summary>A snippet's text with its tab stops taken out (their placeholders stay as the words they hold).</summary>
    private static string Plain(string text, bool snippet)
    {
        if (!snippet)
        {
            return text;
        }
        StringBuilder result = new();
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '$' && i + 1 < text.Length)
            {
                if (char.IsDigit(text[i + 1]))
                {
                    while (i + 1 < text.Length && char.IsDigit(text[i + 1]))
                    {
                        i++;
                    }
                    continue;
                }
                if (text[i + 1] == '{')
                {
                    int close = text.IndexOf('}', i);
                    string inside = close < 0 ? string.Empty : text[(i + 2)..close];
                    int colon = inside.IndexOf(':');
                    result.Append(colon >= 0 ? inside[(colon + 1)..] : string.Empty);
                    i = close < 0 ? text.Length : close;
                    continue;
                }
            }
            result.Append(text[i]);
        }
        return result.ToString();
    }
}
