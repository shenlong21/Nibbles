using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.App.Docking;

/// <summary>The side panel's window, as Passenger's ToolPane: its header (the window's title, its own buttons at the end)
/// over its view. Each window's view is put in the first time it shows and kept, shown while its window is.</summary>
internal sealed class ToolPane : DockPanel
{
    private readonly TextBlock title = new()
    {
        Classes = { StyleClasses.PaneTitle },
        Margin = Insets.ToolTitle,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
    };

    private readonly ContentControl actions = new() { Margin = Insets.PanelActions, VerticalAlignment = VerticalAlignment.Center };
    private readonly Panel views = new();

    public ToolPane()
    {
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Panel).ToBinding();
        DockPanel header = new() { Height = Sizes.Header };
        SetDock(actions, Dock.Right);
        header.Children.Add(actions);
        header.Children.Add(title);
        SetDock(header, Dock.Top);
        Children.Add(header);
        Children.Add(views);
    }

    /// <summary>The window shown, if any.</summary>
    public ToolWindow? Window { get; private set; }

    public void Show(ToolWindow window)
    {
        Window = window;
        title.Text = window.Title;
        actions.Content = window.HeaderActions;
        actions.IsVisible = window.HeaderActions is not null;
        if (window.View is { } view && !views.Children.Contains(view))
        {
            views.Children.Add(view);
        }
        foreach (Control shown in views.Children)
        {
            shown.IsVisible = shown == window.View;
        }
    }
}
