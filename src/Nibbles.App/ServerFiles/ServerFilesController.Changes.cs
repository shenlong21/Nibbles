using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.Core.Remote;
using Nibbles.Core.Transfers;
using Nibbles.Editor;

namespace Nibbles.App.ServerFiles;

/// <summary>
/// What is changed on a server from its page: a new file or folder, a rename, a delete (asked first, a folder counted first), a
/// move (Cut and Paste, or a row dropped on a folder row), and the paths copied. Every step runs on the page's one session, one
/// <see cref="RemoteSession.RunAsync{T}"/> at a time, so the page lists and a file saves between them. After a change the page
/// lists again and keeps the rows chosen; a refusal says the server's words in the status bar and leaves the page as it was. An
/// open file follows a rename or a move, and one deleted keeps its tab and its text, marked as gone.
/// </summary>
internal sealed partial class ServerFilesController
{
    /// <summary>What Cut took: the rows, and the server they are on, until they are pasted.</summary>
    private sealed record ServerCut(Guid ConnectionId, IReadOnlyList<RemoteEntry> Entries);

    private ServerCut? cut;

    /// <summary>Answers a clash (what is there and what comes) with what to do and whether it holds for the rest; a test
    /// answers here, in place of the dialog.</summary>
    internal Func<Clash, Task<ClashAnswer>>? ClashAnswer { get; set; }

    private void WireChanges(PageState state)
    {
        ServerPage page = state.Page;
        page.CopyPathRequested += (rows, scp) => CopyPaths(state, rows, scp);
        page.NewRequested += folder => Observe(NewAsync(state, folder));
        page.RenameRequested += entry => Observe(RenameAsync(state, entry));
        page.DeleteRequested += rows => Observe(DeleteAsync(state, rows));
        page.CutRequested += rows => Cut(state, rows);
        page.PasteRequested += () => Observe(PasteAsync(state));
        page.DroppedRows += (rows, target) => Observe(MoveAsync(state, rows, target.FullPath));
        page.PasteWhy = () => cut is null ? ServerFilesWords.NothingCut
            : cut.ConnectionId != page.Connection.Id ? ServerFilesWords.CutElsewhere : null;
    }

    // ---- copy path ----

    /// <summary>Puts the paths of the rows chosen on the clipboard, one a line (the folder shown where no row is chosen), as
    /// they are or as <c>user@host:/path</c>, through the window's copy so that Paste from History has them.</summary>
    private void CopyPaths(PageState state, IReadOnlyList<RemoteEntry> rows, bool scp)
    {
        IEnumerable<string> paths = rows.Count == 0 ? [state.Page.Folder] : rows.Select(row => row.FullPath);
        string address = state.Page.Connection.Address;
        host.CopyText(string.Join('\n', scp ? paths.Select(path => RemotePath.ScpForm(address, path)) : paths));
    }

    // ---- new ----

    private async Task NewAsync(PageState state, bool folder)
    {
        string where = state.Page.Folder;
        string? asked = await host.AskNameAsync(folder ? ServerFilesWords.NewFolderTitle : ServerFilesWords.NewFileTitle, string.Empty);
        if (asked is null)
        {
            return;
        }
        string name = asked.Trim();
        if (RemotePath.CheckName(name) is { } why)
        {
            host.Say(why);
            return;
        }
        string path = RemotePath.Combine(where, name);
        RemoteSession session = state.Hold.Session;
        try
        {
            if (folder)
            {
                await session.RunAsync(link => link.CreateFolderAsync(path));
            }
            else
            {
                await session.RunAsync(link => link.CreateNewAsync(path));
            }
            RemoteEntry made = await session.RunAsync(link => link.StatAsync(path, follow: false));
            host.Say(ServerFilesWords.Made(name));
            await RelistAsync(state, where, [name]);
            if (!folder)
            {
                await OpenFileAsync(state.Page.Connection, made);
            }
        }
        catch (RemoteFailure failed)
        {
            host.Say(failed.Kind == RemoteFailureKind.Exists ? ServerFilesWords.NameTaken(name) : ServerFilesWords.CouldNotMake(name, failed.Message));
        }
    }

    /// <summary>Lists the folder again after a change, the named rows chosen where they are, unless the page has gone to
    /// another folder meanwhile.</summary>
    private Task RelistAsync(PageState state, string folder, IReadOnlyCollection<string> keep) =>
        state.Page.Folder == folder ? ListAsync(state, folder, visit: false, keep: keep) : Task.CompletedTask;

    // ---- rename ----

    private async Task RenameAsync(PageState state, RemoteEntry entry)
    {
        string where = state.Page.Folder;
        string? asked = await host.AskNameAsync(ServerFilesWords.RenameTitle, entry.Name);
        if (asked is null)
        {
            return;
        }
        string name = asked.Trim();
        if (name == entry.Name)
        {
            return;
        }
        if (RemotePath.CheckName(name) is { } why)
        {
            host.Say(why);
            return;
        }
        string from = entry.FullPath;
        string to = RemotePath.Combine(RemotePath.Parent(from), name);
        if (BeingSaved(state, from) is { } saving)
        {
            host.Say(ServerFilesWords.BeingSaved(saving));
            return;
        }
        // A save may begin while the step waits its turn on the session: it is asked again when the step runs.
        IReadOnlyList<FileState> beneath = StatesUnder(state, from);
        bool refused = false;
        try
        {
            await state.Hold.Session.RunAsync(async link =>
            {
                if (beneath.Any(file => file.Saving))
                {
                    refused = true;
                    return;
                }
                await link.RenameAsync(from, to);
            });
        }
        catch (RemoteFailure failed)
        {
            host.Say(failed.Kind == RemoteFailureKind.Exists ? ServerFilesWords.NameTaken(name) : ServerFilesWords.CouldNotRename(entry.Name, failed.Message));
            return;
        }
        if (refused)
        {
            host.Say(ServerFilesWords.BeingSaved(BeingSaved(state, from) ?? entry.Name));
            return;
        }
        Follow(state.Page.Connection, from, to);
        Moved?.Invoke(state.Page.Connection.Id, from, to, _ => Task.FromResult(true));
        host.Say(ServerFilesWords.Renamed(entry.Name, name));
        await RelistAsync(state, where, [name]);
    }

    /// <summary>The name of an open file at or under <paramref name="path"/> that is being saved, or null: a save never
    /// writes to a path that has gone, so a rename or a move waits for it.</summary>
    private string? BeingSaved(PageState state, string path) => files
        .Where(pair => pair.Value.Saving && pair.Value.Connection.Id == state.Page.Connection.Id && RemotePath.Within(pair.Value.Path, path))
        .Select(pair => pair.Key.Name)
        .FirstOrDefault();

    /// <summary>The state of each open file of this page's server at or under <paramref name="path"/>.</summary>
    private List<FileState> StatesUnder(PageState state, string path) => [.. files.Values
        .Where(file => file.Connection.Id == state.Page.Connection.Id && RemotePath.Within(file.Path, path))];

    /// <summary>The open files at or under what was renamed or moved follow it: the tab keeps its text and its edits and takes
    /// the new name and address, and what a save left behind for it is named by the new path too.</summary>
    private void Follow(Connection connection, string from, string to)
    {
        foreach ((EditorTab tab, FileState file) in files.Where(pair => pair.Value.Connection.Id == connection.Id && RemotePath.Within(pair.Value.Path, from)).ToList())
        {
            string path = RemotePath.Rebase(file.Path, from, to);
            // Where a sudo save may write follows it. The file itself moved to another folder: to the folder as written, which a
            // sudo save refuses where it is not the real one. A real folder above it renamed: the same way. Anything else (the
            // file renamed in its folder, a link to its folder renamed) leaves the real folder where it was, and a sudo save
            // checks that it still is.
            if (file.Path == from && RemotePath.Parent(path) != RemotePath.Parent(file.Path))
            {
                file.Place = RemotePath.Parent(path);
            }
            else if (RemotePath.Within(file.Place, from))
            {
                file.Place = RemotePath.Rebase(file.Place, from, to);
            }
            file.Path = path;
            string name = RemotePath.Name(path);
            tab.RenameRemote(name, ServerFilesWords.Key(connection, path), ServerFilesWords.TabTitle(name, connection.Address));
        }
        for (int at = 0; at < leftovers.Count; at++)
        {
            Leftover left = leftovers[at];
            if (left.Connection.Id == connection.Id && RemotePath.Within(left.File, from))
            {
                leftovers[at] = left with { File = RemotePath.Rebase(left.File, from, to), Path = RemotePath.Rebase(left.Path, from, to) };
            }
        }
    }

    // ---- delete ----

    /// <summary>Counts what the folders among the rows hold, asks (naming what goes, and that it cannot be undone), and only
    /// then deletes.</summary>
    private async Task DeleteAsync(PageState state, IReadOnlyList<RemoteEntry> rows)
    {
        string where = state.Page.Folder;
        RemoteSession session = state.Hold.Session;
        if (SavingUnder(state, rows) is { } busy)
        {
            host.Say(ServerFilesWords.BeingSaved(busy));
            return;
        }
        TreeCount held = default;
        TreeCount? first = null;
        using (Activity counting = Begin(ServerFilesWords.Counting(rows[0].Name)))
        {
            try
            {
                foreach (RemoteEntry folder in rows.Where(row => row.Kind == RemoteKind.Folder))
                {
                    host.Say(ServerFilesWords.Counting(folder.Name));
                    counting.Say(ServerFilesWords.Counting(folder.Name));
                    TreeCount count = await RemoteTree.CountAsync(session, folder.FullPath, counting.Cancel.Token);
                    first ??= count;
                    held = held.Plus(count);
                }
            }
            catch (RemoteFailure failed)
            {
                host.Say(ServerFilesWords.CouldNotDelete(rows[0].Name, failed.Message));
                return;
            }
            catch (OperationCanceledException)
            {
                host.Say(ServerFilesWords.CountStopped(rows[0].Name));
                return;
            }
        }
        string question = rows.Count == 1 ? ServerFilesWords.DeleteQuestion(rows[0], first) : ServerFilesWords.DeleteQuestion(rows.Count, held);
        IReadOnlyList<string> affected = rows.Count == 1 ? [] : [.. rows.Select(row => row.Name)];
        if (!await host.ConfirmDeleteAsync(question, affected))
        {
            return;
        }
        // A save may have begun while the question was open.
        if (SavingUnder(state, rows) is { } saving)
        {
            host.Say(ServerFilesWords.BeingSaved(saving));
            return;
        }
        string label = rows.Count == 1 ? rows[0].Name : ServerFilesWords.Items(rows.Count);
        using (Activity deleting = Begin(ServerFilesWords.Deleting(label, 0)))
        {
            Deletion done = new(count => deleting.Say(ServerFilesWords.Deleting(label, count)));
            try
            {
                await RemoteTree.DeleteAsync(session, [.. rows.Select(row => row.FullPath)], done, deleting.Cancel.Token);
                await MarkGoneAsync(state, rows, certain: true);
                host.Say(rows.Count == 1 ? ServerFilesWords.Deleted(rows[0].Name) : ServerFilesWords.DeletedMany(rows.Count));
            }
            catch (RemoteFailure failed)
            {
                host.Say(done.Count == 0 ? ServerFilesWords.CouldNotDelete(rows[0].Name, failed.Message) : ServerFilesWords.DeletedSome(done.Count, failed.Message));
                // What was reached is gone, and the page shows what is left.
                await MarkGoneAsync(state, rows, certain: false);
            }
            catch (OperationCanceledException)
            {
                host.Say(ServerFilesWords.DeleteStopped(done.Count));
                await MarkGoneAsync(state, rows, certain: false);
            }
        }
        await RelistAsync(state, where, state.Page.ChosenNames);
    }

    /// <summary>The name of an open file at or under one of the rows that is being saved, or null: a delete does not take a
    /// file away from under its save.</summary>
    private string? SavingUnder(PageState state, IReadOnlyList<RemoteEntry> rows) =>
        rows.Select(row => BeingSaved(state, row.FullPath)).FirstOrDefault(name => name is not null);

    /// <summary>How many entries a delete has removed so far, which a failure half-way can say.</summary>
    private sealed class Deletion(Action<int> show) : IProgress<int>
    {
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private TimeSpan? last;

        public int Count { get; private set; }

        /// <summary>Takes the count, and has it shown at most once every <see cref="Timing.ProgressShown"/>, on the window's thread.</summary>
        public void Report(int value)
        {
            Count = value;
            if (last is { } before && clock.Elapsed - before < Timing.ProgressShown)
            {
                return;
            }
            last = clock.Elapsed;
            Dispatcher.UIThread.Post(() => show(value));
        }
    }

    /// <summary>Marks the open files at or under the deleted rows as gone: each keeps its tab and its text, with its banner
    /// offering only Close. Where the delete did not finish (<paramref name="certain"/> false) the server is asked which are
    /// missing.</summary>
    private async Task MarkGoneAsync(PageState state, IReadOnlyList<RemoteEntry> rows, bool certain)
    {
        Connection connection = state.Page.Connection;
        foreach ((EditorTab tab, FileState file) in files.Where(pair => pair.Value.Connection.Id == connection.Id && !pair.Value.Gone
            && rows.Any(row => RemotePath.Within(pair.Value.Path, row.FullPath))).ToList())
        {
            if (certain || !await ExistsAsync(state.Hold.Session, file.Path))
            {
                file.Gone = true;
                tab.Refuse(ServerFilesWords.Gone(tab.Name, connection.Address));
            }
        }
    }

    /// <summary>Whether what was at <paramref name="path"/>, under <paramref name="from"/>, is now at the same place under
    /// <paramref name="to"/>: gone from the old one and there at the new.</summary>
    private static async Task<bool> WentAsync(RemoteSession session, string path, string from, string to) =>
        !await ExistsAsync(session, path) && await ExistsAsync(session, RemotePath.Rebase(path, from, to));

    private static async Task<bool> ExistsAsync(RemoteSession session, string path)
    {
        try
        {
            await session.RunAsync(link => link.StatAsync(path, follow: false));
            return true;
        }
        catch (RemoteFailure missing) when (missing.Kind == RemoteFailureKind.NotFound)
        {
            return false;
        }
    }

    // ---- cut, paste, move ----

    private void Cut(PageState state, IReadOnlyList<RemoteEntry> rows)
    {
        cut = new ServerCut(state.Page.Connection.Id, rows);
        host.Say(ServerFilesWords.CutThese(rows.Count, rows[0].Name));
    }

    private async Task PasteAsync(PageState state)
    {
        if (state.Page.PasteWhy() is not null || cut is not { } taken)
        {
            return;
        }
        cut = null;
        // Into the folder shown, whatever row is chosen (the owner, A5): a chosen folder row is not where a paste goes.
        // Moving into a subfolder is done by dragging onto its row.
        await MoveAsync(state, taken.Entries, state.Page.Folder);
    }

    /// <summary>Moves the rows into a folder of the same server, each by rename (which never replaces); a name taken asks
    /// Replace, Skip or Cancel, and "Do this for the rest" holds for the rows after it. The open files under what moved follow.</summary>
    private async Task MoveAsync(PageState state, IReadOnlyList<RemoteEntry> rows, string folder)
    {
        string where = state.Page.Folder;
        foreach (RemoteEntry row in rows)
        {
            if (BeingSaved(state, row.FullPath) is { } saving)
            {
                host.Say(ServerFilesWords.BeingSaved(saving));
                return;
            }
        }
        ClashPolicy policy = new(AskClashAsync);
        int moved = 0;
        int skipped = 0;
        bool stopped = false;
        List<MoveFailure> failures = [];
        try
        {
            foreach (RemoteEntry row in rows)
            {
                MoveReport report = await RemoteTree.MoveAsync(state.Hold.Session, row.FullPath, folder, policy);
                moved += report.Moved;
                skipped += report.Skipped;
                failures.AddRange(report.Failed);
                await FollowMovedAsync(state, row, folder);
                if (report.Moved > 0)
                {
                    string to = RemotePath.Combine(folder, row.Name);
                    Moved?.Invoke(state.Page.Connection.Id, row.FullPath, to, path => WentAsync(state.Hold.Session, path, row.FullPath, to));
                }
                if (report.Stopped)
                {
                    stopped = true;
                    break;
                }
            }
        }
        catch (RemoteFailure failed)
        {
            host.Say(ServerFilesWords.CouldNotMove(rows[0].Name, failed.Message));
            await RelistAsync(state, where, state.Page.ChosenNames);
            return;
        }
        host.Say(MovedWords(rows, folder, moved, skipped, failures, stopped));
        await RelistAsync(state, where, state.Page.ChosenNames);
    }

    private static string MovedWords(IReadOnlyList<RemoteEntry> rows, string folder, int moved, int skipped, List<MoveFailure> failures, bool stopped)
    {
        if (rows.Count == 1 && failures.Count == 1 && moved == 0)
        {
            return ServerFilesWords.CouldNotMove(rows[0].Name, failures[0].Words);
        }
        if (rows.Count == 1 && moved == 1 && skipped == 0 && failures.Count == 0 && !stopped)
        {
            return ServerFilesWords.Moved(rows[0].Name, folder);
        }
        if (rows.Count == 1 && moved == 0 && failures.Count == 0 && !stopped)
        {
            return ServerFilesWords.AlreadyThere(rows[0].Name);
        }
        return ServerFilesWords.MovedMany(moved, folder, skipped, failures.Count, failures.Count > 0 ? failures[0].Words : null, stopped);
    }

    /// <summary>The open files that were under a row moved follow it where they have gone: gone from the old path and there at
    /// the new one. A folder merged into another is followed file by file.</summary>
    private async Task FollowMovedAsync(PageState state, RemoteEntry row, string folder)
    {
        Connection connection = state.Page.Connection;
        string to = RemotePath.Combine(folder, row.Name);
        foreach (FileState file in files.Values.Where(file => file.Connection.Id == connection.Id && RemotePath.Within(file.Path, row.FullPath)).ToList())
        {
            string path = RemotePath.Rebase(file.Path, row.FullPath, to);
            if (path != file.Path && !await ExistsAsync(state.Hold.Session, file.Path) && await ExistsAsync(state.Hold.Session, path))
            {
                Follow(connection, file.Path, path);
            }
        }
    }

    private Task<ClashAnswer> AskClashAsync(Clash clash) => AskClashAsync(clash, ServerFilesWords.MoveClash);

    /// <summary>Asks about a clash in the window (on its thread, whichever the caller is on), in the words of what is being
    /// done: Replace, Skip or Cancel, with "Do this for the rest" unticked.</summary>
    private Task<ClashAnswer> AskClashAsync(Clash clash, Func<Clash, string> words) => ClashAnswer is { } own ? own(clash) : Dispatcher.UIThread.InvokeAsync(async () =>
    {
        CheckBox rest = Dialogs.ForTheRest();
        string? answer = await Dialogs.ChooseAsync(host.Owner, ServerFilesWords.ClashTitle, words(clash),
            [ServerFilesWords.Replace, ServerFilesWords.Skip], rest);
        ClashChoice choice = answer == ServerFilesWords.Replace ? ClashChoice.Replace : answer == ServerFilesWords.Skip ? ClashChoice.Skip : ClashChoice.Cancel;
        return new ClashAnswer(choice, rest.IsChecked == true && choice != ClashChoice.Cancel);
    });
}
