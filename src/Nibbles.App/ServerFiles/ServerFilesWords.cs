using System.Globalization;
using Nibbles.App.ScriptArguments;
using Nibbles.Core.Remote;
using Nibbles.Core.Transfers;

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

    public const string NewFile = "New File…";

    public const string NewFolder = "New Folder…";

    public const string NewFileTitle = "New File";

    public const string NewFolderTitle = "New Folder";

    public const string NewFileTip = "New File";

    public const string NewFolderTip = "New Folder";

    public const string Cut = "Cut";

    public const string Paste = "Paste";

    public const string RenameItem = "Rename…";

    public const string RenameTitle = "Rename";

    public const string DeleteItem = "Delete";

    public const string DeleteTitle = "Delete";

    public const string CopyAsScp = "Copy as user@host:/path";

    public const string Replace = "Replace";

    public const string Skip = "Skip";

    public const string Close = "Close";

    public const string ClashTitle = "Already there";

    public const string NothingChosen = "no row is chosen";

    public const string OneRowOnly = "more than one row is chosen";

    public const string NothingCut = "nothing was cut";

    public const string ReconnectLink = "Reconnect";

    public const string TryAgainLink = "Try Again";

    public const string TerminalLink = "Log in in a terminal";

    public const string NoSftp = "This server does not offer SFTP";

    public const string EmptyFolder = "This folder is empty";

    /// <summary>What a link row says beside its name, by what it leads to.</summary>
    public const string LinkToFolder = "-> folder";

    public const string LinkToFile = "-> file";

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

    public static string TabTitle(string name, string address) => $"{name} — {address}";

    /// <summary>The address a remote file or page is named by: the user and host, with the port where it is not the usual.</summary>
    public static string Key(Connection connection, string path) =>
        $"sftp://{connection.User}@{connection.Host}{(connection.Port == 22 ? string.Empty : ":" + connection.Port.ToString(CultureInfo.InvariantCulture))}{path}";

    public static string TooLarge(string name, long size) =>
        $"{name} is {Megabytes(size)}; files over {Megabytes(RemoteLimits.LargestFile)} are not opened from a server. The terminal can page through it.";

    private static string Megabytes(long bytes) => $"{(bytes / (1024.0 * 1024.0)).ToString("0.#", CultureInfo.InvariantCulture)} MB";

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

    /// <summary>The refusal that offers sudo; for a sudoers file it says first that visudo checks it.</summary>
    public static string Denied(string name, string address, string path) =>
        Denied(name, address) + (SudoCommand.IsSudoersName(path) ? " " + SudoersLine : string.Empty);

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

    // ---- saving with sudo ----

    /// <summary>The banner's button, offered beside the refusal.</summary>
    public const string SaveWithSudo = "Save with sudo…";

    /// <summary>The palette's entry.</summary>
    public const string SaveWithSudoAction = "Save with Sudo";

    public const string SaveWithSudoWhy = "no save of this file was refused for permission";

    /// <summary>The password dialog's and the notice's title.</summary>
    public const string SudoTitle = "Save with sudo";

    /// <summary>The chip at the end of the path bar while the tab saves with sudo, and its tip.</summary>
    public const string SavedWithSudoChip = "Saved with sudo";

    public const string SavedWithSudoTip = "Saved with sudo: later saves of this file use sudo while its tab is open.";

    /// <summary>What a person is told before a sudoers file is saved.</summary>
    public const string SudoersLine = "A sudoers file is saved only after visudo checks it; a file that fails the check is not saved.";

    public const string CheckAndSave = "Check and Save";

    public static string SudoQuestion(string address, string user, bool refused, bool sudoers) =>
        (refused ? "The password was not accepted.\n" : string.Empty)
        + $"Password for sudo on {address} (the password of {user}):"
        + (sudoers ? "\n" + SudoersLine : string.Empty);

    /// <summary>What a login's own question is called when it is for the second login sudo needs.</summary>
    public static string ForSudoLogin(string prompt) => $"For the login sudo needs. {prompt}";

    public static string SavedWithSudo(string name) => $"Saved {name} with sudo";

    public static string SudoCancelled(string name) => $"{name} was not saved: no sudo password was given. Your edits are kept.";

    public static string SudoersDeclined(string name) => $"{name} was not saved: you chose not to have visudo check it. Your edits are kept.";

    public static string SudoRefused(SudoFailure failed, string name, string address)
    {
        string words = failed.Message;
        return failed.Answer switch
        {
            SudoAnswer.Cancelled => SudoCancelled(name),
            SudoAnswer.Declined => SudoersDeclined(name),
            SudoAnswer.WrongPassword => "The password was not accepted. Your edits are kept.",
            SudoAnswer.NotAllowed => $"{Sentence(words)} Your edits are kept.",
            SudoAnswer.NeedsTty => $"sudo on {address} needs a terminal, so Nibbles cannot save with it. Your edits are kept.",
            SudoAnswer.NoSudo => $"{address} has no sudo. Your edits are kept.",
            SudoAnswer.NoVisudo => $"{address} has no visudo, so a sudoers file cannot be checked and is not saved. Your edits are kept.",
            SudoAnswer.NoMoveOver => $"mv on {address} has no -T, which Nibbles needs to put a file in place with sudo safely, so nothing was written. Your edits are kept.",
            SudoAnswer.IsLink => $"{name} is a link, which Nibbles does not save with sudo: open the file it leads to and save that. Your edits are kept.",
            SudoAnswer.StepFailed when failed.Step == SudoStep.Resolve =>
                $"{name} on {address} is not where it was opened (it became a link, or its folder is elsewhere now), so nothing was written. Your edits are kept.",
            SudoAnswer.CheckFailed => $"visudo refused the file; it was not saved. Your edits are kept.\n{CheckLines(words)}",
            _ => NotSaved(words.Length == 0 ? $"{name} could not be saved with sudo." : Sentence(words), null),
        };
    }

    private static string Sentence(string words) => words.Length == 0 || words.EndsWith('.') ? words : words + ".";

    /// <summary>visudo's message and the line it found fault with, without the pointer under it (it only lines up in a fixed
    /// width).</summary>
    private static string CheckLines(string words) =>
        string.Join('\n', words.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Trim() is { Length: > 0 } text && text != "^").Take(3));

    public static string SaveFirst(string name) => $"Save or let go of the edits to {name} before reading it again.";

    public static string ReadAgain(string name) => $"Read {name} again from the server";

    // ---- changes: new, rename, delete, move ----

    /// <summary>A name that is taken: nothing was written over it.</summary>
    public static string NameTaken(string name) => $"{name} is there already: nothing was changed.";

    public static string CouldNotMake(string name, string why) => $"Could not make {name}: {why}";

    public static string CouldNotRename(string name, string why) => $"Could not rename {name}: {why}";

    public static string CouldNotDelete(string name, string why) => $"Could not delete {name}: {why}";

    public static string CouldNotMove(string name, string why) => $"Could not move {name}: {why}";

    public static string Made(string name) => $"Made {name}";

    public static string Renamed(string from, string to) => $"Renamed {from} to {to}";

    public static string BeingSaved(string name) => $"{name} is being saved: try again when it is done.";

    public static string Counting(string name) => $"Counting what is in {name}…";

    // ---- scripts: the terminal, the run items, the run bits ----

    public const string Run = "Run";

    public const string MakeExecutableAndRun = "Make Executable and Run";

    public const string SetArguments = ScriptArgumentsWords.SetArguments;

    public const string MakeExecutable = "Make Executable";

    public const string RemoveExecutable = "Remove Executable";

    /// <summary>Why Run and Set Arguments… are greyed on a link: a link is neither run nor given a mode here.</summary>
    public const string LinkNotRun = "a link is not run here: open the file it leads to";

    /// <summary>Why the run bit is not set where only folders and links are chosen.</summary>
    public const string OnlyFilesHaveModes = "only a file's run bit is set here";

    public const string NoOneMayRead = "No one may read it, so nothing can run it.";

    /// <summary>The tip of the page's Terminal button.</summary>
    public static string TerminalTip(string name) => $"Terminal on {name}";

    public static string CouldNotMakeExecutable(string name, string why) => $"Could not make {name} executable: {why}";

    /// <summary>What the status bar says after the run bits were changed: <paramref name="done"/> of <paramref name="wanted"/>
    /// files were, and the first refusal is named with the server's words.</summary>
    public static string ModeChanged(bool add, string firstName, int done, int wanted, string? failedName, string? why)
    {
        string verb = add ? "executable" : "not executable";
        if (failedName is null)
        {
            return wanted == 1 ? $"Made {firstName} {verb}" : $"Made {wanted.ToString(CultureInfo.InvariantCulture)} files {verb}";
        }
        return wanted == 1
            ? (add ? CouldNotMakeExecutable(failedName, why ?? string.Empty) : $"Could not take the run bit from {failedName}: {why}")
            : $"Made {done.ToString(CultureInfo.InvariantCulture)} of {wanted.ToString(CultureInfo.InvariantCulture)} {verb}. {failedName}: {why}";
    }

    public static string NothingToChange(bool add) => add ? "Nothing to make executable here." : "Nothing here is executable.";

    public static string RunNotSaved(string name) => $"{name} was not run: it is not saved.";

    public static string RunWhileSaving(string name) => $"{name} was not run: it is being saved. Run it again when it is.";

    public static string RunGone(string name) => $"{name} was not run: it was deleted from the server.";


    /// <summary>The count of what a folder holds, as it is said in the question.</summary>
    public static string Holding(TreeCount count)
    {
        string files = count.Files == 1 ? "1 file" : $"{count.Files.ToString("N0", CultureInfo.InvariantCulture)} files";
        string folders = count.Folders == 1 ? "1 folder" : $"{count.Folders.ToString("N0", CultureInfo.InvariantCulture)} folders";
        if (count.Files > 0 && count.Folders > 0)
        {
            return $"{files} and {folders}";
        }
        return count.Files > 0 ? files : folders;
    }

    private const string NoBin = "A server has no Recycle Bin: this cannot be undone.";

    /// <summary>What Delete asks of one row; <paramref name="held"/> is what a folder holds (null for a file or a link).</summary>
    public static string DeleteQuestion(RemoteEntry entry, TreeCount? held)
    {
        if (entry.Kind == RemoteKind.Link)
        {
            return $"Delete the link {entry.Name}? What it points to is not touched. {NoBin}";
        }
        if (held is { } count && (count.Files > 0 || count.Folders > 0))
        {
            return $"Delete {entry.Name} and the {Holding(count)} in it? This cannot be undone.";
        }
        return $"Delete {entry.Name}? {NoBin}";
    }

    /// <summary>What Delete asks of several rows, the rows listed under it by the dialog.</summary>
    public static string DeleteQuestion(int rows, TreeCount held) => held is { Files: 0, Folders: 0 }
        ? $"Delete these {rows} items? {NoBin}"
        : $"Delete these {rows} items and the {Holding(held)} in them? This cannot be undone.";

    public static string Deleted(string name) => $"Deleted {name}";

    public static string Items(int rows) => $"{rows} items";

    public static string DeletedMany(int rows) => $"Deleted {rows} items";

    public static string DeletedSome(int done, string why) => $"Deleted {done} {(done == 1 ? "entry" : "entries")}, then it stopped: {why}";

    public static string Gone(string name, string address) => $"{name} was deleted from {address}.";

    public static string CutThese(int rows, string name) => rows == 1 ? $"Cut {name}: paste to move it." : $"Cut {rows} items: paste to move them.";

    public static string Moved(string name, string folder) => $"Moved {name} to {folder}";

    public static string MovedMany(int moved, string folder, int skipped, int failed, string? first, bool stopped)
    {
        List<string> parts = [$"Moved {moved} to {folder}"];
        if (skipped > 0)
        {
            parts.Add($"{skipped} skipped");
        }
        if (failed > 0)
        {
            parts.Add($"{failed} failed");
        }
        if (stopped)
        {
            parts.Add("stopped");
        }
        return string.Join(", ", parts) + (first is null ? string.Empty : $": {first}");
    }

    public static string AlreadyThere(string name) => $"{name} is in that folder already.";

    /// <summary>What a move asks when a file of the name is in the folder already.</summary>
    public static string MoveClash(Clash clash) =>
        $"{clash.Name} is in {clash.Folder} already ({Detail(clash.Existing)}). Replace it with the one being moved ({Detail(clash.Incoming)})?";

    private static string Detail(SideEntry side) =>
        $"{Kilobytes(side.Size)}, {side.Modified.ToLocalTime().ToString("MMM d HH:mm", CultureInfo.InvariantCulture)}";

    private static string Kilobytes(long bytes) => bytes < 1024 ? $"{bytes} B" : $"{(bytes / 1024.0).ToString("0.#", CultureInfo.InvariantCulture)} KB";


    public const string CutElsewhere = "what was cut is on another server";

    // ---- transfers: upload and download ----

    public const string UploadFiles = "Upload Files…";

    public const string UploadFolder = "Upload Folder…";

    public const string DownloadItem = "Download…";

    public const string UploadTip = "Upload Files";

    public const string UploadFilesTitle = "Upload Files";

    public const string UploadFolderTitle = "Upload Folder";

    public const string DownloadTitle = "Download To";

    public const string StopTransferTip = "Click to stop the transfer";

    public const string StopWorkTip = "Click to stop";

    /// <summary>The status item while a folder is deleted: how many entries are gone so far.</summary>
    public static string Deleting(string name, int done) => $"Deleting {name}… {done.ToString("N0", CultureInfo.InvariantCulture)} deleted";

    public static string CountStopped(string name) => $"Stopped counting what is in {name}: nothing was deleted.";

    public static string DeleteStopped(int done) => $"Stopped: deleted {done.ToString("N0", CultureInfo.InvariantCulture)} {(done == 1 ? "entry" : "entries")}; the rest is left.";

    public const string StopTransfer = "Stop Server Transfer";

    public const string StopTransferWhy = "no server transfer is running";

    public const string ShowAll = "Show All";

    public const string Dismiss = "Dismiss";

    public const string StopAndClose = "Stop and Close";

    public const string TransferClosingTitle = "A transfer is running";

    public const string TransferClosing = "A transfer to or from a server is still running. Stop it and close the window?";

    public const string NotCopiedTitle = "Not copied";

    public const string StoppedBeforeItBegan = "The transfer was stopped before it began.";

    /// <summary>The status item while a transfer runs: what is done of the files and the bytes, and where.</summary>
    public static string Progress(bool upload, TransferProgress? seen, string address, int waiting)
    {
        string verb = upload ? "Uploading" : "Downloading";
        string waits = waiting > 0 ? $" (+{waiting} waiting)" : string.Empty;
        if (seen is null || seen.FilesTotal == 0 && seen.BytesTotal == 0)
        {
            return $"{verb}… — {address}{waits}";
        }
        string files = seen.FilesTotal == 1 ? "1 file" : $"{seen.FilesTotal.ToString("N0", CultureInfo.InvariantCulture)} files";
        return $"{verb} {seen.FilesDone.ToString("N0", CultureInfo.InvariantCulture)} of {files} · {Amounts(seen.BytesDone, seen.BytesTotal)} — {address}{waits}";
    }

    /// <summary>Two amounts of bytes in the unit the larger is best told in: <c>4.2 of 18.0 MB</c>.</summary>
    public static string Amounts(long done, long total)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        int unit = 0;
        double scale = 1;
        while (unit < units.Length - 1 && total / scale >= 1024)
        {
            scale *= 1024;
            unit++;
        }
        string format = unit == 0 ? "0" : "0.0";
        return $"{(done / scale).ToString(format, CultureInfo.InvariantCulture)} of {(total / scale).ToString(format, CultureInfo.InvariantCulture)} {units[unit]}";
    }

    /// <summary>What an upload asks when a file of the name is on the server already.</summary>
    public static string UploadClash(Clash clash) =>
        $"{clash.Name} is in {clash.Folder} already ({Detail(clash.Existing)}). Replace it with the one from this computer ({Detail(clash.Incoming)})?";

    /// <summary>What a download asks when a file of the name is on this computer already.</summary>
    public static string DownloadClash(Clash clash) =>
        $"{clash.Name} is in {clash.Folder} already ({Detail(clash.Existing)}). Replace it with the one from the server ({Detail(clash.Incoming)})?";

    /// <summary>What the status bar says when a transfer is over, and the banner's first line where a file failed.</summary>
    public static string Done(bool upload, TransferReport report, string folder, string address, int filesDone, int filesTotal)
    {
        string files = report.Copied == 1 ? "1 file" : $"{report.Copied.ToString("N0", CultureInfo.InvariantCulture)} files";
        List<string> parts = [];
        if (report.Skipped > 0)
        {
            parts.Add($"{report.Skipped} skipped");
        }
        if (report.Failed.Count > 0)
        {
            parts.Add($"{report.Failed.Count} failed");
        }
        string tail = parts.Count == 0 ? "." : $": {string.Join(", ", parts)}.";
        string head = upload ? $"Uploaded {files} to {folder} on {address}" : $"Downloaded {files} to {folder} from {address}";
        if (report.Disconnected is { } why)
        {
            return $"{why} The transfer stopped after {filesDone} of {filesTotal} files; {head}{tail}";
        }
        return report.Stopped ? $"Stopped after {filesDone} of {filesTotal} files. {head}{tail}" : head + tail;
    }

    /// <summary>The banner over the page where files failed: the first, in the words of the server or the disk.</summary>
    public static string NotCopied(TransferReport report) =>
        report.Failed.Count == 1
            ? $"{Named(report.Failed[0].Path)} was not copied: {report.Failed[0].Words}"
            : $"{report.Failed.Count} files were not copied. First: {Named(report.Failed[0].Path)}: {report.Failed[0].Words}";

    /// <summary>The last name of a path of either side: a server's, or this computer's (Windows' backslash too).</summary>
    private static string Named(string path)
    {
        string whole = path.TrimEnd('/', '\\');
        return whole[(whole.LastIndexOfAny(['/', '\\']) + 1)..];
    }

    /// <summary>Every file that was not copied or was skipped, with its words, one a line.</summary>
    public static string NotCopiedList(TransferReport report) =>
        string.Join(Environment.NewLine, report.Failed.Select(note => $"{note.Path}: {note.Words}").Concat(report.Skips.Select(note => note.Words)));

}
