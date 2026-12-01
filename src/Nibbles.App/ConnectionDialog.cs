using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>Adds or changes a connection. A saved password is never shown again: an empty box keeps it.</summary>
internal sealed class ConnectionDialog : Window
{
    private readonly TextBox name = new();
    private readonly TextBox host = new() { PlaceholderText = "server.example.com or 10.0.0.5" };
    private readonly NumericUpDown port = new() { Minimum = 1, Maximum = 65535, Increment = 1, FormatString = "0", Value = 22 };
    private readonly TextBox user = new();
    private readonly ComboBox method = new() { ItemsSource = new[] { "Password", "Key file" }, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBox keyFile = new() { IsReadOnly = true, PlaceholderText = "No file chosen" };
    private readonly TextBox secret = new() { PasswordChar = '●' };
    private readonly CheckBox forget = new() { Content = "Remove the saved passphrase" };
    private readonly TextBlock problem = new() { Foreground = Brush.Parse("#FF6B7A"), TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly Connection? before;

    public ConnectionDialog(Connection? connection)
    {
        before = connection;
        Title = connection is null ? "New Connection" : "Edit Connection";
        Width = 440;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        this[!BackgroundProperty] = this.GetResourceObservable("PanelBrush").ToBinding();

        if (connection is not null)
        {
            name.Text = connection.Name;
            host.Text = connection.Host;
            port.Value = connection.Port;
            user.Text = connection.User;
            method.SelectedIndex = connection.UsesKey ? 1 : 0;
            keyFile.Text = connection.KeyFile;
        }

        Button browse = new() { Content = "Browse…" };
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
        DockPanel keyRow = new();
        DockPanel.SetDock(browse, Dock.Right);
        browse.Margin = new Thickness(6, 0, 0, 0);
        keyRow.Children.Add(browse);
        keyRow.Children.Add(keyFile);

        StackPanel key = Field("Key file", keyRow);
        StackPanel password = Field("Password", secret);
        TextBlock label = (TextBlock)password.Children[0];
        void Fit()
        {
            bool byKey = method.SelectedIndex == 1;
            key.IsVisible = byKey;
            label.Text = byKey ? "Passphrase (if the key has one)" : "Password";
            // The saved secret belongs to the way it was saved for.
            bool kept = before?.Secret is not null && before.UsesKey == byKey;
            secret.PlaceholderText = kept ? "Saved. Leave empty to keep it." : string.Empty;
            forget.IsVisible = byKey && kept;
        }
        method.SelectionChanged += (_, _) => Fit();
        Fit();

        Button save = new() { Content = "Save", IsDefault = true };
        save.Click += (_, _) => Accept();
        Button cancel = new() { Content = "Cancel" };
        cancel.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(18),
            Spacing = 10,
            Children =
            {
                Field("Name", name), Field("Host", host), Field("Port", port), Field("Username", user),
                Field("Log in with", method), key, password, forget, problem,
                new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { save, cancel } },
            },
        };
        Opened += (_, _) => name.Focus();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        };
    }

    private static StackPanel Field(string title, Control control) => new()
    {
        Spacing = 3,
        Children = { new TextBlock { Text = title, FontSize = 12 }, control },
    };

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
            ?? (!byKey && typed.Length == 0 && (before?.Secret is null || before.UsesKey) ? "Enter the password." : null);
        if (wrong is not null)
        {
            problem.Text = wrong;
            problem.IsVisible = true;
            return;
        }
        string? kept = before is not null && before.UsesKey == byKey && forget.IsChecked != true ? before.Secret : null;
        try
        {
            Close(connection with { Secret = typed.Length > 0 ? Secrets.Protect(typed) : kept });
        }
        catch (System.Security.Cryptography.CryptographicException failed)
        {
            problem.Text = $"Windows could not encrypt the password: {failed.Message}";
            problem.IsVisible = true;
        }
    }
}
