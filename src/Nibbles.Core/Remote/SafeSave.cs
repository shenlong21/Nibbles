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
/// <param name="Sudo">The save was made with sudo.</param>
public sealed record SaveOutcome(bool Swapped, InPlaceReason? Reason = null, string? Detail = null, bool NoBackup = false, string? Left = null, bool Sudo = false);

/// <summary>A save that did not finish, with what it left on the server.</summary>
public class SaveFailure(
    RemoteFailureKind kind,
    string words,
    string? backup = null,
    string? temporary = null,
    long? differsAt = null,
    Exception? inner = null,
    bool sudo = false,
    bool writeRefused = false) : RemoteFailure(kind, words, inner)
{
    /// <summary>What is left (<see cref="Backup"/>) is owned by root: it is restored and removed through sudo.</summary>
    public bool Sudo { get; } = sudo;

    /// <summary>The server refused the write over the file itself (not a stat, a read or a new file): the one sign that
    /// offers saving with sudo.</summary>
    public bool WriteRefused { get; } = writeRefused;

    /// <summary>The copy of the file as it was before an in-place save, kept for <see cref="SafeSave.RestoreAsync"/>.</summary>
    public string? Backup { get; } = backup;

    /// <summary>A temporary file a drop could not remove.</summary>
    public string? Temporary { get; } = temporary;

    /// <summary>For a mismatch: the first byte, counted from 1, where what the server holds is not what was meant.</summary>
    public long? DiffersAt { get; } = differsAt;
}

/// <summary>What <see cref="SafeSave.PrepareSwapAsync"/> found.</summary>
/// <param name="Temporary">The empty temporary file made beside the file, with its owner, group and mode; null where the file cannot be swapped.</param>
/// <param name="Reason">Where <paramref name="Temporary"/> is null: why the file must be written in place.</param>
/// <param name="Detail">What <paramref name="Reason"/> says more of.</param>
public sealed record SwapPlan(string? Temporary, InPlaceReason? Reason = null, string? Detail = null);

/// <summary>How <see cref="SafeSave.FinishSwapAsync"/> ended.</summary>
/// <param name="Swapped">The temporary file is now the file.</param>
/// <param name="Detail">Where it is not: the server's words for refusing the swap. The temporary file is gone.</param>
public sealed record SwapEnd(bool Swapped, string? Detail = null);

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
        SwapPlan plan = await PrepareSwapAsync(link, path, names, cancel);
        if (plan.Temporary is not { } temporary)
        {
            return await InPlaceAsync(link, path, bytes, plan.Reason!.Value, plan.Detail, cancel);
        }
        try
        {
            await link.WriteNewAsync(temporary, bytes, cancel);
        }
        catch (Exception failed) when (failed is RemoteFailure or OperationCanceledException)
        {
            throw await AbandonedAsync(link, temporary, failed);
        }
        SwapEnd end = await FinishSwapAsync(link, temporary, path, bytes.Length, bytes, cancel);
        return end.Swapped
            ? new SaveOutcome(true)
            : await InPlaceAsync(link, path, bytes, InPlaceReason.Swap, end.Detail, cancel);
    }

    /// <summary>The first half of a swap: looks at the file, makes an empty temporary file beside it, and gives it the file's
    /// owner, group and mode before a byte is in. Gives the temporary file's path, or why the file cannot be swapped and must be
    /// written in place (nothing is left on the server then). The caller writes the bytes into the temporary file and calls
    /// <see cref="FinishSwapAsync"/>; where its writing fails it calls <see cref="AbandonedAsync"/>.</summary>
    /// <exception cref="RemoteFailure">The file cannot be looked at (gone, denied), or a step failed; nothing is left.</exception>
    public static async Task<SwapPlan> PrepareSwapAsync(IRemoteLink link, string path, UserNames names, CancellationToken cancel = default)
    {
        RemoteEntry original = await link.StatAsync(path, follow: false, cancel);
        if (original.Kind == RemoteKind.Link)
        {
            return new SwapPlan(null, InPlaceReason.Link);
        }
        if (!await link.HasPosixRenameAsync(cancel))
        {
            return new SwapPlan(null, InPlaceReason.NoSwap);
        }
        string folder = RemotePath.Parent(path);
        string name = RemotePath.Name(path);
        string temporary;
        try
        {
            temporary = await CreateTemporaryAsync(link, folder, name, "tmp", cancel);
        }
        catch (RemoteFailure denied) when (denied.Kind == RemoteFailureKind.Denied)
        {
            return new SwapPlan(null, InPlaceReason.Folder, folder);
        }
        try
        {
            RemoteEntry made = await link.StatAsync(temporary, follow: false, cancel);
            // SFTP never says who we are, but a file just made is ours: if the original is another's, a swap would hand it to us.
            if (made.Uid != original.Uid)
            {
                return await GiveUpAsync(InPlaceReason.Owner, names.User(original.Uid));
            }
            if (made.Gid != original.Gid)
            {
                try
                {
                    await link.SetGroupAsync(temporary, original.Gid, cancel);
                }
                catch (RemoteFailure refused) when (refused.Kind is RemoteFailureKind.Denied or RemoteFailureKind.Unsupported)
                {
                    return await GiveUpAsync(InPlaceReason.Group, names.Group(original.Gid));
                }
            }
            // Before a byte is written, so a file kept private is never readable by others, even for a moment.
            try
            {
                await link.SetModeAsync(temporary, original.Mode, cancel);
            }
            catch (RemoteFailure refused) when (refused.Kind is RemoteFailureKind.Denied or RemoteFailureKind.Unsupported)
            {
                return await GiveUpAsync(InPlaceReason.Mode, null);
            }
            return new SwapPlan(temporary);
        }
        catch (Exception failed) when (failed is RemoteFailure or OperationCanceledException)
        {
            throw await AbandonedAsync(link, temporary, failed);
        }

        async Task<SwapPlan> GiveUpAsync(InPlaceReason reason, string? detail)
        {
            await DeleteQuietlyAsync(link, temporary);
            return new SwapPlan(null, reason, detail);
        }
    }

    /// <summary>The second half: checks the temporary file holds <paramref name="length"/> bytes, reads it back and compares it
    /// with <paramref name="expected"/> where that is given, swaps it over <paramref name="path"/> in one step, and reads the
    /// path back. Where the server refuses the swap the temporary file is removed and <see cref="SwapEnd.Swapped"/> is false,
    /// with the server's words. Any other failure removes the temporary file too, or names it where a drop made that
    /// impossible.</summary>
    /// <exception cref="SaveFailure">The file holds other than was written, or the link dropped; the temporary file is named
    /// where it stays.</exception>
    public static async Task<SwapEnd> FinishSwapAsync(IRemoteLink link, string temporary, string path, long length, ReadOnlyMemory<byte>? expected, CancellationToken cancel = default)
    {
        string name = RemotePath.Name(path);
        bool swapped = false;
        try
        {
            await VerifySizeAsync(link, temporary, length, name, cancel);
            if (expected is { } meant)
            {
                byte[] copy = await link.ReadAsync(temporary, Limit(length), cancel);
                if (FirstDifference(meant.Span, copy) is { } wrong)
                {
                    throw Mismatch(name + " (the copy made beside it)", null, null, wrong);
                }
            }
            try
            {
                await link.SwapAsync(temporary, path, cancel);
            }
            catch (RemoteFailure refused) when (refused.Kind != RemoteFailureKind.Dropped)
            {
                await DeleteQuietlyAsync(link, temporary);
                return new SwapEnd(false, refused.Message);
            }
            swapped = true;
            if (expected is { } after)
            {
                byte[] now = await link.ReadAsync(path, Limit(length), cancel);
                if (FirstDifference(after.Span, now) is { } differs)
                {
                    throw Mismatch(path, null, null, differs);
                }
            }
            return new SwapEnd(true);
        }
        catch (Exception failed) when (!swapped && failed is RemoteFailure or OperationCanceledException)
        {
            throw await AbandonedAsync(link, temporary, failed);
        }
    }

    /// <summary>What to throw where writing into a temporary file failed or was stopped: the failure itself after the temporary
    /// file is removed, or, where the link dropped and it cannot be removed, a <see cref="SaveFailure"/> naming it for after the
    /// next Reconnect.</summary>
    public static async Task<Exception> AbandonedAsync(IRemoteLink link, string temporary, Exception failed)
    {
        if (failed is RemoteFailure { Kind: RemoteFailureKind.Dropped } dropped)
        {
            return new SaveFailure(dropped.Kind, dropped.Message, null, temporary, null, dropped);
        }
        await DeleteQuietlyAsync(link, temporary);
        return failed;
    }

    /// <summary>Whether a temporary file holds the length it should, else a mismatch.</summary>
    internal static async Task VerifySizeAsync(IRemoteLink link, string temporary, long length, string name, CancellationToken cancel)
    {
        RemoteEntry written = await link.StatAsync(temporary, follow: false, cancel);
        if (written.Size != length)
        {
            throw new RemoteFailure(RemoteFailureKind.Mismatch,
                $"The server kept {Count(written.Size)} of {Count(length)} bytes of {name}.");
        }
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
            try
            {
                await link.WriteOverAsync(path, bytes, cancel);
            }
            catch (RemoteFailure refused) when (refused.Kind == RemoteFailureKind.Denied)
            {
                // The server refused before it wrote anything: the file is as it was, and a copy of it would only litter.
                if (backup is not null)
                {
                    await DeleteQuietlyAsync(link, backup);
                }
                throw new SaveFailure(refused.Kind, refused.Message, null, null, null, refused, writeRefused: true);
            }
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
            backup = await CreateTemporaryAsync(link, folder, name, "bak", cancel);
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

    /// <summary>A name for a file of ours in a folder: <c>.name.nibbles-&lt;12 hex digits&gt;.extension</c>, or
    /// <c>.nibbles-…</c> where <paramref name="name"/> is empty (a file that is a copy of no file).</summary>
    internal static string TemporaryName(string folder, string name, string extension) =>
        RemotePath.Combine(folder, $"{(name.Length == 0 ? string.Empty : "." + name)}.nibbles-{Convert.ToHexString(RandomNumberGenerator.GetBytes(HexBytes)).ToLowerInvariant()}.{extension}");

    /// <summary>Makes <see cref="TemporaryName"/> in the folder, an empty file, a new name once if the first is taken.</summary>
    public static async Task<string> CreateTemporaryAsync(IRemoteLink link, string folder, string name, string extension, CancellationToken cancel)
    {
        for (int attempt = 1; ; attempt++)
        {
            string path = TemporaryName(folder, name, extension);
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
    internal static async Task<bool> DeleteQuietlyAsync(IRemoteLink link, string path, CancellationToken cancel = default)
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

    internal static SaveFailure Mismatch(string where, string? backup, string? temporary, long at, bool sudo = false)
    {
        string kept = backup is null ? string.Empty : " The file before the save is kept.";
        return new SaveFailure(RemoteFailureKind.Mismatch,
            $"{where} on the server does not hold what was saved (it differs from byte {Count(at)}).{kept}", backup, temporary, at, sudo: sudo);
    }

    /// <summary>Where two byte runs first differ, counted from 1 (the end of the shorter, if one is a start of the other); null
    /// where they are the same. The whole of both, byte for byte: both are in memory, and a hash would say less.</summary>
    internal static long? FirstDifference(ReadOnlySpan<byte> meant, ReadOnlySpan<byte> held)
    {
        int common = meant.CommonPrefixLength(held);
        return common == meant.Length && common == held.Length ? null : common + 1;
    }

    internal static long Limit(long length) => Math.Max(RemoteLimits.LargestFile, length);

    private static string Count(long number) => number.ToString("N0", CultureInfo.InvariantCulture);
}
