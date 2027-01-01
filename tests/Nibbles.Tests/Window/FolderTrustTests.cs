using System.Diagnostics;
using System.IO.Pipelines;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App.FolderTrust;
using Nibbles.App.Preferences;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.SourceControl;
using Nibbles.Core.State;
using Nibbles.Core.Trust;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;
using Nibbles.Ui;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>The question whether a folder is trusted: when it is asked, what answers it, and what starts after. In the
/// collection of the install tests, as tests here change where servers are looked for and turn a feature.</summary>
[Collection(ServerInstallCollection.Name)]
public sealed class FolderTrustTests : IDisposable
{
    private readonly string elsewhere = Directory.CreateTempSubdirectory("nibbles-elsewhere-").FullName;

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
    public Task A_repository_asks_as_it_opens_in_words_that_name_it_and_what_trust_lets_run() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);

        TrustDialog dialog = await Question(rig.Window);

        string said = Said(dialog);
        Assert.Contains("repo", said);
        Assert.Contains(Paths.Real(repo), said);
        Assert.Contains("the whole Git repository", said);
        Assert.Contains("Git, including anything a repository has set up", said);
        Assert.Contains("language servers", said);
        Assert.Contains("read, edit and save", said);
        Assert.Contains(Paths.Real(elsewhere), said);
        Assert.Equal([FolderTrustWords.Trust, FolderTrustWords.TrustParent, FolderTrustWords.Refuse], Answers(dialog));
        // The window is there behind it, its folder listed, and nothing of Git has run.
        Assert.True(rig.Window.IsVisible);
        Assert.Null(rig.Window.SourceControl.Repository);
        Pictures(dialog, "trust-repository");
    });

    [Theory]
    [InlineData(FolderTrustWords.Trust)]
    [InlineData(FolderTrustWords.TrustParent)]
    [InlineData(FolderTrustWords.Refuse)]
    public Task Each_answer_is_kept_as_what_it_says(string button) => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        await Question(rig.Window);

        await Answer(rig.Window, button);

        await Headless.Until(() => rig.Window.OwnedWindows.Count == 0, "the question to go");
        Core.Trust.TrustAnswers kept = rig.Owner.Trust.Answers;
        if (button == FolderTrustWords.Refuse)
        {
            Assert.Equal([Paths.Real(repo)], kept.Refused);
            Assert.Empty(kept.Trusted);
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Assert.Null(rig.Window.SourceControl.Repository);
        }
        else
        {
            Assert.Equal([Paths.Real(button == FolderTrustWords.Trust ? repo : elsewhere)], kept.Trusted);
            await Headless.Until(() => rig.Window.SourceControl.Repository is not null, "the repository to be read, with no restart");
        }
        // Answered: opened again, nothing is asked.
        rig.Window.OpenFolder(elsewhere);
        rig.Window.OpenFolder(repo);
        await NoQuestion(rig, rig.Window);
    });

    [Fact]
    public Task No_key_answers_of_itself_and_Space_presses_the_button_that_has_the_keys() => Headless.Run(async () =>
    {
        using Rig rig = Rig.On(Repository("repo"), 1100, 800, trusted: false);
        TrustDialog dialog = await Question(rig.Window);
        Control? Focused() => dialog.FocusManager?.GetFocusedElement() as Control;

        Assert.IsType<SelectableTextBlock>(Focused());
        Key(dialog, PhysicalKey.Enter);
        HashSet<string> reached = [];
        for (int tabs = 0; tabs < 30; tabs++)
        {
            Key(dialog, PhysicalKey.Tab);
            if (Focused() is Button { Content: string words } && reached.Add(words))
            {
                Key(dialog, PhysicalKey.Enter);
                Key(dialog, PhysicalKey.NumPadEnter);
            }
        }
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal([FolderTrustWords.Refuse, FolderTrustWords.Trust, FolderTrustWords.TrustParent], reached.Order());
        Assert.Same(dialog, Assert.Single(rig.Window.OwnedWindows));
        Assert.Empty(rig.Owner.Trust.Answers.Trusted);
        Assert.Empty(rig.Owner.Trust.Answers.Refused);

        for (int tabs = 0; tabs < 30 && Focused() is not Button { Content: FolderTrustWords.Refuse }; tabs++)
        {
            Key(dialog, PhysicalKey.Tab);
        }
        Key(dialog, PhysicalKey.Space);
        await Headless.Until(() => rig.Owner.Trust.Answers.Refused.Count == 1, "Space to answer");
    });

    [Theory]
    [InlineData("Escape")]
    [InlineData("the close button")]
    [InlineData("the window closing")]
    public Task Put_off_keeps_nothing_and_asks_at_the_folders_next_open_and_not_before(string way) => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        TrustDialog dialog = await Question(rig.Window);

        switch (way)
        {
            case "Escape":
                Key(dialog, PhysicalKey.Escape);
                break;
            case "the close button":
                Button close = dialog.GetVisualDescendants().OfType<CaptionButtons>().Single().GetVisualDescendants().OfType<Button>()
                    .Single(button => button.IsEffectivelyVisible);
                Point at = close.TranslatePoint(new Point(close.Bounds.Width / 2, close.Bounds.Height / 2), dialog)!.Value;
                Rig.Press(dialog, at);
                break;
            default:
                rig.Window.Close();
                break;
        }

        await Headless.Until(() => !dialog.IsVisible, "the question to go");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Empty(rig.Owner.Trust.Answers.Trusted);
        Assert.Empty(rig.Owner.Trust.Answers.Refused);
        Assert.False(File.Exists(rig.Owner.Trust.Kept.Path));
        if (way == "the window closing")
        {
            await rig.Reopen();
            await Question(rig.Window);
            return;
        }
        // Not as the window looks again, nor as a server would start: at the folder's next open.
        File.WriteAllText(rig.PathOf("a.sh"), "echo a\n");
        Stand stand = new(rig.Window);
        await OpenFile(rig.Window, rig.PathOf("a.sh"), LspState.Untrusted);
        await NoQuestion(rig, rig.Window);
        rig.Window.OpenFolder(elsewhere);
        await NoQuestion(rig, rig.Window);
        rig.Window.OpenFolder(repo);
        await Question(rig.Window);
        Assert.Equal(0, stand.Made);
    });

    [Fact]
    public Task Plain_text_what_is_not_installed_and_a_repository_made_later_ask_nothing() => Headless.Run(async () =>
    {
        string root = LspServers.Root;
        LspServers.Root = Path.Combine(elsewhere, "servers");
        LspServers.SearchPath = elsewhere;
        try
        {
            using Rig rig = Rig.Empty(trusted: false);
            File.WriteAllText(rig.PathOf("a.txt"), "a\n");
            File.WriteAllText(rig.PathOf("a.sh"), "echo a\n");
            rig.Window.OpenFile(rig.PathOf("a.txt"));
            await OpenFile(rig.Window, rig.PathOf("a.sh"), LspState.Missing);
            await NoQuestion(rig, rig.Window);

            FakeGit.Run(Path.GetDirectoryName(rig.PathOf("a.txt"))!, "init", "-q");
            // As the window looks again at its folder.
            rig.Window.Activate();
            rig.Window.SourceControl.Read();
            await NoQuestion(rig, rig.Window);
            FakeGit.Remove(rig.PathOf(".git"));

            // A repository where there is no Git to run for it.
            rig.Window.SourceControl.Limits = new GitLimits { SearchPath = elsewhere };
            rig.Window.OpenFolder(Repository("repo"));
            await NoQuestion(rig, rig.Window);
        }
        finally
        {
            LspServers.Root = root;
            LspServers.SearchPath = null;
        }
    });

    [Fact]
    public Task Restored_tabs_that_need_one_folder_are_one_question_and_the_windows_folder_comes_first() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty(trusted: false);
        Stand stand = new(rig.Window);
        string folder = Path.GetDirectoryName(rig.PathOf("a.sh"))!;
        string other = Path.Combine(elsewhere, "c.sh");
        foreach (string file in new[] { rig.PathOf("a.sh"), rig.PathOf("b.sh"), other })
        {
            File.WriteAllText(file, "echo a\n");
        }
        Session session = new();
        session.Remember(folder, new FolderState([new OpenTab(other, 0, false, false), new OpenTab(rig.PathOf("a.sh"), 0, false, false),
            new OpenTab(rig.PathOf("b.sh"), 0, false, false)], null, null, null));

        rig.Window.Restore(session);

        TrustDialog first = await Question(rig.Window);
        Assert.Contains(Paths.Real(folder), Said(first));
        Assert.DoesNotContain(Paths.Real(elsewhere), Said(first));
        Pictures(first, "trust-plain");
        await Answer(rig.Window, FolderTrustWords.Trust);
        // Then the file's from elsewhere.
        TrustDialog second = await Question(rig.Window, after: first);
        Assert.Contains(Paths.Real(elsewhere), Said(second));
        await Headless.Until(() => stand.Made == 1, "the window's own files to get their server");
        await Answer(rig.Window, FolderTrustWords.Refuse);
        await NoQuestion(rig, rig.Window);
    });

    [Fact]
    public Task After_a_no_to_the_windows_folder_a_file_from_elsewhere_is_not_asked_about() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty(trusted: false);
        Stand stand = new(rig.Window);
        File.WriteAllText(rig.PathOf("a.sh"), "echo a\n");
        File.WriteAllText(Path.Combine(elsewhere, "b.sh"), "echo b\n");
        await OpenFile(rig.Window, rig.PathOf("a.sh"), LspState.Untrusted);
        await Question(rig.Window);
        await Answer(rig.Window, FolderTrustWords.Refuse);

        await OpenFile(rig.Window, Path.Combine(elsewhere, "b.sh"), LspState.Untrusted);

        await NoQuestion(rig, rig.Window);
        Assert.Equal(0, stand.Made);
    });

    /// <summary>The no that Trust Parent Folder takes out gave way to a yes: it is no trust taken back, over which the open
    /// files would not be asked about.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Trust_Parent_Folder_past_a_no_goes_on_to_ask_about_a_file_from_elsewhere(bool parentTrusted) => Headless.Run(async () =>
    {
        string folder = Directory.CreateDirectory(Path.Combine(elsewhere, "group", "one")).FullName;
        string away = Directory.CreateDirectory(Path.Combine(elsewhere, "away")).FullName;
        File.WriteAllText(Path.Combine(folder, "a.sh"), "echo a\n");
        File.WriteAllText(Path.Combine(away, "b.sh"), "echo b\n");
        using Rig rig = Rig.On(folder, 1100, 800, trusted: false);
        _ = new Stand(rig.Window);
        await OpenFile(rig.Window, Path.Combine(folder, "a.sh"), LspState.Untrusted);
        await Question(rig.Window);
        await Answer(rig.Window, FolderTrustWords.Refuse);
        await OpenFile(rig.Window, Path.Combine(away, "b.sh"), LspState.Untrusted);
        await NoQuestion(rig, rig.Window);
        if (parentTrusted)
        {
            rig.Owner.Trust.Trust(Path.Combine(elsewhere, "group"));
            await NoQuestion(rig, rig.Window);
        }

        Task<bool> asked = rig.Owner.FolderTrust.AskAsync(rig.Window);
        TrustDialog first = await Question(rig.Window);
        await Answer(rig.Window, FolderTrustWords.TrustParent);

        Assert.True(await asked);
        Assert.Contains(Paths.Real(away), Said(await Question(rig.Window, after: first)));
    });

    /// <summary>One that opened and closed by itself could take a click meant for something else.</summary>
    [Fact]
    public Task An_answer_for_the_folder_above_settles_what_waited_without_showing_it() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty(trusted: false);
        MainWindow window = rig.Another();
        Stand stand = new(window);
        foreach (string name in new[] { "one", "two" })
        {
            string file = Path.Combine(Directory.CreateDirectory(Path.Combine(elsewhere, name)).FullName, "a.sh");
            File.WriteAllText(file, "echo a\n");
            await OpenFile(window, file, LspState.Untrusted);
        }
        await Question(window);
        await rig.Owner.FolderTrust.Looked(window);
        int shown = 0;
        using IDisposable seen = Avalonia.Controls.Window.WindowOpenedEvent.AddClassHandler<TrustDialog>((_, _) => shown++);

        await Answer(window, FolderTrustWords.TrustParent);

        await Headless.Until(() => Tabs(window).Count(tab => tab.Language is { State: LspState.Ready }) == 2, "both files to get their server");
        await NoQuestion(rig, window);
        Assert.Equal(0, shown);
        Assert.Equal(1, stand.Made);
    });

    [Fact]
    public Task The_dialog_says_what_a_repository_in_a_home_folder_covers_and_offers_no_parent() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty(trusted: false);
        FakeGit.Run(rig.Home, "init", "-q");
        string project = Directory.CreateDirectory(Path.Combine(rig.Home, "project")).FullName;

        rig.Window.OpenFolder(project);

        TrustDialog dialog = await Question(rig.Window);
        string said = Said(dialog);
        Assert.Contains($"kept in {Paths.Real(rig.Home)}", said);
        Assert.Contains("too much to trust at once", said);
        Assert.Contains("only for this folder and everything below it. Git then works on that whole repository.", said);
        Assert.Equal([FolderTrustWords.Trust, FolderTrustWords.Refuse], Answers(dialog));
        Pictures(dialog, "trust-home-repository");
        Key(dialog, PhysicalKey.Escape);
        await Headless.Until(() => !dialog.IsVisible, "the question to go");

        // The home folder itself is trusted alone.
        rig.Window.OpenFolder(rig.Home);
        TrustDialog home = await Question(rig.Window, after: dialog);
        Assert.Contains("this folder alone, not the folders below it", Said(home));
        Assert.Equal([FolderTrustWords.Trust, FolderTrustWords.Refuse], Answers(home));
        Key(home, PhysicalKey.Escape);
        await Headless.Until(() => !home.IsVisible, "the question to go");
        FakeGit.Remove(Path.Combine(rig.Home, ".git"));
    });

    [Fact]
    public Task A_link_and_a_history_kept_elsewhere_are_both_named() => Headless.Run(async () =>
    {
        string repo = Path.Combine(elsewhere, "real");
        string history = Path.Combine(elsewhere, "history");
        Directory.CreateDirectory(repo);
        FakeGit.Run(repo, "init", "-q", "--separate-git-dir", history);
        string link = Path.Combine(elsewhere, "link");
        Link(link, repo);

        using Rig rig = Rig.On(link, 1100, 800, trusted: false);
        TrustDialog dialog = await Question(rig.Window);

        string said = Said(dialog);
        Assert.Contains(Paths.Real(repo), said);
        Assert.Contains($"You opened it by another name: {link}", said);
        Assert.Contains($"kept elsewhere, in {Paths.Real(history)}", said);
        Key(dialog, PhysicalKey.Escape);
        await Headless.Until(() => !dialog.IsVisible, "the question to go");
        Directory.Delete(link);
    });

    [Fact]
    public Task A_very_long_path_wraps_and_the_buttons_stay_in_a_small_window() => Headless.Run(async () =>
    {
        string deep = elsewhere;
        for (int level = 0; level < 5; level++)
        {
            deep = Path.Combine(deep, "a-folder-with-a-long-name-" + level);
        }
        Directory.CreateDirectory(deep);
        FakeGit.Run(deep, "init", "-q");
        using Rig rig = Rig.On(deep, Sizes.WindowLeastWidth, Sizes.WindowLeastHeight, trusted: false);

        TrustDialog dialog = await Question(rig.Window);

        Assert.All(dialog.GetVisualDescendants().OfType<Button>().Where(button => button.Content is string), button =>
        {
            Rect at = new(button.TranslatePoint(default, dialog)!.Value, button.Bounds.Size);
            Assert.True(new Rect(dialog.ClientSize).Contains(at), $"{button.Content} stands at {at}, outside the dialog.");
        });
        Pictures(dialog, "trust-long-path");
        Rig.Shot(rig.Window, "trust-small-window");
        Key(dialog, PhysicalKey.Escape);
        await Headless.Until(() => !dialog.IsVisible, "the question to go");
    });

    [Fact]
    public Task Windows_on_one_repository_share_one_question_and_both_start_once_it_is_answered() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        string first = Directory.CreateDirectory(Path.Combine(repo, "first")).FullName;
        string second = Directory.CreateDirectory(Path.Combine(repo, "second")).FullName;
        File.WriteAllText(Path.Combine(first, "a.sh"), "echo a\n");
        File.WriteAllText(Path.Combine(second, "b.sh"), "echo b\n");
        FakeGit fake = new(Path.Combine(elsewhere, "git"));
        GitLimits limits = new() { SearchPath = fake.Folder };
        using Rig rig = Rig.Empty(trusted: false);
        MainWindow one = rig.Window;
        one.SourceControl.Limits = limits;
        Stand stand = new(one);
        one.OpenFolder(first);
        TrustDialog dialog = await Question(one);
        MainWindow two = rig.Another();
        two.SourceControl.Limits = limits;
        Stand other = new(two);
        two.OpenFolder(second);
        await OpenFile(two, Path.Combine(second, "b.sh"), LspState.Untrusted);
        await OpenFile(one, Path.Combine(first, "a.sh"), LspState.Untrusted);
        await NoQuestion(rig, two);
        Assert.Same(dialog, Assert.Single(one.OwnedWindows));
        Assert.False(File.Exists(Path.Combine(fake.Folder, "git.calls")), "Git ran before the folder was trusted.");
        Assert.Equal(0, stand.Made + other.Made);

        await Answer(one, FolderTrustWords.Trust);

        await Headless.Until(() => stand.Made == 1 && other.Made == 1, "a server in each window");
        await Headless.Until(() => one.SourceControl.Repository is not null && two.SourceControl.Repository is not null,
            "the repository in each window");
        Assert.Contains(fake.Calls(), call => call.Contains("rev-parse", StringComparison.Ordinal));
        await NoQuestion(rig, one);
        await NoQuestion(rig, two);
    });

    [Fact]
    public Task An_answer_given_elsewhere_closes_the_question_and_one_put_off_is_put_off_for_all_that_waited() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        TrustDialog dialog = await Question(rig.Window);
        MainWindow two = rig.Another(Directory.CreateDirectory(Path.Combine(repo, "sub")).FullName);
        await NoQuestion(rig, two);

        // Put off in the one: the other, which waited, does not ask in its place.
        Key(dialog, PhysicalKey.Escape);
        await Headless.Until(() => !dialog.IsVisible, "the question to go");
        two.Activate();
        await NoQuestion(rig, two);

        rig.Window.Activate();
        Assert.True(rig.Owner.BringForward(two, repo));
        rig.Window.OpenFolder(elsewhere);
        rig.Window.OpenFolder(repo);
        TrustDialog again = await Question(rig.Window, after: dialog);
        rig.Owner.Trust.Trust(repo);
        await Headless.Until(() => !again.IsVisible, "the question to be closed by the answer");
        await Headless.Until(() => rig.Window.SourceControl.Repository is not null && two.SourceControl.Repository is not null,
            "the repository in each window");
    });

    [Fact]
    public Task A_window_behind_asks_when_it_comes_forward_and_one_with_a_dialog_once_that_has_gone() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.Empty(trusted: false);
        MainWindow front = rig.Another();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.Same(front, Front(rig));

        rig.Window.OpenFolder(repo);

        await NoQuestion(rig, rig.Window);
        Assert.Empty(front.OwnedWindows);
        rig.Window.ShowSettings();
        Avalonia.Controls.Window settings = await Dialog(rig.Window);
        Assert.True(rig.Owner.BringForward(front, repo));
        await NoQuestion(rig, rig.Window);
        settings.Close();
        await Question(rig.Window);
        Assert.Empty(front.OwnedWindows);
    });

    [Fact]
    public Task Trust_taken_back_is_read_again_and_asks_nothing() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        File.WriteAllText(Path.Combine(repo, "a.sh"), "echo a\n");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        Stand stand = new(rig.Window);
        await Question(rig.Window);
        await Answer(rig.Window, FolderTrustWords.Trust);
        await OpenFile(rig.Window, Path.Combine(repo, "a.sh"), LspState.Ready);
        await Headless.Until(() => rig.Window.SourceControl.Repository is not null, "the repository");

        rig.Owner.Trust.TakeBack(Paths.Real(repo));

        await Headless.Until(() => rig.Window.SourceControl.Repository is null, "the panel to keep nothing of it");
        await NoQuestion(rig, rig.Window);
        Assert.Equal(1, stand.Made);
    });

    /// <summary>What is open is marked as not to be asked about before its server's end is looked into, however slow the
    /// disk.</summary>
    [Fact]
    public Task Trust_taken_back_asks_nothing_where_the_disk_is_slow_to_say_which_folders_stand_alone() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        File.WriteAllText(Path.Combine(repo, "a.sh"), "echo a\n");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        _ = new Stand(rig.Window);
        await Question(rig.Window);
        await Answer(rig.Window, FolderTrustWords.Trust);
        EditorTab tab = await OpenFile(rig.Window, Path.Combine(repo, "a.sh"), LspState.Ready);
        using ManualResetEventSlim disk = new();
        rig.HomeRead = () =>
        {
            if (new StackTrace().GetFrames().Any(frame => frame.GetMethod()?.Name == nameof(TrustedFolders.Alone)
                && frame.GetMethod()?.DeclaringType == typeof(TrustedFolders)))
            {
                disk.Wait(TimeSpan.FromSeconds(30));
            }
        };

        rig.Owner.Trust.TakeBack(Paths.Real(repo));

        // The disk answers only once the file whose server ended has been looked into.
        await Headless.Until(() => tab.Language is { Session: null, State: LspState.Untrusted }, "the server to end");
        await rig.Owner.FolderTrust.Looked(rig.Window);
        disk.Set();
        await NoQuestion(rig, rig.Window);
    });

    [Fact]
    public Task The_switch_off_closes_the_question_and_starts_what_waited() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        File.WriteAllText(Path.Combine(repo, "a.sh"), "echo a\n");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        Stand stand = new(rig.Window);
        TrustDialog dialog = await Question(rig.Window);
        await OpenFile(rig.Window, Path.Combine(repo, "a.sh"), LspState.Untrusted);
        try
        {
            rig.Owner.Settings.Change(Declared.FolderTrust, false);

            await Headless.Until(() => !dialog.IsVisible, "the question to close as the switch turns");
            await Headless.Until(() => stand.Made == 1 && rig.Window.SourceControl.Repository is not null, "what waited to start");
            rig.Window.OpenFolder(elsewhere);
            rig.Window.OpenFolder(repo);
            await NoQuestion(rig, rig.Window);
            Assert.Empty(rig.Owner.Trust.Answers.Trusted);
        }
        finally
        {
            rig.Owner.Settings.Reset(Declared.FolderTrust);
        }
    });

    [Fact]
    public Task An_answer_the_disk_refuses_holds_for_this_run_and_is_told() => Headless.Run(async () =>
    {
        using Rig rig = Rig.On(Repository("repo"), 1100, 800, trusted: false);
        await Question(rig.Window);
        // A folder where the file goes: it cannot be written.
        Directory.CreateDirectory(rig.Owner.Trust.Kept.Path);

        await Answer(rig.Window, FolderTrustWords.Trust);

        await Headless.Until(() => rig.Window.SourceControl.Repository is not null, "the answer to hold");
        Assert.Contains(rig.Window.GetVisualDescendants().OfType<TextBlock>(),
            text => text.IsEffectivelyVisible && text.Text == FolderTrustWords.NotKept);
    });

    /// <summary>A server found trusted as it is asked about (granted while it was starting) is started again, once for the
    /// change and no more, or one that stayed so would be started for ever.</summary>
    [Fact]
    public Task A_server_that_waits_though_trusted_is_started_again_once() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty(trusted: false);
        Stand stand = new(rig.Window);
        File.WriteAllText(rig.PathOf("a.sh"), "echo a\n");
        EditorTab tab = await OpenFile(rig.Window, rig.PathOf("a.sh"), LspState.Untrusted);
        string folder = Path.GetDirectoryName(rig.PathOf("a.sh"))!;
        Core.Trust.TrustedFolders list = Trusting.Folders();
        list.Trust(folder);
        FolderTrustController own = new(list);
        Host host = new(rig.Window, folder, tab);
        own.Add(host);
        try
        {
            own.Waits(host, tab);
            own.Waits(host, tab);
            await own.Looked(host);

            Assert.Equal(1, host.Restarts);
        }
        finally
        {
            list.LetGo();
        }
        Assert.Equal(0, stand.Made);
    });

    /// <summary>A repository of this name in the test's own folder.</summary>
    private string Repository(string name)
    {
        string folder = Directory.CreateDirectory(Path.Combine(elsewhere, name)).FullName;
        FakeGit.Run(folder, "init", "-q");
        return folder;
    }

    private static async Task<TrustDialog> Question(MainWindow window, TrustDialog? after = null)
    {
        await Headless.Until(() => window.OwnedWindows.OfType<TrustDialog>().Any(dialog => dialog != after), "the question");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return window.OwnedWindows.OfType<TrustDialog>().Single();
    }

    /// <summary>Once all the window had to look up is looked up, no question stands over it.</summary>
    private static async Task NoQuestion(Rig rig, MainWindow window)
    {
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Owner.FolderTrust.Looked(window);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Empty(window.OwnedWindows.OfType<TrustDialog>());
    }

    private static string Said(TrustDialog dialog) =>
        string.Join('\n', dialog.GetVisualDescendants().OfType<SelectableTextBlock>().Select(text => text.Text));

    private static List<string> Answers(TrustDialog dialog) =>
        [.. dialog.GetVisualDescendants().OfType<Button>().Select(button => button.Content).OfType<string>()];

    private static void Key(Avalonia.Controls.Window dialog, PhysicalKey key)
    {
        dialog.KeyPressQwerty(key, RawInputModifiers.None);
        if (dialog.IsVisible)
        {
            dialog.KeyReleaseQwerty(key, RawInputModifiers.None);
        }
    }

    private static void Pictures(Avalonia.Controls.Window dialog, string name)
    {
        foreach ((ThemeVariant variant, string tone) in new[] { (ThemeVariant.Dark, "dark"), (ThemeVariant.Light, "light") })
        {
            Application.Current!.RequestedThemeVariant = variant;
            dialog.RequestedThemeVariant = variant;
            Rig.Shot(dialog, $"{name}-{tone}");
        }
        Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        dialog.RequestedThemeVariant = ThemeVariant.Default;
    }

    private static async Task<EditorTab> OpenFile(MainWindow window, string file, LspState state)
    {
        window.OpenFile(file);
        EditorTab? Tab() => Tabs(window).SingleOrDefault(tab => Paths.Same(tab.Path, file));
        await Headless.Until(() => Tab()?.Language?.State == state, $"{Path.GetFileName(file)} to be {state}");
        return Tab()!;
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

    private sealed class Host(MainWindow window, string folder, EditorTab tab) : IFolderTrustHost
    {
        public int Restarts { get; private set; }

        public Avalonia.Controls.Window Owner => window;

        public string? Folder => folder;

        public bool IsInFront => false;

        public GitLimits GitLimits => GitLimits.Default;

        public IEnumerable<EditorTab> Editors => [tab];

        public Nibbles.App.SourceControl.GitJob? GitAtWork => null;

        public void RestartServer(EditorTab restarted) => Restarts++;

        public void TrustChanged()
        {
        }

        public void FolderStands(string folder, bool trusted)
        {
        }

        public void ShowTrustNotice()
        {
        }

        public void ShowNotice(string words)
        {
        }
    }
}
