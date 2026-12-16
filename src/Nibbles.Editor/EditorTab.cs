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
    private TextFile file;
    private bool loading;
    private string? problem;
    private LargeMode large;
    private int longestLine;
    private bool showInPieces;

    private EditorTab(TextFile file, string text, double fontSize)
    {
        this.file = file;
        Editor = CodeEditors.Create(fontSize);
        ReadConventions();
        gutter = new Gutter(Editor) { Runnable = Shells.ForScript(file.Path) is not null };
        Changes = new ChangeColumn(Editor);
        Editor.SetGutterColumns([new BookmarkColumn(Editor), gutter], [Changes]);
        Changes.Pressed += line => ChangePressed?.Invoke(line);
        gutter.RunRequested += () => RunRequested?.Invoke(Selection);

        // A line too long to lay out is shown laid out in lines (JSON) or in pieces, so that the window does not freeze.
        LargeShape shaped = LargeText.Shape(text, IsJson, AllowsComments);
        Show(shaped);
        LanguageName = CodeEditors.Highlight(Editor, file.Path, Limits.Highlights(shaped.Text));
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
            autosave.Stop();
            autosave.Start();
        };
        Editor.LostFocus += (_, _) => Save();
        autosave.Tick += (_, _) => Save();
    }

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

    public bool IsMarkdown => Languages.Of(file.Path)?.Markdown == true;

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
                preview.Show(Editor.Text, System.IO.Path.GetDirectoryName(file.Path)!, Editor.FontSize);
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

    public string Path => file.Path;

    public string Name => UntitledNumber is { } number ? Scratch.NameOf(number) : System.IO.Path.GetFileName(file.Path);

    /// <summary>The number of an untitled file, which has no file of the person's yet (its text is kept in a scratch file
    /// until they choose where); null for a file.</summary>
    public int? UntitledNumber { get; private init; }

    public bool IsUntitled => UntitledNumber is not null;

    /// <summary>Whether an untitled file holds anything worth asking about before it is closed.</summary>
    public bool HasText => !string.IsNullOrWhiteSpace(Editor.Text);

    public string Title => Problem is null ? Name : $"{Name} ⚠";

    public Geometry Glyph => FileLook.File(file.Path).Glyph;

    public IBrush Tint => FileLook.File(file.Path).Tint;

    public string EncodingName => file.EncodingName;

    /// <summary>The encoding the person chose to read and keep the file in, over what its bytes suggest.</summary>
    private Encoding? chosen;

    /// <summary>Reads the file again as <paramref name="encoding"/>; edits not yet saved are saved first, and where they
    /// cannot be, nothing is read.</summary>
    public void ReopenAs(Encoding encoding)
    {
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

    public string LanguageName { get; }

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
        return new EditorTab(file, text, fontSize);
    }

    /// <summary>An untitled file of this workspace: a new, empty one, or one left by the last run where <paramref name="existing"/>
    /// names its scratch file.</summary>
    public static EditorTab OpenUntitled(string workspace, int number, double fontSize, string? existing = null)
    {
        (TextFile file, string text) = TextFile.Load(existing ?? Scratch.Create(workspace, number));
        return new EditorTab(file, text, fontSize) { UntitledNumber = number };
    }

    public void Save() => Save(VersionKind.Saved);

    /// <summary>Writes the edits, Local History keeping them as made by <paramref name="kind"/>.</summary>
    public void Save(VersionKind kind)
    {
        autosave.Stop();
        if (large == LargeMode.InPieces)
        {
            // What is shown is the file cut into pieces: it is never written back.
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
        try
        {
            bool outside = file.HasChangedOnDisk();
            if (Dirty)
            {
                Written?.Invoke(Editor.Text, VersionKind.Discarded);
            }
            (file, string text) = TextFile.Load(file.Path, chosen);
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
        try
        {
            if (File.Exists(file.Path))
            {
                (file, string theirs) = TextFile.Load(file.Path, chosen);
                // What the other program wrote is about to be written over.
                Written?.Invoke(theirs, VersionKind.ChangedOutside);
            }
            else
            {
                AtomicFile.Write(file.Path, ReadOnlySpan<byte>.Empty);
                (file, _) = TextFile.Load(file.Path, chosen);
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
