using System.ComponentModel;
using System.Security.Cryptography;
using Avalonia.Threading;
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

    private readonly ConnectionStore connectionStore = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nibbles", "connections.json"));

    private readonly DispatcherTimer clearClipboard = new() { Interval = TimeSpan.FromSeconds(30) };
    private uint? copied;

    public ConnectionsController(IConnectionsHost host, ConnectionsPanel panel, TerminalsController terminals)
    {
        this.host = host;
        this.panel = panel;
        this.terminals = terminals;
        panel.ConnectRequested += Connect;
        panel.EditRequested += Edit;
        panel.DeleteRequested += Delete;
        terminals.CopyRequested += CopySecret;
        clearClipboard.Tick += (_, _) => ClearCopiedSecret();
    }

    /// <summary>The open folder's saved servers; none where they cannot be read, saying why.</summary>
    public IReadOnlyList<Connection> Saved()
    {
        try
        {
            return connectionStore.For(host.Folder);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            host.Say(failed.Message);
            return [];
        }
    }

    /// <summary>Fills the Connections view with the open folder's servers.</summary>
    public void Show() => panel.Show(Saved());

    /// <summary>Edits a server, or makes a new one where none is given.</summary>
    public async void Edit(Connection? connection)
    {
        string folder = host.Folder;
        if (await new ConnectionDialog(connection).ShowDialog<Connection?>(host.Owner) is { } saved)
        {
            await ChangeConnections(() => connectionStore.Save(folder, saved));
        }
    }

    private async void Delete(Connection connection)
    {
        string folder = host.Folder;
        if (await Dialogs.ConfirmAsync(host.Owner, "Delete Connection", $"Delete {connection.Name} ({connection.Address})?", "Delete"))
        {
            await ChangeConnections(() => connectionStore.Delete(folder, connection.Id));
        }
    }

    private async Task ChangeConnections(Action change)
    {
        try
        {
            change();
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            await Dialogs.TellAsync(host.Owner, "Connections", failed.Message);
        }
        Show();
    }

    /// <summary>Logs in to a server in a new terminal, giving ssh the saved password once and asking for the rest.</summary>
    public async void Connect(Connection connection)
    {
        string? secret = null;
        try
        {
            secret = connection.HasSavedSecret ? Secrets.Reveal(connection.Secret!) : null;
        }
        catch (CryptographicException)
        {
            await Dialogs.TellAsync(host.Owner, "Connections",
                "The saved password cannot be read: it was saved by another Windows user or on another computer. Edit the connection and enter it again.");
            return;
        }
        if (Ssh.Find() is not { } ssh || Environment.ProcessPath is not { } helper)
        {
            await Dialogs.TellAsync(host.Owner, "Connections", OperatingSystem.IsWindows()
                ? "Windows' OpenSSH client (ssh.exe) was not found. It can be added in Windows' optional features."
                : "ssh was not found. Install your system's OpenSSH client (the openssh-client package, or openssh).");
            return;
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
            terminals.OpenConnection(connection, ssh, Ssh.Arguments(connection), askPass.Variables(helper), askPass);
        }
        catch (Exception failed) when (failed is Win32Exception or IOException)
        {
            askPass.Dispose();
            await Dialogs.TellAsync(host.Owner, "Connections", failed.Message);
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
            copied = PrivateClipboard.Set(Secrets.Reveal(connection.Secret!));
            clearClipboard.Stop();
            clearClipboard.Start();
            host.Say("Copied. The clipboard is cleared in 30 seconds.");
        }
        catch (Exception failed) when (failed is CryptographicException or Win32Exception)
        {
            await Dialogs.TellAsync(host.Owner, "Connections", $"Could not copy: {failed.Message}");
        }
    }

    /// <summary>Takes the password off the clipboard if it is still there: a secret does not outlive its window.</summary>
    public void ClearCopiedSecret()
    {
        clearClipboard.Stop();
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
}
