using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>The window's tool windows, as Passenger's DockHost on a smaller scale: each declared once (<see cref="Add"/>) and
/// standing in one of six places (<see cref="ToolSpot"/>), which a theme may change (<see cref="Arrange"/>). Each place shows
/// one window at a time. It shows, hides and switches them, puts their buttons on the stripes, and keeps each area's size
/// while it is away. No area takes the editor's own room (<see cref="Sizes.EditorShare"/>): dragged, restored or the window
/// made smaller, it stops short of that. The window holds no tool window's view, title or buttons itself.</summary>
internal sealed class ToolHost
{
    private static readonly ToolSpot[] SideSpots = [ToolSpot.LeftTop, ToolSpot.LeftBottom, ToolSpot.RightTop, ToolSpot.RightBottom];

    private readonly Side left;
    private readonly Side right;
    private readonly Grid body;
    private readonly Grid work;
    private readonly BottomArea bottomArea;
    private readonly Control bottomSplitter;
    private readonly RowDefinition bottomGap;
    private readonly RowDefinition bottomRow;
    private readonly List<ToolWindow> windows = [];
    private readonly Dictionary<ToolWindow, ToolSpot> spots = [];
    private readonly Dictionary<ToolSpot, ToolWindow> open = [];
    private IReadOnlyDictionary<string, ToolSpot> places = new Dictionary<string, ToolSpot>();
    private bool named;
    private GridLength height = new(Sizes.PanelFirst);

    /// <summary>One side of the window: its stripe, area, splitter and column.</summary>
    private sealed class Side(Stripe stripe, SideArea area, Control splitter, ColumnDefinition column, ColumnDefinition gap)
    {
        public Stripe Stripe { get; } = stripe;

        public SideArea Area { get; } = area;

        public Control Splitter { get; } = splitter;

        public ColumnDefinition Column { get; } = column;

        /// <summary>The splitter's own column, which takes no room while the side is away.</summary>
        public ColumnDefinition Gap { get; } = gap;

        /// <summary>The width the side has, or comes back at.</summary>
        public GridLength Width { get; set; } = new(Sizes.SidePanel);

        public bool Shown => Area.IsVisible;
    }

    /// <param name="body">The left stripe, side, splitter, the work area, the right splitter, side and stripe, in that order
    /// of columns.</param>
    /// <param name="atLeft">The left side.</param>
    /// <param name="atRight">The right side.</param>
    /// <param name="bottomArea">The panel under the editor, which holds the bottom windows' views.</param>
    /// <param name="bottomSplitter">The splitter over it.</param>
    /// <param name="work">The work area: the editor, the bottom splitter and the panel, in that order of rows.</param>
    public ToolHost(Grid body, (Stripe Stripe, SideArea Area, Control Splitter) atLeft, (Stripe Stripe, SideArea Area, Control Splitter) atRight,
        BottomArea bottomArea, Control bottomSplitter, Grid work)
    {
        this.body = body;
        this.work = work;
        left = new Side(atLeft.Stripe, atLeft.Area, atLeft.Splitter, body.ColumnDefinitions[1], body.ColumnDefinitions[2]);
        right = new Side(atRight.Stripe, atRight.Area, atRight.Splitter, body.ColumnDefinitions[5], body.ColumnDefinitions[4]);
        this.bottomArea = bottomArea;
        this.bottomSplitter = bottomSplitter;
        bottomGap = work.RowDefinitions[1];
        bottomRow = work.RowDefinitions[2];
        body.SizeChanged += (_, _) => Fit();
        work.SizeChanged += (_, _) => Fit();
        // A header's Hide puts its window away as its stripe button does.
        foreach (ToolPane pane in new[] { left.Area.Upper, left.Area.Lower, right.Area.Upper, right.Area.Lower })
        {
            pane.HideRequested += () =>
            {
                if (pane.Window is { } window)
                {
                    Toggle(window.Id);
                }
            };
        }
        Lay();
    }

    public ToolWindow this[string id] => windows.First(window => window.Id == id);

    /// <summary>Every window, in the order they were declared.</summary>
    public IEnumerable<ToolWindow> All => windows;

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
        windows.Add(window);
        spots[window] = SpotOf(window);
        if (window.Place == ToolPlace.Bottom && window.View is { } view)
        {
            view.IsVisible = false;
            bottomArea.Put(view, spots[window] == ToolSpot.BottomRight);
        }
        Buttons();
    }

    /// <summary>Where a window stands: where the theme puts it, if that is a place its view fits, else the left side's top or
    /// the bottom panel's left.</summary>
    private ToolSpot SpotOf(ToolWindow window)
    {
        bool side = window.Place == ToolPlace.Side;
        return places.TryGetValue(window.Id, out ToolSpot spot) && SideSpots.Contains(spot) == side
            ? spot
            : side ? ToolSpot.LeftTop : ToolSpot.BottomLeft;
    }

    /// <summary>Puts every window where a theme says, and switches them by icons or by names. What shows stays shown, in its
    /// new place.</summary>
    public void Arrange(IReadOnlyDictionary<string, ToolSpot> newPlaces, bool byName)
    {
        places = newPlaces;
        bool moved = windows.Any(window => SpotOf(window) != spots[window]);
        if (!moved && byName == named)
        {
            return;
        }
        named = byName;
        List<ToolWindow> shown = [.. open.Values];
        open.Clear();
        Lay();
        foreach (ToolWindow window in windows)
        {
            spots[window] = SpotOf(window);
            if (window.Place == ToolPlace.Bottom && window.View is { } view)
            {
                bottomArea.Put(view, spots[window] == ToolSpot.BottomRight);
            }
        }
        foreach (ToolWindow window in shown)
        {
            open[spots[window]] = window;
        }
        Buttons();
        Lay();
    }

    /// <summary>Each stripe's buttons: its side's windows at its top, then those of the bottom half on its side at its foot.
    /// The right stripe stands only while it has a button.</summary>
    private void Buttons()
    {
        left.Stripe.Clear();
        right.Stripe.Clear();
        foreach (ToolWindow window in windows.OrderBy(window => spots[window] is ToolSpot.LeftBottom or ToolSpot.RightBottom))
        {
            bool atRight = spots[window] is ToolSpot.RightTop or ToolSpot.RightBottom or ToolSpot.BottomRight;
            (atRight ? right : left).Stripe.Add(window, () => Toggle(window.Id), named);
        }
        right.Stripe.IsVisible = !right.Stripe.Empty;
        Press();
    }

    private void Press()
    {
        foreach (ToolWindow window in windows)
        {
            // Nothing is picked out while its area is away.
            bool shown = IsShown(window.Id);
            left.Stripe.Press(window.Id, shown);
            right.Stripe.Press(window.Id, shown);
        }
    }

    /// <summary>Whether either side shows.</summary>
    public bool SideShown => SideSpots.Any(open.ContainsKey);

    /// <summary>The left side's width: as it is, or as it was while it is away.</summary>
    public double SideWidth
    {
        get => WidthOf(left);
        set => Widen(left, value);
    }

    /// <summary>The right side's width, likewise.</summary>
    public double RightWidth
    {
        get => WidthOf(right);
        set => Widen(right, value);
    }

    private static double WidthOf(Side side) => side.Shown ? side.Column.Width.Value : side.Width.Value;

    private void Widen(Side side, double value)
    {
        side.Width = new GridLength(Math.Clamp(value, Sizes.SideLeast, Sizes.SideMost));
        if (side.Shown)
        {
            side.Column.Width = side.Width;
            Fit();
        }
    }

    /// <summary>The bottom window shown, if any; the left one where two are.</summary>
    public ToolWindow? Bottom => open.GetValueOrDefault(ToolSpot.BottomLeft) ?? open.GetValueOrDefault(ToolSpot.BottomRight);

    /// <summary>The side windows that show, to be kept for the next start.</summary>
    public IReadOnlyList<string> OpenSide => [.. SideSpots.Where(open.ContainsKey).Select(spot => open[spot].Id)];

    /// <summary>Whether a window shows.</summary>
    public bool IsShown(string id) => open.GetValueOrDefault(spots[this[id]]) == this[id];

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
    private List<string>? away;

    /// <summary>Puts every panel away, leaving the editor; again, brings back what was there.</summary>
    public void ToggleAll()
    {
        if (open.Count > 0)
        {
            away = [.. open.Values.Select(window => window.Id)];
            ShowSide(false);
            open.Clear();
            Lay();
        }
        else
        {
            ShowSide(true);
            foreach (string id in away ?? [])
            {
                Show(id);
            }
        }
    }

    /// <summary>A stripe button's press or a window's keys: a window that shows is put away, one that does not is brought
    /// into view, in place of the one in its place.</summary>
    public void Toggle(string id)
    {
        if (IsShown(id))
        {
            Close(id);
            this[id].Hidden?.Invoke();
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
        ToolWindow window = this[id];
        if (window.Place == ToolPlace.Side && IsShown(id))
        {
            return;
        }
        open[spots[window]] = window;
        Lay();
        window.Shown?.Invoke();
    }

    /// <summary>Puts a window away without what it does when it goes.</summary>
    public void Close(string id)
    {
        if (IsShown(id))
        {
            open.Remove(spots[this[id]]);
            Lay();
        }
    }

    /// <summary>Puts a bottom window in the panel without what it does when it comes (a controller that shows its own
    /// window), or hides it.</summary>
    public void Place(string id, bool shown)
    {
        if (shown)
        {
            open[spots[this[id]]] = this[id];
            Lay();
        }
        else
        {
            Close(id);
        }
    }

    /// <summary>What the sides showed when they were last put away.</summary>
    private List<string> sidesAway = [];

    /// <summary>Shows or hides both sides; shown again, each place has the window it had, or the first window is brought
    /// where none was.</summary>
    public void ShowSide(bool shown)
    {
        if (shown == SideShown)
        {
            return;
        }
        if (shown)
        {
            foreach (ToolWindow window in sidesAway.Count > 0 ? sidesAway.Select(id => this[id]) : windows.Take(1))
            {
                open[spots[window]] = window;
            }
        }
        else
        {
            sidesAway = [.. OpenSide];
            foreach (ToolSpot spot in SideSpots)
            {
                open.Remove(spot);
            }
        }
        Lay();
    }

    /// <summary>Gives every area what shows in it and its room.</summary>
    private void Lay()
    {
        LaySide(left, open.GetValueOrDefault(ToolSpot.LeftTop), open.GetValueOrDefault(ToolSpot.LeftBottom));
        LaySide(right, open.GetValueOrDefault(ToolSpot.RightTop), open.GetValueOrDefault(ToolSpot.RightBottom));

        ToolWindow? atLeft = open.GetValueOrDefault(ToolSpot.BottomLeft), atRight = open.GetValueOrDefault(ToolSpot.BottomRight);
        bool shown = atLeft is not null || atRight is not null;
        // A height dragged to is kept before the row is given one again.
        if (bottomArea.IsVisible && bottomRow.Height.Value > 0)
        {
            height = bottomRow.Height;
        }
        bottomRow.Height = shown ? height : new GridLength(0);
        bottomRow.MinHeight = shown ? Sizes.PanelLeast : 0;
        bottomGap.Height = new GridLength(shown ? Gaps.Tight : 0);
        bottomSplitter.IsVisible = shown;
        bottomArea.IsVisible = shown;
        bottomArea.Lay(atLeft is not null, atRight is not null);
        Fit();
        foreach (ToolWindow each in windows.Where(each => each.Place == ToolPlace.Bottom))
        {
            each.View?.IsVisible = each == atLeft || each == atRight;
        }
        Press();
    }

    private static void LaySide(Side side, ToolWindow? upper, ToolWindow? lower)
    {
        bool shown = upper is not null || lower is not null;
        // A width dragged to is kept before the column is given one again.
        if (side.Shown && side.Column.Width.Value > 0)
        {
            side.Width = side.Column.Width;
        }
        side.Column.Width = shown ? side.Width : new GridLength(0);
        // Dragged no narrower than its views can be laid out in, nor wider than a saved width is kept to.
        side.Column.MinWidth = shown ? Sizes.SideLeast : 0;
        side.Area.IsVisible = shown;
        side.Splitter.IsVisible = shown;
        side.Gap.Width = new GridLength(shown ? Gaps.Tight : 0);
        side.Area.Lay(upper, lower);
    }

    /// <summary>The most each area that shows may be, for the room there is now. The size it was given is kept, so a larger
    /// window brings it back.</summary>
    private void Fit()
    {
        double across = body.Bounds.Width - left.Stripe.Bounds.Width - (right.Stripe.IsVisible ? right.Stripe.Bounds.Width : 0);
        double down = work.Bounds.Height - bottomGap.Height.Value;
        foreach ((Side side, Side other) in new[] { (left, right), (right, left) })
        {
            double taken = other.Shown ? other.Column.Width.Value : 0;
            // Before the first layout there is no room to measure against: the sizes are fitted once there is.
            side.Column.MaxWidth = !side.Shown ? double.PositiveInfinity
                : across > 0 ? Math.Clamp(across - EditorKeeps(across) - taken, Sizes.SideLeast, Sizes.SideMost)
                : Sizes.SideMost;
        }
        bottomRow.MaxHeight = Bottom is not null && down > 0
            ? Math.Max(Sizes.PanelLeast, down - EditorKeeps(down))
            : double.PositiveInfinity;
    }

    private static double EditorKeeps(double room) => Math.Max(Sizes.EditorLeast, room * Sizes.EditorShare);
}
