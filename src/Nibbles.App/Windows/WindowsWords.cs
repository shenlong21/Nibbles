using Nibbles.Core.State;

namespace Nibbles.App.Windows;

/// <summary>The words about what Nibbles keeps between runs, told in a window's notice.</summary>
internal static class WindowsWords
{
    public const string Dismiss = "Dismiss";

    /// <summary>Said in the front window of a path handed over that is not there.</summary>
    public static string NotThere(string path) => $"{path} is not there.";

    /// <summary>What to tell of a kept file that was not read: set aside, or not written from now on. Null where there is
    /// nothing to tell.</summary>
    public static string? Of(KeptFile? kept)
    {
        if (kept is null)
        {
            return null;
        }
        string name = Path.GetFileName(kept.Path);
        if (kept.Closed)
        {
            return $"{name} could not be read, so it is not written until Nibbles is started again. The defaults are used.";
        }
        return kept.SetAside is { } aside
            ? $"{name} was damaged and was set aside as {Path.GetFileName(aside)}. The defaults are used."
            : null;
    }
}
