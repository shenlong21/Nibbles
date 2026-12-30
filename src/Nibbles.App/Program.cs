using Avalonia;
using Nibbles.App.Updates;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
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
        // One Nibbles for a person: a later start hands over and ends here, before anything is read or written. A path given
        // stands against the current folder, which was left only where none was given. Waited for on this thread, which stays
        // the apartment's: no synchronization context is here yet for the wait to block.
        StartOutcome start = OneRun.StartAsync(DataFolder.Root, args is [var first, ..] ? first : null).GetAwaiter().GetResult();
        if (start.Kind == StartKind.HandedOver)
        {
            return 0;
        }
        // Held until Main ends, past the last window and the update handed over, so that a new start never reads files still
        // being written. An update that restarts waits for this process to end before it starts the new one.
        using OneRun? run = start.Run;
        return Build(start).StartWithClassicDesktopLifetime(args);
    }

    /// <summary>Started from its own shortcut, Nibbles stands in the folder it is installed in, and would hold it against the
    /// next update. Started as administrator it stands in Windows' system folder, which no program would then be found in:
    /// the current folder is never looked in (<see cref="Core.Programs.ProgramPaths"/>). Which folder a start opens does not
    /// depend on it (<see cref="StartFolder"/>).</summary>
    private static void LeaveOwnFolder(string[] args)
    {
        string current = Path.TrimEndingDirectorySeparator(Environment.CurrentDirectory);
        if (args.Length == 0
            && (Paths.Same(current, Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory)) || Paths.Same(current, Environment.SystemDirectory))
            && Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) is { Length: > 0 } documents && Directory.Exists(documents))
        {
            Environment.CurrentDirectory = documents;
        }
    }

    public static AppBuilder BuildAvaloniaApp() => Build(null);

    private static AppBuilder Build(StartOutcome? start) =>
        AppBuilder.Configure(() => new App { Start = start }).UsePlatformDetect().WithInterFont();
}
