using Avalonia.Controls;
using Nibbles.Core.Features;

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
    private static readonly ToolSpot[] AllSpots = [.. Enum.GetValues<ToolSpot>()];

    private ToolArrangement arrangement = new();
    private IReadOnlyDictionary<string, ToolSpot> theme = new Dictionary<string, ToolSpot>();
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

        /// <summary>Whether it is to show: said at once, while the slide that brings it in or takes it away still runs.</summary>
        public bool Shown { get; set; }

        /// <summary>Its width on the way in or out.</summary>
        public required Slide Slide { get; init; }

        /// <summary>The width it asks of the rest of the window: while it slides, as much of its own as it has come, so that the
        /// other side gives way with it and not in one step.</summary>
        public double Taken => Slide.Running && Area.SlideWidth is > 0 and { } full ? Width.Value * Math.Min(1, Column.Width.Value / full)
            : Shown ? Column.Width.Value : 0;

        /// <summary>Shows the area and its splitter, or neither.</summary>
        public void Reveal(bool shown)
        {
            Area.IsVisible = shown;
            Splitter.IsVisible = shown;
            Gap.Width = new GridLength(shown ? Gaps.Tight : 0);
        }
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
        left = new Side(atLeft.Stripe, atLeft.Area, atLeft.Splitter, body.ColumnDefinitions[1], body.ColumnDefinitions[2])
        {
            Slide = new Slide(AppFeatures.SidePanelAnimation, width => SlideTo(left!, width), () => Settle(left!)),
        };
        right = new Side(atRight.Stripe, atRight.Area, atRight.Splitter, body.ColumnDefinitions[5], body.ColumnDefinitions[4])
        {
            Slide = new Slide(AppFeatures.SidePanelAnimation, width => SlideTo(right!, width), () => Settle(right!)),
        };
        right.Area.FromLeft = false;
        this.bottomArea = bottomArea;
        this.bottomSplitter = bottomSplitter;
        bottomGap = work.RowDefinitions[1];
        bottomRow = work.RowDefinitions[2];
        body.SizeChanged += (_, _) => Fit();
        work.SizeChanged += (_, _) => Fit();
        // A header's Hide puts its window away as its stripe button does; its Options and double click are the window's.
        foreach (ToolPane pane in new[] { left.Area.Upper, left.Area.Lower, right.Area.Upper, right.Area.Lower, bottomArea.Left, bottomArea.Right })
        {
            pane.Header.HideRequested += () => Ask(pane.Window, window => Toggle(window.Id));
            pane.Header.OptionsRequested += at => Ask(pane.Window, window => ShowOptions(window, at, atPointer: false));
            pane.Header.MaximizeRequested += () => Ask(pane.Window, ToggleMaximised);
        }
        Lay(animate: false);
    }

    private static void Ask(ToolWindow? window, Action<ToolWindow> run)
    {
        if (window is not null)
        {
            run(window);
        }
    }

    /// <summary>What Reset Layout does, set by the window: it brings back the theme's places and sizes.</summary>
    public Action? ResetLayout { get; set; }

    public ToolWindow this[string id] => windows.First(window => window.Id == id);

    /// <summary>Every window, in the order they were declared.</summary>
    public IEnumerable<ToolWindow> All => windows;

    /// <summary>Declares a window: its stripe button shows or hides it.</summary>
    public void Add(ToolWindow window)
    {
        if (window.View is not (PanelView or BottomView))
        {
            throw new InvalidOperationException($"{window.Title}: a tool window's view is a PanelView or a BottomView (docs/side-panels.md).");
        }
        windows.Add(window);
        spots[window] = SpotOf(window);
        if (window.View is BottomView view)
        {
            view.IsVisible = false;
            PaneOf(spots[window]).Keep(view);
            // A bottom window's own header asks for what the pane's does.
            if (view.Header is { } header)
            {
                header.ShowsOptions = true;
                header.OptionsRequested += at => ShowOptions(window, at, atPointer: false);
                header.MaximizeRequested += () => ToggleMaximised(window);
            }
        }
        Buttons();
    }

    /// <summary>Where a window stands: the person's move, else where the theme puts it, else the left side's top or the bottom
    /// panel's left, by the kind of its view.</summary>
    private ToolSpot SpotOf(ToolWindow window) =>
        arrangement.Spot(window.Id, theme, window.Spot ?? (window.Place == ToolPlace.Side ? ToolSpot.LeftTop : ToolSpot.BottomLeft));

    /// <summary>Whether a place is in one of the sides.</summary>
    public static bool IsSide(ToolSpot spot) => SideSpots.Contains(spot);

    private static StripeGroup GroupOf(ToolSpot spot) => spot switch
    {
        ToolSpot.LeftTop or ToolSpot.RightTop => StripeGroup.Upper,
        ToolSpot.LeftBottom or ToolSpot.RightBottom => StripeGroup.Lower,
        _ => StripeGroup.Foot,
    };

    private ToolPane PaneOf(ToolSpot spot) => spot switch
    {
        ToolSpot.LeftTop => left.Area.Upper,
        ToolSpot.LeftBottom => left.Area.Lower,
        ToolSpot.RightTop => right.Area.Upper,
        ToolSpot.RightBottom => right.Area.Lower,
        ToolSpot.BottomLeft => bottomArea.Left,
        _ => bottomArea.Right,
    };

    /// <summary>The window's places that the person has moved it to, to be kept for the next start.</summary>
    public IReadOnlyDictionary<string, ToolSpot> Moved => arrangement.Moved;

    /// <summary>Takes up the moves a session kept, and puts the windows where they say.</summary>
    public void Restore(IReadOnlyDictionary<string, ToolSpot>? moves)
    {
        arrangement = new ToolArrangement(moves);
        Rearrange(named);
    }

    /// <summary>Puts every window where a theme says, with the person's moves over it, and switches them by icons or by names.
    /// What shows stays shown, in its new place.</summary>
    public void Arrange(IReadOnlyDictionary<string, ToolSpot> themePlaces, bool byName)
    {
        theme = themePlaces;
        Rearrange(byName);
    }

    /// <summary>Gives up the person's moves: every window goes back where the theme puts it.</summary>
    public void ResetMoves()
    {
        Unmaximise();
        arrangement.Reset();
        Rearrange(named);
    }

    /// <summary>Puts a window and its stripe button in a place at once. If it showed it shows there, in place of the window
    /// there, which is put away but keeps its button; the place it left is empty. Each area keeps its size.</summary>
    public void Move(string id, ToolSpot spot)
    {
        ToolWindow window = this[id];
        if (spots[window] == spot)
        {
            return;
        }
        Unmaximise();
        bool shown = IsShown(id);
        if (shown)
        {
            open.Remove(spots[window]);
        }
        arrangement.Move(id, spot);
        spots[window] = spot;
        if (shown)
        {
            open[spot] = window;
        }
        Buttons();
        Lay(animate: false);
    }

    private void Rearrange(bool byName)
    {
        bool moved =windows.Any(window => SpotOf(window) != spots[window]);
        if (!moved && byName == named)
        {
            return;
        }
        Unmaximise();
        named = byName;
        List<ToolWindow> shown = [.. open.Values];
        open.Clear();
        Lay(animate: false);
        foreach (ToolWindow window in windows)
        {
            spots[window] = SpotOf(window);
        }
        foreach (ToolWindow window in shown)
        {
            open[spots[window]] = window;
        }
        Buttons();
        Lay(animate: false);
    }

    /// <summary>Each stripe's buttons: its side's windows at its top, then those of the bottom half on its side at its foot.
    /// The right stripe stands only while it has a button.</summary>
    private void Buttons()
    {
        left.Stripe.Clear();
        right.Stripe.Clear();
        foreach (ToolWindow window in windows.Where(window => window.Offered).OrderBy(window => spots[window] is ToolSpot.LeftBottom or ToolSpot.RightBottom))
        {
            bool atRight = spots[window] is ToolSpot.RightTop or ToolSpot.RightBottom or ToolSpot.BottomRight;
            (atRight ? right : left).Stripe.Add(window, GroupOf(spots[window]), () => Toggle(window.Id), named,
                at => ShowOptions(window, at, atPointer: true));
        }
        right.Stripe.IsVisible = !right.Stripe.Empty;
        Press();
    }

    /// <summary>Takes up which windows' features are on: one whose feature went off is put away and has no button.</summary>
    public void FollowFeatures()
    {
        foreach (ToolWindow window in windows.Where(window => !window.Offered && IsShown(window.Id)))
        {
            Toggle(window.Id);
        }
        Buttons();
    }

    /// <summary>A window's stripe button, to be pointed at.</summary>
    public Button? ButtonOf(string id) => (spots[this[id]] is ToolSpot.RightTop or ToolSpot.RightBottom or ToolSpot.BottomRight ? right : left).Stripe.ButtonOf(id);

    /// <summary>The place a window stands in.</summary>
    public ToolSpot SpotOfWindow(string id) => spots[this[id]];

    /// <summary>The Options menu of a window, opened from its header's ⋮ (down from it) or from a right click on its stripe
    /// button (at the pointer): its own items, Move to, Maximize or Restore Size, Reset Layout and Hide.</summary>
    private void ShowOptions(ToolWindow window, Control at, bool atPointer)
    {
        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
        IReadOnlyList<Control?> own = window.Options?.Invoke() ?? [];
        foreach (Control? item in own)
        {
            menu.Items.Add(item ?? new Separator());
        }
        if (own.Count > 0)
        {
            menu.Items.Add(new Separator());
        }
        menu.Items.Add(ListMenus.Sub(DockingWords.MoveTo, AllSpots.Select(spot =>
            MenuChoice.Of(DockingWords.Spot(spot), spots[window] == spot, () => Move(window.Id, spot)))));
        bool shown = IsShown(window.Id);
        menu.Items.Add(ListMenus.Item(IsMaximised(window) ? DockingWords.RestoreSize : DockingWords.Maximize, () => ToggleMaximised(window), enabled: shown));
        menu.Items.Add(ListMenus.Item(DockingWords.ResetLayout, () => ResetLayout?.Invoke()));
        if (shown)
        {
            menu.Items.Add(new Separator());
            menu.Items.Add(ListMenus.Item(DockingWords.Hide, () => Toggle(window.Id)));
        }
        menu.ShowAt(at, atPointer);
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
        set
        {
            Unmaximise();
            Widen(left, value);
        }
    }

    /// <summary>The right side's width, likewise.</summary>
    public double RightWidth
    {
        get => WidthOf(right);
        set
        {
            Unmaximise();
            Widen(right, value);
        }
    }

    /// <summary>A side's width: the one held while its window is maximised, else as it is, or as it was while it is away or sliding.</summary>
    private double WidthOf(Side side) =>
        held is { Side: { } maximised } size && maximised == side ? size.Size
        : side.Shown && !side.Slide.Running ? side.Column.Width.Value
        : side.Width.Value;

    private void Widen(Side side, double value)
    {
        side.Width = new GridLength(Math.Clamp(value, Sizes.SideLeast, Sizes.SideMost));
        if (side.Shown)
        {
            side.Slide.Land();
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
        get => held is { Side: null } size ? size.Size : Bottom is not null ? bottomRow.Height.Value : height.Value;
        set
        {
            Unmaximise();
            Tall(value);
        }
    }

    private void Tall(double value)
    {
        height = new GridLength(Math.Clamp(value, Sizes.PanelLeast, Sizes.PanelMost));
        if (bottomArea.IsVisible)
        {
            bottomRow.Height = height;
        }
    }

    /// <summary>The window that is maximised, with the area it widened (a side; none for the bottom panel) and the size
    /// that area had before, which its width or height gives while it is.</summary>
    private sealed record Held(ToolWindow Window, Side? Side, double Size);

    private Held? held;

    /// <summary>Whether a tool window is as large as its area may be made.</summary>
    public bool Maximised => held is { } maximised && IsShown(maximised.Window.Id);

    /// <summary>Whether this window is the one that is maximised.</summary>
    public bool IsMaximised(ToolWindow window) => Maximised && held!.Window == window;

    /// <summary>The window Maximize acts on: the one that has the keys, else the bottom one that shows.</summary>
    public ToolWindow? MaximiseTarget => open.Values.FirstOrDefault(window => window.View?.IsKeyboardFocusWithin == true) ?? Bottom;

    /// <summary>Makes a window's area as large as the window lets it be (its side as wide, the bottom panel as tall), keeping
    /// the size it had; again, or for another window, gives that size back. A window that does not show is left.</summary>
    public void ToggleMaximised(ToolWindow window)
    {
        bool same = IsMaximised(window);
        Unmaximise();
        if (same || !IsShown(window.Id))
        {
            return;
        }
        ToolSpot spot = spots[window];
        Side? side = spot is ToolSpot.LeftTop or ToolSpot.LeftBottom ? left : spot is ToolSpot.RightTop or ToolSpot.RightBottom ? right : null;
        held = new Held(window, side, side is null ? BottomHeight : WidthOf(side));
        if (side is null)
        {
            Tall(Sizes.PanelMost);
        }
        else
        {
            Widen(side, Sizes.SideMost);
        }
    }

    /// <summary>Gives back the size a maximised window's area had. It comes before any move, hide or reset.</summary>
    private void Unmaximise()
    {
        if (held is not { } maximised)
        {
            return;
        }
        held = null;
        if (maximised.Side is { } side)
        {
            Widen(side, maximised.Size);
        }
        else
        {
            Tall(maximised.Size);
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
        if (!window.Offered || (window.Place == ToolPlace.Side && IsShown(id)))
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
        if (!shown)
        {
            Close(id);
        }
        else if (this[id].Offered)
        {
            open[spots[this[id]]] = this[id];
            Lay();
        }
    }

    /// <summary>What the sides showed when they were last put away.</summary>
    private List<string> sidesAway = [];

    /// <summary>Shows or hides both sides; shown again, each place has the window it had, or the first window that
    /// stands at a side is brought where none was.</summary>
    public void ShowSide(bool shown)
    {
        if (shown == SideShown)
        {
            return;
        }
        if (shown)
        {
            List<ToolWindow> back = [.. sidesAway.Select(id => this[id]).Where(window => window.Offered)];
            foreach (ToolWindow window in back.Count > 0 ? back : windows.Where(window => window.Offered && SideSpots.Contains(spots[window])).Take(1))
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

    /// <summary>Gives every area what shows in it and its room. A side the person opens or shuts slides; one put in place by a
    /// theme, a session or a move is there at once.</summary>
    private void Lay(bool animate = true)
    {
        // What was maximised goes back before its area is laid again without it.
        if (held is { } maximised && !IsShown(maximised.Window.Id))
        {
            Unmaximise();
        }
        LaySide(left, open.GetValueOrDefault(ToolSpot.LeftTop), open.GetValueOrDefault(ToolSpot.LeftBottom), animate);
        LaySide(right, open.GetValueOrDefault(ToolSpot.RightTop), open.GetValueOrDefault(ToolSpot.RightBottom), animate);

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
        bottomArea.Lay(atLeft, atRight);
        Fit();
        Press();
    }

    private void LaySide(Side side, ToolWindow? upper, ToolWindow? lower, bool animate)
    {
        bool wasShown = side.Shown;
        side.Shown = upper is not null || lower is not null;
        // A width dragged to is kept before the column is given one again.
        if (wasShown && !side.Slide.Running && side.Column.Width.Value > 0)
        {
            side.Width = side.Column.Width;
        }
        // What is going keeps its windows until it is gone (Settle).
        if (side.Shown)
        {
            side.Area.Lay(upper, lower);
        }
        if (wasShown == side.Shown)
        {
            if (!side.Slide.Running || !animate)
            {
                side.Slide.Land();
            }
            return;
        }
        double full = FittedWidth(side);
        double from = side.Slide.Running ? side.Column.Width.Value : wasShown ? full : 0;
        side.Area.SlideWidth = full;
        side.Slide.Run(animate && body.Bounds.Width > 0 ? TopLevel.GetTopLevel(body) : null, from, side.Shown ? full : 0, full);
    }

    /// <summary>A side on its way: as wide as it has come, whatever it may be when it stands. Its splitter waits until then: a
    /// drag would be undone by the next step.</summary>
    private void SlideTo(Side side, double width)
    {
        side.Splitter.IsHitTestVisible = false;
        side.Column.MinWidth = 0;
        side.Column.MaxWidth = double.PositiveInfinity;
        side.Column.Width = new GridLength(width);
        side.Reveal(true);
        Fit();
    }

    /// <summary>A side as it stands, shown or away. It is given the width it was left at; what there is room for is
    /// <see cref="Fit"/>'s to say.</summary>
    private void Settle(Side side)
    {
        side.Area.SlideWidth = null;
        side.Splitter.IsHitTestVisible = true;
        side.Column.Width = side.Shown ? side.Width : new GridLength(0);
        // Dragged no narrower than its views can be laid out in, nor wider than a saved width is kept to.
        side.Column.MinWidth = side.Shown ? Sizes.SideLeast : 0;
        side.Reveal(side.Shown);
        if (!side.Shown)
        {
            side.Area.Lay(null, null);
        }
        Fit();
    }

    private double Across() =>
        body.Bounds.Width - left.Stripe.Bounds.Width - (right.Stripe.IsVisible ? right.Stripe.Bounds.Width : 0);

    /// <summary>The most a side may be, beside the other one and the editor. Before the first layout there is no room to
    /// measure against: the sizes are fitted once there is.</summary>
    private double MostOf(Side side)
    {
        double across = Across();
        return across > 0
            ? Math.Clamp(across - EditorKeeps(across) - (side == left ? right : left).Taken, Sizes.SideLeast, Sizes.SideMost)
            : Sizes.SideMost;
    }

    private double FittedWidth(Side side) => Math.Clamp(side.Width.Value, Sizes.SideLeast, MostOf(side));

    /// <summary>The most each area that shows may be, for the room there is now. The size it was given is kept, so a larger
    /// window brings it back.</summary>
    private void Fit()
    {
        double down = work.Bounds.Height - bottomGap.Height.Value;
        foreach (Side side in new[] { left, right })
        {
            if (!side.Slide.Running)
            {
                side.Column.MaxWidth = side.Shown ? MostOf(side) : double.PositiveInfinity;
            }
            else if (side.Shown)
            {
                // The room changed while it was on its way in.
                side.Slide.To = FittedWidth(side);
                side.Area.SlideWidth = side.Slide.To;
            }
        }
        bottomRow.MaxHeight = Bottom is not null && down > 0
            ? Math.Max(Sizes.PanelLeast, down - EditorKeeps(down))
            : double.PositiveInfinity;
    }

    private static double EditorKeeps(double room) => Math.Max(Sizes.EditorLeast, room * Sizes.EditorShare);
}
