using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Nibbles.Core.Remote;

/// <summary>
/// Puts a secret on Windows' clipboard marked to be kept out of the clipboard's history and its cloud, and takes it
/// back off later if it is still there.
/// </summary>
public static partial class PrivateClipboard
{
    private const uint UnicodeText = 13;
    private const uint Movable = 0x0002;

    /// <summary>Returns the clipboard's sequence number, by which <see cref="ClearIf"/> knows it is unchanged.</summary>
    public static uint Set(string secret)
    {
        Open();
        try
        {
            Check(EmptyClipboard());
            Put(UnicodeText, System.Text.Encoding.Unicode.GetBytes(secret + '\0'));
            // Formats Windows' clipboard history and cloud clipboard honour.
            Put(RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing"), new byte[4]);
            Put(RegisterClipboardFormat("CanIncludeInClipboardHistory"), new byte[4]);
            Put(RegisterClipboardFormat("CanUploadToCloudClipboard"), new byte[4]);
        }
        finally
        {
            CloseClipboard();
        }
        return GetClipboardSequenceNumber();
    }

    /// <summary>Empties the clipboard if nothing has been copied since.</summary>
    public static void ClearIf(uint sequence)
    {
        if (GetClipboardSequenceNumber() != sequence)
        {
            return;
        }
        Open();
        try
        {
            EmptyClipboard();
        }
        finally
        {
            CloseClipboard();
        }
    }

    private static void Open()
    {
        // Another program may hold it for a moment.
        for (int attempt = 0; ; attempt++)
        {
            if (OpenClipboard(0))
            {
                return;
            }
            if (attempt == 20)
            {
                throw new Win32Exception();
            }
            Thread.Sleep(10);
        }
    }

    private static void Put(uint format, byte[] data)
    {
        nint memory = GlobalAlloc(Movable, (nuint)data.Length);
        Check(memory != 0);
        nint target = GlobalLock(memory);
        Check(target != 0);
        Marshal.Copy(data, 0, target, data.Length);
        GlobalUnlock(memory);
        // The clipboard owns the memory once it takes it.
        if (SetClipboardData(format, memory) == 0)
        {
            Win32Exception failed = new();
            GlobalFree(memory);
            throw failed;
        }
    }

    private static void Check(bool done)
    {
        if (!done)
        {
            throw new Win32Exception();
        }
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenClipboard(nint owner);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EmptyClipboard();

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseClipboard();

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial nint SetClipboardData(uint format, nint memory);

    [LibraryImport("user32.dll", EntryPoint = "RegisterClipboardFormatW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterClipboardFormat(string name);

    [LibraryImport("user32.dll")]
    private static partial uint GetClipboardSequenceNumber();

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint GlobalAlloc(uint flags, nuint bytes);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint GlobalLock(nint memory);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GlobalUnlock(nint memory);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint GlobalFree(nint memory);
}
