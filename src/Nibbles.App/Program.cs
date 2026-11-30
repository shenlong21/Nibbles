using Avalonia;

namespace Nibbles.App;

internal static class Program
{
    // Windows' clipboard, drag and drop and input methods work only from a single-threaded apartment.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont();
}
