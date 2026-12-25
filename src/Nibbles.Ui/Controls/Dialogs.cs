using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.Files;

namespace Nibbles.Ui;

public static class Dialogs
{
    /// <summary>Shows a dialog over a window and gives what it closed with. The one way a dialog is shown (a rule test holds
    /// it): work that ends after its window has closed has nobody left to tell or ask, so there it shows nothing and answers
    /// as a dialog that was cancelled, where Avalonia throws.</summary>
    public static Task<T?> ShowAsync<T>(Window dialog, Window owner) =>
        owner.IsVisible ? dialog.ShowDialog<T?>(owner) : Task.FromResult<T?>(default);

    /// <summary>Asks for a line of text; null when cancelled. <paramref name="check"/> reads the text as it is typed and
    /// answers why it will not do (shown under the box, Enter doing nothing meanwhile) or null when it will.
    /// <paramref name="wholeSelected"/> selects all of it at first, not a name without its extension.</summary>
    public static Task<string?> AskAsync(Window owner, string title, string value, Func<string, string?>? check = null, bool wholeSelected = false)
    {
        TextBox box = new() { Text = value };
        TextBlock note = FormRows.Note();
        note.IsVisible = false;
        DialogWindow dialog = Make(title);
        void Show()
        {
            string? why = check?.Invoke(box.Text?.Trim() ?? string.Empty);
            note.Text = why;
            note.IsVisible = why is not null;
        }
        Button ok = Buttons.Default(run: () =>
        {
            Show();
            if (!note.IsVisible)
            {
                dialog.Close(box.Text?.Trim());
            }
        });
        if (check is not null)
        {
            box.TextChanged += (_, _) => Show();
        }
        dialog.Content = Layout(dialog, new StackPanel { Spacing = Gaps.Normal, Children = { box, note } }, ok);
        dialog.Opened += (_, _) =>
        {
            box.Focus();
            // A name is selected without its extension.
            int dot = value.LastIndexOf('.');
            int end = !wholeSelected && dot > 0 ? dot : value.Length;
            box.SelectionStart = 0;
            box.SelectionEnd = end;
        };
        return ShowAsync<string?>(dialog, owner);
    }

    /// <summary>Asks where to keep a file, typed: the box starts at <paramref name="start"/> (the folder), what is typed is read by
    /// <paramref name="place"/>, whose note is shown under it as it changes, and Enter keeps the file there. A file that is there
    /// already is replaced only on a second Enter. Null when cancelled.</summary>
    public static Task<string?> SavePathAsync(Window owner, string title, string start, Func<string, SavePlace> place, Func<string, PathChoices> choices)
    {
        TextBox box = new() { Text = start };
        TextBlock note = new() { Classes = { StyleClasses.Muted }, TextWrapping = TextWrapping.Wrap };
        ListBox list = new() { Classes = { StyleClasses.Rows }, MaxHeight = Sizes.ListMost, IsVisible = false, Background = Brushes.Transparent };
        DialogWindow dialog = new(title, PopupFrame.Wide);
        string? replacing = null;
        PathChoices offered = choices(start);
        void Fill(string text)
        {
            box.Text = text;
            box.CaretIndex = text.Length;
        }
        void Take()
        {
            if (list.SelectedIndex >= 0 && list.SelectedIndex < offered.Choices.Count)
            {
                Fill(offered.With(offered.Choices[list.SelectedIndex]));
            }
        }
        void Show()
        {
            note.Text = place(box.Text ?? string.Empty).Note;
            replacing = null;
            offered = choices(box.Text ?? string.Empty);
            list.ItemsSource = offered.Choices.Select(choice => new TextBlock { Text = choice.IsFolder ? choice.Name + Path.DirectorySeparatorChar : choice.Name }).ToList();
            list.IsVisible = offered.Choices.Count > 0;
        }
        Button ok = Buttons.Default("Save", () =>
        {
            SavePlace where = place(box.Text ?? string.Empty);
            if (where.Path is not { } path)
            {
                note.Text = where.Note;
            }
            else if (where.Replaces && !Paths.Same(replacing, path))
            {
                replacing = path;
                note.Text = $"{Path.GetFileName(path)} is there already. Save again to replace it.";
            }
            else
            {
                dialog.Close(path);
            }
        });
        box.TextChanged += (_, _) => Show();
        // Up and Down choose from the list, Tab takes the choice (or goes as far as the names agree), and Enter takes a chosen
        // one before it saves.
        box.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.KeyModifiers != KeyModifiers.None)
            {
                return;
            }
            if (ListKeys.Move(list, e))
            {
                e.Handled = true;
            }
            else if (e.Key == Key.Tab)
            {
                if (list.SelectedIndex >= 0)
                {
                    Take();
                }
                else
                {
                    Fill(offered.Completed());
                }
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && list.SelectedIndex >= 0)
            {
                Take();
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
        ListKeys.Act(list, new ListActs { Click = () => { Take(); box.Focus(); }, Open = () => { Take(); box.Focus(); } });
        Show();
        StackPanel body = new() { Spacing = Gaps.Normal, Children = { box, note, list } };
        dialog.Content = Layout(dialog, body, ok);
        dialog.Opened += (_, _) =>
        {
            box.Focus();
            box.CaretIndex = box.Text?.Length ?? 0;
        };
        return ShowAsync<string?>(dialog, owner);
    }

    /// <summary>The box a question is given so that it need not be asked again.</summary>
    public static CheckBox NeverAgain(string? words = null) => new() { Content = words ?? "Don't ask again" };

    /// <summary>The box of a question asked once for each of several things (a clash, a file at a time): ticked, the answer
    /// is taken for the rest. Unticked at first.</summary>
    public static CheckBox ForTheRest() => new() { Content = "Do this for the rest" };

    /// <summary>Asks whether to go on. <paramref name="affected"/> names what it would act on, listed under the question;
    /// <paramref name="never"/> is a box to tick so as not to be asked again, which the caller reads and keeps.</summary>
    public static Task<bool> ConfirmAsync(Window owner, string title, string message, string action,
        IReadOnlyList<string>? affected = null, CheckBox? never = null)
    {
        DialogWindow dialog = Make(title);
        Button ok = Buttons.Default(action, () => dialog.Close(true));
        StackPanel body = new() { Spacing = Gaps.Normal, Children = { new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap } } };
        if (affected is { Count: > 0 })
        {
            body.Children.Add(new ScrollViewer
            {
                MaxHeight = Sizes.ListMost,
                Content = new TextBlock { Text = string.Join(Environment.NewLine, affected), Classes = { StyleClasses.Muted } },
            });
        }
        if (never is not null)
        {
            body.Children.Add(never);
        }
        dialog.Content = Layout(dialog, body, ok);
        return ShowAsync<bool>(dialog, owner);
    }

    /// <summary>Puts a message with answers to choose from; null when cancelled.</summary>
    public static Task<string?> ChooseAsync(Window owner, string title, string message, IReadOnlyList<string> choices, CheckBox? never = null)
    {
        DialogWindow dialog = Make(title);
        List<Button> buttons = [];
        foreach (string choice in choices)
        {
            void Answer() => dialog.Close(choice);
            buttons.Add(buttons.Count == 0 ? Buttons.Default(choice, Answer) : Buttons.Of(choice, Answer));
        }
        buttons.Add(Buttons.Of("Cancel", dialog.Close));
        StackPanel body = new() { Spacing = Gaps.Normal, Children = { new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap } } };
        if (never is not null)
        {
            body.Children.Add(never);
        }
        dialog.Content = WithFooter(body, [.. buttons]);
        return ShowAsync<string?>(dialog, owner);
    }

    /// <summary>Asks for something that is not shown as it is typed; null when cancelled.</summary>
    public static Task<string?> AskSecretAsync(Window owner, string title, string question)
    {
        TextBox box = new() { PasswordChar = '●' };
        DialogWindow dialog = Make(title);
        Button ok = Buttons.Default(run: () => dialog.Close(box.Text ?? string.Empty));
        StackPanel body = new() { Spacing = Gaps.Normal, Children = { new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap }, box } };
        dialog.Content = Layout(dialog, body, ok);
        dialog.Opened += (_, _) => box.Focus();
        return ShowAsync<string?>(dialog, owner);
    }

    /// <summary>Says something there is only to acknowledge.</summary>
    public static Task TellAsync(Window owner, string title, string message)
    {
        DialogWindow dialog = Make(title);
        Button ok = Buttons.Default(run: dialog.Close);
        dialog.Content = Layout(dialog, new SelectableTextBlock { Text = message, TextWrapping = TextWrapping.Wrap }, ok, cancellable: false);
        return ShowAsync<object?>(dialog, owner);
    }

    private static DialogWindow Make(string title) => new(title, PopupFrame.Narrow);

    private static Control Layout(DialogWindow dialog, Control body, Button ok, bool cancellable = true)
    {
        Button cancel = Buttons.Of("Cancel", dialog.Close);
        return cancellable ? WithFooter(body, ok, cancel) : WithFooter(body, ok);
    }

    /// <summary>A dialog's whole content: its page, in from the window's edges as far as the buttons stand, and under it the
    /// bar across the window the buttons stand in, at its right, each at least as wide as the buttons' least.</summary>
    public static Control WithFooter(Control page, params Button[] buttons)
    {
        page.Margin = Insets.Group;
        return WithFooter(page, null, buttons);
    }

    /// <summary>A dialog that fills its window with its page (which stands in from the edges itself): under it the bar of
    /// buttons, with <paramref name="start"/> (a line such as the version) at its left.</summary>
    public static Control WithFooter(Control page, Control? start, params Button[] buttons)
    {
        StackPanel row = new() { Classes = { StyleClasses.Footer }, Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = Gaps.Normal };
        row.Children.AddRange(buttons);
        Border bar = new() { Classes = { StyleClasses.FooterBar } };
        if (start is null)
        {
            bar.Child = row;
        }
        else
        {
            start.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(row, Dock.Right);
            bar.Child = new DockPanel { Children = { row, start } };
        }
        DockPanel.SetDock(bar, Dock.Bottom);
        return new DockPanel { Children = { bar, page } };
    }
}
