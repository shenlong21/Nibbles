using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.VisualTree;
using Nibbles.Core.Files;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Dropping on a list (<see cref="DragAndDrop.Target"/>): the row under the pointer is found and marked, the mark
/// goes on leaving and on the drop, and the payload reaches the feature, whether its own or the system's files.</summary>
public sealed class DragAndDropTests
{
    private static readonly string[] Rows = ["alpha", "beta", "gamma"];

    private sealed class Seen
    {
        public List<(object? Item, DragItems Items)> Drops { get; } = [];

        public List<DropPlace> Overs { get; } = [];
    }

    /// <summary>Shows a list that takes drops and runs the check on it, closing the window in a finally.</summary>
    private static async Task With(Func<Avalonia.Controls.Window, ListBox, Seen, Task> check, DragDropEffects allow = DragDropEffects.Copy, bool markRow = true)
    {
        Seen seen = new();
        ListBox list = new() { ItemsSource = Rows };
        list.Classes.Add(StyleClasses.Rows);
        DragAndDrop.Target(list,
            (place, _) =>
            {
                seen.Overs.Add(place);
                return new DropTake(allow, markRow);
            },
            (place, items) => seen.Drops.Add((place.Item, items)));
        Avalonia.Controls.Window window = new() { Width = 300, Height = 200, Content = list };
        window.Show();
        try
        {
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            await check(window, list, seen);
        }
        finally
        {
            window.Close();
        }
    }

    private static Point Middle(Avalonia.Controls.Window window, ListBox list, int row)
    {
        ListBoxItem item = list.GetVisualDescendants().OfType<ListBoxItem>().ElementAt(row);
        return item.TranslatePoint(new Point(item.Bounds.Width / 2, item.Bounds.Height / 2), window)!.Value;
    }

    private static DataTransfer Own(params string[] paths)
    {
        DataTransfer data = new();
        data.Add(DataTransferItem.Create(DragAndDrop.Format, new DragItems(paths, Own: "mine")));
        return data;
    }

    private static void Over(Avalonia.Controls.Window window, Point at, DataTransfer data, RawDragEventType kind = RawDragEventType.DragOver) =>
        window.DragDrop(at, kind, data, DragDropEffects.Copy, RawInputModifiers.None);

    private static bool Marked(ListBoxItem row) => row.Classes.Contains(StyleClasses.DropTarget);

    [Fact]
    public Task The_row_under_the_pointer_is_marked_while_over_and_cleared_on_leave() => Headless.Run(async () =>
    {
        using Rig theme = await Rig.Open("a.txt", "x\n");
        await With(async (window, list, seen) =>
        {
            DataTransfer data = Own("/x");

            Over(window, Middle(window, list, 1), data, RawDragEventType.DragEnter);
            Over(window, Middle(window, list, 1), data);
            ListBoxItem[] rows = [.. list.GetVisualDescendants().OfType<ListBoxItem>()];
            Assert.False(Marked(rows[0]));
            Assert.True(Marked(rows[1]));
            Assert.Equal("beta", seen.Overs[^1].Item);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Rig.Shot(window, "drop-target-marked");

            Over(window, Middle(window, list, 2), data);
            Assert.False(Marked(rows[1]));
            Assert.True(Marked(rows[2]));

            Over(window, Middle(window, list, 2), data, RawDragEventType.DragLeave);
            Assert.DoesNotContain(rows, Marked);
        });
    });

    [Fact]
    public Task A_target_that_takes_the_drop_as_a_whole_marks_no_row_and_still_gets_the_drop() => Headless.Run(() => With((window, list, seen) =>
    {
        DataTransfer data = Own("/x");

        Over(window, Middle(window, list, 1), data);
        Assert.DoesNotContain(list.GetVisualDescendants().OfType<ListBoxItem>(), Marked);
        Over(window, Middle(window, list, 1), data, RawDragEventType.Drop);

        Assert.Equal("beta", Assert.Single(seen.Drops).Item);
        return Task.CompletedTask;
    }, markRow: false));

    [Fact]
    public Task A_drop_gives_the_feature_its_own_payload_and_the_row_and_clears_the_mark() => Headless.Run(() => With((window, list, seen) =>
    {
        DataTransfer data = Own("/a", "/b");

        Over(window, Middle(window, list, 0), data);
        Over(window, Middle(window, list, 0), data, RawDragEventType.Drop);

        (object? item, DragItems items) = Assert.Single(seen.Drops);
        Assert.Equal("alpha", item);
        Assert.Equal(["/a", "/b"], items.LocalPaths);
        Assert.Equal("mine", items.Own);
        Assert.DoesNotContain(list.GetVisualDescendants().OfType<ListBoxItem>(), Marked);
        return Task.CompletedTask;
    }));

    [Fact]
    public Task Empty_room_is_a_place_with_no_row_and_nothing_is_marked() => Headless.Run(() => With((window, list, seen) =>
    {
        DataTransfer data = Own("/x");

        Over(window, new Point(150, 190), data);
        Over(window, new Point(150, 190), data, RawDragEventType.Drop);

        Assert.Null(seen.Overs[^1].Row);
        Assert.Null(Assert.Single(seen.Drops).Item);
        Assert.DoesNotContain(list.GetVisualDescendants().OfType<ListBoxItem>(), Marked);
        return Task.CompletedTask;
    }));

    [Fact]
    public Task A_drag_the_list_does_not_take_is_not_marked_and_not_dropped() => Headless.Run(() => With((window, list, seen) =>
    {
        DataTransfer data = Own("/x");

        Over(window, Middle(window, list, 1), data);
        Over(window, Middle(window, list, 1), data, RawDragEventType.Drop);

        Assert.DoesNotContain(list.GetVisualDescendants().OfType<ListBoxItem>(), Marked);
        Assert.Empty(seen.Drops);
        return Task.CompletedTask;
    }, DragDropEffects.None));

    [Fact]
    public Task Files_dropped_from_the_system_come_as_local_paths() => Headless.Run(() => With(async (window, list, seen) =>
    {
        string file = Path.Combine(Path.GetTempPath(), "nibbles-drop-" + Guid.NewGuid().ToString("N") + ".txt");
        await File.WriteAllTextAsync(file, "x");
        try
        {
            Avalonia.Platform.Storage.IStorageFile? stored = await window.StorageProvider.TryGetFileFromPathAsync(new Uri(file));
            Assert.NotNull(stored);
            DataTransfer data = new();
            data.Add(DataTransferItem.CreateFile(stored));

            Over(window, Middle(window, list, 2), data);
            Over(window, Middle(window, list, 2), data, RawDragEventType.Drop);

            (object? item, DragItems items) = Assert.Single(seen.Drops);
            Assert.Equal("gamma", item);
            Assert.Equal([file], items.LocalPaths, Paths.Comparer);
            Assert.Null(items.Own);
        }
        finally
        {
            File.Delete(file);
        }
    }));

    [Fact]
    public Task A_drag_starts_only_past_the_threshold_the_token_names() => Headless.Run(async () =>
    {
        ListBox list = new() { ItemsSource = Rows };
        int taken = 0;
        DragAndDrop.Source(list, _ =>
        {
            taken++;
            return null;
        });
        Avalonia.Controls.Window window = new() { Width = 300, Height = 200, Content = list };
        window.Show();
        try
        {
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Point from = Middle(window, list, 0);

            window.MouseDown(from, MouseButton.Left);
            window.MouseMove(from + new Vector(Sizes.DragStart / 2, 0));
            Assert.Equal(0, taken);
            window.MouseMove(from + new Vector(Sizes.DragStart * 2, 0));
            window.MouseUp(from, MouseButton.Left);

            Assert.Equal(1, taken);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public Task The_rest_box_is_unticked_until_the_person_ticks_it() => Headless.Run(() =>
    {
        CheckBox rest = Dialogs.ForTheRest();

        Assert.NotEqual(true, rest.IsChecked);
        Assert.Equal("Do this for the rest", rest.Content);
        return Task.CompletedTask;
    });
}
