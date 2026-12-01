using System.ComponentModel;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Folding;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>An open file: its editor, and the autosave that writes it.</summary>
internal sealed class EditorTab : ITab
{
    private readonly DispatcherTimer autosave = new() { Interval = TimeSpan.FromMilliseconds(800) };
    private readonly Gutter gutter;
    private readonly Panel host = new();
    private MarkdownView? preview;
    private TextFile file;
    private bool loading;
    private string? problem;

    private EditorTab(TextFile file, string text, double fontSize)
    {
        this.file = file;
        Editor = new TextEditor
        {
            FontSize = fontSize,
        };
        gutter = new Gutter(Editor.TextArea);
        Editor.TextArea.LeftMargins.Insert(0, gutter);
        Editor.TextArea.TextView.Margin = new Thickness(6, 0, 0, 0);
        EditorLook.Apply(Editor);
        Editor.Options.HighlightCurrentLine = true;
        Editor.Options.AllowScrollBelowDocument = true;

        gutter.Runnable = Shells.ForScript(file.Path) is not null;
        gutter.RunRequested += () => RunRequested?.Invoke(
            Editor.SelectionLength > 0 ? Editor.SelectedText : null);

        LanguageName = EditorLook.Highlight(Editor, file.Path);

        SetText(text);
        FoldHeader();
        host.Children.Add(Editor);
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

    public string? Selection => Editor.SelectionLength > 0 ? Editor.SelectedText : null;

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
    public bool Dirty { get; private set; }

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
            SetText(text);
            Editor.CaretOffset = Math.Min(caret, text.Length);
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
                File.WriteAllBytes(file.Path, []);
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
        Dirty = false;
    }

    private void SetText(string text)
    {
        loading = true;
        Editor.Text = text;
        loading = false;
    }

    /// <summary>Folds the comment lines a file opens with, when there are three or more.</summary>
    private void FoldHeader()
    {
        var document = Editor.Document;
        string marker = LanguageName.Contains("markdown", StringComparison.OrdinalIgnoreCase) ? "" : "#";
        if (marker.Length == 0)
        {
            return;
        }
        int first = 0, last = 0;
        foreach (var line in document.Lines)
        {
            string text = document.GetText(line).TrimStart();
            if (line.LineNumber == 1 && text.StartsWith("#!"))
            {
                continue;
            }
            if (!text.StartsWith(marker))
            {
                break;
            }
            first = first == 0 ? line.LineNumber : first;
            last = line.LineNumber;
        }
        if (first > 0 && last - first >= 2)
        {
            FoldingManager folding = FoldingManager.Install(Editor.TextArea);
            // The gutter draws the folds' chevrons in place of the editor's own boxed markers.
            foreach (FoldingMargin margin in Editor.TextArea.LeftMargins.OfType<FoldingMargin>().ToList())
            {
                Editor.TextArea.LeftMargins.Remove(margin);
            }
            gutter.Folding = folding;
            FoldingSection section = folding.CreateFolding(
                document.GetLineByNumber(first).Offset, document.GetLineByNumber(last).EndOffset);
            section.Title = "# …";
            section.IsFolded = true;
        }
    }
}
