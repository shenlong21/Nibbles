using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Nibbles.Ui;

/// <summary>What a list's chosen row does by the keys and the pointer (<see cref="ListKeys.Act"/>), each null where its rows
/// do nothing by it; each runs on the list's chosen row.</summary>
public sealed record ListActs
{
    /// <summary>Enter, and a double click on a row: what the row is for (opens it, goes to it, runs it).</summary>
    public Action? Open { get; init; }

    /// <summary>Enter, where it does what a stray double click must not: the double click goes on doing <see cref="Open"/>.</summary>
    public Action? Enter { get; init; }

    /// <summary>A single click on a row, no modifier held (a list that opens on one click, as the Explorer and the Source
    /// Control view do); Ctrl and Shift go on choosing rows.</summary>
    public Action? Click { get; init; }

    /// <summary>F2: renames or edits the row in place.</summary>
    public Action? Edit { get; init; }

    /// <summary>Delete, and Backspace where the list has no <see cref="Up"/>: takes the chosen row out.</summary>
    public Action? Remove { get; init; }

    /// <summary>Alt+Up, and Backspace (which goes up before it removes): goes up a level (the folder above).</summary>
    public Action? Up { get; init; }

    /// <summary>Ctrl+X (Cmd+X on macOS): takes the chosen rows to move them.</summary>
    public Action? Cut { get; init; }

    /// <summary>Ctrl+C (Cmd+C on macOS): takes the chosen rows to copy them.</summary>
    public Action? Copy { get; init; }

    /// <summary>Ctrl+V (Cmd+V on macOS): puts down what was cut or copied.</summary>
    public Action? Paste { get; init; }

    /// <summary>Any key, before the others: true where it was the list's.</summary>
    public Func<KeyEventArgs, bool>? Keys { get; init; }
}

/// <summary>The one way a list hears its keys and clicks (<see cref="Act"/>), and a search field over a list moves the
/// list's choice (<see cref="Search"/>, <see cref="Move"/>), so every list in the window answers alike.</summary>
public static class ListKeys
{
    /// <summary>The keys of the acts, as <see cref="Act"/> hears them and a menu's item for the act shows them.</summary>
    public const string EditKeys = "F2";

    /// <inheritdoc cref="EditKeys"/>
    public const string RemoveKeys = "Delete";

    /// <inheritdoc cref="EditKeys"/>
    public const string UpKeys = "Alt+Up";

    /// <inheritdoc cref="EditKeys"/>
    public const string CutKeys = "Ctrl+X";

    /// <inheritdoc cref="EditKeys"/>
    public const string CopyKeys = "Ctrl+C";

    /// <inheritdoc cref="EditKeys"/>
    public const string PasteKeys = "Ctrl+V";

    /// <summary>The modifier of Cut, Copy and Paste: Cmd on macOS, Ctrl elsewhere.</summary>
    private static KeyModifiers CommandKey { get; } = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

    /// <summary>Gives a list (or a tree) what its chosen row does: Enter <see cref="ListActs.Enter"/> or
    /// <see cref="ListActs.Open"/>, F2 <see cref="ListActs.Edit"/>, Delete <see cref="ListActs.Remove"/>, Backspace
    /// <see cref="ListActs.Up"/> where the list has it, else <see cref="ListActs.Remove"/>, each with no modifier held,
    /// Alt+Up <see cref="ListActs.Up"/>, Ctrl (Cmd on macOS) with X, C and V <see cref="ListActs.Cut"/>,
    /// <see cref="ListActs.Copy"/> and <see cref="ListActs.Paste"/>,
    /// <see cref="ListActs.Keys"/> any key first; a double click on a row <see cref="ListActs.Open"/>, a
    /// single one <see cref="ListActs.Click"/>. A key or a click in a field or a button inside a row stays that control's.</summary>
    public static void Act(ItemsControl list, ListActs acts)
    {
        list.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (InControl(list, e.Source as Visual))
            {
                return;
            }
            if (acts.Keys?.Invoke(e) == true)
            {
                e.Handled = true;
                return;
            }
            Action? act = e.KeyModifiers switch
            {
                KeyModifiers.None => e.Key switch
                {
                    Key.Enter => acts.Enter ?? acts.Open,
                    Key.F2 => acts.Edit,
                    Key.Delete => acts.Remove,
                    Key.Back => acts.Up ?? acts.Remove,
                    _ => null,
                },
                KeyModifiers.Alt when e.Key == Key.Up => acts.Up,
                var modifiers when modifiers == CommandKey => e.Key switch
                {
                    Key.X => acts.Cut,
                    Key.C => acts.Copy,
                    Key.V => acts.Paste,
                    _ => null,
                },
                _ => null,
            };
            if (act is not null)
            {
                act();
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
        if (acts.Open is { } open)
        {
            list.AddHandler(InputElement.DoubleTappedEvent, (_, e) =>
            {
                if (OnRow(list, e.Source as Visual))
                {
                    open();
                    e.Handled = true;
                }
            });
        }
        if (acts.Click is { } click)
        {
            list.AddHandler(InputElement.TappedEvent, (_, e) =>
            {
                if (e.KeyModifiers == KeyModifiers.None && OnRow(list, e.Source as Visual))
                {
                    click();
                }
            });
        }
    }

    /// <summary>Gives a search field the list under it. <paramref name="narrow"/> fits the list to the field's text, and runs
    /// as the text changes: the field's own TextChanged comes a moment later, and a key in between would act on the list for
    /// the text before. The field has the keys of the list, ahead of its own: Up, Down, Page Up and Page Down
    /// move the list's choice (<see cref="Move"/>), and Enter runs <paramref name="enter"/> where one is given. Delete runs
    /// <paramref name="remove"/> where one is given, while the field has nothing after its caret and nothing selected; else it
    /// stays the field's.</summary>
    public static void Search(TextBox search, ListBox list, Action narrow, Action? enter = null, Action? remove = null)
    {
        search.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                narrow();
            }
        };
        search.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.KeyModifiers != KeyModifiers.None)
            {
                return;
            }
            if (Move(list, e))
            {
                e.Handled = true;
            }
            else if (e.Key == Key.Delete && remove is not null && search.SelectionStart == search.SelectionEnd
                && search.CaretIndex >= (search.Text?.Length ?? 0))
            {
                // Nothing after the caret and nothing selected: Delete would do nothing to the field, so it takes the row out.
                remove();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && enter is not null)
            {
                enter();
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
    }

    /// <summary>Moves the list's choice for Up, Down, Page Up or Page Down, with no modifier held: true when the key was the
    /// list's, which the caller marks handled. Not for others: a field takes the keys through <see cref="Search"/>, which
    /// also keeps the list to its text.</summary>
    private static bool Move(ListBox list, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Up or Key.Down or Key.PageUp or Key.PageDown))
        {
            return false;
        }
        int count = list.ItemCount;
        if (count == 0)
        {
            return true;
        }
        int step = e.Key is Key.Up or Key.PageUp ? -1 : 1;
        int by = e.Key is Key.PageUp or Key.PageDown ? Page(list) : 1;
        int from = list.SelectedIndex;
        list.SelectedIndex = Math.Clamp(from < 0 && step > 0 ? by - 1 : from + (step * by), 0, count - 1);
        list.ScrollIntoView(list.SelectedIndex);
        return true;
    }

    /// <summary>How many rows a page is: those the list shows at once, less one.</summary>
    private static int Page(ListBox list)
    {
        double seen = list.Scroll?.Viewport.Height is > 0 and var viewport ? viewport : list.Bounds.Height;
        return Math.Max(1, (int)Math.Floor(seen / Sizes.Row) - 1);
    }

    /// <summary>Whether what was pressed lies in one of the list's rows, but not in a field or a button of its own.</summary>
    private static bool OnRow(ItemsControl list, Visual? pressed)
    {
        for (Visual? at = pressed; at is not null && at != list; at = at.GetVisualParent())
        {
            if (at is TextBox or ToggleButton or Button)
            {
                return false;
            }
            if (at is ListBoxItem or TreeViewItem)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Whether the keys are in a field or a button inside a row, which keeps them.</summary>
    private static bool InControl(ItemsControl list, Visual? source)
    {
        for (Visual? at = source; at is not null && at != list; at = at.GetVisualParent())
        {
            if (at is TextBox or Button)
            {
                return true;
            }
        }
        return false;
    }
}
