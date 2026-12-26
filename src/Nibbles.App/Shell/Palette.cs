using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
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

    /// <summary>What Delete on the row does besides taking it out of the box (a file off the recent list), null where it stays.</summary>
    public Action? Remove { get; init; }

    /// <summary>Whether the name is code, shown in the code's typeface (a copied text).</summary>
    public bool Code { get; init; }

    /// <summary>The text typing narrows by, where it is not the name (a copy's whole text, of which the name is a line).</summary>
    public string? Matched { get; init; }

    /// <summary>The icon and colour drawn before the name (<see cref="FileLook.File"/> for a file), null for none.</summary>
    public (Geometry Glyph, IBrush Tint)? Icon { get; init; }
}

/// <summary>The box that Go to File, the command palette and the title bar's drop-downs are: a field that narrows a list, a
/// popup on the window's layer (<see cref="PopupLayer"/>), at its top or under the button it drops from.</summary>
internal sealed class Palette : PopupBox
{
    private const int Most = 100;

    private readonly TextBox typed = SearchBox.InPopup("Command palette", string.Empty);
    private readonly ListBox list = new() { MaxHeight = Sizes.ListMost, Background = Brushes.Transparent, Classes = { StyleClasses.Rows } };
    private readonly PopupLayer layer;
    private IReadOnlyList<Choice> choices = [];
    private readonly EmptyState nothing = new() { IsVisible = false };
    private string? emptyWords;
    private bool matchNote;
    private bool picked;
    private string filtered = string.Empty;

    public Palette(PopupLayer layer) : base(string.Empty, PopupFrame.Wide)
    {
        this.layer = layer;
        Body = new StackPanel { Spacing = Gaps.Tight, Margin = Insets.Small, Children = { typed, list, nothing } };

        list.ItemTemplate = new FuncDataTemplate<Choice>((choice, _) =>
        {
            DockPanel row = new();
            if (choice is null)
            {
                return row;
            }
            // The note gives way to the name: cut short where it is longer than a row's detail may be, or half a narrow box.
            TextBlock note = ListRow.DetailText();
            note.Text = choice.Note;
            note.MaxWidth = Math.Min(Sizes.RowDetail, Width / 2);
            row.Children.Add(note);
            if (choice.Icon is { } icon)
            {
                PathIcon glyph = new() { Data = icon.Glyph, Foreground = icon.Tint, Margin = new Thickness(0, 0, Gaps.Tight, 0), [DockPanel.DockProperty] = Dock.Left };
                row.Children.Add(glyph);
            }
            TextBlock name = new() { Text = choice.Name, TextTrimming = TextTrimming.CharacterEllipsis };
            if (choice.Code)
            {
                name.Classes.Add(StyleClasses.Code);
            }
            row.Children.Add(name);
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
        ListKeys.Search(typed, list, PickChosen, RemoveChosen);
        ListKeys.Act(list, new ListActs { Enter = PickChosen, Click = PickChosen, Remove = RemoveChosen });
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

    /// <summary>Opens the box with <paramref name="from"/> to choose from; <paramref name="empty"/> is what it says while there
    /// is nothing at all to choose from (narrowing to none says nothing).</summary>
    public void Open(string title, string placeholder, IReadOnlyList<Choice> from, bool searchNote, Control? under = null, string? empty = null)
    {
        emptyWords = empty;
        Title.Text = title;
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
        Open("Switch Tab", "Switch to a tab", tabs, searchNote: false);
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

    /// <summary>Takes the chosen row out of the box, runs what its choice does besides, and chooses the next row in its place.</summary>
    private void RemoveChosen()
    {
        if (list.SelectedItem is not Choice { Remove: { } remove } choice)
        {
            return;
        }
        int at = list.SelectedIndex;
        choices = [.. choices.Where(other => !ReferenceEquals(other, choice))];
        remove();
        Filter();
        if (list.ItemCount > 0)
        {
            list.SelectedIndex = Math.Min(at, list.ItemCount - 1);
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
                .Select(choice => (choice, score: Search.Score(choice.Matched ?? (matchNote ? $"{choice.Note}/{choice.Name}" : choice.Name), text)))
                .Where(pair => pair.score is not null)
                .OrderByDescending(pair => pair.score)
                .Take(Most)
                .Select(pair => pair.choice)];
        list.ItemsSource = shown;
        list.SelectedIndex = shown.Count > 0 ? 0 : -1;
        bool none = emptyWords is not null && choices.Count == 0;
        if (none)
        {
            nothing.Say(emptyWords!);
        }
        nothing.IsVisible = none;
        list.IsVisible = !none;
    }

    protected override void Choose() => PickChosen();

    private void Pick(Choice choice)
    {
        picked = true;
        Close();
        choice.Pick();
    }
}
