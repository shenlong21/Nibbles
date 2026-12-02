using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>Something to pick: what it is called, a note beside it (a folder or a key), and what picking it does.</summary>
internal sealed record Choice(string Name, string Note, Action Pick);

/// <summary>The box at the top of the window that Go to File and the command palette are.</summary>
internal sealed class Palette : Border
{
    private const int Most = 100;

    private readonly TextBox typed = new() { CornerRadius = Radii.Control };
    private readonly ListBox list = new() { MaxHeight = Sizes.ListMost, Background = Brushes.Transparent };
    private IReadOnlyList<Choice> choices = [];
    private bool matchNote;

    public Palette()
    {
        IsVisible = false;
        Width = PopupFrame.Wide;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Top;
        Padding = Insets.Small;
        CornerRadius = Radii.Card;
        BorderThickness = Hairlines.Round;
        BoxShadow = BoxShadows.Parse("0 8 24 0 #66000000");
        this[!BackgroundProperty] = this.GetResourceObservable("PopupBrush").ToBinding();
        this[!BorderBrushProperty] = this.GetResourceObservable("PopupBorderBrush").ToBinding();
        Child = new StackPanel { Spacing = Gaps.Tight, Children = { typed, list } };

        list.ItemTemplate = new FuncDataTemplate<Choice>((choice, _) =>
        {
            DockPanel row = new();
            if (choice is null)
            {
                return row;
            }
            TextBlock note = new() { Text = choice.Note, Foreground = Brushes.Gray, FontSize = TextSizes.Caption, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(note, Dock.Right);
            row.Children.Add(note);
            row.Children.Add(new TextBlock { Text = choice.Name, TextTrimming = TextTrimming.CharacterEllipsis });
            return row;
        });

        typed.TextChanged += (_, _) => Filter();
        typed.AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        list.Tapped += (_, e) =>
        {
            if ((e.Source as Visual)?.DataContext is Choice choice)
            {
                Pick(choice);
            }
        };
    }

    /// <summary>Raised as the box goes away, picked or not.</summary>
    public event Action<bool>? Closed;

    public void Open(string placeholder, IReadOnlyList<Choice> from, bool searchNote)
    {
        choices = from;
        matchNote = searchNote;
        typed.PlaceholderText = placeholder;
        typed.Text = string.Empty;
        Filter();
        IsVisible = true;
        Avalonia.Threading.Dispatcher.UIThread.Post(() => typed.Focus());
    }

    /// <summary>Gives the list more to choose from, once it has been read.</summary>
    public void Offer(IReadOnlyList<Choice> from)
    {
        choices = from;
        Filter();
    }

    public void Close()
    {
        if (IsVisible)
        {
            IsVisible = false;
            Closed?.Invoke(false);
        }
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        // Gone once focus has left the box altogether, not as it moves between its parts.
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (!IsKeyboardFocusWithin)
            {
                Close();
            }
        });
    }

    private void Filter()
    {
        string text = typed.Text?.Trim() ?? string.Empty;
        List<Choice> shown = text.Length == 0
            ? [.. choices.Take(Most)]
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
            case Key.Enter when list.SelectedItem is Choice choice:
                e.Handled = true;
                Pick(choice);
                break;
            case Key.Down or Key.Up when list.ItemCount > 0:
                e.Handled = true;
                list.SelectedIndex = (list.SelectedIndex + (e.Key == Key.Down ? 1 : list.ItemCount - 1)) % list.ItemCount;
                list.ScrollIntoView(list.SelectedIndex);
                break;
        }
    }

    private void Pick(Choice choice)
    {
        IsVisible = false;
        Closed?.Invoke(true);
        choice.Pick();
    }
}
