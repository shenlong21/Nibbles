using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Passenger.Editor;
using Passenger.Text;
using SearchQuery = Nibbles.Core.Files.SearchQuery;
using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.FindInFiles;

/// <summary>Find in Files, as a popup over the window: the query with Match case, Words and Regex (each with its keys), the
/// lines that match as they are found, each once with its file and line and every match on it bold, and the chosen one's
/// file previewed below. Enter or a double-click goes to its first match; Escape closes.</summary>
internal sealed class FindInFilesPopup : UserControl
{
    private const int Most = 500;

    private static readonly OptionToggles.Option MatchCaseOption = new("Match case", IconKeys.MatchCase, Shortcuts.MatchCase);
    private static readonly OptionToggles.Option WordsOption = new("Words", IconKeys.WholeWord, Shortcuts.WholeWords);
    private static readonly OptionToggles.Option RegexOption = new("Regex", null, Shortcuts.Regex);

    /// <summary>The options of a search, as the bar that finds in one file has them too.</summary>
    public static FindOptions Options => new(MatchCaseOption, WordsOption, RegexOption);

    /// <summary>The results' height, the least they give way to, and the preview's least.</summary>
    private const double ResultsHeight = ListRow.Height * 10;

    private const double LeastResults = ListRow.Height * 3;

    private const double LeastPreview = ListRow.Height * 3;

    private readonly string folder;
    private readonly Func<double> fontSize;
    private readonly Action saveAll;
    private readonly TextBox query;
    private readonly TextBox replacement = SearchBox.InPopup("Replacement", "Replace with");
    private readonly DockPanel replaceRow;
    private readonly Button keep;
    private readonly TextBlock title;
    private readonly string? within;
    private readonly ToggleButton matchCase = OptionToggles.Of(MatchCaseOption);
    private readonly ToggleButton words = OptionToggles.Of(WordsOption);
    private readonly ToggleButton regex = OptionToggles.Of(RegexOption);
    private readonly WorkingRing working = new() { IsVisible = false };
    private readonly TextBlock status = new() { Classes = { StyleClasses.Muted, StyleClasses.Caption }, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly ListBox results = new() { Classes = { StyleClasses.Rows }, Height = ResultsHeight, Background = Brushes.Transparent };
    private readonly Border previewFrame = new() { BorderThickness = Hairlines.Above, Padding = new Thickness(0, 0, 0, Gaps.Normal), Height = Sizes.Preview + Gaps.Normal };
    private readonly DispatcherTimer typing = new() { Interval = Timing.Typing };
    private CancellationTokenSource? asking;
    private CodeEditor? preview;
    private string? previewed;

    /// <summary>The folder searched.</summary>
    public string Folder => folder;

    /// <param name="folder">The folder searched.</param>
    /// <param name="fontSize">The editor's size, which the preview takes.</param>
    /// <param name="saveAll">Saves the editors, so that what is searched is what is seen.</param>
    /// <param name="within">The folder's name in the title, where it is one inside the open folder.</param>
    public FindInFilesPopup(string folder, Func<double> fontSize, Action saveAll, string? within = null)
    {
        this.folder = folder;
        this.fontSize = fontSize;
        this.saveAll = saveAll;
        this.within = within;
        Width = PopupFrame.Widest;

        title = new TextBlock { Classes = { StyleClasses.PaneTitle }, Margin = new Thickness(Gaps.Wide, Gaps.Normal, Gaps.Wide, Gaps.Small) };
        query = SearchBox.InPopup("Find in Files", "Text to find");
        StackPanel toggles = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Hair, Margin = new Thickness(Gaps.Small, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Children = { matchCase, words, regex } };
        DockPanel.SetDock(toggles, Dock.Right);
        DockPanel find = new() { Margin = new Thickness(Gaps.Wide, 0, Gaps.Wide, Gaps.Small), Children = { toggles, query } };
        Button all = Buttons.Default("Replace All", RequestReplace);
        all.IsDefault = false;
        all.Margin = new Thickness(Gaps.Small, 0, 0, 0);
        DockPanel.SetDock(all, Dock.Right);
        replaceRow = new DockPanel { Margin = find.Margin, Children = { all, replacement } };
        replacement.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                RequestReplace();
            }
        };
        Replacing = false;
        keep = Buttons.Compact("Open in Find Window", $"Keeps what was found in the Find window ({Shortcuts.KeepFound})", RequestKeep);
        keep.IsEnabled = false;
        DockPanel.SetDock(keep, Dock.Right);
        StackPanel counted = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Small, Children = { working, status } };
        DockPanel said = new() { Margin = new Thickness(Gaps.Wide, 0, Gaps.Wide, Gaps.Small), Children = { keep, counted } };

        results.ItemTemplate = new FuncDataTemplate<SearchLine>((line, _) => line is null ? new Panel() : Row(line));
        results.SelectionChanged += (_, _) => ShowPreview();
        ListKeys.Act(results, new ListActs { Open = Choose });
        previewFrame.Bind(Border.BorderBrushProperty, previewFrame.GetResourceObservable(BrushKeys.BorderLine));

        Content = new Border
        {
            Classes = { StyleClasses.Popup },
            Child = new StackPanel { Children = { title, find, replaceRow, said, results, previewFrame } },
        };

        typing.Tick += (_, _) => Refresh();
        query.TextChanged += (_, _) => Retype();
        foreach (ToggleButton option in new[] { matchCase, words, regex })
        {
            option.IsCheckedChanged += (_, _) => Retype();
        }
        AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        ListKeys.Search(query, results, Choose);
    }

    /// <summary>Raised by Replace All, with what is searched for and what to put in its place.</summary>
    public event Action<SearchQuery, string>? ReplaceRequested;

    /// <summary>Whether it is Replace in Files, with its replacement shown, rather than Find in Files.</summary>
    public bool Replacing
    {
        get => replaceRow.IsVisible;
        set
        {
            replaceRow.IsVisible = value;
            string what = value ? "Replace" : "Find";
            title.Text = within is null ? $"{what} in Files" : $"{what} in {within}";
        }
    }

    /// <summary>Searches again, the files having changed.</summary>
    public void SearchAgain()
    {
        previewed = null;
        Begin(null);
    }

    private void RequestReplace()
    {
        if (Query.Text.Length > 0)
        {
            ReplaceRequested?.Invoke(Query, replacement.Text ?? string.Empty);
        }
    }

    /// <summary>Raised to keep what the words find in the Find window.</summary>
    public event Action<SearchQuery>? KeepRequested;

    private void RequestKeep()
    {
        if (keep.IsEnabled)
        {
            KeepRequested?.Invoke(Query);
        }
    }

    /// <summary>A line to go to, or null when the popup is dismissed.</summary>
    public event Action<SearchLine?>? Done;

    /// <summary>Puts the keys in the query, with words to look for in it where there are some (what was chosen on one
    /// line), the query and the options kept from the last time otherwise.</summary>
    public void Begin(string? text)
    {
        if (!string.IsNullOrEmpty(text) && text != query.Text)
        {
            query.Text = text;
        }
        else if (query.Text is { Length: > 0 })
        {
            // Searched again: the files may have changed since.
            Refresh();
        }
        Dispatcher.UIThread.Post(() =>
        {
            query.Focus();
            query.SelectAll();
        }, DispatcherPriority.Loaded);
    }

    private SearchQuery Query => new(query.Text ?? string.Empty, matchCase.IsChecked == true, words.IsChecked == true, regex.IsChecked == true);

    /// <summary>Short of the room its parts take (a short window), the results and the preview give way together, each down
    /// to its least, so the popup stays whole above the window's foot.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        double previewHeight = Sizes.Preview + Gaps.Normal;
        Size laid = base.MeasureOverride(availableSize.WithHeight(double.PositiveInfinity));
        double whole = laid.Height + (ResultsHeight - results.Height) + (previewHeight - previewFrame.Height);
        double give = Math.Clamp((whole - availableSize.Height) / (ResultsHeight - LeastResults + Sizes.Preview - LeastPreview), 0, 1);
        double resultsHeight = Math.Round(ResultsHeight - (give * (ResultsHeight - LeastResults)));
        double framed = Math.Round(previewHeight - (give * (Sizes.Preview - LeastPreview)));
        // Set only as they change, so a pass that finds the same heights invalidates nothing.
        if (resultsHeight != results.Height || framed != previewFrame.Height)
        {
            (results.Height, previewFrame.Height) = (resultsHeight, framed);
        }
        return base.MeasureOverride(availableSize);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        typing.Stop();
        asking?.Cancel();
    }

    /// <summary>A change to what is asked: the older matches go at once, and the search runs once typing pauses.</summary>
    private void Retype()
    {
        asking?.Cancel();
        Show([], Query.Text.Length == 0 ? string.Empty : Searching, Query.Text.Length > 0);
        typing.Stop();
        typing.Start();
    }

    private async void Refresh()
    {
        typing.Stop();
        asking?.Cancel();
        CancellationTokenSource cancel = asking = new();
        SearchQuery asked = Query;
        if (asked.Text.Length == 0)
        {
            Show([], string.Empty);
            return;
        }
        saveAll();
        Show([], Searching, working: true);
        try
        {
            IReadOnlyList<SearchLine> found = await Task.Run(() => Search.InFiles(folder, asked, Most, cancel.Token), cancel.Token);
            if (cancel.IsCancellationRequested)
            {
                return;
            }
            int files = found.Select(line => line.File).Distinct(Paths.Comparer).Count();
            int matches = found.Sum(line => line.Spans.Count);
            Show(found, found.Count == 0 ? "Nothing found"
                : $"{Plural(matches, "match", "matches")}{(found.Count >= Most ? "+" : string.Empty)} in {Plural(files, "file", "files")}");
        }
        catch (OperationCanceledException)
        {
            // A newer search took over.
        }
        catch (ArgumentException)
        {
            Show([], "Not a regular expression");
        }
        catch (IOException failed)
        {
            Show([], failed.Message);
        }
    }

    private static string Plural(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";

    private const string Searching = "Searching…";

    private void Show(IReadOnlyList<SearchLine> lines, string said, bool working = false)
    {
        this.working.IsVisible = working;
        results.ItemsSource = lines;
        keep.IsEnabled = lines.Count > 0;
        results.SelectedIndex = lines.Count > 0 ? 0 : -1;
        status.Text = said;
        ShowPreview();
    }

    /// <summary>A line's row: its text in the code's typeface, every match on it bold, and its file and line at its end.</summary>
    private Control Row(SearchLine line)
    {
        TextBlock text = FoundText.Of(line);
        TextBlock where = ListRow.DetailText();
        where.Text = $"{Path.GetFileName(line.File)} {line.Line}";
        DockPanel row = new() { Height = ListRow.Height, Children = { where, text } };
        Tips.Text(row, Path.GetRelativePath(folder, line.File));
        return row;
    }

    /// <summary>The chosen line's file below the results, scrolled to the line, its first match chosen.</summary>
    private void ShowPreview()
    {
        if (results.SelectedItem is not SearchLine line)
        {
            previewFrame.Child = null;
            previewed = null;
            preview = null;
            return;
        }
        if (previewed != line.File || preview is null)
        {
            string text;
            try
            {
                (_, text) = TextFile.Load(line.File);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                previewFrame.Child = null;
                previewed = null;
                preview = null;
                return;
            }
            // An editor of its own for each file, its highlighting the file's.
            preview = CodeEditors.Create(fontSize());
            preview.IsReadOnly = true;
            preview.Focusable = false;
            preview.Document = new TextDocument(text);
            CodeEditors.Highlight(preview, line.File);
            previewFrame.Child = preview;
            previewed = line.File;
        }
        CodeEditor shown = preview;
        Dispatcher.UIThread.Post(() =>
        {
            TextSnapshot snapshot = shown.Document.Snapshot;
            if (shown != preview || line.Line > snapshot.LineCount)
            {
                return;
            }
            int start = Math.Min(snapshot.GetLineStart(line.Line - 1) + line.Column - 1, snapshot.Length);
            shown.GoTo(snapshot.GetPosition(start));
            shown.Select(new TextRange(start, Math.Min(line.Length, snapshot.Length - start)));
        }, DispatcherPriority.Loaded);
    }

    private void Choose()
    {
        if (results.SelectedItem is SearchLine line)
        {
            Done?.Invoke(line);
        }
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (OptionToggles.Hear(e, (MatchCaseOption, matchCase), (WordsOption, words), (RegexOption, regex)))
        {
            return;
        }
        if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.Control)
        {
            RequestKeep();
            e.Handled = true;
            return;
        }
        switch (e.Key)
        {
            case Key.Escape:
                Done?.Invoke(null);
                e.Handled = true;
                break;
        }
    }
}
