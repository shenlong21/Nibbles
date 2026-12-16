using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App.ServerFiles;
using Nibbles.App.SourceControl;
using Nibbles.Core.Remote;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Terminal;
using Nibbles.Testing;
using Nibbles.Ui;
using Passenger.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The pictures and the film the README shows, taken of the running window, headless, from the made-up demo folder
/// (<see cref="Demo"/>). Each is skipped, saying why, unless <c>NIBBLES_PICTURES</c> names the folder they go to
/// (<c>./scripts/pictures.ps1</c>); each passes <see cref="Private.Check"/> before it is taken, and asserts the state it
/// shows. They need PowerShell Editor Services, installed as the app installs it, for a script's problems.</summary>
[Trait("Category", "Pictures")]
public sealed class ReadmePictures
{
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;
    private const string Done = "Done:";
    private const int Wide = 1280;
    private const int High = 800;
    private const int Social = 640;

    private static string Picture(string name) => Path.Combine(PicturesFactAttribute.Folder!, name);

    /// <summary>The look every picture has: a built-in theme, in its dark or light variant.</summary>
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

    private static async Task Look(Rig rig, string theme, ThemeVariant variant)
    {
        before ??= Application.Current!.RequestedThemeVariant ?? ThemeVariant.Default;
        rig.Window.ChooseTheme(theme);
        Application.Current!.RequestedThemeVariant = variant;
        rig.Window.RequestedThemeVariant = variant;
        await Headless.Pass(TimeSpan.FromMilliseconds(400));
    }

    private static async Task OpenDemoFile(Rig rig, string name)
    {
        rig.Window.OpenFile(rig.PathOf(name));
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
    private static async Task<Rig> AtWork(string folder, double width, double height, double lift = TerminalLift)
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
            rig.Editor.ScrollTo(new Vector(0, rig.Editor.LineHeight * (rig.Editor.CaretPosition.Line - 6)));
            await Headless.Pass(TimeSpan.FromMilliseconds(300));
            return rig;
        }
        catch
        {
            rig.Dispose();
            throw;
        }
    }

    private static async Task Take(Rig rig, string name)
    {
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Private.Check(rig);
        rig.ShotTo(Picture(name));
    }

    [PicturesFact]
    public Task The_window_at_work() => Headless.Run(async () =>
    {
        try
        {
            using Rig rig = await AtWork(await Demo.Lay(), Wide, High);

            Assert.True(Printed(rig, Done));
            Assert.NotNull(rig.Find<CodeEditor>());
            await Take(rig, "hero.png");
        }
        finally
        {
            Tidy();
        }
    });

    /// <summary>The editor of the front tab.</summary>
    private static EditorTab Front(Rig rig) => (EditorTab)rig.Window.FrontTab!;

    private static bool HasError(EditorTab tab) => tab.Marks.Items.Any(problem => problem.Severity == Severity.Error);

    /// <summary>The report script with a bracket missing, as a person who forgot one would have it, in this copy only.</summary>
    private const string Closed = "if ($SizeGB -le 0) {";

    private const string Open = "if ($SizeGB -le 0 {";

    private static async Task<(Rig Rig, int Brace)> Broken(string folder)
    {
        string script = Path.Combine(folder, "Get-DiskReport.ps1");
        File.WriteAllText(script, Demo.Replaced(File.ReadAllText(script), Closed, Open));
        Rig rig = Rig.On(folder, Wide, High);
        try
        {
            await Look(rig, "Passenger", ThemeVariant.Dark);
            await OpenDemoFile(rig, "Get-DiskReport.ps1");
            await rig.Press(PhysicalKey.E, CtrlShift);
            await Headless.Until(() => HasError(Front(rig)), "the language server to find the missing bracket", 90);
            return (rig, rig.Text.IndexOf(Open, StringComparison.Ordinal) + Open.IndexOf('{', StringComparison.Ordinal));
        }
        catch
        {
            rig.Dispose();
            throw;
        }
    }

    /// <summary>The problem's card at the caret, pressed for until it shows (the problems are read a moment after the file opens).</summary>
    private static async Task ShowCard(Rig rig, int at)
    {
        rig.CaretTo(at);
        await Headless.Until(() =>
        {
            rig.Window.KeyPressQwerty(PhysicalKey.Q, RawInputModifiers.Control);
            return rig.Card is not null;
        }, "the card at the caret");
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
    }

    [PicturesFact]
    public Task A_problem_and_its_card() => Headless.Run(async () =>
    {
        try
        {
            (Rig rig, int brace) = await Broken(await Demo.Lay());
            using (rig)
            {
                await ShowCard(rig, brace);

                Assert.True(HasError(Front(rig)));
                Assert.NotNull(rig.Card);
                await Take(rig, "problem-card.png");
            }
        }
        finally
        {
            Tidy();
        }
    });

    [PicturesFact]
    public Task Changes_in_Git() => Headless.Run(async () =>
    {
        try
        {
            using Rig rig = Rig.On(await Demo.Repository(), Wide, High);
            await Look(rig, "Passenger", ThemeVariant.Dark);
            await OpenDemoFile(rig, "Restart-StaleServices.ps1");
            await rig.Press(PhysicalKey.G, CtrlShift);
            await Headless.Until(() => rig.Find<PanelView>() is GitPanel panel && Row(panel, "config.yaml") is not null, "the changes to be listed", 30);
            await Headless.Until(() => rig.Editor.ChangeMarks.Count > 0, "the change bars", 30);

            Assert.NotEmpty(rig.Editor.ChangeMarks);
            await Take(rig, "git.png");
        }
        finally
        {
            Tidy();
        }
    });

    private static ListBoxItem? Row(Control panel, string name) => panel.GetVisualDescendants().OfType<ListBoxItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible && item.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == name));

    [PicturesFact]
    public Task The_server_explorer() => Headless.Run(async () =>
    {
        string hosts = Path.Combine(Path.GetTempPath(), $"nibbles-known-{Guid.NewGuid():N}");
        try
        {
            string folder = await Demo.Lay();
            Connection web = Demo.Connection();
            FakeServer server = Demo.Server();
            using Rig rig = Rig.On(folder, Wide, High);
            await Look(rig, "Passenger", ThemeVariant.Dark);
            rig.Window.Commands.First(action => action.Name == "Connections").Run();
            await Headless.Until(() => Row(rig.Window, web.Name) is not null, "the connection to be listed");
            ServerFilesController work = rig.Window.ServerWork;
            work.Links = server;
            work.Hosts = new KnownHosts([hosts], []);
            work.Reveal = _ => Task.FromResult("not-a-real-password");
            work.TrustAnswer = _ => Task.FromResult(true);
            work.ChoiceAnswer = (_, _, _) => Task.FromResult<string?>(null);

            work.Explore(web);
            ServerPage page = work.Pages.Single();
            await Headless.Until(() => page.Entries.Any(), "the page to list the home folder");
            ListBox list = page.View.GetVisualDescendants().OfType<ListBox>().First();
            list.ContainerFromIndex(0)!.Focus();
            await rig.Press(PhysicalKey.L, RawInputModifiers.Control);
            page.View.GetVisualDescendants().OfType<TextBox>().First(box => box.IsEffectivelyVisible).Text = "/etc/nginx";
            await rig.Press(PhysicalKey.Enter);
            await Headless.Until(() => page.Folder == "/etc/nginx" && page.Entries.Any(), "/etc/nginx to be listed");

            await PickAndOpen(rig, page, "nginx.conf", work);
            rig.Window.ShowTab(page);
            await Headless.Until(() => rig.Window.FrontTab == page, "the page to come to the front");
            await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<StatusItem>().Any(item => item.Name == "ServerStatus" && item.Text?.StartsWith("Connected", StringComparison.Ordinal) == true), "the status bar to say connected");

            Assert.Contains(page.Entries, entry => entry.Name == "nginx.conf");
            await Take(rig, "server-explorer.png");
        }
        finally
        {
            File.Delete(hosts);
            Tidy();
        }
    });

    private static async Task PickAndOpen(Rig rig, ServerPage page, string name, ServerFilesController work)
    {
        ListBox list = page.View.GetVisualDescendants().OfType<ListBox>().First();
        await Headless.Until(() => list.Items.OfType<ListBoxItem>().Any(item => (item.Tag as RemoteEntry)?.Name == name), $"the row {name}");
        list.SelectedItem = list.Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == name);
        list.ContainerFromItem(list.SelectedItem!)?.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(30));
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => work.Files.Any(tab => tab.Name == name && tab.Editor.Bounds.Height > 0), $"{name} to open");
    }

    [PicturesFact]
    public Task The_markdown_preview() => Headless.Run(async () =>
    {
        try
        {
            using Rig rig = Rig.On(await Demo.Lay(), Wide, High);
            await Look(rig, "Passenger", ThemeVariant.Dark);
            await OpenDemoFile(rig, "runbook.md");
            await rig.Press(PhysicalKey.V, CtrlShift);
            await Headless.Until(() => rig.Find<MarkdownView>() is { Bounds.Height: > 0 }, "the preview to show");

            Assert.NotNull(rig.Find<MarkdownView>());
            await Take(rig, "markdown-preview.png");
        }
        finally
        {
            Tidy();
        }
    });

    private static readonly (string Theme, ThemeVariant Variant)[] Looks =
    [
        ("Passenger", ThemeVariant.Dark),
        ("Passenger", ThemeVariant.Light),
        ("Phosphor", ThemeVariant.Dark),
        ("Saffron", ThemeVariant.Light),
    ];

    [PicturesFact]
    public Task Four_themes() => Headless.Run(async () =>
    {
        string scratch = Path.Combine(Repo.Root, "artifacts", "pictures", "themes");
        try
        {
            Directory.CreateDirectory(scratch);
            using Rig rig = await AtWork(await Demo.Lay(), Wide, High);
            for (int each = 0; each < Looks.Length; each++)
            {
                await Look(rig, Looks[each].Theme, Looks[each].Variant);
                await Headless.Pass(TimeSpan.FromMilliseconds(500));
                Private.Check(rig);
                rig.ShotTo(Path.Combine(scratch, $"{each}.png"));
            }

            using RenderTargetBitmap together = new(new PixelSize(Wide, High));
            using (DrawingContext context = together.CreateDrawingContext())
            {
                for (int each = 0; each < Looks.Length; each++)
                {
                    using Bitmap one = new(Path.Combine(scratch, $"{each}.png"));
                    Rect into = new((each % 2) * (Wide / 2), (each / 2) * (High / 2), Wide / 2, High / 2);
                    using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
                    {
                        context.DrawImage(one, new Rect(one.Size), into);
                    }
                }
            }
            together.Save(Picture("themes.png"), new PngBitmapEncoderOptions());
        }
        finally
        {
            Tidy();
        }
    });

    [PicturesFact]
    public Task The_social_preview() => Headless.Run(async () =>
    {
        try
        {
            using Rig rig = await AtWork(await Demo.Lay(), Wide, Social, 0);

            Assert.True(Printed(rig, Done));
            await Take(rig, "social.png");
        }
        finally
        {
            Tidy();
        }
    });

    private static readonly TimeSpan FilmLeast = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan FilmMost = TimeSpan.FromSeconds(15);

    [PicturesFact]
    public Task The_film() => Headless.Run(async () =>
    {
        try
        {
            string folder = await Demo.Lay();
            string script = Path.Combine(folder, "Get-DiskReport.ps1");
            File.WriteAllText(script, Demo.Replaced(File.ReadAllText(script), Closed, Open));
            using Rig rig = Rig.On(folder, Wide, High);
            Film film = Film.Start();
            await Look(rig, "Passenger", ThemeVariant.Dark);
            await rig.Press(PhysicalKey.E, CtrlShift);
            await Headless.Pass(TimeSpan.FromMilliseconds(300));
            Frame(rig, film, 1.0);

            // Go to File, and the name typed a key at a time.
            await rig.Press(PhysicalKey.P, RawInputModifiers.Control);
            await Headless.Pass(TimeSpan.FromMilliseconds(300));
            Frame(rig, film, 0.7);
            foreach (char key in "disk")
            {
                await rig.Type(key.ToString());
                await Headless.Pass(TimeSpan.FromMilliseconds(80));
                Frame(rig, film, 0.12);
            }
            await Headless.Pass(TimeSpan.FromMilliseconds(300));
            Frame(rig, film, 0.6);
            await rig.Press(PhysicalKey.Enter);
            await Headless.Until(() => rig.Window.FrontTab is EditorTab { Name: "Get-DiskReport.ps1" } && rig.Find<CodeEditor>() is { Bounds.Height: > 0 }, "the script to open");
            rig.Editor.Focus();

            // The problem, then its card.
            await Headless.Until(() => HasError(Front(rig)), "the language server to find the missing bracket", 90);
            await Headless.Pass(TimeSpan.FromMilliseconds(300));
            Frame(rig, film, 1.2);
            int brace = rig.Text.IndexOf(Open, StringComparison.Ordinal) + Open.IndexOf('{', StringComparison.Ordinal);
            await ShowCard(rig, brace);
            Frame(rig, film, 2.2);

            // The fix: the bracket typed back, and the problem gone.
            await rig.Press(PhysicalKey.Escape);
            rig.CaretTo(brace - 1);
            await rig.Type(")");
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Frame(rig, film, 0.8);
            await Headless.Until(() => !HasError(Front(rig)), "the problem to go", 60);
            await Headless.Pass(TimeSpan.FromMilliseconds(300));
            Frame(rig, film, 0.8);

            // The run.
            await rig.Press(PhysicalKey.F5);
            await Headless.Until(() => rig.Find<TerminalView>() is { Session: not null, Bounds.Height: > 0 }, "the terminal to show");
            await Headless.Pass(TimeSpan.FromMilliseconds(300));
            Frame(rig, film, 0.6);
            await Headless.Until(() => Printed(rig, Done), "the script's last line in the terminal", 90);
            await Headless.Pass(TimeSpan.FromMilliseconds(500));
            await Raise(rig, TerminalLift);
            Frame(rig, film, 3.0);
            film.Finish();

            Assert.InRange(film.Length, FilmLeast, FilmMost);
            Assert.True(Printed(rig, Done));
        }
        finally
        {
            Tidy();
        }
    });

    /// <summary>One frame of the film, after the check that it shows nothing private.</summary>
    private static void Frame(Rig rig, Film film, double seconds)
    {
        Private.Check(rig);
        film.Frame(rig, TimeSpan.FromSeconds(seconds));
    }
}
