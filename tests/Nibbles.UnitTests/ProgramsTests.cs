using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Nibbles.Core.Programs;
using Nibbles.Tests;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class ProgramsTests : IDisposable
{
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-programs-").FullName;
    private readonly HeldTime clock = new();

    public void Dispose()
    {
        foreach (string file in Directory.EnumerateFiles(folder, "*.ids"))
        {
            foreach (int id in Fake.Ids(file))
            {
                Fake.Kill(id);
            }
        }
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void A_program_planted_in_the_open_folder_the_current_one_or_a_relative_entry_is_not_found()
    {
        string name = $"planted-{Guid.NewGuid():N}";
        string file = OperatingSystem.IsWindows() ? name + ".exe" : name;
        string open = Make("open");
        string tools = Make("tools");
        // Made in the current folder: the temp folder may be on another drive, which no relative path leads to.
        string relative = $"{name}-relative";
        string beside = Path.Combine(Directory.GetCurrentDirectory(), relative);
        string current = Path.Combine(Directory.GetCurrentDirectory(), file);
        File.WriteAllText(Path.Combine(open, file), string.Empty);
        try
        {
            Directory.CreateDirectory(beside);
            File.WriteAllText(Path.Combine(beside, file), string.Empty);
            File.WriteAllText(current, string.Empty);
            string path = string.Join(Path.PathSeparator, ".", relative, open + Path.DirectorySeparatorChar, Directory.GetCurrentDirectory(), tools);

            Assert.Null(ProgramPaths.Find(name, open, path));

            string real = Path.Combine(tools, file);
            File.WriteAllText(real, string.Empty);
            Assert.Equal(real, ProgramPaths.Find(name, open, path));
            // A folder inside the open one that the PATH names in full is the person's own choice.
            string inside = Directory.CreateDirectory(Path.Combine(open, "bin")).FullName;
            File.WriteAllText(Path.Combine(inside, file), string.Empty);
            Assert.Equal(Path.Combine(inside, file), ProgramPaths.Find(name, open, inside));
        }
        finally
        {
            File.Delete(current);
            if (Directory.Exists(beside))
            {
                Directory.Delete(beside, recursive: true);
            }
        }
    }

    /// <summary>As Linux throws for a current folder deleted since: programs are looked for all the same.</summary>
    [Fact]
    public void A_current_folder_that_is_gone_is_none_to_skip()
    {
        Assert.Null(ProgramPaths.Current(() => throw new FileNotFoundException()));
        Assert.Null(ProgramPaths.Current(() => throw new DirectoryNotFoundException()));
        Assert.Equal(Directory.GetCurrentDirectory(), ProgramPaths.Current(Directory.GetCurrentDirectory));
    }

    [Fact]
    public void A_batch_file_is_found_as_a_program_is()
    {
        string open = Make("open");
        string tools = Make("tools");
        File.WriteAllText(Path.Combine(open, "npm.cmd"), string.Empty);
        File.WriteAllText(Path.Combine(tools, "npm.cmd"), string.Empty);

        Assert.Equal(Path.Combine(tools, "npm.cmd"), ProgramPaths.Batch("npm", open, string.Join(Path.PathSeparator, open, tools)));
    }

    [Theory]
    [InlineData("git")]
    [InlineData("./git")]
    public async Task The_starter_takes_only_a_full_path(string program)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => ChildProcesses.RunAsync(new ProcessStartInfo(program), null, ChildLimit.None));
        Assert.Throws<ArgumentException>(() => ChildProcesses.Start(new ProcessStartInfo(program), null));
        Assert.Throws<ArgumentException>(() => ChildProcesses.StartApart(new ProcessStartInfo(program), null));
    }

    [Fact]
    public async Task A_program_that_is_not_there_does_not_start()
    {
        ProcessStartInfo start = new(Path.Combine(folder, "nothing.exe"));

        await Assert.ThrowsAsync<Win32Exception>(() => ChildProcesses.RunAsync(start, null, ChildLimit.None));
    }

    [Fact]
    public async Task A_child_gets_its_arguments_whole_and_a_path_of_the_folders_that_may_be_looked_in()
    {
        string[] odd = ["", "two words", "a\"quote", "%PATH%", "a&b|c", "back\\slash\\", "$HOME `x` ;", "é 漢字", "-n"];
        ProcessStartInfo start = Fake.Start(["started", .. odd]);
        start.WorkingDirectory = Make("open");
        string tools = Make("tools");
        start.Environment["PATH"] = string.Join(Path.PathSeparator, ".", start.WorkingDirectory, tools, "bin");

        ChildResult result = await ChildProcesses.RunAsync(start, null, ChildLimit.Whole(Long));

        Dictionary<string, string?> said = JsonSerializer.Deserialize<Dictionary<string, string?>>(result.Output)!;
        Assert.Equal(odd, JsonSerializer.Deserialize<string[]>(said["arguments"]!)!);
        Assert.Equal(tools, said["path"]);
        Assert.Equal(OperatingSystem.IsWindows() ? "1" : null, said["noCurrent"]);
    }

    [Fact]
    public async Task Much_input_and_much_output_at_once_block_nothing()
    {
        string much = string.Concat(Enumerable.Repeat("é 0123456789 abcdefghij\n", 200_000));
        int lines = 0;

        ChildResult result = await ChildProcesses.RunAsync(Fake.Start("echo"), null, ChildLimit.Whole(Long), much, _ => lines++).WaitAsync(Long);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(much, result.Output);
        Assert.Equal(much, result.Errors);
        Assert.Equal(200_000, lines);
    }

    [Fact]
    public async Task A_program_that_ends_before_reading_its_input_is_not_a_fault()
    {
        ChildResult result = await ChildProcesses.RunAsync(Fake.Start("exit", "3"), null, ChildLimit.None, new string('x', 4_000_000)).WaitAsync(Long);

        Assert.Equal(3, result.ExitCode);
    }

    [Fact]
    public async Task A_limit_on_the_whole_ends_the_program_and_what_it_started_when_it_passes_and_not_before()
    {
        string ids = Ids();
        Task<ChildResult> run = ChildProcesses.RunAsync(Fake.Start("spawn", ids, "stay"), null, ChildLimit.Whole(TimeSpan.FromSeconds(60), clock));
        Fake.Until(() => File.Exists(ids), "the program and its child");

        clock.Pass(TimeSpan.FromSeconds(59));
        Assert.False(run.IsCompleted);
        clock.Pass(TimeSpan.FromSeconds(1));

        ChildEndedException ended = await Assert.ThrowsAsync<ChildEndedException>(() => run.WaitAsync(Long));
        Assert.Equal(ChildEnd.TookTooLong, ended.Why);
        Assert.Equal(TimeSpan.FromSeconds(60), ended.Limit);
        Assert.DoesNotContain(Fake.Ids(ids), Fake.Runs);
    }

    [Fact]
    public async Task A_limit_on_silence_leaves_a_program_that_talks_and_ends_a_silent_one()
    {
        string say = Path.Combine(folder, "say");
        int heard = 0;
        Task<ChildResult> run = ChildProcesses.RunAsync(Fake.Start("talk", say), null, ChildLimit.Silent(TimeSpan.FromMinutes(10), clock),
            said: _ => Interlocked.Increment(ref heard));

        for (int line = 1; line <= 3; line++)
        {
            File.WriteAllText(say, string.Empty);
            Fake.Until(() => Volatile.Read(ref heard) == line, "a line");
            clock.Pass(TimeSpan.FromMinutes(9));
            Assert.False(run.IsCompleted);
        }
        clock.Pass(TimeSpan.FromMinutes(1));

        ChildEndedException ended = await Assert.ThrowsAsync<ChildEndedException>(() => run.WaitAsync(Long));
        Assert.Equal(ChildEnd.SaidNothing, ended.Why);
    }

    [Fact]
    public async Task A_cancel_ends_the_program_and_what_it_started()
    {
        string ids = Ids();
        using CancellationTokenSource stop = new();
        Task<ChildResult> run = ChildProcesses.RunAsync(Fake.Start("spawn", ids, "stay"), null, ChildLimit.None, cancel: stop.Token);
        Fake.Until(() => File.Exists(ids), "the program and its child");

        await stop.CancelAsync();

        ChildEndedException ended = await Assert.ThrowsAsync<ChildEndedException>(() => run.WaitAsync(Long));
        Assert.Equal(ChildEnd.Cancelled, ended.Why);
        Assert.DoesNotContain(Fake.Ids(ids), Fake.Runs);
    }

    [Fact]
    public async Task A_cancel_that_came_first_starts_nothing()
    {
        string ids = Ids();

        ChildEndedException ended = await Assert.ThrowsAsync<ChildEndedException>(
            () => ChildProcesses.RunAsync(Fake.Start("pid", ids), null, ChildLimit.None, cancel: new CancellationToken(true)));

        Assert.Equal(ChildEnd.Cancelled, ended.Why);
        Assert.False(File.Exists(ids));
    }

    /// <summary>A reader that is slow for longer than what was left behind is waited for, as on a machine with much to do: its
    /// text was lost, and an empty answer taken for the program's.</summary>
    [Fact]
    public async Task Output_not_read_yet_when_the_program_ended_is_waited_for()
    {
        using HeldEncoding held = new();
        ProcessStartInfo start = Fake.Start("echo");
        start.StandardOutputEncoding = start.StandardErrorEncoding = held;

        Task<ChildResult> run = ChildProcesses.RunAsync(start, null, ChildLimit.None, "é said\n");
        try
        {
            await Assert.ThrowsAsync<TimeoutException>(() => run.WaitAsync(TimeSpan.FromSeconds(4)));
        }
        finally
        {
            held.Go.Set();
        }

        ChildResult result = await run.WaitAsync(Long);
        Assert.Equal("é said\n", result.Output);
        Assert.Equal("é said\n", result.Errors);
        Assert.False(held.OnPool, "The output was read on a thread of the pool, which other work can hold up.");
    }

    [Fact]
    public async Task A_cancel_is_heard_while_the_output_of_a_program_that_ended_is_still_read()
    {
        string ids = Ids();
        using HeldEncoding held = new();
        using CancellationTokenSource stop = new();
        ProcessStartInfo start = Fake.Start("spawn", ids, "leave");
        start.StandardOutputEncoding = held;
        Task<ChildResult> run = ChildProcesses.RunAsync(start, null, ChildLimit.None, cancel: stop.Token);
        try
        {
            Fake.Until(() => File.Exists(ids) && !Fake.Runs(Fake.Ids(ids)[0]), "the program to end");

            await stop.CancelAsync();

            // Not what was read by then, which is nothing, as if it were all it said.
            ChildEndedException ended = await Assert.ThrowsAsync<ChildEndedException>(() => run.WaitAsync(Long));
            Assert.Equal(ChildEnd.Cancelled, ended.Why);
        }
        finally
        {
            held.Go.Set();
        }
    }

    [Theory]
    [InlineData("wait")]
    [InlineData("chatter")]
    public async Task A_program_that_ended_is_given_though_what_it_left_holds_its_output(string left)
    {
        string ids = Ids();

        ChildResult result = await ChildProcesses.RunAsync(Fake.Start("spawn", ids, "leave", "left", left), null, ChildLimit.Whole(Long)).WaitAsync(Long);

        Assert.Equal("left", result.Output);
        // What it left is not ended with it: it is held until Nibbles ends.
        Assert.True(Fake.Runs(Fake.Ids(ids)[1]));
    }

    /// <summary>A reader given all it asked for may ask again before it hands on what it has, and wait there for ever.</summary>
    /// <remarks>4096 bytes, and 8192 in fewer characters than are asked for at once.</remarks>
    [Theory]
    [InlineData('é', 2048, "")]
    [InlineData('漢', 2730, "ab")]
    public async Task What_fills_a_read_to_the_brim_is_given_though_the_output_is_held(char letter, int count, string end)
    {
        string much = new string(letter, count) + end;

        ChildResult result = await ChildProcesses.RunAsync(Fake.Start("spawn", Ids(), "leave", much), null, ChildLimit.Whole(Long)).WaitAsync(Long);

        Assert.Equal(much, result.Output);
    }

    [Fact]
    public async Task A_program_that_stays_has_its_streams_and_ends_with_all_it_started()
    {
        using RunningChild echo = ChildProcesses.Start(Fake.Start("echo"), null);
        await echo.StandardInput.WriteLineAsync("hello");
        await echo.StandardInput.FlushAsync();
        Assert.Equal("hello", await echo.StandardOutput.ReadLineAsync().WaitAsync(Long));
        echo.End();
        await echo.WaitForExitAsync().WaitAsync(Long);

        string ids = Ids();
        using RunningChild stays = ChildProcesses.Start(Fake.Start("spawn", ids, "leave"), null);
        await stays.WaitForExitAsync().WaitAsync(Long);
        Assert.True(Fake.Runs(Fake.Ids(ids)[1]));

        stays.End();

        Fake.Until(() => !Fake.Runs(Fake.Ids(ids)[1]), "what it left to end");
    }

    private string Make(string name) => Directory.CreateDirectory(Path.Combine(folder, name)).FullName;

    private string Ids() => Path.Combine(folder, $"{Guid.NewGuid():N}.ids");

    /// <summary>UTF-8 whose reader stands still, with what it read in its hands, until it is told to go on.</summary>
    private sealed class HeldEncoding() : UTF8Encoding(encoderShouldEmitUTF8Identifier: false), IDisposable
    {
        private volatile bool onPool;

        public ManualResetEventSlim Go { get; } = new();

        /// <summary>Whether any of it was read on a thread of the pool.</summary>
        public bool OnPool => onPool;

        public override Decoder GetDecoder() => new Held(this, base.GetDecoder());

        public void Dispose() => Go.Dispose();

        private sealed class Held(HeldEncoding from, Decoder inner) : Decoder
        {
            public override int GetCharCount(byte[] bytes, int index, int count) => inner.GetCharCount(bytes, index, count);

            public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
            {
                from.onPool |= Thread.CurrentThread.IsThreadPoolThread;
                from.Go.Wait();
                return inner.GetChars(bytes, byteIndex, byteCount, chars, charIndex);
            }
        }
    }
}
