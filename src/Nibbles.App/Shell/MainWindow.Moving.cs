using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App.Editors;

using Nibbles.App.Terminals;

namespace Nibbles.App.Shell;

/// <summary>Terminals that move between the bottom panel and the editor's tabs, dragged or by their menu.</summary>
internal sealed partial class MainWindow
{
    private const double BandHeight = 90;

    private TerminalTab? draggedTab;

    private void StartMoving()
    {
        Terminals.MoveRequested += MoveToEditor;
        Terminals.Dragged += (handle, e, ended) =>
        {
            Rect zone = ZoneOf(EditorArea);
            bool over = e is not null && zone.Contains(e.GetPosition(this));
            ShowDropHint(over && !ended ? zone : null);
            if (ended && over)
            {
                MoveToEditor(handle);
            }
        };

        // A terminal in the tab bar is dragged back down by its tab.
        Draggable.Attach(Tabs,
            e =>
            {
                draggedTab = TabAt(e.Source) as TerminalTab;
                return draggedTab is not null;
            },
            e => ShowDropHint(PanelZone().Contains(e.GetPosition(this)) ? PanelZone() : null),
            e =>
            {
                ShowDropHint(null);
                if (e is not null && draggedTab is { } tab && PanelZone().Contains(e.GetPosition(this)))
                {
                    MoveToPanel(tab);
                }
                draggedTab = null;
            });
        Tabs.AddHandler(ContextRequestedEvent, OnTabContext, RoutingStrategies.Bubble);
    }

    private static ITab? TabAt(object? source) =>
        (source as Visual)?.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault()?.DataContext as ITab;

    private void OnTabContext(object? sender, ContextRequestedEventArgs e)
    {
        if (TabAt(e.Source) is not TerminalTab tab)
        {
            return;
        }
        e.Handled = true;
        MenuItem move = new() { Header = "Move to Terminal Panel" };
        move.Click += (_, _) => MoveToPanel(tab);
        MenuItem close = new() { Header = "Close" };
        close.Click += (_, _) => tabBar.Close(tab);
        new ContextMenu { Items = { move, close } }.Open((Control)e.Source!);
    }

    private Rect ZoneOf(Control control) => new(control.TranslatePoint(default, this) ?? default, control.Bounds.Size);

    /// <summary>Where a terminal is let go to return to the panel: the panel, or where it will be.</summary>
    private Rect PanelZone()
    {
        if (Terminals.IsVisible)
        {
            return ZoneOf(Terminals);
        }
        Rect editor = ZoneOf(EditorArea);
        return new Rect(editor.X, editor.Bottom - BandHeight, editor.Width, BandHeight);
    }

    private void ShowDropHint(Rect? zone)
    {
        DropHint.IsVisible = zone is not null;
        if (zone is { } at && Work.TranslatePoint(default, this) is { } origin)
        {
            DropHint.Margin = new Thickness(at.X - origin.X, at.Y - origin.Y, 0, 0);
            DropHint.Width = at.Width;
            DropHint.Height = at.Height;
        }
    }

    private void MoveToEditor(TerminalHandle handle)
    {
        Terminals.Detach(handle);
        TerminalTab tab = new(handle);
        tab.CopyRequested += connections.CopySecret;
        handle.CloseRequested = () => tabBar.Close(tab);
        tabBar.Show(tab);
    }

    private void MoveToPanel(TerminalTab tab, bool show = true)
    {
        tabBar.Remove(tab);
        tab.Release();
        if (show)
        {
            terminal.Show(true);
        }
        Terminals.Adopt(tab.Handle);
    }

}
