using Nibbles.Core.Transfers;

namespace Nibbles.Core.Remote;

/// <summary>What a folder holds, below it: its own entries and theirs, counted. A link is one file, never followed.</summary>
public readonly record struct TreeCount(int Files, int Folders)
{
    public TreeCount Plus(TreeCount other) => new(Files + other.Files, Folders + other.Folders);
}

/// <summary>One thing a move could not do, with the server's words.</summary>
public sealed record MoveFailure(string Path, string Words);

/// <summary>How a move ended.</summary>
/// <param name="Moved">Entries renamed into place.</param>
/// <param name="Skipped">Entries left where they were: answered Skip, or already in the folder.</param>
/// <param name="Failed">What could not be done, each with words.</param>
/// <param name="Stopped">The answer to a clash was Cancel: the rest was not done.</param>
public sealed record MoveReport(int Moved, int Skipped, IReadOnlyList<MoveFailure> Failed, bool Stopped);

/// <summary>
/// Whole trees on the server: counted, deleted and moved. Each step is one <see cref="RemoteSession.RunAsync{T}"/>, so the
/// page lists and a file saves between them. A link is an entry like another and is never followed: deleting one removes the
/// link alone, and a folder is only removed once it is empty.
/// </summary>
public static class RemoteTree
{
    /// <summary>The files and folders under a folder, not counting the folder itself.</summary>
    public static async Task<TreeCount> CountAsync(RemoteSession session, string folder, CancellationToken cancel = default)
    {
        int files = 0;
        int folders = 0;
        Stack<string> pending = new([folder]);
        while (pending.Count > 0)
        {
            cancel.ThrowIfCancellationRequested();
            string at = pending.Pop();
            IReadOnlyList<RemoteEntry> entries = await session.RunAsync(link => link.ListAsync(at, cancel), cancel);
            foreach (RemoteEntry entry in entries)
            {
                if (entry.Kind == RemoteKind.Folder)
                {
                    folders++;
                    pending.Push(entry.FullPath);
                }
                else
                {
                    files++;
                }
            }
        }
        return new TreeCount(files, folders);
    }

    /// <summary>Deletes each path and what is under it, the deepest first. A file or a link is unlinked, so what a link points
    /// to is never touched; a folder is removed once it is empty. <paramref name="progress"/> is told how many entries are
    /// gone so far, so a stop or a failure half-way can say how many were deleted.</summary>
    /// <returns>How many entries were deleted.</returns>
    /// <exception cref="OperationCanceledException">Stopped: what was not reached is left.</exception>
    /// <exception cref="RemoteFailure">The server refused one: what was deleted before it stays deleted.</exception>
    public static async Task<int> DeleteAsync(RemoteSession session, IReadOnlyList<string> paths, IProgress<int>? progress, CancellationToken cancel = default)
    {
        int deleted = 0;
        foreach (string path in paths)
        {
            cancel.ThrowIfCancellationRequested();
            RemoteEntry entry = await session.RunAsync(link => link.StatAsync(path, follow: false, cancel), cancel);
            deleted = await DeleteOneAsync(session, entry, deleted, progress, cancel);
        }
        return deleted;
    }

    /// <summary>One entry as its folder listed it, so no entry is looked at twice.</summary>
    private static async Task<int> DeleteOneAsync(RemoteSession session, RemoteEntry entry, int deleted, IProgress<int>? progress, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        string path = entry.FullPath;
        if (entry.Kind != RemoteKind.Folder)
        {
            await session.RunAsync(link => link.DeleteAsync(path, cancel), cancel);
            deleted++;
            progress?.Report(deleted);
            return deleted;
        }
        IReadOnlyList<RemoteEntry> children = await session.RunAsync(link => link.ListAsync(path, cancel), cancel);
        foreach (RemoteEntry child in children.OrderBy(child => child.Name, StringComparer.Ordinal))
        {
            deleted = await DeleteOneAsync(session, child, deleted, progress, cancel);
        }
        cancel.ThrowIfCancellationRequested();
        await session.RunAsync(link => link.DeleteFolderAsync(path, cancel), cancel);
        deleted++;
        progress?.Report(deleted);
        return deleted;
    }

    /// <summary>Moves <paramref name="from"/> into <paramref name="toFolder"/> on the same server, by rename, which never
    /// replaces. Where the name is free it is one rename. A folder of that name is merged into: each child moved, a clash asked
    /// about, and the emptied folder removed. A file of that name is a clash: Replace swaps it in one step. A folder cannot go
    /// into itself, and a file and a folder are never swapped for each other.</summary>
    /// <exception cref="OperationCanceledException">Stopped through <paramref name="cancel"/>.</exception>
    /// <exception cref="RemoteFailure">The link dropped.</exception>
    public static async Task<MoveReport> MoveAsync(RemoteSession session, string from, string toFolder, ClashPolicy ask, CancellationToken cancel = default)
    {
        MoveTally tally = new();
        await MoveOneAsync(session, from, toFolder, ask, tally, cancel);
        return new MoveReport(tally.Moved, tally.Skipped, tally.Failed, tally.Stopped);
    }

    private sealed class MoveTally
    {
        public int Moved { get; set; }

        public int Skipped { get; set; }

        public bool Stopped { get; set; }

        public List<MoveFailure> Failed { get; } = [];
    }

    private static async Task MoveOneAsync(RemoteSession session, string from, string toFolder, ClashPolicy ask, MoveTally tally, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        string name = RemotePath.Name(from);
        string target = RemotePath.Combine(toFolder, name);
        if (RemotePath.Normalize(from) == RemotePath.Normalize(target))
        {
            tally.Skipped++;
            return;
        }
        try
        {
            if (RemotePath.Within(toFolder, from))
            {
                throw new RemoteFailure(RemoteFailureKind.Failed, $"{name} cannot be moved into itself.");
            }
            RemoteEntry source = await session.RunAsync(link => link.StatAsync(from, follow: false, cancel), cancel);
            RemoteEntry? there = await LookAsync(session, target, cancel);
            if (there is null)
            {
                await session.RunAsync(link => link.RenameAsync(from, target, cancel), cancel);
                tally.Moved++;
            }
            else if (source.Kind == RemoteKind.Folder && there.Kind == RemoteKind.Folder)
            {
                await MergeAsync(session, source, target, ask, tally, cancel);
            }
            else if (source.Kind == RemoteKind.Folder || there.Kind == RemoteKind.Folder)
            {
                throw new RemoteFailure(RemoteFailureKind.Exists,
                    source.Kind == RemoteKind.Folder ? $"{name} is a folder, and a file of that name is in {toFolder}." : $"{name} is a file, and a folder of that name is in {toFolder}.");
            }
            else
            {
                await ReplaceAsync(session, source, there, toFolder, ask, tally, cancel);
            }
        }
        catch (RemoteFailure failed) when (failed.Kind != RemoteFailureKind.Dropped)
        {
            tally.Failed.Add(new MoveFailure(from, failed.Message));
        }
    }

    private static async Task MergeAsync(RemoteSession session, RemoteEntry source, string target, ClashPolicy ask, MoveTally tally, CancellationToken cancel)
    {
        IReadOnlyList<RemoteEntry> children = await session.RunAsync(link => link.ListAsync(source.FullPath, cancel), cancel);
        foreach (RemoteEntry child in children.OrderBy(child => child.Name, StringComparer.Ordinal))
        {
            await MoveOneAsync(session, child.FullPath, target, ask, tally, cancel);
            if (tally.Stopped)
            {
                return;
            }
        }
        IReadOnlyList<RemoteEntry> left = await session.RunAsync(link => link.ListAsync(source.FullPath, cancel), cancel);
        if (left.Count == 0)
        {
            await session.RunAsync(link => link.DeleteFolderAsync(source.FullPath, cancel), cancel);
        }
    }

    private static async Task ReplaceAsync(RemoteSession session, RemoteEntry source, RemoteEntry there, string toFolder, ClashPolicy ask, MoveTally tally, CancellationToken cancel)
    {
        Clash clash = new(source.Name, toFolder, Side(there), Side(source));
        switch (await ask.DecideAsync(clash))
        {
            case ClashChoice.Replace:
                if (!await session.RunAsync(link => link.HasPosixRenameAsync(cancel), cancel))
                {
                    throw new RemoteFailure(RemoteFailureKind.Unsupported, $"The server cannot replace {source.Name} in one step: it is not replaced.");
                }
                await session.RunAsync(link => link.SwapAsync(source.FullPath, there.FullPath, cancel), cancel);
                tally.Moved++;
                break;
            case ClashChoice.Skip:
                tally.Skipped++;
                break;
            default:
                tally.Stopped = true;
                break;
        }
    }

    private static SideEntry Side(RemoteEntry entry) =>
        new(entry.Name, entry.FullPath, SideKind.File, entry.Size, entry.Modified);

    private static async Task<RemoteEntry?> LookAsync(RemoteSession session, string path, CancellationToken cancel)
    {
        try
        {
            return await session.RunAsync(link => link.StatAsync(path, follow: false, cancel), cancel);
        }
        catch (RemoteFailure missing) when (missing.Kind == RemoteFailureKind.NotFound)
        {
            return null;
        }
    }
}
