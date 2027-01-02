using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Nibbles.Core.Files;
using Nibbles.Core.Programs;
using Nibbles.Core.SourceControl;
using Nibbles.Core.State;
using Nibbles.Core.Trust;

// What a test tells it to be: its first argument is the manner, the rest what that manner takes. No sleeps: it waits for
// what it is to wait for.
Stream output = Console.OpenStandardOutput();
Stream errors = Console.OpenStandardError();
string[] rest = args.Length > 1 ? args[1..] : [];

// Copied as "git", it stands for Git and takes no manner: its arguments are Git's.
if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "git")
{
    return StandForGit(args, errors);
}

switch (args.Length > 0 ? args[0] : string.Empty)
{
    // How it was started: its arguments, its PATH, and what else a child is given.
    case "started":
        Write(output, JsonSerializer.Serialize(new Dictionary<string, string?>
        {
            ["arguments"] = JsonSerializer.Serialize(rest),
            ["path"] = Environment.GetEnvironmentVariable("PATH"),
            ["noCurrent"] = Environment.GetEnvironmentVariable("NoDefaultCurrentDirectoryInExePath"),
        }));
        return 0;
    // Its input back on both streams, as it reads.
    case "echo":
        {
            Stream input = Console.OpenStandardInput();
            byte[] read = new byte[4096];
            for (int count; (count = input.Read(read)) > 0;)
            {
                output.Write(read, 0, count);
                errors.Write(read, 0, count);
            }
            return 0;
        }
    // Ends with a code, reading nothing.
    case "exit":
        return int.Parse(rest[0], System.Globalization.CultureInfo.InvariantCulture);
    case "wait":
        Forever();
        return 0;
    // Writes its id into a file, and waits.
    case "pid":
        Report(rest[0], Environment.ProcessId);
        Forever();
        return 0;
    // Says a line, on the errors, each time the file is made.
    case "talk":
        for (int said = 1; ; said++)
        {
            SpinWait.SpinUntil(() => File.Exists(rest[0]) && Took(rest[0]));
            Write(errors, $"line {said}\r");
        }
    // Goes on saying lines on its errors, some each second, whoever reads them.
    case "chatter":
        {
            using PeriodicTimer pace = new(TimeSpan.FromMilliseconds(50));
            while (await pace.WaitForNextTickAsync())
            {
                Write(errors, "still here\n");
            }
            return 0;
        }
    // Starts a child of its own, which holds its streams, writes both ids into a file, and stays, or leaves with a word said.
    // What is said may be named, and the child's manner after it.
    case "spawn":
        {
            using Process child = Process.Start(Self(rest.Length > 3 ? rest[3] : "wait"))!;
            Report(rest[0], Environment.ProcessId, child.Id);
            if (rest[1] == "stay")
            {
                Forever();
            }
            Write(output, rest.Length > 2 ? rest[2] : "left");
            return 0;
        }
    // Stands for another Nibbles at an install: fills a fresh folder for the one named, writes its id into a file, and waits.
    case "fill":
        {
            using FreshFolder fresh = FreshFolder.For(rest[0]);
            File.WriteAllText(Path.Combine(fresh.Path, "file"), "half");
            Report(rest[1], Environment.ProcessId);
            Forever();
            return 0;
        }
    // Stands for Nibbles at work with the Git in a folder, which clones or fetches; then writes its id into a file, and waits.
    case "work":
        {
            GitLimits limits = new() { SearchPath = rest[0] };
            // Trusted as a person does it, in a list of this run's own.
            TrustedFolders trust = new(new KeptFile(rest[3] + ".trust"), () => rest[3] + ".home");
            try
            {
                if (rest[1] == "clone")
                {
                    await GitClone.CloneAsync("https://example.invalid/a.git", rest[2], new Progress<string>(), CancellationToken.None, trust, openFolder: null, limits);
                }
                else
                {
                    trust.Answer(trust.Look(rest[2]).Place!, TrustAnswer.Trust);
                    await (await Git.OpenAsync(trust.Look(rest[2]).Grant!, limits))!.FetchAsync();
                }
            }
            catch (GitException)
            {
                // Told to fail: it ended by itself all the same.
            }
            Report(rest[3], Environment.ProcessId);
            Forever();
            return 0;
        }
    // Stands for Nibbles: a child that stays, with its own child, and a program started apart. "exit" ends by itself once
    // told to, on its input; "stay" waits to be killed.
    case "host":
        {
            ProcessStartInfo child = Self("spawn", rest[0] + ".child", "stay");
            using RunningChild running = ChildProcesses.Start(child, openFolder: null);
            ChildProcesses.StartApart(Self("pid", rest[0] + ".apart"), openFolder: null);
            if (rest[1] == "exit")
            {
                Console.ReadLine();
                // Neither disposed nor ended: the host's own end is what is tested.
                Environment.Exit(0);
            }
            Forever();
            return 0;
        }
    default:
        Write(errors, "unknown manner\n");
        return 2;
}

static ProcessStartInfo Self(params string[] arguments) => new(Environment.ProcessPath!, arguments);

static void Write(Stream stream, string text)
{
    stream.Write(Encoding.UTF8.GetBytes(text));
    stream.Flush();
}

// Whole or not at all, so a test that sees the file reads all of it.
static void Report(string file, params int[] ids)
{
    File.WriteAllText(file + ".part", string.Join(' ', ids));
    File.Move(file + ".part", file, overwrite: true);
}

// Several calls run at once and share these files, and the test writes one: a file held by another is tried again.
static T Held<T>(Func<T> work)
{
    long begun = Stopwatch.GetTimestamp();
    while (true)
    {
        try
        {
            return work();
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException && Stopwatch.GetElapsedTime(begun) < TimeSpan.FromSeconds(20))
        {
            Thread.Yield();
        }
    }
}

// The test that made the file may hold it for a moment more.
static bool Took(string file)
{
    try
    {
        File.Delete(file);
        return true;
    }
    catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
    {
        return false;
    }
}

static void Forever() => Thread.CurrentThread.Join();

// Git, as told by "git.told" beside it: lines of "name=value", the commands named by their first word. Every call is
// added to "git.calls", the PATH it was given is put in "git.path", and in "git.from" the folder it ran in, then its
// GIT_ variables. The real Git (real=) does all that it is not told otherwise. A command it is to stop at makes
// the files of lock=, then "git.at.<command>", and:
//   gate=<command>  waits for the file "git.go", then does the command.
//   hang=<command>  waits for ever, saying a line on its errors each time the file "git.say" is made. A clone has then
//                   made its folder.
//   open=<program>  has a command that is to fail start this FakeProgram first, as a sign-in opens a browser: it waits, its
//                   id in "git.opened".
//   fail=<command>  says why as Git would, progress first, and ends with 1; it makes no "git.at" file.
static int StandForGit(string[] arguments, Stream errors)
{
    string home = Path.GetDirectoryName(Environment.ProcessPath)!;
    ILookup<string, string> told = Held(() => File.ReadAllLines(Path.Combine(home, "git.told")))
        .Select(line => line.Split('=', 2))
        .ToLookup(parts => parts[0], parts => parts[1]);
    Held(() =>
    {
        File.AppendAllText(Path.Combine(home, "git.calls"), string.Join('\t', arguments) + "\n");
        return true;
    });
    Held(() =>
    {
        File.WriteAllText(Path.Combine(home, "git.path"), Environment.GetEnvironmentVariable("PATH"));
        return true;
    });
    Held(() =>
    {
        File.WriteAllLines(Path.Combine(home, "git.from"), Environment.GetEnvironmentVariables().Keys.Cast<string>()
            .Where(name => name.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase))
            .Select(name => name + "=" + Environment.GetEnvironmentVariable(name))
            .Prepend(Environment.CurrentDirectory));
        return true;
    });
    int at = 0;
    while (at < arguments.Length && arguments[at].StartsWith('-'))
    {
        at += arguments[at] == "-c" ? 2 : 1;
    }
    string command = at < arguments.Length ? arguments[at] : string.Empty;

    if (told["fail"].Contains(command))
    {
        foreach (string program in told["open"])
        {
            string opened = Path.Combine(home, "git.opened");
            using Process browser = Process.Start(new ProcessStartInfo(program, ["pid", opened]))!;
            SpinWait.SpinUntil(() => File.Exists(opened));
        }
        Write(errors, $"remote: counting 1%\rremote: counting 100%\nfatal: told to fail {command}\n");
        return 1;
    }
    bool hang = told["hang"].Contains(command);
    if (hang || told["gate"].Contains(command))
    {
        foreach (string held in told["lock"])
        {
            File.WriteAllText(held, string.Empty);
        }
        if (hang && command == "clone")
        {
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(arguments[^1]).FullName, "half"), string.Empty);
        }
        Report(Path.Combine(home, "git.at." + command), Environment.ProcessId);
        if (hang)
        {
            string say = Path.Combine(home, "git.say");
            for (int said = 1; ; said++)
            {
                SpinWait.SpinUntil(() => File.Exists(say) && Took(say));
                Write(errors, $"line {said}\r");
            }
        }
        SpinWait.SpinUntil(() => File.Exists(Path.Combine(home, "git.go")));
    }
    // Its streams are this one's own, handed on.
    using Process real = Process.Start(new ProcessStartInfo(told["real"].Single(), arguments))!;
    real.WaitForExit();
    return real.ExitCode;
}
