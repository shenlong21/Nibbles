using Avalonia.Controls;
using Avalonia.Media;
using Passenger;
using Passenger.Editor;

namespace Nibbles.Editor.Colouring;

/// <summary>Nibbles' theme under the names Passenger's editor asks for: its brushes again, and the code's colours by kind.</summary>
public static class PassengerTheme
{
    private static readonly (string Theirs, string Ours)[] Brushes =
    [
        (TokenKeys.Editor_Background, BrushKeys.Editor),
        (TokenKeys.Editor_Gutter, BrushKeys.Editor),
        (TokenKeys.Editor_Text, BrushKeys.EditorText),
        (TokenKeys.Editor_LineNumber, BrushKeys.LineNumber),
        (TokenKeys.Editor_LineNumberCurrent, BrushKeys.LineNumberCurrent),
        (TokenKeys.Editor_CurrentLine, BrushKeys.Line),
        (TokenKeys.Editor_Selection, BrushKeys.EditorSelection),
        (TokenKeys.Editor_SelectionInactive, BrushKeys.EditorSelection),
        (TokenKeys.Editor_Caret, BrushKeys.Caret),
        (TokenKeys.Editor_SearchMatch, BrushKeys.EditorSearchMatch),
        (TokenKeys.Editor_SearchCurrent, BrushKeys.EditorSearchCurrent),
        (TokenKeys.Editor_UsageRead, BrushKeys.EditorUsageRead),
        (TokenKeys.Editor_UsageWrite, BrushKeys.EditorUsageWrite),
        (TokenKeys.Editor_MatchedBrace, BrushKeys.EditorBrace),
        (TokenKeys.Editor_Error, BrushKeys.DiagnosticError),
        (TokenKeys.Editor_Warning, BrushKeys.DiagnosticWarning),
        (TokenKeys.Editor_Info, BrushKeys.DiagnosticHint),
        (TokenKeys.Editor_InlayHint, BrushKeys.LineNumber),
        (TokenKeys.Editor_InlineValue, BrushKeys.LineNumber),
        (TokenKeys.Editor_Whitespace, BrushKeys.LineNumber),
        (TokenKeys.Editor_SoftWrapSign, BrushKeys.LineNumber),
        (TokenKeys.Editor_LinkUnderline, BrushKeys.EditorLinkUnderline),
        (TokenKeys.Editor_PopupBorder, BrushKeys.PopupBorder),
        (TokenKeys.Diff_Added, BrushKeys.DiffAdded),
        (TokenKeys.Diff_Deleted, BrushKeys.DiffRemoved),
        (TokenKeys.Editor_Bookmark, BrushKeys.Bookmark),
        (TokenKeys.Vcs_Added, BrushKeys.GitAdded),
        (TokenKeys.Vcs_Modified, BrushKeys.GitModified),
        (TokenKeys.Vcs_Deleted, BrushKeys.GitDeleted),
        (TokenKeys.Vcs_Conflict, BrushKeys.GitConflict),
    ];

    /// <summary>The palette's code colour for each kind; a kind not here is the plain text's colour.</summary>
    private static readonly (TokenKind Kind, string Role)[] Code =
    [
        (TokenKind.Keyword, "keyword"),
        (TokenKind.ControlKeyword, "keyword"),
        (TokenKind.Comment, "comment"),
        (TokenKind.DocComment, "docComment"),
        (TokenKind.String, "string"),
        (TokenKind.StringEscape, "escape"),
        (TokenKind.Number, "number"),
        (TokenKind.Preprocessor, "preprocessor"),
        (TokenKind.Class, "type"),
        (TokenKind.Method, "method"),
        (TokenKind.Local, "variable"),
        (TokenKind.Constant, "constant"),
        (TokenKind.Tag, "tag"),
        (TokenKind.AttributeName, "attribute"),
        (TokenKind.JsonKey, "jsonKey"),
        (TokenKind.YamlKey, "yamlKey"),
        (TokenKind.Heading, "heading"),
        (TokenKind.Code, "code"),
        (TokenKind.Quote, "quote"),
        (TokenKind.LinkDestination, "link"),
    ];

    /// <summary>Adds the names to a variant's resources, which already hold Nibbles' brushes.</summary>
    public static void AddTo(ResourceDictionary resources, ThemeColours colours, bool italicComments)
    {
        foreach ((string theirs, string ours) in Brushes)
        {
            resources[theirs] = resources[ours];
        }
        foreach ((TokenKind kind, string role) in Code)
        {
            resources[$"Passenger.Syntax.{kind}"] = new SolidColorBrush(Nibbles.Ui.Theming.Avalonia(colours.Syntax[role]));
        }
        if (italicComments)
        {
            resources[$"Passenger.SyntaxStyle.{TokenKind.Comment}"] = "Italic";
            resources[$"Passenger.SyntaxStyle.{TokenKind.DocComment}"] = "Italic";
        }
    }
}
