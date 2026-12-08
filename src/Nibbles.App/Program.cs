using Avalonia;
using Nibbles.App.Updates;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;
using Velopack;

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
        // Velopack's own runs (after an install, an update, before an uninstall) are answered first and end here. An update
        // is never applied as a start goes by, which would end a window already open.
        if (VelopackUpdater.Installed)
        {
            VelopackApp.Build().SetArgs(args).SetAutoApplyOnStartup(false).Run();
        }
        LeaveOwnFolder(args);
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>Started from its own shortcut, Nibbles stands in the folder it is installed in: it would open that folder as
    /// the first project, and hold it against the next update.</summary>
    private static void LeaveOwnFolder(string[] args)
    {
        if (args.Length == 0 && Paths.Same(Path.TrimEndingDirectorySeparator(Environment.CurrentDirectory), Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))
            && Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) is { Length: > 0 } documents && Directory.Exists(documents))
        {
            Environment.CurrentDirectory = documents;
        }
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont();
}
