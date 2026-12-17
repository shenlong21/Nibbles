using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Nibbles.Ui;

/// <summary>What a drag carries: files of this computer (<see cref="LocalPaths"/>), and an object of the feature that began it
/// (<see cref="Own"/>), which never leaves the process.</summary>
/// <param name="LocalPaths">The paths of the files or folders dragged, where they are on this computer.</param>
/// <param name="Own">What the feature that began the drag says of it (a server's rows, say), or null.</param>
public sealed record DragItems(IReadOnlyList<string> LocalPaths, object? Own = null);

/// <summary>Where a drag is over a list: the row, and its item (the row's data), both null over empty room.</summary>
/// <param name="Item">The data of the row under the pointer, or null.</param>
/// <param name="Row">The row under the pointer, or null.</param>
public sealed record DropPlace(object? Item, Control? Row);

/// <summary>Dragging rows out of a list or a tree and dropping them on one: <see cref="Source"/> begins a drag, and
/// <see cref="Target"/> takes one, marking the row it is over with <see cref="StyleClasses.DropTarget"/>.</summary>
public static class DragAndDrop
{
    /// <summary>The format the drag's in-process payload goes by; it is never given to the system.</summary>
    public static readonly DataFormat<DragItems> Format = DataFormat.CreateInProcessFormat<DragItems>("nibbles.drag-items");

    /// <summary>Begins a drag from a list or a tree once the pointer, pressed on it, has moved <see cref="Sizes.DragStart"/>,
    /// so that a click is still a click.</summary>
    /// <param name="list">The list or tree the drag begins in.</param>
    /// <param name="take">What the press is dragging (the chosen rows), asked when the drag begins; null where it drags nothing.</param>
    public static void Source(Control list, Func<PointerPressedEventArgs, DragItems?> take)
    {
        PointerPressedEventArgs? pressed = null;
        Point origin = default;

        list.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (e.GetCurrentPoint(list).Properties.IsLeftButtonPressed && e.KeyModifiers == KeyModifiers.None && OnRow(list, e.Source as Visual))
            {
                (pressed, origin) = (e, e.GetPosition(list));
            }
            else
            {
                pressed = null;
            }
        }, RoutingStrategies.Tunnel, handledEventsToo: true);

        list.AddHandler(InputElement.PointerReleasedEvent, (_, _) => pressed = null, RoutingStrategies.Bubble, handledEventsToo: true);

        list.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            if (pressed is not { } press)
            {
                return;
            }
            Vector away = e.GetPosition(list) - origin;
            if (Math.Abs(away.X) + Math.Abs(away.Y) <= Sizes.DragStart)
            {
                return;
            }
            pressed = null;
            if (take(press) is { } items)
            {
                // A drag that fails is told to the window as any unhandled fault is, not lost with the task.
                Begin(press, items).ContinueWith(failed => Dispatcher.UIThread.Post(() => throw failed.Exception!.GetBaseException()),
                    CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
            }
        }, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>Takes drops on a list or a tree: the row under the pointer is marked while a drag that <paramref name="over"/>
    /// allows is over it, and the drop is given to <paramref name="dropped"/>.</summary>
    /// <param name="list">The list or tree that takes drops.</param>
    /// <param name="over">What the drag would do over a place (<see cref="DragDropEffects.None"/> where it is not taken).</param>
    /// <param name="dropped">Runs on the drop, where <paramref name="over"/> allowed it.</param>
    public static void Target(Control list, Func<DropPlace, DragItems, DragDropEffects> over, Action<DropPlace, DragItems> dropped)
    {
        Control? marked = null;

        void Mark(Control? row)
        {
            if (!ReferenceEquals(marked, row))
            {
                marked?.Classes.Set(StyleClasses.DropTarget, false);
                marked = row;
                marked?.Classes.Set(StyleClasses.DropTarget, true);
            }
        }

        void Update(DragEventArgs e)
        {
            DropPlace place = Find(list, e);
            DragDropEffects effects = Read(e) is { } items ? over(place, items) & e.DragEffects : DragDropEffects.None;
            e.DragEffects = effects;
            Mark(effects == DragDropEffects.None ? null : place.Row);
            e.Handled = true;
        }

        DragDrop.SetAllowDrop(list, true);
        list.AddHandler(DragDrop.DragEnterEvent, (_, e) => Update(e));
        list.AddHandler(DragDrop.DragOverEvent, (_, e) => Update(e));
        list.AddHandler(DragDrop.DragLeaveEvent, (_, _) => Mark(null));
        list.AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            Mark(null);
            DropPlace place = Find(list, e);
            if (Read(e) is { } items && over(place, items) != DragDropEffects.None)
            {
                dropped(place, items);
            }
            e.Handled = true;
        });
    }

    /// <summary>What a drop carries: a feature's own payload, else the files of the system's file manager; null where it is
    /// neither.</summary>
    public static DragItems? Read(DragEventArgs e)
    {
        if (e.DataTransfer.TryGetValue(Format) is { } own)
        {
            return own;
        }
        List<string> paths = [.. (e.DataTransfer.TryGetFiles() ?? []).Select(file => file.TryGetLocalPath()).OfType<string>()];
        return paths.Count > 0 ? new DragItems(paths) : null;
    }

    /// <summary>The place a drag's pointer is over in a list: its row and the row's data. The row is the innermost one whose
    /// bounds hold the pointer, found by place and not by what draws there, so a row with no background is found too.</summary>
    public static DropPlace Find(Control list, DragEventArgs e)
    {
        Point at = e.GetPosition(list);
        Control? found = null;
        foreach (Control row in list.GetVisualDescendants().OfType<Control>().Where(visual => visual is ListBoxItem or TreeViewItem))
        {
            if (row.IsEffectivelyVisible && row.TranslatePoint(default, list) is { } corner && new Rect(corner, row.Bounds.Size).Contains(at))
            {
                found = row;
            }
        }
        return new DropPlace(found?.DataContext, found);
    }

    private static async Task Begin(PointerPressedEventArgs press, DragItems items)
    {
        DataTransfer data = new();
        data.Add(DataTransferItem.Create(Format, items));
        await DragDrop.DoDragDropAsync(press, data, DragDropEffects.Copy | DragDropEffects.Move);
    }

    /// <summary>Whether what was pressed lies in a row of the list.</summary>
    private static bool OnRow(Control list, Visual? pressed)
    {
        for (Visual? at = pressed; at is not null && at != list; at = at.GetVisualParent())
        {
            if (at is ListBoxItem or TreeViewItem)
            {
                return true;
            }
        }
        return false;
    }
}
