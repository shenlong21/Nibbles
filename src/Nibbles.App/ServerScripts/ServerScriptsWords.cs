namespace Nibbles.App.ServerScripts;

/// <summary>Every word running a script on a server says: the nudge before a run, the arguments' dialog and notice, the
/// refusals. The page's own items (Run, Make Executable and Run, Set Arguments…), which the nudge's button repeats, are
/// <c>ServerFilesWords</c>'s; the connection dialog's box that turns the nudge back on is <c>ConnectionsWords</c>'s.</summary>
internal static class ServerScriptsWords
{
    public const string NudgeTitle = "Run on the Server?";

    public const string MakeTitle = "Make Executable?";

    /// <summary>The box of the nudge: ticked, the choice is kept with the connection.</summary>
    public const string DontAskAgain = "Don't ask again for this server";

    public const string SetArgumentsAction = "Set Script Arguments";

    /// <summary>Run Script's name while a file on a server is in front: the whole file runs there, never a selection (R5,
    /// F3).</summary>
    public const string RunScript = "Run Script";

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
}
