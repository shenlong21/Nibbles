using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>A search's options as the window names them, each with its keys. Without <paramref name="InSelection"/> the bar
/// has no such toggle.</summary>
public sealed record FindOptions(OptionToggles.Option MatchCase, OptionToggles.Option Words, OptionToggles.Option Regex,
    OptionToggles.Option? InSelection = null);

/// <summary>Find and replace in one editor, in a bar at its top right: every match lit, Enter and Shift+Enter from one to the
/// next, Escape to leave.</summary>
public sealed class FindBar : Border
{
    private readonly CodeEditor editor;
    private readonly FindOptions options;
    private readonly TextBox find = SearchBox.InPopup("Find", "Find");
    private readonly TextBox replace = new() { PlaceholderText = "Replace", Width = Sizes.FindField };
    private readonly TextBlock count = new() { Classes = { StyleClasses.Muted, StyleClasses.Small }, VerticalAlignment = VerticalAlignment.Center };
    private readonly ToggleButton matchCase, words, regex;
    private readonly ToggleButton? inSelection;
    private readonly StackPanel replacing;
    private SearchResult found = SearchResult.None;
    private int current = -1;

    // The selection the bar was opened with, which a search in the selection keeps to; it moves with the edits.
    private AnchoredRange? scope;

    // Set while the bar's fields are filled in by a command, so that no search runs, and nothing is lit, until it says.
    private bool quiet;

    public FindBar(CodeEditor editor, FindOptions options)
    {
        this.editor = editor;
        this.options = options;
        IsVisible = false;
        Classes.Add(StyleClasses.Popup);
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Top;
        Margin = new Thickness(0, Gaps.Tight, Sizes.EditorScrollBar + Gaps.Page, 0);
        Padding = Insets.Tight;
        find.Width = Sizes.FindField;

        matchCase = OptionToggles.Of(options.MatchCase);
        words = OptionToggles.Of(options.Words);
        regex = OptionToggles.Of(options.Regex);
        inSelection = options.InSelection is { } within ? OptionToggles.Of(within) : null;
        count.MinWidth = Sizes.FindCount;
        StackPanel finding = Row(find, matchCase, words, regex);
        if (inSelection is not null)
        {
            finding.Children.Add(inSelection);
        }
        finding.Children.AddRange(
        [
            count,
            ToolButtons.Of(IconKeys.ArrowUp, "Previous match", () => Step(-1), "Shift+Enter"),
            ToolButtons.Of(IconKeys.ArrowDown, "Next match", () => Step(1), "Enter"),
            ToolButtons.Of(IconKeys.Close, "Close", Close, "Escape"),
        ]);
        Button one = Buttons.Of("Replace", ReplaceCurrent);
        Button all = Buttons.Of("Replace all", ReplaceAll);
        one.Focusable = all.Focusable = false;
        replacing = Row(replace, one, all);
        Child = new StackPanel { Spacing = Gaps.Tight, Children = { finding, replacing } };

        find.TextChanged += (_, _) => Searched();
        foreach (ToggleButton toggle in new[] { matchCase, words, regex, inSelection }.OfType<ToggleButton>())
        {
            toggle.IsCheckedChanged += (_, _) => Searched();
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

    protected override Type StyleKeyOverride => typeof(Border);

    /// <summary>Shows the bar, looking for <paramref name="text"/> if there is some.</summary>
    public void Open(bool withReplace, string? text)
    {
        if (!IsVisible)
        {
            KeepSelection();
        }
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
        scope?.Remove();
        scope = null;
        editor.SetHighlights([], -1);
        editor.Focus();
    }

    /// <summary>Turns In Selection over, keeping the search to the selection the bar was opened with (or, with none kept,
    /// the one there is now).</summary>
    public void ToggleInSelection()
    {
        if (inSelection is null)
        {
            return;
        }
        if (inSelection.IsChecked != true && scope is null)
        {
            KeepSelection();
        }
        inSelection.IsChecked = inSelection.IsChecked != true;
    }

    /// <summary>Makes the word the find's text, as a whole word, and chooses its next (or previous) match, the bar left as it
    /// is (shut it stays shut) and nothing lit.</summary>
    public void FindWord(string word, bool forward)
    {
        quiet = true;
        try
        {
            find.Text = word;
            words.IsChecked = true;
        }
        finally
        {
            quiet = false;
        }
        found = Matches();
        if (found.Matches.Count == 0)
        {
            current = -1;
            return;
        }
        int caret = editor.Selections.Primary.Start;
        // From the start of the word the caret is in, so that the match it is on is passed over.
        int from = found.Matches.Where(match => match.Start <= caret && caret <= match.End).Select(match => match.Start).DefaultIfEmpty(caret).First();
        current = forward
            ? found.Matches.ToList().FindIndex(match => match.Start > from)
            : found.Matches.ToList().FindLastIndex(match => match.Start < from);
        current = current >= 0 ? current : forward ? 0 : found.Matches.Count - 1;
        editor.Select(found.Matches[current]);
        if (IsVisible)
        {
            Show();
        }
    }

    private void KeepSelection()
    {
        scope?.Remove();
        scope = editor.Selections.Primary.IsEmpty ? null : editor.Document.MarkAt(editor.Selections.Primary.Range);
    }

    private void Searched()
    {
        if (!quiet)
        {
            Search(fromCaret: true);
        }
    }

    private static StackPanel Row(params Control[] children)
    {
        StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Tight };
        row.Children.AddRange(children);
        return row;
    }

    private SearchQuery Query => new(find.Text ?? string.Empty, matchCase.IsChecked == true, words.IsChecked == true, regex.IsChecked == true);

    /// <summary>The matches of the find now, those inside the kept selection only while In Selection is on.</summary>
    private SearchResult Matches()
    {
        if (find.Text is not { Length: > 0 })
        {
            return SearchResult.None;
        }
        SearchResult all = Passenger.Text.TextSearch.FindAll(editor.Document.Snapshot, Query, Passenger.Text.TextSearch.AtOnce);
        return inSelection?.IsChecked == true && scope is not null ? all.Within(scope.Range) : all;
    }

    private void Search(bool fromCaret)
    {
        found = Matches();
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
        count.Text = found.Problem?.Shown ?? (find.Text is not { Length: > 0 } ? string.Empty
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
        if (options.InSelection is { } within && inSelection is not null && OptionToggles.Hear(e, (within, inSelection)))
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
