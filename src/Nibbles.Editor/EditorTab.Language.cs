using Avalonia;
using Avalonia.Threading;
using Nibbles.Core.Lsp;
using Nibbles.Editor.LanguageServers;
using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>An open file's language server: its diagnostics, its hover, its completion, and the notice when it is missing.</summary>
public sealed partial class EditorTab
{
    /// <summary>Servers the user said "not now" to for this run: their notice stays away.</summary>
    private static readonly HashSet<string> Declined = [];

    private LspDocument? language;
    private LspTyping? typing;
    private IReadOnlyList<Diagnostic> serverDiagnostics = [];
    private IReadOnlyList<Diagnostic> jsonDiagnostics = [];

    public LspDocument? Language => language;

    /// <summary>Starts this file's language server, if there is one for its kind and the text is one to send. A null
    /// folder is a window with none: the server is given no root.</summary>
    public void AttachLanguage(LspHub hub, string? folder)
    {
        if (IsRemote || language is not null || large != LargeMode.None || Editor.Document.Snapshot.Length > Limits.HighlightedText
            || LspServers.For(file.Path) is not { } kind)
        {
            return;
        }
        language = new LspDocument(Editor, file.Path, kind, folder, hub);
        language.StateChanged += () => PropertyChanged?.Invoke(this, new(nameof(ServerNotice)));
        language.DiagnosticsChanged += found =>
        {
            serverDiagnostics = found;
            ShowMarks();
        };
        Hover.Sources.Add(new LspHover(language, WordAt));
        typing = new LspTyping(Editor, language, Hover, completions);
        _ = language.StartAsync();
    }

    /// <summary>Starts the language server again, for a server that has just been installed, a folder that has just been
    /// trusted, or with
    /// <paramref name="moved"/> whatever it is doing, for a window that has been given a folder.</summary>
    public void RestartLanguage(LspHub hub, string? folder, bool moved = false)
    {
        if (language is not null && (moved || language.State is LspState.Missing or LspState.Failed or LspState.Untrusted))
        {
            // What the old one said goes with it; the new one says it again.
            serverDiagnostics = [];
            ShowMarks();
            Hover.Sources.RemoveAll(source => source is LspHover);
            language.Dispose();
            language = null;
            typing?.Detach();
            typing = null;
            AttachLanguage(hub, folder);
        }
    }

    /// <summary>The server this file's kind has that is not installed, or null.</summary>
    public LspServerKind? MissingServer => language is { State: LspState.Missing } && !Declined.Contains(language.Kind.Id) ? language.Kind : null;

    public void DeclineServer()
    {
        if (language is not null)
        {
            Declined.Add(language.Kind.Id);
            PropertyChanged?.Invoke(this, new(nameof(ServerNotice)));
        }
    }

    /// <summary>What to say of a language server that is missing or would not start, or null.</summary>
    public string? ServerNotice => language switch
    {
        { State: LspState.Missing } when MissingServer is { } kind =>
            $"{kind.Name} would add problems, hover, completion and rename to {Languages.Extension(Source)} files. It is not installed.",
        { State: LspState.Failed } failed => $"{failed.Kind.Name} is installed but did not start.",
        _ => null,
    };

    /// <summary>Asks for the list of completions now.</summary>
    public void Complete() => typing?.Invoke();

    /// <summary>What is wrong in the file: its language server's diagnostics, or else its JSON check's.</summary>
    public IReadOnlyList<Diagnostic> Problems => serverDiagnostics.Count > 0 ? serverDiagnostics : jsonDiagnostics;

    /// <summary>Raised when <see cref="Problems"/> changes.</summary>
    public event Action? ProblemsChanged;

    private void ShowMarks()
    {
        Marks.Set(Problems);
        ProblemsChanged?.Invoke();
    }

    private (int Start, int Length) WordAt(int offset)
    {
        var text = Editor.Document.Snapshot;
        int start = offset;
        while (start > 0 && IsWord(text[start - 1]))
        {
            start--;
        }
        int end = offset;
        while (end < text.Length && IsWord(text[end]))
        {
            end++;
        }
        return (start, Math.Max(1, end - start));
    }

    private static bool IsWord(char c) => char.IsLetterOrDigit(c) || c is '_' or '-' or '$';

    /// <summary>The places the server says a symbol is defined, from the caret.</summary>
    public async Task<IReadOnlyList<LspLocation>> DefinitionsAsync() =>
        language is null ? [] : await language.DefinitionAsync(Editor.CaretOffset, CancellationToken.None);

    /// <summary>The places the server says the symbol at the caret is used.</summary>
    public async Task<IReadOnlyList<LspLocation>> UsagesAsync() =>
        language is null ? [] : await language.ReferencesAsync(Editor.CaretOffset, CancellationToken.None);

    /// <summary>The names the file declares: a Markdown file's headings, else what its language server says.</summary>
    public async Task<IReadOnlyList<LspSymbol>> SymbolsAsync()
    {
        if (IsMarkdown)
        {
            return MarkdownHeadings.Of(Editor.Text);
        }
        return language is null ? [] : await language.SymbolsAsync(CancellationToken.None);
    }

    /// <summary>The places the server says the symbol at the caret is used in this file, each read or written; none where there
    /// is no server or it says nothing.</summary>
    public async Task<IReadOnlyList<UsageHighlight>> HighlightsAsync()
    {
        if (language is null)
        {
            return [];
        }
        IReadOnlyList<LspHighlight> found = await language.HighlightsAsync(Editor.CaretOffset, CancellationToken.None);
        return [.. found.Select(highlight => new UsageHighlight(
            TextRange.FromBounds(language.OffsetAt(highlight.Range.Start), language.OffsetAt(highlight.Range.End)), highlight.Write))];
    }

    /// <summary>The server's edits for renaming the symbol at the caret, by file.</summary>
    public async Task<IReadOnlyDictionary<string, IReadOnlyList<LspTextEdit>>> RenameEditsAsync(string newName) =>
        language is null
            ? new Dictionary<string, IReadOnlyList<LspTextEdit>>()
            : await language.RenameAsync(Editor.CaretOffset, newName, CancellationToken.None);

    /// <summary>The word at the caret, which a rename starts from.</summary>
    public string WordAtCaret()
    {
        (int start, int length) = WordAt(Editor.CaretOffset);
        return Editor.Document.Snapshot.GetText(start, Math.Min(length, Editor.Document.Snapshot.Length - start)).Trim();
    }

    /// <summary>Where the caret's row ends, its left edge at the caret, in <paramref name="relativeTo"/>'s coordinates (what a popup
    /// opened under the caret is placed by); null where the editor is not shown.</summary>
    public Point? UnderCaret(Visual relativeTo)
    {
        Rect row = layer.Of(Editor.CaretOffset, 0);
        return layer.TranslatePoint(new Point(row.X, row.Bottom + Gaps.Hair), relativeTo);
    }

    /// <summary>Lays the text out by the language server; false where it has no formatter.</summary>
    public async Task<bool> FormatByServerAsync()
    {
        if (language is null || Editor.IsReadOnly)
        {
            return false;
        }
        Passenger.Text.IndentOptions indent = Indent;
        using CancellationTokenSource limit = new(TimeSpan.FromSeconds(15));
        try
        {
            return await language.FormatAsync(indent.Size, !indent.UseTabs, limit.Token);
        }
        catch (Exception failed) when (failed is OperationCanceledException or LspException or IOException)
        {
            return false;
        }
    }

    /// <summary>Puts the caret on an offset, as a jump from a definition does.</summary>
    public void GoToOffset(int offset)
    {
        Previewing = false;
        Editor.CaretOffset = offset;
        Dispatcher.UIThread.Post(() => Editor.Focus());
    }
}
