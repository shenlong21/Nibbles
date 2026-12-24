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
        Assert.Equal("env LC_ALL=C sudo -n -- sh -c " + PosixShell.Quote(SudoCommand.ReadScript) + " nibbles-sudo '/etc/x'", SudoCommand.Cat(password: false, "/etc/x"));
        Assert.StartsWith("env LC_ALL=C sudo -S -p '' -- sh -c ", SudoCommand.Cat(password: true, "/etc/x"), StringComparison.Ordinal);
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
        Assert.EndsWith(" nibbles-sudo " + quoted, SudoCommand.Cat(password: false, path), StringComparison.Ordinal);
        string put = SudoCommand.Put(password: false, "/home/u/.c", path, "/srv/.b", 0, 4, 0x1A0, "/srv");
        Assert.Contains(" " + quoted + " ", put, StringComparison.Ordinal);
    }

    [Fact]
    public void Put_gives_the_script_once_as_one_word_and_the_numbers_as_arguments()
    {
        string line = SudoCommand.Put(password: true, "/home/u/.c", "/etc/t.conf", "/etc/.t.conf.nibbles-1.tmp", 0, 4, 0x1A0 | RemoteEntry.SetGid, "/etc");

        Assert.Equal(
            "env LC_ALL=C sudo -S -p '' -- sh -c " + PosixShell.Quote(SudoCommand.Script) +
            " nibbles-sudo '/home/u/.c' '/etc/t.conf' '/etc/.t.conf.nibbles-1.tmp' '0:4' '2640' '/etc'",
            line);
        Assert.EndsWith(" '0:4' '640' '/srv'", SudoCommand.Put(password: false, "/c", "/t", "/b", 0, 4, 0x1A0, "/srv"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_script_is_one_line_with_nothing_a_login_shell_would_read()
    {
        // csh cannot read a quoted line break, reads ! as history, and fish and csh treat a backslash apart; a single quote would
        // end the word. The password is never in it: only paths are arguments.
        foreach (string script in new[] { SudoCommand.Script, SudoCommand.ReadScript })
        {
            Assert.DoesNotContain('\n', script);
            Assert.DoesNotContain('\'', script);
            Assert.DoesNotContain('\\', script);
            Assert.DoesNotContain('!', script);
            Assert.DoesNotContain('`', script);
        }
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

    // sudo-rs, the default sudo of Ubuntu 26.04, has words of its own (its src/common/error.rs, src/pam/error.rs and src/sudo/pam.rs).
    [Theory]
    [InlineData("sudo: interactive authentication is required\n", SudoAnswer.NeedsPassword)]
    [InlineData("sudo: Interaction is required\n", SudoAnswer.NeedsPassword)]
    [InlineData("\nsudo: Authentication failed, try again.\n\nsudo: Authentication required but not attempted\n", SudoAnswer.WrongPassword)]
    [InlineData("\nsudo: maximum 1 incorrect authentication attempts\n", SudoAnswer.WrongPassword)]
    public void Read_knows_the_password_answers_of_sudo_rs(string stderr, SudoAnswer answer) =>
        Assert.Equal(answer, SudoCommand.Read(1, stderr).Answer);

    // sudo-rs quotes each sudoers line it does not know before it answers: the quoted words are never the answer.
    [Theory]
    [InlineData(1, "sudo: interactive authentication is required\n", SudoAnswer.NeedsPassword, "")]
    [InlineData(1, "sudo: Authentication failed, try again.\n", SudoAnswer.WrongPassword, "")]
    [InlineData(1, "sudo: I'm sorry me. I'm afraid I can't do that\n", SudoAnswer.NotAllowed, "I'm sorry me. I'm afraid I can't do that")]
    [InlineData(1, "sudo: Password expired, contact your system administrator\n", SudoAnswer.Failed, "Password expired, contact your system administrator")]
    [InlineData((int)SudoStep.Copy, "cat: /home/u/.c: Permission denied\n", SudoAnswer.StepFailed, "cat: /home/u/.c: Permission denied")]
    [InlineData((int)SudoStep.Check, "/etc/sudoers.d/web:3:12: syntax error: expected host name\nbad line\n           ^\nvisudo: invalid sudoers file\n", SudoAnswer.CheckFailed,
        "/etc/sudoers.d/web:3:12: syntax error: expected host name\nbad line\n^\nvisudo: invalid sudoers file")]
    public void Read_passes_over_what_sudo_rs_says_of_the_servers_sudoers(int exit, string stderr, SudoAnswer answer, string words)
    {
        const string complaints =
            "/etc/sudoers:9:10: unknown setting: 'badpass_message'\nDefaults badpass_message=\"Sorry, try again\"\n         ^~~~~~~~~~~~~~~\n" +
            "/etc/sudoers.d/old:1:10: unknown setting: 'requiretty'\nDefaults requiretty\n         ^~~~~~~~~~\n";

        SudoReply reply = SudoCommand.Read(exit, complaints + stderr);

        Assert.Equal(answer, reply.Answer);
        Assert.Equal(words, reply.Words);
    }

    [Theory]
    [InlineData("sudo: I'm sorry me. I'm afraid I can't do that\n", "I'm sorry me. I'm afraid I can't do that")]
    [InlineData("sudo: I'm sorry me. I'm afraid I can't do that.\nUse 'sudo --list' to check your permissions.\n", "I'm sorry me. I'm afraid I can't do that.")]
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
        Assert.Equal(SudoAnswer.StepFailed, SudoCommand.Read((int)SudoStep.Swap, "mv: a password is required\n").Answer);
        Assert.Equal(SudoAnswer.NoVisudo, SudoCommand.Read((int)SudoStep.NoVisudo, string.Empty).Answer);
        Assert.Equal(SudoAnswer.NoMoveOver, SudoCommand.Read((int)SudoStep.NoMoveOver, string.Empty).Answer);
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
    public void Read_keeps_a_fault_the_classic_visudo_names_in_other_words()
    {
        SudoReply reply = SudoCommand.Read((int)SudoStep.Check, "/etc/sudoers.d/web:1:5: expected a fully-qualified path name\nbad line\n    ^\n");

        Assert.Equal("/etc/sudoers.d/web:1:5: expected a fully-qualified path name\nbad line\n^", reply.Words);
    }

    [Fact]
    public void A_name_with_a_control_character_is_told()
    {
        Assert.True(SudoCommand.HasControl("/srv/a\nb"));
        Assert.False(SudoCommand.HasControl("/srv/a b"));
    }
}
