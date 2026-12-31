using System.Diagnostics;
using Nibbles.Core.Files;
using Nibbles.Core.Trust;
using Nibbles.Tests;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Which folder is asked about, and how far an answer reaches (R8, R9, R14).</summary>
public sealed class TrustPlaceTests : IDisposable
{
    private readonly TrustTree tree = new();

    public void Dispose() => tree.Dispose();

    [Fact]
    public void A_folder_in_no_repository_is_asked_about_itself_with_all_below_it()
    {
        TrustedFolders trust = tree.Trust();
        string folder = tree.Folder("work/plain");
        string below = tree.Folder("work/plain/deeper");

        TrustPlace place = trust.Look(folder).Place!;
        Assert.Equal((folder, null, folder, true, tree.Real("work")), (place.Folder, place.Top, place.Covers, place.CoversBelow, place.Parent));

        trust.Trust(folder);
        Assert.NotNull(trust.Look(below).Grant);
        Assert.Null(trust.Look(tree.Folder("work/neighbour")).Grant);
    }

    [Fact]
    public void A_folder_in_a_repository_is_answered_for_by_its_top_and_a_nested_clone_by_itself()
    {
        TrustedFolders trust = tree.Trust();
        string top = tree.Repository("work/repo");
        string inside = tree.Folder("work/repo/src/deep");
        string nested = tree.Repository("work/repo/vendor/other");

        TrustPlace place = trust.Look(inside).Place!;
        Assert.Equal((inside, top, top, null), (place.Folder, place.Top, place.Covers, place.History));
        Assert.Equal(tree.Real("work"), place.Parent);

        trust.Trust(inside);
        Assert.Equal([top], trust.Answers.Trusted);
        Assert.Equal(top, trust.Look(inside).Grant!.Top);
        Assert.NotNull(trust.Look(top).Grant);

        TrustPlace other = trust.Look(nested).Place!;
        Assert.Equal((nested, nested), (other.Top, other.Covers));
    }

    [Fact]
    public void A_worktree_or_a_submodule_is_answered_for_by_its_own_top_and_names_where_its_history_is_kept()
    {
        TrustedFolders trust = tree.Trust();
        string main = tree.Repository("work/main");
        string kept = tree.Folder("work/main/.git/worktrees/side");
        string worktree = tree.Folder("work/side");
        File.WriteAllText(Path.Combine(worktree, ".git"), $"gitdir: {kept}\n");

        TrustPlace side = trust.Look(tree.Folder("work/side/src")).Place!;
        Assert.Equal((worktree, worktree, kept), (side.Top, side.Covers, side.History));

        string modules = tree.Folder("work/main/.git/modules/lib");
        string submodule = tree.Folder("work/main/lib");
        File.WriteAllText(Path.Combine(submodule, ".git"), "gitdir: ../.git/modules/lib\r\n");

        TrustPlace lib = trust.Look(submodule).Place!;
        Assert.Equal((submodule, submodule, modules), (lib.Top, lib.Covers, lib.History));
        Assert.Equal(main, lib.Parent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a pointer")]
    [InlineData("gitdir:   \n")]
    public void A_git_file_that_names_no_place_makes_no_top(string content)
    {
        string outer = tree.Repository("work/outer");
        File.WriteAllText(Path.Combine(tree.Folder("work/outer/in"), ".git"), content);

        Assert.Equal(outer, tree.Trust().Look(tree.Folder("work/outer/in")).Place!.Top);
    }

    [Fact]
    public void The_home_folder_a_folder_that_holds_it_and_a_disk_are_trusted_alone()
    {
        TrustedFolders trust = tree.Trust();
        foreach (string wide in new[] { tree.Home, tree.Real("users"), Path.GetPathRoot(tree.Home)! })
        {
            TrustPlace place = trust.Look(wide).Place!;
            Assert.False(place.CoversBelow, $"an answer for {wide} would take in the person's whole home");

            trust.Trust(wide);
            Assert.NotNull(trust.Look(wide).Grant);
        }
        Assert.Null(trust.Look(tree.Folder("users/me/downloads")).Grant);
        Assert.Null(trust.Look(tree.Folder("users/other")).Grant);
    }

    [Fact]
    public void A_disk_that_does_not_hold_the_home_folder_is_trusted_alone_too()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        Predicate<string> alone = TrustPlace.Alone(tree.Home);
        string drive = tree.Home.StartsWith('Q') ? "R:" : "Q:";

        Assert.True(alone(drive + @"\"));
        Assert.True(alone(@"\\server\share"));
        Assert.False(alone(drive + @"\work"));
    }

    [Fact]
    public void A_folder_in_a_home_kept_in_Git_is_trusted_with_what_is_below_it_and_Git_works_at_the_home()
    {
        TrustedFolders trust = tree.Trust();
        tree.Repository("users/me");
        string project = tree.Folder("users/me/project");
        string below = tree.Folder("users/me/project/sub");

        TrustPlace place = trust.Look(project).Place!;
        Assert.Equal((tree.Home, true, project, true), (place.Top, place.TopIsWide, place.Covers, place.CoversBelow));

        TrustGrant grant = trust.Trust(project);
        Assert.Equal(tree.Home, grant.Top);
        Assert.NotNull(trust.Look(below).Grant);
        Assert.Null(trust.Look(tree.Home).Grant);
        Assert.Null(trust.Look(tree.Folder("users/me/elsewhere")).Grant);
    }

    [Fact]
    public void The_parent_is_not_offered_where_it_is_a_disk_the_home_folder_or_holds_it()
    {
        TrustedFolders trust = tree.Trust();
        string disk = Path.GetPathRoot(tree.Home)!;

        foreach (string folder in new[] { disk, tree.Home, tree.Folder("users/me/child"), tree.Folder("users/other") })
        {
            TrustPlace place = trust.Look(folder).Place!;
            Assert.True(place.Parent is null, $"{folder} offers to trust {place.Parent}");
            Assert.Throws<ArgumentException>(() => trust.Answer(place, TrustAnswer.TrustParent));
        }
        Assert.Equal(tree.Real("users/me/child"), trust.Look(tree.Folder("users/me/child/grandchild")).Place!.Parent);
    }

    [Fact]
    public void Where_the_home_folder_is_not_known_no_folder_takes_in_what_is_below_it()
    {
        TrustedFolders trust = Trusting.Folders(() => "", tree.Folder("kept"));
        string folder = tree.Folder("work/plain");
        trust.Trust(folder);

        Assert.False(trust.Look(folder).Place!.CoversBelow);
        Assert.Null(trust.Look(tree.Folder("work/plain/deeper")).Grant);
    }

    [Fact]
    public void A_folder_that_is_not_there_or_is_not_named_in_full_is_not_trusted()
    {
        TrustedFolders trust = tree.Trust();
        trust.Trust(tree.Folder("work"));

        foreach (string doubt in new[] { "", ".", "work", Path.Combine(tree.Real("work"), "gone"), Path.Combine(tree.Real("work"), "nul\0") })
        {
            Assert.Equal(new TrustLook(null, null, null), trust.Look(doubt));
        }
    }

    [Fact]
    public void Windows_long_path_prefix_does_not_make_the_home_folder_another_folder()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        TrustedFolders trust = tree.Trust();
        TrustPlace place = trust.Look(@"\\?\" + tree.Home).Place!;

        Assert.Equal((tree.Home, false), (place.Folder, place.CoversBelow));
    }

    [Fact]
    public void A_path_with_more_links_than_are_followed_is_not_trusted()
    {
        TrustedFolders trust = tree.Trust();
        string trusted = tree.Folder("work/trusted");
        trust.Trust(trusted);
        // Windows follows more links than Paths.Real does, so such a path still looks like a folder that is there.
        string at = tree.Folder("outside");
        for (int i = 0; i < 45; i++)
        {
            at = tree.Link($"work/trusted/link{i}", at);
        }

        Assert.Null(trust.Look(at).Grant);
    }

    [Fact]
    public void A_link_is_judged_by_where_it_leads()
    {
        TrustedFolders trust = tree.Trust();
        string trusted = tree.Folder("work/trusted");
        string outside = tree.Folder("outside");
        string into = tree.Link("into", trusted);
        string outOf = tree.Link("work/trusted/out", outside);
        trust.Trust(trusted);

        TrustLook through = trust.Look(into);
        Assert.NotNull(through.Grant);
        Assert.Equal((into, trusted), (through.Place!.Named, through.Place.Folder));
        Assert.Null(trust.Look(outOf).Grant);

        // Trusting by the link's name keeps the place it leads to, not the name.
        trust.Trust(outOf);
        Assert.Contains(outside, trust.Answers.Trusted);
        Assert.DoesNotContain(outOf, trust.Answers.Trusted);
    }

    [Fact]
    public void Case_tells_two_folders_apart_only_where_the_disk_does()
    {
        TrustedFolders trust = tree.Trust();
        string folder = tree.Folder("work/Project");
        trust.Trust(folder);
        string other = Path.Combine(tree.Real("work"), "project");

        if (Paths.IgnoreCase)
        {
            Assert.NotNull(trust.Look(other).Grant);
        }
        else
        {
            Directory.CreateDirectory(other);
            Assert.Null(trust.Look(other).Grant);
        }
    }
}

/// <summary>A scratch tree for the tests of trust, with a home folder of its own at users/me.</summary>
internal sealed class TrustTree : IDisposable
{
    private readonly string root = Paths.Real(Directory.CreateTempSubdirectory("nibbles-place-").FullName);
    private readonly List<string> links = [];

    public TrustTree() => Home = Folder("users/me");

    public string Home { get; }

    public string Real(string path) => Path.GetFullPath(Path.Combine(root, path));

    public string Folder(string path) => Directory.CreateDirectory(Real(path)).FullName;

    public string Repository(string path)
    {
        Folder(path + "/.git");
        return Real(path);
    }

    public TrustedFolders Trust() => Trusting.Folders(() => Home, root);

    /// <summary>A symbolic link to a folder; on Windows a junction, which needs no administrator.</summary>
    public string Link(string path, string target)
    {
        string link = Real(path);
        links.Add(link);
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, target);
            return link;
        }
        ProcessStartInfo command = new("cmd.exe", ["/c", "mklink", "/J", link, target]) { RedirectStandardOutput = true, CreateNoWindow = true };
        using Process made = Process.Start(command)!;
        made.StandardOutput.ReadToEnd();
        made.WaitForExit();
        Assert.Equal(0, made.ExitCode);
        return link;
    }

    public void Dispose()
    {
        // The links go first, each by itself: a recursive delete stops at a junction.
        foreach (string link in Enumerable.Reverse(links))
        {
            if (OperatingSystem.IsWindows())
            {
                Directory.Delete(link);
            }
            else
            {
                // A link there is a file, and one that leads through too many others is no folder to the system.
                File.Delete(link);
            }
        }
        Directory.Delete(root, true);
    }
}
