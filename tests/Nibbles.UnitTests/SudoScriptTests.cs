using System.Diagnostics;
using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Skips a test, saying why, where there is no Linux <c>sh</c> to run the root script (or the tests run as root, where
/// the script's attempt on a sudoers folder would not be refused).</summary>
public sealed class RootScriptFactAttribute : FactAttribute
{
    public RootScriptFactAttribute()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip = "The root script is run with sh on Linux only; this is not Linux.";
        }
        else if (Environment.UserName == "root")
        {
            Skip = "These tests run the root script as an ordinary user; this is root.";
        }
    }
}

/// <summary>The root script of <see cref="SudoCommand"/>, run for real with <c>sh</c> as the current user (no sudo: owner and group
/// are the user's own, so <c>chown</c> works), the way sudo runs it with the arguments the line gives it.</summary>
public sealed class SudoScriptTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-script-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private string At(string name) => Path.Combine(folder, name);

    private static string Run(string program, params string[] arguments)
    {
        ProcessStartInfo start = new(program) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return output.Trim();
    }

    private (int Exit, string Errors) Script(string copy, string target, string beside, string kind, string mode, long length, string? expect = null, string? place = null)
    {
        expect ??= kind == "swap" ? string.Empty : Run("readlink", "-f", "--", target);
        place ??= Run("readlink", "-f", "--", Path.GetDirectoryName(kind == "swap" ? target : beside)!);
        string who = Run("id", "-u") + ":" + Run("id", "-g");
        ProcessStartInfo start = new("sh") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (string argument in new[] { "-c", SudoCommand.Script, "nibbles-sudo", copy, target, beside, who, mode, length.ToString(System.Globalization.CultureInfo.InvariantCulture), kind, expect, place })
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        string said = process.StandardOutput.ReadToEnd();
        string errors = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.Equal(string.Empty, said);
        return (process.ExitCode, errors);
    }

    private static string Inode(string path) => Run("stat", "-c", "%i", path);

    private string Leftovers() => string.Join(",", Directory.GetFileSystemEntries(folder).Select(Path.GetFileName).Where(name => name!.Contains(".nibbles-", StringComparison.Ordinal)));

    [RootScriptFact]
    public void A_swap_puts_the_copy_in_place_with_a_new_inode_and_the_mode_and_leaves_nothing()
    {
        string target = At("a b's.conf");
        File.WriteAllText(target, "old\r\n");
        Run("chmod", "4640", target);
        File.WriteAllBytes(At("copy"), [0xEF, 0xBB, 0xBF, .. "new text\r\n"u8]);
        string inode = Inode(target);

        (int exit, string errors) = Script(At("copy"), target, At(".b.nibbles-1.tmp"), "swap", "4640", 14);

        Assert.True(exit == 0, errors);
        Assert.Equal([0xEF, 0xBB, 0xBF, .. "new text\r\n"u8], File.ReadAllBytes(target));
        Assert.Equal("4640", Run("stat", "-c", "%a", target));
        Assert.NotEqual(inode, Inode(target));
        Assert.Equal(string.Empty, Leftovers());
    }

    [RootScriptFact]
    public void A_link_is_written_over_in_place_and_cut_to_length_with_a_backup_made_first()
    {
        string real = At("real.conf");
        File.WriteAllText(real, "a long long old text of the file\n");
        File.CreateSymbolicLink(At("app.conf"), real);
        File.WriteAllBytes(At("copy"), "short\n"u8.ToArray());
        string inode = Inode(real);

        (int exit, string errors) = Script(At("copy"), At("app.conf"), At(".app.conf.nibbles-2.bak"), "inplace", "644", 6);

        Assert.True(exit == 0, errors);
        Assert.Equal("short\n", File.ReadAllText(real));
        Assert.Equal(inode, Inode(real));
        Assert.Equal("a long long old text of the file\n", File.ReadAllText(At(".app.conf.nibbles-2.bak")));
        Assert.NotNull(new FileInfo(At("app.conf")).LinkTarget);
    }

    [RootScriptFact]
    public void A_backup_that_cannot_be_made_stops_before_the_file_is_touched()
    {
        string real = At("real.conf");
        File.WriteAllText(real, "old\n");
        File.WriteAllBytes(At("copy"), "new\n"u8.ToArray());

        // No folder for the backup: the script stops at its step and the file is as it was.
        (int exit, _) = Script(At("copy"), real, At("missing/.real.conf.nibbles-3.bak"), "inplace", "644", 4);

        Assert.Equal((int)SudoStep.Backup, exit);
        Assert.Equal("old\n", File.ReadAllText(real));
    }

    [RootScriptFact]
    public void A_missing_copy_stops_a_swap_at_its_step_and_removes_what_it_made()
    {
        string target = At("t.conf");
        File.WriteAllText(target, "old\n");

        (int exit, string errors) = Script(At("no-copy"), target, At(".t.conf.nibbles-4.tmp"), "swap", "644", 4);

        Assert.Equal((int)SudoStep.Copy, exit);
        Assert.Contains("no-copy", errors, StringComparison.Ordinal);
        Assert.Equal("old\n", File.ReadAllText(target));
        Assert.Equal(string.Empty, Leftovers());
        Assert.Equal(SudoAnswer.StepFailed, SudoCommand.Read(exit, errors).Answer);
    }

    [RootScriptFact]
    public void A_target_that_cannot_be_resolved_is_not_saved()
    {
        File.WriteAllBytes(At("copy"), "x"u8.ToArray());

        (int exit, _) = Script(At("copy"), At("no/such/dir/t.conf"), At(".t.nibbles-5.tmp"), "swap", "644", 1);

        Assert.Equal((int)SudoStep.Resolve, exit);
    }

    [RootScriptFact]
    public void A_link_to_a_sudoers_file_takes_the_checked_branch_whatever_kind_is_asked()
    {
        // A link of ours to a name in /etc/sudoers.d that does not exist: the script finds the real path through the link and
        // takes the sudoers branch, which a plain swap or in-place write would not. As an ordinary user it is refused at its
        // first step in that folder (or has no visudo, or no such folder), and nothing is made beside the link.
        File.CreateSymbolicLink(At("link"), "/etc/sudoers.d/nibbles-never-made");
        File.WriteAllBytes(At("copy"), "Defaults !lecture\n"u8.ToArray());

        foreach (string kind in new[] { "swap", "inplace" })
        {
            (int exit, _) = Script(At("copy"), At("link"), At(".link.nibbles-6.tmp"), kind, "644", 18);

            Assert.Contains(exit, new[] { (int)SudoStep.Copy, (int)SudoStep.NoVisudo, (int)SudoStep.Resolve });
            Assert.False(File.Exists("/etc/sudoers.d/nibbles-never-made"));
            Assert.Equal(string.Empty, Leftovers());
            Assert.False(File.Exists(At(".link.nibbles-6.tmp")));
        }
    }

    // Found in review (F2): owner and mode were set on a name beside the target, where others could put a link.
    [RootScriptFact]
    public void A_link_or_a_folder_planted_where_the_script_works_stops_it_and_is_not_followed()
    {
        string victim = At("victim");
        Directory.CreateDirectory(victim);
        File.WriteAllText(At("t.conf"), "old\n");
        File.WriteAllText(At("copy"), "new\n");
        Run("chmod", "755", victim);
        File.CreateSymbolicLink(At(".t.nibbles-7.tmp.d"), victim);

        (int exit, _) = Script(At("copy"), At("t.conf"), At(".t.nibbles-7.tmp"), "swap", "600", 4);

        Assert.Equal((int)SudoStep.Copy, exit);
        Assert.Equal("old\n", File.ReadAllText(At("t.conf")));
        Assert.Empty(Directory.GetFileSystemEntries(victim));
        Assert.Equal("755", Run("stat", "-c", "%a", victim));
    }

    [RootScriptFact]
    public void A_swap_through_a_linked_folder_or_beside_nothing_else_named_new_works()
    {
        Directory.CreateDirectory(At("real"));
        Directory.CreateSymbolicLink(At("way"), At("real"));
        File.WriteAllText(At("real/t.conf"), "old\n");
        File.WriteAllText(At("real/new"), "theirs\n");
        File.WriteAllText(At("copy"), "new\n");

        (int exit, string errors) = Script(At("copy"), At("way/t.conf"), At("way/.t.nibbles-8.tmp"), "swap", "644", 4);

        Assert.True(exit == 0, errors);
        Assert.Equal("new\n", File.ReadAllText(At("real/t.conf")));
        Assert.Equal("theirs\n", File.ReadAllText(At("real/new")));
        Assert.Equal(2, Directory.GetFileSystemEntries(At("real")).Length);
    }

    [RootScriptFact]
    public void A_link_in_another_folder_has_its_backup_beside_the_link_and_nothing_left_beside_the_file()
    {
        Directory.CreateDirectory(At("real"));
        File.WriteAllText(At("real/t.conf"), "old text\n");
        File.CreateSymbolicLink(At("t.conf"), At("real/t.conf"));
        File.WriteAllText(At("copy"), "new\n");

        (int exit, string errors) = Script(At("copy"), At("t.conf"), At(".t.nibbles-9.bak"), "inplace", "640", 4);

        Assert.True(exit == 0, errors);
        Assert.Equal("new\n", File.ReadAllText(At("real/t.conf")));
        Assert.Equal("old text\n", File.ReadAllText(At(".t.nibbles-9.bak")));
        Assert.Equal("640", Run("stat", "-c", "%a", At(".t.nibbles-9.bak")));
        Assert.Single(Directory.GetFileSystemEntries(At("real")));
        Assert.Equal(".t.nibbles-9.bak", Leftovers());
    }

    // Found in re-review (G1): the script acted on wherever the name led when it ran, so a name turned into a link to another
    // file while the person typed the password had that file replaced, or written over and its bytes put in the backup.
    [RootScriptFact]
    public void A_file_turned_into_a_link_after_it_was_looked_at_is_never_followed()
    {
        Directory.CreateDirectory(At("secret"));
        File.WriteAllText(At("secret/victim"), "theirs\n");
        Run("chmod", "600", At("secret/victim"));
        File.WriteAllText(At("copy"), "mine\n");
        File.CreateSymbolicLink(At("t.conf"), At("secret/victim"));

        // Looked at as a plain file: the swap finds a link at its name and stops.
        (int swapped, _) = Script(At("copy"), At("t.conf"), At(".t.nibbles-a.tmp"), "swap", "644", 5);

        Assert.Equal((int)SudoStep.Resolve, swapped);
        Assert.Equal("theirs\n", File.ReadAllText(At("secret/victim")));
        Assert.Equal("600", Run("stat", "-c", "%a", At("secret/victim")));

        // Looked at as a link to real.conf, turned to the victim since: nothing is written and no backup is made.
        File.WriteAllText(At("real.conf"), "real\n");
        (int through, _) = Script(At("copy"), At("t.conf"), At(".t.nibbles-b.bak"), "inplace", "644", 5, At("real.conf"));

        Assert.Equal((int)SudoStep.Resolve, through);
        Assert.Equal("theirs\n", File.ReadAllText(At("secret/victim")));
        Assert.Equal("real\n", File.ReadAllText(At("real.conf")));
        Assert.False(File.Exists(At(".t.nibbles-b.bak")));
        Assert.Single(Directory.GetFileSystemEntries(At("secret")));
    }

    // Found in the second re-review (H1, H3): a folder above the name turned into a link after it was looked at.
    [RootScriptFact]
    public void A_folder_turned_into_a_link_after_it_was_looked_at_is_never_written_in()
    {
        Directory.CreateDirectory(At("site"));
        Directory.CreateDirectory(At("etc"));
        File.WriteAllText(At("etc/t.conf"), "theirs\n");
        Run("chmod", "600", At("etc/t.conf"));
        File.WriteAllText(At("copy"), "mine\n");
        string seen = Run("readlink", "-f", "--", At("site"));
        Directory.Delete(At("site"));
        Directory.CreateSymbolicLink(At("site"), At("etc"));

        (int swapped, _) = Script(At("copy"), At("site/t.conf"), At("site/.t.nibbles-d.tmp"), "swap", "644", 5, place: seen);

        Assert.Equal((int)SudoStep.Resolve, swapped);
        Assert.Equal("theirs\n", File.ReadAllText(At("etc/t.conf")));
        Assert.Equal("600", Run("stat", "-c", "%a", At("etc/t.conf")));
        Assert.Single(Directory.GetFileSystemEntries(At("etc")));

        // A link whose folder was turned: its backup is not made in the other folder, and nothing is written.
        File.WriteAllText(At("real.conf"), "real\n");
        File.CreateSymbolicLink(At("etc/l.conf"), At("real.conf"));
        (int through, _) = Script(At("copy"), At("site/l.conf"), At("site/.l.nibbles-e.bak"), "inplace", "644", 5, place: seen);

        Assert.Equal((int)SudoStep.Resolve, through);
        Assert.Equal("real\n", File.ReadAllText(At("real.conf")));
        Assert.Equal(2, Directory.GetFileSystemEntries(At("etc")).Length);
    }

    [RootScriptFact]
    public void A_held_file_whose_owner_is_not_the_one_looked_at_is_not_written()
    {
        File.WriteAllText(At("real.conf"), "real\n");
        File.CreateSymbolicLink(At("t.conf"), At("real.conf"));
        File.WriteAllText(At("copy"), "mine\n");
        string who = Run("id", "-u") + ":" + Run("id", "-g");
        string[] parts = who.Split(':');
        ProcessStartInfo start = new("sh") { RedirectStandardError = true, UseShellExecute = false };
        foreach (string argument in new[] { "-c", SudoCommand.Script, "nibbles-sudo", At("copy"), At("t.conf"), At(".t.nibbles-c.bak"), parts[0] + ":" + (int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) + 1), "644", "5", "inplace", At("real.conf"), Run("readlink", "-f", "--", folder) })
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        process.WaitForExit();

        Assert.Equal((int)SudoStep.Resolve, process.ExitCode);
        Assert.Equal("real\n", File.ReadAllText(At("real.conf")));
        Assert.Equal(string.Empty, Leftovers());
    }

    // Found in review (F3): the write went to the link's name, which could be turned to a sudoers file after the check.
    [Fact]
    public void The_target_is_checked_against_what_was_looked_at_and_written_only_through_the_held_file()
    {
        string script = SudoCommand.Script;
        int found = script.IndexOf("[ -n \"$base\" ]", StringComparison.Ordinal);
        Assert.Contains("[ -h \"$target\" ] && exit " + (int)SudoStep.Resolve, script, StringComparison.Ordinal);
        Assert.Contains("[ \"$real\" = \"$expect\" ] || exit " + (int)SudoStep.Resolve, script, StringComparison.Ordinal);
        Assert.True(script.LastIndexOf("$target", StringComparison.Ordinal) < found, "the target is named only before it is checked");
        Assert.DoesNotContain("$beside\"", script, StringComparison.Ordinal);
        foreach (string piece in script.Split("of=").Skip(1))
        {
            Assert.StartsWith("held ", piece, StringComparison.Ordinal);
        }
        foreach (string word in new[] { "chown ", "chmod " })
        {
            foreach (string piece in script.Split(word).Skip(1))
            {
                Assert.Equal("new", piece.Split(' ')[1]);
            }
        }
    }

    // Found in review (F6): a file good alone can still break the whole configuration.
    [Fact]
    public void The_whole_configuration_is_checked_after_the_move_and_the_old_file_put_back()
    {
        string script = SudoCommand.Script;
        int kept = script.IndexOf("ln $link -- \"../$base\" old", StringComparison.Ordinal);
        int move = script.IndexOf("put new \"$base\"", StringComparison.Ordinal);
        int whole = script.LastIndexOf("visudo -c >/dev/null", StringComparison.Ordinal);
        int back = script.IndexOf("put old \"$base\"", StringComparison.Ordinal);
        Assert.True(kept > 0 && kept < move && move < whole && whole < back, "keep the old file, move, check the whole, put it back");
    }

    [Fact]
    public void The_sudoers_case_comes_before_the_choice_and_the_check_before_the_move()
    {
        string script = SudoCommand.Script;
        int sudoers = script.IndexOf("/etc/sudoers|/etc/sudoers.d/*)", StringComparison.Ordinal);
        int choice = script.IndexOf("*) case \"$kind\" in", StringComparison.Ordinal);
        int check = script.IndexOf("visudo -c -f", StringComparison.Ordinal);
        int move = script.IndexOf("put new \"$base\"", StringComparison.Ordinal);

        Assert.True(sudoers > 0 && sudoers < choice, "the sudoers case is before the swap or in place choice");
        Assert.True(check > sudoers && check < move && move < choice, "inside it, visudo -c -f comes before its mv");
    }
}
