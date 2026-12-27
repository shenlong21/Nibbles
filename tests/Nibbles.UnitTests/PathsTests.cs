using System.Diagnostics;
using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class PathsTests
{
    [Fact]
    public void Case_counts_in_a_path_only_where_the_file_system_minds_it()
    {
        bool ignored = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();
        Assert.Equal(ignored, Paths.Same("/work/Notes.md", "/work/notes.md"));
        Assert.True(Paths.Same("/work/notes.md", "/work/notes.md"));
        Assert.Equal(ignored, Paths.Key("/work/A") == Paths.Key("/work/a"));
    }

    private static string Sep(string path) => path.Replace('/', Path.DirectorySeparatorChar);

    [Fact]
    public void Within_is_the_folder_or_what_lies_under_it_and_not_a_name_that_only_begins_alike()
    {
        Assert.True(Paths.Within(Sep("/w/src/a.cs"), Sep("/w/src")));
        Assert.True(Paths.Within(Sep("/w/src"), Sep("/w/src/")));
        Assert.True(Paths.Within(Sep("/w/src/x/a.cs"), Sep("/w/src")));
        Assert.False(Paths.Within(Sep("/w/srcs/a.cs"), Sep("/w/src")));
        Assert.False(Paths.Within(Sep("/w/other/a.cs"), Sep("/w/src")));
        Assert.Equal(Paths.IgnoreCase, Paths.Within(Sep("/w/SRC/a.cs"), Sep("/w/src")));
    }

    [Fact]
    public void Moved_carries_a_file_or_what_is_under_a_folder_to_its_new_place()
    {
        Assert.Equal(Sep("/w/b.cs"), Paths.Moved(Sep("/w/a.cs"), Sep("/w/a.cs"), Sep("/w/b.cs")));
        Assert.Equal(Sep("/w/new/x/a.cs"), Paths.Moved(Sep("/w/old/x/a.cs"), Sep("/w/old"), Sep("/w/new/")));
        Assert.Null(Paths.Moved(Sep("/w/older/a.cs"), Sep("/w/old"), Sep("/w/new")));
        Assert.Equal(Paths.IgnoreCase ? Sep("/w/new/a.cs") : null, Paths.Moved(Sep("/w/OLD/a.cs"), Sep("/w/old"), Sep("/w/new")));
    }

    [Fact]
    public void A_folder_is_saved_under_one_key_with_or_without_its_last_separator() =>
        Assert.Equal(Paths.Key("/work/project"), Paths.Key("/work/project" + Path.DirectorySeparatorChar));

    [Fact]
    public void A_file_systems_root_holds_what_is_under_it()
    {
        string root = Path.GetPathRoot(Path.GetTempPath())!;
        string under = Path.Combine(root, "w", "a.cs");

        Assert.True(Paths.Within(under, root));
        Assert.Equal(Path.Combine(Path.GetTempPath(), "w", "a.cs"), Paths.Moved(under, root, Path.GetTempPath()));
    }

    [Fact]
    public void The_innermost_of_the_folders_that_hold_a_path_is_found()
    {
        string[] folders = [Sep("/w"), Sep("/w/src/"), Sep("/w/srcs"), Sep("/other")];

        Assert.Equal(Sep("/w/src/"), Paths.Innermost(Sep("/w/src/x/a.cs"), folders));
        Assert.Equal(Sep("/w"), Paths.Innermost(Sep("/w/a.cs"), folders));
        Assert.Null(Paths.Innermost(Sep("/none/a.cs"), folders));
    }

    [Fact]
    public void Real_follows_the_links_of_the_folders_above_too()
    {
        string folder = Directory.CreateTempSubdirectory("nibbles-real-").FullName;
        try
        {
            string target = Directory.CreateDirectory(Path.Combine(folder, "target", "sub")).Parent!.FullName;
            string link = Path.Combine(folder, "link"), outer = Path.Combine(folder, "outer");
            Link(link, target);
            // A link to a link.
            Link(outer, link);
            string real = Paths.Real(Path.Combine(target, "sub"));

            Assert.Equal(real, Paths.Real(Path.Combine(link, "sub") + Path.DirectorySeparatorChar));
            Assert.Equal(real, Paths.Real(Path.Combine(outer, "sub")));
            // What is not there stays as written, under where the link leads.
            Assert.Equal(Path.Combine(Paths.Real(target), "none", "a.md"), Paths.Real(Path.Combine(link, "none", "a.md")));

            // A link whose target has gone, and two that go round.
            string gone = Path.Combine(folder, "gone"), one = Path.Combine(folder, "one"), two = Path.Combine(folder, "two");
            Link(gone, Directory.CreateDirectory(Path.Combine(folder, "soon")).FullName);
            Directory.Delete(Path.Combine(folder, "soon"));
            Assert.Equal(Paths.Real(Path.Combine(folder, "soon")), Paths.Real(gone));
            Link(one, Directory.CreateDirectory(two).FullName);
            Directory.Delete(two);
            Link(two, one);
            Assert.Equal(Path.Combine(one, "a"), Paths.Real(Path.Combine(one, "a")));
        }
        finally
        {
            // On Windows a junction goes on its own first: a recursive delete stops at it. Linux's takes a link away, and
            // nothing through it.
            if (OperatingSystem.IsWindows())
            {
                foreach (DirectoryInfo junction in new DirectoryInfo(folder).GetDirectories().Where(made => made.LinkTarget is not null))
                {
                    junction.Delete();
                }
            }
            Directory.Delete(folder, true);
        }
    }

    /// <summary>A symbolic link to a folder; on Windows a junction, which needs no administrator.</summary>
    private static void Link(string link, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, target);
            return;
        }
        ProcessStartInfo command = new("cmd.exe", ["/c", "mklink", "/J", link, target]) { RedirectStandardOutput = true, CreateNoWindow = true };
        using Process made = Process.Start(command)!;
        made.StandardOutput.ReadToEnd();
        made.WaitForExit();
        Assert.Equal(0, made.ExitCode);
    }
}
