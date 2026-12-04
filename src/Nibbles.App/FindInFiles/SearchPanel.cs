using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Nibbles.Core;

namespace Nibbles.App.FindInFiles;

/// <summary>Find in Files: the query, and the matching lines under their files.</summary>
internal sealed class SearchPanel : DockPanel
{
    private readonly TextBox query = new() { PlaceholderText = "Search in files", CornerRadius = Radii.Control };
    private readonly CheckBox matchCase = new() { Content = "Match case", FontSize = TextSizes.Caption, MinHeight = 0 };
    private readonly TextBlock count = new() { FontSize = TextSizes.Caption, Foreground = Brushes.Gray, Margin = new Thickness(Gaps.Normal, 0, Gaps.Normal, Gaps.Tight) };
    private readonly ListBox results = new() { Background = Brushes.Transparent };
    private readonly DispatcherTimer pause = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private CancellationTokenSource? searching;

    public SearchPanel()
    {
        StackPanel top = new() { Margin = new Thickness(Gaps.Small, 0, Gaps.Small, Gaps.Tight), Spacing = Gaps.Hair, Children = { query, matchCase } };
        SetDock(top, Dock.Top);
        SetDock(count, Dock.Top);
        Children.Add(top);
        Children.Add(count);
        Children.Add(results);

        query.TextChanged += (_, _) => Later();
        matchCase.IsCheckedChanged += (_, _) => Later();
        query.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Run();
            }
        };
        pause.Tick += (_, _) => Run();
        results.Tapped += (_, e) => Open((e.Source as Visual)?.DataContext);
        results.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Open((results.SelectedItem as Control)?.Tag);
            }
        };
    }

    public event Action<TextMatch>? Chosen;

    /// <summary>The folder searched.</summary>
    public string Folder { get; set; } = string.Empty;

    /// <summary>Set by the window: saves the editors, so that what is searched is what is seen.</summary>
    public Action Saving { get; set; } = () => { };

    public void Start(string? text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            query.Text = text;
        }
        Dispatcher.UIThread.Post(() =>
        {
            query.Focus();
            query.SelectAll();
        });
        Run();
    }

    public void Clear()
    {
        query.Text = string.Empty;
        results.Items.Clear();
        count.Text = string.Empty;
    }

    private void Open(object? tag)
    {
        if (tag is TextMatch match)
        {
            Chosen?.Invoke(match);
        }
    }

    private void Later()
    {
        pause.Stop();
        pause.Start();
    }

    private async void Run()
    {
        pause.Stop();
        searching?.Cancel();
        searching = new CancellationTokenSource();
        CancellationToken cancel = searching.Token;
        string folder = Folder, text = query.Text ?? string.Empty;
        bool sameCase = matchCase.IsChecked == true;
        if (text.Length == 0)
        {
            results.Items.Clear();
            count.Text = string.Empty;
            return;
        }
        Saving();
        count.Text = "Searching…";
        try
        {
            const int most = 500;
            IReadOnlyList<TextMatch> found = await Task.Run(() => Search.InFiles(folder, text, sameCase, most, cancel), cancel);
            if (!cancel.IsCancellationRequested)
            {
                Show(found, folder, most);
            }
        }
        catch (OperationCanceledException)
        {
            // A newer search took over.
        }
        catch (IOException failed)
        {
            count.Text = failed.Message;
        }
    }

    private void Show(IReadOnlyList<TextMatch> found, string folder, int most)
    {
        results.Items.Clear();
        int files = 0;
        foreach (IGrouping<string, TextMatch> file in found.GroupBy(match => match.File).OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
        {
            files++;
            results.Items.Add(new ListBoxItem
            {
                Content = new TextBlock { Text = Path.GetRelativePath(folder, file.Key), FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                Focusable = false,
                MinHeight = 0,
                Padding = new Thickness(Gaps.Normal, Gaps.Tight, Gaps.Normal, Gaps.Hair),
            });
            foreach (TextMatch match in file)
            {
                TextBlock line = new() { TextTrimming = TextTrimming.CharacterEllipsis, FontSize = TextSizes.Caption, Background = Brushes.Transparent, DataContext = match };
                line.Inlines!.Add(new Run($"{match.Line}  ") { Foreground = Brushes.Gray });
                line.Inlines.Add(new Run(match.Preview));
                results.Items.Add(new ListBoxItem { Content = line, Tag = match, DataContext = match, MinHeight = 0, Padding = new Thickness(Gaps.Page, Gaps.Hair, Gaps.Normal, Gaps.Hair) });
            }
        }
        count.Text = found.Count == 0 ? "No results."
            : found.Count >= most ? $"The first {most} results."
            : $"{found.Count} {(found.Count == 1 ? "result" : "results")} in {files} {(files == 1 ? "file" : "files")}";
    }
}
