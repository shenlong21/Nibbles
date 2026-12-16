using System.Globalization;
using Nibbles.Core.Remote;

namespace Nibbles.App.ServerFiles;

/// <summary>Every word the server explorer says: the menu item, the page's states, the status bar's, the dialogs', the
/// refusals and the limit's.</summary>
internal static class ServerFilesWords
{
    /// <summary>A connection's menu item, and its palette entry's start.</summary>
    public const string ExploreFiles = "Explore Files";

    public const string Reconnect = "Reconnect to Server";

    public const string ReconnectWhy = "no server is disconnected";

    public const string RefreshFolder = "Refresh Folder";

    public const string RefreshWhy = "no server's folder is shown";

    public const string FolderUp = "Go to Parent Folder";

    public const string TypePath = "Type a Path";

    public const string RefreshTip = "Refresh";

    public const string Open = "Open";

    public const string CopyPath = "Copy Path";

    public const string OpenPage = "Open";

    public const string ReconnectLink = "Reconnect";

    public const string TryAgainLink = "Try Again";

    public const string TerminalLink = "Log in in a terminal";

    public const string NoSftp = "This server does not offer SFTP";

    public const string EmptyFolder = "This folder is empty";

    public const string NotText = "This is not a text file.";

    public const string NotOnThisComputer = "needs a file on this computer";

    public const string SaveAgain = "Save Again";

    public const string ReloadFromServer = "Reload from Server";

    public const string Restore = "Restore";

    public const string KeepBackup = "Keep the Backup";

    public const string DeleteBackup = "Delete Backup";

    public const string Overwrite = "Overwrite";

    public const string Save = "Save";

    public const string DontSave = "Don't Save";

    public static string Connecting(string address) => $"Connecting to {address}…";

    public static string Connected(string address) => $"Connected to {address}";

    public static string Disconnected(string address) => $"Disconnected from {address} — click to reconnect";

    public static string Tip(string address, string? why) => why is null ? $"The session with {address}" : $"{why} Click to log in again.";

    public static string PageTip(string address, string folder) => $"sftp://{address}{folder}";

    public static string TabTitle(string name, string address) => $"{name} — {address}";

    /// <summary>The address a remote file or page is named by: the user and host, with the port where it is not the usual.</summary>
    public static string Key(Connection connection, string path) =>
        $"sftp://{connection.User}@{connection.Host}{(connection.Port == 22 ? string.Empty : ":" + connection.Port.ToString(CultureInfo.InvariantCulture))}{path}";

    public static string TooLarge(string name, long size) =>
        $"{name} is {Megabytes(size)}; files over {Megabytes(RemoteLimits.LargestFile)} are not opened from a server. The terminal can page through it.";

    public static string Megabytes(long bytes) => $"{(bytes / (1024.0 * 1024.0)).ToString("0.#", CultureInfo.InvariantCulture)} MB";

    public static string CouldNotOpen(string name, string why) => $"Could not open {name}: {why}";

    public static string Saved(string name) => $"Saved {name}";

    public static string SavedInPlace(string name, SaveOutcome outcome, string address, string folder)
    {
        string why = outcome.Reason switch
        {
            InPlaceReason.Folder => $"{outcome.Detail} may not be written",
            InPlaceReason.Owner => $"{name} is owned by {outcome.Detail}",
            InPlaceReason.Group => $"{name} belongs to the group {outcome.Detail}",
            InPlaceReason.Mode => "its mode could not be copied",
            InPlaceReason.Link => $"{name} is a link",
            InPlaceReason.NoSwap => "the server cannot swap files",
            InPlaceReason.Swap => $"the swap was refused ({outcome.Detail})",
            _ => $"{name} could not be swapped",
        };
        string left = outcome.Left is { } path ? $" {path} could not be removed on {address}." : string.Empty;
        return outcome.NoBackup
            ? $"Saved in place, no backup: {folder} may not be written.{left}"
            : $"Saved in place: {why}.{left}";
    }

    public static string Denied(string name, string address) =>
        $"You may not write {name} on {address} (Permission denied). Your edits are kept.";

    public static string Dropped(string name, string address, string? temporary, string? backup) =>
        $"The connection to {address} was lost, so {name} was not saved. Reconnect to save." +
        (temporary is null ? string.Empty : $" {temporary} may be left on the server and is removed after Reconnect.") +
        (backup is null ? string.Empty : $" The file before the save is in {backup}.") +
        " Your edits are kept.";

    public static string Differs(string name, long at, string? backup) =>
        $"{name} on the server does not hold what was saved (it differs from byte {at.ToString("N0", CultureInfo.InvariantCulture)}). Your edits are kept." +
        (backup is null ? string.Empty : $" The file before the save is in {backup}.");

    public static string NotSaved(string why, string? backup) =>
        $"{why} Your edits are kept." + (backup is null ? string.Empty : $" The file before the save is in {backup}.");

    public static string NoUnicode(string encoding) => $"A character cannot be saved as {encoding}.";

    public static string InPieces => "This file is shown in pieces and is never written back.";

    public const string ChangedTitle = "File changed on the server";

    public static string Changed(string name, string address) => $"{name} was changed on {address} since it was opened. Overwrite it with your version, or load the server's?";

    public static string CloseTitle => "Unsaved file";

    public static string CloseQuestion(string name) => $"Save {name} to the server before closing it?";

    public static string UnfinishedSave(string name, string backup) =>
        $"A save of {name} did not finish. The file before it is in {backup}.";

    public static string Restored(string name) => $"Put {name} back as it was before the save";

    public static string Kept(string backup) => $"The backup stays on the server: {backup}";

    public static string UnknownHostTitle(string name) => $"New server: {name}";

    public const string Trust = "Trust and connect";

    public static string UnknownHost(string host, string type, string fingerprint) =>
        $"The authenticity of host '{host}' can't be established. The {type} key fingerprint is {fingerprint}. Are you sure you want to continue connecting?";

    public static string SecretTitle(string name) => name;

    public static string SaveFirst(string name) => $"Save or let go of the edits to {name} before reading it again.";

    public static string ReadAgain(string name) => $"Read {name} again from the server";
}
