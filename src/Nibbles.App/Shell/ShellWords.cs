namespace Nibbles.App.Shell;

/// <summary>What the window itself says in its status bar.</summary>
internal static class ShellWords
{
    /// <summary>Said while the window waits for the second key of a two-key command.</summary>
    public static string WaitingForSecondKey(string firstKey) => $"({firstKey}) was pressed. Waiting for the second key of the chord…";

    /// <summary>Said when the keys of a command are pressed where it cannot run: its name and why.</summary>
    public static string CannotRun(string command, string why) => $"{command}: {why}";
}
