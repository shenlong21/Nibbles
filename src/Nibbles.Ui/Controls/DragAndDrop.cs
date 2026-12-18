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

/// <summary>What a list's drop target says of a drag over a place: what it would do, and whether a row takes it. The mark goes
/// on the row only where the drop goes into that row; where it goes to the list as a whole (a file dropped over a file's row
/// to be put in the folder shown) no row is marked, so the mark never names a place the drop does not go to. A bare
/// <see cref="DragDropEffects"/> converts to one that marks the row under the pointer.</summary>
/// <param name="Effects">What the drag would do (<see cref="DragDropEffects.None"/> where it is not taken).</param>
/// <param name="MarkRow">Whether the row under the pointer is the one that takes the drop, and is marked.</param>
public readonly record struct DropTake(DragDropEffects Effects, bool MarkRow = true)
{
    /// <summary>Not taken.</summary>
    public static DropTake None => new(DragDropEffects.None);

    /// <summary>Taken by the list as a whole, whatever row the pointer is over: no row is marked.</summary>
    public static DropTake Anywhere(DragDropEffects effects) => new(effects, MarkRow: false);

    /// <summary>A bare effect is taken by the row under the pointer.</summary>
    public static implicit operator DropTake(DragDropEffects effects) => new(effects);
}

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
    /// takes, as <see cref="DropTake.MarkRow"/> says, is over it, and the drop is given to <paramref name="dropped"/>.</summary>
    /// <param name="list">The list or tree that takes drops.</param>
    /// <param name="over">What the drag would do over a place, and whether the row there takes it.</param>
    /// <param name="dropped">Runs on the drop, where <paramref name="over"/> allowed it.</param>
    public static void Target(Control list, Func<DropPlace, DragItems, DropTake> over, Action<DropPlace, DragItems> dropped)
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
            DropTake take = Read(e) is { } items ? over(place, items) : DropTake.None;
            DragDropEffects effects = take.Effects & e.DragEffects;
            e.DragEffects = effects;
            Mark(effects != DragDropEffects.None && take.MarkRow ? place.Row : null);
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
            if (Read(e) is { } items && over(place, items).Effects != DragDropEffects.None)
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
