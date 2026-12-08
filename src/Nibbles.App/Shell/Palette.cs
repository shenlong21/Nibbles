using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Nibbles.Core.Files;

namespace Nibbles.App.Shell;

/// <summary>Something to pick: what it is called, a note beside it (a folder or a key), and what picking it does.</summary>
internal sealed record Choice(string Name, string Note, Action Pick)
{
    /// <summary>Whether a line sets it apart from what is above, while nothing is typed.</summary>
    public bool Apart { get; init; }

    /// <summary>Whether it is found only by typing, so that a long list does not bury the rest.</summary>
    public bool Hidden { get; init; }
}

/// <summary>The box that Go to File, the command palette and the title bar's drop-downs are: a field that narrows a list, a
/// popup on the window's layer (<see cref="PopupLayer"/>), at its top or under the button it drops from.</summary>
internal sealed class Palette : Border
{
    private const int Most = 100;

    private readonly TextBox typed = SearchBox.InPopup("Command palette", string.Empty);
    private readonly ListBox list = new() { MaxHeight = Sizes.ListMost, Background = Brushes.Transparent, Classes = { StyleClasses.Rows } };
    private readonly PopupLayer layer;
    private IReadOnlyList<Choice> choices = [];
    private bool matchNote;
    private bool picked;
    private string filtered = string.Empty;

    protected override Type StyleKeyOverride => typeof(Border);

    public Palette(PopupLayer layer)
    {
        this.layer = layer;
        Width = PopupFrame.Wide;
        Padding = Insets.Small;
        Classes.Add(StyleClasses.Popup);
        Child = new StackPanel { Spacing = Gaps.Tight, Children = { typed, list } };

        list.ItemTemplate = new FuncDataTemplate<Choice>((choice, _) =>
        {
            DockPanel row = new();
            if (choice is null)
            {
                return row;
            }
            // The note gives way to the name: cut short where it is longer than a row's detail may be.
            TextBlock note = ListRow.DetailText();
            note.Text = choice.Note;
            note.MaxWidth = Sizes.RowDetail;
            row.Children.Add(note);
            row.Children.Add(new TextBlock { Text = choice.Name, TextTrimming = TextTrimming.CharacterEllipsis });
            return choice.Apart && string.IsNullOrWhiteSpace(typed.Text)
                ? new StackPanel { Children = { new Separator(), row } }
                : row;
        });

        // The field says its text changed a moment after it did, also after Open cleared it: filtering again then would
        // undo the choice made since.
        typed.TextChanged += (_, _) =>
        {
            if ((typed.Text ?? string.Empty) != filtered)
            {
                Filter();
            }
        };
        typed.AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        ListKeys.Search(typed, list, PickChosen);
        ListKeys.Act(list, new ListActs { Enter = PickChosen, Click = PickChosen });
        layer.Closed += popup =>
        {
            if (popup == this)
            {
                Switching = false;
                Closed?.Invoke(picked);
            }
        };
    }

    /// <summary>Raised as the box goes away, picked or not.</summary>
    public event Action<bool>? Closed;

    public void Open(string placeholder, IReadOnlyList<Choice> from, bool searchNote, Control? under = null)
    {
        Width = under is null ? PopupFrame.Wide : PopupFrame.Narrow;
        choices = from;
        matchNote = searchNote;
        typed.PlaceholderText = placeholder;
        typed.Text = string.Empty;
        Switching = false;
        Filter();
        picked = false;
        layer.Show(this, under);
        Avalonia.Threading.Dispatcher.UIThread.Post(() => typed.Focus());
    }

    /// <summary>Gives the list more to choose from, once it has been read.</summary>
    public void Offer(IReadOnlyList<Choice> from)
    {
        choices = from;
        Filter();
    }

    /// <summary>Whether the list is the tab switcher: Ctrl is held, Tab moves on, and letting Ctrl go picks.</summary>
    public bool Switching { get; private set; }

    /// <summary>Opens the list of tabs with the one before chosen.</summary>
    public void Switch(IReadOnlyList<Choice> tabs, int by)
    {
        Open("Switch to a tab", tabs, searchNote: false);
        Switching = true;
        Step(by);
    }

    /// <summary>Moves the choice on, round from the end to the start.</summary>
    public void Step(int by)
    {
        if (list.ItemCount > 0)
        {
            list.SelectedIndex = (list.SelectedIndex + by + list.ItemCount) % list.ItemCount;
            list.ScrollIntoView(list.SelectedIndex);
        }
    }

    public void PickChosen()
    {
        if (list.SelectedItem is Choice choice)
        {
            Pick(choice);
        }
    }

    public void Close()
    {
        if (layer.Open == this)
        {
            layer.Close();
        }
    }

    private void Filter()
    {
        filtered = typed.Text ?? string.Empty;
        string text = typed.Text?.Trim() ?? string.Empty;
        List<Choice> shown = text.Length == 0
            ? [.. choices.Where(choice => !choice.Hidden).Take(Most)]
            : [.. choices
                .Select(choice => (choice, score: Search.Score(matchNote ? $"{choice.Note}/{choice.Name}" : choice.Name, text)))
                .Where(pair => pair.score is not null)
                .OrderByDescending(pair => pair.score)
                .Take(Most)
                .Select(pair => pair.choice)];
        list.ItemsSource = shown;
        list.SelectedIndex = shown.Count > 0 ? 0 : -1;
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                e.Handled = true;
                Close();
                break;
        }
    }

    private void Pick(Choice choice)
    {
        picked = true;
        Close();
        choice.Pick();
    }
}
