using Avalonia;
using Nibbles.Core.Remote;

namespace Nibbles.App;

internal static class Program
{
    // Windows' clipboard, drag and drop and input methods work only from a single-threaded apartment.
    [STAThread]
    public static int Main(string[] args)
    {
        // Run by ssh to answer a question of a connection's: no window, only the answer from the one that is open.
        if (Environment.GetEnvironmentVariable(AskPass.PipeVariable) is { Length: > 0 } pipe
            && Environment.GetEnvironmentVariable(AskPass.TokenVariable) is { Length: > 0 } token)
        {
            using StreamWriter output = new(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false));
            return AskPass.Ask(pipe, token, string.Join(' ', args), output);
        }
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont();
}
