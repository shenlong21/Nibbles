using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Nibbles.Ui;

/// <summary>Drag by pointer, within the window. Nothing is held until the pointer has moved a little, so a click on
/// what is dragged still clicks.</summary>
public static class Draggable
{
    private const double Threshold = 6;

    /// <param name="target">The control a drag starts on.</param>
    /// <param name="begins">Whether a press is on something that may be dragged.</param>
    /// <param name="moved">The pointer, while dragging.</param>
    /// <param name="ended">The pointer where it was let go, or null where the drag was lost.</param>
    public static void Attach(Control target, Func<PointerPressedEventArgs, bool> begins,
        Action<PointerEventArgs> moved, Action<PointerEventArgs?> ended)
    {
        Point? origin = null;
        bool dragging = false;

        target.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (e.GetCurrentPoint(target).Properties.IsLeftButtonPressed && begins(e) && TopLevel.GetTopLevel(target) is Visual root)
            {
                origin = e.GetPosition(root);
                dragging = false;
            }
        }, RoutingStrategies.Tunnel, handledEventsToo: true);

        target.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            if (origin is not { } start || TopLevel.GetTopLevel(target) is not Visual root)
            {
                return;
            }
            Vector away = e.GetPosition(root) - start;
            if (!dragging && Math.Abs(away.X) + Math.Abs(away.Y) > Threshold)
            {
                dragging = true;
                e.Pointer.Capture(target);
            }
            if (dragging)
            {
                moved(e);
            }
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        target.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            bool was = dragging;
            (origin, dragging) = (null, false);
            if (was)
            {
                e.Pointer.Capture(null);
                ended(e);
            }
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        target.AddHandler(InputElement.PointerCaptureLostEvent, (_, _) =>
        {
            if (dragging && origin is not null)
            {
                (origin, dragging) = (null, false);
                ended(null);
            }
        }, RoutingStrategies.Direct);
    }
}
