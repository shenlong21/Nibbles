using System.ComponentModel;
using System.Diagnostics;
using Nibbles.Core.Programs;
using Nibbles.Core.State;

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

    /// <summary>Names a host takes in an address in front of a token, which are no one's secret: masking "git" would hide
    /// that word all through the crash log.</summary>
    private static readonly string[] Everyones = ["git", "oauth2", "x-access-token", "x-token-auth"];

    /// <summary>Clones <paramref name="address"/> into <paramref name="target"/>, which must not hold anything. Stopped or
    /// failed, what it made there is taken away again. It may take as long as it keeps saying something
    /// (<see cref="GitLimits.Silence"/>). Git is never looked for in <paramref name="openFolder"/>, nor beside the target.</summary>
    /// <exception cref="GitException">Git was not found, the folder is not empty, or Git would not clone.</exception>
    /// <exception cref="GitEndedException">It said nothing for too long.</exception>
    /// <exception cref="OperationCanceledException">It was stopped.</exception>
    public static async Task CloneAsync(string address, string target, IProgress<string> progress, CancellationToken cancel,
        GitLimits? limits = null, string? openFolder = null)
    {
        limits ??= GitLimits.Default;
        Remember(address);
        string full = Path.GetFullPath(target);
        string? parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(full));
        string path = string.Join(Path.PathSeparator, ProgramPaths.Folders(limits.SearchPath, openFolder));
        if (ProgramPaths.Find("git", parent, path) is not { } program)
        {
            throw new GitException("Git was not found. Install it, then open Nibbles again.");
        }
        bool there = Directory.Exists(target);
        if (File.Exists(target) || (there && Directory.EnumerateFileSystemEntries(target).Any()))
        {
            throw new GitException($"{target} already exists and is not empty.");
        }
        // Git runs in the nearest folder that is there: it makes the rest of the target's path itself.
        while (parent is not null && !Directory.Exists(parent))
        {
            parent = Path.GetDirectoryName(parent);
        }
        ProcessStartInfo start = new(program) { WorkingDirectory = parent ?? full };
        // After "--", an address that starts with a dash is not read as an option.
        foreach (string argument in (string[])[.. Git.Careful, "clone", "--progress", "--", address, full])
        {
            start.ArgumentList.Add(argument);
        }
        GitPrompts.Refuse(start);
        bool done = false;
        try
        {
            // Progress is written over and over on one line, ended by a carriage return.
            ChildResult ran = await ChildProcesses.RunAsync(start, openFolder, ChildLimit.Silent(limits.Silence, limits.Clock),
                said: progress.Report, letGo: true, cancel: cancel);
            cancel.ThrowIfCancellationRequested();
            done = ran.ExitCode == 0;
            if (!done)
            {
                throw new GitException(GitPrompts.Explain(Lasting(ran.Errors)));
            }
        }
        catch (ChildEndedException ended) when (ended.Why == ChildEnd.Cancelled)
        {
            throw new OperationCanceledException(cancel);
        }
        catch (ChildEndedException ended)
        {
            // Nothing is left to hold a lock: what the clone made goes with it.
            throw new GitEndedException(ended.Why, limits.Silence, looking: false, []);
        }
        catch (Exception failed) when (failed is Win32Exception or IOException)
        {
            throw new GitException(failed.Message);
        }
        finally
        {
            if (!done)
            {
                Remove(full, keep: there);
            }
        }
    }

    /// <summary>What Git said, without the progress it wrote over: of each line that was ended, what stood on it last.</summary>
    private static string Lasting(string errors) => string.Join('\n', errors.Split('\n')[..^1]
        .Select(line => line[(line.TrimEnd('\r').LastIndexOf('\r') + 1)..].TrimEnd('\r'))
        .Where(line => line.Length > 0)).Trim();

    /// <summary>The user and password written in an address are secrets from now on, as typed and percent-decoded: a token is
    /// often given as the user alone.</summary>
    private static void Remember(string address)
    {
        string text = address.Trim();
        int scheme = text.IndexOf("://", StringComparison.Ordinal);
        string rest = scheme < 0 ? text : text[(scheme + 3)..];
        int slash = rest.IndexOf('/');
        string authority = slash < 0 ? rest : rest[..slash];
        // Without a scheme, "user@host:path" is an address too; anything else with an "@" is a folder's name.
        int at = authority.LastIndexOf('@');
        if (scheme >= 0 && at < 0 && authority.IndexOf(':') is var begun && begun > 0 && authority[0] != '[')
        {
            // A password with a slash in it. What stands before the colon may be a host and its port, so it is not kept.
            for (int end = rest.IndexOf('@'); end >= 0; end = rest.IndexOf('@', end + 1))
            {
                string password = rest.Substring(begun + 1, end - begun - 1);
                KnownSecrets.Add(password);
                KnownSecrets.Add(Uri.UnescapeDataString(password));
            }
            return;
        }
        if (at <= 0 || (scheme < 0 && (authority.IndexOf(':') is var colon && colon >= 0 && colon < at || rest.IndexOf(':', at) < 0)))
        {
            return;
        }
        string[] parts = authority[..at].Split(':', 2);
        for (int i = 0; i < parts.Length; i++)
        {
            if (i == 0 && Everyones.Contains(parts[i], StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }
            KnownSecrets.Add(parts[i]);
            KnownSecrets.Add(Uri.UnescapeDataString(parts[i]));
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
