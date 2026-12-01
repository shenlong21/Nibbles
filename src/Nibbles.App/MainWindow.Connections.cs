using System.ComponentModel;
using System.Security.Cryptography;
using Avalonia.Threading;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>The folder's saved servers, and logging in to them.</summary>
internal sealed partial class MainWindow
{
    private readonly ConnectionStore connectionStore = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nibbles", "connections.json"));

    private readonly DispatcherTimer clearClipboard = new() { Interval = TimeSpan.FromSeconds(30) };
    private uint? copied;

    private void StartConnections()
    {
        Servers.ConnectRequested += Connect;
        Servers.EditRequested += EditConnection;
        Servers.DeleteRequested += DeleteConnection;
        Terminals.CopyRequested += CopySecret;
        clearClipboard.Tick += (_, _) => ClearCopiedSecret();
        // A secret does not outlive the window that put it on the clipboard.
        Closed += (_, _) => ClearCopiedSecret();
    }

    private IReadOnlyList<Connection> SavedConnections()
    {
        try
        {
            return connectionStore.For(root.Path);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            PathStatus.Text = failed.Message;
            return [];
        }
    }

    private void ShowConnections() => Servers.Show(SavedConnections());

    private async void EditConnection(Connection? connection)
    {
        string folder = root.Path;
        if (await new ConnectionDialog(connection).ShowDialog<Connection?>(this) is { } saved)
        {
            await ChangeConnections(() => connectionStore.Save(folder, saved));
        }
    }

    private async void DeleteConnection(Connection connection)
    {
        string folder = root.Path;
        if (await Dialogs.ConfirmAsync(this, "Delete Connection", $"Delete {connection.Name} ({connection.Address})?", "Delete"))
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
            await Dialogs.TellAsync(this, "Connections", failed.Message);
        }
        ShowConnections();
    }

    private async void Connect(Connection connection)
    {
        string? secret = null;
        try
        {
            secret = connection.Secret is null ? null : Secrets.Reveal(connection.Secret);
        }
        catch (CryptographicException)
        {
            await Dialogs.TellAsync(this, "Connections",
                "The saved password cannot be read: it was saved by another Windows user or on another computer. Edit the connection and enter it again.");
            return;
        }
        if (Ssh.Find() is not { } ssh || Environment.ProcessPath is not { } helper)
        {
            await Dialogs.TellAsync(this, "Connections", "Windows' OpenSSH client (ssh.exe) was not found. It can be added in Windows' optional features.");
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
                    return await Dialogs.ConfirmAsync(this, $"New server: {connection.Name}", prompt, "Trust and connect") ? "yes" : "no";
                default:
                    return await Dialogs.AskSecretAsync(this, connection.Name, prompt);
            }
        }));

        ShowTerminal(true);
        try
        {
            Terminals.OpenConnection(connection, ssh, Ssh.Arguments(connection), askPass.Variables(helper), askPass);
        }
        catch (Exception failed) when (failed is Win32Exception or IOException)
        {
            askPass.Dispose();
            await Dialogs.TellAsync(this, "Connections", failed.Message);
        }
    }

    private async void CopySecret(Connection connection)
    {
        if (connection.Secret is null)
        {
            return;
        }
        try
        {
            copied = PrivateClipboard.Set(Secrets.Reveal(connection.Secret));
            clearClipboard.Stop();
            clearClipboard.Start();
            PathStatus.Text = "Copied. The clipboard is cleared in 30 seconds.";
        }
        catch (Exception failed) when (failed is CryptographicException or Win32Exception)
        {
            await Dialogs.TellAsync(this, "Connections", $"Could not copy: {failed.Message}");
        }
    }

    private void ClearCopiedSecret()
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
            PathStatus.Text = $"Could not clear the clipboard: {failed.Message}";
        }
    }
}
