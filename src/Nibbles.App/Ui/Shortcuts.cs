namespace Nibbles.App;

/// <summary>Every shortcut the window shows, in one place: the menu and the tips name keys from here, so that the two never
/// say different keys for one action. (The window's key handling, in MainWindow, is what hears them.)</summary>
internal static class Shortcuts
{
    public const string OpenFolder = "Ctrl+K";
    public const string OpenFile = "Ctrl+O";
    public const string NewWindow = "Ctrl+Shift+N";
    public const string Save = "Ctrl+S";
    public const string CloseTab = "Ctrl+W";
    public const string ReopenTab = "Ctrl+Shift+T";
    public const string Settings = "Ctrl+,";
    public const string Undo = "Ctrl+Z";
    public const string Redo = "Ctrl+Y";
    public const string Cut = "Ctrl+X";
    public const string Copy = "Ctrl+C";
    public const string Paste = "Ctrl+V";
    public const string SelectAll = "Ctrl+A";
    public const string Find = "Ctrl+F";
    public const string Replace = "Ctrl+H";
    public const string FindInFiles = "Ctrl+Shift+F";
    public const string ReplaceInFiles = "Ctrl+Shift+H";
    public const string MatchCase = "Alt+C";
    public const string WholeWords = "Alt+O";
    public const string Regex = "Alt+X";
    public const string Explorer = "Ctrl+Shift+E";
    public const string Git = "Ctrl+Shift+G";
    public const string Problems = "Ctrl+Shift+M";
    public const string Terminal = "Ctrl+`";
    public const string NewTerminal = "Ctrl+Shift+`";
    public const string SidePanel = "Ctrl+B";
    public const string Commands = "Ctrl+Shift+P";
    public const string Preview = "Ctrl+Shift+V";
    public const string GoToFile = "Ctrl+P";
    public const string GoToLine = "Ctrl+G";
    public const string NextTab = "Ctrl+PageDown";
    public const string PreviousTab = "Ctrl+PageUp";
    public const string WordWrap = "Alt+Z";
    public const string FormatDocument = "Shift+Alt+F";
    public const string GoToDefinition = "F12";
    public const string RenameSymbol = "F2";
    public const string Complete = "Ctrl+Space";
    public const string QuickInfo = "Ctrl+Q";
    public const string Rename = "F2";
    public const string Delete = "Delete";
    public const string ContextMenu = "Shift+F10";
    public const string SwitchTab = "Ctrl+Tab";
    public const string SwitchTabBack = "Ctrl+Shift+Tab";
    public const string NextProblem = "F8";
    public const string PreviousProblem = "Shift+F8";
    public const string MoveLineUp = "Alt+Up";
    public const string MoveLineDown = "Alt+Down";
    public const string DuplicateLine = "Shift+Alt+Down";
    public const string DeleteLine = "Ctrl+Shift+K";
    public const string JoinLines = "Ctrl+Shift+J";
    public const string LineComment = "Ctrl+/";
    public const string BlockComment = "Shift+Alt+A";
    public const string NextOccurrence = "Ctrl+D";
    public const string AllOccurrences = "Ctrl+Shift+L";
    public const string CaretAbove = "Ctrl+Alt+Up";
    public const string CaretBelow = "Ctrl+Alt+Down";
    public const string ColumnMode = "Shift+Alt+Insert";
    public const string MatchBracket = "Ctrl+Shift+\\";
    public const string ZoomIn = "Ctrl+=";
    public const string ZoomOut = "Ctrl+-";
    public const string ZoomReset = "Ctrl+0";
}
