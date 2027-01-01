using System.Diagnostics;
using Nibbles.Tests;
using Xunit;
using Nibbles.Core.SourceControl;

namespace Nibbles.UnitTests;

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
        git = (await Git.OpenAsync(Trusting.Folders().Trust(Work)))!;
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
    public async Task CommittingFilesTakesThoseAndLeavesTheRest()
    {
        Write("a file.txt", "changed\n");
        File.Delete(Path.Combine(Work, "old.txt"));
        Write("[n]ew.txt", "new\n");
        Write("n.txt", "left alone\n");
        GitStatus status = await git.StatusAsync();

        await git.CommitFilesAsync([.. status.Unstaged.Where(change => change.Path != "n.txt")], "second\n\n\"quoted\" é", signOff: true);

        GitStatus after = await git.StatusAsync();
        Assert.Empty(after.Staged);
        Assert.Equal([new GitChange("n.txt", 'U')], after.Unstaged);
        string last = (await git.MessagesAsync(1))[0];
        Assert.StartsWith("second\n\n\"quoted\" é", last);
        Assert.Contains("Signed-off-by:", last);
    }

    [Fact]
    public async Task ACommitThatIsRefusedLeavesTheFilesUnstaged()
    {
        Write("a file.txt", "changed\n");
        Write("new.txt", "new\n");
        GitStatus before = await git.StatusAsync();

        await Assert.ThrowsAsync<GitException>(() => git.CommitFilesAsync(before.Unstaged, ""));

        GitStatus after = await git.StatusAsync();
        Assert.Empty(after.Staged);
        Assert.Equal(before.Unstaged, after.Unstaged);
    }

    [Fact]
    public async Task AmendingWithNoFilesChangesOnlyTheMessage()
    {
        Write("a file.txt", "changed\n");

        await git.CommitFilesAsync([], "reworded", amend: true);

        Assert.Equal(["reworded"], await git.MessagesAsync(5));
        Assert.Equal([new GitChange("a file.txt", 'M')], (await git.StatusAsync()).Unstaged);
    }

    [Theory]
    // Changed, added and removed lines; at the start, in the middle and at the end; with and without a last line break.
    [InlineData("one\ntwo\nthree\n", "one\n2\nthree\n", 2)]
    [InlineData("one\ntwo\nthree\n", "one\ntwo\nmore\nand more\nthree\n", 3)]
    [InlineData("one\ntwo\nthree\n", "one\nthree\n", 1)]
    [InlineData("one\ntwo\nthree\n", "two\nthree\n", 1)]
    [InlineData("one\ntwo\nthree\n", "one\ntwo\n", 2)]
    [InlineData("one\ntwo\nthree\n", "one\ntwo\nthree\nfour\n", 4)]
    [InlineData("one\ntwo", "one\n2", 2)]
    [InlineData("one\ntwo", "one", 1)]
    [InlineData("one\ntwo\n", "one\ntwo", 2)]
    [InlineData("one\ntwo", "one\ntwo\n", 2)]
    [InlineData("one\r\ntwo\r\nthree\r\n", "one\r\n2\r\nthree\r\n", 2)]
    public async Task PuttingAChangeBackGivesTheStagedTextAgain(string staged, string now, int line)
    {
        Run(Work, "config", "core.autocrlf", "false");
        Write("lines.txt", staged);
        await git.StageAllAsync();
        Write("lines.txt", now);

        ChangeHunk hunk = ChangeHunk.At((await git.FileDiffAsync(Path.Combine(Work, "lines.txt"))).Hunks, line)!;
        (int start, int length, string back) = hunk.Restore(now, now.Contains("\r\n") ? "\r\n" : "\n");

        Assert.Equal(staged, now.Remove(start, length).Insert(start, back));
    }

    [Fact]
    public async Task AFilesHistoryIsFollowedThroughARename()
    {
        File.Move(Path.Combine(Work, "old.txt"), Path.Combine(Work, "new name.txt"));
        await git.StageAllAsync();
        await git.CommitAsync("renamed");
        Write("new name.txt", "some text to be recognised\nafter a rename\nand more\n");
        await git.StageAllAsync();
        await git.CommitAsync("added to");

        IReadOnlyList<GitCommit> commits = await git.FileHistoryAsync(Path.Combine(Work, "new name.txt"), 10);

        Assert.Equal(["added to", "renamed", "first"], commits.Select(commit => commit.Subject));
        Assert.Equal(["new name.txt", "new name.txt", "old.txt"], commits.Select(commit => commit.Change.Path));
        Assert.Equal([DiffKind.Same, DiffKind.Same, DiffKind.Added], (await git.CommitDiffAsync(commits[0])).Select(line => line.Kind));
        Assert.All(await git.CommitDiffAsync(commits[2]), line => Assert.Equal(DiffKind.Added, line.Kind));
        Assert.Equal("some text to be recognised\nafter a rename\n", await git.TextAtAsync(commits[2]));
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
    public async Task DiscardingKeepsWhatIsStagedAndRemovesNewFiles()
    {
        Write("a file.txt", "staged\n");
        await git.StageAllAsync();
        Write("a file.txt", "not staged\n");
        File.Delete(Path.Combine(Work, "old.txt"));
        Write("[n]ew.txt", "new\n");
        Write("n.txt", "left alone\n");

        GitStatus status = await git.StatusAsync();
        // Removed for good here, so that a test run leaves nothing in the Recycle Bin.
        await git.DiscardAsync([.. status.Unstaged.Where(change => change.Path != "n.txt")], File.Delete);

        Assert.Equal("staged\n", File.ReadAllText(Path.Combine(Work, "a file.txt")));
        Assert.True(File.Exists(Path.Combine(Work, "old.txt")));
        GitStatus after = await git.StatusAsync();
        Assert.Equal([new GitChange("n.txt", 'U')], after.Unstaged);
        Assert.Equal(["a file.txt"], after.Staged.Select(change => change.Path));
    }

    [Fact]
    public async Task AFileOnlyMarkedToBeAddedIsNotDiscarded()
    {
        Write("meant.txt", "keep me\n");
        Run(Work, "add", "--intent-to-add", "meant.txt");

        GitChange change = (await git.StatusAsync()).Unstaged.Single();
        await git.DiscardAsync([change], File.Delete);

        Assert.False(Git.CanDiscard(change));
        Assert.Equal("keep me\n", File.ReadAllText(Path.Combine(Work, "meant.txt")));
    }

    [Fact]
    public async Task IgnoringAFileIgnoresThatFileAlone()
    {
        Write(".gitignore", "*.log");
        Write("[ab].txt", "pattern\n");
        Write("a.txt", "other\n");

        await git.IgnoreAsync([new GitChange("[ab].txt", 'U')]);

        Assert.Equal("*.log\n/\\[ab].txt\n", File.ReadAllText(Path.Combine(Work, ".gitignore")));
        Assert.Equal([".gitignore", "a.txt"], (await git.StatusAsync()).Unstaged.Select(change => change.Path));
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

        Assert.Equal([new ChangeMark(kind, first, count)], (await git.FileDiffAsync(Path.Combine(Work, "a file.txt"))).Hunks.Select(hunk => hunk.Mark));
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
    public async Task ABranchWithCommitsOfItsOwnIsKnownUntilItIsMerged()
    {
        await git.CreateBranchAsync("side");
        Write("side.txt", "side\n");
        await git.StageAllAsync();
        await git.CommitAsync("side");
        await git.SwitchAsync("main");
        Assert.False(await git.IsMergedAsync("side"));
        await Assert.ThrowsAsync<GitException>(() => git.DeleteBranchAsync("side", lose: false));

        await git.MergeAsync("side");

        Assert.True(await git.IsMergedAsync("side"));
        await git.CreateBranchAsync("from-side", "side");
        await git.SwitchAsync("main");
        await git.DeleteBranchAsync("side", lose: false);
        Assert.Equal(["from-side", "main"], (await git.BranchesAsync()).Local.Order());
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
    public async Task AFolderOutsideARepositoryHasNone() => Assert.Null(await Git.OpenAsync(Trusting.Folders().Trust(folder)));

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

    [Fact]
    public void ANameStatusListIsReadWithItsRenames()
    {
        IReadOnlyList<GitChange> changes = Git.ParseNameStatus("M\0a.txt\0D\0b.txt\0R100\0old.txt\0new.txt\0");
        Assert.Equal([new GitChange("a.txt", 'M'), new GitChange("b.txt", 'D'), new GitChange("new.txt", 'R', "old.txt")], changes);
    }

    [Fact]
    public async Task AStashSaysWhatItHoldsAndShowsEachFile()
    {
        Write("a file.txt", "one\n2\nthree\n");
        File.Delete(Path.Combine(Work, "old.txt"));
        Write("brand new.txt", "fresh\nlines\n");
        await git.StashAsync("both kinds");
        GitStash stash = Assert.Single(await git.StashesAsync());

        IReadOnlyList<GitChange> files = await git.StashFilesAsync(stash);

        Assert.Contains(new GitChange("a file.txt", 'M'), files);
        Assert.Contains(new GitChange("old.txt", 'D'), files);
        Assert.Contains(new GitChange("brand new.txt", 'U'), files);

        IReadOnlyList<DiffLine> changed = await git.StashDiffAsync(stash, new GitChange("a file.txt", 'M'));
        Assert.Contains(changed, line => line.Kind == DiffKind.Removed && line.Text == "two");
        Assert.Contains(changed, line => line.Kind == DiffKind.Added && line.Text == "2");

        IReadOnlyList<DiffLine> added = await git.StashDiffAsync(stash, new GitChange("brand new.txt", 'U'));
        Assert.Equal(["fresh", "lines"], added.Select(line => line.Text));
        Assert.All(added, line => Assert.Equal(DiffKind.Added, line.Kind));
    }

    [Fact]
    public async Task ApplyingAStashBringsItBackAndKeepsIt()
    {
        Write("a file.txt", "one\n2\nthree\n");
        await git.StashAsync("keep me");
        GitStash stash = Assert.Single(await git.StashesAsync());
        Assert.NotEmpty(stash.When);

        await git.ApplyAsync(stash);

        Assert.Equal("one\n2\nthree\n", File.ReadAllText(Path.Combine(Work, "a file.txt")).ReplaceLineEndings("\n"));
        Assert.Single(await git.StashesAsync());
    }
}
