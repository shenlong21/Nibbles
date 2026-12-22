using Nibbles.Core.Preferences;

namespace Nibbles.App.Preferences;

/// <summary>The pages of Settings: their ids (what a link names) and the tree, in Passenger's order and names.</summary>
internal static class Pages
{
    public const string Appearance = "appearance";
    public const string Layout = "appearance.layout";
    public const string Animations = "appearance.animations";
    public const string Accessibility = "accessibility";
    public const string General = "general";
    public const string Editor = "editor";
    public const string Typing = "editor.typing";
    public const string Saving = "editor.saving";
    public const string Explorer = "explorer";
    public const string Terminal = "terminal";
    public const string VersionControl = "versionControl";

    public static SettingsPages Tree { get; } = new(
    [
        new SettingsPage(Appearance, SettingsWords.PageNames.Appearance),
        new SettingsPage(Layout, SettingsWords.PageNames.Layout, Appearance),
        new SettingsPage(Animations, SettingsWords.PageNames.Animations, Appearance),
        new SettingsPage(Accessibility, SettingsWords.PageNames.Accessibility),
        new SettingsPage(General, SettingsWords.PageNames.General),
        new SettingsPage(Editor, SettingsWords.PageNames.Editor),
        new SettingsPage(Typing, SettingsWords.PageNames.Typing, Editor),
        new SettingsPage(Saving, SettingsWords.PageNames.Saving, Editor),
        new SettingsPage(Explorer, SettingsWords.PageNames.Explorer),
        new SettingsPage(Terminal, SettingsWords.PageNames.Terminal),
        new SettingsPage(VersionControl, SettingsWords.PageNames.VersionControl),
    ]);
}
