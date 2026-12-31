using Nibbles.Core.Files;
using Nibbles.Core.State;

namespace Nibbles.App.Windows;

/// <summary>The words about what Nibbles keeps between runs, told in a window's notice.</summary>
internal static class WindowsWords
{
    public const string Dismiss = "Dismiss";

    /// <summary>The status bar's item in a window that keeps nothing.</summary>
    public const string NotKept = "Not kept";

    /// <summary>Why a Nibbles keeps nothing, as the actions it has turned off say it.</summary>
    public static string KeepsNothing(ApartReason why) => "this window keeps nothing, as " + why switch
    {
        ApartReason.NoAnswer => "the Nibbles already running did not answer",
        ApartReason.Refused => "the Nibbles already running may not be reached (one of the two runs as administrator or another user)",
        ApartReason.OtherSession => "Nibbles is already running in another session, such as a remote desktop",
        ApartReason.CannotWrite => "Nibbles cannot write its data folder",
        _ => "Nibbles could not hand over to the one already running",
    };

    /// <summary>The same as a sentence, for the status item's tip.</summary>
    public static string NotKeptTip(string why) => char.ToUpperInvariant(why[0]) + why[1..] + ".";

    /// <summary>The window notice of a Nibbles that keeps nothing.</summary>
    public static string Apart(string why) =>
        $"{NotKeptTip(why)} Settings, tabs and saved connections are not written, there are no untitled files, and updates are not looked for. Files are saved as always.";

    /// <summary>What a kept file that was not read is in a window that writes none: the defaults. Null where it was read or
    /// is not there.</summary>
    public static string? Unread(KeptFile? kept, string instead = Defaults) => kept is { State: KeptState.Damaged or KeptState.Held }
        ? $"{Path.GetFileName(kept.Path)} could not be read. {instead}"
        : null;

    /// <summary>What stands in for a kept file of settings or tabs that was not read.</summary>
    private const string Defaults = "The defaults are used.";

    /// <summary>What stands in for a list of trusted folders that was not read.</summary>
    public const string NothingTrusted = "Nothing in it is trusted.";

    /// <summary>Said in the folder's window as a start brings back text typed with no folder open.</summary>
    public const string TextBehind = "Text typed with no folder open is in another window.";

    /// <summary>Said of a path, named at a start, handed over or last left, that could not be opened.</summary>
    public static string NotOpened(string path, PathFound found) =>
        found == PathFound.NoAnswer ? $"{path} did not answer." : $"{path} is not there.";

    /// <summary>What to tell of a kept file that was not read: set aside, or not written from now on. Null where there is
    /// nothing to tell.</summary>
    public static string? Of(KeptFile? kept, string instead = Defaults)
    {
        if (kept is null)
        {
            return null;
        }
        string name = Path.GetFileName(kept.Path);
        if (kept.Closed)
        {
            return $"{name} could not be read, so it is not written until Nibbles is started again. {instead}";
        }
        return kept.SetAside is { } aside
            ? $"{name} was damaged and was set aside as {Path.GetFileName(aside)}. {instead}"
            : null;
    }
}
