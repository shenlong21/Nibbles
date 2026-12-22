using Avalonia.Controls;
using Avalonia.Input;
using Nibbles.Core.Features;
using Nibbles.Editor.Colouring;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>An editor as Nibbles has every one: Passenger's, with Nibbles' font and VS Code's keys, and its highlighting.</summary>
public static class CodeEditors
{
    public static CodeEditor Create(double fontSize)
    {
        // The editor names its font through a collection of its own, which each font manager is given once, before anything
        // draws. Passenger asks the system for what the font lacks there too; Nibbles leaves that to the system.
        FallbackFonts.Install((_, _, _, _) => null, _ => { });
        CodeEditor editor = new()
        {
            FontSize = fontSize,
            LineSpacing = TextSizes.EditorLeading,
            Keymap = Keys(),
            // No comment sign until the file says which it is: one of another language's would be written into it.
            LineCommentPrefix = null,
            BlockComment = null,
            Markup = default,
            FoldSlideTime = () => Slide.TimeOf(AppFeatures.CodeFoldAnimation),
        };
        editor.Bind(CodeEditor.FontFamilyProperty, editor.GetResourceObservable(ResourceKeys.CodeFont));
        EditorCopy.Watch(editor);
        return editor;
    }

    /// <summary>Puts what the settings say on an editor: the size, the spacing of lines, ligatures, the line numbers, whether
    /// Ctrl+wheel zooms, and wrapping. The editor is laid out again, which a plain property such as the line numbers' does not.</summary>
    public static void Apply(CodeEditor editor, EditorLook look)
    {
        editor.FontSize = look.Size;
        editor.LineSpacing = look.LineSpacing;
        editor.Ligatures = look.Ligatures;
        editor.ShowLineNumbers = look.LineNumbers;
        editor.ZoomsWithWheel = look.WheelZoom;
        editor.SoftWrap = look.Wrap;
        editor.InvalidateMeasure();
        editor.InvalidateVisual();
    }

    /// <summary>Gives an editor the highlighting and comment sign of the file at <paramref name="path"/>; returns the
    /// language's name.</summary>
    public static string Highlight(CodeEditor editor, string path, bool colour = true)
    {
        Nibbles.Core.Files.Language? language = Nibbles.Core.Files.Languages.Of(path);
        editor.LineCommentPrefix = language?.LineComment;
        editor.BlockComment = language?.BlockComment;
        // A highlighter replaced lets go of the document, or it would go on reading every edit for nothing.
        (editor.Highlighter as GrammarHighlighter)?.Detach();
        if (!colour)
        {
            // Too large to read through for its colours: the text is plain.
            editor.Highlighter = null;
            return "Plain text (large file)";
        }
        GrammarHighlighter? highlighter = GrammarHighlighter.For(editor.Document, path);
        editor.Highlighter = highlighter;
        return language?.Name ?? highlighter?.Name ?? "Plain text";
    }

    /// <summary>VS Code's keys, without its chords after Ctrl+K, which is Nibbles' Open Folder.</summary>
    private static Keymap Keys()
    {
        Keymap keys = DefaultKeymaps.For(KeymapPreset.VSCode);
        string[] chorded =
        [
            EditorActions.Comment, EditorActions.Uncomment, EditorActions.FoldAll, EditorActions.UnfoldAll,
            EditorActions.FoldDocComments, EditorActions.UnfoldRecursively, EditorActions.FoldRecursively,
        ];
        foreach (string action in chorded)
        {
            keys.Set(action, [], []);
        }
        // F3 with Ctrl or Shift is the window's Find Word at Caret, so Select Next Occurrence keeps its other key only.
        keys.Set(EditorActions.SelectNextOccurrence,
            keys.ShortcutsFor(EditorActions.SelectNextOccurrence).Where(shortcut => shortcut.First.Key != Key.F3), []);
        return keys;
    }

    extension(CodeEditor editor)
    {
        /// <summary>Where the primary caret is. Setting it drops the selection and shows the place.</summary>
        public int CaretOffset
        {
            get => editor.Selections.Primary.Caret;
            set => editor.Selections = SelectionSet.Single(Math.Clamp(value, 0, editor.Document.Snapshot.Length));
        }

        /// <summary>The whole text.</summary>
        public string Text => editor.Document.Snapshot.ToString();

        public string SelectedText => editor.Document.Snapshot.GetText(editor.Selections.Primary.Range);
    }
}
