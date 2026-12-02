using System.Diagnostics;
using Xunit;

namespace Nibbles.Core.Tests;

/// <summary>Against real repositories in a temporary folder.</summary>
public sealed class GitTests : IAsyncLifetime
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-git-").FullName;
    private Git git = null!;

    private string Work => Path.Combine(folder, "work");

    public async Task InitializeAsync()
    {
        Run(folder, "init", "--bare", "--initial-branch=main", "remote.git");
        Run(folder, "clone", "-q", "remote.git", "work");
        Configure(Work);
        Write("a file.txt", "one\ntwo\nthree\n");
        Write("old.txt", "some text to be recognised\nafter a rename\n");
        git = (await Git.OpenAsync(Work))!;
        await git.StageAllAsync();
        await git.CommitAsync("first\n\nwith a body: \"quotes\" and é");
    }

    public Task DisposeAsync()
    {
        // Git's objects are read-only.
        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
        Directory.Delete(folder, true);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task StatusNamesStagedAndUnstagedChanges()
    {
        File.Move(Path.Combine(Work, "old.txt"), Path.Combine(Work, "new name.txt"));
        await git.StageAllAsync();
        Write("a file.txt", "one\n2\nthree\n");
        Write("[x] é.txt", "untracked\n");

        GitStatus status = await git.StatusAsync();

        Assert.Equal([new GitChange("new name.txt", 'R', "old.txt")], status.Staged);
        Assert.Equal([new GitChange("a file.txt", 'M'), new GitChange("[x] é.txt", 'U')], status.Unstaged);
        Assert.Equal("main", status.Branch);
    }

    [Fact]
    public async Task APathThatLooksLikeAPatternNamesOnlyItself()
    {
        Write("[ab].txt", "pattern\n");
        Write("a.txt", "other\n");

        await git.StageAsync(new GitChange("[ab].txt", 'U'));

        Assert.Equal(["[ab].txt"], (await git.StatusAsync()).Staged.Select(change => change.Path));
    }

    [Fact]
    public async Task UnstagingARenameRestoresBothNames()
    {
        File.Move(Path.Combine(Work, "old.txt"), Path.Combine(Work, "new.txt"));
        await git.StageAllAsync();

        await git.UnstageAsync((await git.StatusAsync()).Staged.Single());

        Assert.Empty((await git.StatusAsync()).Staged);
    }

    [Fact]
    public async Task SeveralFilesAreStagedAndUnstagedTogether()
    {
        Write("one.txt", "1\n");
        Write("two.txt", "2\n");
        Write("three.txt", "3\n");

        await git.StageAsync(new GitChange("one.txt", 'U'), new GitChange("two.txt", 'U'));
        GitStatus staged = await git.StatusAsync();
        Assert.Equal(["one.txt", "two.txt"], staged.Staged.Select(change => change.Path));

        await git.UnstageAsync(staged.Staged);
        Assert.Empty((await git.StatusAsync()).Staged);

        await git.StageAllAsync();
        await git.UnstageAllAsync();
        GitStatus none = await git.StatusAsync();
        Assert.Empty(none.Staged);
        Assert.Equal(3, none.Unstaged.Count);
    }

    [Fact]
    public async Task ADiffShowsTheWholeFileWithItsChanges()
    {
        Write("a file.txt", "one\n2\nthree\n");

        IReadOnlyList<DiffLine> lines = await git.DiffAsync(new GitChange("a file.txt", 'M'), staged: false);

        Assert.Equal(
            [
                new DiffLine(DiffKind.Same, "one", 1, 1),
                new DiffLine(DiffKind.Removed, "two", 2, null),
                new DiffLine(DiffKind.Added, "2", null, 2),
                new DiffLine(DiffKind.Same, "three", 3, 3),
            ],
            lines);
    }

    [Theory]
    [InlineData("one\ntwo\nthree\nfour\n", MarkKind.Added, 4, 1)]
    [InlineData("one\nTWO\nthree\n", MarkKind.Modified, 2, 1)]
    [InlineData("one\nthree\n", MarkKind.Deleted, 1, 0)]
    public async Task ChangedLinesAreMarked(string text, MarkKind kind, int first, int count)
    {
        Write("a file.txt", text);

        Assert.Equal([new ChangeMark(kind, first, count)], await git.MarksAsync(Path.Combine(Work, "a file.txt")));
    }

    [Fact]
    public async Task PushFetchAndPullMoveCommitsAndCountThem()
    {
        await git.PushAsync(await git.StatusAsync());
        GitStatus pushed = await git.StatusAsync();
        Assert.Equal(("origin/main", 0, 0), (pushed.Upstream, pushed.Ahead, pushed.Behind));

        Run(folder, "clone", "-q", "remote.git", "other");
        string other = Path.Combine(folder, "other");
        Configure(other);
        Run(other, "commit", "-q", "--allow-empty", "-m", "theirs");
        Run(other, "push", "-q");

        await git.FetchAsync();
        Assert.Equal(1, (await git.StatusAsync()).Behind);
        await git.PullAsync();
        Assert.Equal(0, (await git.StatusAsync()).Behind);
    }

    [Fact]
    public async Task BranchesAreCreatedListedAndSwitched()
    {
        await git.CreateBranchAsync("feature/x");
        Assert.Equal("feature/x", (await git.StatusAsync()).Branch);

        await git.SwitchAsync("main");

        Assert.Equal("main", (await git.StatusAsync()).Branch);
        Assert.Equal(["feature/x", "main"], (await git.BranchesAsync()).Local);
    }

    [Fact]
    public async Task StashingPutsEveryChangeAwayAndPoppingBringsItBack()
    {
        Write("a file.txt", "changed\n");
        Write("new.txt", "new\n");

        await git.StashAsync("work in hand");

        GitStatus clean = await git.StatusAsync();
        Assert.Empty(clean.Unstaged);
        GitStash stash = Assert.Single(await git.StashesAsync());
        Assert.Equal("stash@{0}", stash.Name);
        Assert.Contains("work in hand", stash.Message);

        await git.PopAsync(stash);

        Assert.Equal(["a file.txt", "new.txt"], (await git.StatusAsync()).Unstaged.Select(change => change.Path));
        Assert.Empty(await git.StashesAsync());
    }

    [Fact]
    public async Task AStashThatHasMovedIsNeitherPoppedNorDropped()
    {
        Write("a file.txt", "first\n");
        await git.StashAsync(string.Empty);
        GitStash listed = Assert.Single(await git.StashesAsync());
        Write("a file.txt", "second\n");
        await git.StashAsync(string.Empty);

        await Assert.ThrowsAsync<GitException>(() => git.DropAsync(listed));
        await Assert.ThrowsAsync<GitException>(() => git.PopAsync(listed));

        Assert.Equal(2, (await git.StashesAsync()).Count);
    }

    [Fact]
    public async Task AFailureCarriesGitsOwnWords()
    {
        GitException failed = await Assert.ThrowsAsync<GitException>(() => git.SwitchAsync("no-such-branch"));

        Assert.Contains("no-such-branch", failed.Message);
    }

    [Fact]
    public async Task AFolderOutsideARepositoryHasNone() => Assert.Null(await Git.OpenAsync(folder));

    private void Write(string name, string text) => File.WriteAllText(Path.Combine(Work, name), text);

    private static void Configure(string repository)
    {
        Run(repository, "config", "user.name", "Test");
        Run(repository, "config", "user.email", "test@example.invalid");
        Run(repository, "config", "core.autocrlf", "false");
        Run(repository, "config", "commit.gpgsign", "false");
    }

    private static void Run(string folder, params string[] arguments)
    {
        ProcessStartInfo start = new("git") { WorkingDirectory = folder, RedirectStandardError = true };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, error);
    }

    [Theory]
    [InlineData("On main: work in progress", "work in progress")]
    [InlineData("WIP on main: 1a2b3c4 Fix the thing", "WIP: Fix the thing")]
    [InlineData("a plain message", "a plain message")]
    public void AStashIsListedByWhatWasSaved(string message, string title) =>
        Assert.Equal(title, new GitStash("stash@{0}", "abc", message).Title);
}
