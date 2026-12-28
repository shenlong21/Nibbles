using System.Diagnostics;
using Nibbles.Core.Programs;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Nothing Nibbles runs goes on after it, however it ends; what it started apart does. The host that stands for
/// Nibbles is a process of its own, so that it can be killed.</summary>
public sealed class LifelineTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-lifeline-").FullName;
    private readonly List<int> started = [];

    public void Dispose()
    {
        foreach (int id in started)
        {
            Fake.Kill(id);
        }
        Directory.Delete(folder, recursive: true);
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
        Fake.Until(() => File.Exists(file + ".child") && File.Exists(file + ".apart"), "the host's programs");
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

        Assert.True(host.WaitForExit(TimeSpan.FromSeconds(30)));
        Fake.Until(() => !children.Any(Fake.Runs), "the child and its child to end");
        Assert.True(Fake.Runs(apart), "What was started apart ended with the host.");
    }
}
