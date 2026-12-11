using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Nibbles.App.Shell;

/// <summary>The layer over the window's body that the popups stand on (Go to File, the command palette, Find in Files): one
/// at a time, centred under the window's top or dropped from a button of the title bar, and kept inside it. A click outside it, or the keys leaving it altogether,
/// closes it; closed, what had the keys as it opened has them again.</summary>
internal sealed class PopupLayer : Panel
{
    private readonly ContentControl host = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Top,
        Margin = Insets.Under,
    };

    private IInputElement? had;
    private Action? gaveUp;
    private int showings;

    public PopupLayer()
    {
        IsVisible = false;
        // A ground of no colour, so a click beside the popup reaches the layer and closes it.
        Background = Brushes.Transparent;
        Children.Add(host);
        PointerPressed += (_, e) =>
        {
            if (e.Source == this)
            {
                Close();
            }
        };
        SizeChanged += (_, _) => Fit();
        // Gone once the keys have left the popup altogether, not as they move between its parts.
        // A popup shown after the keys left (a command picked from the palette closes it, then opens its own) is not the one
        // that lost them, so a check queued before it was shown leaves it be.
        host.LostFocus += (_, _) =>
        {
            int stamp = showings;
            Dispatcher.UIThread.Post(() =>
            {
                if (stamp == showings && IsVisible && !host.IsKeyboardFocusWithin)
                {
                    Close();
                }
            });
        };
    }

    /// <summary>Raised as a popup goes, closed or put aside for another.</summary>
    public event Action<Control>? Closed;

    /// <summary>The popup open, or null.</summary>
    public Control? Open => IsVisible ? host.Content as Control : null;

    /// <summary>Shows a popup in place of any other, under <paramref name="under"/>'s left edge where one is given.</summary>
    public void Show(PopupBox popup, Control? under = null) =>
        Show(popup, under is not null && TopLevel.GetTopLevel(this) is { } top && under.TranslatePoint(default, top) is { } corner
            ? new Point(corner.X, Gaps.Hair)
            : null);

    /// <summary>Shows a popup in place of any other, its top left corner at <paramref name="at"/> (in this layer's coordinates;
    /// under the caret, say) and kept inside the layer; no place centres it under the window's top.</summary>
    public void Show(PopupBox popup, Point? at)
    {
        showings++;
        if (gaveUp is not null && host.Content is PopupBox before)
        {
            before.GaveUp -= gaveUp;
        }
        gaveUp = Close;
        popup.GaveUp += gaveUp;
        host.HorizontalAlignment = at is null ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        // A place near the right edge: the popup stays inside the window.
        double room = (TopLevel.GetTopLevel(this)?.Bounds.Width ?? 0) - popup.Width - Gaps.Normal;
        host.Margin = at is { } place ? new Thickness(Math.Clamp(place.X, 0, Math.Max(0, room)), Math.Max(0, place.Y), 0, 0) : Insets.Under;
        if (!IsVisible)
        {
            had = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        }
        else if (host.Content is Control shown && shown != popup)
        {
            host.Content = null;
            Closed?.Invoke(shown);
        }
        host.Content = popup;
        IsVisible = true;
        Fit();
    }

    /// <summary>Closes the popup, if one is open, and gives the keys back.</summary>
    public void Close()
    {
        if (!IsVisible)
        {
            return;
        }
        IsVisible = false;
        Control? shown = host.Content as Control;
        if (shown is PopupBox box && gaveUp is not null)
        {
            box.GaveUp -= gaveUp;
        }
        gaveUp = null;
        host.Content = null;
        IInputElement? back = had;
        had = null;
        if (back is Control { IsEffectivelyVisible: true } control)
        {
            control.Focus();
        }
        if (shown is not null)
        {
            Closed?.Invoke(shown);
        }
    }

    /// <summary>No taller than the room from where it opens to a gap above the body's foot.</summary>
    private void Fit()
    {
        if (host.Content is Control popup && Bounds.Height > 0)
        {
            popup.MaxHeight = Math.Max(0, Bounds.Height - host.Margin.Top - Gaps.Normal);
        }
    }
}
