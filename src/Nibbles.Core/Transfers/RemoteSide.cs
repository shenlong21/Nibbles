using Nibbles.Core.Remote;

namespace Nibbles.Core.Transfers;

/// <summary>
/// A server as one end of a transfer, over the page's one <see cref="RemoteSession"/>. A file is written beside its place and
/// swapped in when whole: a new one by a rename that never replaces, a replaced one by <see cref="SafeSave"/>'s swap, which
/// keeps its owner, group and mode, and fails (saying why) where it cannot, never writing in place. Each piece is one
/// <see cref="RemoteSession.RunAsync{T}"/>, so a listing or a save waits at most one piece. Written only with
/// <see cref="RemotePath"/>, never <c>Path</c>.
/// </summary>
public sealed class RemoteSide(RemoteSession session) : ITransferSide
{
    public string Combine(string folder, string name) => RemotePath.Combine(folder, name);

    public string NameOf(string path) => RemotePath.Name(path);

    public async Task<IReadOnlyList<SideEntry>> ListAsync(string folder, CancellationToken cancel)
    {
        IReadOnlyList<RemoteEntry> entries = await session.RunAsync(link => link.ListAsync(folder, cancel), cancel);
        List<SideEntry> listed = [];
        foreach (RemoteEntry entry in entries.OrderBy(entry => entry.Name, StringComparer.Ordinal))
        {
            listed.Add(await DescribeAsync(entry, cancel));
        }
        return listed;
    }

    public async Task<SideEntry?> LookAsync(string path, CancellationToken cancel)
    {
        try
        {
            RemoteEntry entry = await session.RunAsync(link => link.StatAsync(path, follow: false, cancel), cancel);
            return await DescribeAsync(entry, cancel);
        }
        catch (RemoteFailure missing) when (missing.Kind == RemoteFailureKind.NotFound)
        {
            return null;
        }
    }

    public async Task MakeFolderAsync(string path, CancellationToken cancel)
    {
        if (RemotePath.CheckName(RemotePath.Name(path)) is { } why)
        {
            throw new SideFailure(why);
        }
        await session.RunAsync(link => link.CreateFolderAsync(path, cancel), cancel);
    }

    public Task<Stream> OpenReadAsync(string path, CancellationToken cancel) => Task.FromResult<Stream>(new RemoteReadStream(session, path));

    public async Task WriteAsync(string path, Stream source, bool replace, IProgress<long>? progress, CancellationToken cancel)
    {
        string name = RemotePath.Name(path);
        if (RemotePath.CheckName(name) is { } why)
        {
            throw new SideFailure(why);
        }
        if (replace)
        {
            await ReplaceAsync(path, name, source, progress, cancel);
        }
        else
        {
            await WriteNewAsync(path, name, source, progress, cancel);
        }
    }

    private async Task WriteNewAsync(string path, string name, Stream source, IProgress<long>? progress, CancellationToken cancel)
    {
        string temporary = await session.RunAsync(link => SafeSave.CreateTemporaryAsync(link, RemotePath.Parent(path), name, "tmp", cancel), cancel);
        try
        {
            (long written, byte[]? whole) = await FillAsync(temporary, source, progress, cancel);
            await Checked(temporary, name, written, whole, cancel);
            // A rename never replaces: a file that appeared meanwhile is a clash, and is asked about.
            await session.RunAsync(link => link.RenameAsync(temporary, path, cancel), cancel);
        }
        catch (Exception failed) when (failed is (RemoteFailure and not SaveFailure) or OperationCanceledException)
        {
            Exception why = await AbandonAsync(temporary, failed);
            if (failed is RemoteFailure { Kind: RemoteFailureKind.Exists })
            {
                throw new SideFailure($"{name} is there already.", exists: true, failed);
            }
            if (ReferenceEquals(why, failed))
            {
                throw;
            }
            throw why;
        }
    }

    private async Task ReplaceAsync(string path, string name, Stream source, IProgress<long>? progress, CancellationToken cancel)
    {
        UserNames names = await session.NamesAsync(cancel);
        SwapPlan plan = await session.RunAsync(link => SafeSave.PrepareSwapAsync(link, path, names, cancel), cancel);
        if (plan.Temporary is not { } temporary)
        {
            throw new SideFailure(ReplaceWords(name, plan.Reason!.Value, plan.Detail));
        }
        try
        {
            (long written, byte[]? whole) = await FillAsync(temporary, source, progress, cancel);
            await Checked(temporary, name, written, whole, cancel);
            SwapEnd end = await session.RunAsync(link => SafeSave.FinishSwapAsync(link, temporary, path, written, null, cancel), cancel);
            if (!end.Swapped)
            {
                throw new SideFailure(ReplaceWords(name, InPlaceReason.Swap, end.Detail));
            }
        }
        catch (Exception failed) when (failed is (RemoteFailure and not SaveFailure) or OperationCanceledException)
        {
            Exception why = await AbandonAsync(temporary, failed);
            if (ReferenceEquals(why, failed))
            {
                throw;
            }
            throw why;
        }
    }

    /// <summary>The words for a file that cannot be replaced as it was: it is never written in place.</summary>
    private static string ReplaceWords(string name, InPlaceReason reason, string? detail) => reason switch
    {
        InPlaceReason.Link => $"{name} is a link: it is not replaced.",
        InPlaceReason.NoSwap => $"The server cannot replace {name} in one step: it is not replaced.",
        InPlaceReason.Folder => $"{detail} may not be written, so {name} is not replaced.",
        InPlaceReason.Owner => $"{name} is owned by {detail}: it is not replaced.",
        InPlaceReason.Group => $"{name} is in the group {detail}, which you are not in: it is not replaced.",
        InPlaceReason.Mode => $"The permissions of {name} cannot be kept: it is not replaced.",
        _ => $"The server refused to replace {name} ({detail}): it is not replaced.",
    };

    /// <summary>Writes the pieces of <paramref name="source"/> into the temporary file, one piece to a call. Gives how many
    /// bytes, and all of them where they are no more than <see cref="RemoteLimits.LargestFile"/>, to be read back against.</summary>
    private async Task<(long Written, byte[]? Whole)> FillAsync(string temporary, Stream source, IProgress<long>? progress, CancellationToken cancel)
    {
        IRemoteFile file = await session.RunAsync(link => link.OpenAsync(temporary, RemoteOpen.WriteMade, cancel), cancel);
        MemoryStream? held = new();
        long written = 0;
        try
        {
            byte[] buffer = new byte[RemoteLimits.TransferPiece];
            int count;
            while ((count = await source.ReadAsync(buffer, cancel)) > 0)
            {
                ReadOnlyMemory<byte> piece = buffer.AsMemory(0, count);
                await session.RunAsync(_ => file.WriteAsync(piece, cancel).AsTask(), cancel);
                written += count;
                if (held is not null)
                {
                    if (written > RemoteLimits.LargestFile)
                    {
                        held = null;
                    }
                    else
                    {
                        held.Write(piece.Span);
                    }
                }
                progress?.Report(count);
            }
        }
        catch (Exception failed) when (failed is RemoteFailure or OperationCanceledException)
        {
            await CloseQuietlyAsync(file);
            throw;
        }
        await session.RunAsync(_ => file.DisposeAsync().AsTask(), cancel);
        return (written, held?.ToArray());
    }

    /// <summary>The size the server kept, and, for a file of no more than <see cref="RemoteLimits.LargestFile"/>, its bytes
    /// read back in pieces and compared. Above that only the size is checked.</summary>
    private async Task Checked(string temporary, string name, long written, byte[]? whole, CancellationToken cancel)
    {
        await session.RunAsync(link => SafeSave.VerifySizeAsync(link, temporary, written, name, cancel), cancel);
        if (whole is null)
        {
            return;
        }
        IRemoteFile file = await session.RunAsync(link => link.OpenAsync(temporary, RemoteOpen.Read, cancel), cancel);
        try
        {
            byte[] buffer = new byte[RemoteLimits.TransferPiece];
            long offset = 0;
            int count;
            while ((count = await session.RunAsync(_ => file.ReadAsync(buffer, cancel).AsTask(), cancel)) > 0)
            {
                ReadOnlySpan<byte> meant = whole.AsSpan((int)Math.Min(offset, whole.Length));
                if (SafeSave.FirstDifference(meant[..Math.Min(meant.Length, count)], buffer.AsSpan(0, count)) is { } at)
                {
                    throw SafeSave.Mismatch($"{name} (the copy made beside it)", null, null, offset + at);
                }
                offset += count;
            }
            if (offset != whole.Length)
            {
                throw SafeSave.Mismatch($"{name} (the copy made beside it)", null, null, offset + 1);
            }
        }
        catch (Exception failed) when (failed is RemoteFailure or OperationCanceledException)
        {
            await CloseQuietlyAsync(file);
            throw;
        }
        await session.RunAsync(_ => file.DisposeAsync().AsTask(), cancel);
    }

    private async Task CloseQuietlyAsync(IRemoteFile file)
    {
        try
        {
            await session.RunAsync(_ => file.DisposeAsync().AsTask());
        }
        catch (RemoteFailure)
        {
            // The link is gone: there is no handle left to close.
        }
    }

    /// <summary>Removes the temporary file after a failure or a stop, or names it where the link dropped and it cannot be
    /// removed (it is a leftover for after the next Reconnect).</summary>
    private async Task<Exception> AbandonAsync(string temporary, Exception failed)
    {
        if (failed is RemoteFailure { Kind: RemoteFailureKind.Dropped } dropped)
        {
            return new SaveFailure(dropped.Kind, dropped.Message, null, temporary, null, dropped);
        }
        try
        {
            await session.RunAsync(link => SafeSave.DeleteLeftAsync(link, temporary));
        }
        catch (RemoteFailure)
        {
            // Gone with the session: the next Reconnect finds it.
        }
        return failed;
    }

    /// <summary>A link to a file is the file it leads to; a link to a folder, or to nothing, is skipped, saying so.</summary>
    private async Task<SideEntry> DescribeAsync(RemoteEntry entry, CancellationToken cancel)
    {
        switch (entry.Kind)
        {
            case RemoteKind.Folder:
                return new SideEntry(entry.Name, entry.FullPath, SideKind.Folder, 0, entry.Modified);
            case RemoteKind.File:
                return new SideEntry(entry.Name, entry.FullPath, SideKind.File, entry.Size, entry.Modified);
        }
        if (entry.LeadsToFolder)
        {
            return new SideEntry(entry.Name, entry.FullPath, SideKind.Skipped, 0, entry.Modified, "a link to a folder is not followed");
        }
        try
        {
            RemoteEntry end = await session.RunAsync(link => link.StatAsync(entry.FullPath, follow: true, cancel), cancel);
            return new SideEntry(entry.Name, entry.FullPath, SideKind.File, end.Size, end.Modified);
        }
        catch (RemoteFailure missing) when (missing.Kind is RemoteFailureKind.NotFound or RemoteFailureKind.Denied)
        {
            return new SideEntry(entry.Name, entry.FullPath, SideKind.Skipped, 0, entry.Modified, "a link that leads nowhere");
        }
    }
}
