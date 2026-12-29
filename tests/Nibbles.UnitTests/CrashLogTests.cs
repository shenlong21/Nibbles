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
        Assert.Contains("System.InvalidOperationException (0x80131509): it broke", text);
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

    private string Written(Exception error)
    {
        CrashLog.Write("b", "x", error, false, folder);
        return File.ReadAllText(Log);
    }

    [Fact]
    public void A_secret_in_any_error_of_an_entry_is_hidden_and_the_rest_stays()
    {
        KnownSecrets.Add("fake-Puffin-77");
        Exception inner = Thrown("the server refused fake-Puffin-77 twice");
        AggregateException many = new("logging in with fake-Puffin-77", inner, new FileNotFoundException("no file", "keys/fake-Puffin-77"));

        string text = Written(new InvalidOperationException("outer: fake-Puffin-77", many));

        Assert.DoesNotContain("fake-Puffin-77", text, StringComparison.Ordinal);
        Assert.Contains("System.InvalidOperationException (0x80131509): outer: (hidden)", text);
        Assert.Contains("System.AggregateException", text);
        Assert.Contains("the server refused (hidden) twice", text);
        Assert.Contains("System.IO.FileNotFoundException", text);
        Assert.Contains("File name: keys/(hidden)", text);
        Assert.Contains(nameof(Thrown), text);
    }

    [Fact]
    public void A_password_that_is_also_a_word_of_the_code_spoils_no_type_or_place()
    {
        KnownSecrets.Add(nameof(CrashLogTests));
        KnownSecrets.Add("InvalidOperationException");

        string text = Written(Thrown("CrashLogTests"));

        Assert.Contains("System.InvalidOperationException (0x80131509): (hidden)", text);
        Assert.Contains("Nibbles.UnitTests.CrashLogTests.Thrown", text);
    }

    [Fact]
    public void An_address_keeps_its_user_and_password_to_itself()
    {
        string text = Written(Thrown("unable to access 'https://ann:made-up@example.invalid/a.git/'"));

        Assert.Contains("'https://(hidden)@example.invalid/a.git/'", text);
        Assert.DoesNotContain("made-up", text, StringComparison.Ordinal);
    }

    [Fact]
    public void An_error_whose_own_parts_fail_is_still_written()
    {
        string text = Written(new InvalidOperationException("outer", new Faulty()));

        Assert.Contains("outer", text);
        Assert.Contains("could not be read: NotSupportedException", text);
    }

    [Fact]
    public void Errors_without_end_are_counted_past_a_hundred()
    {
        Exception deep = new InvalidOperationException("innermost");
        for (int i = 0; i < 10_000; i++)
        {
            deep = new InvalidOperationException("level", deep);
        }

        Assert.Contains("(more errors left out)", Written(deep));
        Assert.Contains("more errors left out", Written(new AggregateException(Enumerable.Range(0, 500).Select(i => new InvalidOperationException($"{i}")))));
    }

    private sealed class Faulty : Exception
    {
        public override string Message => throw new NotSupportedException();

        public override string StackTrace => throw new NotSupportedException();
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
