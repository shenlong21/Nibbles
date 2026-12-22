using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>A tool window's row of tabs (Problems' lists, the terminal's shells), in the one look every such tab has, as
/// Passenger's ToolTabs: its name in the text's colour, a band under the pointer and the hand, the open one underlined by
/// the chosen mark; one that closes has a × on the open tab and the one under the pointer, and a middle click closes it.
/// One tab is open at a time, and a press on the open one leaves it open. Where the tabs have less room than their names,
/// they give way from the last one back, each to a few letters and the ellipsis, so none stands under what is beside them.
/// An editor's tab is the tab bar's, not one of these. A rule test fails a tab made anywhere else.</summary>
public sealed class PanelTabs : ShrinkingRow
{
    private readonly List<ToggleButton> tabs = [];

    public PanelTabs()
    {
        VerticalAlignment = VerticalAlignment.Center;
        // Where not even the shortened names have room, they are cut at the row's edge.
        ClipToBounds = true;
    }

    /// <summary>Raised when a person opens a tab, with the tab.</summary>
    public event Action<ToggleButton>? Chosen;

    /// <summary>The tabs, in their order.</summary>
    public IReadOnlyList<ToggleButton> Tabs => tabs;

    /// <summary>A tab's place, -1 for one not here.</summary>
    public int IndexOf(ToggleButton tab) => tabs.IndexOf(tab);

    /// <summary>The open tab's place, -1 for none; setting it opens that tab without raising <see cref="Chosen"/>.</summary>
    public int Choice
    {
        get => tabs.FindIndex(tab => tab.IsChecked == true);
        set
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].IsChecked = i == value;
            }
        }
    }

    /// <summary>Adds a tab named <paramref name="title"/> at <paramref name="at"/> (the end by default), closed; with
    /// <paramref name="close"/>, a × that runs it.</summary>
    public ToggleButton Add(string title, Action? close = null, string closeTip = "Close", int at = -1)
    {
        TextBlock name = new() { Text = title, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        DockPanel inside = new() { Margin = Insets.PanelTab, Children = { name } };
        ChoiceToggle tab = new()
        {
            Classes = { StyleClasses.PanelTab },
            [LeastProperty] = Sizes.PanelTabLeast,
            Content = new Panel { Children = { inside, new Border { Classes = { StyleClasses.ChosenMark, StyleClasses.Foot } } } },
        };
        if (close is not null)
        {
            Button button = ToolButtons.Small(IconKeys.Close, closeTip, close);
            button.Classes.Add(StyleClasses.TabClose);
            button.Margin = new Thickness(Gaps.Small, 0, 0, 0);
            DockPanel.SetDock(button, Dock.Right);
            inside.Children.Insert(0, button);
            // Heard before the toggle, which takes no press but the left button's.
            tab.AddHandler(PointerPressedEvent, (_, e) =>
            {
                if (e.GetCurrentPoint(tab).Properties.IsMiddleButtonPressed)
                {
                    close();
                    e.Handled = true;
                }
            }, RoutingStrategies.Tunnel);
        }
        tab.Click += (_, _) =>
        {
            Open(tab);
            Chosen?.Invoke(tab);
        };
        at = at < 0 || at > tabs.Count ? tabs.Count : at;
        tabs.Insert(at, tab);
        Children.Insert(at, tab);
        return tab;
    }

    /// <summary>Takes a tab out.</summary>
    public void Remove(ToggleButton tab)
    {
        tabs.Remove(tab);
        Children.Remove(tab);
    }

    /// <summary>Opens a tab, closing the one that was, without raising <see cref="Chosen"/>.</summary>
    public void Open(ToggleButton tab)
    {
        foreach (ToggleButton each in tabs)
        {
            each.IsChecked = each == tab;
        }
    }

    /// <summary>Names a tab anew ("Open Files 3").</summary>
    public static void Title(ToggleButton tab, string title)
    {
        if (tab.Content is Panel { Children: [DockPanel inside, ..] } && inside.Children.OfType<TextBlock>().FirstOrDefault() is { } name)
        {
            name.Text = title;
        }
    }

    /// <summary>A toggle a press opens and never closes: the open tab stays open.</summary>
    private sealed class ChoiceToggle : ToggleButton
    {
        protected override Type StyleKeyOverride => typeof(ToggleButton);

        protected override void Toggle()
        {
            if (IsChecked != true)
            {
                IsChecked = true;
            }
        }
    }
}
