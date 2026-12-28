using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Nibbles.Core.Programs;

// What a test tells it to be: its first argument is the manner, the rest what that manner takes. No sleeps: it waits for
// what it is to wait for.
Stream output = Console.OpenStandardOutput();
Stream errors = Console.OpenStandardError();
string[] rest = args.Length > 1 ? args[1..] : [];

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
            SpinWait.SpinUntil(() => File.Exists(rest[0]));
            File.Delete(rest[0]);
            Write(errors, $"line {said}\r");
        }
    // Starts a child of its own, which holds its streams, writes both ids into a file, and stays or leaves.
    case "spawn":
        {
            using Process child = Process.Start(Self("wait"))!;
            Report(rest[0], Environment.ProcessId, child.Id);
            if (rest[1] == "stay")
            {
                Forever();
            }
            Write(output, "left");
            return 0;
        }
    // Stands for Nibbles: a child that stays, with its own child, and a program started apart. "exit" ends by itself once
    // told to, on its input; "stay" waits to be killed.
    case "host":
        {
            ProcessStartInfo child = Self("spawn", rest[0] + ".child", "stay");
            using RunningChild running = ChildProcesses.Start(child);
            ChildProcesses.StartApart(Self("pid", rest[0] + ".apart"));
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
    File.Move(file + ".part", file);
}

static void Forever() => Thread.CurrentThread.Join();
