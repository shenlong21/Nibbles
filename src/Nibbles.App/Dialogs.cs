using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.App;

internal static class Dialogs
{
    /// <summary>Asks for a line of text; null when cancelled.</summary>
    public static Task<string?> AskAsync(Window owner, string title, string value)
    {
        TextBox box = new() { Text = value };
        Window dialog = Make(title);
        Button ok = new() { Content = "OK", IsDefault = true };
        ok.Click += (_, _) => dialog.Close(box.Text?.Trim());
        dialog.Content = Layout(dialog, box, ok);
        dialog.Opened += (_, _) =>
        {
            box.Focus();
            // The name is selected without its extension.
            box.SelectionStart = 0;
            int dot = value.LastIndexOf('.');
            box.SelectionEnd = dot > 0 ? dot : value.Length;
        };
        return dialog.ShowDialog<string?>(owner);
    }

    public static Task<bool> ConfirmAsync(Window owner, string title, string message, string action)
    {
        Window dialog = Make(title);
        Button ok = new() { Content = action, IsDefault = true };
        ok.Click += (_, _) => dialog.Close(true);
        dialog.Content = Layout(dialog, new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap }, ok);
        return dialog.ShowDialog<bool>(owner);
    }

    /// <summary>Asks for something that is not shown as it is typed; null when cancelled.</summary>
    public static Task<string?> AskSecretAsync(Window owner, string title, string question)
    {
        TextBox box = new() { PasswordChar = '●' };
        Window dialog = Make(title);
        Button ok = new() { Content = "OK", IsDefault = true };
        ok.Click += (_, _) => dialog.Close(box.Text ?? string.Empty);
        StackPanel body = new() { Spacing = 8, Children = { new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap }, box } };
        dialog.Content = Layout(dialog, body, ok);
        dialog.Opened += (_, _) => box.Focus();
        return dialog.ShowDialog<string?>(owner);
    }

    /// <summary>Says something there is only to acknowledge.</summary>
    public static Task TellAsync(Window owner, string title, string message)
    {
        Window dialog = Make(title);
        Button ok = new() { Content = "OK", IsDefault = true };
        ok.Click += (_, _) => dialog.Close();
        dialog.Content = Layout(dialog, new SelectableTextBlock { Text = message, TextWrapping = TextWrapping.Wrap }, ok, cancellable: false);
        return dialog.ShowDialog(owner);
    }

    private static Window Make(string title)
    {
        Window dialog = new()
        {
            Title = title,
            Width = 380,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                dialog.Close();
            }
        };
        return dialog;
    }

    private static Control Layout(Window dialog, Control body, Button ok, bool cancellable = true)
    {
        Button cancel = new() { Content = "Cancel" };
        cancel.Click += (_, _) => dialog.Close();
        cancel.IsVisible = cancellable;
        return new StackPanel
        {
            Margin = new Thickness(16),
            Spacing = 14,
            Children =
            {
                body,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { ok, cancel },
                },
            },
        };
    }
}
