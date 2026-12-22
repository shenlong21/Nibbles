using System.Security.Cryptography;
using System.Text;

namespace Nibbles.Core.Remote;

/// <summary>A sudo save that did not finish, with what sudo answered. The words are the server's own where it has them; the
/// App puts the server and the user into the others. What it left on the server is <see cref="SaveFailure.Backup"/> and
/// <see cref="SaveFailure.Temporary"/>, as for any save.</summary>
public sealed class SudoFailure(
    SudoAnswer answer,
    string words,
    SudoStep? step = null,
    string? backup = null,
    string? temporary = null,
    Exception? inner = null) : SaveFailure(RemoteFailureKind.Failed, words, backup, temporary, null, inner, sudo: backup is not null)
{
    public SudoAnswer Answer { get; } = answer;

    /// <summary>Where the root script stopped, for <see cref="SudoAnswer.StepFailed"/>.</summary>
    public SudoStep? Step { get; } = step;
}

/// <summary>
/// A file saved with sudo, over the SFTP link and the command login. The text goes first to a private copy (mode 600) in the
/// user's home, which is ours, written and read back; then one sudo command puts it in place (<see cref="SudoCommand.Script"/>:
/// a swap that keeps owner, group and mode, or, for a link, a write over the file with a backup first); then the file is read
/// back and compared. The copy is removed whether the save worked or not, unless a drop makes that impossible, in which case it
/// is named. The password goes only to sudo's standard input, once for each command.
/// </summary>
public static class SudoSave
{
    private const int PrivateMode = 0x180;
    private const long SmallOutput = 64 * 1024;

    /// <summary>Saves <paramref name="bytes"/> over <paramref name="path"/> with sudo. <paramref name="askPassword"/> is asked
    /// for the password where one is needed and none is held, and again, with true, after one was not accepted; null is the
    /// person saying no. A password it gives is held in <paramref name="sudo"/>. <paramref name="seen"/> is the time and length
    /// of the file as the person last saw it (the tab opened it, or they chose to write over a change): where the file the name
    /// leads to, once the password is given, is not that one, nothing is written.</summary>
    /// <exception cref="SudoFailure">What sudo answered, where it was not done.</exception>
    /// <exception cref="SaveFailure">The file holds other than was meant, or the login dropped.</exception>
    /// <exception cref="RemoteFailure">The file cannot be looked at, or the private copy cannot be made.</exception>
    public static Task<SaveOutcome> SaveAsync(
        IRemoteLink link, IRemoteCommands commands, SudoState sudo, string path, ReadOnlyMemory<byte> bytes,
        Func<bool, Task<SudoPassword?>> askPassword, (DateTimeOffset Modified, long Size)? seen = null, CancellationToken cancel = default) =>
        PutAsync(link, commands, sudo, path, bytes, askPassword, forceInPlace: false, seen, cancel);

    /// <summary>Puts a backup that sudo left back over the file, in place, and removes it once the file holds it.</summary>
    public static async Task RestoreAsync(
        IRemoteLink link, IRemoteCommands commands, SudoState sudo, string path, string backup,
        Func<bool, Task<SudoPassword?>> askPassword, CancellationToken cancel = default)
    {
        Runner run = new(commands, sudo, askPassword, cancel);
        await run.ProbeAsync();
        byte[] saved = await run.CatAsync(backup);
        await PutAsync(link, commands, sudo, path, saved, askPassword, forceInPlace: true, null, cancel);
        await RemoveAsync(commands, sudo, backup, askPassword, cancel);
    }

    /// <summary>Removes a file sudo left (a backup).</summary>
    public static async Task RemoveAsync(IRemoteCommands commands, SudoState sudo, string path, Func<bool, Task<SudoPassword?>> askPassword, CancellationToken cancel = default)
    {
        Runner run = new(commands, sudo, askPassword, cancel);
        await run.ProbeAsync();
        (_, SudoReply reply) = await run.RunAsync(password => SudoCommand.Remove(password, path), SmallOutput);
        if (reply.Answer != SudoAnswer.Done)
        {
            throw Failed(reply);
        }
    }

    /// <summary>Where a path really leads, links followed, as root sees it: for telling the person that a link leads to a
    /// sudoers file before anything is written.</summary>
    public static async Task<string> ResolveAsync(IRemoteCommands commands, SudoState sudo, string path, Func<bool, Task<SudoPassword?>> askPassword, CancellationToken cancel = default)
    {
        Runner run = new(commands, sudo, askPassword, cancel);
        await run.ProbeAsync();
        return await run.ResolveAsync(path);
    }

    private static async Task<SaveOutcome> PutAsync(
        IRemoteLink link, IRemoteCommands commands, SudoState sudo, string path, ReadOnlyMemory<byte> bytes,
        Func<bool, Task<SudoPassword?>> askPassword, bool forceInPlace, (DateTimeOffset Modified, long Size)? seen, CancellationToken cancel)
    {
        if (SudoCommand.HasControl(path))
        {
            throw new SudoFailure(SudoAnswer.Failed, "A name with a control character cannot be saved with sudo: no shell line can carry it.");
        }
        string name = RemotePath.Name(path);
        // The folder the name is in, as it is now: the script writes nothing if it is elsewhere when it runs.
        string place = await link.CanonicalFolderAsync(RemotePath.Parent(path), cancel);
        RemoteEntry named = await link.StatAsync(path, follow: false, cancel);
        RemoteEntry target;
        // Until the command that writes is sent there is no backup to name.
        bool inPlace = false;
        string beside = string.Empty;
        Runner run = new(commands, sudo, askPassword, cancel);
        string copy = await SafeSave.CreateTemporaryAsync(link, link.Home, string.Empty, "tmp", cancel);
        bool keepCopy = false;
        try
        {
            await link.SetModeAsync(copy, PrivateMode, cancel);
            await link.WriteNewAsync(copy, bytes, cancel);
            await SafeSave.VerifySizeAsync(link, copy, bytes.Length, name, cancel);
            byte[] held = await link.ReadAsync(copy, SafeSave.Limit(bytes.Length), cancel);
            if (SafeSave.FirstDifference(bytes.Span, held) is { } wrong)
            {
                throw SafeSave.Mismatch(name + " (the private copy)", null, null, wrong);
            }
            await run.ProbeAsync();
            // A link (or a restore) is written through where root finds it leads now, and the script writes nothing if it leads
            // elsewhere by the time it runs. A sudoers file it leads to is swapped at that path, so is no write in place and has
            // no backup.
            bool through = forceInPlace || named.Kind == RemoteKind.Link;
            string leads = through ? await run.ResolveAsync(path) : path;
            // Looked at again once the password is given and where the name leads is known: it must be the file the person saw.
            target = await link.StatAsync(path, follow: true, cancel);
            if (seen is { } was && (target.Modified != was.Modified || target.Size != was.Size))
            {
                throw new SudoFailure(SudoAnswer.StepFailed, path + " is not the file that was opened.", SudoStep.Resolve);
            }
            inPlace = through && !SudoCommand.IsSudoersName(leads);
            beside = SafeSave.TemporaryName(RemotePath.Parent(path), name, inPlace ? "bak" : "tmp");
            (RemoteCommandResult _, SudoReply reply) = await run.RunAsync(
                password => SudoCommand.Put(through, password, copy, path, beside, target.Uid, target.Gid, target.Mode, bytes.Length, leads, place), SmallOutput);
            if (reply.Answer != SudoAnswer.Done)
            {
                throw await FailedPutAsync(run, reply, path, beside, inPlace);
            }
            byte[] now = await ReadBackAsync(link, run, path, bytes.Length, cancel);
            if (SafeSave.FirstDifference(bytes.Span, now) is { } differs)
            {
                throw SafeSave.Mismatch(path, inPlace ? beside : null, null, differs, sudo: inPlace);
            }
            string? left = inPlace ? await RemoveBackupAsync(run, beside) : null;
            return new SaveOutcome(!inPlace, inPlace ? InPlaceReason.Link : null, null, false, left, Sudo: true);
        }
        catch (RemoteFailure dropped) when (dropped.Kind == RemoteFailureKind.Dropped && dropped is not SaveFailure)
        {
            // Neither the copy nor a backup can be removed over a login that is gone: they are named, for after Reconnect.
            keepCopy = true;
            throw new SaveFailure(dropped.Kind, dropped.Message, inPlace ? beside : null, copy, null, dropped, sudo: inPlace);
        }
        finally
        {
            if (!keepCopy)
            {
                await SafeSave.DeleteQuietlyAsync(link, copy);
            }
        }
    }

    /// <summary>The file as the server holds it: over SFTP, else, where this login may not read it, through sudo.</summary>
    private static async Task<byte[]> ReadBackAsync(IRemoteLink link, Runner run, string path, long length, CancellationToken cancel)
    {
        try
        {
            return await link.ReadAsync(path, SafeSave.Limit(length), cancel);
        }
        catch (RemoteFailure refused) when (refused.Kind == RemoteFailureKind.Denied)
        {
            return await run.CatAsync(path, SafeSave.Limit(length));
        }
    }

    /// <summary>Removes the backup of an in-place save once the file is read back: its path where it could not be removed.</summary>
    private static async Task<string?> RemoveBackupAsync(Runner run, string backup)
    {
        try
        {
            (_, SudoReply reply) = await run.RunAsync(password => SudoCommand.Remove(password, backup), SmallOutput);
            return reply.Answer == SudoAnswer.Done ? null : backup;
        }
        catch (RemoteFailure)
        {
            return backup;
        }
    }

    private static async Task<SudoFailure> FailedPutAsync(Runner run, SudoReply reply, string path, string beside, bool inPlace)
    {
        // A write that stopped partway keeps the backup, made first in the script; every step before it removed its own file.
        string? backup = inPlace && reply.Step is (SudoStep.Write or SudoStep.Length) ? beside : null;
        if (reply.Answer != SudoAnswer.CheckFailed)
        {
            return new SudoFailure(reply.Answer, reply.Words, reply.Step, backup);
        }
        // visudo named the copy it checked, which stands in the real file's folder: put the target's name on it.
        string real = path;
        try
        {
            real = await run.ResolveAsync(path);
        }
        catch (RemoteFailure)
        {
            // The words still say what was wrong, on the name the person saw.
        }
        return new SudoFailure(reply.Answer, SudoCommand.OnTarget(reply.Words, SudoCommand.CheckedCopy(real, beside), real), reply.Step);
    }

    private static SudoFailure Failed(SudoReply reply) => new(reply.Answer, reply.Words, reply.Step);

    /// <summary>Runs lines through sudo as the session's state says: with no password where none is needed, else with the held
    /// password on standard input, asked for when there is none, and asked for again when it was not accepted. One try for a
    /// password a command, never repeated by itself.</summary>
    private sealed class Runner(IRemoteCommands commands, SudoState sudo, Func<bool, Task<SudoPassword?>> ask, CancellationToken cancel)
    {
        private bool refused;

        /// <summary>Learns, once a session, whether sudo needs a password.</summary>
        public async Task ProbeAsync()
        {
            if (sudo.NoPassword is not null)
            {
                return;
            }
            RemoteCommandResult result = await commands.RunAsync(SudoCommand.Probe(), ReadOnlyMemory<byte>.Empty, SmallOutput, cancel);
            SudoReply reply = SudoCommand.Read(result.Exit, result.Errors);
            switch (reply.Answer)
            {
                case SudoAnswer.Done:
                    sudo.NoPassword = true;
                    break;
                case SudoAnswer.NeedsPassword:
                    sudo.NoPassword = false;
                    break;
                default:
                    throw Failed(reply);
            }
        }

        public async Task<(RemoteCommandResult Result, SudoReply Reply)> RunAsync(Func<bool, string> line, long most)
        {
            for (; ; )
            {
                cancel.ThrowIfCancellationRequested();
                if (sudo.NoPassword == true)
                {
                    RemoteCommandResult plain = await commands.RunAsync(line(false), ReadOnlyMemory<byte>.Empty, most, cancel);
                    SudoReply said = SudoCommand.Read(plain.Exit, plain.Errors);
                    if (said.Answer == SudoAnswer.NeedsPassword)
                    {
                        // The server stopped letting this login by without one: ask, as for any server that needs it.
                        sudo.NoPassword = false;
                        continue;
                    }
                    return (plain, said);
                }
                SudoPassword password = sudo.Password ?? await Ask();
                byte[] input = password.Input();
                RemoteCommandResult result;
                try
                {
                    result = await commands.RunAsync(line(true), input, most, cancel);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(input);
                }
                SudoReply reply = SudoCommand.Read(result.Exit, result.Errors);
                if (reply.Answer == SudoAnswer.WrongPassword)
                {
                    sudo.Forget();
                    refused = true;
                    continue;
                }
                return (result, reply);
            }
        }

        /// <summary>A file's bytes through sudo.</summary>
        public async Task<byte[]> CatAsync(string path, long most = RemoteLimits.LargestFile)
        {
            (RemoteCommandResult result, SudoReply reply) = await RunAsync(password => SudoCommand.Cat(password, path), most);
            return reply.Answer == SudoAnswer.Done ? result.Output : throw Failed(reply);
        }

        /// <summary>Where a path really leads, as root sees it.</summary>
        public async Task<string> ResolveAsync(string path)
        {
            (RemoteCommandResult result, SudoReply reply) = await RunAsync(password => SudoCommand.Resolve(password, path), SmallOutput);
            if (reply.Answer != SudoAnswer.Done)
            {
                throw Failed(reply);
            }
            string real = Encoding.UTF8.GetString(result.Output).Trim();
            return real.Length > 0 ? real : throw new SudoFailure(SudoAnswer.StepFailed, path + " cannot be resolved.", SudoStep.Resolve);
        }

        private async Task<SudoPassword> Ask()
        {
            SudoPassword? typed = await ask(refused);
            if (typed is null)
            {
                throw new SudoFailure(SudoAnswer.Cancelled, string.Empty);
            }
            sudo.Hold(typed);
            return typed;
        }
    }
}
