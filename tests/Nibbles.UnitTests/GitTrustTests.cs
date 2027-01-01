using System.Diagnostics;
using Nibbles.Core.Files;
using Nibbles.Core.SourceControl;
using Nibbles.Core.State;
using Nibbles.Core.Trust;
using Nibbles.Tests;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Git under trust: a real repository, worked through a Git that writes down each start
/// (<see cref="FakeGit"/>).</summary>
public sealed class GitTrustTests : IAsyncLifetime
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-gittrust-").FullName;
    private readonly TrustedFolders trust = Trusting.Folders();
    private FakeGit fake = null!;

    /// <summary>Long enough for a command to be ended, far short of its limit.</summary>
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private string Work => Path.Combine(folder, "work");

    private GitLimits Limits => new() { SearchPath = fake.Folder };

    public Task InitializeAsync()
    {
        Repository("work");
        fake = new FakeGit(Path.Combine(folder, "fake"));
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        trust.LetGo();
        FakeGit.Remove(folder);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task A_folder_in_no_repository_starts_no_Git()
    {
        string plain = Directory.CreateDirectory(Path.Combine(folder, "plain")).FullName;

        Assert.Null(trust.Look(plain).Grant);
        Assert.Null(await Git.OpenAsync(trust.Trust(plain), Limits));

        Assert.False(File.Exists(Path.Combine(fake.Folder, "git.calls")), "Git was started to look.");
    }

    [Fact]
    public async Task Once_the_trust_is_taken_back_a_repository_still_held_starts_nothing()
    {
        Git git = await Opened();
        GitStatus status = await git.StatusAsync();
        int calls = fake.Calls().Length;

        trust.TakeBack(Work);

        Assert.True(git.TrustEnded);
        foreach (Func<Task> command in new Func<Task>[]
        {
            () => git.StatusAsync(), () => git.FetchAsync(), () => git.StageAllAsync(), () => git.CommitAsync("no"),
            () => git.CommitFilesAsync([new GitChange("a.txt", 'M')], "no"), () => git.PushAsync(status),
            () => git.StashAsync(string.Empty), () => git.MessagesAsync(1), () => git.BranchesAsync(),
        })
        {
            GitEndedException refused = await Assert.ThrowsAsync<GitEndedException>(command);
            Assert.True(refused.TrustTaken);
            Assert.False(refused.Ran);
            Assert.Equal("Git was not run: this folder is no longer trusted.", refused.Message);
        }
        Assert.Equal(calls, fake.Calls().Length);
    }

    [Fact]
    public async Task Taking_trust_back_ends_the_command_that_runs_and_names_the_lock_it_left()
    {
        Git git = await Opened();
        string left = Path.Combine(Work, ".git", "index.lock");
        fake.Tell("hang=fetch", "lock=" + left);
        Task fetching = git.FetchAsync();
        int id = await fake.Reached("fetch");
        int calls = fake.Calls().Length;

        trust.TakeBack(Work);

        GitEndedException ended = await Assert.ThrowsAsync<GitEndedException>(() => fetching.WaitAsync(Soon));
        Assert.True(ended.TrustTaken);
        Assert.True(ended.Ran);
        Assert.StartsWith("Git was stopped: this folder is no longer trusted.", ended.Message);
        Assert.Equal([left], ended.Locks, Paths.Comparer);
        Assert.False(Fake.Runs(id), "Git went on without the trust.");
        // Looking for the lock took no Git.
        Assert.Equal(calls, fake.Calls().Length);
    }

    [Fact]
    public async Task A_commit_of_files_ended_by_it_runs_no_reset_and_says_what_may_stay_staged()
    {
        Git git = await Opened();
        File.WriteAllText(Path.Combine(Work, "a.txt"), "two\n");
        fake.Tell("hang=commit");
        Task committing = git.CommitFilesAsync([new GitChange("a.txt", 'M')], "second");
        await fake.Reached("commit");
        int calls = fake.Calls().Length;

        trust.TakeBack(Work);

        GitEndedException ended = await Assert.ThrowsAsync<GitEndedException>(() => committing.WaitAsync(Soon));
        Assert.Equal("Git was stopped: this folder is no longer trusted. The commit may already have been made; if not, the files "
            + "ticked for it may still be staged.", ended.Message);
        Assert.Equal(calls, fake.Calls().Length);
    }

    /// <summary>The trust goes only as the files are put back, after a commit that was stopped or that Git refused.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Trust_gone_as_the_files_of_a_commit_are_put_back_says_they_may_still_be_staged(bool stopped)
    {
        Git git = await Opened();
        File.WriteAllText(Path.Combine(Work, "a.txt"), "two\n");
        fake.Tell(stopped ? "hang=commit" : "fail=commit", "hang=reset");
        using CancellationTokenSource stop = new();
        Task committing = git.CommitFilesAsync([new GitChange("a.txt", 'M')], "second", cancel: stop.Token);
        if (stopped)
        {
            await fake.Reached("commit");
            stop.Cancel();
        }
        await fake.Reached("reset");

        trust.TakeBack(Work);

        GitException said = await Assert.ThrowsAnyAsync<GitException>(() => committing.WaitAsync(Soon));
        Assert.EndsWith(stopped ? "The commit may already have been made; if not, the files ticked for it may still be staged."
            : "The files ticked for the commit may still be staged.", said.Message);
        Assert.Equal(stopped, said is GitEndedException);
    }

    /// <summary>A hook that runs after the commit may be what was ended, and no Git may run to find out.</summary>
    [Fact]
    public async Task A_commit_of_what_is_staged_ended_by_it_says_it_may_have_been_made()
    {
        Git git = await Opened();
        fake.Tell("hang=commit");
        Task committing = git.CommitAsync("second");
        await fake.Reached("commit");

        trust.TakeBack(Work);

        GitEndedException ended = await Assert.ThrowsAsync<GitEndedException>(() => committing.WaitAsync(Soon));
        Assert.Equal("Git was stopped: this folder is no longer trusted. The commit may already have been made.", ended.Message);
    }

    /// <summary>Git names the folder behind a drive's letter, Nibbles the letter: they are one place.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_repository_on_a_drive_that_stands_for_a_folder_is_worked_on(bool whole)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        string[] taken = Directory.GetLogicalDrives();
        string drive = Enumerable.Range('G', 'Z' - 'G' + 1).Select(letter => $"{(char)letter}:").Last(name => !taken.Contains(name + '\\'));
        Subst(drive, whole ? Work : folder);
        try
        {
            string at = whole ? drive + '\\' : Path.Combine(drive + '\\', "work");

            Git git = (await Git.OpenAsync(trust.Trust(at), Limits))!;

            Assert.True(Paths.Same(at, git.Root), git.Root);
            File.WriteAllText(Path.Combine(at, "a.txt"), "two\n");
            Assert.Equal("a.txt", Assert.Single((await git.StatusAsync()).Unstaged).Path);
        }
        finally
        {
            Subst(drive, "/D");
        }

        static void Subst(string drive, string to)
        {
            ProcessStartInfo command = new("subst.exe", [drive, to]) { RedirectStandardOutput = true, CreateNoWindow = true };
            using Process made = Process.Start(command)!;
            string said = made.StandardOutput.ReadToEnd();
            made.WaitForExit();
            Assert.True(made.ExitCode == 0, said);
        }
    }

    [Fact]
    public async Task A_Git_directory_that_leads_to_another_history_is_refused()
    {
        string other = Repository("other");
        File.WriteAllText(Path.Combine(Work, ".git", "commondir"), Path.Combine(other, ".git").Replace('\\', '/') + "\n");

        GitException refused = await Assert.ThrowsAsync<GitException>(() => Git.OpenAsync(trust.Trust(Work), Limits));

        Assert.Contains("elsewhere", refused.Message);
    }

    [Fact]
    public async Task A_working_tree_set_elsewhere_is_refused()
    {
        string other = Directory.CreateDirectory(Path.Combine(folder, "other")).FullName;
        FakeGit.Run(Work, "config", "core.worktree", other.Replace('\\', '/'));

        GitException refused = await Assert.ThrowsAsync<GitException>(() => Git.OpenAsync(trust.Trust(Work), Limits));

        Assert.Contains("elsewhere", refused.Message);
    }

    [Fact]
    public async Task A_worktree_and_a_submodule_are_worked_on_with_the_history_their_git_file_names()
    {
        string linked = Path.Combine(folder, "linked");
        FakeGit.Run(Work, "worktree", "add", "-q", linked, "-b", "linked");
        string source = Repository("source");
        FakeGit.Run(Work, "-c", "protocol.file.allow=always", "submodule", "--quiet", "add", source, "sub");

        foreach (string at in new[] { linked, Path.Combine(Work, "sub") })
        {
            Git git = (await Git.OpenAsync(trust.Trust(at), Limits))!;

            Assert.True(Paths.Same(Paths.Real(at), git.Root), git.Root);
            await git.StatusAsync();
        }
    }

    /// <summary>In a process of its own, whose environment names another repository: one of the test's would be changed for
    /// every test beside it.</summary>
    [Fact]
    public void A_Git_directory_or_working_tree_left_in_the_environment_is_not_passed_on()
    {
        string other = Repository("other"), done = Path.Combine(folder, "done");
        ProcessStartInfo start = Fake.Start("work", fake.Folder, "fetch", Work, done);
        start.Environment["GIT_DIR"] = Path.Combine(other, ".git");
        start.Environment["GIT_WORK_TREE"] = other;
        start.Environment["GIT_INDEX_FILE"] = Path.Combine(other, ".git", "index");
        start.Environment["GIT_CEILING_DIRECTORIES"] = other;
        start.Environment["GIT_CONFIG_NOSYSTEM"] = "0";
        using Process host = Process.Start(start)!;
        try
        {
            Fake.Until(() => File.Exists(done), "Git to end");

            Assert.Contains(fake.Calls(), call => call.Split('\t').Contains("fetch"));
            string[] given = fake.Variables();
            Assert.DoesNotContain(given, variable => variable.StartsWith("GIT_DIR=", StringComparison.Ordinal)
                || variable.StartsWith("GIT_WORK_TREE=", StringComparison.Ordinal)
                || variable.StartsWith("GIT_INDEX_FILE=", StringComparison.Ordinal));
            Assert.Contains("GIT_CEILING_DIRECTORIES=" + Path.GetDirectoryName(Paths.Real(Work)), given);
            // The person's own settings stay.
            Assert.Contains("GIT_CONFIG_NOSYSTEM=0", given);
        }
        finally
        {
            host.Kill(entireProcessTree: true);
            host.WaitForExit();
        }
    }

    [Fact]
    public async Task A_new_repository_is_made_in_the_folder_the_grant_is_for()
    {
        string made = Directory.CreateDirectory(Path.Combine(folder, "made")).FullName;

        await Git.InitAsync(trust.Trust(made), Limits);

        Assert.True(Directory.Exists(Path.Combine(made, ".git")));
        Assert.True(Paths.Same(Paths.Real(made), fake.RanIn()), fake.RanIn());

        TrustGrant gone = trust.Trust(made);
        trust.TakeBack(made);
        int calls = fake.Calls().Length;
        await Assert.ThrowsAsync<GitEndedException>(() => Git.InitAsync(gone, Limits));
        Assert.Equal(calls, fake.Calls().Length);
    }

    [Fact]
    public async Task A_clone_runs_in_Nibbles_own_folder_and_a_server_asks_for_no_trust()
    {
        fake.Tell("fail=clone");

        GitException failed = await Assert.ThrowsAsync<GitException>(() => Clone("git@example.invalid:owner/name.git"));

        Assert.Contains("told to fail", failed.Message);
        Assert.True(Paths.Same(Paths.Real(DataFolder.Root), Paths.Real(fake.RanIn())), fake.RanIn());
        Assert.Contains("GIT_CEILING_DIRECTORIES=" + Path.GetDirectoryName(Path.GetFullPath(DataFolder.Root)), fake.Variables());
    }

    [Theory]
    [InlineData("full")]
    [InlineData("relative")]
    [InlineData("dotted")]
    [InlineData("file")]
    [InlineData("git-left-off")]
    [InlineData("git-directory")]
    public async Task A_clone_from_a_folder_on_this_computer_takes_that_folders_trust(string form)
    {
        string source = Repository("source.git");
        string full = source.Replace('\\', '/');
        string address = form switch
        {
            "full" => source,
            // Meant from the folder the clone is made in.
            "relative" => "source.git",
            "dotted" => "./source.git",
            "file" => "file://" + (full.StartsWith('/') ? full : "/" + full),
            "git-left-off" => Path.Combine(folder, "source"),
            _ => Path.Combine(source, ".git"),
        };

        GitException refused = await Assert.ThrowsAsync<GitException>(() => Clone(address));

        Assert.Contains("is not trusted", refused.Message);
        Assert.False(File.Exists(Path.Combine(fake.Folder, "git.calls")), "Git was started on a folder that is not trusted.");

        // Trusting the source is all it takes, and Git is given the folder that was asked about.
        trust.Trust(source);
        await Clone(address);

        Assert.True(File.Exists(Path.Combine(folder, "copy", "a.txt")));
        string given = fake.Calls()[^1].Split('\t')[^2];
        Assert.True(form == "file" ? given == address : Path.IsPathFullyQualified(given), given);
    }

    [Fact]
    public async Task A_folder_is_not_trusted_for_its_neighbour_of_the_same_name_with_git_after_it()
    {
        // Git goes on to "source.git" where "source" is no repository.
        string plain = Directory.CreateDirectory(Path.Combine(folder, "source")).FullName;
        Repository("source.git");
        trust.Trust(plain);

        GitException refused = await Assert.ThrowsAsync<GitException>(() => Clone("source"));

        Assert.Contains("source.git", refused.Message);
        Assert.False(File.Exists(Path.Combine(fake.Folder, "git.calls")));
    }

    [Fact]
    public async Task Taking_back_the_trust_of_a_source_ends_the_clone_from_it()
    {
        string source = Repository("source");
        fake.Tell("hang=clone");
        trust.Trust(source);
        Task cloning = Clone(source);
        int id = await fake.Reached("clone");

        trust.TakeBack(source);

        GitEndedException ended = await Assert.ThrowsAsync<GitEndedException>(() => cloning.WaitAsync(Soon));
        Assert.True(ended.TrustTaken);
        Assert.False(Fake.Runs(id), "Git went on without the trust.");
        Assert.False(Directory.Exists(Path.Combine(folder, "copy")));
    }

    private Task Clone(string address) => GitClone.CloneAsync(address, Path.Combine(folder, "copy"), new Progress<string>(),
        CancellationToken.None, trust, openFolder: null, Limits);

    private async Task<Git> Opened() => (await Git.OpenAsync(trust.Trust(Work), Limits))!;

    private string Repository(string name)
    {
        string at = Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
        FakeGit.Run(at, "init", "-q", "--initial-branch=main");
        foreach ((string key, string value) in new[] { ("user.name", "Test"), ("user.email", "test@example.invalid"), ("commit.gpgsign", "false") })
        {
            FakeGit.Run(at, "config", key, value);
        }
        File.WriteAllText(Path.Combine(at, "a.txt"), "one\n");
        FakeGit.Run(at, "add", "a.txt");
        FakeGit.Run(at, "commit", "-q", "-m", "first");
        return at;
    }
}
