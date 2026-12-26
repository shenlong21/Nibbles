using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.Explorer;
using Nibbles.App.ServerFiles;
using Nibbles.App.SourceControl;
using Nibbles.Core.Remote;
using Nibbles.Core.Transfers;
using Nibbles.Core.Theming;
using Nibbles.Editor;
using Nibbles.Terminal;
using Nibbles.Testing;
using Nibbles.Ui;
using Passenger.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The pictures and the film the README and the site show, taken of the running window, headless, from the made-up demo folder
/// (<see cref="Demo"/>). Each is skipped, saying why, unless <c>NIBBLES_PICTURES</c> names the folder they go to
/// (<c>./scripts/pictures.ps1</c>); each passes <see cref="Private.Check"/> before it is taken, and asserts the state it
/// shows. They tell one story: web01 is low on disk; find it, open its file, fix it, run the check, commit.</summary>
[Trait("Category", "Pictures")]
public sealed class ReadmePictures
{
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;
    private const string Done = "Done:";
    private const string Low = "Low on space: web01.example.test /var/log has 10.5% free";
    private const int Wide = 1280;
    private const int ChangesWide = 1040, ChangesHigh = 640;

    private static string Picture(string name) => Path.Combine(PicturesFactAttribute.Folder!, name);

    /// <summary>The app's own variant before a picture's look took it, given back after.</summary>
    private static ThemeVariant? before;

    /// <summary>What every picture leaves: the demo's copy taken away and the app's variant as it was.</summary>
    private static void Tidy()
    {
        Demo.Clear();
        if (before is not null)
        {
            Application.Current!.RequestedThemeVariant = before;
            before = null;
        }
    }

    /// <summary>The look every picture has: a built-in theme, in its dark or light variant.</summary>
    private static async Task Look(Rig rig, string theme, ThemeVariant variant)
    {
        before ??= Application.Current!.RequestedThemeVariant ?? ThemeVariant.Default;
        rig.Window.ChooseTheme(theme);
        Application.Current!.RequestedThemeVariant = variant;
        rig.Window.RequestedThemeVariant = variant;
        await Headless.Pass(TimeSpan.FromMilliseconds(400));
    }

    private static async Task OpenDemoFile(Rig rig, string path, string? name = null)
    {
        name ??= path;
        rig.Window.OpenFile(rig.PathOf(path));
        await Headless.Until(() => rig.Find<CodeEditor>() is { Bounds.Height: > 0 } && rig.Window.FrontTab is EditorTab tab && tab.Name == name, $"{name} to show");
        rig.Editor.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    private static bool Printed(Rig rig, string text) =>
        rig.Find<TerminalView>() is { Session: not null } terminal && terminal.Session.Screen.ScreenText().Contains(text, StringComparison.Ordinal);

    /// <summary>The script run with F5, and the wait for the last line it prints.</summary>
    private static async Task RunToTheEnd(Rig rig)
    {
        await rig.Press(PhysicalKey.F5);
        await Headless.Until(() => Printed(rig, Done), "the script's last line in the terminal", 90);
        await Headless.Pass(TimeSpan.FromMilliseconds(500));
    }

    /// <summary>How far the terminal's top is dragged up, so that the whole of the script's output fits in it.</summary>
    private const double TerminalLift = 130;

    private static async Task Raise(Rig rig, double by)
    {
        if (by <= 0)
        {
            return;
        }
        Control splitter = rig.Window.FindControl<Control>("BottomSplitter")!;
        await Headless.Until(() => splitter.IsEffectivelyVisible && splitter.Bounds.Height > 0, "the bottom panel");
        Point from = rig.Of(splitter).Center;
        await rig.Drag(from, new Point(from.X, from.Y - by));
        await Headless.Pass(TimeSpan.FromMilliseconds(500));
    }

    /// <summary>The window at work: the report script open with the Explorer beside it and its run in the terminal below.</summary>
    /// <param name="folder">The demo's folder.</param>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="lift">How far the terminal is dragged up.</param>
    /// <param name="above">The lines shown above the caret's.</param>
    private static async Task<Rig> AtWork(string folder, double width, double height, double lift = TerminalLift, int above = 6)
    {
        Rig rig = Rig.On(folder, width, height);
        try
        {
            await Look(rig, "Passenger", ThemeVariant.Dark);
            await OpenDemoFile(rig, "Get-DiskReport.ps1");
            await rig.Press(PhysicalKey.E, CtrlShift);
            // The caret at the loop that works out each disk, so that the editor shows the script's code and not its opening comment.
            await RunToTheEnd(rig);
            await Raise(rig, lift);
            int loop = rig.Text.IndexOf("$free = Get-FreePercent", StringComparison.Ordinal);
            rig.CaretTo(0);
            rig.CaretTo(loop);
            // The keys back in the editor, so that the splitter that was dragged does not stay lit.
            rig.Editor.Focus();
            rig.Editor.ScrollTo(new Vector(0, rig.Editor.LineHeight * (rig.Editor.CaretPosition.Line - above)));
            // The pointer away from the splitter it dragged, which would stay lit.
            await rig.PointAt(new Point(width / 2, 0));
            await Headless.Pass(TimeSpan.FromMilliseconds(300));
            return rig;
        }
        catch
        {
            rig.Dispose();
            throw;
        }
    }

    private static ListBoxItem? Row(Control panel, string name) => panel.GetVisualDescendants().OfType<ListBoxItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible && item.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == name));

    /// <summary>A row of a server's page chosen, with the keys on it.</summary>
    private static async Task Choose(ServerPage page, string name)
    {
        ListBox list = page.View.GetVisualDescendants().OfType<ListBox>().First();
        await Headless.Until(() => list.Items.OfType<ListBoxItem>().Any(item => (item.Tag as RemoteEntry)?.Name == name), $"the row {name}");
        list.SelectedItem = list.Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == name);
        list.ContainerFromItem(list.SelectedItem!)?.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(30));
    }

    private static async Task PickAndOpen(Rig rig, ServerPage page, string name, ServerFilesController work)
    {
        await Choose(page, name);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => work.Files.Any(tab => tab.Name == name && tab.Editor.Bounds.Height > 0), $"{name} to open");
    }

    // ---- The story's scenes, on the made-up web01 ----

    /// <summary>The page of the made-up web01, its connection saved for the folder and its server in memory.</summary>
    private static async Task<(ServerPage Page, ServerFilesController Work)> Explore(Rig rig, Connection web, string knownHosts)
    {
        ServerFilesController work = rig.Window.ServerWork;
        work.Links = Demo.Server();
        work.Hosts = new KnownHosts([knownHosts], []);
        work.Reveal = _ => Task.FromResult("not-a-real-password");
        work.TrustAnswer = _ => Task.FromResult(true);
        work.ChoiceAnswer = (_, _, _) => Task.FromResult<string?>(null);
        work.Explore(web);
        ServerPage page = work.Pages.Single();
        await Headless.Until(() => page.Entries.Any(), "the page to list the home folder");
        return (page, work);
    }

    private static async Task GoTo(Rig rig, ServerPage page, string folder)
    {
        page.View.GetVisualDescendants().OfType<ListBox>().First().ContainerFromIndex(0)!.Focus();
        await rig.Press(PhysicalKey.L, RawInputModifiers.Control);
        page.View.GetVisualDescendants().OfType<TextBox>().First(box => box.IsEffectivelyVisible).Text = folder;
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == folder && page.Entries.Any(), $"{folder} to be listed");
    }

    /// <summary>A picture at both of its sizes: as drawn, and twice as dense.</summary>
    private static async Task TakeBoth(Rig rig, string name)
    {
        await TakeAt(rig, $"{name}-1x.png", 1);
        await TakeAt(rig, $"{name}-2x.png", 2);
        rig.Window.SetRenderScaling(1);
    }

    private static async Task TakeAt(Rig rig, string file, double scale)
    {
        rig.Window.SetRenderScaling(scale);
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Private.Check(rig);
        rig.ShotTo(Picture(file), scale);
    }

    /// <summary>The side window shown or put away, whichever side the theme keeps it on.</summary>
    private static async Task Side(Rig rig, bool shown)
    {
        if (rig.Window.GetVisualDescendants().OfType<PanelView>().Any(panel => panel.IsEffectivelyVisible) != shown)
        {
            await rig.Press(PhysicalKey.B, RawInputModifiers.Control);
            await Headless.Pass(TimeSpan.FromMilliseconds(400));
        }
    }

    /// <summary>The terminal shown again where a theme's layout put it away, and the keys given back to the editor.</summary>
    private static async Task ShowTerminal(Rig rig)
    {
        if (rig.Find<TerminalView>() is not { IsEffectivelyVisible: true })
        {
            await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
            await Headless.Until(() => rig.Find<TerminalView>() is { IsEffectivelyVisible: true, Bounds.Height: > 0 }, "the terminal to show again");
        }
        rig.Editor.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
    }

    private const int OpeningHigh = 720;

    /// <summary>One picture for every screen: sharp enough for a dense one, and light enough for each word to have its own.</summary>
    private const double OpeningScale = 1.5;

    /// <summary>A step's window: narrow enough to stand beside its words at its own size.</summary>
    private const int StepWide = 920, StepHigh = 560;

    /// <summary>What the fix makes of the line that keeps the logs.</summary>
    private const string Fixed = "14\n    compress";

    /// <summary>A step's picture in the README, twice as dense.</summary>
    private static async Task TakeStep(Rig rig, string name)
    {
        await TakeAt(rig, $"{name}-2x.png", 2);
        rig.Window.SetRenderScaling(1);
    }

    /// <summary>web01's log settings opened from its page, as a person opens them.</summary>
    private static async Task<EditorTab> OpenLogRotate(Rig rig, ServerPage page, ServerFilesController work)
    {
        await PickAndOpen(rig, page, "nginx", work);
        EditorTab tab = work.Files.Single(file => file.Name == "nginx");
        await Headless.Until(() => rig.Window.FrontTab == tab, "the server's file to come to the front");
        rig.Editor.Focus();
        return tab;
    }

    /// <summary>The fix made in one go: the logs kept for 14 days and compressed.</summary>
    private static void Fix(Rig rig, EditorTab tab)
    {
        int kept = rig.Text.IndexOf("52", StringComparison.Ordinal);
        tab.Editor.Document.Rewrite(kept, 2, Fixed);
        rig.CaretTo(kept + Fixed.Length);
    }

    /// <summary>Saved, refused, and the refusal's offer of sudo: the button that takes it.</summary>
    private static async Task<Button> Refused(Rig rig, EditorTab tab)
    {
        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => tab.Problem is not null, "the server's refusal to be said");
        Banner notice = rig.Window.FindControl<Banner>("Notice")!;
        Button? Offer() => notice.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => Equals(button.Content, ServerFilesWords.SaveWithSudo));
        await Headless.Until(() => Offer() is { Bounds.Width: > 0 }, "the offer of sudo");
        return Offer()!;
    }

    private static async Task SaveWithSudo(EditorTab tab, ServerFilesController work, Button offer)
    {
        offer.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Headless.Until(() => !tab.Dirty, "the save with sudo");
        Assert.Contains("rotate 14", ((FakeServer)work.Links).Text(Demo.LogRotateNginx), StringComparison.Ordinal);
    }

    /// <summary>The check's figures for web01's logs after logrotate has run: made up, as all of them are.</summary>
    private static void NewFigures(string folder)
    {
        string inventory = Path.Combine(folder, "servers.json");
        string text = Demo.Replaced(File.ReadAllText(inventory), "\"freeGB\": 2.1 }", "\"freeGB\": 11.8 }");
        File.WriteAllText(inventory, Demo.Replaced(text, "2026-12-01", "2026-12-02"));
    }

    private static readonly string Palettes = Path.Combine(Repo.Root, "src", "Nibbles.App", "Themes", "palettes");

    private static GitPanel? Changes(Rig rig) => rig.Window.GetVisualDescendants().OfType<GitPanel>().FirstOrDefault(panel => panel.IsEffectivelyVisible);

    private static async Task PutTerminalAway(Rig rig)
    {
        if (rig.Find<TerminalView>() is { IsEffectivelyVisible: true } terminal)
        {
            terminal.Focus();
            await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
            await Headless.Until(() => rig.Find<TerminalView>() is not { IsEffectivelyVisible: true }, "the terminal to be put away");
            await Headless.Pass(TimeSpan.FromMilliseconds(300));
        }
    }

    /// <summary>The opening's one window at each of the four things its heading names, in every theme's every variant.</summary>
    [PicturesFact]
    public Task The_headings_words_in_every_theme() => Headless.Run(async () =>
    {
        string hosts = Path.Combine(Path.GetTempPath(), $"nibbles-known-{Guid.NewGuid():N}");
        try
        {
            string folder = await Demo.Repository();
            string nginx = Path.Combine(folder, "web01", "logrotate.d", "nginx");
            File.WriteAllText(nginx, Demo.Replaced(File.ReadAllText(nginx), "rotate 52", "rotate 14\n    compress"));
            Connection web = Demo.Connection();
            using Rig rig = await AtWork(folder, Wide, OpeningHigh, 40);
            ITab script = rig.Window.FrontTab!;
            (ServerPage page, _) = await Explore(rig, web, hosts);
            ITab server = rig.Window.FrontTab!;
            await GoTo(rig, page, "/var/log/nginx");

            foreach (string file in Directory.EnumerateFiles(Palettes, "*.json").Order(StringComparer.Ordinal))
            {
                ThemePalette palette = ThemePalette.Parse(File.ReadAllText(file));
                foreach (ThemeVariant variant in palette.Light is null ? (ThemeVariant[])[ThemeVariant.Dark] : [ThemeVariant.Dark, ThemeVariant.Light])
                {
                    string name = $"opening/{Path.GetFileNameWithoutExtension(file)}-{(variant == ThemeVariant.Dark ? "dark" : "light")}";
                    await Look(rig, palette.Name, variant);
                    rig.Window.ShowTab(script);
                    if (rig.Window.GetVisualDescendants().OfType<ExplorerView>().All(view => !view.IsEffectivelyVisible))
                    {
                        await rig.Press(PhysicalKey.E, CtrlShift);
                    }
                    await ShowTerminal(rig);
                    // Off what the look before was clicked at, where this one may have a tab with a tip.
                    await rig.PointAt(new Point(Wide / 2, 1));
                    await Headless.Pass(TimeSpan.FromMilliseconds(400));
                    await TakeAt(rig, $"{name}-terminal.png", OpeningScale);

                    await PutTerminalAway(rig);
                    await TakeAt(rig, $"{name}-scripts.png", OpeningScale);

                    await ShowTerminal(rig);
                    rig.Window.ShowTab(server);
                    // Off the list, where it would show a row's tip.
                    await rig.PointAt(new Point(Wide / 2, 1));
                    await Headless.Pass(TimeSpan.FromMilliseconds(400));
                    await TakeAt(rig, $"{name}-servers.png", OpeningScale);

                    if (Changes(rig) is null)
                    {
                        await rig.Press(PhysicalKey.G, CtrlShift);
                    }
                    await Headless.Until(() => Changes(rig) is { } listed && Row(listed, "nginx") is not null, "the change to be listed", 30);
                    await rig.Click(Row(Changes(rig)!, "nginx")!);
                    await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<CodeEditor>().Any(editor => editor.IsEffectivelyVisible && editor.Text.Contains("rotate 14", StringComparison.Ordinal)), "the diff");
                    await Headless.Pass(TimeSpan.FromMilliseconds(300));
                    await TakeAt(rig, $"{name}-git.png", OpeningScale);
                }
            }
        }
        finally
        {
            File.Delete(hosts);
            Tidy();
        }
    });

    /// <summary>The site's themes part: Source Control beside a change, in every theme's every variant.</summary>
    [PicturesFact]
    public Task The_changes_in_every_theme() => Headless.Run(async () =>
    {
        try
        {
            string folder = await Demo.Repository();
            string nginx = Path.Combine(folder, "web01", "logrotate.d", "nginx");
            File.WriteAllText(nginx, File.ReadAllText(nginx).Replace("rotate 52", "rotate 14\n    compress", StringComparison.Ordinal));
            NewFigures(folder);
            using Rig rig = Rig.On(folder, ChangesWide, ChangesHigh);
            await rig.Press(PhysicalKey.G, CtrlShift);
            await Headless.Until(() => Changes(rig) is { } listed && Row(listed, "nginx") is not null && Row(listed, "servers.json") is not null, "the changes to be listed", 30);
            foreach (string file in Directory.EnumerateFiles(Palettes, "*.json").Order(StringComparer.Ordinal))
            {
                ThemePalette palette = ThemePalette.Parse(File.ReadAllText(file));
                foreach (ThemeVariant variant in palette.Light is null ? (ThemeVariant[])[ThemeVariant.Dark] : [ThemeVariant.Dark, ThemeVariant.Light])
                {
                    await Look(rig, palette.Name, variant);
                    // A theme's own layout may put another side window in its place.
                    if (Changes(rig) is null)
                    {
                        await rig.Press(PhysicalKey.G, CtrlShift);
                    }
                    await Headless.Until(() => Changes(rig) is { } shown && Row(shown, "nginx") is not null, "the changes to show again", 30);
                    // A layout that keeps the Explorer on the other side leaves the change no room in a window this narrow.
                    rig.Window.Tools.Close(ToolWindowIds.Explorer);
                    GitPanel panel = Changes(rig)!;
                    await rig.Click(Row(panel, "nginx")!);
                    await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<CodeEditor>().Any(editor => editor.IsEffectivelyVisible && editor.Text.Contains("rotate 14", StringComparison.Ordinal)), "the diff");
                    TextBox message = panel.GetVisualDescendants().OfType<TextBox>().Single();
                    if (string.IsNullOrEmpty(message.Text))
                    {
                        message.Focus();
                        await rig.Type("Keep 14 days of web01's nginx logs, compressed");
                    }
                    await Headless.Pass(TimeSpan.FromMilliseconds(300));
                    await TakeBoth(rig, $"themes/{Path.GetFileNameWithoutExtension(file)}-{(variant == ThemeVariant.Dark ? "dark" : "light")}");
                }
            }
        }
        finally
        {
            Tidy();
        }
    });

    [PicturesFact]
    public Task Finding_the_low_disk() => Headless.Run(async () =>
    {
        try
        {
            using Rig rig = await AtWork(await Demo.Lay(), StepWide, StepHigh, above: 7);

            Assert.True(Printed(rig, Low));
            await TakeStep(rig, "find");
        }
        finally
        {
            Tidy();
        }
    });

    [PicturesFact]
    public Task Opening_the_file_on_the_server() => Headless.Run(async () =>
    {
        string hosts = Path.Combine(Path.GetTempPath(), $"nibbles-known-{Guid.NewGuid():N}");
        try
        {
            string folder = await Demo.Lay();
            Connection web = Demo.Connection();
            using Rig rig = Rig.On(folder, StepWide, StepHigh);
            await Look(rig, "Passenger", ThemeVariant.Dark);
            await Side(rig, false);
            (ServerPage page, _) = await Explore(rig, web, hosts);
            await GoTo(rig, page, Demo.LogRotate);
            await Choose(page, "nginx");

            string chosen = Assert.Single(page.ChosenNames);
            Assert.Equal("nginx", chosen);
            await TakeStep(rig, "open");
        }
        finally
        {
            File.Delete(hosts);
            Tidy();
        }
    });

    [PicturesFact]
    public Task Running_the_check_again() => Headless.Run(async () =>
    {
        try
        {
            string folder = await Demo.Lay();
            using Rig rig = await AtWork(folder, StepWide, StepHigh, above: 7);
            Assert.True(Printed(rig, Low));

            NewFigures(folder);
            await rig.Press(PhysicalKey.F5);
            await Headless.Until(() => Printed(rig, "0 low."), "the second run's last line", 90);
            await Headless.Pass(TimeSpan.FromMilliseconds(500));

            Assert.True(Printed(rig, "59.00 ok"));
            await TakeStep(rig, "check");
        }
        finally
        {
            Tidy();
        }
    });

    [PicturesFact]
    public Task Committing_the_change() => Headless.Run(async () =>
    {
        string hosts = Path.Combine(Path.GetTempPath(), $"nibbles-known-{Guid.NewGuid():N}");
        try
        {
            string folder = await Demo.Repository();
            Connection web = Demo.Connection();
            using Rig rig = Rig.On(folder, StepWide, StepHigh);
            await Look(rig, "Passenger", ThemeVariant.Dark);
            await Side(rig, false);
            (ServerPage page, ServerFilesController work) = await Explore(rig, web, hosts);
            await GoTo(rig, page, Demo.LogRotate);
            EditorTab tab = await OpenLogRotate(rig, page, work);
            Fix(rig, tab);
            await SaveWithSudo(tab, work, await Refused(rig, tab));

            // The server's file over the folder's copy of it, through the app's own Download, its question answered Replace.
            string local = Path.Combine(folder, "web01", "logrotate.d");
            work.ClashAnswer = _ => Task.FromResult(new ClashAnswer(ClashChoice.Replace, false));
            work.Download(new ServerDrag(web.Id, [page.Entries.Single(entry => entry.Name == "nginx")]), local);
            await Headless.Until(() => !work.Transferring && File.ReadAllText(Path.Combine(local, "nginx")).Contains("rotate 14", StringComparison.Ordinal), "the download", 30);
            NewFigures(folder);

            await rig.Press(PhysicalKey.G, CtrlShift);
            await Headless.Until(() => rig.Find<PanelView>() is GitPanel found && Row(found, "nginx") is not null && Row(found, "servers.json") is not null, "the changes to be listed", 30);
            GitPanel panel = (GitPanel)rig.Find<PanelView>()!;
            await rig.Click(Row(panel, "nginx")!);
            await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<CodeEditor>().Any(editor => editor.IsEffectivelyVisible && editor.Text.Contains("rotate 14", StringComparison.Ordinal)), "the diff");
            TextBox message = panel.GetVisualDescendants().OfType<TextBox>().Single();
            message.Focus();
            await rig.Type("Keep 14 days of web01's nginx logs, compressed");
            await Headless.Pass(TimeSpan.FromMilliseconds(500));

            Assert.All(new[] { "nginx", "servers.json" }, name =>
                Assert.True(Row(panel, name)!.GetVisualDescendants().OfType<CheckBox>().Single().IsChecked));
            await TakeStep(rig, "commit");
        }
        finally
        {
            File.Delete(hosts);
            Tidy();
        }
    });

    private static readonly TimeSpan FilmLeast = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan FilmMost = TimeSpan.FromSeconds(15);

    /// <summary>The third step, moving: the file opened, fixed a key at a time, refused, and saved with sudo.</summary>
    [PicturesFact]
    public Task The_film() => Headless.Run(async () =>
    {
        string hosts = Path.Combine(Path.GetTempPath(), $"nibbles-known-{Guid.NewGuid():N}");
        try
        {
            string folder = await Demo.Lay();
            Connection web = Demo.Connection();
            using Rig rig = Rig.On(folder, StepWide, StepHigh);
            Film film = Film.Start();
            await Look(rig, "Passenger", ThemeVariant.Dark);
            await Side(rig, false);
            (ServerPage page, ServerFilesController work) = await Explore(rig, web, hosts);
            await GoTo(rig, page, Demo.LogRotate);
            await Choose(page, "nginx");
            await Frame(rig, film, 1.2);

            EditorTab tab = await OpenLogRotate(rig, page, work);
            int kept = rig.Text.IndexOf("52", StringComparison.Ordinal);
            rig.CaretTo(kept + 2);
            await Frame(rig, film, 1.0);

            // 52 made 14, and compress on a line of its own, a key at a time.
            for (int digit = 0; digit < 2; digit++)
            {
                await rig.Press(PhysicalKey.Backspace);
                await Frame(rig, film, 0.2);
            }
            foreach (char key in "14")
            {
                await rig.Type(key.ToString());
                await Frame(rig, film, 0.2);
            }
            await rig.Press(PhysicalKey.Enter);
            await Frame(rig, film, 0.3);
            foreach (char key in "compress")
            {
                await rig.Type(key.ToString());
                await Frame(rig, film, 0.12);
            }
            await Frame(rig, film, 1.0);
            Assert.Contains("rotate " + Fixed, rig.Text.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);

            Button offer = await Refused(rig, tab);
            await Frame(rig, film, 2.5);
            await rig.PointAt(rig.Of(offer).Center);
            await Frame(rig, film, 0.6);
            await SaveWithSudo(tab, work, offer);
            await rig.PointAt(rig.MiddleOfText);
            await Headless.Until(() => Shows(rig, ServerFilesWords.SavedWithSudoChip), "the chip that says it was saved with sudo");
            await Frame(rig, film, 3.0);
            film.Finish();

            Assert.InRange(film.Length, FilmLeast, FilmMost);
        }
        finally
        {
            File.Delete(hosts);
            Tidy();
        }
    });

    private static bool Shows(Rig rig, string words) =>
        rig.Window.GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && text.Text == words);

    /// <summary>One frame of the film, twice as dense, after the check that it shows nothing private.</summary>
    private static async Task Frame(Rig rig, Film film, double seconds)
    {
        rig.Window.SetRenderScaling(2);
        await Headless.Pass(TimeSpan.FromMilliseconds(80));
        Private.Check(rig);
        film.Frame(rig, TimeSpan.FromSeconds(seconds), 2);
    }

    // ---- The picture a shared link shows ----

    private const int SheetWide = 1280, SheetHigh = 640, SheetMargin = 60, WordsWide = 420;

    /// <summary>The site's own heading, held to it by <see cref="ReadmeRulesTests"/>.</summary>
    private const string Headline = "Scripts, terminal, Git, and SSH servers. One native window.";

    /// <summary>The name and the heading beside a whole window that runs off the edge: read at the size a link's card has.</summary>
    [PicturesFact]
    public Task The_social_picture() => Headless.Run(async () =>
    {
        string shot = Path.Combine(Repo.Root, "artifacts", "pictures", "social-window.png");
        try
        {
            using Rig rig = await AtWork(await Demo.Repository(), Wide, OpeningHigh, 40);
            Assert.True(Printed(rig, Low));
            Private.Check(rig);
            rig.ShotTo(shot, 2);

            IBrush Brush(string key) => rig.Window.TryFindResource(key, rig.Window.ActualThemeVariant, out object? found)
                ? (IBrush)found! : throw new InvalidOperationException($"The theme has no {key}.");
            Typeface Inter(FontWeight weight) => new(new FontFamily("fonts:Inter#Inter"), weight: weight);
            FormattedText Written(string text, FontWeight weight, double size, string brush) =>
                new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Inter(weight), size, Brush(brush)) { MaxTextWidth = WordsWide };

            using RenderTargetBitmap sheet = new(new PixelSize(SheetWide, SheetHigh));
            using (DrawingContext context = sheet.CreateDrawingContext())
            {
                Rect all = new(0, 0, SheetWide, SheetHigh);
                context.FillRectangle(Brush(BrushKeys.Editor), all);
                using (context.PushOpacity(0.2))
                {
                    context.FillRectangle(Brush(BrushKeys.Title), all);
                }
                using Bitmap icon = new(Path.Combine(Repo.Root, "site", "assets", "icon.png"));
                using Bitmap window = new(shot);
                using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
                {
                    context.DrawImage(icon, new Rect(SheetMargin, 160, 68, 68));
                    RoundedRect into = new(new Rect(500, 64, 1010, 1010.0 * OpeningHigh / Wide), 12);
                    using (context.PushClip(into))
                    {
                        context.DrawImage(window, into.Rect);
                    }
                    context.DrawRectangle(null, new Pen(Brush(BrushKeys.FieldBorder)), into);
                }
                context.DrawText(Written("Nibbles", FontWeight.Bold, 60, BrushKeys.Text), new Point(SheetMargin + 86, 157));
                context.DrawText(Written(Headline.Replace(". ", ".\n", StringComparison.Ordinal), FontWeight.Bold, 37, BrushKeys.Text), new Point(SheetMargin, 260));
                context.DrawText(Written("For system administrators,\non Windows and Linux", FontWeight.Normal, 23, BrushKeys.Muted), new Point(SheetMargin, 418));
            }
            sheet.Save(Picture("social.png"), new PngBitmapEncoderOptions());
        }
        finally
        {
            Tidy();
        }
    });
}
