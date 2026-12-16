using System.Globalization;
using System.Security.Cryptography;

namespace Nibbles.Core.Remote;

/// <summary>Why a save was written over the file in place and not swapped in.</summary>
public enum InPlaceReason
{
    /// <summary>The file is a link: SSH.NET cannot read where it leads, and writing through it keeps it a link.</summary>
    Link,

    /// <summary>The server cannot swap one file over another in one step.</summary>
    NoSwap,

    /// <summary>The folder may not be written, so no new file can be made beside the file. The detail is the folder.</summary>
    Folder,

    /// <summary>The file belongs to another user, whom a swap would replace with us. The detail is the owner.</summary>
    Owner,

    /// <summary>The file belongs to a group we are not in. The detail is the group.</summary>
    Group,

    /// <summary>The file's mode could not be given to the new file.</summary>
    Mode,

    /// <summary>The server refused the swap. The detail is its words.</summary>
    Swap,
}

/// <summary>How a save was done.</summary>
/// <param name="Swapped">A new file was written beside the file and swapped over it.</param>
/// <param name="Reason">Where it was not: why the file was written in place.</param>
/// <param name="Detail">What <see cref="Reason"/> says more of (the folder, the owner, the group, the server's words).</param>
/// <param name="NoBackup">In place, with no copy of the file made first, because the folder may not be written.</param>
/// <param name="Left">A backup that could not be removed after a good save: its path.</param>
public sealed record SaveOutcome(bool Swapped, InPlaceReason? Reason = null, string? Detail = null, bool NoBackup = false, string? Left = null);

/// <summary>A save that did not finish, with what it left on the server.</summary>
public sealed class SaveFailure(
    RemoteFailureKind kind,
    string words,
    string? backup = null,
    string? temporary = null,
    long? differsAt = null,
    Exception? inner = null) : RemoteFailure(kind, words, inner)
{
    /// <summary>The copy of the file as it was before an in-place save, kept for <see cref="SafeSave.RestoreAsync"/>.</summary>
    public string? Backup { get; } = backup;

    /// <summary>A temporary file a drop could not remove.</summary>
    public string? Temporary { get; } = temporary;

    /// <summary>For a mismatch: the first byte, counted from 1, where what the server holds is not what was meant.</summary>
    public long? DiffersAt { get; } = differsAt;
}

/// <summary>
/// A file saved to the server so that it is never left cut short and never silently different from what was meant. The steps
/// are on an <see cref="IRemoteLink"/> and need no window. By default a new file is written beside the real one (same folder,
/// the original's mode), its size checked and its bytes read back, and swapped over the original in one step. Where that
/// cannot keep the file as it was, the file is written in place: first a backup beside it, then over its own bytes (never
/// emptied first), then set to its length. After every save the file is read back and compared.
/// </summary>
public static class SafeSave
{
    private const int HexBytes = 6;
    private const int PermissionBits = 0x1FF;

    /// <summary>Saves <paramref name="bytes"/> over <paramref name="path"/>; <paramref name="names"/> says who the numbers are,
    /// for the words of a reason.</summary>
    /// <exception cref="SaveFailure">The save did not finish or what the server holds is not what was meant; it names what is
    /// left on the server.</exception>
    /// <exception cref="RemoteFailure">The file cannot be looked at or written (gone, denied), with nothing changed.</exception>
    public static async Task<SaveOutcome> SaveAsync(IRemoteLink link, string path, ReadOnlyMemory<byte> bytes, UserNames names, CancellationToken cancel = default)
    {
        RemoteEntry original = await link.StatAsync(path, follow: false, cancel);
        if (original.Kind == RemoteKind.Link)
        {
            return await InPlaceAsync(link, path, bytes, InPlaceReason.Link, null, cancel);
        }
        if (!await link.HasPosixRenameAsync(cancel))
        {
            return await InPlaceAsync(link, path, bytes, InPlaceReason.NoSwap, null, cancel);
        }
        return await SwapInAsync(link, path, original, bytes, names, cancel);
    }

    /// <summary>Puts a backup back over the file, never emptying it first, reads the file back and compares it with the backup,
    /// and deletes the backup only when they match.</summary>
    /// <exception cref="SaveFailure">The file does not hold the backup after it; the backup is still there, and named.</exception>
    public static async Task RestoreAsync(IRemoteLink link, string path, string backup, CancellationToken cancel = default)
    {
        byte[] saved = await link.ReadAsync(backup, RemoteLimits.LargestFile, cancel);
        try
        {
            await link.WriteOverAsync(path, saved, cancel);
            byte[] now = await link.ReadAsync(path, Limit(saved.Length), cancel);
            if (FirstDifference(saved, now) is { } at)
            {
                throw Mismatch(path, backup, null, at);
            }
        }
        catch (RemoteFailure failed) when (failed is not SaveFailure)
        {
            throw new SaveFailure(failed.Kind, failed.Message, backup, null, null, failed);
        }
        await DeleteQuietlyAsync(link, backup);
    }

    /// <summary>Removes a file a save left behind, if it is still there; nothing is said where it is not.</summary>
    public static Task DeleteLeftAsync(IRemoteLink link, string path, CancellationToken cancel = default) => DeleteQuietlyAsync(link, path, cancel);

    private static async Task<SaveOutcome> SwapInAsync(IRemoteLink link, string path, RemoteEntry original, ReadOnlyMemory<byte> bytes, UserNames names, CancellationToken cancel)
    {
        string folder = RemotePath.Parent(path);
        string name = RemotePath.Name(path);
        string? temporary;
        try
        {
            temporary = await CreateExclusiveAsync(link, folder, name, "tmp", cancel);
        }
        catch (RemoteFailure denied) when (denied.Kind == RemoteFailureKind.Denied)
        {
            return await InPlaceAsync(link, path, bytes, InPlaceReason.Folder, folder, cancel);
        }
        try
        {
            RemoteEntry made = await link.StatAsync(temporary, follow: false, cancel);
            // SFTP never says who we are, but a file just made is ours: if the original is another's, a swap would hand it to us.
            if (made.Uid != original.Uid)
            {
                return await AbandonAsync(InPlaceReason.Owner, names.User(original.Uid));
            }
            if (made.Gid != original.Gid)
            {
                try
                {
                    await link.SetGroupAsync(temporary, original.Gid, cancel);
                }
                catch (RemoteFailure refused) when (refused.Kind is RemoteFailureKind.Denied or RemoteFailureKind.Unsupported)
                {
                    return await AbandonAsync(InPlaceReason.Group, names.Group(original.Gid));
                }
            }
            // Before a byte is written, so a file kept private is never readable by others, even for a moment.
            try
            {
                await link.SetModeAsync(temporary, original.Mode, cancel);
            }
            catch (RemoteFailure refused) when (refused.Kind is RemoteFailureKind.Denied or RemoteFailureKind.Unsupported)
            {
                return await AbandonAsync(InPlaceReason.Mode, null);
            }
            await link.WriteNewAsync(temporary, bytes, cancel);
            RemoteEntry written = await link.StatAsync(temporary, follow: false, cancel);
            if (written.Size != bytes.Length)
            {
                throw new RemoteFailure(RemoteFailureKind.Mismatch,
                    $"The server kept {Count(written.Size)} of {Count(bytes.Length)} bytes of {name}.");
            }
            byte[] copy = await link.ReadAsync(temporary, Limit(bytes.Length), cancel);
            if (FirstDifference(bytes.Span, copy) is { } wrong)
            {
                throw Mismatch(name + " (the copy made beside it)", null, null, wrong);
            }
            try
            {
                await link.SwapAsync(temporary, path, cancel);
            }
            catch (RemoteFailure refused) when (refused.Kind != RemoteFailureKind.Dropped)
            {
                return await AbandonAsync(InPlaceReason.Swap, refused.Message);
            }
            temporary = null;
            byte[] after = await link.ReadAsync(path, Limit(bytes.Length), cancel);
            if (FirstDifference(bytes.Span, after) is { } differs)
            {
                throw Mismatch(path, null, null, differs);
            }
            return new SaveOutcome(true);
        }
        catch (RemoteFailure failed)
        {
            if (temporary is null)
            {
                throw;
            }
            if (failed.Kind == RemoteFailureKind.Dropped)
            {
                // The link is gone: the temporary file cannot be removed now, so it is named for after the next Reconnect.
                throw new SaveFailure(failed.Kind, failed.Message, null, temporary, null, failed);
            }
            await DeleteQuietlyAsync(link, temporary);
            throw;
        }
        catch (OperationCanceledException)
        {
            if (temporary is not null)
            {
                await DeleteQuietlyAsync(link, temporary);
            }
            throw;
        }

        async Task<SaveOutcome> AbandonAsync(InPlaceReason reason, string? detail)
        {
            string leftover = temporary!;
            temporary = null;
            await DeleteQuietlyAsync(link, leftover);
            return await InPlaceAsync(link, path, bytes, reason, detail, cancel);
        }
    }

    private static async Task<SaveOutcome> InPlaceAsync(IRemoteLink link, string path, ReadOnlyMemory<byte> bytes, InPlaceReason reason, string? detail, CancellationToken cancel)
    {
        string folder = RemotePath.Parent(path);
        string name = RemotePath.Name(path);
        // Through a link both are its target's: the mode, and the text the backup must hold.
        RemoteEntry target = await link.StatAsync(path, follow: true, cancel);
        byte[] before = await link.ReadAsync(path, Limit(bytes.Length), cancel);
        string? backup = await MakeBackupAsync(link, folder, name, target.Mode, before, cancel);
        try
        {
            await link.WriteOverAsync(path, bytes, cancel);
            byte[] after = await link.ReadAsync(path, Limit(bytes.Length), cancel);
            if (FirstDifference(bytes.Span, after) is { } differs)
            {
                throw Mismatch(path, backup, null, differs);
            }
        }
        catch (RemoteFailure failed) when (failed is not SaveFailure)
        {
            if (backup is not null && failed.Kind == RemoteFailureKind.Denied)
            {
                // The server refused before it wrote anything: the file is as it was, and a copy of it would only litter.
                await DeleteQuietlyAsync(link, backup);
                throw;
            }
            throw backup is null ? failed : new SaveFailure(failed.Kind, failed.Message, backup, null, null, failed);
        }
        string? left = null;
        if (backup is not null && !await DeleteQuietlyAsync(link, backup))
        {
            left = backup;
        }
        return new SaveOutcome(false, reason, detail, backup is null, left);
    }

    /// <summary>The copy of the file as it is now, beside it, with its mode, written and read back before the file is touched;
    /// null where the folder may not be written.</summary>
    private static async Task<string?> MakeBackupAsync(IRemoteLink link, string folder, string name, int mode, byte[] before, CancellationToken cancel)
    {
        string backup;
        try
        {
            backup = await CreateExclusiveAsync(link, folder, name, "bak", cancel);
        }
        catch (RemoteFailure denied) when (denied.Kind == RemoteFailureKind.Denied)
        {
            return null;
        }
        try
        {
            try
            {
                await link.SetModeAsync(backup, mode, cancel);
            }
            catch (RemoteFailure refused) when (refused.Kind is RemoteFailureKind.Denied or RemoteFailureKind.Unsupported)
            {
                // A special bit the server will not set (the same refusal that put the save in place): the copy still takes
                // the permissions, so it is never more readable than the file.
                await link.SetModeAsync(backup, mode & PermissionBits, cancel);
            }
            await link.WriteNewAsync(backup, before, cancel);
            byte[] copy = await link.ReadAsync(backup, Limit(before.Length), cancel);
            if (FirstDifference(before, copy) is not null)
            {
                throw new RemoteFailure(RemoteFailureKind.Mismatch,
                    $"The copy of {name} made before saving does not hold the file. {name} was not changed.");
            }
            return backup;
        }
        catch (RemoteFailure failed)
        {
            if (failed.Kind == RemoteFailureKind.Dropped)
            {
                throw new SaveFailure(failed.Kind, failed.Message, null, backup, null, failed);
            }
            await DeleteQuietlyAsync(link, backup);
            throw;
        }
    }

    /// <summary>Makes <c>.name.nibbles-&lt;12 hex digits&gt;.extension</c> in the folder, an empty file, a new name once if the
    /// first is taken.</summary>
    private static async Task<string> CreateExclusiveAsync(IRemoteLink link, string folder, string name, string extension, CancellationToken cancel)
    {
        for (int attempt = 1; ; attempt++)
        {
            string path = RemotePath.Combine(folder, $".{name}.nibbles-{Convert.ToHexString(RandomNumberGenerator.GetBytes(HexBytes)).ToLowerInvariant()}.{extension}");
            try
            {
                await link.CreateNewAsync(path, cancel);
                return path;
            }
            catch (RemoteFailure taken) when (taken.Kind == RemoteFailureKind.Exists && attempt == 1)
            {
                // A clash of twelve random digits: once more is enough.
            }
        }
    }

    /// <summary>Removes a file, saying whether it is gone. A failure is not the save's: the file stays and is named.</summary>
    private static async Task<bool> DeleteQuietlyAsync(IRemoteLink link, string path, CancellationToken cancel = default)
    {
        try
        {
            await link.DeleteAsync(path, cancel);
            return true;
        }
        catch (RemoteFailure failed)
        {
            return failed.Kind == RemoteFailureKind.NotFound;
        }
    }

    private static SaveFailure Mismatch(string where, string? backup, string? temporary, long at)
    {
        string kept = backup is null ? string.Empty : " The file before the save is kept.";
        return new SaveFailure(RemoteFailureKind.Mismatch,
            $"{where} on the server does not hold what was saved (it differs from byte {Count(at)}).{kept}", backup, temporary, at);
    }

    /// <summary>Where two byte runs first differ, counted from 1 (the end of the shorter, if one is a start of the other); null
    /// where they are the same. The whole of both, byte for byte: both are in memory, and a hash would say less.</summary>
    private static long? FirstDifference(ReadOnlySpan<byte> meant, ReadOnlySpan<byte> held)
    {
        int common = meant.CommonPrefixLength(held);
        return common == meant.Length && common == held.Length ? null : common + 1;
    }

    private static long Limit(long length) => Math.Max(RemoteLimits.LargestFile, length);

    private static string Count(long number) => number.ToString("N0", CultureInfo.InvariantCulture);
}
