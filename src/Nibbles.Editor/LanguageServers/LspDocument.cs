using System.Text.Json.Nodes;
using Avalonia.Threading;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.Text;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor.LanguageServers;

/// <summary>Where a file stands with its language server.</summary>
public enum LspState
{
    /// <summary>No server serves this kind of file, or the text is not one to send.</summary>
    None,
    Starting,
    Ready,

    /// <summary>The server is not installed.</summary>
    Missing,

    /// <summary>The server is installed but did not start.</summary>
    Failed,
}

/// <summary>An editor's text as its language server knows it: opened with the server, kept in step as it changes (the changed
/// ranges, or the whole text when the server asks for that), and asked what the server can say of a place in it. What the
/// server finds wrong comes back as diagnostics.</summary>
public sealed class LspDocument : IDisposable
{
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(200);

    private readonly CodeEditor editor;
    private readonly string path;
    private readonly string? folder;
    private readonly LspHub hub;
    private readonly DispatcherTimer flushing = new() { Interval = Settle };
    private readonly List<LspChange> pending = [];
    private bool wholeText;
    private int version;
    private bool disposed;

    public LspDocument(CodeEditor editor, string path, LspServerKind kind, string? folder, LspHub hub)
    {
        this.editor = editor;
        this.path = path;
        this.folder = folder;
        this.hub = hub;
        Kind = kind;
        flushing.Tick += (_, _) => Flush();
    }

    public LspServerKind Kind { get; }

    public LspState State { get; private set; } = LspState.None;

    public LspSession? Session { get; private set; }

    public string Path => path;

    public event Action? StateChanged;

    /// <summary>The server's diagnostics for this file, whenever it publishes them.</summary>
    public event Action<IReadOnlyList<Diagnostic>>? DiagnosticsChanged;

    public async Task StartAsync()
    {
        SetState(LspState.Starting);
        LspSession? session = await hub.SessionAsync(Kind, folder);
        if (disposed)
        {
            return;
        }
        if (session is null)
        {
            SetState(Kind.Find(folder) is null ? LspState.Missing : LspState.Failed);
            return;
        }
        Session = session;
        session.Diagnosed += OnDiagnosed;
        editor.Document.ChangedFirst += OnChanged;
        version = 1;
        _ = session.OpenAsync(path, LspServerKind.LanguageId(path), version, editor.Text);
        SetState(LspState.Ready);
    }

    private void SetState(LspState state)
    {
        State = state;
        StateChanged?.Invoke();
    }

    // ---- keeping the server's copy of the text in step ----

    private void OnChanged(object? sender, DocumentChangedEventArgs e)
    {
        if (Session is not { } session)
        {
            return;
        }
        if (session.WantsFullText)
        {
            wholeText = true;
        }
        else
        {
            // The edits' places are of the text before the change, and the server applies one after another: last first.
            for (int i = e.Edits.Count - 1; i >= 0; i--)
            {
                TextEdit edit = e.Edits[i];
                pending.Add(new LspChange(new LspRange(Place(e.Before, edit.Start), Place(e.Before, edit.Start + edit.Length)), edit.Text));
            }
        }
        flushing.Stop();
        flushing.Start();
    }

    private static LspPosition Place(TextSnapshot text, int offset)
    {
        TextPosition position = text.GetPosition(offset);
        return new LspPosition(position.Line, position.Column);
    }

    /// <summary>Sends what has changed, now. Called before a question, so that the server answers about the text as it is.</summary>
    public void Flush()
    {
        flushing.Stop();
        if (Session is not { } session || (pending.Count == 0 && !wholeText))
        {
            return;
        }
        version++;
        LspChange[] changes = wholeText ? [new LspChange(null, editor.Text)] : [.. pending];
        pending.Clear();
        wholeText = false;
        _ = session.ChangeAsync(path, version, changes);
    }

    public void Saved()
    {
        Flush();
        if (Session is { } session)
        {
            _ = session.SaveAsync(path, editor.Text);
        }
    }

    private void OnDiagnosed(string file, JsonNode? list)
    {
        if (!string.Equals(file, path, Paths.Comparison))
        {
            return;
        }
        Dispatcher.UIThread.Post(() =>
        {
            if (!disposed)
            {
                DiagnosticsChanged?.Invoke(LspText.ReadDiagnostics(list, editor.Text));
            }
        });
    }

    // ---- places ----

    public LspPosition PositionAt(int offset) => Place(editor.Document.Snapshot, Math.Clamp(offset, 0, editor.Document.Snapshot.Length));

    public int OffsetAt(LspPosition position) => LspEdits.Offset(editor.Document.Snapshot, position);

    public bool Can(string capability) => State == LspState.Ready && Session?.Has(capability) == true;

    // ---- what can be asked ----

    public async Task<LspHoverResult?> HoverAsync(int offset, CancellationToken cancel)
    {
        if (!Can("hoverProvider"))
        {
            return null;
        }
        Flush();
        return await Session!.HoverAsync(path, PositionAt(offset), cancel);
    }

    public async Task<IReadOnlyList<LspLocation>> DefinitionAsync(int offset, CancellationToken cancel)
    {
        if (!Can("definitionProvider"))
        {
            return [];
        }
        Flush();
        return await Session!.DefinitionAsync(path, PositionAt(offset), cancel);
    }

    public async Task<IReadOnlyList<LspLocation>> ReferencesAsync(int offset, CancellationToken cancel)
    {
        if (!Can("referencesProvider"))
        {
            return [];
        }
        Flush();
        return await Session!.ReferencesAsync(path, PositionAt(offset), cancel);
    }

    public async Task<IReadOnlyList<LspSymbol>> SymbolsAsync(CancellationToken cancel)
    {
        if (!Can("documentSymbolProvider"))
        {
            return [];
        }
        Flush();
        return await Session!.SymbolsAsync(path, cancel);
    }

    /// <summary>The places the symbol at <paramref name="offset"/> is used in this file, each read or written; none where the
    /// server does not say, or not soon (<see cref="LspSession.QuickAnswer"/>).</summary>
    public async Task<IReadOnlyList<LspHighlight>> HighlightsAsync(int offset, CancellationToken cancel)
    {
        if (!Can("documentHighlightProvider"))
        {
            return [];
        }
        Flush();
        return await Session!.HighlightsWithinAsync(path, PositionAt(offset), LspSession.QuickAnswer, cancel);
    }

    /// <summary>The ranges the server says fold, with their kinds; none where it does not say.</summary>
    public async Task<IReadOnlyList<LspFoldingRange>> FoldingRangesAsync(CancellationToken cancel)
    {
        if (!Can("foldingRangeProvider"))
        {
            return [];
        }
        Flush();
        return await Session!.FoldingRangesAsync(path, cancel);
    }

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<LspTextEdit>>> RenameAsync(int offset, string newName, CancellationToken cancel)
    {
        if (!Can("renameProvider"))
        {
            return new Dictionary<string, IReadOnlyList<LspTextEdit>>();
        }
        Flush();
        return await Session!.RenameAsync(path, PositionAt(offset), newName, cancel);
    }

    public async Task<IReadOnlyList<LspCompletionItem>> CompleteAsync(int offset, char? trigger, CancellationToken cancel)
    {
        if (!Can("completionProvider"))
        {
            return [];
        }
        Flush();
        return await Session!.CompleteAsync(path, PositionAt(offset), trigger, cancel);
    }

    public async Task<LspSignature?> SignatureAsync(int offset, CancellationToken cancel)
    {
        if (!Can("signatureHelpProvider"))
        {
            return null;
        }
        Flush();
        return await Session!.SignatureAsync(path, PositionAt(offset), cancel);
    }

    /// <summary>Lays the whole text out as the server says; false if it can't.</summary>
    public async Task<bool> FormatAsync(int tabSize, bool spaces, CancellationToken cancel)
    {
        if (!Can("documentFormattingProvider"))
        {
            return false;
        }
        Flush();
        IReadOnlyList<LspTextEdit> edits = await Session!.FormatAsync(path, tabSize, spaces, cancel);
        LspEdits.Apply(editor, edits);
        return true;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        flushing.Stop();
        editor.Document.ChangedFirst -= OnChanged;
        if (Session is { } session)
        {
            session.Diagnosed -= OnDiagnosed;
            if (session.IsAlive)
            {
                _ = session.CloseAsync(path);
            }
        }
    }
}

/// <summary>Edits from a language server, put into an editor's text.</summary>
public static class LspEdits
{
    /// <summary>Applies edits whose ranges are all of the text as it is now, as one step to undo.</summary>
    public static void Apply(CodeEditor editor, IEnumerable<LspTextEdit> edits)
    {
        TextSnapshot text = editor.Document.Snapshot;
        List<TextEdit> changes = [];
        // Several put in at one place go in the order they were given.
        foreach (TextEdit edit in edits.Select(edit =>
        {
            int start = Offset(text, edit.Range.Start);
            return new TextEdit(start, Math.Max(0, Offset(text, edit.Range.End) - start), edit.NewText);
        }).OrderBy(edit => edit.Start).ThenBy(edit => edit.Length))
        {
            if (changes.Count > 0 && changes[^1] is { Length: 0 } before && before.Start == edit.Start)
            {
                changes[^1] = new TextEdit(edit.Start, edit.Length, before.Text + edit.Text);
            }
            else
            {
                changes.Add(edit);
            }
        }
        editor.ApplyEdits(changes);
    }

    public static int Offset(TextSnapshot text, LspPosition position)
    {
        LineSpan line = text.GetLine(Math.Clamp(position.Line, 0, text.LineCount - 1));
        return line.Start + Math.Clamp(position.Character, 0, line.Length);
    }
}
