using Avalonia.Controls;

namespace Nibbles.App.Shell;

/// <summary>The tips of the window's buttons: each names what the button does and, where there are keys, the keys that do the
/// same, taken from <see cref="Shortcuts"/> so that they agree with the menu.</summary>
internal sealed partial class MainWindow
{
    private void StartTips()
    {
        Tips.Set(MenuButton, "Menu");
        Tips.Set(ProjectButton, "Open another folder", Shortcuts.OpenFolder);
        Tips.Set(BranchButton, "Switch or create a branch");
        Tips.Set(SettingsButton, "Settings", Shortcuts.Settings);
        Tips.Set(MinimizeButton, "Minimize");
        Tips.Set(MaximizeButton, "Maximize");
        Tips.Set(CloseButton, "Close");
        Tips.Set(ExplorerStrip, "Explorer", Shortcuts.Explorer);
        Tips.Set(SearchStrip, "Search", Shortcuts.FindInFiles);
        Tips.Set(GitStrip, "Source Control", Shortcuts.Git);
        Tips.Set(TerminalStrip, "Terminal", Shortcuts.Terminal);
        Tips.Set(ConnectionsStrip, "Connections");
        Tips.Set(AllTabs, "All open tabs");
        Tips.Set(PreviewButton, "Switch between source and preview", Shortcuts.Preview);
        Tips.Set(BranchStatusPanel, "Switch or create a branch");
        Tips.Set(ChangesStatus, "Show the changes", Shortcuts.Git);
        Tips.Set(CaretStatus, "Go to line", Shortcuts.GoToLine);
        Tips.Set(EolStatus, "Line endings: click to change");
        Tips.Set(EncodingStatus, "Encoding the file is saved in");
        Tips.Set(IndentStatus, "Indentation: click to change");
        Tips.Set(LanguageStatus, "Language");
    }
}
