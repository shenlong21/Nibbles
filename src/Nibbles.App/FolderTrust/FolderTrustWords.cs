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
