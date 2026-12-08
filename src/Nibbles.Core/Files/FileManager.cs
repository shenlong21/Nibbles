using System.Diagnostics;
using Nibbles.Core.Scripts;

namespace Nibbles.Core.Files;

/// <summary>The computer's own file manager, asked to show a file.</summary>
public static class FileManager
{
    /// <summary>The command that shows a file there, as menus name it.</summary>
    public static string Words => OperatingSystem.IsWindows() ? "Show in File Explorer" : "Show in File Manager";

    /// <summary>What to start to show a file: Explorer with the file chosen, or elsewhere the file's folder in whatever opens
    /// folders; null where there is nothing to start.</summary>
    public static ProcessStartInfo? Showing(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            // Explorer reads its own command line: the quotes go round the path alone, which cannot hold one.
            return Shells.Program("explorer") is { } explorer ? new(explorer) { Arguments = $"/select,\"{path}\"" } : null;
        }
        if (Shells.Program("xdg-open") is not { } open || Path.GetDirectoryName(path) is not { } folder)
        {
            return null;
        }
        ProcessStartInfo start = new(open);
        start.ArgumentList.Add(folder);
        return start;
    }
}
