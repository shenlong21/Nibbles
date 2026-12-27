using Nibbles.App.Preferences;
using Nibbles.Core.Preferences;

namespace Nibbles.App.Shell;

/// <summary>The window's part of a change of a setting: whoever made it (Settings, a menu, a panel), the window hears it here
/// and sends it to the one place that acts on it. What is the app's (the features, the theme, the fonts, the updates) its
/// owner has done already (<see cref="Windows.WindowsController"/>). A setting not named here is read where it acts.</summary>
internal sealed partial class MainWindow
{
    private void StartSettings()
    {
        settings.Changed += SettingChanged;
        Closed += (_, _) => settings.Changed -= SettingChanged;
    }

    /// <summary>Opens Settings on a page (the first where none is named), at a row where one is.</summary>
    internal void ShowSettings(string? page = null, Setting<Settings>? row = null) => _ = Dialogs.ShowAsync<object>(new SettingsWindow(settings, page, row, Folder), this);

    private void SettingChanged(Setting<Settings> setting)
    {
        if (FeatureSwitches.IsSwitch(setting))
        {
            // The owner turned the feature; its tool windows are the window's.
            tools.FollowFeatures();
            return;
        }
        switch (setting.Member)
        {
            case nameof(Settings.Theme):
                // High Contrast may be standing in for the one chosen, whose arrangement then waits.
                if (Themes.Current.Name == Themes.Find(settings.Theme).Name)
                {
                    OpenAsThemeSays();
                }
                break;
            case nameof(Settings.EditorTabs):
            case nameof(Settings.ToolWindowButtons):
                FollowTheme();
                break;
            case nameof(Settings.FontSize):
            case nameof(Settings.FontSizeChosen):
            case nameof(Settings.LineSpacing):
            case nameof(Settings.Ligatures):
            case nameof(Settings.LineNumbers):
            case nameof(Settings.WheelZoom):
            case nameof(Settings.WordWrap):
                FollowEditorSettings();
                break;
            case nameof(Settings.ShowWhitespace):
            case nameof(Settings.VimKeys):
                modes.FollowSettings();
                break;
            case nameof(Settings.TerminalShell):
            case nameof(Settings.TerminalFontSize):
            case nameof(Settings.TerminalCursor):
            case nameof(Settings.TerminalCopyOnSelection):
                terminal.FollowSettings();
                break;
            case nameof(Settings.GitByFolder):
            case nameof(Settings.SignOff):
            case nameof(Settings.DiffSideBySide):
                scm.FollowSettings();
                break;
            case nameof(Settings.KeepHistory):
                history.Refresh();
                break;
            case nameof(Settings.AlwaysSelectOpenedFile):
                explorer.Follow();
                break;
        }
    }
}
