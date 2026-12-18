namespace Nibbles.App.Connections;

/// <summary>The words Connections says that no other feature owns: the connection dialog's box that asks before a script
/// runs, and the note of a login that ended before a script could be typed into it.</summary>
internal static class ConnectionsWords
{
    /// <summary>The connection dialog's box that asks before a script runs on the server.</summary>
    public const string AskBeforeRunning = "Ask before running a script on this server";

    public static string LoginEnded(string server) => $"The login to {server} ended before it was ready; nothing was typed.";
}
