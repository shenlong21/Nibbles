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

    private (int Exit, string Errors) Script(string copy, string target, string beside, string kind, string mode, long length)
    {
        string who = Run("id", "-u") + ":" + Run("id", "-g");
        ProcessStartInfo start = new("sh") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (string argument in new[] { "-c", SudoCommand.Script, "nibbles-sudo", copy, target, beside, who, mode, length.ToString(System.Globalization.CultureInfo.InvariantCulture), kind })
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

    private string Leftovers() => string.Join(",", Directory.GetFiles(folder).Select(Path.GetFileName).Where(name => name!.Contains(".nibbles-", StringComparison.Ordinal)));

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

    [Fact]
    public void The_sudoers_case_comes_before_the_choice_and_the_check_before_the_move()
    {
        string script = SudoCommand.Script;
        int sudoers = script.IndexOf("/etc/sudoers|/etc/sudoers.d/*)", StringComparison.Ordinal);
        int choice = script.IndexOf("case \"$kind\"", StringComparison.Ordinal);
        int check = script.IndexOf("visudo -c -f", StringComparison.Ordinal);
        int move = script.IndexOf("mv -f -- \"$beside\" \"$real\"", StringComparison.Ordinal);

        Assert.True(sudoers > 0 && sudoers < choice, "the sudoers case is before the swap or in place choice");
        Assert.True(check > sudoers && check < move && move < choice, "inside it, visudo -c -f comes before its mv");
    }
}
