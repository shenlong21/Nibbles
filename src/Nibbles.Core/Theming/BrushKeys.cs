namespace Nibbles.Core.Theming;

/// <summary>Every brush <see cref="ThemeBuilder"/> makes, the one place each key is written in C#. A style names them
/// by the same words (ThemeTests and KeyRulesTests hold the two to each other).</summary>
public static class BrushKeys
{
    public const string Accent = "AccentBrush";
    public const string AccentHover = "AccentHoverBrush";
    public const string AccentPressed = "AccentPressedBrush";
    public const string AccentText = "AccentTextBrush";
    public const string Badge = "BadgeBrush";
    public const string BadgeText = "BadgeTextBrush";
    public const string Bookmark = "BookmarkBrush";
    public const string BorderLine = "BorderLineBrush";
    public const string Button = "ButtonBrush";
    public const string ButtonHover = "ButtonHoverBrush";
    public const string ButtonPressed = "ButtonPressedBrush";
    public const string Caret = "CaretBrush";
    public const string ChosenMark = "ChosenMarkBrush";
    public const string CloseHover = "CloseHoverBrush";
    public const string ClosePressed = "ClosePressedBrush";
    public const string DiagnosticError = "DiagnosticErrorBrush";
    public const string DiagnosticHint = "DiagnosticHintBrush";
    public const string DiagnosticWarning = "DiagnosticWarningBrush";
    public const string DiffAdded = "DiffAddedBrush";
    public const string DiffRemoved = "DiffRemovedBrush";
    public const string DropHint = "DropHintBrush";
    public const string Editor = "EditorBrush";
    public const string EditorBrace = "EditorBraceBrush";
    public const string EditorLinkUnderline = "Editor.LinkUnderline";
    public const string EditorSearchCurrent = "EditorSearchCurrentBrush";
    public const string EditorSearchMatch = "EditorSearchMatchBrush";
    public const string EditorSelection = "EditorSelectionBrush";
    public const string EditorText = "EditorTextBrush";
    public const string EditorUsageRead = "EditorUsageReadBrush";
    public const string EditorUsageWrite = "EditorUsageWriteBrush";
    public const string Field = "FieldBrush";
    public const string FieldBorder = "FieldBorderBrush";
    public const string FileFolder = "File.folder";
    public const string FileGrey = "File.grey";
    public const string FocusRing = "FocusRingBrush";
    public const string Frame = "FrameBrush";
    public const string GitAdded = "GitAddedBrush";
    public const string GitConflict = "GitConflictBrush";
    public const string GitDeleted = "GitDeletedBrush";
    public const string GitModified = "GitModifiedBrush";
    public const string Hover = "HoverBrush";
    public const string Icon = "IconBrush";

    /// <summary>What a toggle that is on stands on (a counted toggle): the hover's tint, a step deeper.</summary>
    public const string Pressed = "PressedBrush";
    /// <summary>A kind badge's ground (KindBadges): its kind's colour in the code.</summary>
    public const string KindConstant = "Kind.Constant";
    public const string KindEvent = "Kind.Event";
    public const string KindKeyword = "Kind.Keyword";
    public const string KindMember = "Kind.Member";
    public const string KindMethod = "Kind.Method";
    public const string KindStruct = "Kind.Struct";
    public const string KindType = "Kind.Type";
    public const string Line = "LineBrush";
    public const string LineNumber = "LineNumberBrush";
    public const string LineNumberCurrent = "LineNumberCurrentBrush";
    public const string MarkdownCode = "MarkdownCodeBrush";
    public const string Muted = "MutedBrush";
    public const string Notice = "NoticeBrush";
    public const string Panel = "PanelBrush";
    public const string Passed = "PassedBrush";
    public const string Popup = "PopupBrush";
    public const string PopupBorder = "PopupBorderBrush";
    public const string PopupCrown = "PopupCrownBrush";
    public const string PopupShadow = "PopupShadowBrush";
    public const string Run = "RunBrush";
    public const string Selection = "SelectionBrush";
    public const string StripeRule = "StripeRuleBrush";
    public const string StripeSelected = "StripeSelectedBrush";
    public const string StripeSelectedIcon = "StripeSelectedIconBrush";
    public const string SyntaxLink = "Syntax.Link";
    public const string TabActive = "TabActiveBrush";
    public const string TabCloseHover = "TabCloseHoverBrush";
    public const string TabShadow = "TabShadowBrush";
    public const string TerminalAnsi0 = "Terminal.Ansi0";
    public const string TerminalAnsi15 = "Terminal.Ansi15";
    public const string TerminalAnsi7 = "Terminal.Ansi7";
    public const string TerminalAnsi8 = "Terminal.Ansi8";
    public const string TerminalBackground = "Terminal.Background";
    public const string TerminalCursor = "Terminal.Cursor";
    public const string TerminalForeground = "Terminal.Foreground";
    public const string TerminalSelection = "Terminal.Selection";
    public const string ScrollTrack = "ScrollTrackBrush";
    public const string Text = "TextBrush";
    public const string Thumb = "ThumbBrush";
    public const string ThumbHover = "ThumbHoverBrush";
    public const string Title = "TitleBrush";
    public const string TitleHover = "TitleHoverBrush";
    public const string TitleText = "TitleTextBrush";
    public const string Warning = "WarningBrush";
    public const string WelcomeChip = "WelcomeChipBrush";
    public const string WelcomeChipIcon = "WelcomeChipIconBrush";
    public const string WelcomeTile = "WelcomeTileBrush";
    public const string WelcomeTileBorder = "WelcomeTileBorderBrush";

    /// <summary>A file icon's colour by its hue's name (blue, green, ...).</summary>
    public static string File(string hue) => $"File.{hue}";

    /// <summary>One of the terminal's sixteen colours, from 0.</summary>
    public static string Ansi(int index) => $"Terminal.Ansi{index}";
}
