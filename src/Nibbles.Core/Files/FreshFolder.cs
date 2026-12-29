namespace Nibbles.Core.Files;

/// <summary>A new folder beside another, which takes its place by renaming only once what was made in it is whole. Until
/// then the old one is as it was; disposed without <see cref="TakeAsync"/>, the new one is removed. What a process that was
/// killed left beside the folder is cleared by the next. A file held open beside it keeps every other copy of Nibbles out
/// meanwhile; the system lets go of it however the one that holds it ends.</summary>
public sealed class FreshFolder : IDisposable
{
    private const string New = ".new-";
    private const string Old = ".old-";
    private const string Held = ".lock";

    /// <summary>A rename that Windows refuses for a moment (a virus scanner reading what was just written) is tried again.</summary>
    private const int Tries = 10;

    private static readonly TimeSpan Between = TimeSpan.FromMilliseconds(200);

    private readonly string target;
    private readonly FileStream held;
    private bool taken;

    private FreshFolder(string target, FileStream held)
    {
        this.target = target;
        this.held = held;
        Path = target + New + Guid.NewGuid().ToString("N");
    }

    /// <summary>The new folder, to fill.</summary>
    public string Path { get; }

    /// <exception cref="IOException">A fresh folder for this one is being filled already, by this Nibbles or another.</exception>
    public static FreshFolder For(string target)
    {
        string full = System.IO.Path.GetFullPath(target);
        FreshFolder fresh = new(full, Hold(full));
        try
        {
            ClearLeft(fresh.target);
            Directory.CreateDirectory(fresh.Path);
            return fresh;
        }
        catch
        {
            fresh.Dispose();
            throw;
        }
    }

    /// <summary>Puts the new folder where the old one was. Where it cannot, the old one stays as it was.</summary>
    /// <exception cref="IOException">A folder could not be renamed: on Windows, a program still holds a file in it.</exception>
    public async Task TakeAsync(CancellationToken cancel)
    {
        string? old = null;
        if (Directory.Exists(target))
        {
            old = target + Old + Guid.NewGuid().ToString("N");
            await MoveAsync(target, old, cancel).ConfigureAwait(false);
        }
        try
        {
            await MoveAsync(Path, target, cancel).ConfigureAwait(false);
        }
        catch
        {
            if (old is not null)
            {
                Directory.Move(old, target);
            }
            throw;
        }
        taken = true;
        if (old is not null)
        {
            TryDelete(old);
        }
    }

    public void Dispose()
    {
        if (!taken)
        {
            TryDelete(Path);
        }
        held.Dispose();
    }

    private static FileStream Hold(string target)
    {
        string file = target + Held;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        try
        {
            return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);
        }
        catch (IOException failed) when (File.Exists(file))
        {
            throw new IOException("It is being installed already.", failed);
        }
        catch (UnauthorizedAccessException failed) when (File.Exists(file))
        {
            throw new IOException($"The file {file} cannot be opened. Try again; if it is still in the way, delete it.", failed);
        }
    }

    private static async Task MoveAsync(string from, string to, CancellationToken cancel)
    {
        for (int tried = 1; ; tried++)
        {
            try
            {
                Directory.Move(from, to);
                return;
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
            {
                if (tried == Tries)
                {
                    throw new IOException($"The folder {from} could not be renamed: a program is still using it.", failed);
                }
                await Task.Delay(Between, cancel).ConfigureAwait(false);
            }
        }
    }

    private static void ClearLeft(string target)
    {
        string? beside = System.IO.Path.GetDirectoryName(target);
        if (beside is null || !Directory.Exists(beside))
        {
            return;
        }
        string name = System.IO.Path.GetFileName(target);
        // Killed between the two renames: the old one is all there is.
        if (!Directory.Exists(target) && Directory.EnumerateDirectories(beside, name + Old + "*").FirstOrDefault() is { } kept)
        {
            Directory.Move(kept, target);
        }
        foreach (string left in Directory.EnumerateDirectories(beside, name + New + "*")
            .Concat(Directory.EnumerateDirectories(beside, name + Old + "*")).ToList())
        {
            TryDelete(left);
        }
    }

    private static void TryDelete(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Still held: the next one clears it.
        }
    }
}
