using Nibbles.Core.SourceControl;

namespace Nibbles.App.SourceControl;

/// <summary>A Git operation that changes something, as the window runs it: one at a time, whoever began it (the panel, the
/// menu, the branch drop-down or the palette). <paramref name="Words"/> say what is under way.</summary>
internal sealed record GitJob(string Words, Func<Git, CancellationToken, Task> Run)
{
    /// <summary>Whether it writes the folder's files, so that every editor is saved first.</summary>
    public bool ChangesFiles { get; init; }

    /// <summary>Whether the person can stop it: a fetch, pull, push or commit.</summary>
    public bool CanStop { get; init; }

    /// <summary>Whether it sends to a server, which ending it may come too late for.</summary>
    public bool Sends { get; init; }

    /// <summary>One too short to be worth saying in the panel's report bar (a stage).</summary>
    public bool Quiet { get; init; }

    /// <summary>The repository it is for, whichever is open by the time it runs; null for the one that is open.</summary>
    public Git? For { get; init; }

    public static GitJob Fetch { get; } = new("Fetching…", (repository, stop) => repository.FetchAsync(stop)) { CanStop = true };

    public static GitJob Pull { get; } = new("Pulling…", (repository, stop) => repository.PullAsync(stop)) { CanStop = true, ChangesFiles = true };

    public static GitJob Push(GitStatus status) =>
        new("Pushing…", (repository, stop) => repository.PushAsync(status, stop)) { CanStop = true, Sends = true };

    public static GitJob Commit(Func<Git, CancellationToken, Task> run) => new("Committing…", run) { CanStop = true };

    /// <summary>Puts every change away, under <paramref name="message"/> where it is not empty.</summary>
    public static GitJob Stash(string message) => Of("Stashing…", repository => repository.StashAsync(message), changesFiles: true);

    public static GitJob Pop(GitStash stash) => Of("Popping…", repository => repository.PopAsync(stash), changesFiles: true);

    public static GitJob Ignore(IReadOnlyList<GitChange> changes, bool changesFiles = false) =>
        Briefly("Adding to .gitignore…", repository => repository.IgnoreAsync(changes), changesFiles);

    /// <summary>Any other: it has Git's limit and no Stop.</summary>
    public static GitJob Of(string words, Func<Git, Task> run, bool changesFiles = false) =>
        new(words, (repository, _) => run(repository)) { ChangesFiles = changesFiles };

    /// <summary>A stage, an unstage or a rule added: done at once, so the panel says nothing of it.</summary>
    public static GitJob Briefly(string words, Func<Git, Task> run, bool changesFiles = false) =>
        Of(words, run, changesFiles) with { Quiet = true };
}

/// <summary>How a <see cref="GitJob"/> went. <paramref name="Stopped"/> is that the person asked for it to stop, which one that
/// was already done cannot heed; <paramref name="Failed"/> is what is still to be said of one that did not succeed.</summary>
internal sealed record GitDone(bool Succeeded, bool Stopped = false, string? Failed = null);

/// <summary>What the window says about Git's work.</summary>
internal static class GitWords
{
    public const string Stop = "Stop";
    public const string StopCommand = "Stop Git";
    public const string StopPalette = "Git: Stop";
    public const string StopWhy = "no fetch, pull, push or commit is running";
    public const string Stopping = "Stopping…";
    public const string StopTip = "Click to stop Git";
    public const string StoppingTip = "Waiting for Git to end";
    public const string TryAgain = "Try Again";
    public const string Reading = "Reading…";
    public const string MayHaveReached = "The push may already have reached the server.";
    public const string CommittedNotPushed = "The commit was already made when Git was stopped. It was not pushed.";

    public static string Busy(string words, bool canStop) =>
        $"Git is busy ({words.TrimEnd('…')}): wait for it{(canStop ? ", or stop it" : string.Empty)}.";
}
