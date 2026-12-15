using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;

namespace Nibbles.Ui;

/// <summary>Every menu's items, made one way wherever a menu opens (the window's menu, a list's right-click menu, a
/// widget's): an item with its keys shown at its end, one turning something on or off (ticked while it is on), a submenu,
/// and the items of a list's row that do what its keys do (<see cref="ListKeys"/>). Its words go in a text block, so an
/// underscore in a name is shown and not taken for an access key. A value among several is a <see cref="MenuChoice"/>.</summary>
public static class ListMenus
{
    /// <summary>An item, greyed while it cannot run; with <paramref name="keys"/>, those keys shown at its end. The keys are
    /// shown only: the window or the list hears them itself. A greyed item says <paramref name="why"/> in its tip, shown while it
    /// is greyed.</summary>
    public static MenuItem Item(string header, Action run, string? keys = null, bool enabled = true, string? why = null)
    {
        MenuItem item = new() { Header = Words(header, keys), IsEnabled = enabled };
        AutomationProperties.SetName(item, header);
        if (!enabled && why is not null)
        {
            Tips.Text(item, why);
            ToolTip.SetShowOnDisabled(item, true);
        }
        item.Click += (_, _) => run();
        return item;
    }

    /// <summary>What F2 does on a list's row, in the list's words for it.</summary>
    public static MenuItem Edit(string header, Action run) => Item(header, run, ListKeys.EditKeys);

    /// <summary>What Delete does on a list's row, in the list's words for it.</summary>
    public static MenuItem Remove(string header, Action run) => Item(header, run, ListKeys.RemoveKeys);

    /// <summary>An item turning something on or off, ticked while it is on.</summary>
    public static MenuItem Toggle(string header, bool on, Action run, string? keys = null)
    {
        MenuItem item = Item(header, run, keys);
        item.ToggleType = MenuItemToggleType.CheckBox;
        item.IsChecked = on;
        return item;
    }

    /// <summary>A submenu of items, a separator where an item is null.</summary>
    public static MenuItem Sub(string header, params IEnumerable<Control?> items)
    {
        MenuItem menu = new() { Header = Words(header) };
        AutomationProperties.SetName(menu, header);
        foreach (Control? item in items)
        {
            menu.Items.Add(item ?? new Separator());
        }
        return menu;
    }

    /// <summary>An item's words, and its keys at its end, dimmed at the caption's size.</summary>
    internal static Control Words(string header, string? keys = null)
    {
        TextBlock words = new() { Text = header };
        if (keys is null)
        {
            return words;
        }
        TextBlock shown = new() { Text = keys, Opacity = Fades.Dim, Classes = { StyleClasses.Caption }, Margin = new Thickness(Gaps.Page, 0, 0, 0) };
        DockPanel.SetDock(shown, Dock.Right);
        return new DockPanel { MinWidth = Sizes.MenuItem, Children = { shown, words } };
    }
}

/// <summary>A menu's item for one value among several (a branch, a line ending, a tab): the current value ticked and still
/// enabled, so it reads as the one in force; choosing it again changes nothing.</summary>
public static class MenuChoice
{
    public static MenuItem Of(string header, bool current, Action choose)
    {
        MenuItem item = new() { Header = ListMenus.Words(header), ToggleType = MenuItemToggleType.Radio, IsChecked = current };
        AutomationProperties.SetName(item, header);
        item.Click += (_, _) =>
        {
            if (!current)
            {
                choose();
            }
        };
        return item;
    }
}
