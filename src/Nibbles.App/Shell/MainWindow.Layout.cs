using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Nibbles.App.Docking;

namespace Nibbles.App.Shell;

/// <summary>The window arranged as the theme in place says (<see cref="ThemeLayout"/>), where the settings do not say
/// otherwise: the user's own choice wins.</summary>
internal sealed partial class MainWindow
{
    private TabsPlace tabsAt = TabsPlace.Top;

    /// <summary>Takes up what holds for as long as the theme does: where the tool windows stand, how they are switched, where
    /// the editor's tabs stand and the size of code.</summary>
    private void FollowTheme()
    {
        ThemeLayout layout = Themes.Current.Layout;
        tools.Arrange(layout.Places, settings.ToolWindowButtons switch { "Names" => true, "Icons" => false, _ => layout.NamedWindows });
        PlaceTabs(settings.EditorTabs switch { "Top" => TabsPlace.Top, "Left" => TabsPlace.Left, "Right" => TabsPlace.Right, _ => layout.EditorTabs });
        FollowEditorSettings();
    }

    /// <summary>Reset Layout: brings back the theme's places for the tool windows, over the moves made, and its sizes and open
    /// windows.</summary>
    private void ResetLayout()
    {
        tools.ResetMoves();
        OpenAsThemeSays();
    }

    /// <summary>Takes up what a theme sets once, as it is chosen: the areas' sizes and which windows are open. What is changed
    /// after that is the user's.</summary>
    private void OpenAsThemeSays()
    {
        ThemeLayout layout = Themes.Current.Layout;
        tools.SideWidth = layout.Left ?? tools.SideWidth;
        tools.RightWidth = layout.Right ?? tools.RightWidth;
        tools.BottomHeight = layout.Bottom ?? tools.BottomHeight;
        if (layout.Open.Count == 0)
        {
            return;
        }
        foreach (ToolWindow window in tools.All.Where(window => !layout.Open.Contains(window.Id)))
        {
            tools.Close(window.Id);
        }
        foreach (ToolWindow window in tools.All.Where(window => layout.Open.Contains(window.Id)))
        {
            tools.Show(window.Id);
        }
        // A terminal that opened took the keys.
        Active?.Editor.Focus();
    }

    private void PlaceTabs(TabsPlace at)
    {
        if (at == tabsAt)
        {
            return;
        }
        tabsAt = at;
        bool column = at != TabsPlace.Top;
        DockPanel.SetDock(TabStrip, at switch { TabsPlace.Left => Dock.Left, TabsPlace.Right => Dock.Right, _ => Dock.Top });
        DockPanel.SetDock(AllTabs, column ? Dock.Bottom : Dock.Right);
        Tabs.Classes.Set(StyleClasses.Column, column);
        Orientation along = column ? Orientation.Vertical : Orientation.Horizontal;
        Tabs.ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = along });
        ScrollViewer.SetHorizontalScrollBarVisibility(Tabs, column ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Hidden);
        ScrollViewer.SetVerticalScrollBarVisibility(Tabs, column ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled);
    }
}
