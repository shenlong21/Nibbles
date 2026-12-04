using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;

namespace Nibbles.Ui;

/// <summary>The tabs along a panel's bar that choose which of its lists it shows (Problems' Current File and Open Files), as
/// Passenger's: each its title with its count, the chosen one marked along its foot as an editor's tab is. A click or the
/// arrow keys choose; <see cref="Chosen"/> says which.</summary>
public sealed class PanelTabs : ListBox
{
    private readonly ObservableCollection<Tab> tabs = [];
    private bool setting;

    public PanelTabs()
    {
        Classes.Add(StyleClasses.PanelTabs);
        VerticalAlignment = VerticalAlignment.Center;
        ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal });
        // Made by a template, so each tab's words and mark stand in its row, where the styles find them.
        ItemTemplate = new FuncDataTemplate<Tab>((tab, _) =>
        {
            TextBlock words = new() { VerticalAlignment = VerticalAlignment.Center, Text = tab?.Title };
            if (tab is not null)
            {
                tab.Changed += () => words.Text = tab.Title;
            }
            return new Panel { Children = { words, new Border { Classes = { StyleClasses.ChosenMark, StyleClasses.Foot } } } };
        });
        ItemsSource = tabs;
        SelectionChanged += (_, _) =>
        {
            if (!setting && SelectedIndex >= 0)
            {
                Chosen?.Invoke(SelectedIndex);
            }
        };
    }

    protected override Type StyleKeyOverride => typeof(ListBox);

    /// <summary>Raised with a tab's place when a person chooses it.</summary>
    public event Action<int>? Chosen;

    /// <summary>Adds a tab.</summary>
    public void Add(string title) => tabs.Add(new Tab { Title = title });

    /// <summary>A tab's title, its count with it ("Open Files 3").</summary>
    public void Title(int index, string title) => tabs[index].Title = title;

    /// <summary>The tab shown chosen, without raising <see cref="Chosen"/>.</summary>
    public int Choice
    {
        get => SelectedIndex;
        set
        {
            setting = true;
            try
            {
                SelectedIndex = value;
            }
            finally
            {
                setting = false;
            }
        }
    }

    /// <summary>A tab: its title, which its words follow.</summary>
    private sealed class Tab
    {
        private string title = string.Empty;

        public event Action? Changed;

        public string Title
        {
            get => title;
            set
            {
                if (title != value)
                {
                    title = value;
                    Changed?.Invoke();
                }
            }
        }
    }
}
