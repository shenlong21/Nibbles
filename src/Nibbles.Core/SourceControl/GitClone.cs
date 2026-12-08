using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Nibbles.Core.Scripts;

namespace Nibbles.Core.SourceControl;

/// <summary>Getting a copy of a repository, saying how far it has come, and stopping when asked.</summary>
public static class GitClone
{
    /// <summary>The folder Git would name after an address: its last part, without <c>.git</c>.</summary>
    public static string NameFrom(string address)
    {
        string trimmed = address.Trim().TrimEnd('/', '\\');
        if (trimmed.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[..^4].TrimEnd('/', '\\');
        }
        string name = trimmed[(trimmed.LastIndexOfAny(['/', '\\', ':']) + 1)..];
        return name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ? string.Empty : name;
    }

    /// <summary>Clones <paramref name="address"/> into <paramref name="target"/>, which must not hold anything. Stopped or
    /// failed, what it made there is taken away again.</summary>
    /// <exception cref="GitException">Git was not found, the folder is not empty, or Git would not clone.</exception>
    /// <exception cref="OperationCanceledException">It was stopped.</exception>
    public static async Task CloneAsync(string address, string target, IProgress<string> progress, CancellationToken cancel)
    {
        if (Shells.Program("git") is not { } program)
        {
            throw new GitException("Git was not found. Install it, then open Nibbles again.");
        }
        bool there = Directory.Exists(target);
        if (File.Exists(target) || (there && Directory.EnumerateFileSystemEntries(target).Any()))
        {
            throw new GitException($"{target} already exists and is not empty.");
        }
        ProcessStartInfo start = new(program)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardErrorEncoding = new UTF8Encoding(false),
            CreateNoWindow = true,
        };
        // After "--", an address that starts with a dash is not read as an option.
        foreach (string argument in new[] { "clone", "--progress", "--", address, target })
        {
            start.ArgumentList.Add(argument);
        }
        GitPrompts.Refuse(start);
        StringBuilder said = new();
        bool done = false;
        try
        {
            using Process process = Process.Start(start)!;
            process.StandardInput.Close();
            using CancellationTokenRegistration stop = cancel.Register(() => Kill(process));
            Task<string> output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            // Progress is written over and over on one line, ended by a carriage return.
            StringBuilder line = new();
            char[] read = new char[256];
            for (int count; (count = await process.StandardError.ReadAsync(read, CancellationToken.None)) > 0;)
            {
                foreach (char c in read.AsSpan(0, count))
                {
                    if (c is not ('\r' or '\n'))
                    {
                        line.Append(c);
                        continue;
                    }
                    if (line.Length > 0)
                    {
                        progress.Report(line.ToString());
                        if (c == '\n')
                        {
                            said.AppendLine(line.ToString());
                        }
                        line.Clear();
                    }
                }
            }
            await output;
            await process.WaitForExitAsync(CancellationToken.None);
            cancel.ThrowIfCancellationRequested();
            done = process.ExitCode == 0;
            if (!done)
            {
                throw new GitException(GitPrompts.Explain(said.ToString().Trim()));
            }
        }
        catch (Exception failed) when (failed is Win32Exception or IOException)
        {
            throw new GitException(failed.Message);
        }
        finally
        {
            if (!done)
            {
                Remove(target, keep: there);
            }
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception gone) when (gone is InvalidOperationException or Win32Exception)
        {
            // It ended by itself.
        }
    }

    /// <summary>Takes away what a clone that did not finish left, keeping the folder itself where it was there before.</summary>
    private static void Remove(string target, bool keep)
    {
        if (!Directory.Exists(target))
        {
            return;
        }
        try
        {
            // Git's own objects are read-only, which stops Windows deleting them.
            foreach (string file in Directory.EnumerateFiles(target, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
            if (!keep)
            {
                Directory.Delete(target, recursive: true);
                return;
            }
            foreach (FileSystemInfo entry in new DirectoryInfo(target).EnumerateFileSystemInfos())
            {
                if (entry is DirectoryInfo folder)
                {
                    folder.Delete(recursive: true);
                }
                else
                {
                    entry.Delete();
                }
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // What is left is the person's to remove; the clone's own failure is what is said.
        }
    }
}
