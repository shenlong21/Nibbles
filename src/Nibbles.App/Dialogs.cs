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
        DialogWindow dialog = Make(title);
        Button ok = new() { Content = "OK", IsDefault = true, Classes = { "accent" } };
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
        DialogWindow dialog = Make(title);
        Button ok = new() { Content = action, IsDefault = true, Classes = { "accent" } };
        ok.Click += (_, _) => dialog.Close(true);
        dialog.Content = Layout(dialog, new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap }, ok);
        return dialog.ShowDialog<bool>(owner);
    }

    /// <summary>Puts a message with answers to choose from; null when cancelled.</summary>
    public static Task<string?> ChooseAsync(Window owner, string title, string message, IReadOnlyList<string> choices)
    {
        DialogWindow dialog = Make(title);
        StackPanel buttons = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = Gaps.Normal };
        foreach (string choice in choices)
        {
            Button button = new() { Content = choice, IsDefault = buttons.Children.Count == 0 };
            button.Classes.Set("accent", buttons.Children.Count == 0);
            button.Click += (_, _) => dialog.Close(choice);
            buttons.Children.Add(button);
        }
        Button cancel = new() { Content = "Cancel" };
        cancel.Click += (_, _) => dialog.Close();
        buttons.Children.Add(cancel);
        dialog.Content = new StackPanel
        {
            Margin = Insets.Group,
            Spacing = Gaps.Group,
            Children = { new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap }, buttons },
        };
        return dialog.ShowDialog<string?>(owner);
    }

    /// <summary>Asks for something that is not shown as it is typed; null when cancelled.</summary>
    public static Task<string?> AskSecretAsync(Window owner, string title, string question)
    {
        TextBox box = new() { PasswordChar = '●' };
        DialogWindow dialog = Make(title);
        Button ok = new() { Content = "OK", IsDefault = true, Classes = { "accent" } };
        ok.Click += (_, _) => dialog.Close(box.Text ?? string.Empty);
        StackPanel body = new() { Spacing = Gaps.Normal, Children = { new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap }, box } };
        dialog.Content = Layout(dialog, body, ok);
        dialog.Opened += (_, _) => box.Focus();
        return dialog.ShowDialog<string?>(owner);
    }

    /// <summary>Says something there is only to acknowledge.</summary>
    public static Task TellAsync(Window owner, string title, string message)
    {
        DialogWindow dialog = Make(title);
        Button ok = new() { Content = "OK", IsDefault = true, Classes = { "accent" } };
        ok.Click += (_, _) => dialog.Close();
        dialog.Content = Layout(dialog, new SelectableTextBlock { Text = message, TextWrapping = TextWrapping.Wrap }, ok, cancellable: false);
        return dialog.ShowDialog(owner);
    }

    private static DialogWindow Make(string title) => new(title, PopupFrame.Narrow);

    private static Control Layout(DialogWindow dialog, Control body, Button ok, bool cancellable = true)
    {
        Button cancel = new() { Content = "Cancel" };
        cancel.Click += (_, _) => dialog.Close();
        cancel.IsVisible = cancellable;
        return new StackPanel
        {
            Margin = Insets.Group,
            Spacing = Gaps.Group,
            Children =
            {
                body,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = Gaps.Normal,
                    Children = { ok, cancel },
                },
            },
        };
    }
}
