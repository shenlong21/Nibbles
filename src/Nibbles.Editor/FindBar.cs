using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>A search's three options as the window names them, each with its keys.</summary>
public sealed record FindOptions(OptionToggles.Option MatchCase, OptionToggles.Option Words, OptionToggles.Option Regex);

/// <summary>Find and replace in one editor, in a bar at its top right: every match lit, Enter and Shift+Enter from one to the
/// next, Escape to leave.</summary>
public sealed class FindBar : Border
{
    private readonly CodeEditor editor;
    private readonly FindOptions options;
    private readonly TextBox find = new() { PlaceholderText = "Find", Width = Sizes.FindField };
    private readonly TextBox replace = new() { PlaceholderText = "Replace", Width = Sizes.FindField };
    private readonly TextBlock count = new() { Classes = { StyleClasses.Muted, StyleClasses.Small }, VerticalAlignment = VerticalAlignment.Center };
    private readonly ToggleButton matchCase, words, regex;
    private readonly StackPanel replacing;
    private SearchResult found = SearchResult.None;
    private int current = -1;

    public FindBar(CodeEditor editor, FindOptions options)
    {
        this.editor = editor;
        this.options = options;
        IsVisible = false;
        Classes.Add(StyleClasses.Popup);
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Top;
        Margin = new Thickness(0, Gaps.Tight, Sizes.Stripe + Gaps.Page, 0);
        Padding = new Thickness(Gaps.Tight);
        CornerRadius = Radii.Card;
        BorderThickness = Hairlines.Round;
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Popup).ToBinding();
        this[!BorderBrushProperty] = this.GetResourceObservable(BrushKeys.PopupBorder).ToBinding();

        matchCase = OptionToggles.Of(options.MatchCase);
        words = OptionToggles.Of(options.Words);
        regex = OptionToggles.Of(options.Regex);
        count.MinWidth = Sizes.FindCount;
        StackPanel finding = Row(find, matchCase, words, regex, count,
            ToolButtons.Of(IconKeys.ArrowUp, "Previous match", () => Step(-1), "Shift+Enter"),
            ToolButtons.Of(IconKeys.ArrowDown, "Next match", () => Step(1), "Enter"),
            ToolButtons.Of(IconKeys.Close, "Close", Close, "Escape"));
        Button one = new() { Content = "Replace", Focusable = false };
        one.Click += (_, _) => ReplaceCurrent();
        Button all = new() { Content = "Replace all", Focusable = false };
        all.Click += (_, _) => ReplaceAll();
        replacing = Row(replace, one, all);
        Child = new StackPanel { Spacing = Gaps.Tight, Children = { finding, replacing } };

        find.TextChanged += (_, _) => Search(fromCaret: true);
        foreach (ToggleButton toggle in new[] { matchCase, words, regex })
        {
            toggle.IsCheckedChanged += (_, _) => Search(fromCaret: true);
        }
        editor.Document.Changed += (_, _) =>
        {
            if (IsVisible)
            {
                Search(fromCaret: false);
            }
        };
        AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
    }

    /// <summary>Shows the bar, looking for <paramref name="text"/> if there is some.</summary>
    public void Open(bool withReplace, string? text)
    {
        IsVisible = true;
        replacing.IsVisible = withReplace && !editor.IsReadOnly;
        if (!string.IsNullOrEmpty(text))
        {
            find.Text = text;
        }
        find.Focus();
        find.SelectAll();
        Search(fromCaret: true);
    }

    public void Close()
    {
        IsVisible = false;
        editor.SetHighlights([], -1);
        editor.Focus();
    }

    private static StackPanel Row(params Control[] children)
    {
        StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Tight };
        row.Children.AddRange(children);
        return row;
    }

    private SearchQuery Query => new(find.Text ?? string.Empty, matchCase.IsChecked == true, words.IsChecked == true, regex.IsChecked == true);

    private void Search(bool fromCaret)
    {
        found = find.Text is { Length: > 0 }
            ? Passenger.Text.TextSearch.FindAll(editor.Document.Snapshot, Query, Passenger.Text.TextSearch.AtOnce)
            : SearchResult.None;
        int caret = editor.Selections.Primary.Start;
        current = found.Matches.Count == 0 ? -1 : Math.Max(0, found.Matches.ToList().FindIndex(match => match.Start >= caret));
        if (fromCaret && current >= 0)
        {
            editor.Select(found.Matches[current]);
        }
        Show();
    }

    private void Step(int by)
    {
        if (found.Matches.Count == 0)
        {
            return;
        }
        int count = found.Matches.Count;
        // From a match that is chosen to the next; from elsewhere to the nearest that way.
        bool onMatch = current >= 0 && editor.Selections.Primary.Range == found.Matches[current];
        current = onMatch ? (current + by + count) % count : current >= 0 ? current : 0;
        editor.Select(found.Matches[current]);
        Show();
    }

    private void Show()
    {
        editor.SetHighlights(found.Matches, current);
        count.Text = found.Problem ?? (find.Text is not { Length: > 0 } ? string.Empty
            : found.Matches.Count == 0 ? "No results"
            : $"{current + 1} of {found.Matches.Count}{(found.Truncated ? "+" : string.Empty)}");
    }

    private void ReplaceCurrent()
    {
        if (current < 0 || editor.IsReadOnly)
        {
            return;
        }
        if (editor.Selections.Primary.Range != found.Matches[current])
        {
            editor.Select(found.Matches[current]);
            return;
        }
        TextRange match = found.Matches[current];
        editor.ApplyEdits([new TextEdit(match.Start, match.Length, Replacement(match))],
            SelectionSet.Single(match.Start + Replacement(match).Length));
        Search(fromCaret: true);
    }

    private void ReplaceAll()
    {
        if (found.Matches.Count > 0 && !editor.IsReadOnly)
        {
            editor.ApplyEdits([.. found.Matches.Select(match => new TextEdit(match.Start, match.Length, Replacement(match)))]);
        }
    }

    /// <summary>What a match is replaced by: for a regular expression, with its groups put in.</summary>
    private string Replacement(TextRange match)
    {
        string with = replace.Text ?? string.Empty;
        if (regex.IsChecked != true)
        {
            return with;
        }
        string matched = editor.Document.Snapshot.GetText(match);
        System.Text.RegularExpressions.Regex pattern = new(find.Text!,
            matchCase.IsChecked == true ? default : System.Text.RegularExpressions.RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        return pattern.Match(matched) is { Success: true } replaced ? replaced.Result(with) : with;
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (OptionToggles.Hear(e, (options.MatchCase, matchCase), (options.Words, words), (options.Regex, regex)))
        {
            return;
        }
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                break;
            case Key.Enter when replace.IsFocused:
                ReplaceCurrent();
                break;
            case Key.Enter or Key.F3:
                Step(e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1);
                break;
            default:
                return;
        }
        e.Handled = true;
    }
}
