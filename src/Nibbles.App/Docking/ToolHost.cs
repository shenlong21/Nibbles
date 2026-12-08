using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>The window's tool windows, as Passenger's DockHost on a smaller scale: each declared once (<see cref="Add"/>),
/// its button put on the <see cref="Stripe"/>. A side one is shown in the side panel's <see cref="ToolPane"/>, a bottom one
/// in the panel under the editor, one of each at a time. It shows, hides and switches them, and keeps each panel's size
/// while it is away. Neither panel takes the editor's own room (<see cref="Sizes.EditorShare"/>): dragged, restored or the
/// window made smaller, it stops short of that. The window holds no tool window's view, title or buttons itself.</summary>
internal sealed class ToolHost
{
    private readonly Stripe stripe;
    private readonly ToolPane pane;
    private readonly Grid body;
    private readonly Grid work;
    private readonly ColumnDefinition column;
    private readonly Control splitter;
    private readonly Panel bottomArea;
    private readonly Control bottomSplitter;
    private readonly RowDefinition bottomGap;
    private readonly RowDefinition bottomRow;
    private readonly Dictionary<string, ToolWindow> windows = [];
    private ToolWindow? chosen;
    private GridLength width = new(Sizes.SidePanel);
    private GridLength height = new(Sizes.PanelFirst);

    /// <param name="stripe">The stripe the buttons go on.</param>
    /// <param name="pane">The side panel.</param>
    /// <param name="body">The stripe, the side panel, its splitter and the work area, in that order of columns.</param>
    /// <param name="splitter">The side panel's splitter.</param>
    /// <param name="bottomArea">The panel under the editor, which holds the bottom windows' views.</param>
    /// <param name="bottomSplitter">The splitter over it.</param>
    /// <param name="work">The work area: the editor, the bottom splitter and the panel, in that order of rows.</param>
    public ToolHost(Stripe stripe, ToolPane pane, Grid body, Control splitter, Panel bottomArea, Control bottomSplitter, Grid work)
    {
        this.stripe = stripe;
        this.pane = pane;
        this.body = body;
        this.work = work;
        column = body.ColumnDefinitions[1];
        this.splitter = splitter;
        this.bottomArea = bottomArea;
        this.bottomSplitter = bottomSplitter;
        bottomGap = work.RowDefinitions[1];
        bottomRow = work.RowDefinitions[2];
        column.Width = width;
        column.MinWidth = Sizes.SideLeast;
        column.MaxWidth = Sizes.SideMost;
        body.SizeChanged += (_, _) => Fit();
        work.SizeChanged += (_, _) => Fit();
        // The header's Hide puts the side window away as its stripe button does.
        pane.HideRequested += () =>
        {
            if (chosen is not null)
            {
                Toggle(chosen.Id);
            }
        };
        ShowBottom(null);
    }

    public ToolWindow this[string id] => windows[id];

    /// <summary>Every window, in the order they were declared.</summary>
    public IEnumerable<ToolWindow> All => windows.Values;

    /// <summary>Declares a window: its stripe button shows or hides it.</summary>
    public void Add(ToolWindow window)
    {
        if (window.Place == ToolPlace.Side && window.View is not PanelView)
        {
            throw new InvalidOperationException($"{window.Title}: a side window's view is a PanelView (docs/side-panels.md).");
        }
        if (window.Place == ToolPlace.Bottom && window.View is not BottomView)
        {
            throw new InvalidOperationException($"{window.Title}: a bottom window's view is a BottomView (docs/side-panels.md).");
        }
        windows.Add(window.Id, window);
        stripe.Add(window, () => Toggle(window.Id));
        if (window.Place == ToolPlace.Bottom && window.View is { } view)
        {
            view.IsVisible = false;
            if (!bottomArea.Children.Contains(view))
            {
                bottomArea.Children.Add(view);
            }
        }
    }

    /// <summary>Whether the side panel shows.</summary>
    public bool SideShown => pane.IsVisible;

    /// <summary>The side panel's width: as it is, or as it was while it is away.</summary>
    public double SideWidth
    {
        get => pane.IsVisible ? column.Width.Value : width.Value;
        set
        {
            width = new GridLength(Math.Clamp(value, Sizes.SideLeast, Sizes.SideMost));
            if (pane.IsVisible)
            {
                column.Width = width;
            }
        }
    }

    /// <summary>The bottom window shown, if any.</summary>
    public ToolWindow? Bottom { get; private set; }

    /// <summary>Whether a window shows: a side one chosen in the side panel while it shows, a bottom one in the panel.</summary>
    public bool IsShown(string id) => windows[id] is var window && (window.Place == ToolPlace.Bottom ? Bottom == window : SideShown && chosen == window);

    /// <summary>The bottom panel's height: as it is while shown, as it will come back while hidden.</summary>
    public double BottomHeight
    {
        get => Bottom is not null ? bottomRow.Height.Value : height.Value;
        set
        {
            height = new GridLength(Math.Clamp(value, Sizes.PanelLeast, Sizes.PanelMost));
            if (Bottom is not null)
            {
                bottomRow.Height = height;
            }
        }
    }

    /// <summary>The height the bottom panel had before it was maximised, while it is.</summary>
    private double? before;

    /// <summary>Whether the bottom panel is as tall as the window lets it be.</summary>
    public bool Maximised => before is not null && Bottom is not null;

    /// <summary>Makes the bottom panel as tall as the window lets it be, or puts it back.</summary>
    public void ToggleMaximised()
    {
        if (before is { } was)
        {
            before = null;
            BottomHeight = was;
        }
        else if (Bottom is not null)
        {
            before = BottomHeight;
            BottomHeight = Sizes.PanelMost;
        }
    }

    /// <summary>What Hide All Panels put away, to bring back.</summary>
    private (bool Side, string? Bottom)? away;

    /// <summary>Puts every panel away, leaving the editor; again, brings back what was there.</summary>
    public void ToggleAll()
    {
        if (SideShown || Bottom is not null)
        {
            away = (SideShown, Bottom?.Id);
            ShowSide(false);
            ShowBottom(null);
        }
        else
        {
            ShowSide(away?.Side ?? true);
            if (away?.Bottom is { } id)
            {
                Show(id);
            }
        }
    }

    /// <summary>A stripe button's press or a window's keys: a window that shows is put away, one that does not is brought
    /// into view (a side window chosen in place of the one there, a bottom one in place of the one there).</summary>
    public void Toggle(string id)
    {
        ToolWindow window = windows[id];
        if (IsShown(id))
        {
            if (window.Place == ToolPlace.Bottom)
            {
                ShowBottom(null);
            }
            else
            {
                ShowSide(false);
            }
            window.Hidden?.Invoke();
        }
        else
        {
            Show(id);
        }
    }

    /// <summary>Brings a window into view, leaving it there if it already is, and does what it does when it comes (a bottom
    /// one each time, which gives it the keys).</summary>
    public void Show(string id)
    {
        ToolWindow window = windows[id];
        if (window.Place == ToolPlace.Bottom)
        {
            ShowBottom(window);
        }
        else if (chosen != window || !pane.IsVisible)
        {
            chosen = window;
            ShowSide(true);
            pane.Show(window);
        }
        else
        {
            return;
        }
        window.Shown?.Invoke();
    }

    /// <summary>Puts a bottom window in the panel without what it does when it comes (a controller that shows its own
    /// window), or hides it.</summary>
    public void Place(string id, bool shown)
    {
        ToolWindow window = windows[id];
        if (shown)
        {
            ShowBottom(window);
        }
        else if (Bottom == window)
        {
            ShowBottom(null);
        }
    }

    /// <summary>Shows or hides the side panel, keeping its width while it is away.</summary>
    public void ShowSide(bool shown)
    {
        if (!shown && pane.IsVisible)
        {
            width = column.Width;
        }
        column.Width = shown ? width : new GridLength(0);
        // Dragged no narrower than its views can be laid out in, nor wider than a saved width is kept to.
        column.MinWidth = shown ? Sizes.SideLeast : 0;
        pane.IsVisible = shown;
        splitter.IsVisible = shown;
        Fit();
        foreach (ToolWindow window in windows.Values.Where(window => window.Place == ToolPlace.Side))
        {
            // Nothing is picked out while the panel is away.
            stripe.Press(window.Id, shown && window == chosen);
        }
    }

    /// <summary>The most each panel that shows may be, for the room there is now. The size it was given is kept, so a
    /// larger window brings it back.</summary>
    private void Fit()
    {
        double across = body.Bounds.Width - stripe.Bounds.Width;
        double down = work.Bounds.Height - bottomGap.Height.Value;
        // Before the first layout there is no room to measure against: the sizes are fitted once there is.
        column.MaxWidth = !pane.IsVisible ? double.PositiveInfinity
            : across > 0 ? Math.Clamp(across - EditorKeeps(across), Sizes.SideLeast, Sizes.SideMost)
            : Sizes.SideMost;
        bottomRow.MaxHeight = Bottom is not null && down > 0
            ? Math.Max(Sizes.PanelLeast, down - EditorKeeps(down))
            : double.PositiveInfinity;
    }

    private static double EditorKeeps(double room) => Math.Max(Sizes.EditorLeast, room * Sizes.EditorShare);

    /// <summary>Shows a bottom window in the panel, at the height the panel was left at, or hides the panel.</summary>
    private void ShowBottom(ToolWindow? window)
    {
        if (window is null && Bottom is not null)
        {
            height = bottomRow.Height;
        }
        bool shown = window is not null;
        bottomRow.Height = shown ? height : new GridLength(0);
        bottomRow.MinHeight = shown ? Sizes.PanelLeast : 0;
        bottomGap.Height = new GridLength(shown ? Gaps.Tight : 0);
        bottomSplitter.IsVisible = shown;
        bottomArea.IsVisible = shown;
        Bottom = window;
        Fit();
        foreach (ToolWindow each in windows.Values.Where(each => each.Place == ToolPlace.Bottom))
        {
            each.View?.IsVisible = each == window;
            stripe.Press(each.Id, each == window);
        }
    }
}
