using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.App.Shell;
using Nibbles.Core.Files;

namespace Nibbles.App.Results;

/// <summary>The Find window, as Passenger's: along its bar its name, a tab for each search kept, Search Again and Hide;
/// under it the shown search's lines, each file with its count over its lines. Enter or a double click goes to a line.
/// It does no work of its own: the <see cref="ResultsController"/> fills it and hears what is chosen.</summary>
internal sealed class ResultsView : BottomView
{
    private readonly ListBox list = new() { Classes = { StyleClasses.Rows }, Background = Brushes.Transparent };
    private readonly EmptyState empty = new();
    private readonly Button again;
    private Found? shown;

    public ResultsView()
    {
        again = ToolButtons.Glyph(IconKeys.Rerun, "Search Again", () => AgainRequested?.Invoke());
        Tabs.Chosen += tab => TabChosen?.Invoke(tab);
        AddBar("Find", Tabs, keys: null, again);
        list.ItemTemplate = new FuncDataTemplate<FoundRow>((row, _) => row is null ? new Panel() : Row(row));
        ListKeys.Act(list, new ListActs { Open = Choose });
        Children.Add(new Panel { Children = { empty, list } });
    }

    /// <summary>A tab for each search kept.</summary>
    public PanelTabs Tabs { get; } = new();

    /// <summary>Raised when a person opens a tab.</summary>
    public event Action<ToggleButton>? TabChosen;

    /// <summary>Raised to go to a line.</summary>
    public event Action<SearchLine>? LineChosen;

    /// <summary>Raised to run the shown search again.</summary>
    public event Action? AgainRequested;

    /// <summary>Raised by the button shown while no folder is open.</summary>
    public event Action? OpenFolderRequested;

    /// <summary>Whether no folder is open: then the window says so until there is something found to show.</summary>
    public bool NoFolder
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                // What is shown stays as it is: only the words in its place change.
                if (shown is null)
                {
                    Show(null);
                }
            }
        }
    }

    /// <summary>Shows what a search found, or that there is none.</summary>
    public void Show(Found? found)
    {
        shown = found;
        List<FoundRow> rows = [];
        foreach (IGrouping<string, SearchLine> file in (found?.Lines ?? []).GroupBy(line => line.File, Paths.Comparer))
        {
            rows.Add(new FoundRow(file.Key, null, file.Count()));
            rows.AddRange(file.Select(line => new FoundRow(file.Key, line)));
        }
        list.ItemsSource = rows;
        again.IsVisible = found?.Again is not null;
        if (found is null && NoFolder)
        {
            empty.Offer(NoFolderWords.Said, NoFolderWords.OpenFolder, () => OpenFolderRequested?.Invoke());
        }
        else
        {
            empty.Say(found is null ? "What Find in Files and Find Usages find is kept here." : "Nothing found");
        }
        empty.IsVisible = rows.Count == 0;
    }

    /// <summary>Gives the list the keys, at its first found line.</summary>
    public void FocusList() => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        if (list.ItemCount > 1)
        {
            list.SelectedIndex = 1;
            list.ContainerFromIndex(1)?.Focus();
        }
    }, Avalonia.Threading.DispatcherPriority.Loaded);

    private void Choose()
    {
        if (list.SelectedItem is FoundRow { Line: { } line })
        {
            LineChosen?.Invoke(line);
        }
    }

    private Control Row(FoundRow row)
    {
        if (row.Line is { } line)
        {
            TextBlock number = ListRow.DetailText();
            number.Text = line.Line.ToString(System.Globalization.CultureInfo.CurrentCulture);
            // Set in from its file, as a tree's child is.
            return new DockPanel
            {
                Height = ListRow.Height,
                Margin = new Thickness(Gaps.Tight + Sizes.TreeIndent, 0, Gaps.Tight, 0),
                Children = { number, FoundText.Of(line) },
            };
        }
        (Geometry glyph, IBrush tint) = FileLook.File(row.File);
        PathIcon icon = new() { Data = glyph, Foreground = tint, Width = Sizes.IconSmall, Height = Sizes.IconSmall, Margin = new Thickness(0, 0, Gaps.Small, 0), VerticalAlignment = VerticalAlignment.Center };
        TextBlock name = new() { Text = Path.GetFileName(row.File), Classes = { StyleClasses.Strong }, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        // With no folder to say it from, a file says its whole folder.
        string? folder = shown?.Folder;
        string within = Path.GetDirectoryName(string.IsNullOrEmpty(folder) ? row.File : Path.GetRelativePath(folder, row.File)) ?? string.Empty;
        TextBlock where = new() { Text = within, Classes = { StyleClasses.Muted, StyleClasses.Caption }, Margin = ListRow.Detail, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        Border count = Tags.Count(row.Count);
        count.Margin = ListRow.Detail;
        ShrinkingRow panel = new() { Height = ListRow.Height, Margin = new Thickness(Gaps.Tight, 0), Children = { icon, name, where, count } };
        ShrinkingRow.SetKeepsWidth(icon, true);
        ShrinkingRow.SetKeepsWidth(count, true);
        Tips.Text(panel, row.File);
        return panel;
    }
}
