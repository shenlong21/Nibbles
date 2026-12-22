using Avalonia.Threading;
using Nibbles.Core.Remote;
using Nibbles.Editor;

namespace Nibbles.App.ServerFiles;

/// <summary>
/// Saving a remote file with sudo: offered only after the server refused a write (never up front), asked for by the person,
/// and kept for the tab once it worked. The work is <see cref="SudoSave"/>'s, on the session's command login; this asks the
/// password (never filled in from the connection's saved login), tells the person first that a sudoers file is checked by
/// <c>visudo</c>, and says what came of it. The password is held by the session, in memory, until the server's last page and
/// file close.
/// </summary>
internal sealed partial class ServerFilesController
{
    private readonly HashSet<Guid> sudoLogins = [];

    /// <summary>Whether the tab in front saves with sudo from now on (the path bar says so).</summary>
    public bool SavesWithSudo(ITab? tab) => tab is EditorTab editor && files.TryGetValue(editor, out FileState? file) && file.Sudo;

    /// <summary>Whether Save with Sudo can be run: a changed remote tab in front whose save was refused for permission, or that
    /// saves with sudo.</summary>
    public bool CanSaveWithSudo => host.Front is EditorTab { Dirty: true } tab
        && files.TryGetValue(tab, out FileState? file) && !file.Gone && (file.SudoOffered || file.Sudo);

    /// <summary>Saves the tab in front with sudo, as the banner's button does.</summary>
    public void SaveWithSudoFront()
    {
        if (host.Front is EditorTab tab && files.ContainsKey(tab))
        {
            Observe(SaveAsync(tab, withSudo: true));
        }
    }

    /// <summary>Whether the login being made is the command login sudo needs, whose question says so.</summary>
    private bool SudoLoginIn(Connection connection) => sudoLogins.Contains(connection.Id);

    /// <summary>Puts the file's bytes in place with sudo. A sudoers file (by its name, or found through a link) is told of first
    /// and saved only after visudo checks it; the script decides that for itself, whatever is told here. <paramref name="seen"/>
    /// is the file as the person last saw it: nothing is written to another that the name leads to once the password is given.</summary>
    private async Task<SaveOutcome> PutWithSudoAsync(FileState file, byte[] bytes, (DateTimeOffset Modified, long Size) seen)
    {
        RemoteSession session = file.Hold.Session;
        string path = file.Path;
        bool first = !file.Sudo;
        bool sudoers = SudoCommand.IsSudoersName(path);
        bool told = false;
        file.SudoOffered = true;

        async Task<SudoPassword?> Ask(bool refused)
        {
            told |= sudoers && first;
            return await AskPasswordAsync(file.Connection, refused, sudoers && first);
        }

        async Task<SaveOutcome> Work(IRemoteLink link, IRemoteCommands commands)
        {
            if (first && (sudoers || (await link.StatAsync(path, follow: false)).Kind == RemoteKind.Link))
            {
                // Asks the password where one is needed, so that the question can carry the notice; a link is followed first.
                sudoers |= SudoCommand.IsSudoersName(await SudoSave.ResolveAsync(commands, session.Sudo, path, Ask));
                if (sudoers && !told && !await ConfirmSudoersAsync())
                {
                    throw new SudoFailure(SudoAnswer.Cancelled, string.Empty);
                }
            }
            return await SudoSave.SaveAsync(link, commands, session.Sudo, path, bytes, Ask, seen);
        }

        return await RunWithSudoAsync(file.Connection, session, Work);
    }

    private async Task RestoreWithSudoAsync(RemoteSession session, Leftover backup) =>
        await RunWithSudoAsync(backup.Connection, session, async (link, commands) =>
        {
            await SudoSave.RestoreAsync(link, commands, session.Sudo, backup.File, backup.Path, refused => AskPasswordAsync(backup.Connection, refused, false));
            return true;
        });

    private async Task RemoveWithSudoAsync(RemoteSession session, Leftover backup) =>
        await RunWithSudoAsync(backup.Connection, session, async (_, commands) =>
        {
            await SudoSave.RemoveAsync(commands, session.Sudo, backup.Path, refused => AskPasswordAsync(backup.Connection, refused, false));
            return true;
        });

    /// <summary>Runs work on the command login, marking its own login as the sudo one so that a question it asks says so.</summary>
    private async Task<T> RunWithSudoAsync<T>(Connection connection, RemoteSession session, Func<IRemoteLink, IRemoteCommands, Task<T>> work)
    {
        sudoLogins.Add(connection.Id);
        try
        {
            return await session.RunWithCommandsAsync(work);
        }
        finally
        {
            sudoLogins.Remove(connection.Id);
        }
    }

    /// <summary>Asks the sudo password in the window's secret dialog; null where the person gives up. It is never given the
    /// connection's saved secret, even where the two are the same word.</summary>
    private async Task<SudoPassword?> AskPasswordAsync(Connection connection, bool refused, bool sudoers)
    {
        string question = ServerFilesWords.SudoQuestion(connection.Address, connection.User, refused, sudoers);
        string? typed = await Dispatcher.UIThread.InvokeAsync(() => SecretAnswer?.Invoke(ServerFilesWords.SudoTitle, question)
            ?? Dialogs.AskSecretAsync(host.Owner, ServerFilesWords.SudoTitle, question));
        return typed is null ? null : new SudoPassword(typed);
    }

    private Task<bool> ConfirmSudoersAsync() => Dispatcher.UIThread.InvokeAsync(() =>
        ConfirmAnswer?.Invoke(ServerFilesWords.SudoTitle, ServerFilesWords.SudoersLine, ServerFilesWords.CheckAndSave)
        ?? Dialogs.ConfirmAsync(host.Owner, ServerFilesWords.SudoTitle, ServerFilesWords.SudoersLine, ServerFilesWords.CheckAndSave));
}
