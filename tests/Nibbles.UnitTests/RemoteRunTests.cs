using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class RemoteRunTests
{
    private static RemoteEntry File(int mode, uint uid = 1000, uint gid = 1000) =>
        new("run.sh", "/srv/run.sh", RemoteKind.File, mode, uid, gid, 10, DateTimeOffset.UnixEpoch);

    private static LoginIds Login(uint uid, uint gid, params uint[] groups) => new(uid, gid, new HashSet<uint>([gid, .. groups]));

    [Fact]
    public void Quote_wraps_in_single_quotes_and_escapes_a_quote()
    {
        Assert.Equal("'a b'", RemoteRun.Quote("a b"));
        Assert.Equal("'it'\\''s'", RemoteRun.Quote("it's"));
        Assert.Equal("'$HOME `x`'", RemoteRun.Quote("$HOME `x`"));
    }

    [Fact]
    public void Line_cds_runs_and_says_how_it_ended()
    {
        Assert.Equal("cd '/srv/app' && (trap : INT; ./'deploy.sh'; echo \"[finished with exit code $?]\")",
            RemoteRun.Line("/srv/app", "deploy.sh", string.Empty));
        Assert.Equal("cd '/srv/app' && (trap : INT; ./'deploy.sh' a \"b c\" $HOME; echo \"[finished with exit code $?]\")",
            RemoteRun.Line("/srv/app", "deploy.sh", "  a \"b c\" $HOME"));
        Assert.Equal("cd '/a'\\''b' && (trap : INT; ./'-x'; echo \"" + Shells.FinishedLine + "$?]\")", RemoteRun.Line("/a'b", "-x", "   "));
    }

    [Fact]
    public void Line_refuses_what_would_not_stay_one_line()
    {
        Assert.Throws<ArgumentException>(() => RemoteRun.Line("/srv", "a\nb.sh", string.Empty));
        Assert.Throws<ArgumentException>(() => RemoteRun.Line("/s\rrv", "a.sh", string.Empty));
        Assert.Throws<ArgumentException>(() => RemoteRun.Line("/srv", "a.sh", "'open"));
    }

    [Fact]
    public void CdLine_quotes_the_folder() => Assert.Equal("cd '/srv/my app'", RemoteRun.CdLine("/srv/my app"));

    [Theory]
    [InlineData("plain.sh", null)]
    [InlineData("tab\there", RemoteRun.ControlWhy)]
    [InlineData("a\nb", RemoteRun.LineBreakWhy)]
    [InlineData("a\rb", RemoteRun.LineBreakWhy)]
    public void CheckWord_refuses_control_characters(string word, string? why) => Assert.Equal(why, RemoteRun.CheckWord(word));

    [Theory]
    [InlineData("", null)]
    [InlineData("a \"b c\" 'd e' $HOME *.txt", null)]
    [InlineData("a; b | c && d", null)]
    [InlineData("a#b", null)]
    [InlineData("'#'", null)]
    [InlineData("\"#\"", null)]
    [InlineData("\\#", null)]
    [InlineData("'it\\'", null)]
    [InlineData("a\tb", null)]
    [InlineData("\"a \\\" b\"", null)]
    [InlineData("a 'b", RemoteRun.QuoteWhy)]
    [InlineData("a \"b", RemoteRun.QuoteWhy)]
    [InlineData("\"a \\\"", RemoteRun.QuoteWhy)]
    [InlineData("a\\", RemoteRun.BackslashWhy)]
    [InlineData("a \\\\ b\\", RemoteRun.BackslashWhy)]
    [InlineData("#x", RemoteRun.CommentWhy)]
    [InlineData("a #x", RemoteRun.CommentWhy)]
    [InlineData("a;#x", RemoteRun.CommentWhy)]
    [InlineData("a\nb", RemoteRun.LineBreakWhy)]
    [InlineData("a\rb", RemoteRun.LineBreakWhy)]
    [InlineData("a\u0001b", RemoteRun.ControlWhy)]
    [InlineData("a)", RemoteRun.BracketWhy)]
    [InlineData("(a", RemoteRun.BracketWhy)]
    [InlineData("a ) (", RemoteRun.BracketWhy)]
    [InlineData("$(date) \")\" ')' \\)", null)]
    [InlineData("\"$(date)\"", null)]
    [InlineData("`date`", null)]
    [InlineData("\"`date` and $(date)\"", null)]
    [InlineData("$'a\\'b'", null)]
    [InlineData("\"$(echo \\\"x\\\")\"", null)]
    [InlineData("a <<< b", null)]
    [InlineData("'<<EOF'", null)]
    [InlineData("\\`", null)]
    [InlineData("`date", RemoteRun.BacktickWhy)]
    [InlineData("a `b", RemoteRun.BacktickWhy)]
    [InlineData("\"`date\"x", RemoteRun.QuoteWhy)]
    [InlineData("a <<EOF", RemoteRun.HereDocumentWhy)]
    [InlineData("<<'EOF'", RemoteRun.HereDocumentWhy)]
    [InlineData("a <<-EOF", RemoteRun.HereDocumentWhy)]
    [InlineData("$'a\\'", RemoteRun.QuoteWhy)]
    [InlineData("$'a", RemoteRun.QuoteWhy)]
    [InlineData("\"$(\"", RemoteRun.QuoteWhy)]
    [InlineData("\"$(date\"", RemoteRun.QuoteWhy)]
    [InlineData("\"a $(b\" c)", RemoteRun.QuoteWhy)]
    public void CheckArguments_refuses_only_what_leaves_the_terminal_stuck_or_loses_the_exit_line(string arguments, string? why) =>
        Assert.Equal(why, RemoteRun.CheckArguments(arguments));

    [Fact]
    public void MayRun_follows_the_class_that_matches_first()
    {
        LoginIds me = Login(1000, 1000, 50);

        // owner: its own bits only, though others could run it
        Assert.True(RemoteRun.MayRun(File(0x1C0), me));                    // rwx------
        Assert.False(RemoteRun.MayRun(File(0x1A4 | 0x1), me));             // rw-r--r-x : owner has no x
        Assert.False(RemoteRun.MayRun(File(0x0C0 | 0x1), me));             // -wx---r-x: owner may run but not read
        // group member (a listed group, and the main one)
        Assert.True(RemoteRun.MayRun(File(0x1E8, 7, 50), me));             // rwxr-x--- group 50
        Assert.True(RemoteRun.MayRun(File(0x1E8, 7, 1000), me));
        Assert.False(RemoteRun.MayRun(File(0x1A5, 7, 50), me));            // rw-r--r-x: group has no x though others do
        // others
        Assert.True(RemoteRun.MayRun(File(0x1A5, 7, 8), me));              // rw-r--r-x
        Assert.False(RemoteRun.MayRun(File(0x1E8, 7, 8), me));             // rwxr-x---
        Assert.False(RemoteRun.MayRun(File(0x1A4, 7, 8), me));
    }

    [Fact]
    public void MayRun_for_root_and_a_login_nothing_lists_needs_any_run_bit()
    {
        Assert.True(RemoteRun.MayRun(File(0x40, 7, 8), Login(0, 0)));
        Assert.False(RemoteRun.MayRun(File(0x1A4, 7, 8), Login(0, 0)));
        Assert.True(RemoteRun.MayRun(File(0x1, 7, 8), null));
        Assert.False(RemoteRun.MayRun(File(0x1A4), null));
    }

    [Fact]
    public void Run_bits_are_added_where_readable_and_all_taken_away()
    {
        Assert.Equal(0x1ED, RemoteRun.WithRun(0x1A4));  // rw-r--r-- -> rwxr-xr-x
        Assert.Equal(0x1C0, RemoteRun.WithRun(0x180));  // rw------- -> rwx------
        Assert.Equal(0x1E8, RemoteRun.WithRun(0x1A0));  // rw-r----- -> rwxr-x---
        Assert.Equal(0x1ED, RemoteRun.WithRun(0x1ED));
        Assert.True(RemoteRun.IsExecutable(0x1ED));
        Assert.True(RemoteRun.IsExecutable(0x1));
        Assert.False(RemoteRun.IsExecutable(0x1A4));
        Assert.Equal(0x1A4, RemoteRun.WithoutRun(0x1ED));
    }

    [Fact]
    public void WithRun_WithoutRun_keep_the_special_bits()
    {
        // 04640 -> 04750, as chmod +x; and back
        Assert.Equal(0x800 | 0x1E8, RemoteRun.WithRun(0x800 | 0x1A0));
        Assert.Equal(0x800 | 0x400 | 0x200 | 0x1A4, RemoteRun.WithoutRun(0xE00 | 0x1ED));
        // a file no one may read gains nothing
        Assert.Equal(0x80, RemoteRun.WithRun(0x80));
    }
}
