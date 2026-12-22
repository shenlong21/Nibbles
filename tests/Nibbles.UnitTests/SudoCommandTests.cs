using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class SudoCommandTests
{
    private const string Lecture =
        "\nWe trust you have received the usual lecture from the local System\nAdministrator. It usually boils down to these three things:\n\n" +
        "    #1) Respect the privacy of others.\n    #2) Think before you type.\n    #3) With great power comes great responsibility.\n\n";

    [Fact]
    public void Every_line_is_env_with_the_C_locale_and_sudo_without_a_prompt_or_a_password()
    {
        Assert.Equal("env LC_ALL=C sudo -n -- true", SudoCommand.Probe());
        Assert.StartsWith("env LC_ALL=C sudo -n -- cat -- ", SudoCommand.Cat(password: false, "/etc/x"), StringComparison.Ordinal);
        Assert.StartsWith("env LC_ALL=C sudo -S -p '' -- cat -- ", SudoCommand.Cat(password: true, "/etc/x"), StringComparison.Ordinal);
        Assert.Equal("env LC_ALL=C sudo -S -p '' -- rm -f -- '/a b'", SudoCommand.Remove(password: true, "/a b"));
        Assert.Equal("env LC_ALL=C sudo -n -- readlink -f -- '/etc/l'", SudoCommand.Resolve(password: false, "/etc/l"));
    }

    [Theory]
    [InlineData("/srv/a b.conf", "'/srv/a b.conf'")]
    [InlineData("/srv/it's", "'/srv/it'\\''s'")]
    [InlineData("/srv/$HOME", "'/srv/$HOME'")]
    [InlineData("/srv/`x`", "'/srv/`x`'")]
    [InlineData("/srv/*", "'/srv/*'")]
    [InlineData("-rf", "'-rf'")]
    [InlineData("/srv/a\\';id>p;#", "'/srv/a'\\\\''\\'';id>p;#'")]
    public void Every_path_is_quoted_as_one_word(string path, string quoted)
    {
        Assert.EndsWith(" -- " + quoted, SudoCommand.Remove(password: false, path), StringComparison.Ordinal);
        string put = SudoCommand.Put(inPlace: false, password: false, "/home/u/.c", path, "/srv/.b", 0, 4, 0x1A0, 12);
        Assert.Contains(" " + quoted + " ", put, StringComparison.Ordinal);
    }

    [Fact]
    public void Put_gives_the_script_once_as_one_word_and_the_numbers_as_arguments()
    {
        string line = SudoCommand.Put(inPlace: true, password: true, "/home/u/.c", "/etc/t.conf", "/etc/.t.conf.nibbles-1.bak", 0, 4, 0x1A0 | RemoteEntry.SetGid, 12, "/etc/real.conf", "/etc");

        Assert.Equal(
            "env LC_ALL=C sudo -S -p '' -- sh -c " + PosixShell.Quote(SudoCommand.Script) +
            " nibbles-sudo '/home/u/.c' '/etc/t.conf' '/etc/.t.conf.nibbles-1.bak' '0:4' '2640' '12' 'inplace' '/etc/real.conf' '/etc'",
            line);
        Assert.EndsWith(" 'swap' '' ''", SudoCommand.Put(inPlace: false, password: false, "/c", "/t", "/b", 1, 2, 0x1ED, 0), StringComparison.Ordinal);
    }

    [Fact]
    public void The_script_is_one_line_with_nothing_a_login_shell_would_read()
    {
        // csh cannot read a quoted line break, reads ! as history, and fish and csh treat a backslash apart; a single quote would
        // end the word. The password is never in it: only paths are arguments.
        Assert.DoesNotContain('\n', SudoCommand.Script);
        Assert.DoesNotContain('\'', SudoCommand.Script);
        Assert.DoesNotContain('\\', SudoCommand.Script);
        Assert.DoesNotContain('!', SudoCommand.Script);
        Assert.DoesNotContain('`', SudoCommand.Script);
    }

    [Fact]
    public void The_exit_codes_of_the_script_are_the_steps()
    {
        // A step that made a file removes it (die), the others stop (exit): each step's number is in the script one way or the other.
        foreach (SudoStep step in Enum.GetValues<SudoStep>())
        {
            string script = SudoCommand.Script;
            Assert.True(
                script.Contains("exit " + (int)step, StringComparison.Ordinal) || script.Contains("die " + (int)step, StringComparison.Ordinal),
                step + " has its number in the script");
        }
    }

    [Theory]
    [InlineData("/etc/sudoers", true)]
    [InlineData("/etc/sudoers.d/web", true)]
    [InlineData("/etc//sudoers.d/web", true)]
    [InlineData("/etc/sudoers.d/../sudoers", true)]
    [InlineData("/etc/sudoers.bak", false)]
    [InlineData("/etc/sudoers.d", false)]
    [InlineData("/srv/sudoers", false)]
    [InlineData("/etc/nginx/nginx.conf", false)]
    public void IsSudoersName_knows_the_sudoers_paths(string path, bool sudoers) =>
        Assert.Equal(sudoers, SudoCommand.IsSudoersName(path));

    [Fact]
    public void Read_gives_Done_for_exit_0()
    {
        Assert.Equal(SudoAnswer.Done, SudoCommand.Read(0, Lecture).Answer);
    }

    [Fact]
    public void Read_gives_NeedsPassword_for_the_probe_of_a_login_that_needs_one()
    {
        Assert.Equal(SudoAnswer.NeedsPassword, SudoCommand.Read(1, "sudo: a password is required\n").Answer);
    }

    [Fact]
    public void Read_gives_WrongPassword_for_the_texts_of_a_refused_password_and_never_shows_the_lecture()
    {
        Assert.Equal(SudoAnswer.WrongPassword, SudoCommand.Read(1, Lecture + "Sorry, try again.\n\nsudo: no password was provided\nsudo: 1 incorrect password attempt\n").Answer);
        Assert.Equal(SudoAnswer.WrongPassword, SudoCommand.Read(1, "sudo: 3 incorrect password attempts\n").Answer);
    }

    [Theory]
    [InlineData("me is not in the sudoers file.\n", "me is not in the sudoers file.")]
    [InlineData("sudo: me is not in the sudoers file.\n", "me is not in the sudoers file.")]
    [InlineData("Sorry, user me may not run sudo on box.\n", "Sorry, user me may not run sudo on box.")]
    [InlineData("sudo: Sorry, user me is not allowed to execute '/bin/sh' as root on box.\n", "Sorry, user me is not allowed to execute '/bin/sh' as root on box.")]
    public void Read_gives_NotAllowed_with_the_servers_own_line(string stderr, string words)
    {
        SudoReply reply = SudoCommand.Read(1, Lecture + stderr);

        Assert.Equal(SudoAnswer.NotAllowed, reply.Answer);
        Assert.Equal(words, reply.Words);
    }

    [Fact]
    public void Read_gives_NeedsTty_NoSudo_and_Failed()
    {
        Assert.Equal(SudoAnswer.NeedsTty, SudoCommand.Read(1, "sudo: sorry, you must have a tty to run sudo\n").Answer);
        Assert.Equal(SudoAnswer.NoSudo, SudoCommand.Read(127, "env: 'sudo': No such file or directory\n").Answer);
        Assert.Equal(SudoAnswer.NoSudo, SudoCommand.Read(1, "bash: sudo: not found\n").Answer);

        SudoReply other = SudoCommand.Read(1, Lecture + "sudo: unable to resolve host box: Name or service not known\nsudo: unable to open /var/lib/sudo/ts: Permission denied\n");
        Assert.Equal(SudoAnswer.Failed, other.Answer);
        Assert.Equal("unable to open /var/lib/sudo/ts: Permission denied", other.Words);
        Assert.Equal("cat: boom", SudoCommand.Read(2, "cat: boom\n").Words);
    }

    [Fact]
    public void Read_gives_a_step_of_the_script_its_own_words_never_mistaken_for_sudos()
    {
        SudoReply copy = SudoCommand.Read((int)SudoStep.Copy, "cat: /home/u/.c: Permission denied\n");

        Assert.Equal(SudoAnswer.StepFailed, copy.Answer);
        Assert.Equal(SudoStep.Copy, copy.Step);
        Assert.Equal("cat: /home/u/.c: Permission denied", copy.Words);
        // A step that fails with words that sound like sudo's is still the step's.
        Assert.Equal(SudoAnswer.StepFailed, SudoCommand.Read((int)SudoStep.Write, "dd: a password is required\n").Answer);
        Assert.Equal(SudoAnswer.NoVisudo, SudoCommand.Read((int)SudoStep.NoVisudo, string.Empty).Answer);
    }

    [Fact]
    public void Read_gives_CheckFailed_with_visudos_line_on_the_targets_name()
    {
        SudoReply reply = SudoCommand.Read((int)SudoStep.Check, "/etc/sudoers.d/.web.nibbles-ab.tmp:3:12: syntax error\nbad line\n           ^\n");

        Assert.Equal(SudoAnswer.CheckFailed, reply.Answer);
        Assert.Equal(
            "/etc/sudoers.d/web:3:12: syntax error\nbad line\n^",
            SudoCommand.OnTarget(reply.Words, "/etc/sudoers.d/.web.nibbles-ab.tmp", "/etc/sudoers.d/web"));
    }

    [Fact]
    public void A_name_with_a_control_character_is_told()
    {
        Assert.True(SudoCommand.HasControl("/srv/a\nb"));
        Assert.False(SudoCommand.HasControl("/srv/a b"));
    }
}
