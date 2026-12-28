using System.Diagnostics;
using System.Runtime.CompilerServices;

/// <summary>Copied under the name "node", the program is a Node.js of the test's own, and with "…npm-cli.js" its npm too.
/// What it is to do is in files beside it, so it takes no network and installs nothing real. It is settled before the
/// program's own manners are read; anything else goes on to them.</summary>
internal static class AsNode
{
    [ModuleInitializer]
    internal static void Run()
    {
        if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) != "node")
        {
            return;
        }
        string here = Path.GetDirectoryName(Environment.ProcessPath)!;
        string[] arguments = Environment.GetCommandLineArgs()[1..];
        if (arguments is ["wait"])
        {
            return;
        }
        // Each start: the folder it ran in, then its arguments, one a line, and an empty line.
        File.AppendAllLines(Path.Combine(here, "node.log"), [Environment.CurrentDirectory, .. arguments, string.Empty]);
        if (arguments is ["--version"])
        {
            Console.Out.WriteLine(File.ReadAllText(Path.Combine(here, "version.txt")));
        }
        else if (arguments.Length > 0 && arguments[0].EndsWith("npm-cli.js", StringComparison.Ordinal))
        {
            Environment.Exit(Npm(here));
        }
        Environment.Exit(0);
    }

    /// <summary>npm.does holds, a line each: "install package command", "fail words" or "wait file".</summary>
    private static int Npm(string here)
    {
        string[] does = File.ReadAllLines(Path.Combine(here, "npm.does"));
        // What it was given, as it was given it.
        foreach (string file in new[] { "package.json", "package-lock.json" })
        {
            File.Copy(file, Path.Combine(here, "given-" + file), true);
        }
        switch (does[0])
        {
            case "install":
                string package = Path.Combine("node_modules", does[1]);
                Directory.CreateDirectory(package);
                File.WriteAllText(Path.Combine(package, "package.json"), "{\"bin\":{\"" + does[2] + "\":\"cli.js\"}}");
                File.WriteAllText(Path.Combine(package, "cli.js"), "new");
                return 0;
            case "fail":
                Console.Error.WriteLine(does[1]);
                return 1;
            default:
                using (Process child = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, ["wait"]))!)
                {
                    File.WriteAllText(does[1] + ".part", $"{Environment.ProcessId} {child.Id}");
                    File.Move(does[1] + ".part", does[1]);
                    Thread.CurrentThread.Join();
                }
                return 0;
        }
    }
}
