using System.Diagnostics;
using System.Globalization;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>The FakeProgram the tests start, and the processes it makes.</summary>
internal static class Fake
{
    public static string Program { get; } =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "Nibbles.FakeProgram.exe" : "Nibbles.FakeProgram");

    public static ProcessStartInfo Start(params string[] arguments) => new(Program, arguments);

    public static void Until(Func<bool> met, string what) =>
        Until(met, () => what);

    /// <summary>Waits, and says how things stood where it was in vain.</summary>
    public static void Until(Func<bool> met, Func<string> what)
    {
        if (!SpinWait.SpinUntil(met, TimeSpan.FromSeconds(60)))
        {
            Assert.Fail("Waited in vain for " + what());
        }
    }

    public static int[] Ids(string file) =>
        [.. File.ReadAllText(file).Split(' ').Select(id => int.Parse(id, CultureInfo.InvariantCulture))];

    /// <summary>Whether a process runs. On Linux one that has ended and waits to be reaped does not.</summary>
    public static bool Runs(int id)
    {
        try
        {
            if (!OperatingSystem.IsWindows())
            {
                string stat = File.ReadAllText($"/proc/{id}/stat");
                return stat[stat.LastIndexOf(')') + 2] != 'Z';
            }
            using Process process = Process.GetProcessById(id);
            return !process.HasExited;
        }
        catch (Exception failed) when (failed is ArgumentException or IOException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Ends a process a test started, by its id.</summary>
    public static void Kill(int id)
    {
        if (!Runs(id))
        {
            return;
        }
        try
        {
            using Process process = Process.GetProcessById(id);
            process.Kill();
            process.WaitForExit(TimeSpan.FromSeconds(10));
        }
        catch (Exception failed) when (failed is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // It has gone.
        }
    }
}
