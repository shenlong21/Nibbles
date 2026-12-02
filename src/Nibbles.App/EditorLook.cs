using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using AvaloniaEdit;
using AvaloniaEdit.TextMate;
using TextMateSharp.Grammars;
using TextMateSharp.Internal.Themes.Reader;
using TextMateSharp.Themes;

namespace Nibbles.App;

/// <summary>The colours and highlighting every editor has.</summary>
internal static class EditorLook
{
    private static readonly RegistryOptions Grammars = new(ThemeName.DarkPlus);

    public static void Apply(TextEditor editor)
    {
        editor.Options.LineHeightFactor = TextSizes.EditorLeading;
        editor[!TextEditor.FontFamilyProperty] = editor.GetResourceObservable("CodeFont").ToBinding();
        editor[!TextEditor.BackgroundProperty] = editor.GetResourceObservable("EditorBrush").ToBinding();
        editor[!TextEditor.ForegroundProperty] = editor.GetResourceObservable("EditorTextBrush").ToBinding();
    }

    /// <summary>Highlights by the file's extension, following the theme; returns the language's name.</summary>
    public static string Highlight(TextEditor editor, string path, bool colour = true)
    {
        if (!colour)
        {
            // Too large to read through for its colours: the text is plain, with the editor's own colours.
            Follow(editor, () => Theme(editor, null));
            return "Plain text (large file)";
        }
        TextMate.Installation textMate = editor.InstallTextMate(Grammars);
        Language? language = Grammars.GetLanguageByExtension(Path.GetExtension(path).ToLowerInvariant());
        if (language is not null)
        {
            textMate.SetGrammar(Grammars.GetScopeByLanguageId(language.Id));
        }
        Follow(editor, () => Theme(editor, textMate));
        return language?.Aliases?.FirstOrDefault() ?? "Plain text";
    }

    /// <summary>Calls <paramref name="update"/> now that the editor is shown, when its variant changes, and when another theme is put
    /// in place while it is shown.</summary>
    public static void Follow(Control control, Action update)
    {
        control.AttachedToVisualTree += (_, _) =>
        {
            Themes.Changed += update;
            update();
        };
        control.DetachedFromVisualTree += (_, _) => Themes.Changed -= update;
        control.ActualThemeVariantChanged += (_, _) => update();
    }

    private static void Theme(TextEditor editor, TextMate.Installation? textMate)
    {
        textMate?.SetTheme(Themes.Syntax(editor.ActualThemeVariant));
        editor.TextArea.TextView.CurrentLineBackground = Find(editor, "LineBrush");
        editor.TextArea.TextView.CurrentLineBorder = new Pen(Brushes.Transparent);
        editor.TextArea.SelectionBrush = Find(editor, "EditorSelectionBrush");
        editor.TextArea.SelectionForeground = null;
        editor.TextArea.Caret.CaretBrush = Find(editor, "CaretBrush");
        editor.TextArea.TextView.Redraw();
    }

    private static IBrush? Find(Control control, string key) =>
        control.TryFindResource(key, control.ActualThemeVariant, out object? found) ? found as IBrush : null;
}
