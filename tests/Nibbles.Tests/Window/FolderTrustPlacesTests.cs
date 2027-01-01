using System.IO.Pipelines;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App.FolderTrust;
using Nibbles.App.History;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.App.SourceControl;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.SourceControl;
using Nibbles.Editor.LanguageServers;
using Nibbles.Ui;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>Where trust is offered: what an untrusted folder shows in place of what it may not run, and the ways to answer
/// there. In the collection of the install tests, as a test here turns a feature.</summary>
[Collection(ServerInstallCollection.Name)]
public sealed class FolderTrustPlacesTests : IDisposable
{
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;

    private static readonly string[] GitCommands =
    [
        "Commit…", "Commit and Push…", "Fetch", "Pull", "Push", "Stash All Changes", "Pop Latest Stash", "Discard Change at Caret",
        "File History", "New Branch…",
    ];

    private readonly string elsewhere = Directory.CreateTempSubdirectory("nibbles-places-").FullName;

    public void Dispose()
    {
        try
        {
            FakeGit.Remove(elsewhere);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Git or a watcher may hold it a moment longer; it is a temporary folder.
        }
    }

    [Fact]
    public Task Nothing_of_an_untrusted_repository_starts_Git_from_any_place_that_offers_it() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        string file = Path.Combine(repo, "a.txt");
        File.WriteAllText(file, "one\n");
        FakeGit fake = new(Path.Combine(elsewhere, "git"));
        GitLimits limits = new() { SearchPath = fake.Folder };
        using Rig rig = Rig.Empty(trusted: false);
        MainWindow window = rig.Window;
        window.SourceControl.Limits = limits;
        window.OpenFolder(repo);
        await PutOff(window);
        window.OpenFile(file);
        await Headless.Until(() => Tabs(window).Count == 1, "the file");
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Offer(window) is not null, "the panel to say why it is empty");
        Assert.True(Says(window, FolderTrustWords.GitWaits));

        foreach (string name in GitCommands)
        {
            AppAction command = Command(window, name);
            Assert.False(command.Can(), $"{name} can run.");
            Assert.Equal(FolderTrustWords.GitWhy, command.Why);
            command.Run();
        }
        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control | RawInputModifiers.Alt);
        // Looking again, as the window does when files change, and a save.
        File.WriteAllText(Path.Combine(repo, "new.txt"), "new\n");
        Tabs(window)[0].Editor.ApplyEdits([new Passenger.Text.TextEdit(0, 0, "two\n")]);
        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        window.SourceControl.Read();
        await Read(window);

        // Local History works on; the commits say why there are none.
        Command(window, "Local History").Run();
        await Headless.Until(() => History(window) is { } view && Rows(view) > 0, "the file's earlier versions");
        ToggleButton gitTab = History(window)!.GetVisualDescendants().OfType<ToggleButton>()
            .Single(tab => tab.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "Git"));
        await rig.Click(gitTab);
        await Headless.Until(() => Said(History(window)!).Contains(FolderTrustWords.GitWaits), "the commits to say why");
        Assert.Contains(History(window)!.GetVisualDescendants().OfType<Button>(),
            button => button.IsEffectivelyVisible && Equals(button.Content, FolderTrustWords.Ask));

        // The branch button, its status bar twin and Branches… offer only the question.
        foreach (Action drop in new Action[]
        {
            () => Rig.Press(window, Middle(window, Named<Button>(window, "BranchButton"))),
            Command(window, "Branches…").Run,
        })
        {
            drop();
            await Headless.Until(() => DropRows(window).Count > 0, "the drop-down");
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            ListBoxItem only = Assert.Single(DropRows(window));
            Assert.Contains(only.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == FolderTrustWords.Ask);
            // Off the button, or its tip lies over the drop-down.
            await rig.PointAt(new Point(700, 500));
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Pictures(window, "trust-branch-drop");
            await rig.Press(PhysicalKey.Escape);
            await Headless.Until(() => DropRows(window).Count == 0, "the drop-down to go");
        }

        Assert.False(File.Exists(Path.Combine(fake.Folder, "git.calls")), "Git was started in an untrusted folder.");
        Assert.Null(window.SourceControl.Repository);
    });

    [Fact]
    public Task The_panel_says_why_it_is_empty_and_its_button_asks_past_a_not_now() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        MainWindow window = rig.Window;
        await PutOff(window);
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Offer(window) is not null, "the button");
        Assert.True(Command(window, "Trust Folder…").Can());
        Pictures(window, "trust-panel");
        double width = window.Tools.SideWidth;
        window.Tools.SideWidth = 200;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Pictures(window, "trust-panel-narrow");
        window.Tools.SideWidth = width;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        await rig.Click(Offer(window)!);
        await Headless.Until(() => Questions(window).Count == 1, "the question again");
        await Answer(window, FolderTrustWords.Trust);

        await Headless.Until(() => window.SourceControl.Repository is not null, "the repository to be read");
        await Headless.Until(() => Offer(window) is null && !Command(window, "Trust Folder…").Offered, "the offers to go");
        Assert.True(Command(window, "Fetch").Can());
        Assert.Null(Command(window, "Fetch").Why);

        // Taken back, they come again.
        rig.Owner.Trust.TakeBack(Paths.Real(repo));
        await Headless.Until(() => Offer(window) is not null && Command(window, "Trust Folder…").Offered, "the offers to come back");
        Assert.Equal(FolderTrustWords.GitWhy, Command(window, "Fetch").Why);

        // What is told of a job stopped as the trust went stands over the offer, not on it.
        const string Stopped = "Git was stopped: this folder is no longer trusted. The files ticked for the commit may still be staged.";
        window.GetVisualDescendants().OfType<GitPanel>().Single().Told(Stopped);
        window.Tools.SideWidth = 200;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Control words = window.GetVisualDescendants().OfType<PanelNotice>().Single(notice => notice.IsEffectivelyVisible);
        EmptyState empty = Offer(window)!.FindAncestorOfType<EmptyState>()!;
        Assert.True(Middle(window, words).Y + (words.Bounds.Height / 2) <= Middle(window, empty).Y - (empty.Bounds.Height / 2),
            "What was told lies over the offer.");
        Pictures(window, "trust-panel-stopped");
    });

    [Fact]
    public Task The_command_stands_by_Open_Folder_and_asks_past_a_no_telling_whether_the_folder_is_trusted() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        MainWindow window = rig.Window;
        await Question(window);
        await Answer(window, FolderTrustWords.Refuse);
        await Headless.Until(() => Command(window, "Trust Folder…").Offered, "the command");

        MenuFlyout menu = window.BuildMenu();
        MenuItem file = menu.Items.OfType<MenuItem>().First();
        MenuItem[] items = [.. file.Items.OfType<MenuItem>()];
        int at = Array.FindIndex(items, item => AutomationProperties.GetName(item) == "Trust Folder…");
        Assert.True(items[at].IsVisible);
        Assert.Equal("Recent Folders", AutomationProperties.GetName(items[at - 1]));
        menu.ShowAt(Named<Button>(window, "MenuButton"));
        file.IsSubMenuOpen = true;
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Pictures(window, "trust-menu");
        menu.Hide();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        // Put off: not trusted, and the no that stood still stands.
        Task<bool> asked = rig.Owner.FolderTrust.AskAsync(window);
        TrustDialog dialog = await Question(window);
        // What is said of another folder meanwhile does not close it, though this one has its no.
        string other = Directory.CreateTempSubdirectory("nibbles-other-").FullName;
        rig.Owner.Trust.Trust(other);
        rig.Owner.Trust.TakeBack(Paths.Real(other));
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Directory.Delete(other);
        Assert.True(dialog.IsVisible, "The question went with no answer to it.");
        dialog.Close();
        await Headless.Until(() => asked.IsCompleted, "the caller to hear");
        Assert.False(await asked);
        Assert.Equal([Paths.Real(repo)], rig.Owner.Trust.Answers.Refused);

        Command(window, "Trust Folder…").Run();
        await Question(window);
        await Answer(window, FolderTrustWords.Trust);
        await Headless.Until(() => window.SourceControl.Repository is not null, "the repository");
        Assert.True(await rig.Owner.FolderTrust.AskAsync(window));
        await NoQuestion(rig, window);
    });

    [Fact]
    public Task A_question_on_show_in_another_window_comes_to_the_one_that_asks() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        MainWindow one = rig.Window;
        TrustDialog first = await Question(one);
        MainWindow two = rig.Another(Directory.CreateDirectory(Path.Combine(repo, "sub")).FullName);
        await NoQuestion(rig, two);
        Task<bool> before = rig.Owner.FolderTrust.AskAsync(one);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Task<bool> asked = rig.Owner.FolderTrust.AskAsync(two);

        await Question(two);
        await Headless.Until(() => !first.IsVisible, "the first to go");
        Assert.Empty(Questions(one));
        Assert.False(before.IsCompleted);
        await Answer(two, FolderTrustWords.Trust);
        await Headless.Until(() => asked.IsCompleted && before.IsCompleted, "both callers to hear");
        Assert.True(await asked);
        Assert.True(await before);
        await NoQuestion(rig, one);
        await NoQuestion(rig, two);
    });

    [Fact]
    public Task A_window_that_leaves_the_folder_or_closes_while_asking_is_told_no() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.Empty(trusted: false);
        MainWindow window = rig.Another(repo);
        await PutOff(window);

        // Gone to another folder before the disk was read: nothing is shown over it.
        Task<bool> asked = rig.Owner.FolderTrust.AskAsync(window);
        window.OpenFolder(elsewhere);
        await Headless.Until(() => asked.IsCompleted, "the caller to hear");
        Assert.False(await asked);
        Assert.Empty(Questions(window));

        window.OpenFolder(repo);
        await Question(window);
        asked = rig.Owner.FolderTrust.AskAsync(window);
        window.Close();
        await Headless.Until(() => asked.IsCompleted, "the caller to hear of a window closed");
        Assert.False(await asked);
    });

    [Fact]
    public Task A_folder_with_no_repository_keeps_its_words_and_Create_Git_Repository_asks_first() => Headless.Run(async () =>
    {
        string folder = Directory.CreateDirectory(Path.Combine(elsewhere, "plain")).FullName;
        FakeGit fake = new(Path.Combine(elsewhere, "git"));
        using Rig rig = Rig.On(folder, 1100, 800, trusted: false);
        MainWindow window = rig.Window;
        window.SourceControl.Limits = new GitLimits { SearchPath = fake.Folder };
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Says(window, "This folder is not in a Git repository."), "the panel's words");
        Assert.Null(Offer(window));
        await NoQuestion(rig, window);
        await Headless.Until(() => Command(window, "Trust Folder…").Offered, "the command");
        Assert.Null(Command(window, "Fetch").Why);

        async Task Create()
        {
            await rig.Click(Named<Button>(window, "BranchButton"));
            await Headless.Until(() => DropRows(window).Count == 1, "the offer to make a repository");
            await rig.Press(PhysicalKey.Enter);
        }

        await Create();
        await PutOff(window);
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.False(File.Exists(Path.Combine(fake.Folder, "git.calls")), "Git was started before the folder was trusted.");
        Assert.False(Directory.Exists(Path.Combine(folder, ".git")));

        await Create();
        await Question(window);
        await Answer(window, FolderTrustWords.Trust);
        await Headless.Until(() => Directory.Exists(Path.Combine(folder, ".git")), "git init, once trusted");
        await Headless.Until(() => window.SourceControl.Repository is not null, "the repository");
    });

    [Fact]
    public Task With_no_Git_installed_the_panel_says_so_and_offers_nothing() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.Empty(trusted: false);
        MainWindow window = rig.Window;
        window.SourceControl.Limits = new GitLimits { SearchPath = Directory.CreateDirectory(Path.Combine(elsewhere, "none")).FullName };
        window.OpenFolder(repo);
        await rig.Press(PhysicalKey.G, CtrlShift);

        await Headless.Until(() => Says(window, FolderTrustWords.GitMissing), "what is true to be said");

        Assert.Null(Offer(window));
        await NoQuestion(rig, window);
    });

    [Fact]
    public Task The_notice_over_a_file_waits_for_the_question_to_go_and_its_button_asks() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        string file = Path.Combine(repo, "a.sh");
        File.WriteAllText(file, "echo a\n");
        // Every time the notice is given words, whatever is on show then.
        List<int> shownOver = [];
        MainWindow? watched = null;
        using IDisposable heard = TextBlock.TextProperty.Changed.AddClassHandler<TextBlock>((_, change) =>
        {
            if (change.NewValue is string words && words.Contains("waiting for the folder", StringComparison.Ordinal) && watched is not null)
            {
                shownOver.Add(Questions(watched).Count);
            }
        });
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        MainWindow window = watched = rig.Window;
        Stand stand = new(window);
        window.OpenFile(file);
        await Question(window);
        await Headless.Until(() => Tabs(window) is [{ Language.State: LspState.Untrusted }], "the server to wait");
        await rig.Owner.FolderTrust.Looked(window);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Empty(shownOver);
        Assert.False(Notice(window).IsVisible);

        Questions(window)[0].Close();
        await Headless.Until(() => Notice(window).IsVisible, "the notice, once the question is put off");
        Assert.Equal([0], shownOver.Distinct());
        Assert.Equal([FolderTrustWords.Ask, FolderTrustWords.NotNow], Choices(window));
        Pictures(window, "trust-notice");

        shownOver.Clear();
        await rig.Click(NoticeButton(window, FolderTrustWords.Ask));
        await Question(window);
        await Headless.Until(() => !Notice(window).IsVisible, "the notice to go behind the question");
        Assert.Empty(shownOver);
        await Answer(window, FolderTrustWords.Trust);
        await Headless.Until(() => stand.Made == 1 && !Notice(window).IsVisible, "the server, and no notice");
        Assert.Empty(shownOver);

        rig.Owner.Trust.TakeBack(Paths.Real(repo));
        await Headless.Until(() => Notice(window).IsVisible, "the notice to come back");
    });

    [Fact]
    public Task The_notice_can_be_put_away() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        File.WriteAllText(Path.Combine(repo, "a.sh"), "echo a\n");
        File.WriteAllText(Path.Combine(repo, "b.sh"), "echo b\n");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        MainWindow window = rig.Window;
        _ = new Stand(window);
        await PutOff(window);
        window.OpenFile(Path.Combine(repo, "a.sh"));
        await Headless.Until(() => Notice(window).IsVisible, "the notice");

        await rig.Click(NoticeButton(window, FolderTrustWords.NotNow));

        Assert.False(Notice(window).IsVisible);
        window.OpenFile(Path.Combine(repo, "b.sh"));
        await Headless.Until(() => Tabs(window).Count(tab => tab.Language is { State: LspState.Untrusted }) == 2, "the second to wait");
        await NoQuestion(rig, window);
        Assert.False(Notice(window).IsVisible);
    });

    [Fact]
    public Task With_the_switch_off_none_of_it_shows_and_on_again_it_does() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        File.WriteAllText(Path.Combine(repo, "a.sh"), "echo a\n");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        MainWindow window = rig.Window;
        _ = new Stand(window);
        await PutOff(window);
        window.OpenFile(Path.Combine(repo, "a.sh"));
        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Notice(window).IsVisible && Offer(window) is not null && Command(window, "Trust Folder…").Offered,
            "all of it");
        try
        {
            rig.Owner.Settings.Change(Declared.FolderTrust, false);

            await Headless.Until(() => !Notice(window).IsVisible && Offer(window) is null && !Command(window, "Trust Folder…").Offered
                && window.SourceControl.Repository is not null, "none of it");
            Assert.Null(Command(window, "Fetch").Why);

            rig.Owner.Settings.Change(Declared.FolderTrust, true);

            await Headless.Until(() => Offer(window) is not null && Command(window, "Trust Folder…").Offered
                && Notice(window).IsVisible && window.SourceControl.Repository is null, "all of it again");
            await NoQuestion(rig, window);
        }
        finally
        {
            rig.Owner.Settings.Reset(Declared.FolderTrust);
        }
    });

    /// <summary>A repository of this name in the test's own folder.</summary>
    private string Repository(string name)
    {
        string folder = Directory.CreateDirectory(Path.Combine(elsewhere, name)).FullName;
        FakeGit.Run(folder, "init", "-q");
        return folder;
    }

    private static List<TrustDialog> Questions(MainWindow window) => [.. window.OwnedWindows.OfType<TrustDialog>()];

    private static async Task<TrustDialog> Question(MainWindow window)
    {
        await Headless.Until(() => Questions(window).Count > 0, "the question");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return Questions(window).Single();
    }

    private static async Task PutOff(MainWindow window)
    {
        TrustDialog dialog = await Question(window);
        dialog.Close();
        await Headless.Until(() => Questions(window).Count == 0, "the question to go");
    }

    private static async Task NoQuestion(Rig rig, MainWindow window)
    {
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Owner.FolderTrust.Looked(window);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Empty(Questions(window));
    }

    private static Task Read(MainWindow window) => Headless.Until(() => !window.ReadingRepository, "the folder to be read");

    private static AppAction Command(MainWindow window, string name) => window.Commands.Single(action => action.Name == name);

    private static T Named<T>(MainWindow window, string name) where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

    private static Point Middle(MainWindow window, Control control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    /// <summary>The Source Control panel's button to answer; null while it is not shown.</summary>
    private static Button? Offer(MainWindow window) => window.GetVisualDescendants().OfType<GitPanel>()
        .SelectMany(panel => panel.GetVisualDescendants().OfType<Button>())
        .SingleOrDefault(button => button.IsEffectivelyVisible && Equals(button.Content, FolderTrustWords.Ask));

    private static bool Says(MainWindow window, string words) => window.GetVisualDescendants().OfType<TextBlock>()
        .Any(text => text.IsEffectivelyVisible && text.Text == words);

    private static HistoryView? History(MainWindow window) =>
        window.GetVisualDescendants().OfType<HistoryView>().SingleOrDefault(view => view.IsEffectivelyVisible);

    private static int Rows(HistoryView view) =>
        view.GetVisualDescendants().OfType<ListBoxItem>().Count(row => row.IsEffectivelyVisible && row.FindAncestorOfType<PanelTabs>() is null);

    private static List<string> Said(Control view) =>
        [.. view.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text ?? string.Empty)];

    /// <summary>The rows of a drop-down: those of a popup's list.</summary>
    private static List<ListBoxItem> DropRows(MainWindow window) => [.. window.GetVisualDescendants().OfType<PopupBox>()
        .Where(popup => popup.IsEffectivelyVisible)
        .SelectMany(popup => popup.GetVisualDescendants().OfType<ListBoxItem>())
        .Where(row => row.IsEffectivelyVisible)];

    private static Banner Notice(MainWindow window) => window.FindControl<Banner>("Notice")!;

    private static IEnumerable<Button> NoticeButtons(MainWindow window) => Notice(window).GetVisualDescendants().OfType<Button>();

    private static string[] Choices(MainWindow window) => [.. NoticeButtons(window).Select(button => button.Content).OfType<string>()];

    private static Button NoticeButton(MainWindow window, string words) => NoticeButtons(window).Single(button => Equals(button.Content, words));

    private static void Pictures(MainWindow window, string name)
    {
        foreach ((ThemeVariant variant, string tone) in new[] { (ThemeVariant.Dark, "dark"), (ThemeVariant.Light, "light") })
        {
            Application.Current!.RequestedThemeVariant = variant;
            window.RequestedThemeVariant = variant;
            Rig.Shot(window, $"{name}-{tone}");
        }
        Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        window.RequestedThemeVariant = ThemeVariant.Default;
    }

    /// <summary>A stand-in for the servers of a window, over streams, which answers every request with nothing.</summary>
    private sealed class Stand
    {
        public Stand(MainWindow window) => window.LanguageServers.Hub.StandIn = kind =>
        {
            Made++;
            Pipe toServer = new();
            Pipe fromServer = new();
            _ = new LspConnection(toServer.Reader.AsStream(), fromServer.Writer.AsStream());
            return new LspSession(new LspConnection(fromServer.Reader.AsStream(), toServer.Writer.AsStream()));
        };

        public int Made { get; private set; }
    }
}
