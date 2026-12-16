using Avalonia.Automation;
using Avalonia.Controls;
using Nibbles.App.Shell;
using Nibbles.App.SourceControl;
using Nibbles.Tests.Window;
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
    public Task No_two_commands_share_keys_or_a_name() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        List<string> faults = [];
        foreach (IGrouping<string, AppAction> same in rig.Window.Commands.Where(action => action.Keys is not null).GroupBy(action => action.Keys!))
        {
            // A key may serve two commands that act in different places (the editor's and a popup's); the window's own may not.
            // F5 runs a script, and lists a server's folder again: the commands that say so (SharesKeys) go to the one that can run.
            List<AppAction> heard = [.. same.Where(action => action.Heard)];
            if (heard.Count > 1 && !heard.All(action => action.SharesKeys))
            {
                faults.Add($"{same.Key} runs {string.Join(" and ", same.Select(action => action.Name))}");
            }
        }
        foreach (IGrouping<string, AppAction> same in rig.Window.Commands.GroupBy(action => action.Palette ?? action.Name).Where(group => group.Count() > 1))
        {
            faults.Add($"the palette lists {same.Key} {same.Count()} times");
        }
        Assert.True(faults.Count == 0, string.Join(Environment.NewLine, faults));
    });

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
