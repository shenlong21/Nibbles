using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Nibbles.Core.Preferences;

namespace Nibbles.Ui;

/// <summary>An options window's body, as Passenger's Settings: under a search box the pages as a tree, at the right the
/// chosen page's name and its rows, each made from a setting's declaration (<see cref="SettingEditors"/>, <see
/// cref="FormRows.Setting"/>). A search keeps the pages with a row that matches and shows only those rows; where none does,
/// the tree gives way to an empty state. A change is made in the settings object at once and said through
/// <see cref="Changed"/>; a row changed from its default has a link that puts the default back; a row another setting turns
/// off is greyed and says why.</summary>
public sealed class OptionPages<T> : Grid where T : class, new()
{
    private const string SearchName = "Search settings";
    private const string SearchPlaceholder = "Search settings";
    private const string NothingWords = "No settings match";

    private readonly SettingsPages pages;
    private readonly DeclaredSettings<T> declared;
    private readonly T settings;
    private readonly TextBox search = SearchBox.Of(SearchName, SearchPlaceholder);
    private readonly ListBox tree = new() { Classes = { StyleClasses.Rows }, Background = Brushes.Transparent };
    private readonly TextBlock heading = new() { Classes = { StyleClasses.PaneTitle } };
    private readonly StackPanel rows = new() { Spacing = Gaps.Wide };
    private readonly ScrollViewer scroller;
    private readonly EmptyState nothing = new() { IsVisible = false };
    private readonly Dictionary<EditorConfigOver, IReadOnlyList<string>> said = [];
    private readonly List<(Setting<T> Setting, OptionRow Row)> shown = [];
    private List<string> listed = [];
    private SettingsKept<T> kept;
    private bool filling;

    /// <summary>The setting whose row here is making a change now: it shows it already.</summary>
    private Setting<T>? editing;

    public OptionPages(SettingsPages pages, DeclaredSettings<T> declared, T settings)
    {
        this.pages = pages;
        this.declared = declared;
        this.settings = settings;
        kept = SettingsSearch.Keep(pages, declared.All, null);
        scroller = new ScrollViewer { Content = new Border { Padding = Insets.Page, Child = rows } };

        ColumnDefinitions.Add(new ColumnDefinition(Sizes.PagesColumn, GridUnitType.Pixel));
        ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        search.Margin = Insets.Normal;
        DockPanel.SetDock(search, Dock.Top);
        DockPanel left = new() { Children = { search, tree } };
        Children.Add(left);

        Border line = new() { Width = Hairlines.Width };
        line[!Border.BackgroundProperty] = line.GetResourceObservable(BrushKeys.BorderLine).ToBinding();
        SetColumn(line, 1);
        Children.Add(line);

        heading.Margin = new Thickness(Insets.Page.Left, Insets.Page.Top, Insets.Page.Right, 0);
        DockPanel.SetDock(heading, Dock.Top);
        DockPanel right = new() { Children = { heading, scroller } };
        SetColumn(right, 2);
        Children.Add(right);

        nothing.Say(NothingWords);
        SetColumn(nothing, 0);
        SetColumnSpan(nothing, 3);
        Children.Add(nothing);

        ListKeys.Search(search, tree, Searched);
        tree.SelectionChanged += (_, _) => Chosen();
        FillTree(pages.Tree().Select(p => p.Page.Id).FirstOrDefault());
    }

    /// <summary>The family Nibbles carries, listed first in a font setting's list.</summary>
    public string? CarriedFont { get; set; }

    /// <summary>Raised after a setting is changed in the window or put back to its default.</summary>
    public event Action<Setting<T>>? Changed;

    /// <summary>The words typed in the search box; setting it searches.</summary>
    public string Query
    {
        get => search.Text ?? string.Empty;
        set => search.Text = value;
    }

    /// <summary>The id of the chosen page, or null while nothing matches.</summary>
    public string? Page { get; private set; }

    /// <summary>The ids of the pages the tree lists, in order.</summary>
    public IReadOnlyList<string> Listed => listed;

    /// <summary>The labels of the rows shown, in order.</summary>
    public IReadOnlyList<string> Shown => [.. shown.Select(s => s.Row.Label.Text ?? string.Empty)];

    /// <summary>Whether the window says that no setting matches the search.</summary>
    public bool IsNothing => nothing.IsVisible;

    /// <summary>The row shown for a setting, or null where it is not on the chosen page.</summary>
    public OptionRow? RowOf(Setting<T> setting) => shown.Where(s => s.Setting == setting).Select(s => s.Row).FirstOrDefault();

    /// <summary>The search box, so a host may focus it.</summary>
    public TextBox SearchField => search;

    /// <summary>Chooses a page, and brings the row of <paramref name="setting"/> into view with its editor focused. Clears a
    /// search that keeps neither.</summary>
    public void Show(string page, Setting<T>? setting = null)
    {
        if (!kept.Pages.Contains(page) || (setting is not null && !kept.Settings.Contains(setting)))
        {
            // Clearing it keeps every page again.
            search.Text = string.Empty;
            FillTree(page);
        }
        else
        {
            Select(page);
        }
        if (setting is not null && RowOf(setting) is { } row)
        {
            Dispatcher.UIThread.Post(() =>
            {
                row.BringIntoView();
                row.Editor.Focus();
            });
        }
    }

    /// <summary>Says what a folder's files set over the rows an <see cref="EditorConfigOver"/> belongs to, a line each.</summary>
    public void SayOver(EditorConfigOver over, IReadOnlyList<string> lines)
    {
        said[over] = lines;
        foreach ((Setting<T> setting, OptionRow row) in shown.Where(s => s.Setting.Row?.Over == over))
        {
            row.SayOver(lines);
        }
    }

    /// <summary>Shows a setting again that was changed elsewhere: its open row takes the value, and every row is greyed or
    /// not as the settings hold now. Nothing is said through <see cref="Changed"/> and no keys are taken. The row that made
    /// the change, and a row whose text the person is in, are left as they are, so typing is not undone.</summary>
    public void Follow(Setting<T> setting)
    {
        int at = shown.FindIndex(s => s.Setting == setting);
        if (at >= 0 && setting != editing)
        {
            OptionRow old = shown[at].Row;
            bool keys = old.IsKeyboardFocusWithin;
            if (!(keys && TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is TextBox))
            {
                OptionRow row = RowFor(setting);
                rows.Children[rows.Children.IndexOf(old)] = row;
                shown[at] = (setting, row);
                if (keys)
                {
                    // Once it is laid out, the new editor has the keys the old one had.
                    Dispatcher.UIThread.Post(() => row.Editor.Focus());
                }
            }
        }
        Refresh();
    }

    private void Searched()
    {
        kept = SettingsSearch.Keep(pages, declared.All, search.Text);
        FillTree(Page is { } current && kept.Pages.Contains(current) && kept.Settings.Any(s => s.Row!.Page == current) ? current : kept.First(pages));
    }

    /// <summary>Lists the kept pages and chooses <paramref name="choose"/> (or the first), or says that nothing matches.</summary>
    private void FillTree(string? choose)
    {
        nothing.IsVisible = kept.Nothing;
        tree.IsVisible = !kept.Nothing;
        heading.IsVisible = !kept.Nothing;
        scroller.IsVisible = !kept.Nothing;
        listed = [.. pages.Tree().Where(p => kept.Pages.Contains(p.Page.Id)).Select(p => p.Page.Id)];
        filling = true;
        tree.ItemsSource = pages.Tree().Where(p => kept.Pages.Contains(p.Page.Id))
            .Select(p => ListRow.Tree(null, null, null, p.Page.Name, level: p.Depth)).ToList();
        filling = false;
        if (listed.Count == 0)
        {
            Page = null;
            shown.Clear();
            rows.Children.Clear();
            return;
        }
        Select(choose is not null && listed.Contains(choose) ? choose : listed[0]);
    }

    private void Select(string page)
    {
        int at = listed.IndexOf(page);
        if (tree.SelectedIndex != at)
        {
            tree.SelectedIndex = at;
        }
        else
        {
            ShowRows(page);
        }
    }

    private void Chosen()
    {
        if (!filling && tree.SelectedIndex is >= 0 and var at && at < listed.Count)
        {
            ShowRows(listed[at]);
        }
    }

    /// <summary>Builds the rows of a page: those kept by the search, or links to the pages under it where it has none.</summary>
    private void ShowRows(string page)
    {
        Page = page;
        heading.Text = pages.PathOf(page);
        rows.Children.Clear();
        shown.Clear();
        foreach (Setting<T> setting in kept.Settings.Where(s => s.Row!.Page == page))
        {
            OptionRow row = RowFor(setting);
            rows.Children.Add(row);
            shown.Add((setting, row));
        }
        if (shown.Count == 0)
        {
            foreach (SettingsPage below in pages.Under(page).Where(p => kept.Pages.Contains(p.Id)))
            {
                Button link = Buttons.Link(below.Name, () => Show(below.Id));
                link.HorizontalAlignment = HorizontalAlignment.Left;
                rows.Children.Add(link);
            }
        }
        Refresh();
        scroller.ScrollToHome();
    }

    /// <summary>A setting's row, showing the value it has now.</summary>
    private OptionRow RowFor(Setting<T> setting)
    {
        OptionRow row = FormRows.Setting(setting.Row!.Label, SettingEditors.For(setting, settings, () => Edited(setting), CarriedFont), setting.Row.NoteShown);
        row.ResetRequested += () => PutBack(setting);
        if (setting.Row.Over is { } over && said.TryGetValue(over, out IReadOnlyList<string>? lines))
        {
            row.SayOver(lines);
        }
        return row;
    }

    private void Edited(Setting<T> setting)
    {
        editing = setting;
        try
        {
            Changed?.Invoke(setting);
        }
        finally
        {
            editing = null;
        }
        Refresh();
    }

    private void PutBack(Setting<T> setting)
    {
        setting.Reset(settings);
        Changed?.Invoke(setting);
        // The editor shows the value again from the setting.
        if (Page is { } page)
        {
            ShowRows(page);
        }
    }

    /// <summary>Reads again what each row shows beside its editor: why it is off and whether it has a default to go back to
    /// (one change may turn another row off).</summary>
    private void Refresh()
    {
        foreach ((Setting<T> setting, OptionRow row) in shown)
        {
            row.TurnOff(setting.When?.Off(settings));
            row.ShowReset(!setting.IsDefault(settings));
        }
    }
}
