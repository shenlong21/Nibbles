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

    private (int Exit, string Errors) Script(string copy, string target, string beside, string mode, string? place = null, string? path = null)
    {
        place ??= Run("readlink", "-f", "--", Path.GetDirectoryName(target)!);
        string who = Run("id", "-u") + ":" + Run("id", "-g");
        ProcessStartInfo start = new("sh") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (string argument in new[] { "-c", SudoCommand.Script, "nibbles-sudo", copy, target, beside, who, mode, place })
        {
            start.ArgumentList.Add(argument);
        }
        if (path is not null)
        {
            start.Environment["PATH"] = path + ":" + start.Environment["PATH"];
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

        (int exit, string errors) = Script(At("copy"), target, At(".b.nibbles-1.tmp"), "4640");

        Assert.True(exit == 0, errors);
        Assert.Equal([0xEF, 0xBB, 0xBF, .. "new text\r\n"u8], File.ReadAllBytes(target));
        Assert.Equal("4640", Run("stat", "-c", "%a", target));
        Assert.NotEqual(inode, Inode(target));
        Assert.Equal(string.Empty, Leftovers());
    }

    [RootScriptFact]
    public void A_missing_copy_stops_a_swap_at_its_step_and_removes_what_it_made()
    {
        string target = At("t.conf");
        File.WriteAllText(target, "old\n");

        (int exit, string errors) = Script(At("no-copy"), target, At(".t.conf.nibbles-4.tmp"), "644");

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

        (int exit, _) = Script(At("copy"), At("no/such/dir/t.conf"), At(".t.nibbles-5.tmp"), "644", place: At("no/such/dir"));

        Assert.Equal((int)SudoStep.Resolve, exit);
    }

    // Found in re-review (G1), and why links are never saved with sudo (the owner's A7): a name turned into a link to another
    // file after the program looked at it is refused, so that file is never replaced.
    [RootScriptFact]
    public void A_link_at_the_name_is_refused_and_never_followed()
    {
        Directory.CreateDirectory(At("secret"));
        File.WriteAllText(At("secret/victim"), "theirs\n");
        Run("chmod", "600", At("secret/victim"));
        File.WriteAllText(At("copy"), "mine\n");
        File.CreateSymbolicLink(At("t.conf"), At("secret/victim"));

        (int exit, _) = Script(At("copy"), At("t.conf"), At(".t.nibbles-a.tmp"), "644");

        Assert.Equal((int)SudoStep.Resolve, exit);
        Assert.Equal("theirs\n", File.ReadAllText(At("secret/victim")));
        Assert.Equal("600", Run("stat", "-c", "%a", At("secret/victim")));
        Assert.Single(Directory.GetFileSystemEntries(At("secret")));
        Assert.NotNull(new FileInfo(At("t.conf")).LinkTarget);
        Assert.Equal(string.Empty, Leftovers());
    }

    [RootScriptFact]
    public void A_link_to_a_sudoers_file_is_refused_like_any_link()
    {
        File.CreateSymbolicLink(At("link"), "/etc/sudoers.d/nibbles-never-made");
        File.WriteAllBytes(At("copy"), "Defaults !lecture\n"u8.ToArray());

        (int exit, _) = Script(At("copy"), At("link"), At(".link.nibbles-6.tmp"), "644");

        Assert.Equal((int)SudoStep.Resolve, exit);
        Assert.False(File.Exists("/etc/sudoers.d/nibbles-never-made"));
        Assert.Equal(string.Empty, Leftovers());
    }

    // Found in review (F2): owner and mode were set on a name beside the target, where others could put a link.
    [RootScriptFact]
    public void A_link_planted_where_the_script_works_stops_it_and_is_not_followed()
    {
        string victim = At("victim");
        Directory.CreateDirectory(victim);
        File.WriteAllText(At("t.conf"), "old\n");
        File.WriteAllText(At("copy"), "new\n");
        Run("chmod", "755", victim);
        File.CreateSymbolicLink(At(".t.nibbles-7.tmp.d"), victim);

        (int exit, _) = Script(At("copy"), At("t.conf"), At(".t.nibbles-7.tmp"), "600");

        Assert.Equal((int)SudoStep.Copy, exit);
        Assert.Equal("old\n", File.ReadAllText(At("t.conf")));
        Assert.Empty(Directory.GetFileSystemEntries(victim));
        Assert.Equal("755", Run("stat", "-c", "%a", victim));
    }

    [RootScriptFact]
    public void A_swap_through_a_linked_folder_or_beside_a_file_named_new_works()
    {
        Directory.CreateDirectory(At("real"));
        Directory.CreateSymbolicLink(At("way"), At("real"));
        File.WriteAllText(At("real/t.conf"), "old\n");
        File.WriteAllText(At("real/new"), "theirs\n");
        File.WriteAllText(At("copy"), "new\n");

        (int exit, string errors) = Script(At("copy"), At("way/t.conf"), At("way/.t.nibbles-8.tmp"), "644");

        Assert.True(exit == 0, errors);
        Assert.Equal("new\n", File.ReadAllText(At("real/t.conf")));
        Assert.Equal("theirs\n", File.ReadAllText(At("real/new")));
        Assert.Equal(2, Directory.GetFileSystemEntries(At("real")).Length);
    }

    // Found in the second re-review (H1): a folder above the name turned into a link after it was looked at.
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

        (int exit, _) = Script(At("copy"), At("site/t.conf"), At("site/.t.nibbles-d.tmp"), "644", place: seen);

        Assert.Equal((int)SudoStep.Resolve, exit);
        Assert.Equal("theirs\n", File.ReadAllText(At("etc/t.conf")));
        Assert.Equal("600", Run("stat", "-c", "%a", At("etc/t.conf")));
        Assert.Single(Directory.GetFileSystemEntries(At("etc")));
    }

    // The owner's A8: an mv with no -T (old BusyBox, some BSDs) stops the save before anything is made.
    [RootScriptFact]
    public void An_mv_without_T_is_refused_before_anything_is_made()
    {
        string target = At("plain.conf");
        File.WriteAllText(target, "old\n");
        File.WriteAllText(At("copy"), "new\n");
        string tools = At("tools");
        Directory.CreateDirectory(tools);
        string mv = System.IO.Path.Combine(tools, "mv");
        File.WriteAllText(mv, "#!/bin/sh\nfor a in \"$@\"; do case $a in -*T*) echo 'mv: invalid option' >&2; exit 1;; esac; done\nexec /bin/mv \"$@\"\n");
        Run("chmod", "755", mv);

        (int exit, _) = Script(At("copy"), target, At(".plain.conf.nibbles-t.tmp"), "644", path: tools);

        Assert.Equal((int)SudoStep.NoMoveOver, exit);
        Assert.Equal("old\n", File.ReadAllText(target));
        Assert.Equal(string.Empty, Leftovers());
    }

    // Found in the fourth review (K3), run for real (L4): the read-back as root opens a plain file and nothing else.
    [RootScriptFact]
    public void The_read_back_reads_a_plain_file_and_stops_at_a_link_a_fifo_a_folder_or_nothing()
    {
        File.WriteAllText(At("plain"), "text\n");
        File.CreateSymbolicLink(At("link"), At("plain"));
        Run("mkfifo", At("fifo"));
        Directory.CreateDirectory(At("folder"));

        Assert.Equal((0, "text"), Read(At("plain")));
        foreach (string name in new[] { "link", "fifo", "folder", "missing" })
        {
            Assert.Equal(((int)SudoStep.Resolve, string.Empty), Read(At(name)));
        }
    }

    private static (int Exit, string Output) Read(string path)
    {
        ProcessStartInfo start = new("sh") { RedirectStandardOutput = true, UseShellExecute = false };
        foreach (string argument in new[] { "-c", SudoCommand.ReadScript, "nibbles-sudo", path })
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output.Trim());
    }

    [Fact]
    public void Only_a_plain_file_is_put_and_only_the_new_file_is_given_an_owner_and_a_mode()
    {
        string script = SudoCommand.Script;
        int refused = script.IndexOf("[ -h \"$target\" ] && exit " + (int)SudoStep.Resolve, StringComparison.Ordinal);
        int placed = script.IndexOf("[ \"${folder:-/}\" = \"$place\" ] || exit " + (int)SudoStep.Resolve, StringComparison.Ordinal);
        Assert.True(refused > 0 && placed > refused, "a link is refused, and the folder checked, before anything is made");
        Assert.True(script.LastIndexOf("$target", StringComparison.Ordinal) < placed, "the target is named only before it is checked");
        Assert.DoesNotContain("dd ", script, StringComparison.Ordinal);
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
    public void The_sudoers_case_comes_before_the_plain_swap_and_the_check_before_the_move()
    {
        string script = SudoCommand.Script;
        int sudoers = script.IndexOf("/etc/sudoers|/etc/sudoers.d/*)", StringComparison.Ordinal);
        int plain = script.IndexOf("*) enter", StringComparison.Ordinal);
        int check = script.IndexOf("visudo -c -f", StringComparison.Ordinal);
        int move = script.IndexOf("put new \"$base\"", StringComparison.Ordinal);

        Assert.True(sudoers > 0 && sudoers < plain, "the sudoers case is before the plain swap");
        Assert.True(check > sudoers && check < move && move < plain, "inside it, visudo -c -f comes before its move");
    }
}
