using System.Text.Json;
using Nibbles.Core.Features;
using Nibbles.Core.Files;
using Nibbles.Core.State;
using Nibbles.Core.Trust;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>The switch is the whole app's, so the test that turns it runs by itself.</summary>
[CollectionDefinition(nameof(FolderTrustSwitch), DisableParallelization = true)]
public sealed class FolderTrustSwitch;

/// <summary>The answers, their file, and the grants that end with them (R8, R12, R13, R15).</summary>
[Collection(nameof(FolderTrustSwitch))]
public sealed class TrustedFoldersTests : IDisposable
{
    private readonly TrustTree tree = new();

    public void Dispose() => tree.Dispose();

    private string Kept => tree.Real("trust.json");

    private TrustedFolders Load() => new(new KeptFile(Kept), () => tree.Home);

    private static void Say(TrustedFolders trust, string folder, TrustAnswer answer) => Assert.True(trust.Answer(trust.Look(folder).Place!, answer));

    [Fact]
    public void Both_answers_are_there_at_the_next_start()
    {
        string yes = tree.Folder("work/yes"), no = tree.Folder("work/no"), unasked = tree.Folder("work/unasked");
        TrustedFolders first = Load();
        Say(first, yes, TrustAnswer.Trust);
        Say(first, no, TrustAnswer.Refuse);

        TrustedFolders next = Load();

        Assert.Equal(true, next.Look(yes).Answer);
        Assert.NotNull(next.Look(yes).Grant);
        Assert.Equal(false, next.Look(no).Answer);
        Assert.Null(next.Look(no).Grant);
        Assert.Null(next.Look(unasked).Answer);
        Assert.Null(next.Look(unasked).Grant);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"Trusted":5}""")]
    [InlineData("""{"Trusted":[5]}""")]
    public void A_damaged_list_trusts_nothing_and_is_set_aside(string content)
    {
        File.WriteAllText(Kept, content);

        TrustedFolders trust = Load();

        Assert.Equal(KeptState.Damaged, trust.Kept.State);
        Assert.Empty(trust.Answers.Trusted);
        Assert.Null(trust.Look(tree.Folder("work")).Grant);
        Assert.Equal(content, File.ReadAllText(Kept + ".bad"));
    }

    [Fact]
    public void A_held_list_trusts_nothing_and_is_not_written_over_while_answers_hold_for_the_run()
    {
        string folder = tree.Folder("work");
        Say(Load(), folder, TrustAnswer.Trust);
        string content = File.ReadAllText(Kept);
        TrustedFolders trust;
        using (new FileStream(Kept, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            trust = Load();
        }

        Assert.Equal(KeptState.Held, trust.Kept.State);
        Assert.Null(trust.Look(folder).Grant);
        Assert.False(trust.Answer(trust.Look(folder).Place!, TrustAnswer.Refuse));
        Assert.Equal(false, trust.Look(folder).Answer);
        Assert.Equal(content, File.ReadAllText(Kept));
    }

    [Fact]
    public void An_answer_the_disk_refuses_still_holds_and_is_told()
    {
        string folder = tree.Folder("work");
        TrustedFolders trust = Load();
        // A folder where the file would go: no system writes a file onto one.
        Directory.CreateDirectory(Kept);

        Assert.False(trust.Answer(trust.Look(folder).Place!, TrustAnswer.Trust));
        TrustGrant grant = trust.Look(folder).Grant!;

        Assert.False(trust.TakeBack(folder));
        Assert.True(grant.Ended.IsCancellationRequested);
    }

    [Fact]
    public void An_answer_is_on_disk_by_the_time_anyone_hears_of_it()
    {
        string folder = tree.Folder("work");
        TrustedFolders trust = Load();
        bool writtenWhenTold = false;
        trust.Changed += () => writtenWhenTold = File.Exists(Kept);

        Say(trust, folder, TrustAnswer.Trust);

        Assert.True(writtenWhenTold);
    }

    [Fact]
    public void An_entry_that_is_empty_or_no_full_path_matches_nothing()
    {
        string folder = tree.Folder("work");
        File.WriteAllText(Kept, """{"Trusted":["",null,"work",".","..","\\"],"Refused":null}""");

        TrustedFolders trust = Load();

        Assert.Equal(KeptState.Read, trust.Kept.State);
        // "\" alone is no full path on Windows; on Linux it is a file name, and no full path either.
        Assert.Empty(trust.Answers.Trusted);
        Assert.Null(trust.Look(folder).Grant);
    }

    [Fact]
    public void A_no_holds_for_a_folder_that_is_in_both_lists()
    {
        string folder = tree.Folder("work");
        string entry = JsonSerializer.Serialize(folder);
        File.WriteAllText(Kept, $$"""{"Trusted":[{{entry}}],"Refused":[{{entry}}]}""");

        TrustedFolders trust = Load();

        Assert.Equal(false, trust.Look(folder).Answer);
        Assert.Empty(trust.Answers.Trusted);
    }

    [Fact]
    public void The_nearest_answer_holds()
    {
        TrustedFolders trust = Load();
        string outer = tree.Folder("work"), middle = tree.Folder("work/a"), inner = tree.Folder("work/a/b");
        Say(trust, outer, TrustAnswer.Trust);
        Say(trust, middle, TrustAnswer.Refuse);

        Assert.NotNull(trust.Look(outer).Grant);
        Assert.Null(trust.Look(inner).Grant);

        Say(trust, inner, TrustAnswer.Trust);
        Assert.NotNull(trust.Look(inner).Grant);
        Assert.Null(trust.Look(middle).Grant);
    }

    [Fact]
    public void A_yes_given_before_a_folder_came_into_a_repository_asks_again()
    {
        TrustedFolders trust = Load();
        string folder = tree.Folder("work/a");
        Say(trust, folder, TrustAnswer.Trust);
        tree.Repository("work");

        TrustLook now = trust.Look(folder);

        Assert.Null(now.Answer);
        Assert.Null(now.Grant);
    }

    [Fact]
    public void Trust_takes_away_a_no_that_stood_nearer_than_the_top()
    {
        TrustedFolders trust = Load();
        string folder = tree.Folder("work/repo/a");
        Say(trust, folder, TrustAnswer.Refuse);
        tree.Repository("work/repo");

        Say(trust, folder, TrustAnswer.Trust);

        Assert.NotNull(trust.Look(folder).Grant);
        Assert.Empty(trust.Answers.Refused);
    }

    [Fact]
    public void Trust_Parent_Folder_takes_in_the_folder_and_leaves_its_neighbours_noes()
    {
        TrustedFolders trust = Load();
        string one = tree.Repository("work/one"), two = tree.Repository("work/two");
        Say(trust, one, TrustAnswer.Refuse);
        Say(trust, two, TrustAnswer.Refuse);

        Say(trust, one, TrustAnswer.TrustParent);

        Assert.NotNull(trust.Look(one).Grant);
        Assert.Null(trust.Look(two).Grant);
        Assert.NotNull(trust.Look(tree.Repository("work/three")).Grant);
    }

    /// <summary>The parent's yes takes the no out, so the submodule needs none of its own, which would outlive the parent's.</summary>
    [Fact]
    public void Trust_Parent_Folder_on_a_submodule_of_a_refused_repository_goes_with_the_parents_yes()
    {
        TrustedFolders trust = Load();
        string main = tree.Repository("main"), submodule = tree.Folder("main/lib");
        tree.Folder("main/.git/modules/lib");
        File.WriteAllText(Path.Combine(submodule, ".git"), "gitdir: ../.git/modules/lib\n");
        Say(trust, main, TrustAnswer.Refuse);

        Say(trust, submodule, TrustAnswer.TrustParent);

        Assert.NotNull(trust.Look(submodule).Grant);
        Assert.Equal([main], trust.Answers.Trusted, Paths.Comparer);
        trust.TakeBack(main);
        Assert.Null(trust.Look(submodule).Grant);
    }

    /// <summary>A worktree works with the settings of the repository that keeps its history.</summary>
    [Fact]
    public void A_no_where_the_history_is_kept_holds_for_a_worktree_trusted_only_by_what_is_above_it()
    {
        TrustedFolders trust = Load();
        string main = tree.Repository("main"), worktree = tree.Folder("work/linked");
        File.WriteAllText(Path.Combine(worktree, ".git"), $"gitdir: {tree.Folder("main/.git/worktrees/linked")}\n");
        Say(trust, tree.Folder("work"), TrustAnswer.Trust);
        TrustGrant before = trust.Look(worktree).Grant!;

        Say(trust, main, TrustAnswer.Refuse);

        Assert.True(before.Ended.IsCancellationRequested);
        Assert.Null(trust.Look(worktree).Grant);
        Assert.Equal(false, trust.Look(worktree).Answer);

        // The question names where the history is kept, so either yes to it is enough, now and at the next start.
        foreach (TrustAnswer yes in new[] { TrustAnswer.Trust, TrustAnswer.TrustParent })
        {
            Say(trust, worktree, yes);
            Assert.NotNull(trust.Look(worktree).Grant);
            Assert.NotNull(Load().Look(worktree).Grant);
            Assert.Null(trust.Look(main).Grant);
            trust.TakeBack(worktree);
            Assert.Null(trust.Look(worktree).Grant);
        }
    }

    [Fact]
    public void Trust_taken_back_ends_the_grants_that_stood_on_it_and_no_other()
    {
        TrustedFolders trust = Load();
        string folder = tree.Folder("work/a"), below = tree.Folder("work/a/b"), other = tree.Folder("work/other");
        Say(trust, folder, TrustAnswer.Trust);
        Say(trust, other, TrustAnswer.Trust);
        TrustGrant grant = trust.Look(folder).Grant!, under = trust.Look(below).Grant!, apart = trust.Look(other).Grant!;
        Assert.Same(grant, trust.Look(folder).Grant);
        bool endedWhenTold = false;
        bool heldWhenTold = false;
        trust.Changed += () =>
        {
            endedWhenTold = grant.Ended.IsCancellationRequested;
            // Raised outside the lock: another thread can ask meanwhile.
            heldWhenTold = !Task.Run(() => trust.Answers).Wait(TimeSpan.FromSeconds(5));
        };

        Assert.True(trust.TakeBack(folder));

        Assert.True(endedWhenTold);
        Assert.False(heldWhenTold, "Changed is raised inside the lock");
        Assert.True(under.Ended.IsCancellationRequested);
        Assert.False(apart.Ended.IsCancellationRequested);
        Assert.Null(trust.Look(folder).Grant);
        Assert.Null(Load().Look(folder).Grant);
    }

    [Fact]
    public void A_no_ends_the_grant_and_a_later_yes_gives_a_new_one()
    {
        TrustedFolders trust = Load();
        string folder = tree.Folder("work");
        Say(trust, folder, TrustAnswer.Trust);
        TrustGrant first = trust.Look(folder).Grant!;

        Say(trust, folder, TrustAnswer.Refuse);
        Assert.True(first.Ended.IsCancellationRequested);
        Say(trust, folder, TrustAnswer.Trust);

        Assert.False(trust.Look(folder).Grant!.Ended.IsCancellationRequested);
    }

    [Fact]
    public void With_the_switch_off_every_folder_is_granted_and_on_again_only_the_trusted_keep_theirs()
    {
        TrustedFolders trust = Load();
        string yes = tree.Folder("work/yes"), no = tree.Folder("work/no"), unasked = tree.Folder("work/unasked");
        string gone = tree.Real("work/yes/gone");
        Say(trust, yes, TrustAnswer.Trust);
        Say(trust, no, TrustAnswer.Refuse);
        int told = 0;
        trust.Changed += () => told++;
        try
        {
            AppFeatures.FolderTrust.Turn(false);
            Assert.Equal(1, told);
            TrustGrant kept = trust.Look(yes).Grant!, refused = trust.Look(no).Grant!, never = trust.Look(unasked).Grant!;
            TrustGrant missing = trust.Look(gone).Grant!;
            Assert.Null(trust.Look("work").Grant);

            AppFeatures.FolderTrust.Turn(true);

            Assert.Equal(2, told);
            Assert.False(kept.Ended.IsCancellationRequested);
            Assert.True(refused.Ended.IsCancellationRequested);
            Assert.True(never.Ended.IsCancellationRequested);
            Assert.True(missing.Ended.IsCancellationRequested);
            Assert.Null(trust.Look(unasked).Grant);
            Assert.Equal(false, trust.Look(no).Answer);
        }
        finally
        {
            AppFeatures.FolderTrust.Turn(true);
        }
    }

    /// <summary>What is asked beforehand is what is then done.</summary>
    [Theory]
    [InlineData("work/yes")]
    [InlineData("work")]
    [InlineData("work/yes/below")]
    public void A_grant_holds_without_an_answer_exactly_where_taking_it_back_leaves_it(string forgotten)
    {
        TrustedFolders trust = Load();
        string above = tree.Folder("work"), yes = tree.Folder("work/yes"), below = tree.Folder("work/yes/below");
        Say(trust, above, TrustAnswer.Trust);
        Say(trust, yes, TrustAnswer.Trust);
        TrustGrant[] grants = [.. new[] { above, yes, below }.Select(folder => trust.Look(folder).Grant!)];

        bool[] foretold = [.. grants.Select(grant => trust.Holds(grant, tree.Real(forgotten)))];
        Assert.All(grants, grant => Assert.True(trust.Holds(grant)));
        trust.TakeBack(tree.Real(forgotten));

        Assert.Equal(foretold, grants.Select(grant => !grant.Ended.IsCancellationRequested));
    }

    [Fact]
    public void With_the_switch_off_a_grant_holds_only_where_turning_it_on_keeps_it()
    {
        TrustedFolders trust = Load();
        string yes = tree.Folder("work/yes"), unasked = tree.Folder("work/unasked");
        Say(trust, yes, TrustAnswer.Trust);
        try
        {
            AppFeatures.FolderTrust.Turn(false);
            TrustGrant[] grants = [trust.Look(yes).Grant!, trust.Look(unasked).Grant!, trust.Look(tree.Real("work/gone")).Grant!];

            bool[] foretold = [.. grants.Select(grant => trust.Holds(grant))];
            AppFeatures.FolderTrust.Turn(true);

            Assert.Equal([true, false, false], foretold);
            Assert.Equal(foretold, grants.Select(grant => !grant.Ended.IsCancellationRequested));
            Assert.False(trust.Holds(grants[1]));
        }
        finally
        {
            AppFeatures.FolderTrust.Turn(true);
        }
    }

    [Fact]
    public void A_failure_as_one_grant_ends_leaves_no_other_standing()
    {
        TrustedFolders trust = Load();
        string folder = tree.Folder("work");
        Say(trust, folder, TrustAnswer.Trust);
        TrustGrant first = trust.Look(folder).Grant!, second = trust.Look(tree.Folder("work/a")).Grant!;
        first.Ended.Register(() => throw new InvalidOperationException("of the test"));
        bool told = false;
        trust.Changed += () => told = true;

        AggregateException failed = Assert.Throws<AggregateException>(() => trust.TakeBack(folder));

        Assert.Equal("of the test", Assert.Single(failed.InnerExceptions).Message);
        Assert.True(first.Ended.IsCancellationRequested);
        Assert.True(second.Ended.IsCancellationRequested);
        Assert.True(told);
    }

    [Fact]
    public void A_grant_is_made_by_the_keeper_alone() =>
        Assert.Throws<InvalidOperationException>(() => new TrustGrant(new object(), tree.Home, null));
}
