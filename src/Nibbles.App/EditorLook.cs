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
    private static readonly Dictionary<string, IRawTheme> Raw = [];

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
            editor.AttachedToVisualTree += (_, _) => Theme(editor, null);
            editor.ActualThemeVariantChanged += (_, _) => Theme(editor, null);
            return "Plain text (large file)";
        }
        TextMate.Installation textMate = editor.InstallTextMate(Grammars);
        Language? language = Grammars.GetLanguageByExtension(Path.GetExtension(path).ToLowerInvariant());
        if (language is not null)
        {
            textMate.SetGrammar(Grammars.GetScopeByLanguageId(language.Id));
        }
        editor.AttachedToVisualTree += (_, _) => Theme(editor, textMate);
        editor.ActualThemeVariantChanged += (_, _) => Theme(editor, textMate);
        return language?.Aliases?.FirstOrDefault() ?? "Plain text";
    }

    private static void Theme(TextEditor editor, TextMate.Installation? textMate)
    {
        textMate?.SetTheme(RawTheme(editor.ActualThemeVariant));
        editor.TextArea.TextView.CurrentLineBackground = Find(editor, "LineBrush");
        editor.TextArea.TextView.CurrentLineBorder = new Pen(Brushes.Transparent);
        editor.TextArea.SelectionBrush = Find(editor, "EditorSelectionBrush");
        editor.TextArea.SelectionForeground = null;
        editor.TextArea.Caret.CaretBrush = Find(editor, "CaretBrush");
    }

    private static IBrush? Find(Control control, string key) =>
        control.TryFindResource(key, control.ActualThemeVariant, out object? found) ? found as IBrush : null;

    public static IRawTheme RawTheme(ThemeVariant variant)
    {
        string name = variant == ThemeVariant.Light ? "light" : variant == Theming.Darcula ? "darcula" : "dark";
        return Raw.TryGetValue(name, out IRawTheme? known) ? known : Raw[name] = Read(name);
    }

    private static IRawTheme Read(string name)
    {
        using StreamReader reader = new(AssetLoader.Open(new Uri($"avares://nibbles/Themes/{name}.json")));
        return ThemeReader.ReadThemeSync(reader);
    }
}
