using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.Text;

namespace Nibbles.App.Problems;

/// <summary>The Problems window, as Passenger's: along its bar its name, a tab for each list (the current file's, the open
/// files') with its count, a counted toggle for each severity and the filter by text, and the button that hides it; under it
/// the shown list's rows, a file with its count over its problems, each problem's icon in its severity's colour, its message's
/// first line and where it is. Enter or a double click goes to a problem. It does no work of its own: the
/// <see cref="ProblemsController"/> fills it and hears what is chosen.</summary>
internal sealed class ProblemsView : DockPanel
{
    private static readonly (Severity Severity, string Name, string Icon)[] Severities =
    [
        (Severity.Error, "Errors", IconKeys.Error),
        (Severity.Warning, "Warnings", IconKeys.Problems),
        (Severity.Hint, "Hints", IconKeys.Info),
    ];

    private readonly PanelTabs tabs = new();
    private readonly TextBox search = SearchBox.Of("Filter problems");
    private readonly Dictionary<Severity, (ToggleButton Toggle, TextBlock Count)> severities = [];
    private readonly ListBox list = new() { Classes = { StyleClasses.Rows }, Background = Brushes.Transparent };
    private readonly EmptyState empty = new();
    private bool showing;

    public ProblemsView()
    {
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Panel).ToBinding();
        tabs.Add("Current File");
        tabs.Add("Open Files");
        tabs.Chosen += tab => ScopeChosen?.Invoke((ProblemScope)tabs.IndexOf(tab));

        StackPanel shown = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Hair, VerticalAlignment = VerticalAlignment.Center };
        foreach ((Severity severity, string name, string icon) in Severities)
        {
            ToggleButton toggle = ToolButtons.Counted(icon, Underlines.BrushKey(severity), $"Show {name}", out TextBlock count);
            toggle.IsCheckedChanged += (_, _) =>
            {
                if (!showing)
                {
                    SeverityShown?.Invoke(severity, toggle.IsChecked == true);
                }
            };
            severities[severity] = (toggle, count);
            shown.Children.Add(toggle);
        }
        search.Width = Sizes.ProblemsFilter;
        search.VerticalAlignment = VerticalAlignment.Center;
        search.TextChanged += (_, _) =>
        {
            if (!showing)
            {
                TextChanged?.Invoke((search.Text ?? string.Empty).Trim());
            }
        };
        ListKeys.Search(search, list, Choose);
        Button hide = ToolButtons.Glyph(IconKeys.Minimize, "Hide", () => HideRequested?.Invoke(), Shortcuts.Problems);
        TextBlock title = new() { Text = "Problems", Classes = { StyleClasses.PaneTitle }, Margin = Insets.ToolTitle, VerticalAlignment = VerticalAlignment.Center };
        ToolbarRow bar = new()
        {
            Height = Sizes.Header,
            Children =
            {
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = Gaps.Small,
                    Margin = Insets.PanelActions,
                    [DockPanel.DockProperty] = Dock.Right,
                    Children = { shown, search, hide },
                },
                new ShrinkingRow { HorizontalAlignment = HorizontalAlignment.Left, Spacing = Gaps.Normal, Children = { title, tabs } },
            },
        };
        SetDock(bar, Dock.Top);
        Children.Add(bar);

        list.ItemTemplate = new FuncDataTemplate<ProblemRow>((row, _) => row is null ? new Panel() : Row(row, Menu(row), Folder));
        ListKeys.Act(list, new ListActs { Open = Choose });
        Children.Add(new Panel { Children = { empty, list } });
    }

    /// <summary>The open folder, which a file's folder is said from.</summary>
    public string Folder { get; set; } = string.Empty;

    /// <summary>Raised when a person chooses a list.</summary>
    public event Action<ProblemScope>? ScopeChosen;

    /// <summary>Raised when a person shows or hides a severity.</summary>
    public event Action<Severity, bool>? SeverityShown;

    /// <summary>Raised as the filter's text is typed.</summary>
    public event Action<string>? TextChanged;

    /// <summary>Raised to go to a problem.</summary>
    public event Action<ProblemRow>? ProblemChosen;

    /// <summary>Raised to put a message on the clipboard.</summary>
    public event Action<string>? CopyRequested;

    /// <summary>Raised by the bar's Hide.</summary>
    public event Action? HideRequested;

    /// <summary>Shows a list: its rows, each list's title with its count, each severity's count and whether it shows, and
    /// what an empty list says.</summary>
    public void Show(ProblemScope scope, IReadOnlyList<ProblemRow> rows, ProblemCounts file, ProblemCounts open, ProblemFilter filter, string emptyText)
    {
        showing = true;
        try
        {
            PanelTabs.Title(tabs.Tabs[0], Titled("Current File", file.Serious));
            PanelTabs.Title(tabs.Tabs[1], Titled("Open Files", open.Serious));
            tabs.Choice = (int)scope;
            ProblemCounts counts = scope == ProblemScope.CurrentFile ? file : open;
            foreach ((Severity severity, (ToggleButton toggle, TextBlock count)) in severities)
            {
                count.Text = counts.Of(severity).ToString(System.Globalization.CultureInfo.CurrentCulture);
                toggle.IsChecked = filter.Shows(severity);
            }
            object? chosen = list.SelectedItem;
            list.ItemsSource = rows;
            list.SelectedItem = chosen is ProblemRow was ? rows.FirstOrDefault(row => row == was) : null;
            empty.Say(emptyText);
            empty.IsVisible = rows.Count == 0;
        }
        finally
        {
            showing = false;
        }
    }

    /// <summary>Gives the list the keys, at its chosen row or its first problem.</summary>
    public void FocusList()
    {
        if (list.SelectedItem is null && list.ItemsSource is IReadOnlyList<ProblemRow> rows)
        {
            list.SelectedItem = rows.FirstOrDefault(row => !row.IsFile);
        }
        list.Focus();
    }

    /// <summary>A problem's menu: go to it, copy its message.</summary>
    private ContextMenu? Menu(ProblemRow row) => row.Problem is not { } problem ? null : new ContextMenu
    {
        Items =
        {
            ListMenus.Item("Go to Problem", () => ProblemChosen?.Invoke(row)),
            ListMenus.Item("Copy Message", () => CopyRequested?.Invoke(problem.Message)),
        },
    };

    private static string Titled(string name, int count) => count > 0 ? $"{name} {count}" : name;

    private void Choose()
    {
        if (list.SelectedItem is ProblemRow { IsFile: false } row)
        {
            ProblemChosen?.Invoke(row);
        }
    }

    /// <summary>A file's row (its icon, its name, its folder and its count), or a problem's (its severity's icon, its
    /// message's first line, where it is and what said it), set in from its file's.</summary>
    private static Control Row(ProblemRow row, ContextMenu? menu, string folder)
    {
        TextBlock detail = ListRow.DetailText();
        TextBlock words = new() { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        PathIcon icon = new() { Width = Sizes.IconSmall, Height = Sizes.IconSmall, Margin = new Thickness(0, 0, Gaps.Small, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(icon, Dock.Left);
        // A problem stands in from its file, as a tree's child does, where the list has files.
        DockPanel panel = new()
        {
            Height = ListRow.Height,
            Margin = new Thickness(row.Under ? Sizes.TreeIndent : 0, 0, 0, 0),
            Children = { icon, detail, words },
            ContextMenu = menu,
        };
        if (row.Problem is not { } problem)
        {
            (Geometry glyph, IBrush tint) = FileLook.File(row.Path);
            icon.Data = glyph;
            icon.Foreground = tint;
            words.Text = Path.GetFileName(row.Path);
            words.Classes.Add(StyleClasses.Strong);
            string where = Path.GetDirectoryName(row.Path) ?? string.Empty;
            string inFolder = folder.Length > 0 ? Path.GetRelativePath(folder, where) : where;
            // A file in the folder itself says no folder; one outside it its whole path.
            detail.Text = inFolder == "." ? null : inFolder.StartsWith("..", StringComparison.Ordinal) ? where : inFolder;
            Border count = Tags.Count(row.Count);
            DockPanel.SetDock(count, Dock.Right);
            panel.Children.Insert(1, count);
            Tips.Text(panel, row.Path);
            return panel;
        }
        (_, _, string key) = Severities.First(each => each.Severity == problem.Severity);
        icon.Data = Icons.Get(key);
        icon[!PathIcon.ForegroundProperty] = icon.GetResourceObservable(Underlines.BrushKey(problem.Severity)).ToBinding();
        string message = problem.Message.ReplaceLineEndings("\n");
        words.Text = message.Split('\n')[0];
        detail.Text = problem.Source is { Length: > 0 } source ? $"{source}  [{problem.Line}, {problem.Column}]" : $"[{problem.Line}, {problem.Column}]";
        Tips.Text(panel, message);
        return panel;
    }
}
