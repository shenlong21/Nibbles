using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class RecentPathsTests
{
    private static readonly string Root = Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "work");

    private static string P(string name) => Path.Combine(Root, name.Replace('/', Path.DirectorySeparatorChar));

    private static RecentPaths Opened(params string[] names)
    {
        RecentPaths list = new();
        foreach (string name in names)
        {
            list.Opened(P(name), Root);
        }
        return list;
    }

    [Fact]
    public void Opened_puts_first_once()
    {
        RecentPaths list = Opened("a.cs", "b.cs", "a.cs");

        Assert.Equal([P("a.cs"), P("b.cs")], list.Items);
    }

    [Fact]
    public void Outside_the_folder_is_not_kept()
    {
        RecentPaths list = new();

        Assert.False(list.Opened(Path.Combine(Path.GetPathRoot(Root)!, "other", "x.cs"), Root));
        Assert.False(list.Opened(Path.Combine(Path.GetPathRoot(Root)!, "workshop", "x.cs"), Root));
        Assert.False(list.Opened(Root, Root));
        Assert.False(list.Opened("", Root));
        Assert.True(list.Opened(P("sub/x.cs"), Root));
        Assert.Equal([P("sub/x.cs")], list.Items);
    }

    [Fact]
    public void Shown_leaves_out_the_front()
    {
        RecentPaths list = Opened("a.cs", "b.cs", "c.cs");

        Assert.Equal([P("c.cs"), P("a.cs")], list.Shown(P("b.cs"), _ => true));
        Assert.Equal(3, list.Shown(null, _ => true).Count);
    }

    [Fact]
    public void Shown_leaves_out_what_is_gone()
    {
        RecentPaths list = Opened("a.cs", "b.cs");

        Assert.Equal([P("a.cs")], list.Shown(null, path => path != P("b.cs")));
    }

    [Fact]
    public void At_most_25()
    {
        RecentPaths list = new();
        for (int i = 0; i < 40; i++)
        {
            list.Opened(P($"f{i}.cs"), Root);
        }

        Assert.Equal(25, list.Items.Count);
        Assert.Equal(P("f39.cs"), list.Items[0]);
        Assert.Equal(P("f15.cs"), list.Items[^1]);
    }

    [Fact]
    public void Compares_paths_as_the_system_does()
    {
        RecentPaths list = Opened("a.cs");
        list.Opened(P("A.cs"), Root);

        Assert.Equal(Paths.IgnoreCase ? 1 : 2, list.Items.Count);
    }

    [Fact]
    public void Forget_takes_a_file_off()
    {
        RecentPaths list = Opened("a.cs", "b.cs");

        Assert.True(list.Forget(P("a.cs")));
        Assert.Equal([P("b.cs")], list.Items);
    }

    [Fact]
    public void Move_file_and_folder()
    {
        RecentPaths list = Opened("a.cs", "sub/b.cs", "sub2/c.cs", "sub/deep/d.cs");

        list.Move(P("a.cs"), P("z.cs"));
        list.Move(P("sub"), P("moved"));

        Assert.Equal([P("moved/deep/d.cs"), P("sub2/c.cs"), P("moved/b.cs"), P("z.cs")], list.Items);
    }

    [Fact]
    public void Move_onto_a_held_file_keeps_one()
    {
        RecentPaths list = Opened("a.cs", "b.cs");

        list.Move(P("a.cs"), P("b.cs"));

        Assert.Equal([P("b.cs")], list.Items);
    }

    [Fact]
    public void Drop_file_and_folder()
    {
        RecentPaths list = Opened("a.cs", "sub/b.cs", "sub2/c.cs", "sub/deep/d.cs");

        list.Drop(P("sub"));
        Assert.Equal([P("sub2/c.cs"), P("a.cs")], list.Items);
        list.Drop(P("a.cs"));
        Assert.Equal([P("sub2/c.cs")], list.Items);
    }

    [Fact]
    public void Restore_drops_missing()
    {
        RecentPaths list = new();
        list.Restore([P("a.cs"), P("gone.cs"), "", P("b.cs"), P("a.cs")], path => path != P("gone.cs"));

        Assert.Equal([P("a.cs"), P("b.cs")], list.Items);
        Assert.Equal([P("a.cs"), P("b.cs")], list.Kept);
    }

    [Fact]
    public void Restore_goes_after_what_is_there()
    {
        RecentPaths list = Opened("new.cs");
        list.Restore([P("old.cs")], _ => true);

        Assert.Equal([P("new.cs"), P("old.cs")], list.Items);
    }
}
