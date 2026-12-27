using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class OneRunTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-one-").FullName;
    private readonly List<OneRun> runs = [];
    private readonly ConcurrentQueue<string?> taken = new();

    /// <summary>Limits that are waited for only where something is wrong.</summary>
    private static readonly OneRunOptions Patient = new()
    {
        Limit = TimeSpan.FromSeconds(30),
        StartingLimit = TimeSpan.FromSeconds(60),
        AllowForeground = _ => { },
    };

    private static readonly TimeSpan Guard = TimeSpan.FromSeconds(60);

    public void Dispose()
    {
        runs.ForEach(run => run.Dispose());
        Directory.Delete(folder, true);
    }

    private Task<StartOutcome> Start(string? path = null, OneRunOptions? options = null) =>
        OneRun.StartAsync(folder, path, options ?? Patient);

    private async Task<OneRun> TheOne(OneRunOptions? options = null)
    {
        StartOutcome outcome = await Start(options: options).WaitAsync(Guard);
        Assert.Equal(StartKind.TheOne, outcome.Kind);
        runs.Add(outcome.Run!);
        return outcome.Run!;
    }

    private Task<bool> Take(StartRequest request)
    {
        taken.Enqueue(request.Path);
        return Task.FromResult(true);
    }

    [Fact]
    public async Task Two_started_at_once_make_one_and_the_other_hands_its_path_over()
    {
        string file = Path.Combine(folder, "a.md");
        Task<StartOutcome> first = Start(file), second = Start(file);

        Task<StartOutcome> won = await Task.WhenAny(first, second).WaitAsync(Guard);
        StartOutcome one = await won;
        Assert.Equal(StartKind.TheOne, one.Kind);
        runs.Add(one.Run!);
        one.Run!.Receive(Take);

        StartOutcome other = await (won == first ? second : first).WaitAsync(Guard);
        Assert.Equal(StartKind.HandedOver, other.Kind);
        Assert.Equal([file], taken);
    }

    [Fact]
    public async Task A_path_is_handed_over_full_and_nothing_as_nothing_and_the_one_may_come_to_the_front()
    {
        (await TheOne()).Receive(Take);
        List<int> allowed = [];

        StartOutcome named = await Start("relative.txt", Patient with { AllowForeground = allowed.Add }).WaitAsync(Guard);
        StartOutcome bare = await Start().WaitAsync(Guard);

        Assert.Equal(StartKind.HandedOver, named.Kind);
        Assert.Equal(StartKind.HandedOver, bare.Kind);
        Assert.Equal([Path.GetFullPath("relative.txt"), null], taken);
        Assert.Equal([Environment.ProcessId], allowed);
    }

    [Fact]
    public async Task What_a_crash_left_in_running_json_is_no_hindrance()
    {
        File.WriteAllText(Path.Combine(folder, "running.json"), """{"Pipe":"nibbles-gone","Process":1,"Session":0}""");

        (await TheOne()).Receive(Take);

        Assert.Equal(StartKind.HandedOver, (await Start().WaitAsync(Guard)).Kind);
    }

    [Fact]
    public async Task A_start_beside_one_that_has_not_written_where_it_is_yet_waits_and_takes_its_place_when_it_goes()
    {
        File.WriteAllText(Path.Combine(folder, "running.json"), """{"Pipe":"nibbles-gone","Process":1,"Session":0}""");
        Task<StartOutcome> start;
        using (new FileStream(Path.Combine(folder, "running.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            // Another session's number is in the stale file only on Windows' account: give it this one.
            using Process own = Process.GetCurrentProcess();
            File.WriteAllText(Path.Combine(folder, "running.json"), $$"""{"Pipe":"nibbles-gone","Process":1,"Session":{{own.SessionId}}}""");
            start = Start();
            Assert.False(start.IsCompleted);
        }

        StartOutcome outcome = await start.WaitAsync(Guard);

        Assert.Equal(StartKind.TheOne, outcome.Kind);
        runs.Add(outcome.Run!);
    }

    [Fact]
    public async Task One_still_starting_is_waited_for_longer_than_one_that_runs()
    {
        OneRun one = await TheOne();
        Task<StartOutcome> second = Start(options: Patient with { Limit = TimeSpan.FromSeconds(2) });

        // Still waiting past the ordinary limit: that time is the thing under test.
        await Assert.ThrowsAsync<TimeoutException>(() => second.WaitAsync(TimeSpan.FromSeconds(3)));
        one.Receive(Take);

        Assert.Equal(StartKind.HandedOver, (await second.WaitAsync(Guard)).Kind);
    }

    [Fact]
    public async Task One_that_is_ending_answers_no_and_the_sender_becomes_the_next()
    {
        OneRun ending = await TheOne();
        TaskCompletionSource asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ending.Receive(_ =>
        {
            asked.TrySetResult();
            return Task.FromResult(false);
        });
        Task<StartOutcome> second = Start();
        await asked.Task.WaitAsync(Guard);

        ending.Dispose();
        StartOutcome outcome = await second.WaitAsync(Guard);

        Assert.Equal(StartKind.TheOne, outcome.Kind);
        runs.Add(outcome.Run!);
    }

    [Fact]
    public async Task One_that_hangs_leaves_the_sender_apart_once_the_limit_is_over()
    {
        TaskCompletionSource<bool> never = new();
        (await TheOne()).Receive(_ => never.Task);
        TimeSpan limit = TimeSpan.FromSeconds(2);

        StartOutcome outcome = await Start(options: Patient with { Limit = limit }).WaitAsync(Guard);

        Assert.Equal(new StartOutcome(StartKind.Apart, Apart: ApartReason.NoAnswer), outcome);
    }

    [Fact]
    public async Task A_request_its_sender_has_given_up_on_is_dropped()
    {
        OneRun one = await TheOne();
        TimeSpan limit = TimeSpan.FromSeconds(1);
        StartOutcome gaveUp = await Start(Path.Combine(folder, "old"), Patient with { Limit = limit, StartingLimit = limit }).WaitAsync(Guard);
        Assert.Equal(ApartReason.NoAnswer, gaveUp.Apart);

        one.Receive(Take);
        await Start(Path.Combine(folder, "new")).WaitAsync(Guard);

        Assert.Equal([Path.Combine(folder, "new")], taken);
    }

    [Fact]
    public async Task A_request_that_is_old_as_it_arrives_is_answered_no()
    {
        (await TheOne()).Receive(Take);

        List<string> answers = await SendRaw($$"""{"Version":1,"Path":null,"Until":{{Environment.TickCount64 - 1}},"StartingUntil":0}""");

        Assert.Equal(["running", "no"], answers);
        Assert.Empty(taken);
    }

    [Theory]
    [InlineData("""{"Version":2,"Path":null,"Until":9223372036854775807,"StartingUntil":9223372036854775807}""")]
    [InlineData("""{"Version":1,"Path":"not/full","Until":9223372036854775807,"StartingUntil":9223372036854775807}""")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData(null)]
    public async Task A_message_that_is_wrong_or_too_long_is_refused(string? message)
    {
        (await TheOne()).Receive(Take);

        Assert.Empty(await SendRaw(message ?? new string('a', 70_000)));
        Assert.Empty(taken);
        // And it goes on listening.
        Assert.Equal(StartKind.HandedOver, (await Start().WaitAsync(Guard)).Kind);
    }

    [Fact]
    public async Task One_in_another_session_is_not_waited_for()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        using Process own = Process.GetCurrentProcess();
        using FileStream held = new(Path.Combine(folder, "running.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        File.WriteAllText(Path.Combine(folder, "running.json"), $$"""{"Pipe":"nibbles-gone","Process":1,"Session":{{own.SessionId + 1}}}""");

        StartOutcome outcome = await Start().WaitAsync(Guard);

        Assert.Equal(ApartReason.OtherSession, outcome.Apart);
    }

    [Fact]
    public async Task A_data_folder_that_cannot_be_written_is_not_waited_for()
    {
        // A file where the folder should be: nothing can be written in it, on any system and as any user.
        string file = Path.Combine(folder, "taken");
        File.WriteAllText(file, string.Empty);

        StartOutcome outcome = await OneRun.StartAsync(file, null, Patient).WaitAsync(Guard);

        Assert.Equal(ApartReason.CannotWrite, outcome.Apart);
    }

    /// <summary>Sends a line as a sender would, and gives back every line answered until the pipe is closed.</summary>
    private async Task<List<string>> SendRaw(string line)
    {
        using JsonDocument found = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "running.json")));
        await using NamedPipeClientStream client = new(".", found.RootElement.GetProperty("Pipe").GetString()!, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        using CancellationTokenSource guard = new(Guard);
        await client.ConnectAsync(guard.Token);
        List<string> answers = [];
        try
        {
            await client.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"), guard.Token);
            using StreamReader reader = new(client, Encoding.UTF8, leaveOpen: true);
            while (answers.Count < 2 && await reader.ReadLineAsync(guard.Token) is { } answer)
            {
                answers.Add(answer);
            }
        }
        catch (IOException)
        {
            // Closed on us while still writing: refused.
        }
        return answers;
    }
}
