using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class BookmarkListTests
{
    private static string P(string name) => Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "w", name.Replace('/', Path.DirectorySeparatorChar));

    private static List<string> Told(BookmarkList list)
    {
        List<string> told = [];
        list.Changed += told.Add;
        return told;
    }

    [Fact]
    public void Toggle_adds_then_removes()
    {
        BookmarkList list = new();
        List<string> told = Told(list);

        Assert.True(list.Toggle(P("a.cs"), 3));
        Assert.Equal(3, Assert.Single(list.All).Line);
        Assert.False(list.Toggle(P("a.cs"), 3));

        Assert.Empty(list.All);
        Assert.Equal([P("a.cs"), P("a.cs")], told);
    }

    [Fact]
    public void ToggleNumbered_numbers_a_plain_one_or_a_new_line()
    {
        BookmarkList list = new();
        list.Toggle(P("a.cs"), 2);

        Assert.True(list.ToggleNumbered(P("a.cs"), 2, 4));
        Assert.True(list.ToggleNumbered(P("a.cs"), 7, 0));

        Assert.Equal(4, list.At(P("a.cs"), 2)!.Digit);
        Assert.Equal(0, list.Numbered(0)!.Digit);
        Assert.Equal(2, list.All.Count);
    }

    [Fact]
    public void ToggleNumbered_takes_the_digit_from_the_line_that_had_it()
    {
        BookmarkList list = new();
        list.ToggleNumbered(P("a.cs"), 1, 5);

        list.ToggleNumbered(P("b.cs"), 8, 5);

        Assert.Equal(8, list.Numbered(5)!.Line);
        Assert.Equal(P("b.cs"), list.Numbered(5)!.Path);
        Assert.Single(list.All);
    }

    [Fact]
    public void ToggleNumbered_on_its_own_line_removes_it()
    {
        BookmarkList list = new();
        list.ToggleNumbered(P("a.cs"), 1, 5);

        Assert.False(list.ToggleNumbered(P("a.cs"), 1, 5));

        Assert.Empty(list.All);
    }

    [Fact]
    public void Carried_moves_lines_and_tells_the_file()
    {
        BookmarkList list = new();
        list.Toggle(P("a.cs"), 1);
        list.Toggle(P("b.cs"), 1);
        List<string> told = Told(list);

        list.Carried(P("a.cs"), [(list.At(P("a.cs"), 1)!, 6)]);

        Assert.Equal(6, list.In(P("a.cs")).Single().Line);
        Assert.Equal(1, list.In(P("b.cs")).Single().Line);
        Assert.Equal([P("a.cs")], told);
    }

    [Fact]
    public void Carried_merges_keeping_the_numbered()
    {
        BookmarkList list = new();
        list.Toggle(P("a.cs"), 1);
        list.ToggleNumbered(P("a.cs"), 2, 7);
        list.Toggle(P("a.cs"), 3);
        Bookmark plain = list.At(P("a.cs"), 1)!, numbered = list.At(P("a.cs"), 2)!, other = list.At(P("a.cs"), 3)!;

        list.Carried(P("a.cs"), [(plain, 4), (numbered, 4)]);

        Assert.Equal(2, list.All.Count);
        Assert.Same(numbered, list.At(P("a.cs"), 4));
        Assert.Same(other, list.At(P("a.cs"), 3));

        // Two plain ones: the older stays.
        list.Carried(P("a.cs"), [(other, 4)]);
        Assert.Single(list.All);
    }

    [Fact]
    public void Carried_with_nothing_moved_tells_nothing()
    {
        BookmarkList list = new();
        list.Toggle(P("a.cs"), 1);
        List<string> told = Told(list);

        list.Carried(P("a.cs"), [(list.All[0], 1)]);

        Assert.Empty(told);
    }

    [Fact]
    public void Next_orders_by_path_then_line_and_wraps()
    {
        BookmarkList list = new();
        list.Toggle(P("b.cs"), 2);
        list.Toggle(P("a.cs"), 9);
        list.Toggle(P("a.cs"), 1);

        Assert.Equal(9, list.Next(P("a.cs"), 1, 1)!.Line);
        Assert.Equal(P("b.cs"), list.Next(P("a.cs"), 9, 1)!.Path);
        Assert.Equal(1, list.Next(P("b.cs"), 2, 1)!.Line);
        Assert.Equal(P("b.cs"), list.Next(P("a.cs"), 1, -1)!.Path);
        Assert.Equal(9, list.Next(P("b.cs"), 2, -1)!.Line);
        // From a line between two, and a file with none.
        Assert.Equal(9, list.Next(P("a.cs"), 5, 1)!.Line);
        Assert.Equal(1, list.Next(P("a.cs"), 5, -1)!.Line);
        Assert.Equal(P("b.cs"), list.Next(P("aa.cs"), 0, 1)!.Path);
    }

    [Fact]
    public void Next_from_no_file_goes_to_the_first_or_the_last_and_with_none_is_null()
    {
        BookmarkList list = new();
        Assert.Null(list.Next(null, 0, 1));
        list.Toggle(P("a.cs"), 1);
        list.Toggle(P("b.cs"), 2);

        Assert.Equal(P("a.cs"), list.Next(null, 0, 1)!.Path);
        Assert.Equal(P("b.cs"), list.Next(null, 0, -1)!.Path);
    }

    [Fact]
    public void Move_file_and_folder()
    {
        BookmarkList list = new();
        list.Toggle(P("src/a.cs"), 1);
        list.Toggle(P("src/sub/b.cs"), 2);
        list.Toggle(P("srcs/c.cs"), 3);
        List<string> told = Told(list);

        list.Move(P("src/a.cs"), P("src/z.cs"));
        list.Move(P("src"), P("lib"));

        Assert.Equal([P("lib/z.cs"), P("lib/sub/b.cs"), P("srcs/c.cs")], list.All.Select(mark => mark.Path));
        Assert.Contains(P("lib/sub/b.cs"), told);
    }

    [Fact]
    public void Drop_file_and_folder()
    {
        BookmarkList list = new();
        list.Toggle(P("src/a.cs"), 1);
        list.Toggle(P("src/sub/b.cs"), 2);
        list.Toggle(P("srcs/c.cs"), 3);
        list.Toggle(P("d.cs"), 4);

        list.Drop(P("d.cs"));
        list.Drop(P("src"));

        Assert.Equal(P("srcs/c.cs"), Assert.Single(list.All).Path);
    }

    [Fact]
    public void Kept_and_Restore_round_trip_in_the_order_made()
    {
        BookmarkList list = new();
        list.Toggle(P("b.cs"), 2);
        list.ToggleNumbered(P("a.cs"), 5, 3);

        BookmarkList back = new();
        back.Restore(list.Kept, _ => true);

        Assert.Equal(list.Kept, back.Kept);
        Assert.Equal(3, back.Numbered(3)!.Digit);
    }

    [Fact]
    public void Restore_drops_missing_and_keeps_a_taken_digit()
    {
        BookmarkList list = new();
        list.ToggleNumbered(P("a.cs"), 1, 2);

        list.Restore(
        [
            new KeptBookmark(P("gone.cs"), 0),
            new KeptBookmark(P("b.cs"), 4, 2),
            new KeptBookmark(P("a.cs"), 1),
            new KeptBookmark(P("c.cs"), -5),
        ],
        path => !path.EndsWith("gone.cs", StringComparison.Ordinal));

        Assert.Equal([P("a.cs"), P("b.cs"), P("c.cs")], list.All.Select(mark => mark.Path));
        Assert.Equal(P("a.cs"), list.Numbered(2)!.Path);
        Assert.Null(list.At(P("b.cs"), 4)!.Digit);
        Assert.Equal(0, list.At(P("c.cs"), 0)!.Line);
    }

    [Fact]
    public void Clear_tells_each_file_once()
    {
        BookmarkList list = new();
        list.Toggle(P("a.cs"), 1);
        list.Toggle(P("a.cs"), 2);
        list.Toggle(P("b.cs"), 1);
        List<string> told = Told(list);

        list.Clear();

        Assert.Empty(list.All);
        Assert.Equal(2, told.Count);
    }

    [Fact]
    public void Paths_are_told_apart_only_as_the_file_system_tells_them()
    {
        BookmarkList list = new();
        list.Toggle(P("a.cs"), 1);

        Assert.Equal(!Paths.IgnoreCase, list.Toggle(P("A.cs"), 1));
    }
}
