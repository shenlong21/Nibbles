using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>The window's tool windows, as Passenger's DockHost on a smaller scale: each declared once (<see cref="Add"/>),
/// its button put on the <see cref="Stripe"/>, a side one shown in the side panel's <see cref="ToolPane"/> one at a time. It
/// shows, hides and switches them, and keeps the side panel's width while it is away. The window holds no tool window's
/// view, title or buttons itself.</summary>
internal sealed class ToolHost
{
    private readonly Stripe stripe;
    private readonly ToolPane pane;
    private readonly ColumnDefinition column;
    private readonly Control splitter;
    private readonly Dictionary<string, ToolWindow> windows = [];
    private ToolWindow? chosen;
    private GridLength width = new(Sizes.SidePanel);

    public ToolHost(Stripe stripe, ToolPane pane, ColumnDefinition column, Control splitter)
    {
        this.stripe = stripe;
        this.pane = pane;
        this.column = column;
        this.splitter = splitter;
        column.Width = width;
    }

    public ToolWindow this[string id] => windows[id];

    /// <summary>Every window, in the order they were declared.</summary>
    public IEnumerable<ToolWindow> All => windows.Values;

    /// <summary>Declares a window: its stripe button shows or hides it.</summary>
    public void Add(ToolWindow window)
    {
        windows.Add(window.Id, window);
        stripe.Add(window, () => Toggle(window.Id));
    }

    /// <summary>A window's stripe button, for a bottom window's controller to press.</summary>
    public Button Button(string id) => stripe[id];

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

    /// <summary>A stripe button's press: a bottom window shows or hides; a side window shows, or the side panel goes where it
    /// was the window shown.</summary>
    public void Toggle(string id)
    {
        ToolWindow window = windows[id];
        if (window.Place == ToolPlace.Bottom)
        {
            window.Toggle?.Invoke();
        }
        else if (chosen == window && pane.IsVisible)
        {
            ShowSide(false);
        }
        else
        {
            Choose(window);
        }
    }

    /// <summary>Brings a window into view, leaving it there if it already is.</summary>
    public void Show(string id)
    {
        ToolWindow window = windows[id];
        if (window.Place == ToolPlace.Bottom)
        {
            window.Toggle?.Invoke();
        }
        else if (chosen != window || !pane.IsVisible)
        {
            Choose(window);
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
        pane.IsVisible = shown;
        splitter.IsVisible = shown;
        foreach (ToolWindow window in windows.Values.Where(window => window.Place == ToolPlace.Side))
        {
            // Nothing is picked out while the panel is away.
            stripe.Press(window.Id, shown && window == chosen);
        }
    }

    private void Choose(ToolWindow window)
    {
        chosen = window;
        ShowSide(true);
        pane.Show(window);
        window.Shown?.Invoke();
    }
}
