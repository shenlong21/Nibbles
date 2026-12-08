using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.App.Docking;

/// <summary>The side panel's window, as Passenger's ToolPane: its header (the window's title, its own buttons and Hide at the end)
/// over its view. The header is a <see cref="ToolbarRow"/>: the buttons keep their room and the title gives way, down to a
/// few letters and its ellipsis. Each window's view is put in the first time it shows and kept, shown while its window is.</summary>
internal sealed class ToolPane : DockPanel
{
    private readonly TextBlock title = new()
    {
        Classes = { StyleClasses.PaneTitle },
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
        [ShrinkingRow.LeastProperty] = Sizes.TitleLeast,
        [ShrinkingRow.GivesWayLastProperty] = true,
    };

    private readonly Panel actions = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Panel views = new();

    public ToolPane()
    {
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Panel).ToBinding();
        StackPanel end = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = Gaps.Hair,
            Margin = Insets.PanelActions,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { actions, ToolButtons.Glyph(IconKeys.Minimize, "Hide", () => HideRequested?.Invoke()) },
        };
        SetDock(end, Dock.Right);
        ToolbarRow header = new()
        {
            Children = { end, new ShrinkingRow { VerticalAlignment = VerticalAlignment.Center, Children = { title } } },
        };
        header.Bind(HeightProperty, header.GetResourceObservable(ResourceKeys.HeaderHeight));
        title.Bind(MarginProperty, title.GetResourceObservable(ResourceKeys.ToolTitle));
        SetDock(header, Dock.Top);
        Children.Add(header);
        Children.Add(new Panel { Children = { views, new ThemeBackdrop(BackdropPlaces.ToolWindows) } });
    }

    /// <summary>The header's Hide was pressed.</summary>
    public event Action? HideRequested;

    /// <summary>The window shown, if any.</summary>
    public ToolWindow? Window { get; private set; }

    public void Show(ToolWindow window)
    {
        Window = window;
        title.Text = window.Title;
        Hold(actions, window.HeaderActions, alone: true);
        actions.IsVisible = window.HeaderActions is not null;
        Hold(views, window.View, alone: false);
        foreach (Control shown in views.Children)
        {
            shown.IsVisible = shown == window.View;
        }
    }

    /// <summary>Puts a window's part in a panel of this pane, out of the pane it was in before a theme moved its window.</summary>
    private static void Hold(Panel panel, Control? part, bool alone)
    {
        if (alone && !(panel.Children is [var held] && held == part))
        {
            panel.Children.Clear();
        }
        if (part is null || part.Parent == panel)
        {
            return;
        }
        (part.Parent as Panel)?.Children.Remove(part);
        panel.Children.Add(part);
    }
}
