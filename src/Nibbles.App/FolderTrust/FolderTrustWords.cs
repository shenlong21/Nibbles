using Nibbles.Core.Files;
using Nibbles.Core.Trust;

namespace Nibbles.App.FolderTrust;

/// <summary>Every word of the question whether a folder is trusted.</summary>
internal static class FolderTrustWords
{
    public const string Title = "Trust this folder?";

    public const string Trust = "Trust";

    public const string TrustParent = "Trust Parent Folder";

    public const string Refuse = "Open Without Trusting";

    /// <summary>What trusting lets run.</summary>
    public const string Runs = "If you trust it, Nibbles may run other programs for it: Git, including anything a repository has set up "
        + "for Git to run, and language servers (the helpers behind completion and error marks).";

    /// <summary>What still works without.</summary>
    public const string Without = "Without trust you can still read, edit and save every file. Nibbles only leaves those programs off.";

    /// <summary>Told where the disk would not take an answer.</summary>
    public const string NotKept = "Nibbles could not save your answer about the folder, so it holds only until Nibbles is closed.";

    /// <summary>The command, and every button that asks the question again.</summary>
    public const string Ask = "Trust Folder…";

    /// <summary>Said by Source Control and the History window where a repository waits for trust.</summary>
    public const string GitWaits = "This folder is not trusted, so Nibbles runs no Git in it. "
        + "Trust it to see changes, history and branches.";

    /// <summary>Said in its place where there is no Git to run, trusted or not.</summary>
    public const string GitMissing = "This folder is in a Git repository, but Git is not installed, so there is nothing to show.";

    /// <summary>Why a Git command is greyed, as a tip says it after the command's name.</summary>
    public const string GitWhy = "this folder is not trusted";

    /// <summary>The notice over a file whose language server waits.</summary>
    public static string ServerWaits(string server, string extension) =>
        $"{server} would add problems, hover, completion and rename to {extension} files. It is waiting for the folder to be trusted.";

    public const string NotNow = "Not now";

    /// <summary>The button on an answered folder in Settings.</summary>
    public const string Forget = "Forget";

    public const string Trusted = "Trusted.";

    public const string NotTrusted = "Not trusted.";

    /// <summary>Of a disk, a home folder or a folder that holds it.</summary>
    public const string ForItselfAlone = "The answer is for this folder alone, not the folders below it.";

    public const string StaysTrusted = "A folder above it is trusted too, so it stays trusted after Forget.";

    public const string WouldBeTrusted = "A folder above it is trusted, so Forget would make it trusted.";

    public const string ForgetTitle = "Stop trusting this folder?";

    public const string ForgetAndStop = "Stop Git and Forget";

    public const string TurnOnTitle = "Turn folder trust on?";

    public const string TurnOnAndStop = "Stop Git and Turn On";

    /// <summary>Told where the disk would not take a yes that was taken back.</summary>
    public const string StillKept = "Nibbles could not save that. The folder is not trusted until Nibbles is closed, "
        + "and will be trusted again at the next start.";

    public const string WorkingUnderForgotten = "Git is at work under the trust you are taking away:";

    public const string WorkingUnanswered = "Git is at work in a folder you have not trusted:";

    /// <summary>What taking trust from Git's work does.</summary>
    /// <param name="first">Where Git is at work, said above the jobs.</param>
    /// <param name="jobs">What each is doing ("Pushing…") and the folder of its window.</param>
    public static string Stops(string first, IEnumerable<(string Doing, string Folder)> jobs) =>
        first + "\n\n"
        + string.Join('\n', jobs.Select(job => $"{job.Doing.TrimEnd('…')} in {job.Folder}"))
        + "\n\nIf you go on, Git is stopped at once. A push may already have reached the server, files ticked for a commit "
        + "may stay staged, and Git may leave a lock file behind.";

    /// <summary>The folder's own name; a disk has only its path.</summary>
    public static string Name(TrustPlace place) =>
        Path.GetFileName(place.Folder) is { Length: > 0 } name ? name : place.Folder;

    /// <summary>Said where the folder was opened by another name than its own, a link's.</summary>
    public static string? OpenedAs(TrustPlace place) =>
        Paths.Same(place.Named, place.Folder) ? null : $"You opened it by another name: {place.Named}";

    /// <summary>What an answer of Trust takes in.</summary>
    public static string Covers(TrustPlace place)
    {
        string below = place.CoversBelow ? "this folder and everything below it" : "this folder alone, not the folders below it";
        if (place.Top is not { } top)
        {
            return $"Trust is for {below}.";
        }
        if (place.TopIsWide)
        {
            string whose = Paths.Same(top, place.Folder)
                ? "This folder holds a Git repository."
                : $"This folder is part of the Git repository kept in {top}.";
            return $"{whose} That is too much to trust at once, so trust is only for {below}. Git then works on that whole repository.";
        }
        return Paths.Same(top, place.Folder)
            ? "Trust covers the whole Git repository kept here, every folder in it."
            : $"This folder is part of the Git repository in {top}. Trust covers that whole repository.";
    }

    /// <summary>Where the repository keeps its history, when that is elsewhere.</summary>
    public static string? History(TrustPlace place) =>
        place.History is { } history ? $"The repository's history is kept elsewhere, in {history}." : null;

    /// <summary>What the parent's button trusts; null where it is not offered.</summary>
    public static string? Parent(TrustPlace place) =>
        place.Parent is { } parent ? $"{TrustParent} trusts {parent} and everything below it." : null;
}
