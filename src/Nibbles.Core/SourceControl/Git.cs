using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Nibbles.Core.Files;
using Nibbles.Core.Programs;
using Nibbles.Core.Text;

namespace Nibbles.Core.SourceControl;

/// <summary>A stash: its place in the list, the commit it is, what it was saved from, and how long ago.</summary>
public sealed record GitStash(string Name, string Commit, string Message, string When = "")
{
    /// <summary>What the stash is called when listed: Git's "On main: " or "WIP on main: 1a2b3c4 " in front of the
    /// words is dropped, so the list says what was saved and not where.</summary>
    public string Title
    {
        get
        {
            System.Text.RegularExpressions.Match wip = System.Text.RegularExpressions.Regex.Match(Message, @"^WIP on [^:]+: [0-9a-f]{7,} (.*)$");
            if (wip.Success)
            {
                return $"WIP: {wip.Groups[1].Value}";
            }
            System.Text.RegularExpressions.Match named = System.Text.RegularExpressions.Regex.Match(Message, @"^On [^:]+: (.+)$");
            return named.Success ? named.Groups[1].Value : Message;
        }
    }
}

/// <summary>One side of a changed file: what is staged, or what is not yet.</summary>
/// <param name="Path">From the repository's root, with forward slashes.</param>
/// <param name="Letter">M, A, D, R, C, T, U for untracked, or ! for a conflict.</param>
/// <param name="OldPath">What a renamed or copied file was called.</param>
public sealed record GitChange(string Path, char Letter, string? OldPath = null);

public sealed record GitStatus(
    string Branch,
    string? Upstream,
    int Ahead,
    int Behind,
    IReadOnlyList<GitChange> Staged,
    IReadOnlyList<GitChange> Unstaged);

public enum DiffKind
{
    Same,
    Added,
    Removed,
}

/// <summary>A line of an inline diff, with its number before and after; null on the side that lacks it.</summary>
public sealed record DiffLine(DiffKind Kind, string Text, int? Before, int? After);

public enum MarkKind
{
    Added,
    Modified,
    Deleted,
}

/// <summary>Lines of a file that differ from what is staged. A deletion has no lines: it sits after
/// <paramref name="First"/>.</summary>
public sealed record ChangeMark(MarkKind Kind, int First, int Count);

/// <summary>Git was not found, would not do what was asked, or (<see cref="GitEndedException"/>) was ended. Its words are
/// shown to the person.</summary>
public class GitException(string message) : Exception(message);

/// <summary>Git, and all it started, was ended by Nibbles before it ended itself: its limit passed, or it was stopped. Never
/// to be read as "there is nothing there".</summary>
public sealed class GitEndedException : GitException
{
    internal GitEndedException(ChildEnd why, TimeSpan limit, bool looking, IReadOnlyList<string> locks, bool committed = false)
        : base(Words(why, limit, looking, locks, committed))
    {
        Committed = committed;
        Why = why;
        Limit = limit;
        Locks = locks;
    }

    public ChildEnd Why { get; }

    /// <summary>The limit it ran under.</summary>
    public TimeSpan Limit { get; }

    /// <summary>The lock files, by their full paths, that were not there before the command began and are still there. Another
    /// Git at work in the repository would make the same ones.</summary>
    public IReadOnlyList<string> Locks { get; }

    /// <summary>Whether it was a commit, and was ended only once the commit was made (a hook that runs after it, or Git's tidying).</summary>
    public bool Committed { get; }

    private static string Words(ChildEnd why, TimeSpan limit, bool looking, IReadOnlyList<string> locks, bool committed)
    {
        string time = limit is { TotalMinutes: >= 2, Seconds: 0 }
            ? Plurals.Of((int)limit.TotalMinutes, "minute", "minutes")
            : Plurals.Of((int)limit.TotalSeconds, "second", "seconds");
        string said = why switch
        {
            ChildEnd.TookTooLong when looking => $"Git did not answer within {time}.",
            ChildEnd.TookTooLong => $"Git did not finish within {time}, and was ended.",
            ChildEnd.SaidNothing => $"Git said nothing for {time}, and was ended.",
            _ => "Git was stopped.",
        } + (committed ? " The commit had already been made." : string.Empty);
        return locks.Count == 0 ? said
            : said + "\n\nA lock file that was not there before is left:\n" + string.Join('\n', locks)
                + "\n\nThe command that was ended most likely left it, but another Git at work in this repository makes the same "
                + "file. Delete it only if no other Git is running.";
    }
}

/// <summary>A commit that changed a file, with the change as that commit made it (the file's path then).</summary>
public sealed record GitCommit(string Hash, string Author, string When, string Subject, GitChange Change)
{
    public string ShortHash => Hash[..Math.Min(7, Hash.Length)];
}

/// <summary>A repository, worked with through the user's own git.</summary>
public sealed class Git
{
    private readonly string program;
    private readonly GitLimits limits;
    private readonly string openFolder;

    /// <summary>The Git directory and the common one, once asked for.</summary>
    private (string Own, string Common)? directories;

    private Git(string program, string root, GitLimits limits, string openFolder)
    {
        this.openFolder = openFolder;
        this.program = program;
        this.limits = limits;
        Root = root;
    }

    /// <summary>The top folder of the working tree.</summary>
    public string Root { get; }

    /// <summary>The repository a folder is in, or null where there is none, or no git.</summary>
    /// <exception cref="GitEndedException">Git did not answer in time.</exception>
    public static async Task<Git?> OpenAsync(string folder, GitLimits? limits = null)
    {
        limits ??= GitLimits.Default;
        // Found on the PATH by its full path: a bare name would also be looked for in the current folder, where an
        // opened project could plant a git.exe of its own.
        if (ProgramPaths.Find("git", folder, limits.SearchPath) is not { } program)
        {
            return null;
        }
        try
        {
            string root = (await new Git(program, folder, limits, folder).LookAsync("rev-parse", "--show-toplevel")).Trim();
            return root.Length == 0 ? null : new Git(program, System.IO.Path.GetFullPath(root), limits, folder);
        }
        catch (GitException failed) when (failed is not GitEndedException)
        {
            return null;
        }
    }

    /// <summary>Makes a repository of a folder.</summary>
    public static async Task InitAsync(string folder, GitLimits? limits = null)
    {
        limits ??= GitLimits.Default;
        if (ProgramPaths.Find("git", folder, limits.SearchPath) is not { } program)
        {
            throw new GitException("Git was not found. Install it, then open Nibbles again.");
        }
        await new Git(program, folder, limits, folder).ChangeAsync("init");
    }

    public async Task<GitStatus> StatusAsync() =>
        ParseStatus(await LookAsync("status", "--porcelain=v2", "--branch", "-z", "--untracked-files=all"));

    public Task StageAsync(params IReadOnlyList<GitChange> changes) =>
        ChangeAsync(["add", "-A", "--", .. changes.SelectMany(Paths)]);

    public Task StageAllAsync() => ChangeAsync("add", "-A");

    public Task UnstageAsync(params IReadOnlyList<GitChange> changes) =>
        ChangeAsync(["reset", "-q", "--", .. changes.SelectMany(Paths)]);

    public Task UnstageAllAsync() => ChangeAsync("reset", "-q");

    /// <summary>Whether a change not yet staged can be thrown away: an edit, a deletion, a change of kind or a new file. A
    /// file only marked to be added (<c>git add -N</c>) would be emptied, and a conflict is for the person to settle.</summary>
    public static bool CanDiscard(GitChange change) => change.Letter is 'M' or 'D' or 'T' or 'U';

    /// <summary>Throws away changes not yet staged: a tracked file goes back to what is staged, and a new file is removed
    /// (<see cref="Trash"/>, or <paramref name="remove"/>). What is staged is left as it is.</summary>
    public async Task DiscardAsync(IReadOnlyList<GitChange> changes, Action<string>? remove = null)
    {
        string[] tracked = [.. changes.Where(change => change.Letter != 'U' && CanDiscard(change)).Select(change => change.Path)];
        if (tracked.Length > 0)
        {
            await ChangeAsync(["restore", "--worktree", "--", .. tracked]);
        }
        try
        {
            foreach (GitChange change in changes.Where(change => change.Letter == 'U'))
            {
                (remove ?? Trash.Remove)(System.IO.Path.Combine(Root, change.Path));
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            throw new GitException(failed.Message);
        }
    }

    /// <summary>Adds files to the repository's <c>.gitignore</c>, each by its own path from the root.</summary>
    public Task IgnoreAsync(IReadOnlyList<GitChange> changes)
    {
        string path = System.IO.Path.Combine(Root, ".gitignore");
        try
        {
            (TextFile? file, string text) = File.Exists(path) ? TextFile.Load(path) : (null, string.Empty);
            string newLine = text.Contains("\r\n") ? "\r\n" : "\n";
            string added = (text.Length == 0 || text.EndsWith('\n') ? string.Empty : newLine)
                + string.Concat(changes.Select(change => IgnoreRule(change.Path) + newLine));
            if (file is null)
            {
                AtomicFile.Write(path, added);
            }
            else if (file.Save(text + added) != SaveResult.Saved)
            {
                throw new GitException(".gitignore changed while it was being written. Try again.");
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new GitException(failed.Message);
        }
        return Task.CompletedTask;
    }

    /// <summary>The rule that ignores one file and no other: anchored at the root, what a rule reads as a pattern escaped.</summary>
    public static string IgnoreRule(string path)
    {
        StringBuilder rule = new("/");
        foreach (char c in path)
        {
            if (c is '\\' or '*' or '?' or '[')
            {
                rule.Append('\\');
            }
            rule.Append(c);
        }
        if (rule[^1] == ' ')
        {
            rule.Insert(rule.Length - 1, '\\');
        }
        return rule.ToString();
    }

    /// <summary>Commits what is staged; <paramref name="amend"/> in place of the last commit.</summary>
    public Task CommitAsync(string message, bool amend = false, bool signOff = false, CancellationToken cancel = default) =>
        CommittingAsync(() => ChangeAsync(["commit", "--file=-", .. How(amend, signOff)], message, cancel), message, amend, cancel);

    /// <summary>Commits these files as they are in the folder, new ones among them, and nothing else; with none and
    /// <paramref name="amend"/>, only the last commit's message is changed. Where the commit is not made, the files are
    /// left unstaged as they were.</summary>
    public Task CommitFilesAsync(IReadOnlyList<GitChange> changes, string message, bool amend = false, bool signOff = false,
        CancellationToken cancel = default) => 
        CommittingAsync(() => CommitOnlyAsync(changes, message, amend, signOff, cancel), message, amend, cancel);

    private async Task CommitOnlyAsync(IReadOnlyList<GitChange> changes, string message, bool amend, bool signOff, CancellationToken cancel)
    {
        if (changes.Count == 0)
        {
            await ChangeAsync(["commit", "--only", "--file=-", .. How(amend, signOff)], message, cancel);
            return;
        }
        // The paths go in on the input, which has no limit, where a command line has one.
        string paths = string.Join('\0', changes.SelectMany(Paths));
        string[] fromInput = ["--pathspec-from-file=-", "--pathspec-file-nul"];
        // The add and the commit are one change, under one limit and one stop.
        await ChangeAsync(async stop =>
        {
            bool added = false;
            try
            {
                await RunAsync(["add", "-A", .. fromInput], paths, stop);
                added = true;
                return await RunAsync(["commit", $"--message={message}", .. How(amend, signOff), .. fromInput], paths, stop);
            }
            catch (Exception failed) when (failed is ChildEndedException || (added && failed is GitException))
            {
                // Put back with a limit of its own, as the one above may be what passed.
                try
                {
                    await ChangeAsync(["reset", "-q", .. fromInput], paths);
                }
                catch (GitException)
                {
                    // Why the commit was not made is what is said.
                }
                throw;
            }
        }, cancel);
    }

    /// <summary>Makes a commit; one that is ended says whether the commit had been made by then.</summary>
    private async Task CommittingAsync(Func<Task> commit, string message, bool amend, CancellationToken cancel)
    {
        string? before = await HeadAsync(cancel);
        try
        {
            await commit();
        }
        catch (GitEndedException ended) when (before is not null)
        {
            if (await HeadAsync(CancellationToken.None) is { } after && await MadeAsync(before, after, message, amend))
            {
                throw new GitEndedException(ended.Why, ended.Limit, looking: false, ended.Locks, committed: true);
            }
            throw;
        }
    }

    /// <summary>Whether the folder went from one commit to the other by this commit, and not by a branch switched to or a
    /// commit made elsewhere meanwhile. In doubt it did not: a message kept for nothing is less than one lost.</summary>
    private async Task<bool> MadeAsync(string before, string after, string message, bool amend)
    {
        if (after.Length == 0 || after == before)
        {
            return false;
        }
        string[] asked = before.Length == 0 ? [after] : [after, before];
        string[] commits;
        try
        {
            commits = (await LookAsync(["log", "-z", "--no-walk=unsorted", "--no-show-signature", "--format=%P%n%B", .. asked])).Split('\0');
        }
        catch (GitException)
        {
            return false;
        }
        string parents = Parents(commits[0]);
        bool follows = before.Length == 0 ? parents.Length == 0
            : amend ? parents == Parents(commits[1])
            : parents.Split(' ')[0] == before;
        // A hook may have written more around it.
        return follows && commits[0].Contains(message.Trim().Split('\n')[0].TrimEnd(), StringComparison.Ordinal);

        static string Parents(string commit) => commit.Split('\n')[0].Trim();
    }

    /// <summary>The commit the folder is at; empty before the first, null where Git did not say in time or was stopped.</summary>
    private async Task<string?> HeadAsync(CancellationToken cancel)
    {
        try
        {
            return (await LookAsync(["rev-parse", "--verify", "--quiet", "HEAD"], cancel)).Trim();
        }
        catch (GitEndedException)
        {
            return null;
        }
        catch (GitException)
        {
            return string.Empty;
        }
    }

    private static string[] How(bool amend, bool signOff) =>
        [.. amend ? (string[])["--amend"] : [], .. signOff ? (string[])["--signoff"] : []];

    /// <summary>The messages of the last commits, the newest first; none before the first commit.</summary>
    public async Task<IReadOnlyList<string>> MessagesAsync(int most)
    {
        try
        {
            string said = await LookAsync("log", "-z", $"--max-count={most}", "--format=%B");
            return [.. said.Split('\0', StringSplitOptions.RemoveEmptyEntries).Select(message => message.Trim()).Where(message => message.Length > 0)];
        }
        catch (GitException failed) when (failed is not GitEndedException)
        {
            return [];
        }
    }

    public Task FetchAsync(CancellationToken cancel = default) => ChangeAsync(["fetch"], null, cancel);

    /// <summary>Takes the upstream's commits where that needs no merge; anything else is left to the user.</summary>
    public Task PullAsync(CancellationToken cancel = default) => ChangeAsync(["pull", "--ff-only"], null, cancel);

    public Task PushAsync(GitStatus status, CancellationToken cancel = default) => status.Upstream is null
        ? ChangeAsync(["push", "--set-upstream", "origin", "HEAD"], null, cancel)
        : ChangeAsync(["push"], null, cancel);

    /// <summary>Puts every change away, new files included.</summary>
    public Task StashAsync(string message) => message.Length == 0
        ? ChangeAsync("stash", "push", "--include-untracked")
        : ChangeAsync("stash", "push", "--include-untracked", "--message", message);

    public async Task<IReadOnlyList<GitStash>> StashesAsync() => [.. Lines(await LookAsync("stash", "list", "--format=%gd%x09%H%x09%cr%x09%gs"))
        .Select(line => line.Split('\t', 4))
        .Select(parts => new GitStash(parts[0], parts[1], parts.Length > 3 ? parts[3] : string.Empty, parts.Length > 2 ? parts[2] : string.Empty))];

    /// <summary>Brings a stash's changes back and keeps the stash; one that conflicts is left as it is.</summary>
    public async Task ApplyAsync(GitStash stash)
    {
        await CheckAsync(stash);
        await ChangeAsync("stash", "apply", stash.Name);
    }

    /// <summary>The files a stash holds: what it changed in tracked files, and the new files it took with it (U). A
    /// stash is a commit, so it is read by its commit, which another stash made or dropped meanwhile does not move.</summary>
    public async Task<IReadOnlyList<GitChange>> StashFilesAsync(GitStash stash)
    {
        List<GitChange> files = [.. ParseNameStatus(await LookAsync(
            "diff", "--name-status", "-z", "--no-color", "--find-renames", $"{stash.Commit}^1", stash.Commit))];
        // A stash made with --include-untracked keeps the new files in its third parent.
        try
        {
            files.AddRange(Lines(await LookAsync("ls-tree", "-r", "--name-only", $"{stash.Commit}^3"))
                .Select(path => new GitChange(path, 'U')));
        }
        catch (GitException failed) when (failed is not GitEndedException)
        {
            // Saved without new files.
        }
        return files;
    }

    /// <summary>One file of a stash, the whole of it with what the stash changed in place.</summary>
    public async Task<IReadOnlyList<DiffLine>> StashDiffAsync(GitStash stash, GitChange change)
    {
        if (change.Letter == 'U')
        {
            string[] text = (await LookAsync("show", $"{stash.Commit}^3:{change.Path}")).Split('\n');
            // The text's last line break does not start another line.
            int count = text.Length > 0 && text[^1].Length == 0 ? text.Length - 1 : text.Length;
            return [.. text.Take(count).Select((line, i) => new DiffLine(DiffKind.Added, line.TrimEnd('\r'), null, i + 1))];
        }
        return ParseDiff(await LookAsync([
            "diff", "--no-ext-diff", "--no-textconv", "--no-color", "--unified=1000000", "--find-renames",
            $"{stash.Commit}^1", stash.Commit, "--", .. Paths(change)]));
    }

    /// <summary>What <c>git diff --name-status -z</c> says: a letter, then the path, or for a rename or copy the old path and the new.</summary>
    public static IReadOnlyList<GitChange> ParseNameStatus(string output)
    {
        string[] parts = output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        List<GitChange> changes = [];
        for (int i = 0; i < parts.Length; i++)
        {
            char letter = parts[i][0];
            if (letter is 'R' or 'C' && i + 2 < parts.Length)
            {
                changes.Add(new GitChange(parts[i + 2], letter, parts[i + 1]));
                i += 2;
            }
            else if (i + 1 < parts.Length)
            {
                changes.Add(new GitChange(parts[++i], letter));
            }
        }
        return changes;
    }

    /// <summary>Brings a stash's changes back and forgets it; one that conflicts is kept.</summary>
    public async Task PopAsync(GitStash stash)
    {
        await CheckAsync(stash);
        await ChangeAsync("stash", "pop", stash.Name);
    }

    public async Task DropAsync(GitStash stash)
    {
        await CheckAsync(stash);
        await ChangeAsync("stash", "drop", stash.Name);
    }

    /// <summary>A stash's name is its place in the list, which another stash made or dropped meanwhile moves.</summary>
    private async Task CheckAsync(GitStash stash)
    {
        if ((await LookAsync("rev-parse", "--verify", stash.Name)).Trim() != stash.Commit)
        {
            throw new GitException("The stashes have changed since they were listed. Try again.");
        }
    }

    /// <summary>Local branches, then remote ones that have no local branch of their name, each the newest commit first.</summary>
    public async Task<(IReadOnlyList<string> Local, IReadOnlyList<string> Remote)> BranchesAsync()
    {
        string[] local = Lines(await LookAsync("for-each-ref", "--sort=-committerdate", "--format=%(refname:short)", "refs/heads"));
        string[] remote = Lines(await LookAsync("for-each-ref", "--sort=-committerdate", "--format=%(refname:short)%09%(symref)", "refs/remotes"));
        return (local, [.. remote
            // A remote's HEAD names another branch rather than being one.
            .Select(line => line.Split('\t'))
            .Where(parts => parts.Length == 1 || parts[1].Length == 0)
            .Select(parts => parts[0])
            .Where(name => !local.Contains(name[(name.IndexOf('/') + 1)..]))]);
    }

    public Task SwitchAsync(string branch) => ChangeAsync("switch", "--no-guess", branch);

    public Task TrackAsync(string remoteBranch) => ChangeAsync("switch", "--track", remoteBranch);

    /// <summary>Makes a branch and switches to it, from <paramref name="from"/> or from where the repository is.</summary>
    public Task CreateBranchAsync(string name, string? from = null) =>
        from is null ? ChangeAsync("switch", "--create", name) : ChangeAsync("switch", "--no-track", "--create", name, from);

    /// <summary>Merges a branch into the one checked out. A conflict is left for the person to settle, and said.</summary>
    public Task MergeAsync(string branch) => ChangeAsync("merge", "--no-edit", branch);

    /// <summary>Whether every commit of a branch is in the one checked out, so that deleting it loses nothing.</summary>
    public async Task<bool> IsMergedAsync(string branch) =>
        Lines(await LookAsync("for-each-ref", "--merged=HEAD", "--format=%(refname:short)", "refs/heads")).Contains(branch);

    /// <summary>Deletes a local branch; <paramref name="lose"/> also one whose commits are nowhere else.</summary>
    public Task DeleteBranchAsync(string branch, bool lose) => ChangeAsync("branch", lose ? "-D" : "-d", branch);

    /// <summary>The commits that changed a file, the newest first, followed through its renames; none for a file Git does
    /// not have.</summary>
    public async Task<IReadOnlyList<GitCommit>> FileHistoryAsync(string file, int most)
    {
        string said;
        try
        {
            said = await LookAsync("log", "--follow", $"--max-count={most}", "-z", "--name-status",
                "--format=%x1e%H%x1f%an%x1f%ar%x1f%s%x1f", "--", Relative(file));
        }
        catch (GitException failed) when (failed is not GitEndedException)
        {
            // Before the first commit.
            return [];
        }
        List<GitCommit> commits = [];
        foreach (string record in said.Split('\x1e', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = record.Split('\x1f', 5);
            // The status, then the path, or both paths of a rename.
            string[] changed = parts.Length < 5 ? [] : parts[4].Split('\0', StringSplitOptions.RemoveEmptyEntries)
                .Select(each => each.Trim('\n')).Where(each => each.Length > 0).ToArray();
            if (changed.Length >= 2)
            {
                char letter = changed[0][0];
                commits.Add(new GitCommit(parts[0], parts[1], parts[2], parts[3],
                    new GitChange(changed[^1], letter, changed.Length > 2 ? changed[1] : null)));
            }
        }
        return commits;
    }

    /// <summary>The file as a commit left it.</summary>
    public async Task<string> TextAtAsync(GitCommit commit) =>
        (await LookAsync("show", $"{commit.Hash}:{commit.Change.Path}")).TrimStart('﻿');

    /// <summary>The whole file, with what a commit changed in it in place.</summary>
    public async Task<IReadOnlyList<DiffLine>> CommitDiffAsync(GitCommit commit)
    {
        if (commit.Change.Letter == 'A')
        {
            string[] text = (await TextAtAsync(commit)).Split('\n');
            // The text's last line break does not start another line.
            int count = text.Length > 0 && text[^1].Length == 0 ? text.Length - 1 : text.Length;
            return [.. text.Take(count).Select((line, i) => new DiffLine(DiffKind.Added, line.TrimEnd('\r'), null, i + 1))];
        }
        return ParseDiff(await LookAsync([
            "diff", "--no-ext-diff", "--no-textconv", "--no-color", "--unified=1000000", "--find-renames",
            $"{commit.Hash}^", commit.Hash, "--", .. Paths(commit.Change)]));
    }

    /// <summary>The whole file, with what changed in place: staged against the last commit, or the working file against
    /// what is staged. Empty for a binary file.</summary>
    public async Task<IReadOnlyList<DiffLine>> DiffAsync(GitChange change, bool staged)
    {
        if (change.Letter == 'U')
        {
            string[] text = await File.ReadAllLinesAsync(System.IO.Path.Combine(Root, change.Path));
            return [.. text.Select((line, i) => new DiffLine(DiffKind.Added, line, null, i + 1))];
        }
        List<string> arguments = ["diff", "--no-ext-diff", "--no-textconv", "--no-color", "--unified=1000000", "--find-renames"];
        if (staged)
        {
            arguments.Add("--cached");
        }
        return ParseDiff(await LookAsync([.. arguments, "--", .. Paths(change)]));
    }

    /// <summary>Where a file differs from what is staged of it.</summary>
    public async Task<FileDiff> FileDiffAsync(string file)
    {
        string path = Relative(file);
        string output = await LookAsync(
            "diff", "--no-ext-diff", "--no-textconv", "--no-color", "--unified=0", "--inter-hunk-context=0", "--", path);
        // Git says nothing of a file it does not keep, as of one that is as it was.
        return new FileDiff(output, output.Length > 0 || (await LookAsync("ls-files", "--", path)).Length > 0);
    }

    public string Relative(string file) => System.IO.Path.GetRelativePath(Root, file).Replace('\\', '/');

    public static GitStatus ParseStatus(string output)
    {
        string branch = string.Empty, oid = string.Empty;
        string? upstream = null;
        int ahead = 0, behind = 0;
        List<GitChange> staged = [], unstaged = [];
        string[] records = output.Split('\0');
        for (int i = 0; i < records.Length; i++)
        {
            string record = records[i];
            if (record.StartsWith("# branch.head "))
            {
                branch = record["# branch.head ".Length..];
            }
            else if (record.StartsWith("# branch.oid "))
            {
                oid = record["# branch.oid ".Length..];
            }
            else if (record.StartsWith("# branch.upstream "))
            {
                upstream = record["# branch.upstream ".Length..];
            }
            else if (record.StartsWith("# branch.ab "))
            {
                string[] counts = record.Split(' ');
                ahead = int.Parse(counts[2], CultureInfo.InvariantCulture);
                behind = -int.Parse(counts[3], CultureInfo.InvariantCulture);
            }
            else if (record.StartsWith("1 "))
            {
                string[] parts = record.Split(' ', 9);
                Add(parts[1], parts[8], null);
            }
            else if (record.StartsWith("2 "))
            {
                string[] parts = record.Split(' ', 10);
                // The old path of a rename is the record after it.
                Add(parts[1], parts[9], records[++i]);
            }
            else if (record.StartsWith("u "))
            {
                unstaged.Add(new GitChange(record.Split(' ', 11)[10], '!'));
            }
            else if (record.StartsWith("? "))
            {
                unstaged.Add(new GitChange(record[2..], 'U'));
            }
        }
        if (branch == "(detached)")
        {
            branch = oid[..Math.Min(7, oid.Length)];
        }
        return new GitStatus(branch, upstream, ahead, behind, staged, unstaged);

        void Add(string xy, string path, string? old)
        {
            if (xy[0] != '.')
            {
                staged.Add(new GitChange(path, xy[0], xy[0] is 'R' or 'C' ? old : null));
            }
            if (xy[1] != '.')
            {
                unstaged.Add(new GitChange(path, xy[1], xy[1] is 'R' or 'C' ? old : null));
            }
        }
    }

    public static IReadOnlyList<DiffLine> ParseDiff(string output)
    {
        List<DiffLine> lines = [];
        int before = 0, after = 0;
        bool inHunk = false;
        foreach (string line in output.Split('\n'))
        {
            if (line.StartsWith("@@ "))
            {
                (before, _, after, _) = Hunk(line);
                inHunk = true;
            }
            else if (inHunk && line.Length > 0)
            {
                string text = line[1..].TrimEnd('\r');
                switch (line[0])
                {
                    case ' ':
                        lines.Add(new DiffLine(DiffKind.Same, text, before++, after++));
                        break;
                    case '+':
                        lines.Add(new DiffLine(DiffKind.Added, text, null, after++));
                        break;
                    case '-':
                        lines.Add(new DiffLine(DiffKind.Removed, text, before++, null));
                        break;
                    case 'd':
                        // "diff --git": the next file's header.
                        inHunk = false;
                        break;
                }
            }
        }
        return lines;
    }

    /// <summary>The changes of a diff with no context, each with the lines it took the place of.</summary>
    public static IReadOnlyList<ChangeHunk> ParseHunks(string output)
    {
        List<ChangeHunk> hunks = [];
        ChangeMark? mark = null;
        List<string> before = [];
        bool open = false, removing = false;
        foreach (string line in output.Split('\n'))
        {
            if (line.StartsWith("@@ "))
            {
                Close();
                (_, int removed, int first, int added) = Hunk(line);
                mark = added == 0 ? new ChangeMark(MarkKind.Deleted, first, 0)
                    : new ChangeMark(removed == 0 ? MarkKind.Added : MarkKind.Modified, first, added);
            }
            else if (mark is not null && line.StartsWith('-'))
            {
                before.Add(line[1..].TrimEnd('\r'));
                removing = true;
            }
            else if (mark is not null && line.StartsWith('\\'))
            {
                // "\ No newline at end of file", about the line above it.
                open |= removing;
            }
            else
            {
                removing = false;
            }
        }
        Close();
        return hunks;

        void Close()
        {
            if (mark is not null)
            {
                hunks.Add(new ChangeHunk(mark, before, open));
            }
            mark = null;
            before = [];
            open = removing = false;
        }
    }

    /// <summary>The numbers of "@@ -a,b +c,d @@", a count left out being one.</summary>
    internal static (int Before, int Removed, int After, int Added) Hunk(string header)
    {
        string[] parts = header.Split(' ');
        (int before, int removed) = Range(parts[1]);
        (int after, int added) = Range(parts[2]);
        return (before, removed, after, added);

        static (int, int) Range(string range)
        {
            string[] numbers = range[1..].Split(',');
            return (int.Parse(numbers[0], CultureInfo.InvariantCulture),
                numbers.Length > 1 ? int.Parse(numbers[1], CultureInfo.InvariantCulture) : 1);
        }
    }

    private static string[] Paths(GitChange change) =>
        change.OldPath is null ? [change.Path] : [change.OldPath, change.Path];

    private static string[] Lines(string output) =>
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>What every Git command of Nibbles is told, a clone too: a repository's settings must not start a program just
    /// by being looked at, and what Git does on the side afterwards stays part of the command, its limit and its stop,
    /// rather than going on by itself.</summary>
    internal static IReadOnlyList<string> Careful { get; } =
        ["-c", "core.fsmonitor=false", "-c", "gc.autoDetach=false", "-c", "maintenance.autoDetach=false"];

    /// <summary>Whether a command only looks, and so runs under <see cref="GitLimits.Look"/>. Every other one changes something.</summary>
    public static bool Looks(params IReadOnlyList<string> arguments) => arguments.Count > 0 && arguments[0] switch
    {
        "rev-parse" or "status" or "log" or "diff" or "show" or "ls-tree" or "ls-files" or "for-each-ref" => true,
        "stash" => arguments.Count > 1 && arguments[1] == "list",
        _ => false,
    };

    /// <summary>Runs a command that only looks; any other is refused.</summary>
    private Task<string> LookAsync(params string[] arguments) => LookAsync(arguments, CancellationToken.None);

    private async Task<string> LookAsync(string[] arguments, CancellationToken cancel)
    {
        if (!Looks(arguments))
        {
            throw new InvalidOperationException($"\"git {arguments[0]}\" changes something: it is not run as a look.");
        }
        using CancellationTokenSource time = new(limits.Look, limits.Clock);
        using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(cancel, time.Token);
        try
        {
            return await RunAsync(arguments, null, either.Token);
        }
        catch (ChildEndedException)
        {
            throw new GitEndedException(cancel.IsCancellationRequested ? ChildEnd.Cancelled : ChildEnd.TookTooLong, limits.Look, looking: true, []);
        }
    }

    private Task<string> ChangeAsync(params string[] arguments) => ChangeAsync(arguments, null);

    private Task<string> ChangeAsync(string[] arguments, string? input, CancellationToken cancel = default) =>
        ChangeAsync(stop => RunAsync(arguments, input, stop), cancel);

    /// <summary>One change, of one command or several, under one limit and one stop. Ended, it names the lock files it
    /// left.</summary>
    private async Task<string> ChangeAsync(Func<CancellationToken, Task<string>> change, CancellationToken cancel)
    {
        IReadOnlyList<string>? before = await LocksAsync(cancel);
        using CancellationTokenSource time = new(limits.Change, limits.Clock);
        using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(cancel, time.Token);
        try
        {
            return await change(either.Token);
        }
        catch (ChildEndedException)
        {
            // Without knowing what was there before, no lock can be said to be left by this.
            IReadOnlyList<string>? after = before is null ? null : await LocksAsync(CancellationToken.None);
            throw new GitEndedException(cancel.IsCancellationRequested ? ChildEnd.Cancelled : ChildEnd.TookTooLong, limits.Change,
                looking: false, after is null ? [] : [.. after.Except(before!, Files.Paths.Comparer)]);
        }
    }

    /// <summary>The lock files there are now; null where Git cannot say where they would be.</summary>
    private async Task<IReadOnlyList<string>?> LocksAsync(CancellationToken cancel)
    {
        if (directories is null)
        {
            using CancellationTokenSource time = new(limits.Look, limits.Clock);
            using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(cancel, time.Token);
            try
            {
                string[] said = Lines(await RunAsync(["rev-parse", "--git-dir", "--git-common-dir"], null, either.Token));
                if (said.Length != 2)
                {
                    return null;
                }
                directories = (System.IO.Path.GetFullPath(said[0], Root), System.IO.Path.GetFullPath(said[1], Root));
            }
            catch (Exception failed) when (failed is GitException or ChildEndedException)
            {
                return null;
            }
        }
        // Read off the window's thread, which a slow disk would hold.
        (string own, string common) = directories.Value;
        return await Task.Run(() => GitLocks.In(own, common), CancellationToken.None);
    }

    /// <summary>Runs Git to its end, until <paramref name="stop"/> ends it: <see cref="LookAsync(string[])"/> and
    /// <see cref="ChangeAsync(string[])"/> say what stops it.</summary>
    /// <exception cref="ChildEndedException">It was ended.</exception>
    private async Task<string> RunAsync(string[] arguments, string? input, CancellationToken stop)
    {
        ProcessStartInfo start = new(program) { WorkingDirectory = Root };
        // Paths are names, never patterns. Not for stash, which takes none here and names ":/" itself: read literally,
        // that leaves the new files it stashed where they were.
        string[] literal = arguments[0] == "stash" ? [] : ["--literal-pathspecs"];
        foreach (string argument in (string[])[.. literal, .. Careful, .. arguments])
        {
            start.ArgumentList.Add(argument);
        }
        // No one can answer a prompt here.
        GitPrompts.Refuse(start);
        // Looking at the status must not take the lock a commit in a terminal needs.
        start.Environment["GIT_OPTIONAL_LOCKS"] = "0";
        try
        {
            ChildResult ran = await ChildProcesses.RunAsync(start, openFolder, ChildLimit.None, input, letGo: true, cancel: stop);
            string complaint = ran.Errors.Trim();
            return ran.ExitCode == 0
                ? ran.Output
                : throw new GitException(GitPrompts.Explain(complaint.Length > 0 ? complaint : ran.Output.Trim()));
        }
        catch (Exception failed) when (failed is Win32Exception or IOException)
        {
            throw new GitException(failed.Message);
        }
    }
}
