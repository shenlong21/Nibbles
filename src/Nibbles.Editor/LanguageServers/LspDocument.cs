using System.Text.Json.Nodes;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.Text;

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

    private readonly TextEditor editor;
    private readonly string path;
    private readonly string folder;
    private readonly LspHub hub;
    private readonly DispatcherTimer flushing = new() { Interval = Settle };
    private readonly List<LspChange> pending = [];
    private bool wholeText;
    private int version;
    private bool disposed;

    public LspDocument(TextEditor editor, string path, LspServerKind kind, string folder, LspHub hub)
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
            SetState(Kind.Find() is null ? LspState.Missing : LspState.Failed);
            return;
        }
        Session = session;
        session.Diagnosed += OnDiagnosed;
        editor.Document.Changing += OnChanging;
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

    private void OnChanging(object? sender, DocumentChangeEventArgs e)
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
            // The positions are as the text stands before this change, which is how the server applies them one after another.
            pending.Add(new LspChange(new LspRange(PositionAt(e.Offset), PositionAt(e.Offset + e.RemovalLength)), e.InsertedText.Text));
        }
        flushing.Stop();
        flushing.Start();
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

    public LspPosition PositionAt(int offset)
    {
        TextLocation location = editor.Document.GetLocation(Math.Clamp(offset, 0, editor.Document.TextLength));
        return new LspPosition(location.Line - 1, location.Column - 1);
    }

    public int OffsetAt(LspPosition position)
    {
        TextDocument document = editor.Document;
        int line = Math.Clamp(position.Line + 1, 1, document.LineCount);
        DocumentLine found = document.GetLineByNumber(line);
        return found.Offset + Math.Clamp(position.Character, 0, found.Length);
    }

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
        LspEdits.Apply(editor.Document, edits);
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
        editor.Document.Changing -= OnChanging;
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

/// <summary>Edits from a language server, put into a document.</summary>
public static class LspEdits
{
    /// <summary>Applies edits whose ranges are all of the document as it is now, as one step to undo.</summary>
    public static void Apply(TextDocument document, IEnumerable<LspTextEdit> edits)
    {
        List<(int Start, int End, string Text)> spans = [];
        foreach (LspTextEdit edit in edits)
        {
            spans.Add((Offset(document, edit.Range.Start), Offset(document, edit.Range.End), edit.NewText));
        }
        if (spans.Count == 0)
        {
            return;
        }
        using (document.RunUpdate())
        {
            foreach ((int start, int end, string text) in spans.OrderByDescending(s => s.Start).ThenByDescending(s => s.End))
            {
                document.Replace(start, end - start, text);
            }
        }
    }

    private static int Offset(TextDocument document, LspPosition position)
    {
        DocumentLine line = document.GetLineByNumber(Math.Clamp(position.Line + 1, 1, document.LineCount));
        return line.Offset + Math.Clamp(position.Character, 0, line.Length);
    }
}
