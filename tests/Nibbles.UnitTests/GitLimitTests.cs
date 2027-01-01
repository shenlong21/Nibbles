using Nibbles.Core.Files;
using Nibbles.Core.Programs;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Trust;
using Nibbles.Tests;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Git's limits and its stop: a real repository, worked through a Git that waits where it is told to
/// (<see cref="FakeGit"/>), with the time passed by hand.</summary>
public sealed class GitLimitTests : IAsyncLifetime
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-limits-").FullName;
    private readonly HeldTime time = new();
    private readonly TrustedFolders trust = Trusting.Folders();
    private FakeGit fake = null!;
    private Git git = null!;

    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    private string Work => Path.Combine(folder, "work");

    private TrustGrant Grant(string at) => trust.Trust(at);

    private string Changed => Path.Combine(Work, "a.txt");

    private GitLimits Limits => new() { Clock = time, SearchPath = fake.Folder };

    public async Task InitializeAsync()
    {
        FakeGit.Run(folder, "init", "-q", "--initial-branch=main", "work");
        foreach ((string key, string value) in new[] { ("user.name", "Test"), ("user.email", "test@example.invalid"), ("core.autocrlf", "false"), ("commit.gpgsign", "false") })
        {
            FakeGit.Run(Work, "config", key, value);
        }
        File.WriteAllText(Changed, "one\n");
        FakeGit.Run(Work, "add", "a.txt");
        FakeGit.Run(Work, "commit", "-q", "-m", "first");
        FakeGit.Run(Work, "branch", "other");
        File.WriteAllText(Changed, "stashed\n");
        FakeGit.Run(Work, "stash", "push", "-q");
        fake = new FakeGit(Path.Combine(folder, "fake"));
        git = (await Git.OpenAsync(Grant(Work), Limits))!;
    }

    public Task DisposeAsync()
    {
        FakeGit.Remove(folder);
        return Task.CompletedTask;
    }

    /// <summary>The ended command's exception. One that is not ended fails the test here, rather than holding it for ever.</summary>
    private static Task<GitEndedException> Ended(Task running) =>
        Assert.ThrowsAsync<GitEndedException>(() => running.WaitAsync(TimeSpan.FromSeconds(30)));

    [Fact]
    public async Task What_Git_starts_in_turn_is_not_looked_for_in_the_open_folder_inside_the_repository()
    {
        string open = Directory.CreateDirectory(Path.Combine(Work, "open")).FullName;
        using (OnThePath.With(open))
        {
            Git inside = (await Git.OpenAsync(Grant(open), Limits))!;
            Assert.DoesNotContain(open, fake.Searched(), Paths.Comparer);

            await inside.StatusAsync();
        }

        Assert.DoesNotContain(open, fake.Searched(), Paths.Comparer);
        Assert.NotEmpty(fake.Searched());
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task A_commit_ended_after_it_was_made_says_that_it_was_made(bool stopped, bool ticked)
    {
        string ran = Path.Combine(folder, "ran");
        FakeGit.HoldAfterCommit(Work, ran);
        File.WriteAllText(Changed, "two\n");
        FakeGit.Run(Work, "add", "a.txt");
        using CancellationTokenSource stop = new();

        Task running = ticked
            ? git.CommitFilesAsync([new GitChange("a.txt", 'M')], "second", cancel: stop.Token)
            : git.CommitAsync("second", cancel: stop.Token);
        await Task.Run(() => Fake.Until(() => File.Exists(ran), "the hook"));
        if (stopped)
        {
            stop.Cancel();
        }
        else
        {
            time.Pass(10 * Minute);
        }

        GitEndedException ended = await Ended(running);
        Assert.True(ended.Committed);
        Assert.StartsWith(stopped ? "Git was stopped. The commit had already been made."
            : "Git did not finish within 10 minutes, and was ended. The commit had already been made.", ended.Message);
        Assert.Equal("second", (await git.MessagesAsync(1))[0]);
    }

    [Fact]
    public async Task An_amend_ended_after_it_was_made_says_that_it_was_made()
    {
        string ran = Path.Combine(folder, "ran");
        FakeGit.HoldAfterCommit(Work, ran);
        using CancellationTokenSource stop = new();

        Task running = git.CommitAsync("first, said better", amend: true, cancel: stop.Token);
        await Task.Run(() => Fake.Until(() => File.Exists(ran), "the hook"));
        stop.Cancel();

        Assert.True((await Ended(running)).Committed);
    }

    [Fact]
    public async Task A_first_commit_ended_after_it_was_made_says_that_it_was_made()
    {
        string begun = Path.Combine(folder, "begun"), ran = Path.Combine(folder, "ran");
        FakeGit.Run(folder, "init", "-q", "--initial-branch=main", begun);
        FakeGit.Run(begun, "config", "user.name", "Test");
        FakeGit.Run(begun, "config", "user.email", "test@example.invalid");
        FakeGit.Run(begun, "config", "commit.gpgsign", "false");
        File.WriteAllText(Path.Combine(begun, "a.txt"), "one\n");
        FakeGit.Run(begun, "add", "a.txt");
        FakeGit.HoldAfterCommit(begun, ran);
        Git empty = (await Git.OpenAsync(Grant(begun), Limits))!;
        using CancellationTokenSource stop = new();

        Task running = empty.CommitAsync("the first", cancel: stop.Token);
        await Task.Run(() => Fake.Until(() => File.Exists(ran), "the hook"));
        stop.Cancel();

        Assert.True((await Ended(running)).Committed);
    }

    /// <summary>A branch that stands one commit on, as this one would; and one with the same message, further on.</summary>
    [Theory]
    [InlineData(false, "theirs")]
    [InlineData(false, "between", "second")]
    [InlineData(true, "second")]
    public async Task A_branch_switched_to_while_a_commit_ran_is_not_told_as_the_commit(bool amend, params string[] theirs)
    {
        FakeGit.Run(Work, "switch", "-q", "-c", "elsewhere");
        foreach (string message in theirs)
        {
            FakeGit.Run(Work, "commit", "-q", "--allow-empty", "-m", message);
        }
        FakeGit.Run(Work, "switch", "-q", "main");
        string begun = Path.Combine(folder, "begun");
        FakeGit.HoldBeforeCommit(Work, begun);
        File.WriteAllText(Changed, "two\n");
        FakeGit.Run(Work, "add", "a.txt");
        using CancellationTokenSource stop = new();

        Task running = git.CommitAsync("second", amend, cancel: stop.Token);
        await Task.Run(() => Fake.Until(() => File.Exists(begun), "the hook"));
        FakeGit.Run(Work, "symbolic-ref", "HEAD", "refs/heads/elsewhere");
        stop.Cancel();

        Assert.False((await Ended(running)).Committed, "A commit that was not made was told as made.");
    }

    public static TheoryData<string> Looking => ["rev-parse", "status", "log messages", "log history", "stash", "ls-tree", "for-each-ref", "diff", "ls-files", "show"];

    [Theory]
    [MemberData(nameof(Looking))]
    public async Task A_command_that_only_looks_is_ended_after_60_seconds_and_says_so(string command)
    {
        GitStash stash = (await git.StashesAsync())[0];
        GitCommit commit = (await git.FileHistoryAsync(Changed, 1))[0];
        fake.Tell($"hang={command.Split(' ')[0]}");

        Task running = command switch
        {
            "rev-parse" => Git.OpenAsync(Grant(Work), Limits),
            "status" => git.StatusAsync(),
            "log messages" => git.MessagesAsync(5),
            "log history" => git.FileHistoryAsync(Changed, 5),
            "stash" => git.StashesAsync(),
            "ls-tree" => git.StashFilesAsync(stash),
            "for-each-ref" => git.BranchesAsync(),
            "diff" or "ls-files" => git.FileDiffAsync(Changed),
            _ => git.TextAtAsync(commit),
        };
        await fake.Reached(command.Split(' ')[0]);
        time.Pass(TimeSpan.FromSeconds(60));

        // Not read as "there is nothing there": no repository, no messages, no history, no files.
        GitEndedException ended = await Ended(running);
        Assert.Equal((ChildEnd.TookTooLong, TimeSpan.FromSeconds(60)), (ended.Why, ended.Limit));
        Assert.Equal("Git did not answer within 60 seconds.", ended.Message);
        Assert.Empty(ended.Locks);
    }

    public static TheoryData<string> Changing =>
    [
        "add", "add all", "reset", "reset all", "restore", "commit", "commit files", "fetch", "pull", "push", "stash push",
        "stash apply", "stash pop", "stash drop", "switch", "switch track", "switch create", "merge", "branch", "init",
    ];

    [Theory]
    [MemberData(nameof(Changing))]
    public async Task A_command_that_changes_something_is_ended_after_10_minutes(string command)
    {
        GitStash stash = (await git.StashesAsync())[0];
        GitStatus status = await git.StatusAsync();
        File.WriteAllText(Changed, "two\n");
        GitChange change = new("a.txt", 'M');
        // "commit files" is its add here: the commit after it has the test of the one limit.
        string first = command == "commit files" ? "add" : command.Split(' ')[0];
        fake.Tell($"hang={first}");

        Task running = command switch
        {
            "add" => git.StageAsync(change),
            "add all" => git.StageAllAsync(),
            "reset" => git.UnstageAsync(change),
            "reset all" => git.UnstageAllAsync(),
            "restore" => git.DiscardAsync([change]),
            "commit" => git.CommitAsync("second"),
            "commit files" => git.CommitFilesAsync([change], "second"),
            "fetch" => git.FetchAsync(),
            "pull" => git.PullAsync(),
            "push" => git.PushAsync(status),
            "stash push" => git.StashAsync("kept"),
            "stash apply" => git.ApplyAsync(stash),
            "stash pop" => git.PopAsync(stash),
            "stash drop" => git.DropAsync(stash),
            "switch" => git.SwitchAsync("other"),
            "switch track" => git.TrackAsync("origin/other"),
            "switch create" => git.CreateBranchAsync("new"),
            "merge" => git.MergeAsync("other"),
            "branch" => git.DeleteBranchAsync("other", lose: false),
            _ => Git.InitAsync(Grant(Path.Combine(folder, "work")), Limits),
        };
        await fake.Reached(first);
        time.Pass(Minute);
        Assert.False(running.IsCompleted, "A change ran under the limit of a look.");
        time.Pass(9 * Minute);

        GitEndedException ended = await Ended(running);
        Assert.Equal((ChildEnd.TookTooLong, 10 * Minute), (ended.Why, ended.Limit));
        Assert.Equal("Git did not finish within 10 minutes, and was ended.", ended.Message);
    }

    [Theory]
    [InlineData("status", 59)]
    [InlineData("add", 599)]
    public async Task A_command_is_not_ended_before_its_limit(string command, int seconds)
    {
        fake.Tell($"gate={command}");

        Task running = command == "status" ? git.StatusAsync() : git.StageAllAsync();
        await fake.Reached(command);
        time.Pass(seconds * Second);
        fake.Go();

        await running;
    }

    [Theory]
    [InlineData("stash", "list", true)]
    [InlineData("stash", "push", false)]
    [InlineData("stash", "drop", false)]
    [InlineData("status", "", true)]
    [InlineData("branch", "-d", false)]
    [InlineData("commit", "", false)]
    [InlineData("fetch", "", false)]
    [InlineData("gc", "", false)]
    public void Only_the_commands_on_the_list_are_run_as_a_look(string command, string then, bool looks) =>
        Assert.Equal(looks, Git.Looks(command, then));

    [Theory]
    [InlineData("fetch")]
    [InlineData("pull")]
    [InlineData("push")]
    [InlineData("commit")]
    public async Task A_stop_ends_the_command_and_what_it_started(string command)
    {
        GitStatus status = await git.StatusAsync();
        File.WriteAllText(Changed, "two\n");
        FakeGit.Run(Work, "add", "a.txt");
        fake.Tell($"hang={command}");
        using CancellationTokenSource stop = new();

        Task running = command switch
        {
            "fetch" => git.FetchAsync(stop.Token),
            "pull" => git.PullAsync(stop.Token),
            "push" => git.PushAsync(status, stop.Token),
            _ => git.CommitAsync("second", cancel: stop.Token),
        };
        int id = await fake.Reached(command);
        stop.Cancel();

        GitEndedException ended = await Ended(running);
        Assert.Equal(ChildEnd.Cancelled, ended.Why);
        Assert.Equal("Git was stopped.", ended.Message);
        Assert.False(Fake.Runs(id), "Git went on after the stop.");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_index_is_put_back_after_a_commit_of_ticked_files_is_ended(bool stopped)
    {
        File.WriteAllText(Changed, "two\n");
        File.WriteAllText(Path.Combine(Work, "new.txt"), "new\n");
        GitStatus before = await git.StatusAsync();
        fake.Tell("hang=commit");
        using CancellationTokenSource stop = new();

        Task running = git.CommitFilesAsync(before.Unstaged, "second", cancel: stop.Token);
        await fake.Reached("commit");
        if (stopped)
        {
            stop.Cancel();
        }
        else
        {
            time.Pass(10 * Minute);
        }

        GitEndedException ended = await Ended(running);
        Assert.Equal(stopped ? ChildEnd.Cancelled : ChildEnd.TookTooLong, ended.Why);
        GitStatus after = await git.StatusAsync();
        Assert.Empty(after.Staged);
        Assert.Equal(before.Unstaged, after.Unstaged);
    }

    [Fact]
    public async Task The_add_and_the_commit_of_ticked_files_have_one_limit_between_them()
    {
        File.WriteAllText(Changed, "two\n");
        fake.Tell("gate=add", "hang=commit");

        Task running = git.CommitFilesAsync([new GitChange("a.txt", 'M')], "second");
        await fake.Reached("add");
        time.Pass(9 * Minute);
        fake.Go();
        await fake.Reached("commit");
        time.Pass(Minute);

        GitEndedException ended = await Ended(running);
        Assert.Equal(ChildEnd.TookTooLong, ended.Why);
    }

    [Theory]
    [InlineData("fail=reset")]
    [InlineData("hang=reset")]
    public async Task Why_the_commit_was_ended_is_said_where_putting_the_index_back_fails_too(string reset)
    {
        File.WriteAllText(Changed, "two\n");
        fake.Tell("hang=commit", reset);
        using CancellationTokenSource stop = new();

        Task running = git.CommitFilesAsync([new GitChange("a.txt", 'M')], "second", cancel: stop.Token);
        await fake.Reached("commit");
        stop.Cancel();
        if (reset == "hang=reset")
        {
            // It has a limit of its own, the one before having been stopped.
            await fake.Reached("reset");
            time.Pass(10 * Minute);
        }

        GitEndedException ended = await Ended(running);
        Assert.Equal(ChildEnd.Cancelled, ended.Why);
    }

    [Fact]
    public async Task A_refused_commit_says_why_it_was_refused_where_putting_the_index_back_fails_too()
    {
        File.WriteAllText(Changed, "two\n");
        fake.Tell("fail=commit", "fail=reset");

        GitException failed = await Assert.ThrowsAsync<GitException>(() => git.CommitFilesAsync([new GitChange("a.txt", 'M')], "second"));

        Assert.Contains("told to fail commit", failed.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_lock_left_by_an_ended_command_is_named_and_stays(bool linkedWorktree)
    {
        string common = Path.Combine(Work, ".git");
        string root = Work, own = common;
        if (linkedWorktree)
        {
            root = Path.Combine(folder, "linked");
            own = Path.Combine(common, "worktrees", "linked");
            FakeGit.Run(Work, "worktree", "add", "-q", root, "other");
        }
        Git open = (await Git.OpenAsync(Grant(root), Limits))!;
        // Another Git's, there before the command began: nothing says this command left it.
        File.WriteAllText(Path.Combine(common, "config.lock"), string.Empty);
        string[] left = [Path.Combine(own, "index.lock"), Path.Combine(own, "HEAD.lock"), Path.Combine(common, "refs", "heads", "main.lock"),
            Path.Combine(common, "packed-refs.lock")];
        fake.Tell(["hang=fetch", .. left.Select(path => "lock=" + path)]);
        using CancellationTokenSource stop = new();

        Task running = open.FetchAsync(stop.Token);
        await fake.Reached("fetch");
        stop.Cancel();

        GitEndedException ended = await Ended(running);
        Assert.Equal(left.Order(Paths.Comparer), ended.Locks.Order(Paths.Comparer), Paths.Comparer);
        Assert.All(ended.Locks, path => Assert.Contains(path, ended.Message));
        Assert.All(left, path => Assert.True(File.Exists(path), "A lock was deleted: " + path));
        Assert.Contains("no other Git is running", ended.Message);
    }

    [Fact]
    public async Task Every_command_keeps_what_Git_does_on_the_side_part_of_it()
    {
        await git.StatusAsync();
        await git.StageAllAsync();
        await git.StashesAsync();
        trust.Trust(Work);
        await GitClone.CloneAsync(Work, Path.Combine(folder, "copy"), new Progress<string>(), CancellationToken.None, trust, openFolder: null, Limits);

        string[] calls = fake.Calls();
        Assert.All(calls, call => Assert.Contains("-c\tcore.fsmonitor=false\t-c\tgc.autoDetach=false\t-c\tmaintenance.autoDetach=false\t", call));
        Assert.All(calls, call => Assert.Equal(
            !call.Contains("\tstash\t", StringComparison.Ordinal) && !call.Contains("\tclone\t", StringComparison.Ordinal),
            call.StartsWith("--literal-pathspecs\t", StringComparison.Ordinal)));
        Assert.Contains(calls, call => call.Contains("\tclone\t", StringComparison.Ordinal));
    }
}
