using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Nibbles.Core.Files;

/// <summary>What a save must know of the links to a file: the file a symbolic link ends at, and how many names (hard links)
/// the file has, so that <see cref="AtomicFile"/> writes the file every name sees rather than a new one under one name.</summary>
public static partial class FileLinks
{
    /// <summary>The file at the end of a path's symbolic links; the path itself where it is no link. A link that names
    /// nothing yet ends at the file it names. An <see cref="IOException"/> where its links go round.</summary>
    public static string End(string path)
    {
        string at = Path.GetFullPath(path);
        // Followed a step at a time: the system's own resolving refuses a path that is not there, and a link to a file not
        // yet made.
        for (int step = 0; step < MostSteps; step++)
        {
            if (new FileInfo(at).LinkTarget is not { } next)
            {
                return at;
            }
            at = Path.GetFullPath(next, Path.GetDirectoryName(at)!);
        }
        throw new IOException($"The links from {path} go round.");
    }

    /// <summary>Linux's own limit on the links one path may pass through.</summary>
    private const int MostSteps = 40;

    /// <summary>How many names the file has: more than one where another hard link names it. One where it cannot be told
    /// (no such file, a file held by another program on Windows, a C library with no <c>statx</c>, macOS), so the save goes on
    /// as a plain replace.</summary>
    public static uint Count(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return WindowsCount(path);
        }
        return OperatingSystem.IsLinux() ? LinuxCount(path) : 1;
    }

    [SupportedOSPlatform("windows")]
    private static unsafe uint WindowsCount(string path)
    {
        try
        {
            using SafeFileHandle file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            // BY_HANDLE_FILE_INFORMATION: attributes, three times, the volume, the size's two halves, then nNumberOfLinks.
            byte* information = stackalloc byte[52];
            return GetFileInformationByHandle(file, information) ? Math.Max(1, *(uint*)(information + 40)) : 1;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            return 1;
        }
    }

    private static unsafe uint LinuxCount(string path)
    {
        // statx's layout is the same on every Linux architecture: its mask first, the number of links at 16.
        byte* status = stackalloc byte[256];
        try
        {
            return StatX(AtWorkingFolder, path, 0, WantedLinks, status) == 0 && (*(uint*)status & WantedLinks) != 0
                ? Math.Max(1, *(uint*)(status + 16))
                : 1;
        }
        catch (Exception unfound) when (unfound is EntryPointNotFoundException or DllNotFoundException)
        {
            // A C library with no statx, or none by that name (musl): the save goes on as a plain replace.
            return 1;
        }
    }

    private const int AtWorkingFolder = -100;
    private const uint WantedLinks = 0x4;

    [LibraryImport("libc", EntryPoint = "statx", StringMarshalling = StringMarshalling.Utf8)]
    private static unsafe partial int StatX(int folder, string path, int flags, uint mask, byte* status);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetFileInformationByHandle(SafeFileHandle file, byte* information);
}
