using System.Diagnostics;
using Nibbles.Core.Programs;
using Nibbles.Tests;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Nothing Nibbles runs goes on after it, however it ends; what it started apart does, and what Git left open once it had ended by itself. The host that stands for
/// Nibbles is a process of its own, so that it can be killed.</summary>
public sealed class LifelineTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-lifeline-").FullName;
    private readonly List<int> started = [];

    public void Dispose()
    {
        // A test that failed before it had read the ids leaves them in their files: a program left running holds the runner's
        // output open.
        IEnumerable<int> unread = new[] { "ids", "ids.child", "ids.apart" }.Select(name => Path.Combine(folder, name)).Where(File.Exists).SelectMany(Fake.Ids);
        foreach (int id in started.Concat(unread).Distinct().ToList())
        {
            Fake.Kill(id);
        }
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // A program just ended may hold it a moment longer; it is a temporary folder.
        }
    }

    [Fact]
    public void The_watchers_script_has_Linuxs_line_ends_wherever_it_was_built() =>
        Assert.DoesNotContain('\r', ProcessFamily.WatchScript);

    [Theory]
    [InlineData("stay")]
    [InlineData("exit")]
    public void A_child_and_its_child_end_with_the_host_and_one_started_apart_does_not(string manner)
    {
        string file = Path.Combine(folder, "ids");
        ProcessStartInfo start = Fake.Start("host", file, manner);
        start.RedirectStandardInput = true;
        using Process host = Process.Start(start)!;
        started.Add(host.Id);
        Fake.Until(() => File.Exists(file + ".child") && File.Exists(file + ".apart"),
            () => $"the host's programs; the host {(host.HasExited ? $"ended with {host.ExitCode}" : "runs")}, and there is: {string.Join(", ", Directory.GetFiles(folder).Select(Path.GetFileName))}");
        int[] children = Fake.Ids(file + ".child");
        int apart = Fake.Ids(file + ".apart")[0];
        started.AddRange(children);
        started.Add(apart);
        Assert.All(children, id => Assert.True(Fake.Runs(id)));

        if (manner == "stay")
        {
            host.Kill();
        }
        else
        {
            host.StandardInput.WriteLine();
        }

        Assert.True(host.WaitForExit(TimeSpan.FromSeconds(60)), "The host did not end.");
        Fake.Until(() => !children.Any(Fake.Runs), () => $"the child and its child to end; of {string.Join(", ", children)} there runs {string.Join(", ", children.Where(Fake.Runs))}");
        Assert.True(Fake.Runs(apart), "What was started apart ended with the host.");
    }

    [Theory]
    [InlineData("fetch")]
    [InlineData("clone")]
    public void What_Git_opened_and_left_goes_on_after_Nibbles_once_Git_ended_by_itself(string command)
    {
        FakeGit fake = new(Path.Combine(folder, "fake"));
        fake.Tell("fail=" + command, "open=" + Fake.Program);
        string work = Path.Combine(folder, "work"), done = Path.Combine(folder, "done"), opened = Path.Combine(fake.Folder, "git.opened");
        if (command == "fetch")
        {
            FakeGit.Run(folder, "init", "-q", "work");
        }
        using Process host = Process.Start(Fake.Start("work", fake.Folder, command, work, done))!;
        started.Add(host.Id);
        Fake.Until(() => File.Exists(done), "Git to end");
        int browser = Fake.Ids(opened)[0];
        started.Add(browser);
        Assert.True(Fake.Runs(browser), "It ended with Git.");

        host.Kill();
        Assert.True(host.WaitForExit(TimeSpan.FromSeconds(30)));

        // Long enough for the system, or the watcher, to have ended it.
        Assert.False(SpinWait.SpinUntil(() => !Fake.Runs(browser), TimeSpan.FromSeconds(3)), "It ended with Nibbles.");
    }

    [Fact]
    public async Task What_Git_opened_ends_with_it_where_Git_is_stopped()
    {
        string ids = Path.Combine(folder, "ids");
        using CancellationTokenSource stop = new();
        Task<ChildResult> run = ChildProcesses.RunAsync(Fake.Start("spawn", ids, "stay"), null, ChildLimit.None, letGo: true, cancel: stop.Token);
        await Task.Run(() => Fake.Until(() => File.Exists(ids), "the child"));
        int[] children = Fake.Ids(ids);
        started.AddRange(children);

        stop.Cancel();

        await Assert.ThrowsAsync<ChildEndedException>(() => run);
        Assert.DoesNotContain(children, Fake.Runs);
    }
}
