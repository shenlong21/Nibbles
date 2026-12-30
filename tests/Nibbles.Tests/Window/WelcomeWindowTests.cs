using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.App.Shell;
using Nibbles.App.Welcome;
using Nibbles.Core.Files;
using Nibbles.Editor;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>The Welcome window: a window with no folder of its own, which New Window makes and a start with "Reopen the
/// last folder" off opens.</summary>
public sealed class WelcomeWindowTests
{
    private static async Task NewUntitled(MainWindow window, string words)
    {
        Run(window, "New Untitled File");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Tabs(window)[^1].Editor.Focus();
        await Type(window, words);
    }

    private static bool OnWelcome(MainWindow window) => window.GetVisualDescendants().OfType<WelcomePage>().Single().IsEffectivelyVisible;

    private static List<string> Recent(MainWindow window) => [.. window.GetVisualDescendants().OfType<WelcomePage>().Single()
        .GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text ?? string.Empty)];

    [Fact]
    public Task New_Window_brings_the_blank_one_forward() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = await Rig.Open("a.txt", "a");
        Run(rig.Window, "New Window");
        MainWindow blank = Front(rig);

        rig.Owner.Open(null);
        Run(rig.Window, "New Window");

        Assert.Same(blank, Front(rig));
        Assert.Equal(2, rig.Owner.Windows.Count);

        // A dialog over it: it is asking something, so another is made.
        blank.ShowSettings();
        Avalonia.Controls.Window dialog = await Dialog(blank);
        Run(rig.Window, "New Window");
        Assert.Equal(3, rig.Owner.Windows.Count);
        Front(rig).Close();
        dialog.Close();

        // A tab in it: no longer blank.
        await NewUntitled(blank, "used");
        Run(rig.Window, "New Window");
        Assert.Equal(3, rig.Owner.Windows.Count);
        ForgetWelcomeUntitled();
    });

    [Fact]
    public Task Home_opens_beside_it_from_New_Window_and_in_it_when_handed_over() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = await Rig.Open("a.txt", "a");
        File.WriteAllText(Path.Combine(rig.Home, "h.txt"), "h");
        MainWindow welcome = rig.Another();
        Assert.Null(OwnFolder(welcome));
        await NewUntitled(welcome, "used");

        // Open Folder's "New Window" leaves a Welcome window with something open alone.
        OpenFolder(rig.Window, rig.Home);
        await Answer(rig.Window, "New Window");
        await Headless.Until(() => rig.Owner.Windows.Count == 3, "home to open beside it");
        Assert.Equal(rig.Home, OwnFolder(Front(rig)));
        Assert.Null(OwnFolder(welcome));
        Front(rig).Close();

        // Handed over by a later start, it goes to the window with no folder, and the untitled text goes with it.
        rig.Owner.Open(rig.Home);

        await Headless.Until(() => OwnFolder(welcome) == rig.Home, "the folder to be its own");
        Assert.Equal(2, rig.Owner.Windows.Count);
        Assert.Equal("used", Tabs(welcome).Single(tab => tab.IsUntitled).Editor.Text);
        Assert.Single(Scratch.Existing(rig.Home));
        Assert.Empty(Scratch.Existing(null));
        welcome.Close();
        Delete(Scratch.FolderOf(rig.Home));
    });

    [Fact]
    public Task It_writes_nothing_of_itself_to_the_session() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = await Rig.Open("a.txt", "a");
        string file = Path.Combine(rig.Home, "h.txt");
        File.WriteAllText(file, "h");
        string? last = rig.Owner.Session.LastFolder;
        MainWindow welcome = rig.Another();

        welcome.OpenFile(file);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        // A bookmark and a lately used file, which a folder's state would keep.
        welcome.BookmarkWork.Toggle();
        rig.Owner.Open(null);
        welcome.Close();

        Assert.Null(rig.Owner.Session.For(rig.Home));
        Assert.Equal(last, rig.Owner.Session.LastFolder);
        Assert.DoesNotContain(rig.Home, rig.Owner.Session.Recent);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Its_untitled_files_come_back_in_the_next_one_with_the_Welcome_page_in_front(bool logOff) => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = await Rig.Open("a.txt", "a");
        MainWindow first = rig.Another();
        await NewUntitled(first, "first words");
        // One that another window has open is left to it, though it is empty.
        Run(rig.Window, "New Window");
        MainWindow second = Front(rig);
        Assert.NotSame(first, second);
        Assert.Empty(Tabs(second));
        await NewUntitled(second, "second words");
        Assert.Equal("Untitled-2", Tabs(second).Single().Name);
        if (logOff)
        {
            EndSystem(first);
            EndSystem(second);
        }
        else
        {
            first.Close();
            second.Close();
        }

        // As a start with "Reopen the last folder" off does.
        rig.Owner.Settings.ReopenLastFolder = false;
        MainWindow next = rig.Owner.Start(null, rig.Home);
        next.Width = 1100;
        next.Height = 800;
        next.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.Null(OwnFolder(next));
        Assert.Equal(["Untitled-1", "Untitled-2"], Names(next));
        Assert.Equal(["first words", "second words"], Tabs(next).Select(tab => tab.Editor.Text));
        Assert.True(OnWelcome(next));
        Rig.Shot(next, "welcome-with-untitled");
        next.Close();
        rig.Owner.Settings.ReopenLastFolder = true;
        ForgetWelcomeUntitled();
    });

    [Fact]
    public Task Its_recent_folders_are_filled_again_as_it_comes_to_the_front() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = await Rig.Open("a.txt", "a");
        MainWindow welcome = rig.Another();
        string other = Folder("b.txt");
        Assert.DoesNotContain(other, Recent(welcome));

        MainWindow opened = rig.Another(other);
        rig.Owner.Open(other);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Run(rig.Window, "New Window");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.Same(welcome, Front(rig));
        Assert.Contains(other, Recent(welcome));
        opened.Close();
        Delete(other);
    });
}
