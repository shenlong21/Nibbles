using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Explorer;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.Welcome;
using Nibbles.App.Windows;
using Nibbles.Core.State;
using Nibbles.Editor;
using Nibbles.Ui;
using Passenger.Text;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The General and Explorer settings that act on the window itself: asking before it closes, opening a file on one
/// click, and the Explorer's way into Settings. (Which folder a start opens is the unit test <c>StartFolderTests</c>.)</summary>
public sealed class GeneralSettingsTests
{
    [Fact]
    public Task Closing_asks_while_confirm_is_on_and_not_when_off() => Headless.Run(async () =>
    {
        using Folder folder = new();
        Settings settings = new() { ConfirmBeforeClosing = true };
        MainWindow window = folder.Show(settings);

        // On: the window stays and asks; Cancel keeps it.
        window.Close();
        Avalonia.Controls.Window asked = await Dialog(window);
        Assert.True(window.IsVisible);
        Assert.Contains(asked.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == SettingsWords.Closing.Question);
        Rig.Shot(asked, "close-asked");
        Click(asked, Named(asked, "Cancel"));
        await Headless.Until(() => window.OwnedWindows.Count == 0, "the question to go");
        Assert.True(window.IsVisible);

        // The question's button closes it, and "Don't ask again" turns the setting off.
        window.Close();
        asked = await Dialog(window);
        asked.GetVisualDescendants().OfType<CheckBox>().Single().IsChecked = true;
        Click(asked, Named(asked, SettingsWords.Closing.Button));
        await Headless.Until(() => !window.IsVisible, "the window to close");
        Assert.False(settings.ConfirmBeforeClosing);

        // Off: it closes at once, asking nothing.
        MainWindow again = folder.Show(new Settings { ConfirmBeforeClosing = false });
        again.Close();
        Assert.False(again.IsVisible);
        Assert.Empty(again.OwnedWindows);
    });

    [Fact]
    public Task One_click_opens_a_file_only_while_it_is_on() => Headless.Run(async () =>
    {
        using Folder folder = new();
        File.WriteAllText(folder.PathOf("a.txt"), "a\n");
        File.WriteAllText(folder.PathOf("b.txt"), "b\n");
        Settings settings = new() { OpenOnOneClick = true };
        MainWindow window = folder.Show(settings);
        await Headless.Until(() => Row(window, "a.txt") is { Bounds.Height: > 0 }, "the files in the tree");

        // On: a click opens the file.
        await Click(window, Row(window, "a.txt")!);
        await Headless.Until(() => IsOpen(window, folder.PathOf("a.txt")), "a click to open a.txt");

        // Off: a click only chooses the row ...
        settings.OpenOnOneClick = false;
        await Click(window, Row(window, "b.txt")!);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.False(IsOpen(window, folder.PathOf("b.txt")));
        Assert.Equal(folder.PathOf("b.txt"), (Tree(window).SelectedItem as ExplorerNode)?.Path);

        // ... Enter opens it ...
        Row(window, "b.txt")!.Focus();
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await Headless.Until(() => IsOpen(window, folder.PathOf("b.txt")), "Enter to open b.txt");
    });

    [Fact]
    public Task With_one_click_off_a_double_click_opens_the_file() => Headless.Run(async () =>
    {
        using Folder folder = new();
        File.WriteAllText(folder.PathOf("a.txt"), "a\n");
        MainWindow window = folder.Show(new Settings { OpenOnOneClick = false });
        await Headless.Until(() => Row(window, "a.txt") is { Bounds.Height: > 0 }, "the file in the tree");

        Point at = Center(window, Row(window, "a.txt")!);
        PointerPressedEventArgs? pressed = null;
        Tree(window).AddHandler(InputElement.PointerPressedEvent, (_, e) => pressed = e, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        // The first click chose the row and opened nothing.
        Assert.Equal(folder.PathOf("a.txt"), (Tree(window).SelectedItem as ExplorerNode)?.Path);
        Assert.False(IsOpen(window, folder.PathOf("a.txt")));

        // A pair of its own, with nothing waited for between its clicks: on a slow machine the wait above is longer than a double
        // click may take, and a click after it is a first one again.
        Rig.Press(window, at, times: 2);
        await Headless.UntilOrSay(() => IsOpen(window, folder.PathOf("a.txt")), () => $"the file to open; last press click count {pressed!.ClickCount}");
    });

    [Fact]
    public Task Explorer_options_open_settings_at_Explorer() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        await Tool.Open(rig, "explorer");
        Rig.Shot(rig.Window, "explorer-options");
        Assert.Contains(SettingsWords.Links.Explorer, Tool.Names(rig));

        await rig.Click(Tool.Item(rig, SettingsWords.Links.Explorer)!);
        await Headless.Until(() => rig.Window.OwnedWindows.OfType<SettingsWindow>().Any(), "Settings to open");
        SettingsWindow window = rig.Window.OwnedWindows.OfType<SettingsWindow>().Single();
        await Headless.Until(() => window.Body.Page == Pages.Explorer, "the Explorer page");
        OptionRow row = window.Body.RowOf(Declared.OpenOnOneClick)!;
        await Headless.Until(() => row.Editor.IsFocused, "the first Explorer row to take focus");
        window.Close();
    });

    [Fact]
    public Task Closing_stays_asked_after_the_unsaved_question_is_cancelled() => Headless.Run(async () =>
    {
        using Folder folder = new();
        File.WriteAllText(folder.PathOf("a.txt"), "a\n");
        MainWindow window = folder.Show(new Settings { ConfirmBeforeClosing = true });
        window.OpenFile(folder.PathOf("a.txt"));
        await Headless.Until(() => IsOpen(window, folder.PathOf("a.txt")), "a.txt to open");
        // A file that cannot be written: the edit stays unsaved. Windows will not replace a read-only file; elsewhere a save
        // replaces the file through its folder (a read-only file in a writable folder is replaced), so the folder is closed.
        string place = folder.PathOf(string.Empty);
        if (OperatingSystem.IsWindows())
        {
            File.SetAttributes(folder.PathOf("a.txt"), FileAttributes.ReadOnly);
        }
        else
        {
            File.SetUnixFileMode(place, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        }
        try
        {
            ((IExplorerHost)window).OpenTabs.OfType<EditorTab>().Single().Editor.ApplyEdits([new TextEdit(0, 0, "x")]);

            window.Close();
            Avalonia.Controls.Window asked = await Dialog(window);
            Click(asked, Named(asked, SettingsWords.Closing.Button));
            await Headless.Until(() => window.OwnedWindows.Count == 1 && window.OwnedWindows[0] != asked, "the unsaved question");
            Avalonia.Controls.Window unsaved = await Dialog(window);
            Assert.Contains(unsaved.GetVisualDescendants().OfType<TextBlock>(), text => text.Text?.Contains("could not be saved") == true);
            Click(unsaved, Named(unsaved, "Cancel"));
            await Headless.Until(() => window.OwnedWindows.Count == 0, "the question to go");
            Assert.True(window.IsVisible);

            // The next close asks the first question again.
            window.Close();
            asked = await Dialog(window);
            Assert.Contains(asked.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == SettingsWords.Closing.Question);
            Click(asked, Named(asked, "Cancel"));
            await Headless.Until(() => window.OwnedWindows.Count == 0, "the question to go");
        }
        finally
        {
            if (OperatingSystem.IsWindows())
            {
                File.SetAttributes(folder.PathOf("a.txt"), FileAttributes.Normal);
            }
            else
            {
                File.SetUnixFileMode(place, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }

        // The file can be written again: the window is closed here, its edit saved, rather than left with a question open
        // as the test ends (on Linux the headless session then crashed the test host).
        window.Close();
        Avalonia.Controls.Window last = await Dialog(window);
        Click(last, Named(last, SettingsWords.Closing.Button));
        await Headless.Until(() => !window.IsVisible, "the window to close");
        Assert.Equal("xa\n", File.ReadAllText(folder.PathOf("a.txt")));
    });

    [Fact]
    public Task A_start_that_does_not_reopen_shows_the_welcome_page_over_the_saved_tabs() => Headless.Run(async () =>
    {
        using Folder folder = new();
        File.WriteAllText(folder.PathOf("a.txt"), "a\n");
        // A window keeps its session as it closes, so each start is given a session of its own.
        Session Saved()
        {
            Session saved = new() { LastFolder = folder.PathOf(string.Empty) };
            saved.Remember(folder.PathOf(string.Empty), new FolderState([new OpenTab(folder.PathOf("a.txt"), 0)], folder.PathOf("a.txt")));
            return saved;
        }
        // Off: no folder opens, the last one's tabs are not brought back, and the Welcome page is in front.
        Settings off = new() { ReopenLastFolder = false };
        MainWindow window = folder.Adopt(new WindowsController(Application.Current!, off, Saved()).Start(null, Path.GetTempPath()));
        window.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.Null(((IAppWindow)window).OwnFolder);
        Assert.Empty(((IExplorerHost)window).OpenTabs.OfType<EditorTab>());
        Assert.True(window.GetVisualDescendants().OfType<WelcomePage>().Single().IsVisible);
        window.Close();

        // On: the last folder opens with its tabs, and there is no Welcome page.
        Settings on = new() { ReopenLastFolder = true };
        MainWindow again = folder.Adopt(new WindowsController(Application.Current!, on, Saved()).Start(null, Path.GetTempPath()));
        again.Show();
        await Headless.Until(() => IsOpen(again, folder.PathOf("a.txt")), "the saved tab to come back");
        Assert.False(again.GetVisualDescendants().OfType<WelcomePage>().Single().IsVisible);
    });

    private static async Task<Avalonia.Controls.Window> Dialog(MainWindow window)
    {
        await Headless.Until(() => window.OwnedWindows.Count == 1, "a dialog");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return window.OwnedWindows[0];
    }

    private static Button Named(Avalonia.Controls.Window window, string words) =>
        window.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, words));

    private static void Click(Avalonia.Controls.Window window, Control control)
    {
        Point at = Center(window, control);
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
    }

    private static async Task Click(MainWindow window, Control control)
    {
        Click((Avalonia.Controls.Window)window, control);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
    }

    private static Point Center(Avalonia.Controls.Window window, Control control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    private static TreeView Tree(MainWindow window) => window.GetVisualDescendants().OfType<ExplorerView>().First().Tree;

    private static TreeViewItem? Row(MainWindow window, string name) => Tree(window).GetVisualDescendants().OfType<TreeViewItem>()
        .FirstOrDefault(row => row.DataContext is ExplorerNode node && node.Name == name && row.IsEffectivelyVisible);

    private static bool IsOpen(MainWindow window, string path) => ((IExplorerHost)window).OpenTabs.OfType<EditorTab>()
        .Any(tab => string.Equals(tab.Path, path, StringComparison.OrdinalIgnoreCase));

    /// <summary>A folder made for a window, and the windows opened on it.</summary>
    private sealed class Folder : IDisposable
    {
        private readonly string path = Directory.CreateTempSubdirectory("nibbles-general-").FullName;
        private readonly List<MainWindow> windows = [];

        public string PathOf(string name) => Path.Combine(path, name);

        public MainWindow Adopt(MainWindow window)
        {
            windows.Add(window);
            return window;
        }

        public MainWindow Show(Settings settings)
        {
            MainWindow window = new WindowsController(Application.Current!, settings, new Session()).Make(path);
            window.Width = 1100;
            window.Height = 800;
            window.Show();
            windows.Add(window);
            return window;
        }

        public void Dispose()
        {
            foreach (MainWindow window in windows.Where(window => window.IsVisible))
            {
                window.Close();
            }
            try
            {
                Directory.Delete(path, true);
            }
            catch (IOException)
            {
                // Left for the system's clean-up.
            }
        }
    }
}
