using System.ComponentModel;
using System.Security.Cryptography;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using Nibbles.App.ServerFiles;
using Nibbles.App.Shell;
using Nibbles.App.Terminals;
using Nibbles.Core.Remote;

namespace Nibbles.App.Connections;

/// <summary>The folder's saved servers: the Connections view, saving and deleting them, logging in to one in a terminal,
/// and its password put on the clipboard for a while.</summary>
internal sealed class ConnectionsController
{
    private readonly IConnectionsHost host;
    private readonly ConnectionsPanel panel;
    private readonly TerminalsController terminals;

    private readonly ConnectionStore connectionStore;

    private readonly DispatcherTimer clearClipboard = new() { Interval = TimeSpan.FromSeconds(30) };
    /// <summary>Windows: the clipboard's sequence number once the secret was put on it.</summary>
    private uint? copied;

    /// <summary>Elsewhere: the secret put on the clipboard, by which it is known to be still there.</summary>
    private string? copiedText;

    public ConnectionsController(IConnectionsHost host, ConnectionsPanel panel, TerminalsController terminals, ServerFilesController servers,
        ConnectionStore store)
    {
        this.host = host;
        this.panel = panel;
        this.terminals = terminals;
        connectionStore = store;
        FindSsh = () => Ssh.Find(host.Folder);
        // Whoever changes it: no Connections view edits from an old list.
        store.Changed += Show;
        panel.ConnectRequested += Connect;
        panel.ExploreRequested += servers.Explore;
        panel.EditRequested += Edit;
        panel.DeleteRequested += Delete;
        terminals.CopyRequested += CopySecret;
        clearClipboard.Tick += (_, _) => ClearCopiedSecret();
        if (host.ConnectionsFixed is { } why)
        {
            panel.Fix(why);
        }
    }

    /// <summary>Where the connections cannot be changed, says why and answers true: every way of adding, changing or deleting
    /// one asks this.</summary>
    private bool Refused(string what)
    {
        if (host.ConnectionsFixed is not { } why)
        {
            return false;
        }
        host.Say(ShellWords.CannotRun(what, why));
        return true;
    }

    /// <summary>The open folder's saved servers; none where they cannot be read, saying why.</summary>
    public IReadOnlyList<Connection> Saved() => In(host.Folder);

    private IReadOnlyList<Connection> In(string? folder)
    {
        try
        {
            return connectionStore.For(folder);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            host.Say(failed.Message);
            return [];
        }
    }

    /// <summary>Fills the Connections view with the open folder's servers.</summary>
    public void Show() => panel.Show(Saved());

    /// <summary>The window has closed: the store outlives it.</summary>
    public void LetGo() => connectionStore.Changed -= Show;

    /// <summary>Edits a server, or makes a new one where none is given.</summary>
    public async void Edit(Connection? connection)
    {
        if (Refused(connection is null ? "New Connection" : "Edit Connection"))
        {
            return;
        }
        string? folder = host.Folder;
        SecretPlace place = await Secrets.PlaceAsync();
        if (await Dialogs.ShowAsync<ConnectionEdit>(new ConnectionDialog(connection, place), host.Owner) is not { } edit)
        {
            return;
        }
        Connection saved = edit.Connection;
        if (edit.NewSecret is { } typed && await MaySaveAsync(place))
        {
            try
            {
                saved = saved with { Secret = await Secrets.SaveAsync(saved, typed, place) };
            }
            catch (CryptographicException failed)
            {
                await Dialogs.TellAsync(host.Owner, "Connections", $"The password was not saved: {failed.Message} ssh will ask for it.");
            }
        }
        await ChangeConnections(() => connectionStore.Save(folder, saved));
        // What was kept before and is not now: another typed in another place, or one removed.
        if (connection?.Secret is { } before && before != saved.Secret
            && !(Secrets.PlaceOf(before) == SecretPlace.Keyring && saved.Secret is { } now && Secrets.PlaceOf(now) == SecretPlace.Keyring))
        {
            await ForgetAsync(connection.Id, before);
        }
    }

    /// <summary>Whether a secret may be saved there: unencrypted only once the user has agreed to it, which is asked once.</summary>
    private async Task<bool> MaySaveAsync(SecretPlace place)
    {
        if (place != SecretPlace.File || host.PlainSecretsAllowed)
        {
            return true;
        }
        bool agreed = await Dialogs.ConfirmAsync(host.Owner, "Save Passwords Unencrypted?",
            $"No keyring is running (GNOME Keyring, KWallet or KeePassXC), so a password can only be kept unencrypted, in {Secrets.File.Path}, which only you can read. Anyone who can read your files, or your backups, can read it. Without it, ssh asks for the password each time.",
            "Save unencrypted");
        host.PlainSecretsAllowed = agreed;
        return agreed;
    }

    private async void Delete(Connection connection)
    {
        if (Refused("Delete Connection"))
        {
            return;
        }
        string? folder = host.Folder;
        if (await Dialogs.ConfirmAsync(host.Owner, "Delete Connection", $"Delete {connection.Name} ({connection.Address})?", "Delete"))
        {
            await ChangeConnections(() => connectionStore.Delete(folder, connection.Id));
            if (connection.Secret is { } saved)
            {
                await ForgetAsync(connection.Id, saved);
            }
        }
    }

    private async Task ForgetAsync(Guid id, string saved)
    {
        try
        {
            await Secrets.ForgetAsync(id, saved);
        }
        catch (CryptographicException failed)
        {
            host.Say($"The old password could not be removed: {failed.Message}");
        }
    }

    private async Task ChangeConnections(Action change)
    {
        try
        {
            // The store says what it wrote, and every view is filled again.
            change();
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            await Dialogs.TellAsync(host.Owner, "Connections", failed.Message);
            Show();
        }
    }

    /// <summary>Logs in to a server in a new terminal, giving ssh the saved password once and asking for the rest.</summary>
    public async void Connect(Connection connection) =>
        await LoginAsync(connection, (ssh, arguments, variables, askPass) =>
        {
            terminals.OpenConnection(connection, ssh, arguments, variables, askPass);
            return Task.FromResult(true);
        });

    /// <summary>The saved connection of an id as it stands now, or null where it was deleted. A page opened before the window
    /// had a folder holds one of the list no folder has, so that one is looked in too.</summary>
    public Connection? Current(Guid id) => Saved().Concat(In(null)).FirstOrDefault(saved => saved.Id == id);

    /// <summary>Remembers that scripts run on a server without asking first, with the connection (across restarts).</summary>
    public Task KeepRunsUnasked(Connection connection)
    {
        if (Refused("Do not ask again"))
        {
            return Task.CompletedTask;
        }
        // Into whichever list holds it, which need not be the folder's; one no list holds any more goes into the folder's.
        string? folder = host.Folder;
        return Current(connection.Id) is { } held
            ? ChangeConnections(() => connectionStore.Update(held with { RunsUnasked = true }))
            : ChangeConnections(() => connectionStore.Save(folder, connection with { RunsUnasked = true }));
    }

    /// <summary>A test's hook: where ssh is found.</summary>
    internal Func<string?> FindSsh { get; set; }

    /// <summary>Types a line into the server's terminal of the Server Explorer: a running one is brought forward and given it;
    /// else a login opens one (in an ended one's place), and the line is typed once it is ready. True where it was typed;
    /// a Connections terminal of the same server is never used.</summary>
    public async Task<bool> ToServerTerminal(Connection connection, string line)
    {
        if (terminals.ServerTerminal(connection.Id) is { } found && terminals.Alive(found))
        {
            terminals.Bring(found);
            terminals.Type(found, line);
            return true;
        }
        TerminalHandle? ended = terminals.ServerTerminal(connection.Id);
        bool typed = false;
        bool logged = await LoginAsync(connection, async (ssh, arguments, variables, askPass) =>
        {
            typed = await terminals.OpenServer(connection, ssh, arguments, variables, askPass, line, ended);
            return true;
        });
        if (logged && !typed)
        {
            host.Say(ConnectionsWords.LoginEnded(connection.Name));
        }
        return typed;
    }

    /// <summary>Reveals the saved password, finds ssh and makes what answers its questions, then lets
    /// <paramref name="start"/> open the terminal; false where it could not be begun (said in a dialog).</summary>
    private async Task<bool> LoginAsync(Connection connection,
        Func<string, IReadOnlyList<string>, Dictionary<string, string>, IDisposable, Task<bool>> start)
    {
        string? secret = null;
        try
        {
            secret = connection.HasSavedSecret ? await Secrets.RevealAsync(connection) : null;
        }
        catch (CryptographicException failed)
        {
            await Dialogs.TellAsync(host.Owner, "Connections", $"{failed.Message} Edit the connection and enter it again.");
            return false;
        }
        if (FindSsh() is not { } ssh || Environment.ProcessPath is not { } helper)
        {
            await Dialogs.TellAsync(host.Owner, "Connections", OperatingSystem.IsWindows()
                ? "Windows' OpenSSH client (ssh.exe) was not found. It can be added in Windows' optional features."
                : "ssh was not found. Install your system's OpenSSH client (the openssh-client package, or openssh).");
            return false;
        }

        bool given = false;
        AskPass askPass = new(async prompt => await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            switch (Ssh.Classify(connection, prompt))
            {
                // Given once: a refused password sent again and again would lock the account.
                case PromptKind.SavedSecret when secret is not null && !given:
                    given = true;
                    return secret;
                case PromptKind.TrustHost:
                    return await Dialogs.ConfirmAsync(host.Owner, $"New server: {connection.Name}", prompt, "Trust and connect") ? "yes" : "no";
                default:
                    return await Dialogs.AskSecretAsync(host.Owner, connection.Name, prompt);
            }
        }));

        try
        {
            return await start(ssh, Ssh.Arguments(connection), askPass.Variables(helper), askPass);
        }
        catch (Exception failed) when (failed is Win32Exception or IOException)
        {
            askPass.Dispose();
            await Dialogs.TellAsync(host.Owner, "Connections", failed.Message);
            return false;
        }
    }

    /// <summary>Puts a server's saved password on the clipboard, cleared again in 30 seconds.</summary>
    public async void CopySecret(Connection connection)
    {
        if (!connection.HasSavedSecret)
        {
            return;
        }
        try
        {
            string secret = await Secrets.RevealAsync(connection);
            if (OperatingSystem.IsWindows())
            {
                Hold(secret);
            }
            else if (host.Owner.Clipboard is { } clipboard)
            {
                await clipboard.SetTextAsync(secret);
                copiedText = secret;
                SecretOnClipboard = secret;
            }
            else
            {
                return;
            }
            clearClipboard.Stop();
            clearClipboard.Start();
            host.Say("Copied. The clipboard is cleared in 30 seconds.");
        }
        catch (Exception failed) when (failed is CryptographicException or Win32Exception)
        {
            await Dialogs.TellAsync(host.Owner, "Connections", $"Could not copy: {failed.Message}");
        }
    }

    /// <summary>Puts the secret on Windows' clipboard, kept out of its history and its cloud, and notes it so Paste from
    /// History never takes it in.</summary>
    internal void Hold(string secret)
    {
        copied = PutPrivately(secret);
        SecretOnClipboard = secret;
    }

    /// <summary>How a secret goes on Windows' clipboard; a test puts another here so the owner's clipboard is not touched.</summary>
    internal Func<string, uint?> PutPrivately { get; set; } = secret => PrivateClipboard.Set(secret);

    /// <summary>The password put on the clipboard and not yet cleared; never remembered by Paste from History.</summary>
    public string? SecretOnClipboard { get; private set; }

    /// <summary>Takes the password off the clipboard if it is still there: a secret does not outlive its window.</summary>
    public void ClearCopiedSecret()
    {
        clearClipboard.Stop();
        SecretOnClipboard = null;
        if (copiedText is { } text)
        {
            copiedText = null;
            _ = ClearIfAsync(text);
        }
        if (copied is not { } sequence)
        {
            return;
        }
        copied = null;
        try
        {
            PrivateClipboard.ClearIf(sequence);
        }
        catch (Win32Exception failed)
        {
            host.Say($"Could not clear the clipboard: {failed.Message}");
        }
    }

    private async Task ClearIfAsync(string text)
    {
        if (host.Owner.Clipboard is { } clipboard && await clipboard.TryGetTextAsync() == text)
        {
            await clipboard.ClearAsync();
        }
    }
}
