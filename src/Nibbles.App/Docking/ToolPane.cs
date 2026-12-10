using Avalonia;
using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>One place's pane, as Passenger's ToolPane, in every one of the six places: the window's header (a
/// <see cref="ToolHeader"/>: its title, its own buttons, ⋮ Options and Hide) over its view. A bottom window's view brings its
/// own header, so the pane hides its own then. Each window's view is put in the first time it shows and kept, shown while its
/// window is. The pane has the <c>toolWindow</c> class, which shows the header's mark while the keys are inside it.</summary>
internal sealed class ToolPane : DockPanel
{
    private readonly Panel views = new();

    public ToolPane()
    {
        Classes.Add(StyleClasses.ToolWindow);
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Panel).ToBinding();
        Header = new ToolHeader { ShowsOptions = true };
        SetDock(Header, Dock.Top);
        Children.Add(Header);
        Children.Add(new Panel { Children = { views, new ThemeBackdrop(BackdropPlaces.ToolWindows) } });
    }

    /// <summary>The pane's own header, which a bottom window's view does without.</summary>
    public ToolHeader Header { get; }

    /// <summary>The window shown, if any.</summary>
    public ToolWindow? Window { get; private set; }

    public void Show(ToolWindow window)
    {
        Window = window;
        Header.Title = window.Title;
        Header.SetButtons(window.HeaderActions is null ? [] : [window.HeaderActions]);
        Header.IsVisible = window.View is not BottomView;
        Keep(window.View);
        foreach (Control shown in views.Children)
        {
            shown.IsVisible = shown == window.View;
        }
    }

    /// <summary>Puts a window's view in this pane, out of the pane it was in before its window moved.</summary>
    public void Keep(Control? view)
    {
        if (view is null || view.Parent == views)
        {
            return;
        }
        (view.Parent as Panel)?.Children.Remove(view);
        views.Children.Add(view);
    }
}
