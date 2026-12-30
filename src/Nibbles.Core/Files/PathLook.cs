namespace Nibbles.Core.Files;

/// <summary>What is at a path, or that the disk did not say in time.</summary>
public enum PathFound
{
    File,
    Folder,

    /// <summary>Nothing is there, or the system would not say.</summary>
    Missing,

    /// <summary>No answer within the limit: a network drive that is not reached, say. It may well be there.</summary>
    NoAnswer,
}

/// <summary>Asks what is at a path off the caller's thread, and gives up after a limit: a dead network drive holds a
/// question for as long as the system does. A path is asked about once at a time, so the questions held do not pile up
/// threads: one asked again waits on the same answer.</summary>
/// <param name="ask">A test's stand-in for the disk; null for the disk.</param>
/// <param name="clock">What the limit is told by; null for the system's.</param>
public sealed class PathLook(Func<string, PathFound>? ask = null, TimeProvider? clock = null)
{
    /// <summary>How long the path named at a start, or the last folder, is waited for.</summary>
    public static readonly TimeSpan Named = TimeSpan.FromSeconds(2);

    /// <summary>How long a list of recent paths is waited for, all of it: its paths are asked side by side.</summary>
    public static readonly TimeSpan Listed = TimeSpan.FromSeconds(0.2);

    /// <summary>The one the app asks through, so that all of it shares one question a path.</summary>
    public static PathLook Shared { get; } = new();

    private readonly Func<string, PathFound> ask = ask ?? OnDisk;
    private readonly TimeProvider clock = clock ?? TimeProvider.System;
    private readonly Dictionary<string, Task<PathFound>> asking = new(Paths.Comparer);
    private readonly Lock gate = new();

    /// <summary>What is at the path, or <see cref="PathFound.NoAnswer"/> once the limit has passed. The caller's thread
    /// never waits on the disk, so the task may be blocked on where a caller has nothing to await.</summary>
    public async Task<PathFound> AskAsync(string path, TimeSpan limit)
    {
        try
        {
            return await Question(path).WaitAsync(limit, clock).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return PathFound.NoAnswer;
        }
    }

    private Task<PathFound> Question(string path)
    {
        string key = Path.TrimEndingDirectorySeparator(path);
        lock (gate)
        {
            if (!asking.TryGetValue(key, out Task<PathFound>? question))
            {
                // A thread of its own: one held for minutes must not be one the pool's other work waits for.
                question = Task.Factory.StartNew(() => Answer(path, key), CancellationToken.None,
                    TaskCreationOptions.LongRunning, TaskScheduler.Default);
                asking[key] = question;
            }
            return question;
        }
    }

    /// <summary>Asks the disk, and forgets the question before answering it, so that the next one looks again.</summary>
    private PathFound Answer(string path, string key)
    {
        try
        {
            return ask(path);
        }
        finally
        {
            lock (gate)
            {
                asking.Remove(key);
            }
        }
    }

    private static PathFound OnDisk(string path) =>
        Directory.Exists(path) ? PathFound.Folder : System.IO.File.Exists(path) ? PathFound.File : PathFound.Missing;
}
