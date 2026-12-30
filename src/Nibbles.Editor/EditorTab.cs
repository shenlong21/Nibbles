using System.ComponentModel;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Nibbles.Core.Files;
using Nibbles.Core.History;
using Nibbles.Core.Scripts;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Text;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>An open file: its editor, and the autosave that writes it.</summary>
public sealed partial class EditorTab : ITab
{
    private readonly DispatcherTimer autosave = new() { Interval = Timing.Autosave };
    private readonly Gutter gutter;
    private readonly Panel host = new();
    private readonly EditorLayer layer;
    private readonly CompletionList completions;
    private FindBar? findBar;
    private MarkdownView? preview;
    private TextFile? onDisk;
    private RemoteFile? remote;
    private bool loading;
    private string? problem;
    private LargeMode large;
    private int longestLine;
    private bool showInPieces;

    /// <summary>A file on a server: what the tab knows of it, with nothing on this disk.</summary>
    private sealed record RemoteFile(string Name, string Key, string Title, Encoding Encoding);

    private EditorTab(TextFile? local, RemoteFile? remote, string text, double fontSize)
    {
        onDisk = local;
        this.remote = remote;
        // A remote file is written back as it is read, so a line too long to lay out is never reshaped: it is only shown, in pieces.
        showInPieces = remote is not null;
        Editor = CodeEditors.Create(fontSize);
        ReadConventions();
        // A local file is run here, in a shell this machine has; a remote one is run on the server, and only a script of a server's shell is.
        gutter = new Gutter(Editor) { Runnable = remote is null ? Shells.ForScript(file.Path) is not null : Languages.Of(remote.Name)?.RunsOnServer == true };
        Changes = new ChangeColumn(Editor);
        Editor.SetGutterColumns([new BookmarkColumn(Editor), gutter], [Changes]);
        Changes.Pressed += line => ChangePressed?.Invoke(line);
        gutter.RunRequested += () => RunRequested?.Invoke(Selection);

        // A line too long to lay out is shown laid out in lines (JSON) or in pieces, so that the window does not freeze.
        LargeShape shaped = LargeText.Shape(text, IsJson, AllowsComments, showInPieces);
        Show(shaped);
        LanguageName = CodeEditors.Highlight(Editor, Source, Limits.Highlights(shaped.Text));
        host.Children.Add(Editor);
        layer = new EditorLayer(Editor);
        Marks = new DiagnosticMarks(Editor);
        Hover = new HoverHost(Editor, layer);
        completions = new CompletionList(Editor, layer);
        Hover.Sources.Add(new DiagnosticHover(Marks));
        StartStructure();
        host.Children.Add(sticky!);
        host.Children.Add(layer);
        Editor.Document.Changed += (_, _) =>
        {
            if (loading)
            {
                return;
            }
            Dirty = true;
            if (!IsRemote)
            {
                autosave.Stop();
                autosave.Start();
            }
        };
        Editor.LostFocus += (_, _) => Save();
        autosave.Tick += (_, _) => Save();
    }

    /// <summary>The file on this disk. Only a local tab has one.</summary>
    private TextFile file => onDisk ?? throw new InvalidOperationException("A remote tab has no file on this disk.");

    /// <summary>The name a file is known by to colour, icon and language: its path, or a remote file's name.</summary>
    private string Source => remote?.Name ?? file.Path;

    /// <summary>Whether the file is on a server: nothing of it is on this disk, and it is written only when asked, by the one
    /// who opened it.</summary>
    public bool IsRemote => remote is not null;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised by the gutter's Run button, with the selected text, or null for the whole file.</summary>
    public event Action<string?>? RunRequested;

    /// <summary>Raised by a press on a change bar, with the line (from zero) pressed.</summary>
    public event Action<int>? ChangePressed;

    /// <summary>Raised with a text Local History should keep: what was just written, what another program wrote, or what
    /// is about to be dropped.</summary>
    public event Action<string, VersionKind>? Written;

    public CodeEditor Editor { get; }

    /// <summary>The gutter's change bars.</summary>
    public ChangeColumn Changes { get; }

    /// <summary>Shows bookmarks on lines (from zero), a numbered one's digit in the gutter's strip in place of the ribbon, and
    /// on the error stripe.</summary>
    public void ShowBookmarks(IReadOnlyList<int> lines, IReadOnlyDictionary<int, char>? digits = null) =>
        Editor.Decorations.SetBookmarks(lines, digits);

    /// <summary>What is wrong with the text, underlined, marked on the scrollbar and told on hover.</summary>
    public DiagnosticMarks Marks { get; }

    /// <summary>The card that tells what is under the pointer.</summary>
    public HoverHost Hover { get; }

    public Control View => host;

    public bool IsMarkdown => Languages.Of(Source)?.Markdown == true;

    /// <summary>Raised for a link in the preview to a file beside this one.</summary>
    public event Action<string>? FileRequested;

    /// <summary>Whether the rendered document is shown in place of its source.</summary>
    public bool Previewing
    {
        get => preview?.IsVisible == true;
        set
        {
            if (value && IsMarkdown)
            {
                Save();
                if (preview is null)
                {
                    preview = new MarkdownView();
                    preview.FileRequested += path => FileRequested?.Invoke(path);
                    host.Children.Add(preview);
                }
                // A remote document has no folder here, so the pictures and files beside it are not looked for.
                preview.Show(Editor.Text, remote is null ? System.IO.Path.GetDirectoryName(file.Path)! : string.Empty, Editor.FontSize);
                preview.IsVisible = true;
            }
            else if (preview is not null)
            {
                preview.IsVisible = false;
            }
            Editor.IsVisible = !Previewing;
            layer.IsVisible = !Previewing;
            if (Previewing)
            {
                findBar?.Close();
            }
            if (sticky is not null)
            {
                sticky.Opacity = Previewing ? 0 : 1;
                sticky.IsHitTestVisible = !Previewing;
            }
        }
    }

    public void Focus() => Dispatcher.UIThread.Post(() =>
    {
        if (Previewing)
        {
            preview!.Focus();
        }
        else
        {
            Editor.Focus();
        }
    });

    public void ScrollToCaretWhenShown()
    {
        void Scroll(object? sender, VisualTreeAttachmentEventArgs e)
        {
            Editor.AttachedToVisualTree -= Scroll;
            Dispatcher.UIThread.Post(() => Editor.GoTo(Editor.CaretPosition), DispatcherPriority.Background);
        }
        Editor.AttachedToVisualTree += Scroll;
    }

    /// <summary>The start of the text, as much as tells its line endings and indentation.</summary>
    public string Sample => Editor.Document.Snapshot.GetText(0, Math.Min(Editor.Document.Snapshot.Length, Limits.Sample));

    public string? Selection => Editor.Selections.Primary.IsEmpty ? null : Editor.SelectedText;

    /// <summary>Opens the bar that finds in this file, with or without the one that replaces.</summary>
    public void Find(bool replace, FindOptions options)
    {
        if (Previewing)
        {
            return;
        }
        Bar(options).Open(replace, Selection is { } text && !text.Contains('\n') ? text : null);
    }

    /// <summary>The find bar, made in the editor's layer the first time it is wanted.</summary>
    private FindBar Bar(FindOptions options)
    {
        if (findBar is null)
        {
            findBar = new FindBar(Editor, options);
            host.Children.Add(findBar);
        }
        return findBar;
    }

    /// <summary>Puts the caret on a match, selected, in the middle of the view.</summary>
    public void Go(int line, int column, int length)
    {
        // A place in the source is shown in the source.
        Previewing = false;
        TextSnapshot text = Editor.Document.Snapshot;
        LineSpan target = text.GetLine(Math.Clamp(line, 1, text.LineCount) - 1);
        int start = target.Start + Math.Clamp(column - 1, 0, target.Length);
        Editor.GoTo(text.GetPosition(start));
        Editor.Select(new TextRange(start, Math.Min(length, target.End - start)));
        Editor.Focus();
    }

    /// <summary>Puts a change's staged lines back, as one step to undo, and saves; false where the editor cannot.</summary>
    public bool Discard(ChangeHunk hunk)
    {
        // Git writes what it reads as UTF-8: lines it could not read that way must not go into the file.
        if (Editor.IsReadOnly || hunk.Before.Any(line => line.Contains('\uFFFD')))
        {
            return false;
        }
        string text = Editor.Text;
        (int start, int length, string lines) = hunk.Restore(text, text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n");
        Editor.ApplyEdits([new TextEdit(start, length, lines)]);
        Save();
        return true;
    }

    /// <summary>Shows in the gutter which lines differ from what is staged.</summary>
    public void Mark(IReadOnlyList<Nibbles.Core.SourceControl.ChangeMark> marks) => Editor.SetChangeMarks([.. marks.Select(mark =>
        mark.Kind == MarkKind.Deleted
            // A mark of no lines is a rule between two: after the line it names, or before the first.
            ? new Passenger.Text.ChangeMark(mark.First, 0, ChangeMarkKind.Deleted)
            : new Passenger.Text.ChangeMark(mark.First - 1, mark.Count, mark.Kind == MarkKind.Added ? ChangeMarkKind.Added : ChangeMarkKind.Modified))]);

    /// <summary>The file's path; a remote file's is its <c>sftp://</c> key, never to be used as a local path.</summary>
    public string Path => remote?.Key ?? file.Path;

    public string Name => remote?.Name ?? (UntitledNumber is { } number ? Scratch.NameOf(number) : System.IO.Path.GetFileName(file.Path));

    /// <summary>The number of an untitled file, which has no file of the person's yet (its text is kept in a scratch file
    /// until they choose where); null for a file.</summary>
    public int? UntitledNumber { get; private set; }

    public bool IsUntitled => UntitledNumber is not null;

    /// <summary>Whether an untitled file holds anything worth asking about before it is closed.</summary>
    public bool HasText => !string.IsNullOrWhiteSpace(Editor.Text);

    public string Title
    {
        get
        {
            string title = remote?.Title ?? Name;
            return Problem is null ? title : $"{title} ⚠";
        }
    }

    public Geometry Glyph => FileLook.File(Source).Glyph;

    public IBrush Tint => FileLook.File(Source).Tint;

    public string EncodingName => remote is null ? file.EncodingName : TextFile.NameOf(remote.Encoding);

    /// <summary>The bytes the text as it stands is written as, in the encoding it was read in, byte order mark first where it
    /// had one. Nothing is tidied: no trailing space is trimmed and no final newline is added, so a line nobody edited is
    /// written back byte for byte.</summary>
    /// <exception cref="EncoderFallbackException">The text holds a character the encoding cannot.</exception>
    /// <exception cref="InvalidOperationException">What is shown is a file cut into pieces, which is never written back.</exception>
    public byte[] Encoded()
    {
        if (large == LargeMode.InPieces)
        {
            throw new InvalidOperationException("A file shown in pieces is never written back.");
        }
        return TextFile.Encode(Editor.Text, remote?.Encoding ?? file.Encoding);
    }

    /// <summary>The encoding the person chose to read and keep the file in, over what its bytes suggest.</summary>
    private Encoding? chosen;

    /// <summary>Reads the file again as <paramref name="encoding"/>; edits not yet saved are saved first, and where they
    /// cannot be, nothing is read.</summary>
    public void ReopenAs(Encoding encoding)
    {
        if (IsRemote)
        {
            // Read again from the server by the one who opened it, which then gives <see cref="Replace"/> the text.
            return;
        }
        Save();
        if (Dirty)
        {
            return;
        }
        chosen = encoding;
        Reload();
    }

    /// <summary>Writes the file in <paramref name="encoding"/>, now and from here on.</summary>
    public void SaveAs(Encoding encoding)
    {
        if (large == LargeMode.InPieces)
        {
            return;
        }
        chosen = encoding;
        if (remote is not null)
        {
            // The next save writes in it; nothing is written now.
            remote = remote with { Encoding = encoding };
            Dirty = true;
            PropertyChanged?.Invoke(this, new(nameof(EncodingName)));
            return;
        }
        file.Encoding = encoding;
        Dirty = true;
        Save();
    }

    /// <summary>Writes every line's indentation in tabs or spaces, as one step to undo.</summary>
    public void ConvertIndentation(bool toTabs, int size)
    {
        string text = Editor.Text;
        string converted = Nibbles.Core.Text.Indentation.Convert(text, toTabs, size);
        if (converted != text && !Editor.IsReadOnly)
        {
            int line = Editor.CaretPosition.Line;
            Editor.Document.SetText(converted, Editor.Selections);
            Go(line + 1, 1, 0);
        }
        IndentOverride = (toTabs, size);
    }

    public bool Pinned
    {
        get => pinned;
        set
        {
            if (pinned != value)
            {
                pinned = value;
                PropertyChanged?.Invoke(this, new(nameof(Pinned)));
            }
        }
    }

    private bool pinned;

    public string LanguageName { get; private set; }

    /// <summary>Whether the editor holds text the file does not.</summary>
    public bool Dirty
    {
        get => dirty;
        private set
        {
            if (dirty != value)
            {
                dirty = value;
                PropertyChanged?.Invoke(this, new(nameof(IsDirty)));
            }
        }
    }

    public bool IsDirty => Dirty;

    private bool dirty;

    /// <summary>What the status bar's menu chose for how to indent, over what the text suggests.</summary>
    public (bool Tabs, int Size)? IndentOverride { get; set; }

    /// <summary>Writes every line break as <paramref name="newLine"/>, as one step to undo.</summary>
    public void ConvertLineEndings(string newLine)
    {
        string text = Editor.Text;
        string converted = text.ReplaceLineEndings(newLine);
        endingsChosen = true;
        Editor.Document.LineEnding = newLine;
        if (converted != text)
        {
            Editor.Document.SetText(converted, Editor.Selections);
        }
    }

    /// <summary>Why the text is not being saved, or null.</summary>
    public string? Problem
    {
        get => problem;
        private set
        {
            if (problem != value)
            {
                problem = value;
                PropertyChanged?.Invoke(this, new(nameof(Problem)));
                PropertyChanged?.Invoke(this, new(nameof(Title)));
            }
        }
    }

    public static EditorTab Open(string path, double fontSize)
    {
        (TextFile file, string text) = TextFile.Load(path);
        return new EditorTab(file, null, text, fontSize);
    }

    /// <summary>A file read from a server: no file on this disk, shown under <paramref name="title"/> and coloured by
    /// <paramref name="name"/>. <paramref name="key"/> is its <c>sftp://</c> address. It is written only through
    /// <see cref="Encoded"/> by whoever opened it: never by autosave, by losing focus or by <see cref="Save()"/>.</summary>
    public static EditorTab OpenRemote(string name, string key, string title, string text, Encoding encoding, double fontSize) =>
        new(null, new RemoteFile(name, key, title, encoding), text, fontSize);

    /// <summary>The file on the server was renamed or moved: the tab follows it, keeping its text, its edits and whether they
    /// are saved. Its title, tip, icon, colour and highlighting come from <paramref name="name"/> from now on, and
    /// <paramref name="key"/> is its new <c>sftp://</c> address.</summary>
    public void RenameRemote(string name, string key, string title)
    {
        if (remote is null)
        {
            throw new InvalidOperationException("Only a remote tab is renamed this way.");
        }
        remote = remote with { Name = name, Key = key, Title = title };
        Editor.Highlighter = null;
        LanguageName = CodeEditors.Highlight(Editor, Source, Limits.Highlights(Editor.Text));
        Editor.InvalidateMeasure();
        Editor.InvalidateVisual();
        foreach (string property in new[] { nameof(Path), nameof(Name), nameof(Title), nameof(Glyph), nameof(Tint), nameof(LanguageName), nameof(IsMarkdown) })
        {
            PropertyChanged?.Invoke(this, new(property));
        }
        if (Previewing && !IsMarkdown)
        {
            Previewing = false;
        }
    }

    /// <summary>An untitled file over its scratch file (<see cref="Scratch"/>), a new one or one left by the last run.</summary>
    public static EditorTab OpenUntitled(int number, string scratch, double fontSize)
    {
        (TextFile file, string text) = TextFile.Load(scratch);
        return new EditorTab(file, null, text, fontSize) { UntitledNumber = number };
    }

    /// <summary>Moves an untitled file to another workspace's place (<see cref="Scratch.MoveTo"/>), its text saved first.
    /// The tab stays, with its undo; its path, and its number where the old one was taken, are then another.</summary>
    /// <param name="workspace">The folder it moves to, or null for the window with none.</param>
    /// <param name="inUse">The numbers of the other untitled tabs.</param>
    /// <returns>Why it could not, and it stays where it was; null where it moved (or is not untitled).</returns>
    public string? MoveUntitled(string? workspace, Func<int, bool>? inUse = null)
    {
        if (UntitledNumber is not { } number)
        {
            return null;
        }
        Save();
        if (Dirty)
        {
            return Problem;
        }
        string from = file.Path;
        try
        {
            (int moved, string to) = Scratch.MoveTo(from, number, workspace, inUse);
            try
            {
                (onDisk, _) = TextFile.Load(to, file.Encoding);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                // Back where the tab still looks for it.
                AtomicFile.MoveOver(to, from);
                return failed.Message;
            }
            UntitledNumber = moved;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            return failed.Message;
        }
        ReadConventions();
        foreach (string property in new[] { nameof(Path), nameof(Name), nameof(Title) })
        {
            PropertyChanged?.Invoke(this, new(property));
        }
        return null;
    }

    public void Save() => Save(VersionKind.Saved);

    /// <summary>Writes the edits, Local History keeping them as made by <paramref name="kind"/>.</summary>
    public void Save(VersionKind kind)
    {
        autosave.Stop();
        if (IsRemote || large == LargeMode.InPieces)
        {
            // A remote file is saved by the one who opened it. What is shown in pieces is never written back.
            return;
        }
        if (!Dirty)
        {
            return;
        }
        try
        {
            Tidy();
            // Tidying the text is not an edit still to be saved.
            autosave.Stop();
            if (file.Save(Editor.Text) == SaveResult.Saved)
            {
                Dirty = false;
                Problem = null;
                language?.Saved();
                Written?.Invoke(Editor.Text, kind);
            }
            else
            {
                Problem = "This file was changed or deleted outside Nibbles, so your edits are not saved.";
            }
        }
        catch (EncoderFallbackException)
        {
            Problem = $"A character cannot be saved as {file.EncodingName}.";
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            Problem = $"Could not save: {failed.Message}";
        }
    }

    /// <summary>Takes in a change made on disk. Edits of the user's own are never replaced without asking.</summary>
    public void CheckDisk()
    {
        if (IsRemote)
        {
            return;
        }
        try
        {
            if (!file.HasChangedOnDisk())
            {
                return;
            }
            if (Dirty)
            {
                Problem = "This file was changed or deleted outside Nibbles, so your edits are not saved.";
            }
            else if (File.Exists(file.Path))
            {
                Reload();
            }
            else
            {
                Problem = "This file was deleted or moved.";
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Still being written; the next change or activation looks again.
        }
    }

    /// <summary>Reads the file again, dropping any edits.</summary>
    public void Reload()
    {
        autosave.Stop();
        if (IsRemote)
        {
            // The server's text comes by <see cref="Replace"/>.
            return;
        }
        try
        {
            bool outside = file.HasChangedOnDisk();
            if (Dirty)
            {
                Written?.Invoke(Editor.Text, VersionKind.Discarded);
            }
            (onDisk, string text) = TextFile.Load(file.Path, chosen);
            if (outside && LargeText.Shape(text, IsJson, AllowsComments, showInPieces).Mode == LargeMode.None)
            {
                Written?.Invoke(text, VersionKind.ChangedOutside);
            }
            int caret = Editor.CaretOffset;
            LargeShape shaped = LargeText.Shape(text, IsJson, AllowsComments, showInPieces);
            Show(shaped);
            Editor.CaretOffset = caret;
            Dirty = false;
            Problem = null;
            if (Previewing)
            {
                Previewing = true;
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Problem = $"Could not read: {failed.Message}";
        }
    }

    /// <summary>Writes the editor's text over whatever the file holds now.</summary>
    public void Overwrite()
    {
        if (IsRemote)
        {
            return;
        }
        try
        {
            if (File.Exists(file.Path))
            {
                (onDisk, string theirs) = TextFile.Load(file.Path, chosen);
                // What the other program wrote is about to be written over.
                Written?.Invoke(theirs, VersionKind.ChangedOutside);
            }
            else
            {
                AtomicFile.Write(file.Path, ReadOnlySpan<byte>.Empty);
                (onDisk, _) = TextFile.Load(file.Path, chosen);
            }
            Dirty = true;
            Save();
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Problem = $"Could not save: {failed.Message}";
        }
    }

    /// <summary>Puts an earlier text back, as one step to undo, and writes it; false where it could not be.</summary>
    public bool Restore(string text)
    {
        if (Editor.IsReadOnly)
        {
            return false;
        }
        Save();
        if (Dirty)
        {
            return false;
        }
        int line = Editor.CaretPosition.Line;
        Editor.Document.SetText(text, Editor.Selections);
        Go(line + 1, 1, 0);
        Save(VersionKind.Restored);
        return !Dirty;
    }

    /// <summary>Stops autosaving, for a tab whose file is going away; an untitled file's text goes with it unless
    /// <paramref name="keepUntitled"/> says it is only leaving the window, to be there when the workspace is opened again.</summary>
    public void Abandon(bool keepUntitled = false)
    {
        autosave.Stop();
        language?.Dispose();
        Dirty = false;
        if (IsUntitled && !keepUntitled)
        {
            Scratch.Delete(file.Path);
        }
    }

    /// <summary>Says the text is what the server holds now (it was just written there): nothing is left to save.</summary>
    public void MarkSaved()
    {
        autosave.Stop();
        Dirty = false;
        Problem = null;
    }

    /// <summary>Says why the text was not saved, in the tab's title and over the editor; the edits stay.</summary>
    public void Refuse(string why) => Problem = why;

    /// <summary>Puts in what was read again from the server, in the encoding it was read in, dropping any edits.</summary>
    public void Replace(string text, Encoding encoding)
    {
        autosave.Stop();
        if (remote is not null)
        {
            remote = remote with { Encoding = encoding };
            PropertyChanged?.Invoke(this, new(nameof(EncodingName)));
        }
        int caret = Editor.CaretOffset;
        Show(LargeText.Shape(text, IsJson, AllowsComments, showInPieces));
        Editor.CaretOffset = Math.Min(caret, Editor.Document.Snapshot.Length);
        Dirty = false;
        Problem = null;
        if (Previewing)
        {
            Previewing = true;
        }
    }

    /// <summary>Why the text is shown otherwise than it is in the file, or null.</summary>
    public string? Notice => large switch
    {
        LargeMode.Formatted => $"This file is a line of {longestLine:N0} characters, so it is shown laid out in lines. Editing and saving keep this layout.",
        LargeMode.InPieces => $"This file has a line of {longestLine:N0} characters, so it is shown in pieces of {LargeText.Piece:N0} and cannot be edited.",
        _ => null,
    };

    /// <summary>What can be done about <see cref="Notice"/>, if anything: a formatted file can be shown as it is, in pieces.</summary>
    public (string Label, Action Do)? NoticeAction =>
        large == LargeMode.Formatted && !Dirty ? ("Show it as it is, in pieces", () =>
        {
            showInPieces = true;
            Reload();
        }) : null;

    private void Show(LargeShape shaped)
    {
        SetText(shaped.Text);
        large = shaped.Mode;
        longestLine = shaped.LongestLine;
        Editor.IsReadOnly = large == LargeMode.InPieces;
        PropertyChanged?.Invoke(this, new(nameof(Notice)));
    }

    private void SetText(string text)
    {
        loading = true;
        // The file's text, not an edit: nothing to undo back past it.
        Editor.Document.Rewrite(0, Editor.Document.Snapshot.Length, text);
        Editor.Document.LineEnding = TextDocument.DetectLineEnding(text);
        loading = false;
    }
}
