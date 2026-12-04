using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.App.Shell;

/// <summary>The layer over the window's body that a popup stands on (Find in Files): one at a time, centred under the
/// window's top and kept inside it. A click outside it closes it; closed, what had the keys as it opened has them
/// again.</summary>
internal sealed class PopupLayer : Panel
{
    private readonly ContentControl host = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Top,
        Margin = Insets.Under,
    };

    private IInputElement? had;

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
    }

    /// <summary>The popup open, or null.</summary>
    public Control? Open => IsVisible ? host.Content as Control : null;

    /// <summary>Shows a popup in place of any other.</summary>
    public void Show(Control popup)
    {
        if (!IsVisible)
        {
            had = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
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
        host.Content = null;
        IInputElement? back = had;
        had = null;
        if (back is Control { IsEffectivelyVisible: true } control)
        {
            control.Focus();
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
