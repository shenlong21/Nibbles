using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Explorer;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.Editor;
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

        // The headless input does not make the double-tap gesture of two clicks, so it is raised as the platform raises it.
        Row(window, "a.txt")!.RaiseEvent(new TappedEventArgs(InputElement.DoubleTappedEvent, pressed!));
        await Headless.Until(() => IsOpen(window, folder.PathOf("a.txt")), "a double click to open a.txt");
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
        Assert.NotNull(window.Body.RowOf(Declared.OpenOnOneClick));
        window.Close();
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

        public MainWindow Show(Settings settings)
        {
            Themes.Load();
            settings.ApplyTheme(Application.Current!);
            MainWindow window = new(settings, path) { Width = 1100, Height = 800 };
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
