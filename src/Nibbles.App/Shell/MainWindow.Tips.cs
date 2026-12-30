namespace Nibbles.App.Shell;

/// <summary>The tips of the window's buttons: each names what the button does and, where there are keys, the keys that do the
/// same, taken from <see cref="Shortcuts"/> so that they agree with the menu.</summary>
internal sealed partial class MainWindow
{
    private const string BranchTip = "Switch or create a branch";

    private void StartTips()
    {
        ToolButtons.Give(MenuButton, IconKeys.Menu, "Menu");
        Tips.Set(ProjectButton, "Open a folder or file");
        Tips.Set(BranchButton, BranchTip);
        ActionButtons.Give(BackButton, IconKeys.Back, actions.Back);
        ActionButtons.Give(ForwardButton, IconKeys.Forward, actions.Forward);
        GreyArrows();
        navigation.Changed += GreyArrows;
        ActionButtons.Give(SearchButton, IconKeys.Search, actions.FindInFiles);
        ActionButtons.Give(SettingsButton, IconKeys.Settings, actions.Settings);
        ToolButtons.Give(AllTabs, IconKeys.ChevronDown, "All open tabs", glyph: true);
        Tips.Set(PreviewButton, "Switch between source and preview", Shortcuts.Preview);
    }

    /// <summary>Back and Forward stand greyed while there is nowhere to go.</summary>
    private void GreyArrows()
    {
        ActionButtons.Grey(BackButton, actions.Back);
        ActionButtons.Grey(ForwardButton, actions.Forward);
    }
}
