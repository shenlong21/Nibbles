using Nibbles.Core.Remote;

namespace Nibbles.Core.Transfers;

/// <summary>Where a transfer is, told as it goes.</summary>
/// <param name="FilesDone">Files copied, skipped or failed so far.</param>
/// <param name="FilesTotal">Files planned.</param>
/// <param name="BytesDone">Bytes copied so far (a skipped or failed file's counted as done).</param>
/// <param name="BytesTotal">Bytes planned.</param>
/// <param name="Current">The file in hand, by its path on the side read from; null before the first.</param>
public sealed record TransferProgress(int FilesDone, int FilesTotal, long BytesDone, long BytesTotal, string? Current);

/// <summary>A thing that was not copied or not done, and why.</summary>
/// <param name="Path">Its path on the side read from.</param>
/// <param name="Words">Why: the server's or the disk's own words, or the answer.</param>
public sealed record TransferNote(string Path, string Words);

/// <summary>How a transfer ended.</summary>
/// <param name="Copied">Files copied.</param>
/// <param name="Skips">Files and links not copied: answered Skip, or a link a transfer does not follow (each says which).</param>
/// <param name="Failed">Files that could not be copied, each with words.</param>
/// <param name="Stopped">Stopped by the person, or by the answer Cancel to a clash: what was not reached was not done.</param>
/// <param name="Disconnected">The server's words where the link dropped and ended the transfer; null otherwise.</param>
/// <param name="Leftovers">Temporary files on the server that a drop kept from being removed.</param>
/// <param name="Bytes">Bytes copied.</param>
public sealed record TransferReport(
    int Copied,
    IReadOnlyList<TransferNote> Skips,
    IReadOnlyList<TransferNote> Failed,
    bool Stopped,
    string? Disconnected,
    IReadOnlyList<string> Leftovers,
    long Bytes)
{
    /// <summary>How many were skipped.</summary>
    public int Skipped => Skips.Count;
}

/// <summary>
/// Copies files and folders from one <see cref="ITransferSide"/> to another. It plans first, walking the sources (a link to a
/// folder is not followed and is skipped, said; a link to a file copies what it points to) and totalling files and bytes;
/// then it copies, a file at a time, in pieces. A name that is there already is a <see cref="Clash"/>, asked about through
/// the <see cref="ClashPolicy"/>; a folder that is there is merged into; a file never takes the place of a folder or the
/// other way about. One file's failure is its own and the rest goes on.
/// </summary>
public static class Transfer
{
    /// <summary>Copies <paramref name="sources"/> (paths on <paramref name="from"/>) into <paramref name="targetFolder"/> on
    /// <paramref name="to"/>.</summary>
    public static async Task<TransferReport> RunAsync(
        ITransferSide from,
        ITransferSide to,
        IReadOnlyList<string> sources,
        string targetFolder,
        ClashPolicy ask,
        IProgress<TransferProgress>? progress,
        CancellationToken cancel = default)
    {
        Run run = new(from, to, ask, progress);
        try
        {
            List<Planned> plan = [];
            foreach (string source in sources)
            {
                if (await from.LookAsync(source, cancel) is { } entry)
                {
                    plan.Add(await run.PlanAsync(entry, targetFolder, cancel));
                }
                else
                {
                    run.Failed.Add(new TransferNote(source, "It is not there."));
                }
            }
            run.Announce(null);
            foreach (Planned item in plan)
            {
                if (!await run.CopyAsync(item, cancel))
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            run.Stopped = true;
        }
        catch (RemoteFailure dropped) when (dropped.Kind == RemoteFailureKind.Dropped)
        {
            run.Disconnected = dropped.Message;
            if (dropped is SaveFailure { Temporary: { } temporary })
            {
                run.Leftovers.Add(temporary);
            }
        }
        return run.Report();
    }

    private sealed record Planned(SideEntry Source, string Folder, string Target, List<Planned> Children);

    private sealed class Run(ITransferSide from, ITransferSide to, ClashPolicy ask, IProgress<TransferProgress>? progress)
    {
        private int filesDone;
        private int filesTotal;
        private long bytesDone;
        private long bytesTotal;
        private int copied;
        private long copiedBytes;

        public List<TransferNote> Skips { get; } = [];

        public List<TransferNote> Failed { get; } = [];

        public List<string> Leftovers { get; } = [];

        public bool Stopped { get; set; }

        public string? Disconnected { get; set; }

        public TransferReport Report() => new(copied, Skips, Failed, Stopped, Disconnected, Leftovers, copiedBytes);

        public void Announce(string? current) =>
            progress?.Report(new TransferProgress(filesDone, filesTotal, bytesDone, bytesTotal, current));

        public async Task<Planned> PlanAsync(SideEntry entry, string folder, CancellationToken cancel)
        {
            string target = to.Combine(folder, entry.Name);
            Planned planned = new(entry, folder, target, []);
            switch (entry.Kind)
            {
                case SideKind.File:
                    filesTotal++;
                    bytesTotal += entry.Size;
                    break;
                case SideKind.Folder:
                    IReadOnlyList<SideEntry> children;
                    try
                    {
                        children = await from.ListAsync(entry.Path, cancel);
                    }
                    catch (Exception failed) when (IsOneFilesFault(failed))
                    {
                        // A folder that cannot be read is its own failure, in the side's words; the rest is planned.
                        Failed.Add(new TransferNote(entry.Path, WordsOf(failed)));
                        break;
                    }
                    foreach (SideEntry child in children)
                    {
                        planned.Children.Add(await PlanAsync(child, target, cancel));
                    }
                    break;
                default:
                    Skips.Add(new TransferNote(entry.Path, $"{entry.Name} was skipped: {entry.Why}."));
                    break;
            }
            return planned;
        }

        /// <summary>Copies one planned item; false where the rest is not to be done (Cancel).</summary>
        public async Task<bool> CopyAsync(Planned item, CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();
            switch (item.Source.Kind)
            {
                case SideKind.Folder:
                    return await CopyFolderAsync(item, cancel);
                case SideKind.File:
                    return await CopyFileAsync(item, cancel);
                default:
                    return true;
            }
        }

        private async Task<bool> CopyFolderAsync(Planned item, CancellationToken cancel)
        {
            try
            {
                SideEntry? there = await to.LookAsync(item.Target, cancel);
                if (there is { Kind: not SideKind.Folder })
                {
                    throw new SideFailure($"{item.Source.Name} is a folder, and something that is not a folder is there.");
                }
                if (there is null)
                {
                    await to.MakeFolderAsync(item.Target, cancel);
                }
            }
            catch (Exception failed) when (IsOneFilesFault(failed))
            {
                Failed.Add(new TransferNote(item.Source.Path, WordsOf(failed)));
                // What would have gone in it is not reached: each file is counted as failed, so the totals still end.
                Abandon(item);
                return true;
            }
            foreach (Planned child in item.Children)
            {
                if (!await CopyAsync(child, cancel))
                {
                    return false;
                }
            }
            return true;
        }

        private void Abandon(Planned item)
        {
            if (item.Source.Kind == SideKind.File)
            {
                filesDone++;
                bytesDone += item.Source.Size;
            }
            foreach (Planned child in item.Children)
            {
                Abandon(child);
            }
            Announce(null);
        }

        private async Task<bool> CopyFileAsync(Planned item, CancellationToken cancel)
        {
            SideEntry source = item.Source;
            Announce(source.Path);
            long before = bytesDone;
            try
            {
                bool replace = false;
                for (int attempt = 0; ; attempt++)
                {
                    SideEntry? there = await to.LookAsync(item.Target, cancel);
                    if (there is not null)
                    {
                        if (there.Kind != SideKind.File)
                        {
                            throw new SideFailure(there.Kind == SideKind.Folder
                                ? $"{source.Name} is a file, and a folder of that name is there."
                                : $"{source.Name} is there as {there.Why ?? "something that is not a file"}: it is not replaced.");
                        }
                        switch (await ask.DecideAsync(new Clash(source.Name, item.Folder, there, source)))
                        {
                            case ClashChoice.Skip:
                                Skips.Add(new TransferNote(source.Path, $"{source.Name} was skipped: it is there already."));
                                Finish(source, before, copiedOk: false);
                                return true;
                            case ClashChoice.Cancel:
                                Stopped = true;
                                return false;
                        }
                        replace = true;
                    }
                    try
                    {
                        await using Stream stream = await from.OpenReadAsync(source.Path, cancel);
                        await to.WriteAsync(item.Target, stream, replace, new Inline(count =>
                        {
                            bytesDone += count;
                            Announce(source.Path);
                        }), cancel);
                    }
                    catch (SideFailure appeared) when (appeared.Exists && !replace && attempt == 0)
                    {
                        // A file made since it was looked at: it is a clash now, and asked about.
                        bytesDone = before;
                        continue;
                    }
                    copied++;
                    copiedBytes += bytesDone - before;
                    Finish(source, before, copiedOk: true);
                    return true;
                }
            }
            catch (Exception failed) when (IsOneFilesFault(failed))
            {
                if (failed is SaveFailure { Temporary: { } temporary })
                {
                    Leftovers.Add(temporary);
                }
                Failed.Add(new TransferNote(source.Path, WordsOf(failed)));
                Finish(source, before, copiedOk: false);
                return true;
            }
        }

        private void Finish(SideEntry source, long before, bool copiedOk)
        {
            filesDone++;
            if (!copiedOk)
            {
                bytesDone = before + source.Size;
            }
            Announce(source.Path);
        }

        /// <summary>A failure that is the one file's, not the transfer's: a drop and a stop end it all.</summary>
        private static bool IsOneFilesFault(Exception failed) => failed switch
        {
            RemoteFailure { Kind: RemoteFailureKind.Dropped } => false,
            RemoteFailure or SideFailure or IOException or UnauthorizedAccessException => true,
            _ => false,
        };

        private static string WordsOf(Exception failed) => failed.Message;
    }

    /// <summary>Reports on the thread it is called on, at once: a progress told to a window is made by the caller, and is
    /// posted to its own thread.</summary>
    private sealed class Inline(Action<long> report) : IProgress<long>
    {
        public void Report(long value) => report(value);
    }
}
