using Nibbles.Core.History;
using Nibbles.Core.Scripts;

namespace Nibbles.App.Preferences;

/// <summary>Every word of the settings window, written once: each page's name, each setting's label, note and the words a
/// search matches beside them, the choices, why a row is off, and the words of the links and questions that go with them.</summary>
internal static class SettingsWords
{
    public const string Title = "Settings";
    public const string Close = "Close";

    /// <summary>The About line at the foot: the name and the version.</summary>
    public static string About => $"Nibbles {Product.Version}";

    /// <summary>The last of the .editorconfig lines said of a row, where there are more than it shows.</summary>
    public static string AndMore(int count) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"and {count} more");

    /// <summary>The pages' names.</summary>
    public static class PageNames
    {
        public const string Appearance = "Appearance";
        public const string Layout = "Layout";
        public const string Animations = "Animations";
        public const string Accessibility = "Accessibility";
        public const string General = "General";
        public const string Editor = "Editor";
        public const string Typing = "Typing";
        public const string Saving = "Saving";
        public const string Explorer = "Explorer";
        public const string Terminal = "Terminal";
        public const string VersionControl = "Version Control";
    }

    /// <summary>Why a row is off.</summary>
    public static class Whys
    {
        public const string HighContrast = "while the system asks for high contrast and High Contrast is on";
        public const string DarkTheme = "this theme is dark only";
        public const string NoPicture = "this theme has no picture";
        public const string NothingKeeps = "nothing on this computer keeps what is deleted";
        public const string AnimationsOff = "while Animations is off";
        public const string FolderTrustOff = "while Folder trust is off";
    }

    /// <summary>The words of a link that opens Settings at a page ("Explorer Settings…").</summary>
    public static class Links
    {
        public const string Explorer = "Explorer Settings…";
        public const string Indentation = "Settings…";
        public const string LocalHistory = "Turn on in Settings";
    }

    /// <summary>The question asked as the window closes while "Confirm before closing" is on.</summary>
    public static class Closing
    {
        public const string Title = "Close Nibbles?";
        public const string Question = "Close Nibbles?";
        public const string Button = "Close";
    }

    // Appearance

    public static class Theme
    {
        public const string Label = "Theme";
        public const string Search = "colour color palette scheme dark light";
    }

    public static class Appearance
    {
        public const string Label = "Light or dark";
        public const string Search = "appearance dark light mode system";
        public const string System = "System";
        public const string Dark = "Dark";
        public const string Light = "Light";
    }

    public static class BackgroundPicture
    {
        public const string Label = "Background picture";
        public const string Note = "The picture some themes draw behind the window's areas.";
        public const string Search = "image wallpaper backdrop theme";
    }

    public static class Corners
    {
        public const string Label = "Corners";
        public const string Note = "\"Theme\" is as the theme has them. Tabs and headers change with the corners.";
        public const string Search = "shape rounded round square tabs headers";
        public const string Theme = "Theme";

        private static readonly Dictionary<string, string> Shapes = new()
        {
            ["pill"] = "Default", ["card"] = "Card", ["soft"] = "Soft", ["flat"] = "Flat",
            ["square"] = "Square", ["stark"] = "Stark", ["glass"] = "Glass",
        };

        /// <summary>The words of a shape (<c>ThemePalette.Shapes</c>); every one has its own, which a test holds.</summary>
        public static string Of(string shape) => Shapes[shape];
    }

    public static class ThemesFolder
    {
        public const string Label = "Themes folder";
        public const string Button = "Open themes folder";
        public const string Note = "Put a palette file (.json) there to add a theme.";
        public const string Search = "palette json user custom";
    }

    public static class EditorTabs
    {
        public const string Label = "Editor tabs";
        public const string Note = "\"Theme\" is as the theme arranges them.";
        public const string Search = "tab bar position top left right";
        public const string Theme = "Theme";
        public const string Top = "Top";
        public const string Left = "Left";
        public const string Right = "Right";
    }

    public static class ToolWindowButtons
    {
        public const string Label = "Tool window buttons";
        public const string Note = "\"Theme\" is as the theme arranges them.";
        public const string Search = "stripe side bar icons names";
        public const string Theme = "Theme";
        public const string Icons = "Icons";
        public const string Names = "Names";
    }

    public static class Animations
    {
        public const string Label = "Animations";
        public const string Note = "Off: everything opens, closes and folds at once.";
        public const string Search = "motion reduce movement slide effects accessibility";
    }

    public static class SidePanelAnimation
    {
        public const string Label = "Side panels";
        public const string Note = "The panels at the sides slide open and shut.";
        public const string Search = "animation motion sidebar tool window";
    }

    public static class FolderAnimation
    {
        public const string Label = "Folders";
        public const string Note = "The rows under a folder, and in other trees, slide open and shut.";
        public const string Search = "animation motion explorer tree expand collapse";
    }

    public static class CodeFoldAnimation
    {
        public const string Label = "Folded code";
        public const string Note = "The lines under a fold slide as it folds and unfolds.";
        public const string Search = "animation motion editor folding collapse region";
    }

    // Accessibility

    public static class HighContrast
    {
        public const string Label = "Use High Contrast with the system";
        public const string Note = "Takes the High Contrast theme while the system asks for high contrast.";
        public const string Search = "accessibility contrast windows";
    }

    // General

    public static class ReopenLastFolder
    {
        public const string Label = "Reopen the last folder at start";
        public const string Note = "Off: Nibbles starts on the Welcome page, with no folder open.";
        public const string Search = "startup welcome recent project";
    }

    public static class ConfirmBeforeClosing
    {
        public const string Label = "Confirm before closing";
        public const string Note = "Asks before the window closes.";
        public const string Search = "exit quit close window ask";
    }

    public static class OpenFolders
    {
        public const string Label = "Where folders open";
        public const string Note = "While files are open, a folder opens here, in a new window, or asks.";
        public const string Search = "new window open folder ask";
        public const string Ask = "Ask";
        public const string Here = "This window";
        public const string New = "A new window";
    }

    public static class KeepHistory
    {
        public const string Label = "Local history";
        public const string Search = "earlier versions revisions undo restore";

        public static string Note => $"Keeps earlier versions of files on this computer for {FileHistory.Days} days.";
    }

    public static class CheckForUpdates
    {
        public const string Label = "Check for updates";
        public const string Note = "Asks GitHub for the list of releases, at start and once a day.";
        public const string Search = "new version release upgrade";
    }

    public static class PlainSecrets
    {
        public const string Label = "Keep passwords unencrypted where no keyring runs";
        public const string Note = "For the passwords of connections, where this computer has no keyring to keep them in.";
        public const string Search = "secret password credentials connections keyring";
    }

    // Editor

    public static class EditorFont
    {
        public const string Label = "Font";
        public const string None = "As the theme";
        public const string Search = "family typeface monospace";
    }

    public static class FontSize
    {
        public const string Label = "Font size";
        public const string Follows = "As the theme";
        public const string Unit = "px";
        public const string Search = "text zoom bigger smaller";
    }

    public static class LineSpacing
    {
        public const string Label = "Line spacing";
        public const string Note = "How tall a line is, as a multiple of the font size.";
        public const string Search = "leading height";
    }

    public static class Ligatures
    {
        public const string Label = "Ligatures";
        public const string Note = "Draws pairs of characters such as != and => as one sign, where the font has them.";
        public const string Search = "font arrows";
    }

    public static class LineNumbers
    {
        public const string Label = "Line numbers";
        public const string Search = "gutter";
    }

    public static class WheelZoom
    {
        public const string Label = "Ctrl+wheel zooms";
        public const string Note = "Holding Ctrl and turning the mouse wheel over the editor changes the font size.";
        public const string Search = "mouse scroll text size";
    }

    public static class ShowWhitespace
    {
        public const string Label = "Show whitespace";
        public const string Note = "Draws spaces as dots and tabs as arrows.";
        public const string Search = "spaces tabs invisible characters";
    }

    public static class WordWrap
    {
        public const string Label = "Word wrap";
        public const string Note = "Wraps long lines at the editor's edge.";
        public const string Search = "soft wrap long lines";
    }

    public static class VimKeys
    {
        public const string Label = "Vim keys";
        public const string Note = "The editor takes Vim's keys and modes.";
        public const string Search = "modal modes keybindings";
    }

    public static class TrimOnSave
    {
        public const string Label = "Trim space at line ends";
        public const string Note = "Removes the space at the ends of lines when a file is saved. Files on a server are written as they are.";
        public const string Search = "trailing whitespace";
    }

    public static class FinalNewline
    {
        public const string Label = "End with a new line";
        public const string Note = "Ends a file with a line break when it is saved. Files on a server are written as they are.";
        public const string Search = "final newline eof";
    }

    // Explorer

    public static class AlwaysSelect
    {
        public const string Label = "Always select the opened file";
        public const string Note = "Chooses the row of the file in front. Locate works either way.";
        public const string Search = "follow editor sync reveal locate";
    }

    public static class OpenOnOneClick
    {
        public const string Label = "Open a file with one click";
        public const string Note = "Off: a click picks a row and a double click opens it.";
        public const string Search = "single double click";
    }

    public static class DeleteUnasked
    {
        public const string Label = "Delete without asking";
        public const string Note = "Moves files to the Recycle Bin without asking first.";
        public const string Search = "trash recycle confirm remove";
    }

    // Terminal

    public static class TerminalShell
    {
        public const string Label = "Shell";
        public const string Note = "The shell a new terminal starts. System default is the computer's own: on Windows PowerShell; on Linux the shell your account uses (bash, zsh, fish or another), and bash or sh where it names none.";
        public const string Search = "powershell bash zsh fish command prompt system default program";

        /// <summary>The system default, saying which shell it is.</summary>
        public static string SystemDefault(string shell) => $"{TerminalShells.Name(TerminalShells.SystemId)} ({shell})";
    }

    public static class TerminalFont
    {
        public const string Label = "Font";
        public const string None = "Same as the editor";
        public const string Search = "family typeface";
    }

    public static class TerminalFontSize
    {
        public const string Label = "Font size";
        public const string Follows = "Same as the editor";
        public const string Unit = "px";
        public const string Search = "text zoom";
    }

    public static class TerminalCursor
    {
        public const string Label = "Cursor";
        public const string Search = "caret shape block underline bar";
        public const string Block = "Block";
        public const string Underline = "Underline";
        public const string Bar = "Bar";
    }

    public static class TerminalCopy
    {
        public const string Label = "Copy on selection";
        public const string Note = "Copies the text to the clipboard as soon as it is selected.";
        public const string Search = "clipboard select";
    }

    public static class ScriptArguments
    {
        public const string Label = "Script arguments";
        public const string Note = "Run a script, here or on a server, with arguments you set.";
        public const string Search = "parameters args run local remote powershell bash";
    }

    // Version Control

    public static class FolderTrust
    {
        public const string Label = "Folder trust";
        public const string Note = "Asks before Git or a language server runs in a folder you have not trusted. With this off, every folder is trusted.";
        public const string Search = "untrusted safety security repository allow";
    }

    public static class AnsweredFolders
    {
        public const string Label = "Trusted folders";
        public const string Note = "Forget takes an answer back.";
        public const string None = "No folder has been answered for yet.";
        public const string Search = "untrusted forget revoke remove repository permission allow answered";
    }

    public static class DiffSideBySide
    {
        public const string Label = "Diffs side by side";
        public const string Note = "Shows a diff in two columns instead of one.";
        public const string Search = "split inline compare";
    }

    public static class GitByFolder
    {
        public const string Label = "Changes by folder";
        public const string Note = "Lists the changed files under their folders.";
        public const string Search = "git tree group";
    }

    public static class SignOff
    {
        public const string Label = "Sign off commits";
        public const string Note = "Adds a Signed-off-by line with the committer's name.";
        public const string Search = "git dco";
    }
}
