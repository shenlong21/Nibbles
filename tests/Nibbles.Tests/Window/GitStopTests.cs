using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.History;
using Nibbles.App.FolderTrust;
using Nibbles.App.Shell;
using Nibbles.App.SourceControl;
using Nibbles.Core.Files;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Ui;
using Passenger.Editor;
using Passenger.Text;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Git's limits and its Stop as the window shows them, with a Git that hangs where it is told to
/// (<see cref="FakeGit"/>) and time passed by hand.</summary>
public sealed class GitStopTests
{
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;
    private const string Reached = "The push may already have reached the server.";
    private const string Late = "Git did not answer within 60 seconds.";

    [Fact]
    public Task Stop_in_the_report_bar_ends_a_fetch_and_is_told_in_the_bar() => Run(async held =>
    {
        held.Fake.Tell("hang=fetch");
        held.Option("Fetch");
        int git = await held.Fake.Reached("fetch");

        Assert.Equal("Fetching…", held.Bar);
        Assert.Equal("Fetching…", held.Status.Text);
        Assert.True(held.Status.Working);
        await held.Pictures("git-fetching");

        await held.Rig.Click(held.Offered("Stop")!);
        await Headless.Until(() => held.Bar == "Git was stopped.", "the stop to be told");
        Assert.Null(held.Offered("Stop"));
        Assert.False(held.Status.IsVisible);
        Assert.Equal("Git was stopped.", held.Said);
        Assert.Empty(held.Rig.Window.OwnedWindows);
        Assert.False(Runs(git), "Git went on after the Stop.");
        await held.Pictures("git-stopped");
    });

    [Fact]
    public Task The_status_bar_item_stops_a_push_begun_from_the_menu_which_may_have_reached_the_server() => Run(async held =>
    {
        held.Fake.Tell("hang=push");
        held.Command("Push").Run();
        await held.Fake.Reached("push");
        Assert.Equal("Pushing…", held.Bar);

        await held.Rig.Click(held.Status);
        await Headless.Until(() => held.Bar == "Git was stopped.\n\n" + Reached, "the stop to be told");
        Assert.Equal("Git was stopped. " + Reached, held.Said);
        Assert.Empty(held.Rig.Window.OwnedWindows);
    });

    [Fact]
    public Task Git_Stop_is_greyed_with_why_until_a_pull_runs_and_then_ends_it() => Run(async held =>
    {
        AppAction stop = held.Command("Stop Git");
        Assert.Equal("Git: Stop", stop.Palette);
        Assert.False(stop.Can());
        Assert.Equal("no fetch, pull, push or commit is running", stop.Why);
        Assert.False(MainWindow.Entry(stop).IsEnabled);

        held.Fake.Tell("hang=pull");
        held.Command("Pull").Run();
        await held.Fake.Reached("pull");
        Assert.True(stop.Can());
        Assert.True(MainWindow.Entry(stop).IsEnabled);
        // The branch drop-down offers it too.
        Assert.Contains("Stop Git", ((ISourceControlHost)held.Rig.Window).GitCommands.Select(choice => choice.Name));

        stop.Run();
        await Headless.Until(() => held.Bar == "Git was stopped.", "the stop");
    });

    [Fact]
    public Task A_second_operation_is_refused_saying_what_is_running() => Run(async held =>
    {
        held.Fake.Tell("hang=fetch");
        held.Command("Fetch").Run();
        await held.Fake.Reached("fetch");

        held.Command("Pull").Run();

        Assert.Equal("Git is busy (Fetching): wait for it, or stop it.", held.Said);
        Assert.DoesNotContain(held.Fake.Calls(), call => call.Split('\t').Contains("pull"));
        Assert.Empty(held.Rig.Window.OwnedWindows);
        Assert.Equal("Fetching…", held.Bar);
    });

    [Fact]
    public Task A_stopped_commit_says_Stopping_until_Git_has_gone_and_keeps_its_message_and_ticks() => Run(async held =>
    {
        Rig rig = held.Rig;
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        File.WriteAllText(rig.PathOf("new.txt"), "new\n");
        File.WriteAllText(rig.PathOf("other.txt"), "other\n");
        await Headless.Until(() => held.Box("new.txt") is { Bounds.Height: > 0 }, "the changes to be listed");
        await rig.Click(held.Box("new.txt")!);
        held.Fake.Tell("hang=commit", "gate=reset");
        held.Message.Text = "second";
        held.Message.Focus();
        await rig.Press(PhysicalKey.Enter, RawInputModifiers.Control);
        await held.Fake.Reached("commit");
        Assert.Equal("Committing…", held.Bar);

        held.Command("Stop Git").Run();
        // The index is still being put back.
        await held.Fake.Reached("reset");
        Assert.Equal("Stopping…", held.Bar);
        Assert.Equal("Stopping…", held.Status.Text);
        Assert.Null(held.Offered("Stop"));
        Assert.False(held.Command("Stop Git").Can());
        await held.Pictures("git-stopping");

        held.Fake.Go();
        await Headless.Until(() => held.Bar == "Git was stopped.", "Git to have gone");
        await Headless.Until(() => !held.Rig.Window.ReadingRepository, "the folder to be read again");
        Assert.Equal("second", held.Message.Text);
        Assert.True(held.Box("new.txt")!.IsChecked);
        Assert.False(held.Box("other.txt")!.IsChecked);
        Assert.Equal("first", held.Git("log", "-1", "--format=%s"));
    });

    [Fact]
    public Task A_stopped_Commit_and_Push_does_not_go_on_to_push() => Run(async held =>
    {
        File.WriteAllText(held.Rig.PathOf("a.txt"), "changed\n");
        await Headless.Until(() => held.Box("a.txt") is { Bounds.Height: > 0 }, "the change to be listed");
        held.Message.Text = "second";
        held.Fake.Tell("hang=commit");
        held.Command("Commit and Push…").Run();
        await held.Fake.Reached("commit");

        held.Command("Stop Git").Run();
        await Headless.Until(() => held.Bar == "Git was stopped.", "the stop");
        await Headless.Until(() => !held.Rig.Window.ReadingRepository, "the folder to be read again");

        Assert.DoesNotContain(held.Fake.Calls(), call => call.Split('\t').Contains("push"));
        Assert.Equal("second", held.Message.Text);
    });

    [Fact]
    public Task A_stop_too_late_for_the_commit_does_not_push_and_says_the_commit_was_made() => Run(async held =>
    {
        string ran = Path.Combine(held.Fake.Folder, "ran");
        FakeGit.HoldAfterCommit(held.Rig.PathOf("."), ran);
        File.WriteAllText(held.Rig.PathOf("a.txt"), "changed\n");
        await Headless.Until(() => held.Box("a.txt") is { Bounds.Height: > 0 }, "the change to be listed");
        held.Message.Text = "second";
        held.Command("Commit and Push…").Run();
        await Headless.Until(() => File.Exists(ran), "the commit to be made");

        held.Command("Stop Git").Run();
        await Headless.Until(() => held.Bar == "The commit was already made when Git was stopped. It was not pushed.", "the stop");
        await Headless.Until(() => !held.Rig.Window.ReadingRepository, "the folder to be read again");

        Assert.Equal("second", held.Git("log", "-1", "--format=%s"));
        Assert.True(string.IsNullOrEmpty(held.Message.Text), "The message of a commit that was made is still there.");
        Assert.DoesNotContain(held.Fake.Calls(), call => call.Split('\t').Contains("push"));
        Assert.Empty(held.Rig.Window.OwnedWindows);
    });

    [Fact]
    public Task Commit_and_Push_pushes_what_it_committed_though_another_folder_was_opened_meanwhile() => Run(async held =>
    {
        string other = Directory.CreateDirectory(Path.Combine(held.Fake.Folder, "other")).FullName;
        string first = Path.Combine(other, "first.git"), second = Path.Combine(other, "second.git"), folder = Path.Combine(other, "b");
        FakeGit.Run(other, "init", "-q", "--bare", first);
        FakeGit.Run(other, "init", "-q", "--bare", second);
        FakeGit.Run(other, "init", "-q", "--initial-branch=main", folder);
        FakeGit.Run(folder, "config", "user.name", "Test");
        FakeGit.Run(folder, "config", "user.email", "test@example.invalid");
        FakeGit.Run(folder, "commit", "-q", "--allow-empty", "-m", "not to be sent");
        FakeGit.Run(folder, "remote", "add", "origin", second);
        held.Rig.Owner.Trust.Trust(folder);
        if (held.Git("remote").Length > 0)
        {
            held.Git("remote", "remove", "origin");
        }
        held.Git("remote", "add", "origin", first);
        File.WriteAllText(held.Rig.PathOf("a.txt"), "changed\n");
        await Headless.Until(() => held.Box("a.txt") is { Bounds.Height: > 0 }, "the change to be listed");
        held.Message.Text = "second";
        held.Fake.Tell("gate=commit");
        held.Command("Commit and Push…").Run();
        await held.Fake.Reached("commit");

        held.Rig.Window.OpenFolder(folder);
        await Headless.Until(() => held.Rig.Window.SourceControl.Repository is { } now && Paths.Same(now.Root, folder), "the other folder");
        CheckBox amend = held.Panel.GetVisualDescendants().OfType<CheckBox>().Single(box => Equals(box.Content, "Amend"));
        amend.IsChecked = true;
        held.Fake.Go();
        await Headless.Until(() => File.Exists(Path.Combine(first, "refs", "heads", "main")), "the push");
        await Headless.Until(() => held.Bar is null, "it to end");

        Assert.False(File.Exists(Path.Combine(second, "refs", "heads", "main")), "The other folder's commits were pushed.");
        Assert.True(amend.IsChecked, "What was chosen for the other folder was dropped.");
    });

    [Fact]
    public Task A_stop_that_leaves_a_lock_names_it_in_a_dialog_and_does_not_delete_it() => Run(async held =>
    {
        string left = held.Rig.PathOf(Path.Combine(".git", "index.lock"));
        held.Fake.Tell("hang=fetch", "lock=" + left);
        held.Command("Fetch").Run();
        await held.Fake.Reached("fetch");

        held.Command("Stop Git").Run();
        await Headless.Until(() => held.Rig.Window.OwnedWindows.Count == 1, "the dialog");

        Assert.Contains("index.lock", held.Dialog);
        Assert.Contains("index.lock", held.Bar);
        Assert.True(File.Exists(left), "The lock was deleted.");
        held.Rig.Window.OwnedWindows[0].Close();
        File.Delete(left);
    });

    [Fact]
    public Task A_change_past_its_limit_is_said_where_it_was_begun() => Run(async held =>
    {
        held.Fake.Tell("hang=push");
        held.Option("Push");
        await held.Fake.Reached("push");
        held.Time.Pass(TimeSpan.FromMinutes(10));
        await Headless.Until(() => held.Bar == "Git did not finish within 10 minutes, and was ended.\n\n" + Reached, "the bar to say it");
        Assert.Empty(held.Rig.Window.OwnedWindows);

        held.Fake.Tell("hang=fetch");
        held.Command("Fetch").Run();
        await held.Fake.Reached("fetch");
        held.Time.Pass(TimeSpan.FromMinutes(10));
        await Headless.Until(() => held.Rig.Window.OwnedWindows.Count == 1, "the dialog");
        Assert.Contains("did not finish within 10 minutes", held.Dialog);
        held.Rig.Window.OwnedWindows[0].Close();
    });

    [Fact]
    public Task A_read_that_is_ended_keeps_what_was_shown_and_offers_Try_Again() => Run(async held =>
    {
        Rig rig = held.Rig;
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await Headless.Until(() => held.Row("a.txt") is { Bounds.Height: > 0 } && rig.Editor.ChangeMarks.Count == 1, "the change");

        held.Fake.Tell("hang=status");
        held.Refresh();
        await held.Fake.Reached("status");
        await held.RunOut(() => held.Bar == Late, "the bar to say it");

        Assert.NotNull(held.Row("a.txt"));
        Assert.Single(rig.Editor.ChangeMarks);
        Assert.NotNull(held.Offered("Try Again"));
        await held.Pictures("git-late-kept");

        File.WriteAllText(rig.PathOf("new.txt"), "new\n");
        held.Fake.Tell();
        await held.TryAgain();
        await Headless.Until(() => held.Bar is null && held.Row("new.txt") is not null, "it to be read");
    });

    [Theory]
    [InlineData("status")]
    [InlineData("rev-parse")]
    public Task With_nothing_read_the_panel_says_Git_was_too_slow_and_never_that_there_is_no_repository(string command) => Run(async held =>
    {
        held.Fake.Tell("hang=" + command);
        held.Reopen();
        await held.Fake.Reached(command);
        await held.RunOut(() => held.Empty.Contains(Late, StringComparison.Ordinal), "the panel to say it");

        Assert.DoesNotContain("not in a Git repository", held.Empty);
        Assert.Null(held.Bar);
        await held.Pictures("git-late-empty-" + command);

        held.Fake.Tell();
        await held.TryAgain();
        await Headless.Until(() => held.Empty.Contains("No changes", StringComparison.Ordinal), "it to be read");
    }, open: false);

    [Fact]
    public Task The_branch_list_says_Git_was_too_slow_and_offers_to_try_again() => Run(async held =>
    {
        held.Fake.Tell("hang=for-each-ref");
        held.Command("Branches…").Run();
        await held.Fake.Reached("for-each-ref");
        await held.RunOut(() => held.Shown(Late), "the list to say it");
        Assert.True(held.Shown("Try Again"));
        held.Rig.Shot("git-late-branches");
    });

    [Fact]
    public Task A_diff_already_shown_stays_under_why_it_could_not_be_read_again() => Run(async held =>
    {
        Rig rig = held.Rig;
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await Headless.Until(() => held.Row("a.txt") is { Bounds.Height: > 0 }, "the change");
        await rig.Click(held.Row("a.txt")!);
        await Headless.Until(() => held.Diff?.Text.Contains("changed", StringComparison.Ordinal) == true, "the diff");

        held.Fake.Tell("hang=diff");
        held.Refresh();
        await held.Fake.Reached("diff");
        await held.RunOut(() => held.Shown(Late), "the diff to say it");
        Assert.Contains("changed", held.Diff!.Text);
        rig.Shot("git-late-diff");
    });

    [Fact]
    public Task The_History_window_says_Git_was_too_slow_over_the_commits_it_had_and_in_place_of_none() => Run(async held =>
    {
        Rig rig = held.Rig;
        held.Fake.Tell("hang=log");
        rig.Window.Tools.Show(ToolWindowIds.History);
        await Headless.Until(() => Tab(rig.Find<HistoryView>(), "Git") is { Bounds.Height: > 0 }, "the history window");
        await rig.Click(Tab(rig.Find<HistoryView>(), "Git")!);
        await held.Fake.Reached("log");
        await held.RunOut(() => held.Shown(Late), "the window to say it");
        Assert.NotNull(held.Offered("Try Again"));
        rig.Shot("git-late-history-none");

        held.Fake.Tell();
        await held.TryAgain();
        await Headless.Until(() => held.Shown("first") && !held.Shown(Late), "the commits");

        held.Fake.Tell("hang=log");
        held.Refresh();
        await held.Fake.Reached("log");
        await held.RunOut(() => held.Shown(Late), "the window to say it");
        Assert.True(held.Shown("first"), "The commits listed were taken away.");
        rig.Shot("git-late-history-kept");
    });

    [Fact]
    public Task A_stash_whose_files_were_not_read_in_time_is_read_again_when_opened() => Run(async held =>
    {
        Rig rig = held.Rig;
        File.WriteAllText(rig.PathOf("a.txt"), "put away\n");
        held.Git("stash", "push", "-q", "-m", "half done");
        await Headless.Until(() => Tab(held.Panel, "Stashes 1") is { Bounds.Height: > 0 }, "the stash");
        await rig.Click(Tab(held.Panel, "Stashes 1")!);
        await Headless.Until(() => held.Row("half done") is { Bounds.Height: > 0 }, "the stash listed");
        held.Fake.Tell("hang=diff");
        await held.ClickRow("half done");
        await held.Fake.Reached("diff");
        await held.RunOut(() => held.Bar == Late, "the bar to say it");

        held.Fake.Tell();
        await held.ClickRow("half done");
        await Headless.Until(() => held.Row("a.txt") is not null, "its file, read this time");
    });

    [Fact]
    public Task The_earlier_messages_and_Amend_say_when_Git_was_too_slow() => Run(async held =>
    {
        File.WriteAllText(held.Rig.PathOf("a.txt"), "changed\n");
        await Headless.Until(() => held.Box("a.txt") is { Bounds.Height: > 0 }, "the change");
        Button earlier = held.Panel.GetVisualDescendants().OfType<Button>()
            .Single(button => button.Content is PathIcon icon && icon.Data == Icons.Get(IconKeys.History));
        held.Fake.Tell("hang=log");
        await held.Rig.Click(earlier);
        await held.Fake.Reached("log");
        await held.RunOut(() => held.Menu(Late) is { IsEnabled: false }, "the menu to say it");
        await held.Rig.Press(PhysicalKey.Escape);

        held.Fake.Tell("hang=log");
        CheckBox amend = held.Panel.GetVisualDescendants().OfType<CheckBox>().Single(box => Equals(box.Content, "Amend"));
        amend.IsChecked = true;
        await held.Fake.Reached("log");
        await held.RunOut(() => held.Bar == Late, "the bar to say it");
    });

    [Fact]
    public Task Discarding_the_change_at_the_caret_says_when_Git_was_too_slow_and_keeps_the_marks() => Run(async held =>
    {
        Rig rig = held.Rig;
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await Headless.Until(() => rig.Text == "changed\n" && rig.Editor.ChangeMarks.Count == 1, "the mark");
        held.Fake.Tell("hang=diff");

        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control | RawInputModifiers.Alt);
        await held.Fake.Reached("diff");
        await held.RunOut(() => held.Said == "Git: " + Late, "the status bar to say it");
        Assert.Single(rig.Editor.ChangeMarks);
        Assert.Equal("changed\n", rig.Text);

        // Reading the folder again reads the marks again, which is too slow as well.
        held.Fake.Tell("hang=diff");
        held.Refresh();
        await held.Fake.Reached("diff");
        await held.RunOut(() => true, "the read to end");
        Assert.Single(rig.Editor.ChangeMarks);
    });

    /// <summary>With Git held at its diff no mark can come from it.</summary>
    [Fact]
    public Task Lines_are_marked_as_they_are_typed_without_Git() => Run(async held =>
    {
        Rig rig = held.Rig;
        EditorTab tab = ((ISourceControlHost)rig.Window).ActiveEditor!;
        await Headless.Until(() => tab.FollowsStaged, "the staged lines to be known");
        held.Fake.Tell("hang=diff");

        tab.Editor.ApplyEdits([new TextEdit(3, 0, "!\ntwo\nthree")]);
        await Headless.Until(() => Marks(rig) == "Modified 0+3", "the lines typed to be marked");
        rig.Shot("git-marks-typed");
        tab.Editor.ApplyEdits([new TextEdit(3, 1, string.Empty)]);
        await Headless.Until(() => Marks(rig) == "Added 1+2", "the first line to be as it was");
        tab.Editor.ApplyEdits([new TextEdit(0, tab.Editor.Text.Length, string.Empty)]);
        await Headless.Until(() => Marks(rig) == "Deleted 0+0", "the removed line to be marked");
        tab.Editor.ApplyEdits([new TextEdit(0, 0, "one\n")]);
        await Headless.Until(() => Marks(rig).Length == 0, "no mark");
    });

    [Fact]
    public Task Lines_staged_are_no_longer_marked_and_the_next_ones_are() => Run(async held =>
    {
        Rig rig = held.Rig;
        EditorTab tab = ((ISourceControlHost)rig.Window).ActiveEditor!;
        await Headless.Until(() => tab.FollowsStaged, "the staged lines to be known");
        tab.Editor.ApplyEdits([new TextEdit(4, 0, "two\n")]);
        await Headless.Until(() => Marks(rig) == "Added 1+1", "the line typed to be marked");

        tab.Save();
        held.Git("add", "a.txt");
        held.Refresh();
        await Headless.Until(() => Marks(rig).Length == 0, "the staged line to be marked no more");

        tab.Editor.ApplyEdits([new TextEdit(8, 0, "three\n")]);
        await Headless.Until(() => Marks(rig) == "Added 2+1", "the next line to be marked");
    });

    [Fact]
    public Task A_file_Git_does_not_keep_is_never_marked() => Run(async held =>
    {
        Rig rig = held.Rig;
        EditorTab tab = ((ISourceControlHost)rig.Window).ActiveEditor!;
        await Headless.Until(() => tab.FollowsStaged, "the staged lines to be known");

        held.Git("rm", "-q", "--cached", "a.txt");
        held.Refresh();
        await Headless.Until(() => !tab.FollowsStaged, "the file to be let go");
        tab.Editor.ApplyEdits([new TextEdit(0, 0, "zero\n")]);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.Empty(Marks(rig));
    });

    /// <summary>With Git held at its diff, only the comparison can mark the text read again.</summary>
    [Fact]
    public Task A_file_read_again_is_marked_as_it_is_now() => Run(async held =>
    {
        Rig rig = held.Rig;
        EditorTab tab = ((ISourceControlHost)rig.Window).ActiveEditor!;
        await Headless.Until(() => tab.FollowsStaged, "the staged lines to be known");
        held.Fake.Tell("hang=diff");
        tab.Editor.ApplyEdits([new TextEdit(0, 0, "typed\n")]);
        await Headless.Until(() => Marks(rig) == "Added 0+1", "the line typed to be marked");

        File.WriteAllText(rig.PathOf("a.txt"), "one\ntwo\n");
        tab.Reload();

        await Headless.Until(() => rig.Text == "one\ntwo\n" && Marks(rig) == "Added 1+1", "the other program's line to be marked");
    });

    [Fact]
    public Task A_file_that_is_no_text_to_Git_any_more_keeps_no_old_mark() => Run(async held =>
    {
        Rig rig = held.Rig;
        EditorTab tab = ((ISourceControlHost)rig.Window).ActiveEditor!;
        await Headless.Until(() => tab.FollowsStaged, "the staged lines to be known");
        tab.Editor.ApplyEdits([new TextEdit(0, 0, "typed\n")]);
        await Headless.Until(() => Marks(rig) == "Added 0+1", "the line typed to be marked");

        tab.SaveAs(TextFile.Encodings[2]);
        held.Git("add", "a.txt");
        held.Refresh();

        await Headless.Until(() => Marks(rig).Length == 0 && !tab.FollowsStaged, "its mark to go");
    });

    [Fact]
    public Task A_change_is_not_put_back_in_a_text_edited_while_Git_was_asked() => Run(async held =>
    {
        Rig rig = held.Rig;
        EditorTab tab = ((ISourceControlHost)rig.Window).ActiveEditor!;
        await Headless.Until(() => tab.FollowsStaged, "the staged lines to be known");
        tab.Editor.ApplyEdits([new TextEdit(0, 3, "1")]);
        await Headless.Until(() => Marks(rig) == "Modified 0+1", "the change to be marked");
        held.Fake.Tell("gate=diff");

        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control | RawInputModifiers.Alt);
        await held.Fake.Reached("diff");
        tab.Editor.ApplyEdits([new TextEdit(0, 0, "a\nb\n")]);
        held.Fake.Go();

        await Headless.Until(() => held.Said?.StartsWith("The text was edited meanwhile", StringComparison.Ordinal) == true, "why to be said");
        Assert.Equal("a\nb\n1\n", rig.Text);
    });

    [Fact]
    public Task An_untrusted_folder_with_a_repository_starts_no_Git() => Headless.Run(async () =>
    {
        string fakes = Directory.CreateTempSubdirectory("nibbles-fakegit-").FullName;
        using Rig rig = await Rig.Open("a.txt", "one\n", trusted: false);
        string folder = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        FakeGit.Run(folder, "init", "-q", "--initial-branch=main");
        FakeGit fake = new(fakes);
        GitLimits limits = new() { SearchPath = fake.Folder };
        string calls = Path.Combine(fake.Folder, "git.calls");
        rig.Window.SourceControl.Limits = limits;

        // A window that opens on it, given the fake before what it reads from the disk has come back.
        MainWindow window = rig.Another(folder);
        window.SourceControl.Limits = limits;
        await Read(window);
        await rig.Press(PhysicalKey.G, CtrlShift);
        File.WriteAllText(rig.PathOf("new.txt"), "new\n");
        rig.Editor.ApplyEdits([new TextEdit(0, 0, "two\n")]);
        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromSeconds(1));
        rig.Window.SourceControl.Read();
        await Read(rig.Window);

        Assert.False(File.Exists(calls), File.Exists(calls) ? "Git was started: " + string.Join("; ", fake.Calls()) : null);
        Assert.Null(rig.Window.SourceControl.Repository);

        // The one thing the branch button offers asks, and put off it starts nothing.
        rig.Window.Commands.Single(action => action.Name == "Branches…").Run();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => rig.Window.OwnedWindows.OfType<TrustDialog>().Any(), "the question");
        rig.Window.OwnedWindows.OfType<TrustDialog>().Single().Close();
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.False(File.Exists(calls), "Git was started in an untrusted folder.");
        rig.Shot("git-untrusted");

        // Trusted, it shows at the next read; taken back, the next read lets it go and starts nothing.
        rig.Owner.Trust.Trust(folder);
        rig.Window.SourceControl.Read();
        await Headless.Until(() => rig.Window.SourceControl.Status is not null, "the repository");
        await Read(rig.Window);
        await Read(window);
        rig.Owner.Trust.TakeBack(folder);
        int started = fake.Calls().Length;
        rig.Window.SourceControl.Read();
        await Read(rig.Window);
        Assert.Null(rig.Window.SourceControl.Repository);
        Assert.Equal(started, fake.Calls().Length);

        static Task Read(MainWindow window) => Headless.Until(() => !window.ReadingRepository, "the folder to be read");
    });

    private static string Marks(Rig rig) => string.Join(", ", rig.Editor.ChangeMarks.Select(mark => $"{mark.Kind} {mark.Line}+{mark.Count}"));

    [Fact]
    public Task Closing_the_window_while_Git_runs_reads_nothing_after_and_asks_nothing() => Run(async held =>
    {
        held.Fake.Tell("hang=fetch");
        held.Command("Fetch").Run();
        int git = await held.Fake.Reached("fetch");
        await Headless.Until(() => !held.Rig.Window.ReadingRepository, "the reading to end");

        held.Rig.Window.Close();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        int calls = held.Fake.Calls().Length;
        held.Time.Pass(TimeSpan.FromMinutes(10));
        await Headless.Until(() => !Runs(git), "Git to be ended");
        await Headless.Pass(TimeSpan.FromMilliseconds(500));

        Assert.DoesNotContain(held.Fake.Calls().Skip(calls), call => call.Split('\t').Contains("status"));
        Assert.Empty(held.Rig.Window.OwnedWindows);
    });

    private static bool Runs(int id)
    {
        try
        {
            using Process process = Process.GetProcessById(id);
            return !process.HasExited;
        }
        catch (Exception failed) when (failed is ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    private static ToggleButton? Tab(Control? view, string title) => view?.GetVisualDescendants().OfType<ToggleButton>()
        .FirstOrDefault(tab => tab.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == title));

    private static Task Run(Func<Held, Task> test, bool open = true) => Headless.Run(async () =>
    {
        using Held held = await Held.Start(open);
        await test(held);
    });

    /// <summary>A window on a repository of one commit, its Source Control open, worked by a Git that does as told and a clock
    /// that stands still.</summary>
    private sealed class Held : IDisposable
    {
        private readonly string fakes = Directory.CreateTempSubdirectory("nibbles-fakegit-").FullName;

        private Held(Rig rig)
        {
            Rig = rig;
            Fake = new FakeGit(fakes);
        }

        public Rig Rig { get; }

        public FakeGit Fake { get; }

        public HeldTime Time { get; } = new();

        public GitPanel Panel => Rig.Window.GetVisualDescendants().OfType<GitPanel>().Single();

        /// <param name="open">Whether the repository is read by the fake before the test begins; if not, the panel has read
        /// nothing by it yet.</param>
        public static async Task<Held> Start(bool open)
        {
            // With nothing to be read, the folder is no repository until the test makes the fake hang on it.
            Rig rig = await Rig.Open("a.txt", "one\n");
            Held held = new(rig);
            await rig.Press(PhysicalKey.G, CtrlShift);
            await Headless.Until(() => !rig.Window.ReadingRepository, "the folder to be read");
            held.Git("init", "-q", "--initial-branch=main");
            foreach ((string key, string value) in new[] { ("user.name", "Test"), ("user.email", "test@example.invalid"), ("core.autocrlf", "false"), ("commit.gpgsign", "false") })
            {
                held.Git("config", key, value);
            }
            held.Git("add", "a.txt");
            held.Git("commit", "-q", "-m", "first");
            if (open)
            {
                held.Reopen();
                await Headless.Until(() => !rig.Window.ReadingRepository && held.Empty.Contains("No changes", StringComparison.Ordinal), "the repository");
            }
            return held;
        }

        /// <summary>Has source control take this Git and this clock, and open the repository again.</summary>
        public void Reopen()
        {
            Rig.Window.SourceControl.Limits = new GitLimits { Clock = Time, SearchPath = Fake.Folder };
            Refresh();
        }

        public void Refresh() => Rig.Window.SourceControl.Read();

        /// <summary>Passes a minute at a time until the window has nothing left waiting on the fake and shows
        /// <paramref name="holds"/>: the folder's watcher may have asked for another read meanwhile, or another command of
        /// the same kind (an editor's marks) been the first to hang.</summary>
        public Task RunOut(Func<bool> holds, string what) => Headless.Until(() =>
        {
            if (holds() && !Rig.Window.ReadingRepository)
            {
                return true;
            }
            Time.Pass(TimeSpan.FromSeconds(60));
            return false;
        }, what);

        /// <summary>Clicks Try Again, once a read the folder's watcher began while the fake still hung has run out: with the clock
        /// held it would never end, and the click would wait for it.</summary>
        public async Task TryAgain()
        {
            await RunOut(() => Offered("Try Again") is not null, "Try Again");
            await Rig.Click(Offered("Try Again")!);
        }

        public string Git(params string[] arguments)
        {
            ProcessStartInfo start = new("git", arguments)
            {
                WorkingDirectory = Path.GetDirectoryName(Rig.PathOf("a.txt")),
                RedirectStandardOutput = true,
            };
            using Process process = Process.Start(start)!;
            string said = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return said.Replace("\r\n", "\n").TrimEnd('\n');
        }

        /// <summary>What the panel's report bar says, or null while it is not there.</summary>
        public string? Bar => Panel.GetVisualDescendants().OfType<PanelNotice>().Single() is { IsEffectivelyVisible: true } notice
            ? notice.GetVisualDescendants().OfType<SelectableTextBlock>().Single().Text : null;

        /// <summary>The words of the empty states shown in the panel.</summary>
        public string Empty => string.Join(' ', Panel.GetVisualDescendants().OfType<EmptyState>().Where(state => state.IsEffectivelyVisible)
            .SelectMany(state => state.GetVisualDescendants().OfType<TextBlock>()).Select(text => text.Text));

        public StatusItem Status => Rig.Window.GetVisualDescendants().OfType<StatusItem>().Single(item => item.Name == "gitJob");

        public string? Said => Rig.Window.GetVisualDescendants().OfType<StatusBar>().Single().Said;

        public TextBox Message => Panel.GetVisualDescendants().OfType<TextBox>().Single();

        public CodeEditor? Diff => Rig.Window.GetVisualDescendants().OfType<CodeEditor>().FirstOrDefault(editor => editor.IsEffectivelyVisible);

        public string Dialog => string.Join(' ', Rig.Window.OwnedWindows.Single().GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text));

        public bool Shown(string words) => Rig.Window.GetVisualDescendants().OfType<TextBlock>()
            .Any(text => text.IsEffectivelyVisible && text.Text == words);

        public MenuItem? Menu(string words) => Rig.Window.GetVisualDescendants().OfType<MenuItem>()
            .FirstOrDefault(item => item.IsEffectivelyVisible && AutomationProperties.GetName(item) == words);

        public Button? Offered(string words) => Rig.Window.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => Equals(button.Content, words) && button.IsEffectivelyVisible);

        public ListBoxItem? Row(string name) => Panel.GetVisualDescendants().OfType<ListBoxItem>()
            .FirstOrDefault(item => item.IsEffectivelyVisible && item.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == name));

        /// <summary>Clicks a row once it is laid out: a read that ended just now lists the rows anew.</summary>
        public async Task ClickRow(string name)
        {
            await Headless.Until(() => Row(name) is { Bounds.Height: > 0 } row && row.TranslatePoint(default, Rig.Window) is not null, name);
            await Rig.Click(Row(name)!);
        }

        public CheckBox? Box(string name) => Row(name)?.GetVisualDescendants().OfType<CheckBox>().SingleOrDefault();

        public AppAction Command(string name) => Rig.Window.Commands.Single(action => action.Name == name);

        /// <summary>Chooses one of the panel's own items in its Options menu.</summary>
        public void Option(string name) => Panel.OptionItems().OfType<MenuItem>().Single(item => AutomationProperties.GetName(item) == name)
            .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        /// <summary>A picture in the side's first width, and one in a narrow side.</summary>
        public async Task Pictures(string name)
        {
            double width = Rig.Window.Tools.SideWidth;
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Rig.Shot(name);
            Rig.Window.Tools.SideWidth = 200;
            await Headless.Pass(TimeSpan.FromMilliseconds(150));
            Rig.Shot(name + "-narrow");
            Rig.Window.Tools.SideWidth = width;
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
        }

        public void Dispose()
        {
            // Whatever is still held is ended before its folder goes.
            Fake.Tell();
            Time.Pass(TimeSpan.FromHours(1));
            Rig.Dispose();
            try
            {
                FakeGit.Remove(fakes);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
            {
                // A process just ended may hold it a moment longer; it is a temporary folder.
            }
        }
    }
}
