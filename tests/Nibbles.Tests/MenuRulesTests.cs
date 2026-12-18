using Avalonia.Automation;
using Avalonia.Controls;
using Nibbles.App.ServerFiles;
using Nibbles.App.ServerScripts;
using Nibbles.App.Shell;
using Nibbles.App.SourceControl;
using Nibbles.Editor;
using Nibbles.Tests.Window;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests;

/// <summary>A command is reached by its menu, as well as by the palette and its keys: one left out of every menu is a fault
/// nobody sees until they look for it (the editor's commands once were in none).</summary>
public sealed class MenuRulesTests
{
    [Fact]
    public Task Every_command_is_in_a_menu_or_named_palette_only() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        MainWindow window = rig.Window;
        HashSet<string> shown =
        [
            .. Names(window.BuildMenu().Items),
            .. Names(window.EditorMenu().Items),
            .. Names(window.TabMenu(((ISourceControlHost)window).OpenTabs.First()).Items),
        ];

        List<string> faults = [];
        foreach (AppAction action in window.Commands)
        {
            bool inAMenu = shown.Contains(action.Name);
            if (!inAMenu && !action.PaletteOnly)
            {
                faults.Add($"{action.Name} is in no menu, and is not named palette-only");
            }
            else if (inAMenu && action.PaletteOnly)
            {
                faults.Add($"{action.Name} is named palette-only, and is in a menu");
            }
        }
        Assert.True(faults.Count == 0, string.Join(Environment.NewLine, faults));
    });

    [Fact]
    public Task Stop_Server_Transfer_is_palette_only_and_offered_only_while_a_transfer_runs() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        AppAction stop = rig.Window.Commands.Single(action => action.Name == ServerFilesWords.StopTransfer);

        Assert.True(stop.PaletteOnly, "a transfer is stopped by the status bar's click or the palette, never a menu's item");
        Assert.False(stop.Can(), "nothing runs, so there is nothing to stop");
        Assert.Equal(ServerFilesWords.StopTransferWhy, stop.Why);
    });

    [Fact]
    public Task No_two_commands_share_keys_or_a_name() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        List<string> faults = [];
        // Keys are compared as the gestures they parse to, the extra keys (AlsoKeys) too, so two spellings of one gesture meet.
        IEnumerable<(AppAction Action, string Gesture)> pressed = rig.Window.Commands
            .Where(action => action.Heard)
            .SelectMany(action => new[] { action.Keys, action.AlsoKeys }.OfType<string>().Select(keys => (action, Gesture: Gestures(keys))));
        foreach (IGrouping<string, (AppAction Action, string Gesture)> same in pressed.GroupBy(each => each.Gesture))
        {
            // A key may serve two commands that act in different places (the editor's and a popup's: not heard by the window);
            // the window's own may not. F5 runs a script, and lists a server's folder again: the commands that say so
            // (SharesKeys) go to the one that can run.
            List<AppAction> heard = [.. same.Select(each => each.Action).Distinct()];
            if (heard.Count > 1 && !heard.All(action => action.SharesKeys))
            {
                faults.Add($"{same.Key} runs {string.Join(" and ", heard.Select(action => action.Name))}");
            }
        }
        foreach (IGrouping<string, AppAction> same in rig.Window.Commands.GroupBy(action => action.Palette ?? action.Name).Where(group => group.Count() > 1))
        {
            faults.Add($"the palette lists {same.Key} {same.Count()} times");
        }
        Assert.True(faults.Count == 0, string.Join(Environment.NewLine, faults));
    });

    [Fact]
    public Task Run_Script_and_Refresh_Folder_share_F5_and_are_never_both_able_to_run() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = ServerChangesTests.Setup.Open(server =>
        {
            server.AddFile("/home/user/run.sh", "#!/bin/sh\n", 0x1ED);
        });
        MainWindow window = set.Rig.Window;
        AppAction run = window.Commands.Single(action => action.Name == "Run Script or Selection");
        AppAction refresh = window.Commands.Single(action => action.Name == ServerFilesWords.RefreshFolder);
        AppAction arguments = window.Commands.Single(action => action.Name == ServerFilesWords.SetArguments);
        Assert.True(run.SharesKeys && refresh.SharesKeys);
        Assert.Equal(run.Keys, refresh.Keys);
        Assert.True(arguments.PaletteOnly);
        Assert.Null(arguments.Keys);

        ServerPage page = await set.Explore();
        window.ShowTab(page);
        await Headless.Until(() => refresh.Can(), "the page to be in front");
        Assert.False(run.Can(), "on the page F5 refreshes");
        Assert.False(arguments.Can());

        EditorTab script = await set.Open(page, "run.sh");
        window.ShowTab(script);
        await Headless.Until(() => run.Can(), "the script to be in front");
        Assert.False(refresh.Can(), "in a script F5 runs");
        Assert.True(arguments.Can());

        window.ShowTab(page);
        await Headless.Until(() => refresh.Can(), "the page again");
        EditorTab notes = await set.Open(page, "notes.txt");
        window.ShowTab(notes);
        await Headless.Until(() => !run.Can(), "a file that is no script");
        Assert.False(refresh.Can());
        Assert.False(arguments.Can());
        Assert.Equal(ServerScriptsWords.SetArgumentsWhy, arguments.Why);
    });

    /// <summary>Keys as what they press: the modifiers and key of each gesture, so "Ctrl+Add" and "Control+Add" are one.</summary>
    private static string Gestures(string keys)
    {
        KeyChord chord = KeyWords.Chord(keys);
        string first = $"{chord.First.KeyModifiers}+{chord.First.Key}";
        return chord.Second is { } second ? $"{first} {second.KeyModifiers}+{second.Key}" : first;
    }

    /// <summary>The names of the commands in a menu, its submenus' too.</summary>
    private static IEnumerable<string> Names(IEnumerable<object?> items)
    {
        foreach (MenuItem item in items.OfType<MenuItem>())
        {
            if (AutomationProperties.GetName(item) is { Length: > 0 } name)
            {
                yield return name;
            }
            foreach (string inner in Names(item.Items.Cast<object?>()))
            {
                yield return inner;
            }
        }
    }
}
