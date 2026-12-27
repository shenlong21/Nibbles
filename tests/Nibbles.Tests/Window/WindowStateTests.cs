using Avalonia.Controls;
using Nibbles.App.Connections;
using Nibbles.App.Docking;
using Nibbles.App.Windows;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>What the owner of the windows keeps for them.</summary>
public sealed class WindowStateTests
{
    [Fact]
    public Task A_window_that_has_closed_writes_nothing() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string folder = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        rig.Window.Close();
        string before = File.ReadAllText(WindowsController.SessionFile);
        Assert.NotEmpty(rig.Owner.Session.For(folder)!.Tabs);

        // As a late answer (from Git, a timer) would.
        rig.Owner.Remember(rig.Window, new FolderState([], null), new WindowLayout(Width: 123));

        Assert.NotEmpty(rig.Owner.Session.For(folder)!.Tabs);
        Assert.Equal(before, File.ReadAllText(WindowsController.SessionFile));
    });

    [Fact]
    public Task A_minimized_window_keeps_the_layout_it_had() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        rig.Window.WindowState = WindowState.Maximized;
        File.WriteAllText(rig.PathOf("b.txt"), "b");
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        Assert.True(rig.Owner.Session.Layout.Maximized);

        rig.Window.WindowState = WindowState.Minimized;
        File.WriteAllText(rig.PathOf("c.txt"), "c");
        rig.Window.OpenFile(rig.PathOf("c.txt"));
        await Headless.Pass(TimeSpan.FromMilliseconds(50));

        Assert.True(rig.Owner.Session.Layout.Maximized);
        // What the folder has open is kept all the same.
        Assert.Contains(rig.Owner.Session.For(Path.GetDirectoryName(rig.PathOf("c.txt"))!)!.Tabs, tab => Paths.Same(tab.Path, rig.PathOf("c.txt")));
    });

    [Fact]
    public Task The_folder_of_the_window_in_front_is_the_last_one() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");

        Assert.Equal(Path.GetDirectoryName(rig.PathOf("a.txt")), rig.Owner.Session.LastFolder);
    });

    [Fact]
    public Task A_connection_saved_in_the_one_store_shows_in_the_Connections_view() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string folder = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        // The view, shown or not.
        ConnectionsPanel panel = (ConnectionsPanel)rig.Window.Tools.All.Single(tool => tool.Id == ToolWindowIds.Connections).View!;

        rig.Owner.Connections.Save(folder, new Connection(Guid.NewGuid(), "one-store-web", "example.test", 22, "user"));

        await Headless.Until(() => Listed(panel).Contains("one-store-web"), "the view to list what the store wrote");
    });

    private static IEnumerable<string> Listed(ConnectionsPanel panel) => panel.Children.OfType<Panel>()
        .SelectMany(part => part.Children.OfType<ListBox>())
        .SelectMany(list => list.Items.OfType<ListBoxItem>())
        .Select(item => ((Connection)item.Tag!).Name);
}
