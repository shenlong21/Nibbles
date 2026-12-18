namespace Nibbles.App.ServerScripts;

/// <summary>Every word running a script on a server says: the nudge before a run, the arguments' dialog and notice, the
/// refusals, and the connection dialog's box that turns the nudge back on. The page's own items (Run, Make Executable and Run,
/// Set Arguments…) are <c>ServerFilesWords</c>'s.</summary>
internal static class ServerScriptsWords
{
    /// <summary>The words of the connection dialog's box that asks before a script runs on the server.</summary>
    public const string AskBeforeRunning = "Ask before running a script on this server";

    public const string NudgeTitle = "Run on the Server?";

    public const string MakeTitle = "Make Executable?";

    public const string Run = "Run";

    public const string MakeExecutableAndRun = "Make Executable and Run";

    /// <summary>The box of the nudge: ticked, the choice is kept with the connection.</summary>
    public const string DontAskAgain = "Don't ask again for this server";

    public const string SetArgumentsAction = "Set Script Arguments";

    public const string SetArgumentsWhy = "no script on a server is in front";

    public const string Clear = "Clear";

    /// <summary>What the nudge says: the file runs on the server, in its terminal, not here; then the line that is typed.</summary>
    public static string Nudge(string name, string server, string address, string line) =>
        $"{name} runs on {server} ({address}), in its terminal, not on this computer.\n\nThis is typed there:\n{line}";

    /// <summary>What the nudge adds where the run bit is added first.</summary>
    public static string BitAdded(string before, string after) => $"Its run bit is added first: {before} becomes {after}.";

    /// <summary>What the question says where the nudge is off for the server and only the run bit is to be asked.</summary>
    public static string NotExecutable(string name, string user, string before, string after) =>
        $"{name} cannot be run by {user} as it is ({before}). Its run bit is added first: {before} becomes {after}.";

    public static string ArgumentsDialogTitle(string name) => $"Arguments for {name}";

    public static string RunsWith(string arguments) => $"Runs with arguments: {arguments}";

    public static string StillCannot(string name, string user, string permissions) => $"{name} still cannot be run by {user}: {permissions}.";

    public static string NameHoldsLineBreak(string name) => $"{name} cannot be run: its name or its folder holds a line break.";

    public static string LoginEnded(string server) => $"The login to {server} ended before it was ready; nothing was typed.";
}
