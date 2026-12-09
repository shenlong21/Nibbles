using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class CrashLogTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-crash-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    private string Log => Path.Combine(folder, CrashLog.FileName);

    private static Exception Thrown(string message)
    {
        try
        {
            throw new InvalidOperationException(message);
        }
        catch (InvalidOperationException error)
        {
            return error;
        }
    }

    [Fact]
    public void An_entry_says_when_what_and_where_with_the_whole_exception()
    {
        CrashLog.Write("Nibbles 9.9.9", "the UI thread", Thrown("it broke"), endsProcess: false, folder);

        string text = File.ReadAllText(Log);
        Assert.Contains("Nibbles 9.9.9", text);
        Assert.Contains("Caught by: the UI thread", text);
        Assert.Contains("InvalidOperationException: it broke", text);
        Assert.Contains(nameof(Thrown), text);
        Assert.False(CrashLog.TakeUnexpectedEnd(folder));
    }

    [Fact]
    public void Entries_follow_one_another()
    {
        CrashLog.Write("b", "one", Thrown("first"), false, folder);
        CrashLog.Write("b", "two", Thrown("second"), false, folder);

        string text = File.ReadAllText(Log);
        Assert.True(text.IndexOf("first", StringComparison.Ordinal) < text.IndexOf("second", StringComparison.Ordinal));
    }

    [Fact]
    public void An_error_that_ends_the_process_is_told_once_at_the_next_start()
    {
        CrashLog.Write("b", "no code caught it", Thrown("fatal"), endsProcess: true, folder);

        Assert.True(CrashLog.TakeUnexpectedEnd(folder));
        Assert.False(CrashLog.TakeUnexpectedEnd(folder));
    }

    [Fact]
    public void A_big_log_moves_aside_and_the_new_entry_starts_a_new_one()
    {
        File.WriteAllText(Log, new string('x', 300 * 1024));

        CrashLog.Write("b", "again", Thrown("new"), false, folder);

        Assert.StartsWith("[", File.ReadAllText(Log));
        Assert.Equal(300 * 1024, new FileInfo(Path.Combine(folder, "crash.old.log")).Length);
    }

    [Fact]
    public void A_log_that_cannot_be_written_is_no_second_fault()
    {
        string file = Path.Combine(folder, "in-the-way");
        File.WriteAllText(file, "a file where the folder should be");

        CrashLog.Write("b", "x", Thrown("lost"), endsProcess: true, file);

        Assert.False(CrashLog.TakeUnexpectedEnd(file));
    }
}
