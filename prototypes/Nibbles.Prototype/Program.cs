using Avalonia;

namespace Nibbles.Prototype;

internal static class Program
{
    // Windows' clipboard, drag and drop and input methods work only from a single-threaded apartment.
    [STAThread]
    public static void Main(string[] args) =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .StartWithClassicDesktopLifetime(args);
}
