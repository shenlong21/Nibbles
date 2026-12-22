using System.Security.Cryptography;

namespace Nibbles.Core.Remote;

/// <summary>A sudo save that did not finish, with what sudo answered. The words are the server's own where it has them; the
/// App puts the server and the user into the others. A sudo save leaves no backup: what it left on the server is
/// <see cref="SaveFailure.Temporary"/>, the private copy, where a drop kept it from being removed.</summary>
public sealed class SudoFailure(
    SudoAnswer answer,
    string words,
    SudoStep? step = null,
    Exception? inner = null) : SaveFailure(RemoteFailureKind.Failed, words, null, null, null, inner)
{
    public SudoAnswer Answer { get; } = answer;

    /// <summary>Where the root script stopped, for <see cref="SudoAnswer.StepFailed"/>.</summary>
    public SudoStep? Step { get; } = step;
}

/// <summary>
/// A plain file saved with sudo, over the SFTP link and the command login. A link is never saved with sudo: the person opens
/// the file it leads to. The text goes first to a private copy (mode 600) in the user's home, which is ours, written and read
/// back; then one sudo command swaps it in at the file's own name, with its owner, group and mode
/// (<see cref="SudoCommand.Script"/>); then the file is read back and compared. The copy is removed whether the save worked or
/// not, unless a drop makes that impossible, in which case it is named. The password goes only to sudo's standard input, once
/// for each command.
/// </summary>
public static class SudoSave
{
    private const int PrivateMode = 0x180;
    private const long SmallOutput = 64 * 1024;

    /// <summary>Saves <paramref name="bytes"/> over <paramref name="path"/> with sudo. <paramref name="askPassword"/> is asked
    /// for the password where one is needed and none is held, and again, with true, after one was not accepted; null is the
    /// person saying no. A password it gives is held in <paramref name="sudo"/>. <paramref name="place"/> is the real path of the
    /// folder the file was opened in: nothing is written where the folder the name is in is not that one now, nor when the
    /// script runs, whatever a folder above it was turned into since.</summary>
    /// <exception cref="SudoFailure">What sudo answered, where it was not done; <see cref="SudoAnswer.IsLink"/> for a link.</exception>
    /// <exception cref="SaveFailure">The file holds other than was meant, or the login dropped.</exception>
    /// <exception cref="RemoteFailure">The file cannot be looked at, or the private copy cannot be made.</exception>
    public static async Task<SaveOutcome> SaveAsync(
        IRemoteLink link, IRemoteCommands commands, SudoState sudo, string path, ReadOnlyMemory<byte> bytes, string place,
        Func<bool, Task<SudoPassword?>> askPassword, CancellationToken cancel = default)
    {
        if (SudoCommand.HasControl(path))
        {
            throw new SudoFailure(SudoAnswer.Failed, "A name with a control character cannot be saved with sudo: no shell line can carry it.");
        }
        string name = RemotePath.Name(path);
        if (await link.CanonicalFolderAsync(RemotePath.Parent(path), cancel) != place)
        {
            throw new SudoFailure(SudoAnswer.StepFailed, string.Empty, SudoStep.Resolve);
        }
        RemoteEntry target = await link.StatAsync(path, follow: false, cancel);
        if (target.Kind == RemoteKind.Link)
        {
            throw new SudoFailure(SudoAnswer.IsLink, string.Empty);
        }
        string beside = SafeSave.TemporaryName(RemotePath.Parent(path), name, "tmp");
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
            (RemoteCommandResult _, SudoReply reply) = await run.RunAsync(
                password => SudoCommand.Put(password, copy, path, beside, target.Uid, target.Gid, target.Mode, place), SmallOutput);
            if (reply.Answer != SudoAnswer.Done)
            {
                // visudo names the copy it checked, in the file's own folder: the words put the file's name on it.
                throw new SudoFailure(reply.Answer, reply.Answer == SudoAnswer.CheckFailed
                    ? SudoCommand.OnTarget(reply.Words, SudoCommand.CheckedCopy(RemotePath.Combine(place, name), beside), path)
                    : reply.Words, reply.Step);
            }
            byte[] now = await ReadBackAsync(link, run, path, bytes.Length, cancel);
            if (SafeSave.FirstDifference(bytes.Span, now) is { } differs)
            {
                throw SafeSave.Mismatch(path, null, null, differs);
            }
            return new SaveOutcome(true, null, null, false, null, Sudo: true);
        }
        catch (RemoteFailure dropped) when (dropped.Kind == RemoteFailureKind.Dropped && dropped is not SaveFailure)
        {
            // The copy cannot be removed over a login that is gone: it is named, for after Reconnect.
            keepCopy = true;
            throw new SaveFailure(dropped.Kind, dropped.Message, null, copy, null, dropped);
        }
        finally
        {
            if (!keepCopy)
            {
                await SafeSave.DeleteQuietlyAsync(link, copy);
            }
        }
    }

    /// <summary>Learns, once a session, whether sudo needs a password (<see cref="SudoState.NoPassword"/>); asks nothing.</summary>
    public static Task ProbeAsync(IRemoteCommands commands, SudoState sudo, CancellationToken cancel = default) =>
        new Runner(commands, sudo, _ => Task.FromResult<SudoPassword?>(null), cancel).ProbeAsync();

    /// <summary>The file as the server holds it: over SFTP, else, where this login may not read it, through sudo.</summary>
    private static async Task<byte[]> ReadBackAsync(IRemoteLink link, Runner run, string path, long length, CancellationToken cancel)
    {
        try
        {
            return await link.ReadAsync(path, SafeSave.Limit(length), cancel);
        }
        catch (RemoteFailure refused) when (refused.Kind == RemoteFailureKind.Denied)
        {
            try
            {
                return await run.CatAsync(path, SafeSave.Limit(length));
            }
            catch (SudoFailure gone) when (gone.Step == SudoStep.Resolve)
            {
                throw new SaveFailure(RemoteFailureKind.Mismatch, $"{path} on the server could not be read back: it is no longer a plain file.", inner: gone);
            }
        }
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
        public async Task<byte[]> CatAsync(string path, long most)
        {
            (RemoteCommandResult result, SudoReply reply) = await RunAsync(password => SudoCommand.Cat(password, path), most);
            return reply.Answer == SudoAnswer.Done ? result.Output : throw Failed(reply);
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
