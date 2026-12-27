using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Docking;
using Nibbles.App.History;
using Nibbles.App.Preferences;
using Nibbles.App.SourceControl;
using Nibbles.Core.History;
using Nibbles.Core.State;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A setting changed after a part of the window was made (a diff, Local History, an open Settings) is followed
/// by that part at once, whoever changed it.</summary>
public sealed class FollowedSettingsTests
{
    [Fact]
    public Task Open_diffs_change_their_view_together_from_Settings_or_from_one_of_them() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo one\necho two\n");
        File.WriteAllText(rig.PathOf("b.sh"), "echo one\necho three\n");
        SettingsWindow settings = await OpenSettings(rig, Pages.VersionControl);
        CheckBox sides = (CheckBox)settings.Body.RowOf(Declared.DiffSideBySide)!.Editor;
        sides.IsChecked = false;
        try
        {
            // One of Local History's and one of Source Control's.
            await rig.Click(Stripe(rig, IconKeys.History));
            await Headless.Until(() => rig.Find<HistoryView>() is not null && Versions(rig).Count == 1, "the file as opened");
            await rig.Click((Control)List(rig).ContainerFromIndex(0)!);
            await Headless.Until(() => Tabs(rig).Count == 1, "Local History's comparison");
            ((Nibbles.App.Explorer.IExplorerHost)rig.Window).CompareFiles(rig.PathOf("a.sh"), rig.PathOf("b.sh"));
            await Headless.Until(() => Tabs(rig).Count == 2, "the two files' comparison");
            DiffTab[] diffs = [.. Tabs(rig)];
            Assert.All(diffs, diff => Assert.False(diff.SideBySide));

            sides.IsChecked = true;
            Assert.All(diffs, diff => Assert.True(diff.SideBySide));

            // The button on the diff in front: the other follows it, and so does the open Settings.
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            await rig.Click(Buttons(rig, "Inline").Single());
            Assert.All(diffs, diff => Assert.False(diff.SideBySide));
            Assert.False(((CheckBox)settings.Body.RowOf(Declared.DiffSideBySide)!.Editor).IsChecked);
            Assert.False(Settings.Load().DiffSideBySide);
        }
        finally
        {
            settings.Close();
        }
    });

    [Fact]
    public Task The_History_window_follows_Keep_history_at_once() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo one\n");
        await rig.Click(Stripe(rig, IconKeys.History));
        await Headless.Until(() => rig.Find<HistoryView>() is not null && Versions(rig).Count == 1, "the file as opened");
        SettingsWindow settings = await OpenSettings(rig, Pages.General);
        try
        {
            ((CheckBox)settings.Body.RowOf(Declared.KeepHistory)!.Editor).IsChecked = false;
            await Headless.Until(() => Says(rig, "Local history is off."), "the window to say history is off");

            ((CheckBox)settings.Body.RowOf(Declared.KeepHistory)!.Editor).IsChecked = true;
            await Headless.Until(() => !Says(rig, "Local history is off.") && Versions(rig).Count == 1, "the versions to be listed again");
        }
        finally
        {
            ((CheckBox)settings.Body.RowOf(Declared.KeepHistory)!.Editor).IsChecked = true;
            settings.Close();
        }
    });

    [Fact]
    public Task An_open_Settings_window_shows_what_is_changed_elsewhere_until_it_is_closed() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        Settings kept = new();
        SettingsWindow window = new(kept, Pages.Editor);
        window.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        try
        {
            kept.Change(Declared.WordWrap, true);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Assert.True(((CheckBox)window.Body.RowOf(Declared.WordWrap)!.Editor).IsChecked);
            Rig.Shot(window, "settings-followed");

            window.Close();
            kept.Change(Declared.WordWrap, false);
            Assert.True(((CheckBox)window.Body.RowOf(Declared.WordWrap)!.Editor).IsChecked);
        }
        finally
        {
            File.Delete(DataFolder.Of("settings.json"));
        }
    });

    /// <summary>Settings as the window opens it, over the window's own settings.</summary>
    private static async Task<SettingsWindow> OpenSettings(Rig rig, string page)
    {
        rig.Window.ShowSettings(page);
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "Settings to open");
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        return (SettingsWindow)rig.Window.OwnedWindows[0];
    }

    private static List<DiffTab> Tabs(Rig rig) =>
        [.. rig.Window.GetVisualDescendants().OfType<ListBoxItem>().Select(item => item.DataContext).OfType<DiffTab>()];

    private static ListBox List(Rig rig) => rig.Find<HistoryView>()!.GetVisualDescendants().OfType<ListBox>().Single(list => list.IsEffectivelyVisible);

    private static List<FileVersion> Versions(Rig rig) => rig.Find<HistoryView>()!.GetVisualDescendants().OfType<ListBox>()
        .Where(list => list.IsEffectivelyVisible).SelectMany(list => list.Items.OfType<FileVersion>()).ToList();

    private static bool Says(Rig rig, string words) => rig.Find<HistoryView>()!.GetVisualDescendants().OfType<TextBlock>()
        .Any(block => block.IsEffectivelyVisible && block.Text == words);

    private static IEnumerable<Button> Buttons(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<Button>()
        .Where(button => button.IsEffectivelyVisible && Equals(button.Content, words));

    private static Button Stripe(Rig rig, string icon) => rig.Find<Stripe>()!.GetVisualDescendants().OfType<Button>()
        .Single(button => button.GetVisualDescendants().OfType<PathIcon>().Any(each => each.Data == Icons.Get(icon)));
}
