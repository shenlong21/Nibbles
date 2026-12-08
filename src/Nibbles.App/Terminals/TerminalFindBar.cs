using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Nibbles.App.FindInFiles;
using Nibbles.Terminal;

namespace Nibbles.App.Terminals;

/// <summary>Find in a terminal, in a bar at its top right as the editor's: Enter goes to the match before, which is where
/// a terminal's older output is, Shift+Enter to the one after, Escape leaves.</summary>
internal sealed class TerminalFindBar : Border
{
    private readonly TerminalView view;
    private readonly TextBox find = SearchBox.InPopup("Find in terminal", "Find");
    private readonly TextBlock count = new() { Classes = { StyleClasses.Muted, StyleClasses.Small }, VerticalAlignment = VerticalAlignment.Center };
    private readonly ToggleButton matchCase;

    public TerminalFindBar(TerminalView view)
    {
        this.view = view;
        IsVisible = false;
        Classes.Add(StyleClasses.Popup);
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Top;
        Margin = new Thickness(0, Gaps.Tight, Gaps.Page, 0);
        Padding = Insets.Tight;
        find.Width = Sizes.FindField;
        count.MinWidth = Sizes.FindCount;
        matchCase = OptionToggles.Of(FindInFilesPopup.Options.MatchCase);
        Child = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Gaps.Tight,
            Children =
            {
                find, matchCase, count,
                ToolButtons.Of(IconKeys.ArrowUp, "Previous match", () => Step(-1), "Enter"),
                ToolButtons.Of(IconKeys.ArrowDown, "Next match", () => Step(1), "Shift+Enter"),
                ToolButtons.Of(IconKeys.Close, "Close", Close, "Escape"),
            },
        };
        find.TextChanged += (_, _) => Search();
        matchCase.IsCheckedChanged += (_, _) => Search();
        AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
    }

    protected override Type StyleKeyOverride => typeof(Border);

    /// <summary>Shows the bar, looking for what is selected on one line, if anything is.</summary>
    public void Open()
    {
        IsVisible = true;
        if (view.SelectedText is { Length: > 0 } selected && !selected.Contains('\n'))
        {
            find.Text = selected;
        }
        find.Focus();
        find.SelectAll();
        Search();
    }

    private void Close()
    {
        IsVisible = false;
        view.ClearSearch();
        view.Focus();
    }

    private void Search()
    {
        if (!IsVisible)
        {
            return;
        }
        view.Search(find.Text ?? string.Empty, matchCase.IsChecked == true);
        Say();
    }

    private void Step(int by)
    {
        view.StepMatch(by);
        Say();
    }

    private void Say() => count.Text = find.Text is not { Length: > 0 } ? string.Empty
        : view.MatchCount == 0 ? "No results"
        : $"{view.CurrentMatch + 1} of {view.MatchCount}";

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (OptionToggles.Hear(e, (FindInFilesPopup.Options.MatchCase, matchCase)))
        {
            return;
        }
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                break;
            case Key.Enter:
                Step(e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 1 : -1);
                break;
            default:
                return;
        }
        e.Handled = true;
    }
}
