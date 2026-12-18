using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Nibbles.Core.Remote;

namespace Nibbles.App.Connections;

/// <summary>What the connection dialog gives back: the connection, with the secret it keeps (null where the user dropped it
/// or changed how it logs in), and a secret typed to save in its place.</summary>
internal sealed record ConnectionEdit(Connection Connection, string? NewSecret);

/// <summary>Adds or changes a connection. A saved password is never shown again: an empty box keeps it.</summary>
internal sealed class ConnectionDialog : DialogWindow
{
    private readonly TextBox name = new();
    private readonly TextBox host = new() { PlaceholderText = "server.example.com or 10.0.0.5" };
    private readonly NumericUpDown port = new() { Minimum = 1, Maximum = 65535, Increment = 1, FormatString = "0", Value = 22 };
    private readonly TextBox user = new();
    private readonly ComboBox method = new() { ItemsSource = new[] { "Password", "Key file" }, SelectedIndex = 0 };
    private readonly TextBox keyFile = new() { IsReadOnly = true, PlaceholderText = "No file chosen" };
    private readonly TextBox secret = new() { PasswordChar = '●' };
    private readonly CheckBox forget = new() { Content = "Remove the saved passphrase" };
    private readonly CheckBox ask = new() { Content = AskWords, IsChecked = true };
    private readonly TextBlock problem = new() { TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock kept = FormRows.Note();
    /// <summary>The words of the box that asks before a script runs on the server.</summary>
    internal const string AskWords = "Ask before running a script on this server";

    private readonly Connection? before;

    /// <param name="connection">The one to change, or null for a new one.</param>
    /// <param name="place">Where a typed password would be kept, said under its box.</param>
    public ConnectionDialog(Connection? connection, SecretPlace place) : base(connection is null ? "New Connection" : "Edit Connection", PopupFrame.Medium)
    {
        before = connection;
        problem[!TextBlock.ForegroundProperty] = problem.GetResourceObservable(BrushKeys.DiagnosticError).ToBinding();
        if (connection is not null)
        {
            name.Text = connection.Name;
            host.Text = connection.Host;
            port.Value = connection.Port;
            user.Text = connection.User;
            method.SelectedIndex = connection.UsesKey ? 1 : 0;
            keyFile.Text = connection.KeyFile;
            ask.IsChecked = !connection.RunsUnasked;
        }

        Button browse = Buttons.Of("Browse…");
        browse.Click += async (_, _) =>
        {
            string ssh = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh");
            var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choose a private key",
                SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(ssh),
            });
            if (picked is [var file] && file.TryGetLocalPath() is { } path)
            {
                keyFile.Text = path;
            }
        };
        Grid key = FormRows.Row("Key file", FormRows.Browse(keyFile, browse));
        kept.Text = place switch
        {
            SecretPlace.Keyring => "Kept in your system's keyring.",
            SecretPlace.File => "No keyring is running: it would be kept unencrypted, in a file only you can read. Nibbles asks before it does.",
            _ => string.Empty,
        };
        kept.IsVisible = kept.Text.Length > 0;
        Grid password = FormRows.Row("Password", secret, out TextBlock label, kept);
        Grid removal = FormRows.Row(null, forget);
        void Fit()
        {
            bool byKey = method.SelectedIndex == 1;
            key.IsVisible = byKey;
            label.Text = byKey ? "Passphrase" : "Password";
            // The saved secret belongs to the way it was saved for.
            bool saved = before?.HasSavedSecret == true && before.UsesKey == byKey;
            secret.PlaceholderText = saved ? "Saved. Leave empty to keep it." : byKey ? "If the key has one" : string.Empty;
            removal.IsVisible = byKey && saved;
        }
        method.SelectionChanged += (_, _) => Fit();
        Fit();

        Content = Dialogs.WithFooter(
            FormRows.Page(
                FormRows.Row("Name", name),
                FormRows.Row("Host", host),
                FormRows.Row("Port", port),
                FormRows.Row("Username", user),
                FormRows.Row("Log in with", method),
                key, password, removal, FormRows.Row(null, ask), problem),
            Buttons.Default("Save", Accept),
            Buttons.Of("Cancel", Close));
        Opened += (_, _) => name.Focus();
    }

    private void Accept()
    {
        bool byKey = method.SelectedIndex == 1;
        string typed = secret.Text ?? string.Empty;
        Connection connection = new(
            before?.Id ?? Guid.NewGuid(),
            name.Text?.Trim() ?? string.Empty,
            host.Text?.Trim() ?? string.Empty,
            (int)(port.Value ?? 22),
            user.Text?.Trim() ?? string.Empty,
            byKey ? keyFile.Text ?? string.Empty : null);
        string? wrong = connection.Problem()
            ?? (!byKey && typed.Length == 0 && (before?.HasSavedSecret != true || before.UsesKey) ? "Enter the password." : null);
        if (wrong is not null)
        {
            problem.Text = wrong;
            problem.IsVisible = true;
            return;
        }
        // The saved secret belongs to the way it was saved for, and goes when another is typed or it is removed.
        string? keep = before is { HasSavedSecret: true } && before.UsesKey == byKey && forget.IsChecked != true && typed.Length == 0
            ? before.Secret
            : null;
        Close(new ConnectionEdit(connection with { Secret = keep, RunsUnasked = ask.IsChecked != true }, typed.Length > 0 ? typed : null));
    }
}
