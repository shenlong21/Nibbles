using System.Diagnostics;
using Nibbles.Core.Programs;

namespace Nibbles.Core.Files;

/// <summary>The computer's own file manager, asked to show a file.</summary>
public static class FileManager
{
    /// <summary>The command that shows a file there, as menus name it.</summary>
    public static string Words => OperatingSystem.IsWindows() ? "Show in File Explorer" : "Show in File Manager";

    /// <summary>What to start to show a file: Explorer with the file chosen, or elsewhere the file's folder in whatever opens
    /// folders; null where there is nothing to start. <paramref name="folder"/> is the open one, which what is started is never
    /// looked for in (<see cref="ProgramPaths.Find"/>); <paramref name="searchPath"/> stands for the PATH.</summary>
    public static ProcessStartInfo? Showing(string path, string? folder = null, string? searchPath = null)
    {
        if (OperatingSystem.IsWindows())
        {
            // Explorer reads its own command line: the quotes go round the path alone, which cannot hold one.
            return ProgramPaths.Find("explorer", folder, searchPath) is { } explorer ? new(explorer) { Arguments = $"/select,\"{path}\"" } : null;
        }
        if (ProgramPaths.Find("xdg-open", folder, searchPath) is not { } open || Path.GetDirectoryName(path) is not { } holder)
        {
            return null;
        }
        ProcessStartInfo start = new(open);
        start.ArgumentList.Add(holder);
        return start;
    }
}
