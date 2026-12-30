using Avalonia.VisualTree;
using Nibbles.App.Terminals;
using Nibbles.Editor;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Nibbles.Terminal;
using Nibbles.Tests.Window;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Skips a test, saying why, where the shell it runs is not installed.</summary>
public sealed class ShellFactAttribute : FactAttribute
{
    public ShellFactAttribute(ShellType shell)
    {
        if (Shells.Find(shell, folder: null) is null)
        {
            Skip = $"{Shells.Name(shell)} was not found on this computer.";
        }
    }
}

/// <summary>A local script run as the window runs it: in real shells in a real terminal, and what the window passes to it.</summary>
public sealed class LocalRunTests
{
    /// <summary>What Ctrl+C sends.</summary>
    private const string Interrupt = "\u0003";

    [ShellFact(ShellType.GitBash)]
    public Task Ctrl_C_in_a_local_bash_run_leaves_the_shell() => Headless.Run(async () =>
    {
        using Folder folder = new();
        // A quote and no space: Git Bash reads such a path on its command line as something else.
        string script = folder.Write("it's.sh", "echo \"got:$1\"\nsleep 60\necho not-stopped\n");
        await using TerminalSession session = await Started(folder, Shells.Run(ShellType.GitBash, script, "\"a b\"", folder: null)!);
        await Shows(session, "got:a b");

        // On a busy machine a press that lands before sleep has started can be lost: it is pressed again, as a person would.
        DateTime pressed = DateTime.MinValue;
        await Headless.Until(() =>
        {
            bool finished = session.Screen.ScreenText().Contains(Shells.FinishedLine, StringComparison.Ordinal);
            if (!finished && DateTime.UtcNow - pressed > TimeSpan.FromSeconds(4))
            {
                session.Write(Interrupt);
                pressed = DateTime.UtcNow;
            }
            return finished;
        }, "the script to be stopped");

        await Shows(session, Shells.FinishedLine + "130]");
        // The shell left open takes the next line.
        session.TypeLine("echo alive-$((40+2))");
        await Shows(session, "alive-42");
        Assert.DoesNotContain("not-stopped", session.Screen.ScreenText(), StringComparison.Ordinal);
    });

    /// <summary>Windows hands a program one command line, which the terminal quotes: each word still arrives whole.</summary>
    [ShellFact(ShellType.PowerShell)]
    public Task A_PowerShell_run_in_a_terminal_gets_each_word() => Headless.Run(async () =>
    {
        using Folder folder = new();
        string script = folder.Write("words.ps1", "-join ($args | ForEach-Object { \"[$_]\" }) | Set-Content words.txt\n'written'\n");
        await using TerminalSession session = await Started(folder, Shells.Run(ShellType.PowerShell, script, "\"\" 'a\"b' 'c d\\' e", folder: null)!);

        await Shows(session, "written");

        Assert.Equal("[][a\"b][c d\\][e]", File.ReadAllText(Path.Combine(folder.Path, "words.txt")).TrimEnd());
    });

    [ShellFact(ShellType.GitBash)]
    public Task The_window_passes_arguments_to_the_whole_file_alone() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo a\n");
        List<(LaunchCommand Command, Dictionary<string, string> Variables)> launched = [];
        rig.Window.TerminalWork.Launching = (_, command, variables) => launched.Add((command, variables));
        EditorTab tab = (EditorTab)rig.Window.FrontTab!;

        rig.Window.TerminalWork.Run(tab, null, "-x 1");
        rig.Window.TerminalWork.Run(tab, "echo b", "-x 1");

        Assert.Equal("-x 1", launched[0].Variables[Shells.ArgumentsVariable]);
        Assert.Equal(string.Empty, launched[1].Variables[Shells.ArgumentsVariable]);
    });

    [Fact]
    public Task Arguments_a_shell_refuses_are_said_and_nothing_runs() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "'a'\n");
        int launched = 0;
        rig.Window.TerminalWork.Launching = (_, _, _) => launched++;

        rig.Window.TerminalWork.Run((EditorTab)rig.Window.FrontTab!, null, "\"a");

        Assert.Equal(0, launched);
        Assert.Equal(RemoteRun.QuoteWhy, rig.Window.GetVisualDescendants().OfType<StatusBar>().First().Said);
    });

    [Fact]
    public Task A_script_runs_in_the_shell_of_its_kind_whatever_the_default_is() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "'a'\n");
        File.WriteAllText(rig.PathOf("b.sh"), "echo b\n");
        List<string> launched = [];
        rig.Window.TerminalWork.Launching = (_, command, _) => launched.Add(Path.GetFileNameWithoutExtension(command.Program));
        // Each shell is said to be there: which are installed is not what is asked.
        rig.Window.TerminalWork.Running = (type, script, _, _) => new LaunchCommand(type.ToString(), [script]);
        string kept = rig.Window.Held.TerminalShell;
        rig.Window.Held.TerminalShell = TerminalShells.CommandPrompt;
        try
        {
            rig.Window.TerminalWork.Run((EditorTab)rig.Window.FrontTab!, null);
            rig.Window.OpenFile(rig.PathOf("b.sh"));
            await Headless.Until(() => rig.Window.FrontTab is EditorTab { Path: var path } && path.EndsWith("b.sh", StringComparison.Ordinal), "the second script in front");
            rig.Window.TerminalWork.Run((EditorTab)rig.Window.FrontTab!, null);
        }
        finally
        {
            rig.Window.Held.TerminalShell = kept;
        }

        Assert.Equal([nameof(ShellType.PowerShell), nameof(ShellType.GitBash)], launched);
    });

    [Theory]
    [InlineData("a.ps1", ShellType.PowerShell)]
    [InlineData("a.sh", ShellType.GitBash)]
    public Task A_run_whose_shell_is_missing_names_the_shell_and_the_script(string file, ShellType shell) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open(file, "echo a\n");
        rig.Window.TerminalWork.Running = (_, _, _, _) => null;

        rig.Window.TerminalWork.Run((EditorTab)rig.Window.FrontTab!, null);

        string said = $"{Shells.Name(shell)} was not found on this computer, so {file} was not run.";
        TerminalPanel panel = rig.Window.GetVisualDescendants().OfType<TerminalPanel>().Single();
        await Headless.Until(() => panel.Current!.Session.Screen.ScreenText().Contains(said, StringComparison.Ordinal), said);
    });

    /// <summary>A terminal started with a command as the panel starts it.</summary>
    private static async Task<TerminalSession> Started(Folder folder, LaunchCommand command)
    {
        TerminalSession session = new(200, 50);
        Dictionary<string, string> variables = new(command.Variables ?? new Dictionary<string, string>()) { ["CHERE_INVOKING"] = "1" };
        IReadOnlyList<string> arguments = ShellMarks.Give(command.Program, command.Arguments, variables);
        await session.StartAsync(folder.Path, command.Program, arguments, variables);
        return session;
    }

    private static async Task Shows(TerminalSession session, string text)
    {
        DateTime end = DateTime.UtcNow.AddSeconds(30);
        while (!session.Screen.ScreenText().Contains(text, StringComparison.Ordinal))
        {
            Assert.True(DateTime.UtcNow < end, $"'{text}' never came. The terminal shows:\n{session.Screen.ScreenText()}");
            await Headless.Pass(TimeSpan.FromMilliseconds(20));
        }
    }

    private sealed class Folder : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("nibbles-run-test-").FullName;

        public string Write(string name, string content)
        {
            string at = System.IO.Path.Combine(Path, name);
            File.WriteAllText(at, content);
            return at;
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, true);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
            {
                // A shell just ended may still hold it on Windows; the temporary folder is cleared later.
            }
        }
    }
}
