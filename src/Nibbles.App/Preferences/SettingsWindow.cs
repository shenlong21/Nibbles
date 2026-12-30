using Avalonia.Controls;
using Nibbles.App.Terminals;
using Nibbles.Core.Preferences;
using Nibbles.Editor;

namespace Nibbles.App.Preferences;

/// <summary>Settings, as Passenger's: the pages down the left under a search box, the chosen page's rows at the right, and
/// at the foot the version and Close. Every row comes from a declaration (<see cref="Declared"/>); a change is in force and
/// kept at once, through the settings' own <see cref="Settings.Announce"/>.</summary>
internal sealed class SettingsWindow : DialogWindow
{
    private readonly OptionPages<Settings> body;
    private readonly string? folder;
    private readonly CancellationTokenSource walking = new();

    /// <summary>Settings, opened on <paramref name="page"/> (the first where none is named), at the row of
    /// <paramref name="setting"/> where one is.</summary>
    public SettingsWindow(Settings settings, string? page = null, Setting<Settings>? setting = null, string? folder = null)
        : base(SettingsWords.Title, PopupFrame.Widest, Sizes.DialogTall)
    {
        this.folder = folder;
        body = new OptionPages<Settings>(Pages.Tree, Declared.All, settings) { CarriedFont = Themes.CarriedCodeFont };
        body.Changed += settings.Announce;
        TextBlock about = new() { Text = SettingsWords.About, Classes = { StyleClasses.Caption, StyleClasses.Muted } };
        Content = Dialogs.WithFooter(body, about, Buttons.Of(SettingsWords.Close, Close));
        Opened += (_, _) =>
        {
            // A change made elsewhere (another window, a menu, Ctrl+wheel) is shown here while this one is open.
            settings.Changed += body.Follow;
            // The shells on this computer may not be known yet, or have changed since: the Shell row follows the search.
            InstalledShells.Changed += ShowShellsAgain;
            InstalledShells.Look(folder);
            if (page is not null)
            {
                body.Show(page, setting);
            }
            Passenger.Core.UnawaitedWork.Observe(SayWhatTheFolderSets());
        };
        Closed += (_, _) =>
        {
            settings.Changed -= body.Follow;
            InstalledShells.Changed -= ShowShellsAgain;
            walking.Cancel();
        };
    }

    private void ShowShellsAgain() => body.Follow(Declared.TerminalShell);

    /// <summary>Reads what the open folder's .editorconfig files set, off the window's thread, and says it under the rows
    /// that name those keys. The window is already shown: a slow walk only delays the lines.</summary>
    private async Task SayWhatTheFolderSets()
    {
        if (folder is null)
        {
            return;
        }
        EditorConfigOver[] overs = [.. Declared.All.WithRows.Select(s => s.Row!.Over).OfType<EditorConfigOver>()];
        try
        {
            IReadOnlyDictionary<EditorConfigOver, IReadOnlyList<string>> said =
                await FolderConventions.ReadAsync(folder, overs, SettingsWords.AndMore, walking.Token);
            foreach ((EditorConfigOver over, IReadOnlyList<string> lines) in said)
            {
                body.SayOver(over, lines);
            }
        }
        catch (OperationCanceledException)
        {
            // Settings was closed before the walk ended: there is nothing left to say it to.
        }
    }

    /// <summary>The window's pages and rows, for a test to look at.</summary>
    public OptionPages<Settings> Body => body;
}
