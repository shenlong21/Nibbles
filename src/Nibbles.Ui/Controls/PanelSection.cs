using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Nibbles.Ui;

/// <summary>The heading of a part of a side window that opens and closes (Source Control's staged changes, a stash): a
/// row as a tree's folder is, with the tree's chevron in the tree's place, its name, what stands at its end (a count) and
/// the buttons for all of it, which show under the pointer. A click, Enter or Space asks for it to open or close.</summary>
public sealed class PanelSection : Border
{
    public PanelSection(string title, bool open, int level = 0, Control? end = null, params Button[] actions)
    {
        Classes.Add(StyleClasses.PanelSection);
        Focusable = true;
        ToggleButton chevron = new() { Classes = { StyleClasses.TreeChevron }, IsChecked = open, IsHitTestVisible = false, Focusable = false };
        Panel slot = new()
        {
            Width = Sizes.IconTiny,
            Margin = new Thickness((level * Sizes.TreeIndent) + Insets.TreeChevron.Left, 0, Insets.TreeChevron.Right, 0),
            Children = { chevron },
        };
        DockPanel.SetDock(slot, Dock.Left);
        DockPanel line = new() { Children = { slot } };
        if (end is not null)
        {
            end.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(end, Dock.Right);
            line.Children.Add(end);
        }
        foreach (Button action in actions.Reverse())
        {
            action.Classes.Add(StyleClasses.RowAction);
            action.Margin = new Thickness(0, 0, Gaps.Tight, 0);
            DockPanel.SetDock(action, Dock.Right);
            line.Children.Add(action);
        }
        line.Children.Add(new TextBlock
        {
            Text = title,
            Margin = Insets.TreeIcon,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        Child = line;
        PointerPressed += (_, e) =>
        {
            // One of the heading's own buttons does its own thing.
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
                && (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true) is null)
            {
                Toggled?.Invoke();
            }
        };
        KeyDown += (_, e) =>
        {
            if (e.Source == this && e.Key is Key.Enter or Key.Space)
            {
                e.Handled = true;
                Toggled?.Invoke();
            }
        };
    }

    // Styled as a border is, with its class.
    protected override Type StyleKeyOverride => typeof(Border);

    /// <summary>The section was asked to open if it is closed, or to close.</summary>
    public event Action? Toggled;
}
