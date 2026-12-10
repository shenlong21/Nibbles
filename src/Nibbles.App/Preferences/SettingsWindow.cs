using Avalonia.Controls;
using Nibbles.Core.Preferences;

namespace Nibbles.App.Preferences;

/// <summary>Settings, as Passenger's: the pages down the left under a search box, the chosen page's rows at the right, and
/// at the foot the version and Close. Every row comes from a declaration (<see cref="Declared"/>); a change is in force and
/// kept at once, through the settings' own <see cref="Settings.Announce"/>.</summary>
internal sealed class SettingsWindow : DialogWindow
{
    private readonly OptionPages<Settings> body;

    /// <summary>Settings, opened on <paramref name="page"/> (the first where none is named), at the row of
    /// <paramref name="setting"/> where one is.</summary>
    public SettingsWindow(Settings settings, string? page = null, Setting<Settings>? setting = null)
        : base(SettingsWords.Title, PopupFrame.Widest, Sizes.DialogTall)
    {
        body = new OptionPages<Settings>(Pages.Tree, Declared.All, settings) { CarriedFont = Themes.CarriedCodeFont };
        body.Changed += settings.Announce;
        TextBlock about = new() { Text = SettingsWords.About, Classes = { StyleClasses.Caption, StyleClasses.Muted } };
        Content = Dialogs.WithFooter(body, about, Buttons.Of(SettingsWords.Close, Close));
        if (page is not null)
        {
            Opened += (_, _) => body.Show(page, setting);
        }
    }

    /// <summary>The window's pages and rows, for a test to look at.</summary>
    public OptionPages<Settings> Body => body;
}
