using System.Diagnostics;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App.Shell;
using Nibbles.App.Welcome;
using Nibbles.App.Windows;
using Nibbles.Core.Files;
using Nibbles.Core.State;
using Nibbles.Editor;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>What a start opens (<c>docs/features/2026-12-30-no-folder.md</c>, R1 and R7), and what a later start hands to
/// a window with no folder (R5).</summary>
public sealed class NoFolderStartTests
{
    [Theory]
    [InlineData("first start")]
    [InlineData("reopen off")]
    [InlineData("last folder gone")]
    [InlineData("last folder home")]
    [InlineData("New Window")]
    public Task With_no_folder_to_open_the_window_has_none_and_shows_the_Welcome_page(string start) => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt");
        string gone = Path.Combine(folder, "gone");
        bool reopen = rig.Owner.Settings.ReopenLastFolder;
        rig.Owner.Settings.ReopenLastFolder = start != "reopen off";
        rig.Owner.Session = new Session();
        if (start != "New Window")
        {
            // A start has no window before it; the rig's own, on a folder, would say what the last folder is.
            rig.Window.Close();
        }
        switch (start)
        {
            case "reopen off":
                rig.Owner.Session.SetLastFolder(folder);
                break;
            case "last folder gone":
                rig.Owner.Session.SetLastFolder(gone);
                break;
            case "last folder home":
                rig.Owner.Session.Remember(rig.Home, new FolderState([], null));
                rig.Owner.Session.SetLastFolder(rig.Home);
                break;
        }

        MainWindow window;
        if (start == "New Window")
        {
            Run(rig.Window, "New Window");
            window = Front(rig);
        }
        else
        {
            window = Started(rig, null);
        }
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.Null(OwnFolder(window));
        Assert.Equal("Nibbles", window.Title);
        Assert.Empty(Tabs(window));
        Assert.True(window.GetVisualDescendants().OfType<WelcomePage>().Single().IsEffectivelyVisible);
        Assert.Equal(start == "last folder gone", Shown(window).Contains($"{gone} is not there."));
        if (start == "last folder home")
        {
            // Forgotten as the last one, and still among the recent ones.
            Assert.Null(rig.Owner.Session.LastFolder);
            Assert.Contains(rig.Owner.Session.Recent, kept => Paths.Same(kept, rig.Home));
        }
        rig.Owner.Settings.ReopenLastFolder = reopen;
        window.Close();
        Delete(folder);
    });

    [Fact]
    public Task A_folder_or_a_file_named_opens_as_ever() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt", "b.txt");

        MainWindow window = Started(rig, folder);
        Assert.True(Paths.Same(OwnFolder(window)!, folder));
        window.Close();

        // A file: its folder, and the file in front.
        MainWindow filed = Started(rig, Path.Combine(folder, "b.txt"));
        await Headless.Until(() => (filed.FrontTab as EditorTab)?.Name == "b.txt", "the file in front");
        Assert.True(Paths.Same(OwnFolder(filed)!, folder));
        filed.Close();
        Delete(folder);
    });

    [Fact]
    public Task A_path_that_is_not_there_opens_a_window_with_no_folder_that_says_so() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt");
        string gone = Path.Combine(folder, "nowhere");

        MainWindow window = Started(rig, gone);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.Null(OwnFolder(window));
        Assert.Contains($"{gone} is not there.", Shown(window));
        Assert.True(window.GetVisualDescendants().OfType<WelcomePage>().Single().IsEffectivelyVisible);
        foreach ((ThemeVariant variant, string suffix) in new[] { (ThemeVariant.Light, string.Empty), (ThemeVariant.Dark, "-dark") })
        {
            window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Rig.Shot(window, "no-folder-not-there" + suffix);
        }
        window.Close();
        Delete(folder);
    });

    [Fact]
    public Task A_path_that_never_answers_is_waited_for_only_so_long_and_stays_the_last_folder() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string dead = Path.Combine(Path.GetTempPath(), "nibbles-a-drive-that-does-not-answer");
        ManualResetEventSlim answer = new();
        rig.Owner.Look = new PathLook(_ =>
        {
            answer.Wait();
            return PathFound.Folder;
        });
        // A start has no window before it.
        rig.Window.Close();
        rig.Owner.Session = new Session();
        rig.Owner.Session.SetLastFolder(dead);
        try
        {
            Stopwatch waited = Stopwatch.StartNew();
            MainWindow window = Started(rig, null);
            waited.Stop();
            await Headless.Pass(TimeSpan.FromMilliseconds(200));

            // Far longer than the limit would mean the start waits on the disk itself.
            Assert.InRange(waited.Elapsed, PathLook.Named - TimeSpan.FromMilliseconds(100), PathLook.Named * 5);
            Assert.Null(OwnFolder(window));
            Assert.Contains($"{dead} did not answer.", Shown(window));

            // Handed to the running one, the window in front says the same, and no window is made for it.
            Assert.True(rig.Owner.Open(dead));
            Assert.Single(rig.Owner.Windows);
            Assert.Equal($"{dead} did not answer.", window.GetVisualDescendants().OfType<Nibbles.Ui.StatusBar>().Single().Said);
            window.Close();
            Assert.Equal(dead, rig.Owner.Session.LastFolder);
        }
        finally
        {
            answer.Set();
        }
    });

    [Fact]
    public Task A_folder_handed_over_fills_the_front_window_with_none_that_is_asking_nothing() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt");
        string outside = Folder("out.txt");
        MainWindow behind = rig.Another();
        MainWindow window = rig.Another();
        window.OpenFile(Path.Combine(outside, "out.txt"));
        Run(window, "New Untitled File");
        await Headless.Until(() => Tabs(window).Count == 2 && window.FrontTab is EditorTab { IsUntitled: true, Editor.Bounds.Height: > 0 }, "an untitled file");
        EditorTab untitled = Tabs(window).Single(tab => tab.IsUntitled);
        untitled.Editor.Focus();
        await Type(window, "mine");
        List<EditorTab> open = Tabs(window);
        // In front of both, with a question open: it is left to it.
        MainWindow asking = rig.Another();
        asking.ShowSettings();
        Avalonia.Controls.Window dialog = await Dialog(asking);
        int windows = rig.Owner.Windows.Count;

        Assert.True(rig.Owner.Open(folder));
        await Headless.Until(() => OwnFolder(window) is not null, "the folder to be taken");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.True(Paths.Same(OwnFolder(window)!, folder));
        Assert.Equal(windows, rig.Owner.Windows.Count);
        Assert.Null(OwnFolder(asking));
        Assert.Null(OwnFolder(behind));
        Assert.Same(window, Front(rig));
        // What was open stays, the same tabs with the same text, the untitled one now the folder's.
        Assert.Equal(open, Tabs(window));
        Assert.Equal("mine", untitled.Editor.Text);
        Assert.Equal(Scratch.FolderOf(folder), Path.GetDirectoryName(untitled.Path));
        untitled.Editor.TryExecute(Passenger.Editor.EditorActions.Undo);
        Assert.Equal(string.Empty, untitled.Editor.Text);

        // A file is taken by a blank window only: "behind" is one, and "asking", with its dialog, is not.
        string file = Path.Combine(Folder("alone.txt"), "alone.txt");
        rig.Owner.Open(file);
        await Headless.Until(() => Names(behind).Contains("alone.txt"), "the file in the blank window");
        Assert.True(Paths.Same(OwnFolder(behind)!, Path.GetDirectoryName(file)!));
        Assert.Equal(windows, rig.Owner.Windows.Count);

        dialog.Close();
        asking.Close();
        window.Close();
        behind.Close();
        Delete(folder, outside, Path.GetDirectoryName(file)!, Scratch.FolderOf(folder));
    });

    [Fact]
    public Task A_file_handed_over_leaves_a_window_with_tabs_alone() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt");
        string outside = Folder("out.txt");
        MainWindow window = rig.Another();
        window.OpenFile(Path.Combine(outside, "out.txt"));
        int windows = rig.Owner.Windows.Count;

        rig.Owner.Open(Path.Combine(folder, "a.txt"));
        await Headless.Until(() => rig.Owner.Windows.Count == windows + 1, "a window for the file");

        Assert.Null(OwnFolder(window));
        Assert.Equal(["out.txt"], Names(window));
        Front(rig).Close();
        window.Close();
        Delete(folder, outside);
    });

    [Theory]
    [InlineData("last folder")]
    [InlineData("folder named")]
    [InlineData("nothing in it")]
    [InlineData("keeps nothing")]
    public Task Text_left_with_no_folder_comes_back_at_a_start_that_opens_one(string start) => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt");
        MainWindow left = rig.Another();
        Run(left, "New Untitled File");
        await Headless.Until(() => Tabs(left).Count == 1, "an untitled file");
        if (start != "nothing in it")
        {
            Tabs(left)[0].Editor.PasteText("mine", false);
        }
        left.Close();
        rig.Window.Close();
        WindowsController owner = new(Avalonia.Application.Current!, session: new Session(),
            apart: start == "keeps nothing" ? ApartReason.NoAnswer : null);
        owner.Session.SetLastFolder(folder);

        MainWindow window = owner.Start(start == "last folder" ? null : folder, rig.Home);
        window.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        // The folder's window is the one in front, and the last folder is still that.
        Assert.Same(window, owner.Windows[0]);
        Assert.True(Paths.Same(OwnFolder(window)!, folder));
        Assert.True(Paths.Same(owner.Session.LastFolder!, folder));
        if (start is "nothing in it" or "keeps nothing")
        {
            Assert.Single(owner.Windows);
            Assert.DoesNotContain(WindowsWords.TextBehind, Shown(window));
        }
        else
        {
            MainWindow behind = (MainWindow)Assert.Single(owner.Windows.Skip(1));
            Assert.Null(OwnFolder(behind));
            Assert.Equal("mine", Tabs(behind).Single().Editor.Text);
            Assert.Contains(WindowsWords.TextBehind, Shown(window));
            behind.Close();
        }
        window.Close();
        ForgetWelcomeUntitled();
        Delete(folder);
    });

    private static MainWindow Started(Rig rig, string? given)
    {
        MainWindow window = rig.Owner.Start(given, rig.Home);
        window.Width = 1100;
        window.Height = 800;
        window.Show();
        return window;
    }

    private static List<string> Shown(MainWindow window) => [.. window.GetVisualDescendants().OfType<Avalonia.Controls.TextBlock>()
        .Where(text => text.IsEffectivelyVisible).Select(text => text.Text ?? string.Empty)];
}
