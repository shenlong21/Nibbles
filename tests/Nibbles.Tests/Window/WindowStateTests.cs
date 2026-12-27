using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Connections;
using Nibbles.App.Docking;
using Nibbles.App.Explorer;
using Nibbles.App.PasteHistory;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.SourceControl;
using Nibbles.App.Windows;
using Nibbles.Core.Features;
using Nibbles.Core.Files;
using Nibbles.Core.Preferences;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Nibbles.Core.Theming;
using Xunit;
using static Nibbles.Tests.Window.Windows;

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

    /// <summary>The first case of the fault: tabs, bookmarks and recent files of one folder, saved while another window
    /// with another folder goes on saving.</summary>
    [Fact]
    public Task A_folders_tabs_survive_another_window_saving_its_own() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string x = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        string y = Folder("y.txt", "z.txt");
        MainWindow other = rig.Another(y);
        rig.Owner.Open(x);
        foreach (string name in new[] { "b.txt", "c.txt" })
        {
            File.WriteAllText(rig.PathOf(name), name);
            rig.Window.OpenFile(rig.PathOf(name));
        }
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await Palette(rig.Window, "Toggle Bookmark");
        rig.Window.Close();

        other.OpenFile(Path.Combine(y, "y.txt"));
        other.OpenFile(Path.Combine(y, "z.txt"));
        await Palette(other, "Reset Zoom");
        other.Close();

        // As the next start reads them.
        Session kept = Session.Load(WindowsController.SessionFile);
        FolderState? state = kept.For(x);
        Assert.True(state is not null, "The first window's folder has no tabs at all: the other window wrote over them.");
        Assert.Equal(["a.txt", "b.txt", "c.txt"], state.Tabs.Select(tab => Path.GetFileName(tab.Path)));
        Assert.NotEmpty(state.Bookmarks!);
        Assert.Contains(state.Recent!, path => path.EndsWith("b.txt", StringComparison.Ordinal));
        Assert.Equal(["y.txt", "z.txt"], kept.For(y)!.Tabs.Select(tab => Path.GetFileName(tab.Path)));
        // The recent folders and the commands last run are one list for all windows.
        Assert.Equal(["Reset Zoom", "Toggle Bookmark"], kept.Commands.Take(2));
        Assert.Contains(x, kept.Recent);
        Assert.Contains(y, kept.Recent);
        Delete(y);
    });

    /// <summary>The second case: a second window on the same folder, never touched, would write its own empty tabs over
    /// those of the first as it closes. There is none: the folder is open once.</summary>
    [Fact]
    public Task The_same_folder_is_not_opened_twice_so_nothing_of_it_is_lost() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string x = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        Run(rig.Window, "New Window");
        MainWindow second = Front(rig);
        OpenFolder(second, x);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        foreach (string name in new[] { "a.txt", "b.txt", "c.txt" })
        {
            File.WriteAllText(rig.PathOf(name), name);
            rig.Window.OpenFile(rig.PathOf(name));
        }
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Window.Close();
        second.Close();

        Assert.Equal(["a.txt", "b.txt", "c.txt"], Session.Load(WindowsController.SessionFile).For(x)!.Tabs.Select(tab => Path.GetFileName(tab.Path)));
    });

    /// <summary>The third case: an untitled file with text, another window's New Untitled File, and both closing.</summary>
    [Fact]
    public Task An_untitled_file_survives_another_windows_new_one_and_both_closing() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string x = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        Run(rig.Window, "New Untitled File");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Tabs(rig.Window).Single().Editor.Focus();
        await Type(rig.Window, "MY NOTES");
        // As it stands a moment after typing: the text is in the file, where another window could empty it.
        (_, string notes) = Assert.Single(Scratch.Existing(x));
        await Headless.Until(() => File.ReadAllText(notes) == "MY NOTES", "the notes to be saved");

        Run(rig.Window, "New Window");
        MainWindow second = Front(rig);
        Run(second, "New Untitled File");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        second.Close();
        rig.Window.Close();

        (_, string path) = Assert.Single(Scratch.Existing(x));
        Assert.Equal("MY NOTES", File.ReadAllText(path));
        Scratch.Delete(path);
    });

    [Fact]
    public Task The_last_folder_is_the_one_last_in_front_and_holds_while_all_close() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string x = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        string y = Folder("y.txt");
        string z = Folder("z.txt");
        MainWindow second = rig.Another(y);
        rig.Another(z);
        rig.Owner.Open(y);
        Assert.Equal(y, rig.Owner.Session.LastFolder);
        rig.Owner.Open(x);
        Assert.Equal(x, rig.Owner.Session.LastFolder);

        Assert.True(await rig.Owner.CloseAllAsync());

        Assert.Empty(rig.Owner.Windows);
        Assert.False(second.IsVisible);
        Assert.Equal(x, Session.Load(WindowsController.SessionFile).LastFolder);
        Delete(y, z);
    });

    [Fact]
    public Task The_last_folder_holds_while_a_log_off_closes_the_windows() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string x = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        string y = Folder("y.txt");
        MainWindow second = rig.Another(y);
        rig.Owner.Open(x);
        // A window keeps nothing before it is loaded.
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        EndSystem(rig.Window);
        // As the system brings the next one forward.
        rig.Owner.Open(y);
        EndSystem(second);

        Assert.Empty(rig.Owner.Windows);
        Assert.Equal(x, Session.Load(WindowsController.SessionFile).LastFolder);
        Delete(y);
    });

    [Fact]
    public Task Untitled_text_stays_where_another_file_could_not_be_saved_and_is_let_go() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string folder = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        Run(rig.Window, "New Untitled File");
        await Type(rig.Window, "MY NOTES");
        await Headless.Until(() => Scratch.Existing(folder).Any(kept => File.ReadAllText(kept.Path) == "MY NOTES"), "the notes to be saved");
        rig.Window.OpenFile(rig.PathOf("a.txt"));
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        await Type(rig.Window, "x");
        // A folder in the file's place: it cannot be saved there, on any system.
        File.Delete(rig.PathOf("a.txt"));
        Directory.CreateDirectory(rig.PathOf("a.txt"));

        rig.Window.Close();
        await Answer(rig.Window, "Close anyway");

        await Headless.Until(() => rig.Owner.Windows.Count == 0, "the window to close");
        Assert.Contains(Scratch.Existing(folder), kept => File.ReadAllText(kept.Path) == "MY NOTES");
    });

    [Fact]
    public Task A_setting_changed_in_one_window_shows_in_the_other() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = await Rig.Open("a.sh", "echo one\n");
        string other = Folder("b.sh", "c.sh");
        File.WriteAllText(Path.Combine(other, "c.sh"), "echo two\n");
        MainWindow second = rig.Another(other);
        second.OpenFile(Path.Combine(other, "b.sh"));
        Settings settings = rig.Owner.Settings;
        try
        {
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            MainWindow[] both = [rig.Window, second];

            settings.Change(Declared.FontSize, 19d);
            Assert.All(both, window => Assert.Equal(19d, Tabs(window).Single().Editor.FontSize));

            Assert.All(both, window => Assert.True(Arguments(window).IsVisible));
            settings.Change((ToggleSetting<Settings>)FeatureSwitches.Of(AppFeatures.ScriptArguments), false);
            Assert.All(both, window => Assert.False(Arguments(window).IsVisible));

            ((IExplorerHost)rig.Window).CompareFiles(rig.PathOf("a.sh"), Path.Combine(other, "c.sh"));
            ((IExplorerHost)second).CompareFiles(rig.PathOf("a.sh"), Path.Combine(other, "c.sh"));
            await Headless.Until(() => both.All(window => Diffs(window).Count == 1), "both comparisons");
            settings.Change(Declared.DiffSideBySide, false);
            Assert.All(both, window => Assert.False(Diffs(window).Single().SideBySide));

            // Settings open in one shows what the other changes.
            rig.Window.ShowSettings(Pages.VersionControl);
            SettingsWindow open = (SettingsWindow)await Dialog(rig.Window);
            settings.Change(Declared.DiffSideBySide, true);
            Assert.True(((CheckBox)open.Body.RowOf(Declared.DiffSideBySide)!.Editor).IsChecked);
            open.Close();

            // A theme's sizes are taken up in the window in front alone; its colours by all, put in place once.
            settings.Change(Declared.Appearance, "Dark");
            rig.Owner.Open(rig.PathOf("a.sh"));
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            ThemePalette sized = Themes.Palettes.First(palette => palette.Layout.Left is { } left && left != second.Tools.SideWidth);
            double kept = second.Tools.SideWidth;
            int raised = 0;
            void Count() => raised++;
            Themes.Changed += Count;
            rig.Window.ChooseTheme(sized.Name);
            Themes.Changed -= Count;
            Assert.Equal(1, raised);
            Assert.Equal(sized.Name, Themes.Current.Name);
            Assert.Equal(sized.Layout.Left, rig.Window.Tools.SideWidth);
            Assert.Equal(kept, second.Tools.SideWidth);
        }
        finally
        {
            File.Delete(DataFolder.Of("settings.json"));
            AppFeatures.ScriptArguments.Turn(true);
        }
        Delete(other);
    });

    private static Button Arguments(MainWindow window) => window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "ArgumentsButton");

    private static List<DiffTab> Diffs(MainWindow window) =>
        [.. window.GetVisualDescendants().OfType<ListBoxItem>().Select(item => item.DataContext).OfType<DiffTab>()];

    [Fact]
    public Task Two_windows_each_add_a_connection_and_both_stay() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string x = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        string y = Folder("y.txt");
        MainWindow second = rig.Another(y);

        await rig.Window.ConnectionWork.KeepRunsUnasked(new Connection(Guid.NewGuid(), "from-first", "example.test", 22, "user"));
        await second.ConnectionWork.KeepRunsUnasked(new Connection(Guid.NewGuid(), "from-second", "example.test", 22, "user"));

        ConnectionStore onDisk = new(DataFolder.Of("connections.json"));
        Assert.Equal(["from-first"], onDisk.For(x).Select(saved => saved.Name));
        Assert.Equal(["from-second"], onDisk.For(y).Select(saved => saved.Name));
        Delete(y);
    });

    [Fact]
    public Task A_copied_password_is_offered_by_no_window_and_goes_with_its_own() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string y = Folder("y.txt");
        MainWindow second = rig.Another(y);
        rig.Window.ConnectionWork.PutPrivately = _ => null;
        rig.Window.ConnectionWork.Hold("a-test-secret");

        Assert.Equal(["a-test-secret"], ((IPasteHistoryHost)second).SecretsCopied);
        // One copied in the other window too: whichever is on the clipboard, neither is offered.
        second.ConnectionWork.PutPrivately = _ => null;
        second.ConnectionWork.Hold("another-test-secret");
        Assert.Equal(["a-test-secret", "another-test-secret"], ((IPasteHistoryHost)rig.Window).SecretsCopied.Order());

        second.Close();
        Assert.Equal("a-test-secret", rig.Window.ConnectionWork.SecretOnClipboard);
        rig.Window.Close();
        Assert.Null(rig.Window.ConnectionWork.SecretOnClipboard);
        Delete(y);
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
