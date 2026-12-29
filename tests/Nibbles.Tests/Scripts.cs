using System.Diagnostics;
using System.Text;

namespace Nibbles.Tests;

/// <summary>For the tests of what holds the way work is run: where the repository is, where <c>pwsh</c> and <c>git</c> are,
/// and running one of them.</summary>
internal static class Scripts
{
    private static readonly TimeSpan Most = TimeSpan.FromMinutes(1);

    public static string Root { get; } = FindRoot();

    /// <summary>PowerShell 7, or nothing on a machine without it: the hooks are not run there.</summary>
    public static string? Pwsh { get; } = Program("pwsh");

    public static string Git { get; } = Program("git") ?? throw new InvalidOperationException("Git was not found on the PATH.");

    /// <summary>Runs a program to its end. The <c>GIT_*</c> variables of the machine are not passed on, so that nothing run
    /// in a scratch repository can act on a real one.</summary>
    public static Answer Run(string program, IEnumerable<string> arguments, string? input = null, string? folder = null,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        UTF8Encoding utf8 = new(false);
        ProcessStartInfo start = new(program)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardInputEncoding = utf8,
            StandardOutputEncoding = utf8,
            StandardErrorEncoding = utf8,
            WorkingDirectory = folder ?? Root,
        };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        foreach (string name in start.Environment.Keys.Where(name => name.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            start.Environment.Remove(name);
        }
        foreach ((string name, string value) in environment ?? new Dictionary<string, string>())
        {
            start.Environment[name] = value;
        }
        using Process process = Process.Start(start)!;
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        process.StandardInput.Write(input);
        process.StandardInput.Close();
        if (!process.WaitForExit(Most))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{program} {string.Join(' ', start.ArgumentList)} did not end in {Most}");
        }
        return new Answer(process.ExitCode, output.GetAwaiter().GetResult(), error.GetAwaiter().GetResult());
    }

    private static string? Program(string name) =>
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator)
            .Select(folder => Path.Combine(folder, OperatingSystem.IsWindows() ? name + ".exe" : name))
            .FirstOrDefault(File.Exists);

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !Directory.Exists(Path.Combine(at, "src", "Nibbles.App")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    internal sealed record Answer(int Code, string Output, string Error);
}
