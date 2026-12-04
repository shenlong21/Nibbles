using System.ComponentModel;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using Nibbles.Core.Files;
using Nibbles.Core.Scripts;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Text;

namespace Nibbles.App.Editors;

/// <summary>An open file: its editor, and the autosave that writes it.</summary>
internal sealed partial class EditorTab : ITab
{
    private readonly DispatcherTimer autosave = new() { Interval = Timing.Autosave };
    private readonly Gutter gutter;
    private readonly Panel host = new();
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
        Editor = new TextEditor
        {
            FontSize = fontSize,
        };
        gutter = new Gutter(Editor.TextArea);
        Editor.TextArea.LeftMargins.Insert(0, gutter);
        Editor.TextArea.TextView.Margin = new Thickness(Gaps.Small, 0, 0, 0);
        EditorLook.Apply(Editor);
        Editor.Options.HighlightCurrentLine = true;
        Editor.Options.AllowScrollBelowDocument = true;
        // A wrapped line carries its indentation on, so the code under it reads as one block.
        Editor.Options.InheritWordWrapIndentation = true;

        gutter.Runnable = Shells.ForScript(file.Path) is not null;
        gutter.RunRequested += () => RunRequested?.Invoke(
            Editor.SelectionLength > 0 ? Editor.SelectedText : null);

        // A line too long to lay out is shown laid out in lines (JSON) or in pieces, so that the window does not freeze.
        LargeShape shaped = LargeText.Shape(text, IsJson, AllowsComments);
        LanguageName = EditorLook.Highlight(Editor, file.Path, Limits.Highlights(shaped.Text));

        Show(shaped);
        host.Children.Add(Editor);
        Marks = new DiagnosticMarks(Editor);
        host.Children.Add(new ErrorStripe(Editor, Marks));
        Hover = new HoverHost(Editor, host);
        Hover.Sources.Add(new DiagnosticHover(Marks));
        StartStructure();
        host.Children.Add(sticky!);
        Editor.TextChanged += (_, _) =>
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

    public TextEditor Editor { get; }

    /// <summary>What is wrong with the text, underlined, marked on the scrollbar and told on hover.</summary>
    public DiagnosticMarks Marks { get; }

    /// <summary>The card that tells what is under the pointer.</summary>
    public HoverHost Hover { get; }

    public Control View => host;

    public bool IsMarkdown => System.IO.Path.GetExtension(file.Path).ToLowerInvariant() is ".md" or ".markdown";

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
            Editor.TextArea.Focus();
        }
    });

    public void ScrollToCaretWhenShown()
    {
        void Scroll(object? sender, VisualTreeAttachmentEventArgs e)
        {
            Editor.AttachedToVisualTree -= Scroll;
            Dispatcher.UIThread.Post(() => Editor.TextArea.Caret.BringCaretToView(), DispatcherPriority.Background);
        }
        Editor.AttachedToVisualTree += Scroll;
    }

    /// <summary>The start of the text, as much as tells its line endings and indentation.</summary>
    public string Sample => Editor.Document.GetText(0, Math.Min(Editor.Document.TextLength, Limits.Sample));

    public string? Selection => Editor.SelectionLength > 0 ? Editor.SelectedText : null;

    /// <summary>Opens the bar that finds in this file, with or without the one that replaces.</summary>
    public void Find(bool replace)
    {
        if (Previewing)
        {
            return;
        }
        Editor.SearchPanel.Open();
        Editor.SearchPanel.IsReplaceMode = replace;
        if (Selection is { } text && !text.Contains('\n'))
        {
            Editor.SearchPanel.SearchPattern = text;
        }
        Dispatcher.UIThread.Post(Editor.SearchPanel.Reactivate);
    }

    /// <summary>Puts the caret on a match, selected, in the middle of the view.</summary>
    public void Go(int line, int column, int length)
    {
        // A place in the source is shown in the source.
        Previewing = false;
        var target = Editor.Document.GetLineByNumber(Math.Clamp(line, 1, Editor.Document.LineCount));
        int start = target.Offset + Math.Clamp(column - 1, 0, target.Length);
        Editor.CaretOffset = start;
        Editor.Select(start, Math.Min(length, target.EndOffset - start));
        Editor.ScrollTo(target.LineNumber, column);
        Editor.TextArea.Focus();
    }

    /// <summary>Shows in the gutter which lines differ from what is staged.</summary>
    public void Mark(IReadOnlyList<ChangeMark> marks) => gutter.Marks = marks;

    public string Path => file.Path;

    public string Name => System.IO.Path.GetFileName(file.Path);

    public string Title => Problem is null ? Name : $"{Name} ⚠";

    public Geometry Glyph => FileLook.File(file.Path).Glyph;

    public IBrush Tint => FileLook.File(file.Path).Tint;

    public string EncodingName => file.EncodingName;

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
        if (converted != text)
        {
            Editor.Document.Replace(0, text.Length, converted);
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

    public void Save()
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
            if (file.Save(Editor.Text) == SaveResult.Saved)
            {
                Dirty = false;
                Problem = null;
                language?.Saved();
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
            (file, string text) = TextFile.Load(file.Path);
            int caret = Editor.CaretOffset;
            LargeShape shaped = LargeText.Shape(text, IsJson, AllowsComments, showInPieces);
            Show(shaped);
            Editor.CaretOffset = Math.Min(caret, shaped.Text.Length);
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
                (file, _) = TextFile.Load(file.Path);
            }
            else
            {
                AtomicFile.Write(file.Path, ReadOnlySpan<byte>.Empty);
                (file, _) = TextFile.Load(file.Path);
            }
            Dirty = true;
            Save();
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Problem = $"Could not save: {failed.Message}";
        }
    }

    /// <summary>Stops autosaving, for a tab whose file is going away.</summary>
    public void Abandon()
    {
        autosave.Stop();
        language?.Dispose();
        Dirty = false;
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
        Editor.Text = text;
        loading = false;
    }
}
