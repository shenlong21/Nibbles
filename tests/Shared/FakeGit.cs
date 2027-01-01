using System.Diagnostics;
using System.Globalization;
using Nibbles.Core.Programs;
using Xunit;

namespace Nibbles.Tests;

/// <summary>The FakeProgram copied as "git" into a folder of its own, which stands for the PATH: the real Git, but for what
/// it is told.</summary>
internal sealed class FakeGit
{
    public FakeGit(string folder)
    {
        Folder = folder;
        Directory.CreateDirectory(folder);
        foreach (string file in new[] { "Nibbles.FakeProgram.dll", "Nibbles.FakeProgram.runtimeconfig.json", "Nibbles.Core.dll" })
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, file), Path.Combine(folder, file));
        }
        string windows = OperatingSystem.IsWindows() ? ".exe" : string.Empty;
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Nibbles.FakeProgram" + windows), Path.Combine(folder, "git" + windows));
        Tell();
    }

    public string Folder { get; }

    private static string Real => ProgramPaths.Find("git", folder: null)!;

    /// <summary>What it is to do from now on (see the FakeProgram); nothing besides what Git does, with nothing told.</summary>
    public void Tell(params IEnumerable<string> lines)
    {
        // What an earlier telling held a command at says nothing of this one.
        foreach (string held in Directory.EnumerateFiles(Folder, "git.at.*"))
        {
            File.Delete(held);
        }
        string[] told = ["real=" + Real, .. lines];
        // A call just begun may be reading what it was told before.
        Assert.True(SpinWait.SpinUntil(() =>
        {
            try
            {
                File.WriteAllLines(Path.Combine(Folder, "git.told"), told);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
        }, TimeSpan.FromSeconds(30)), "Waited in vain to tell the fake Git.");
    }

    /// <summary>Waits until a command has come to where it is held, and gives its process id.</summary>
    public async Task<int> Reached(string command)
    {
        string file = Path.Combine(Folder, "git.at." + command);
        // On a thread of its own: what is waited for may need the test's.
        int id = 0;
        await Task.Run(() => Assert.True(SpinWait.SpinUntil(() =>
        {
            try
            {
                return File.Exists(file) && int.TryParse(File.ReadAllText(file), CultureInfo.InvariantCulture, out id);
            }
            catch (IOException)
            {
                // Just put there, and still held: by the fake, or by what looks files over for viruses.
                return false;
            }
        }, TimeSpan.FromSeconds(30)), "Waited in vain for git " + command));
        return id;
    }

    /// <summary>Lets a gated command go on.</summary>
    public void Go() => File.WriteAllText(Path.Combine(Folder, "git.go"), string.Empty);

    /// <summary>Has a hanging command say a line.</summary>
    public void Say() => File.WriteAllText(Path.Combine(Folder, "git.say"), string.Empty);

    /// <summary>The arguments of each call so far, with tabs between.</summary>
    public string[] Calls() => File.ReadAllLines(Path.Combine(Folder, "git.calls"));

    /// <summary>The folder its last call ran in.</summary>
    public string RanIn() => File.ReadAllLines(Path.Combine(Folder, "git.from"))[0];

    /// <summary>The GIT_ variables its last call was given, each as "name=value".</summary>
    public string[] Variables() => File.ReadAllLines(Path.Combine(Folder, "git.from"))[1..];

    /// <summary>The folders of the PATH its last call was given, where Git looks for what it starts in turn.</summary>
    public string[] Searched() => File.ReadAllText(Path.Combine(Folder, "git.path")).Split(Path.PathSeparator);

    /// <summary>Has a repository's commits, once made, make the file and then wait for ever.</summary>
    public static void HoldAfterCommit(string repository, string made) => HoldAt("post-commit", repository, made);

    /// <summary>Has a repository's commits, before they are made, make the file and then wait for ever.</summary>
    public static void HoldBeforeCommit(string repository, string begun) => HoldAt("pre-commit", repository, begun);

    private static void HoldAt(string name, string repository, string made)
    {
        string hook = Path.Combine(repository, ".git", "hooks", name);
        Directory.CreateDirectory(Path.GetDirectoryName(hook)!);
        File.WriteAllText(hook, $"#!/bin/sh\n: > '{made.Replace('\\', '/')}'\nwhile :; do sleep 1; done\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>The real Git, to set a test up.</summary>
    public static void Run(string folder, params string[] arguments)
    {
        ProcessStartInfo start = new(Real, arguments) { WorkingDirectory = folder, RedirectStandardError = true };
        using Process process = Process.Start(start)!;
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, error);
    }

    /// <summary>Removes a test's folder, Git's read-only objects and all.</summary>
    public static void Remove(string folder)
    {
        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
        Directory.Delete(folder, recursive: true);
    }
}
