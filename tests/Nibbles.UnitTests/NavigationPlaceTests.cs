using Nibbles.Core.Text;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class NavigationPlaceTests
{
    [Theory]
    [InlineData("12", 12, 1)]
    [InlineData(" 12:5 ", 12, 5)]
    [InlineData("12,5", 12, 5)]
    [InlineData("12:", 12, 1)]
    [InlineData("0", 1, 1)]
    [InlineData("0:0", 1, 1)]
    public void A_line_and_column_are_read(string typed, int line, int column)
    {
        Assert.Equal((line, column), LinePlace.Typed(typed));
    }

    [Theory]
    [InlineData(":5", 5)]
    [InlineData(" : 7", 7)]
    [InlineData(",3", 3)]
    public void A_column_alone_is_on_the_line_the_caret_is_on(string typed, int column)
    {
        Assert.Equal((null, column), LinePlace.Typed(typed));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(":")]
    [InlineData("abc")]
    [InlineData("a:5")]
    [InlineData("-1")]
    [InlineData("1:2:3")]
    [InlineData("1:x")]
    public void What_names_no_place_is_none(string typed)
    {
        Assert.Null(LinePlace.Typed(typed));
    }

    [Fact]
    public void Last_edit_goes_back_through_the_files_edited_and_a_new_edit_starts_again_from_the_latest()
    {
        PlaceHistory history = new();
        Place a = new("/work/a.txt", 3, 1), b = new("/work/b.txt", 10, 4), c = new("/work/c.txt", 1, 1);
        history.Edited(a);
        history.Edited(b);

        // The caret is in c.txt, which was opened and not edited.
        Assert.Equal(b, history.LastEdit(c, _ => true));
        Assert.Equal(a, history.LastEdit(b, _ => true));
        Assert.Null(history.LastEdit(a, _ => true));

        Place d = new("/work/d.txt", 40, 2);
        history.Edited(d);
        Assert.Equal(d, history.LastEdit(c, _ => true));
        Assert.Equal(b, history.LastEdit(d, _ => true));
    }

    [Fact]
    public void Places_in_a_file_that_moved_follow_it()
    {
        const string Old = "/none/Untitled-1.txt", New = "/folder/Untitled-2.txt";
        PlaceHistory history = new();
        Place early = new(Old, 3, 1), other = new("/work/b.txt", 10, 4), late = new(Old, 80, 1);
        history.Edited(early);
        history.Left(early);
        history.Left(other);
        // Back from the late place puts it ahead.
        Assert.Equal(other, history.Back(late, _ => true));

        history.Moved(Old, New);

        // Behind, ahead and edited: another file may be at the old path by now.
        Assert.Equal(late with { File = New }, history.Forward(other, _ => true));
        Assert.Equal(other, history.Back(late with { File = New }, _ => true));
        Assert.Equal(early with { File = New }, history.Back(other, _ => true));
        Assert.Equal(early with { File = New }, history.LastEdit(null, _ => true));
    }

    [Fact]
    public void Edits_close_together_are_one_place_and_the_place_the_caret_is_at_is_passed_over()
    {
        PlaceHistory history = new();
        history.Edited(new Place("/work/a.txt", 3, 1));
        history.Edited(new Place("/work/a.txt", 5, 9));
        history.Edited(new Place("/work/a.txt", 60, 2));

        Place far = new("/work/a.txt", 60, 2);
        Assert.Equal(new Place("/work/a.txt", 5, 9), history.LastEdit(far, _ => true));
        Assert.Null(history.LastEdit(new Place("/work/a.txt", 5, 9), _ => true));
    }

    [Fact]
    public void A_place_where_the_caret_already_is_is_passed_over_for_the_one_before()
    {
        PlaceHistory history = new();
        history.Edited(new Place("/work/a.txt", 3, 1));
        history.Edited(new Place("/work/b.txt", 8, 1));

        Assert.Equal(new Place("/work/a.txt", 3, 1), history.LastEdit(new Place("/work/b.txt", 9, 1), _ => true));
    }

    [Fact]
    public void A_file_that_is_gone_is_passed_over_and_forgotten()
    {
        PlaceHistory history = new();
        history.Edited(new Place("/work/a.txt", 3, 1));
        history.Edited(new Place("/work/gone.txt", 3, 1));
        history.Edited(new Place("/work/c.txt", 3, 1));

        Assert.Equal(new Place("/work/c.txt", 3, 1), history.LastEdit(null, _ => true));
        Assert.Equal(new Place("/work/a.txt", 3, 1), history.LastEdit(null, file => !file.EndsWith("gone.txt", StringComparison.Ordinal)));
        history.Edited(new Place("/work/c.txt", 90, 1));
        Assert.Equal(new Place("/work/c.txt", 90, 1), history.LastEdit(null, _ => true));
        Assert.Equal(new Place("/work/c.txt", 3, 1), history.LastEdit(null, _ => true));
        Assert.Equal(new Place("/work/a.txt", 3, 1), history.LastEdit(null, _ => true));
        Assert.Null(history.LastEdit(null, _ => true));
    }

    [Fact]
    public void Last_edit_does_not_touch_back_and_forward()
    {
        PlaceHistory history = new();
        history.Left(new Place("/work/a.txt", 1, 1));
        history.Edited(new Place("/work/b.txt", 1, 1));

        Assert.NotNull(history.LastEdit(null, _ => true));
        Assert.True(history.CanGoBack);
        Assert.False(history.CanGoForward);
    }
}
