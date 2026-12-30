using System.ComponentModel;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Nibbles.Editor;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Text;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.App.SourceControl;

/// <summary>An inline diff: the whole file, removed lines in red and added ones in green. The changes of the working tree can
/// be edited in place (the removed lines, which are not in the file, cannot) and are saved to the file; staged changes and a
/// stash's are read only.</summary>
internal sealed class DiffTab : ITab
{
    private readonly CodeEditor editor;
    private readonly Panel host = new DockPanel();
    private readonly Banner banner = new();
    private readonly DispatcherTimer autosave = new() { Interval = Timing.Autosave };
    private List<DiffLine> lines = [];
    private TextFile? file;
    private bool loading;
    private bool dirty;
    private bool rejecting;

    private readonly Action? restore;
    private readonly string? when;

    public bool Pinned { get; set; }

    private SideBySideView? sides;
    private EditorLook look;

    /// <summary>Raised when the person changes between the inline view and the two columns.</summary>
    public event Action<bool>? SideBySideChosen;

    /// <summary>Whether the diff is shown in two columns, read only, instead of inline.</summary>
    public bool SideBySide
    {
        get => sides is not null;
        set
        {
            if (value == SideBySide)
            {
                return;
            }
            Save();
            if (value)
            {
                sides = new SideBySideView(Path, look);
                host.Children.Remove(editor);
                host.Children.Add(sides);
                sides.Show(lines, whenEmpty);
            }
            else
            {
                host.Children.Remove(sides!);
                host.Children.Add(editor);
                sides = null;
            }
            ShowBanner();
        }
    }

    private string whenEmpty = string.Empty;

    /// <summary>Set while the banner says why the diff could not be read again.</summary>
    private bool stale;

    private (string, Action) Layout => (SideBySide ? "Inline" : "Side by side", () =>
    {
        SideBySide = !SideBySide;
        SideBySideChosen?.Invoke(SideBySide);
    });

    /// <summary>The line of <see cref="lines"/> the caret is on, whichever view shows it.</summary>
    private int CaretRow => sides is null ? editor.CaretPosition.Line
        : sides.Current is { } line ? lines.IndexOf(line) : -1;

    /// <summary>An earlier version of a file beside it as it is now, from Local History; read only, with a way back.</summary>
    public DiffTab(string path, string version, string when, Action restore, EditorLook look)
        : this(path, new GitChange(path, 'M'), staged: false, look, version: version)
    {
        this.when = when;
        this.restore = restore;
        ShowBanner();
    }

    /// <summary>Two files side by side (Compare Files): <paramref name="left"/> as it was before, <paramref name="right"/> as it
    /// is now; read only, and shown with the right file's look.</summary>
    public DiffTab(string left, string right, EditorLook look)
        : this(right, new GitChange(right, 'M'), staged: false, look, compared: left)
    {
    }

    /// <summary>Raised with the file's text before and after its edits are written here, for Local History.</summary>
    public event Action<string, string>? Written;

    /// <summary>The commit whose change this shows, or null.</summary>
    public GitCommit? Commit { get; }

    /// <summary>The first file of a comparison of two files, or null for any other diff.</summary>
    public string? Compared { get; }

    /// <summary>Whether this is a change of the working tree or of the index, and not of the past.</summary>
    public bool IsCurrent => Version is null && Stash is null && Commit is null && Compared is null;

    /// <summary>The Local History version this compares with, or null for a change of Git's.</summary>
    public string? Version { get; }

    public DiffTab(string path, GitChange change, bool staged, EditorLook look, GitStash? stash = null, string? version = null, GitCommit? commit = null, string? compared = null)
    {
        this.look = look;
        Compared = compared;
        Commit = commit;
        Version = version;
        Stash = stash;
        Path = path;
        Change = change;
        Staged = staged;
        editor = CodeEditors.Create(look.Size);
        CodeEditors.Apply(editor, look.ForDiff(editor.ShowLineNumbers));
        editor.IsReadOnly = !CanEdit;
        editor.ChangeBackgrounds = true;
        editor.SetGutterColumns([new Numbers(this)], []);
        CodeEditors.Highlight(editor, path);
        editor.Document.ChangedFirst += OnChanged;
        editor.LostFocus += (_, _) => Save();
        autosave.Tick += (_, _) => Save();
        host.Children.Add(banner);
        host.Children.Add(editor);
        ShowBanner();
    }

    /// <summary>Raised when the Open file button is pressed: the file, and the line in it the caret is on (from one).</summary>
    public event Action<string, int>? OpenFileRequested;

    /// <summary>Whether the text can be edited here: only the working tree's changes to a file that is there.</summary>
    public bool CanEdit => IsCurrent && !Staged && Change.Letter != 'D' && File.Exists(Path);

    private void ShowBanner()
    {
        if (Version is not null)
        {
            if (restore is not null)
            {
                banner.Show($"What changed since {when}. Restoring puts that version back, and can be undone.", BannerKind.Notice,
                    ("Restore this version", restore), Layout, ("Open file", () => OpenFileRequested?.Invoke(Path, CaretLine())));
            }
            return;
        }
        string text = Compared is not null ? $"{System.IO.Path.GetFileName(Compared)} compared with {System.IO.Path.GetFileName(Path)}: neither can be edited here."
            : Commit is not null ? $"What commit {Commit.ShortHash} changed: {Commit.Subject}"
            : Stash is not null ? "This is what the stash holds, and it cannot be edited."
            : Staged ? "Staged changes cannot be edited here. Unstage them, or open the file."
            : !CanEdit ? "This file is not in the folder any more."
            : SideBySide ? "To edit here, change to the inline view."
            : "You can edit the lines that are in the file here: the changes are saved as you type.";
        List<(string, Action)> buttons = [];
        if (CanEdit)
        {
            buttons.Add(("Discard change", () => DiscardAtCaret()));
        }
        buttons.Add(Layout);
        if (File.Exists(Path))
        {
            buttons.Add(("Open file", () => OpenFileRequested?.Invoke(Path, CaretLine())));
        }
        banner.Show(text, BannerKind.Notice, [.. buttons]);
    }

    /// <summary>Puts back the staged lines of the change the caret is in or just after, and saves the file; false where
    /// there is no change there. Local History keeps what the file held.</summary>
    public bool DiscardAtCaret()
    {
        Save();
        if (!CanEdit || dirty || file is null)
        {
            return false;
        }
        int at = CaretRow;
        if (!Differs(at) && !Differs(--at))
        {
            return false;
        }
        int first = at, end = at + 1;
        while (Differs(first - 1))
        {
            first--;
        }
        while (Differs(end))
        {
            end++;
        }
        List<DiffLine> kept = [.. lines.Take(first),
            .. lines.Skip(first).Take(end - first).Where(line => line.Kind == DiffKind.Removed).Select(line => line with { Kind = DiffKind.Same }),
            .. lines.Skip(end)];
        lines = kept;
        loading = true;
        editor.Document.Rewrite(0, editor.Document.Snapshot.Length, string.Join('\n', kept.Select(line => line.Text)));
        loading = false;
        editor.CaretOffset = editor.Document.Snapshot.GetOffset(new TextPosition(Math.Min(first, editor.Document.Snapshot.LineCount - 1), 0));
        TintLines();
        sides?.Show(lines, this.whenEmpty);
        dirty = true;
        Save();
        return !dirty;

        bool Differs(int line) => line >= 0 && line < lines.Count && lines[line].Kind != DiffKind.Same;
    }

    /// <summary>The line of the file the caret is on: the diff's own numbering counts the removed lines.</summary>
    private int CaretLine()
    {
        for (int number = CaretRow + 1; number >= 1; number--)
        {
            if (Line(number)?.After is { } after)
            {
                return after;
            }
        }
        return 1;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Path { get; }

    public GitChange Change { get; }

    public bool Staged { get; }

    /// <summary>The stash this shows a file of, or null for a change in the working tree.</summary>
    public GitStash? Stash { get; }

    public bool IsDirty => dirty;

    public string Title => Compared is not null ? $"{System.IO.Path.GetFileName(Compared)} ↔ {System.IO.Path.GetFileName(Path)}"
        : $"{System.IO.Path.GetFileName(Path)} ({when ?? Commit?.ShortHash ?? (Stash is { } stash ? stash.Name : Staged ? "staged" : "changes")})";

    public Geometry Glyph => FileLook.File(Path).Glyph;

    public IBrush Tint => FileLook.File(Path).Tint;

    public Control View => host;

    /// <summary>What the settings say an editor looks like now: both views of the diff follow it.</summary>
    public EditorLook Look
    {
        set
        {
            look = value;
            CodeEditors.Apply(editor, value.ForDiff(editor.ShowLineNumbers));
            sides?.Look = value;
        }
    }

    /// <summary>Says why the diff could not be read: in place of it where there is none yet, else over the one shown, which
    /// stays.</summary>
    public void Fail(string why)
    {
        if (lines.Count == 0)
        {
            Show([], why);
            return;
        }
        stale = true;
        banner.Show(why, BannerKind.Warning);
    }

    public void Show(IReadOnlyList<DiffLine> diff, string whenEmpty)
    {
        this.whenEmpty = whenEmpty;
        if (stale)
        {
            stale = false;
            ShowBanner();
        }
        // What was typed since the last save is the newer text: the next save brings a fresh diff.
        if (dirty || (diff.Count > 0 && diff.SequenceEqual(lines)))
        {
            return;
        }
        bool first = lines.Count == 0;
        lines = [.. diff];
        string text = diff.Count > 0 ? string.Join('\n', diff.Select(line => line.Text)) : whenEmpty;
        TextPosition caret = editor.CaretPosition;
        Vector scrolled = editor.ScrollOffset;
        loading = true;
        editor.IsReadOnly = !CanEdit || diff.Count == 0;
        // A diff read afresh is not an edit: nothing to undo back past it.
        editor.Document.Rewrite(0, editor.Document.Snapshot.Length, text);
        loading = false;
        LoadFile();
        TintLines();
        sides?.Show(lines, whenEmpty);
        if (first)
        {
            if (diff.ToList().FindIndex(line => line.Kind != DiffKind.Same) is var changed and > 0)
            {
                Dispatcher.UIThread.Post(() => editor.GoTo(new TextPosition(Math.Min(changed, editor.Document.Snapshot.LineCount - 1), 0)));
            }
        }
        else
        {
            // The text was replaced under the user's caret: it goes back to where it was.
            editor.CaretOffset = editor.Document.Snapshot.GetOffset(
                new TextPosition(Math.Min(caret.Line, editor.Document.Snapshot.LineCount - 1), caret.Column));
            editor.ScrollTo(scrolled);
        }
        ShowBanner();
    }

    /// <summary>Lays the added lines' and the removed lines' colours behind them.</summary>
    private void TintLines()
    {
        List<Passenger.Text.ChangeMark> marks = [];
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Kind != DiffKind.Same)
            {
                marks.Add(new Passenger.Text.ChangeMark(i, 1, lines[i].Kind == DiffKind.Added ? ChangeMarkKind.Added : ChangeMarkKind.Deleted));
            }
        }
        editor.SetChangeMarks(marks);
    }

    /// <summary>Reads the file as it is, to write the edits over: it keeps the encoding and tells if it was changed meanwhile.</summary>
    private void LoadFile()
    {
        file = null;
        if (!CanEdit)
        {
            return;
        }
        try
        {
            (file, _) = TextFile.Load(Path);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            editor.IsReadOnly = true;
        }
    }

    /// <summary>Keeps the list of lines in step with the text as it is edited: the lines a change touches are one set of new
    /// lines, which count as added until the diff is read afresh. A change that touches a removed line is taken back: those
    /// lines are not in the file, so they are not for editing.</summary>
    private void OnChanged(object? sender, DocumentChangedEventArgs e)
    {
        if (loading || rejecting || !CanEdit)
        {
            return;
        }
        if (e.Edits.Any(edit => TouchesRemoved(e.Before, edit)))
        {
            // After this change has been told to everyone: the document cannot be changed from inside it.
            Dispatcher.UIThread.Post(() =>
            {
                rejecting = true;
                if (editor.Document.Undo() is { } before)
                {
                    editor.Selections = before;
                }
                rejecting = false;
            });
            return;
        }
        for (int i = e.Edits.Count - 1; i >= 0; i--)
        {
            TextEdit edit = e.Edits[i];
            int first = e.Before.GetLineFromOffset(edit.Start);
            int last = e.Before.GetLineFromOffset(edit.Start + edit.Length);
            if (first < lines.Count)
            {
                lines.RemoveRange(first, Math.Min(last - first + 1, lines.Count - first));
            }
            for (int added = 0; added <= edit.Text.Count(c => c == '\n'); added++)
            {
                lines.Insert(Math.Min(first + added, lines.Count), new DiffLine(DiffKind.Added, string.Empty, null, null));
            }
        }
        TintLines();
        dirty = true;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
        autosave.Stop();
        autosave.Start();
    }

    /// <summary>Whether an edit puts text into a removed line, or takes any of one, its line break included.</summary>
    private bool TouchesRemoved(TextSnapshot before, TextEdit edit)
    {
        int first = before.GetLineFromOffset(edit.Start);
        int last = before.GetLineFromOffset(edit.Start + Math.Max(0, edit.Length - 1));
        for (int i = first; i <= last; i++)
        {
            if (Line(i + 1)?.Kind == DiffKind.Removed)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Writes the edits to the file: the lines of the diff that are in it, in the file's own line endings.</summary>
    public void Save()
    {
        autosave.Stop();
        if (!dirty || file is null)
        {
            return;
        }
        TextSnapshot snapshot = editor.Document.Snapshot;
        List<string> kept = [];
        for (int number = 1; number <= snapshot.LineCount; number++)
        {
            if (Line(number)?.Kind != DiffKind.Removed)
            {
                kept.Add(snapshot.GetLineText(number - 1));
            }
        }
        string original;
        try
        {
            original = File.ReadAllText(Path);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            banner.Show($"Could not read the file: {failed.Message}", BannerKind.Warning);
            return;
        }
        string newLine = original.Contains("\r\n") ? "\r\n" : "\n";
        string text = string.Join(newLine, kept) + (original.EndsWith('\n') ? newLine : string.Empty);
        try
        {
            if (file.Save(text) == SaveResult.Saved)
            {
                Written?.Invoke(original, text);
                dirty = false;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
            }
            else
            {
                banner.Show("This file was changed outside Nibbles, so these edits are not saved. Close this tab and open the change again.",
                    BannerKind.Warning);
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or EncoderFallbackException)
        {
            banner.Show($"Could not save: {failed.Message}", BannerKind.Warning);
        }
    }

    /// <summary>Stops saving, for a tab that is being closed.</summary>
    public void Abandon() => autosave.Stop();

    private DiffLine? Line(int number) => number >= 1 && number <= lines.Count ? lines[number - 1] : null;

    /// <summary>Each line's number before and after, and its sign.</summary>
    private sealed class Numbers(DiffTab tab) : IGutterColumn
    {
        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public double Width(GutterFont font) => font.CharWidth * "00000 00000 ".Length;

        public void Draw(GutterFrame frame)
        {
            foreach (GutterLine shown in frame.Lines)
            {
                // The editor's own number counts the removed lines, so it gives way: to the sign, so that colour is not the
                // only difference.
                frame.Cover(shown.Line);
                if (tab.Line(shown.Line + 1) is not { } line)
                {
                    continue;
                }
                char sign = line.Kind switch { DiffKind.Added => '+', DiffKind.Removed => '-', _ => ' ' };
                Gutter.DrawLabel(frame, shown, string.Create(CultureInfo.InvariantCulture, $"{line.Before,5} {line.After,5}"), frame.Left);
                Gutter.DrawLabel(frame, shown, sign.ToString(), frame.NumbersRight - frame.CharWidth);
            }
        }

        public GutterAnswer Press(GutterPress press) => GutterAnswer.Passed;
    }
}
