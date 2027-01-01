using System.Diagnostics;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nibbles.App.Shell;
using Nibbles.App.Terminals;
using Nibbles.Core.Scripts;
using Nibbles.Editor;
using Nibbles.Terminal;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Skips a test, saying why, where its shell is not offered. zsh and fish on CI's Linux are installed by the
/// workflow, so there a missing one fails the test instead.</summary>
internal sealed class TerminalShellFactAttribute : FactAttribute
{
    public TerminalShellFactAttribute(string id)
    {
        bool installed = TerminalShells.Find(id, folder: null) is not null;
        bool required = id is TerminalShells.Zsh or TerminalShells.Fish && OperatingSystem.IsLinux()
            && Environment.GetEnvironmentVariable("CI") is { Length: > 0 };
        if (!installed && !required)
        {
            Skip = $"{TerminalShells.Name(id)} is not offered on this computer.";
        }
    }
}

/// <summary>Skips a test where there is no <c>/bin/sh</c>.</summary>
internal sealed class ShFactAttribute : FactAttribute
{
    public ShFactAttribute()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip = "Windows has no /bin/sh.";
        }
    }
}

/// <summary>The terminals open the system's own shell, or the one picked, in the folder asked for; and the list, the menu
/// and the palette offer the same ones.</summary>
public sealed class ShellTerminalTests
{
    private static readonly string[] Tried =
        [TerminalShells.PowerShell, TerminalShells.GitBash, TerminalShells.CommandPrompt, TerminalShells.Zsh, TerminalShells.Fish, TerminalShells.Sh];

    [Fact]
    public void Every_shell_that_can_be_offered_here_has_a_real_terminal_test() => Assert.Empty(TerminalShells.Known.Except(Tried));

    /// <summary>A missing zsh or fish fails on GitHub's Linux, which would stop a release that CI let through.</summary>
    [Fact]
    public void Every_workflow_that_runs_the_tests_installs_their_shells_first()
    {
        string[] testing = [.. Directory.GetFiles(Path.Combine(Scripts.Root, ".github", "workflows"), "*.yml")
            .Where(file => File.ReadAllText(file).Contains("dotnet test", StringComparison.Ordinal))];
        Assert.True(testing.Length >= 2, "CI and the release both run the tests");
        Assert.All(testing, file =>
        {
            string text = File.ReadAllText(file);
            string? install = text.Split('\n').FirstOrDefault(line => line.Contains("apt-get install", StringComparison.Ordinal));
            Assert.True(install is not null && install.Contains(" zsh", StringComparison.Ordinal) && install.Contains(" fish", StringComparison.Ordinal)
                && text.IndexOf(install, StringComparison.Ordinal) < text.IndexOf("dotnet test", StringComparison.Ordinal),
                $"{Path.GetFileName(file)} runs the tests without installing zsh and fish first");
        });
    }

    [TerminalShellFact(TerminalShells.PowerShell)]
    public Task A_PowerShell_terminal_stands_in_the_folder_asked_for() => StandsInTheFolder(TerminalShells.PowerShell);

    [TerminalShellFact(TerminalShells.GitBash)]
    public Task A_bash_terminal_stands_in_the_folder_asked_for() => StandsInTheFolder(TerminalShells.GitBash);

    [TerminalShellFact(TerminalShells.CommandPrompt)]
    public Task A_Command_Prompt_terminal_stands_in_the_folder_asked_for() => StandsInTheFolder(TerminalShells.CommandPrompt);

    [TerminalShellFact(TerminalShells.Zsh)]
    public Task A_zsh_terminal_stands_in_the_folder_asked_for() => StandsInTheFolder(TerminalShells.Zsh);

    [TerminalShellFact(TerminalShells.Fish)]
    public Task A_fish_terminal_stands_in_the_folder_asked_for() => StandsInTheFolder(TerminalShells.Fish);

    [TerminalShellFact(TerminalShells.Sh)]
    public Task An_sh_terminal_stands_in_the_folder_asked_for() => StandsInTheFolder(TerminalShells.Sh);

    [ShFact]
    public Task A_login_sh_stands_in_the_folder_it_is_given() => Headless.Run(async () =>
    {
        using Scratch scratch = new();
        await using TerminalSession session = new(200, 50);
        await session.StartAsync(scratch.Path, "/bin/sh", ["-l"], new Dictionary<string, string> { ["HOME"] = scratch.Path });
        await Ready(session, TerminalShells.Sh, scratch.Path);

        await Writes(session, Path.Combine(scratch.Path, "stood.txt"));
    });

    [Fact]
    public Task A_new_terminal_opens_the_systems_own_shell_named_as_it_is() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Kept kept = new(rig, TerminalShells.SystemId);
        using Scratch home = new();
        Scratched(rig, home);
        TerminalShell system = TerminalShells.System(folder: null);

        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);

        TerminalPanel panel = Panel(rig);
        await Headless.Until(() => panel.Current is { Session: { IsRunning: true, ProcessId: not null } }, "the system's shell to start");
        Assert.Equal(system.Name, panel.Current!.Title);
        if (OperatingSystem.IsWindows())
        {
            // PowerShell 7, else Windows PowerShell.
            using Process running = Process.GetProcessById(panel.Current.Session.ProcessId!.Value);
            Assert.Equal(Path.GetFileNameWithoutExtension(system.Program), running.ProcessName, ignoreCase: true);
            Assert.Equal(Shells.Find(ShellType.PowerShell, folder: null), system.Program);
        }
        await End(panel);
    });

    [Fact]
    public Task A_kept_shell_that_is_gone_opens_the_systems_and_a_picked_one_says_so() => Headless.Run(async () =>
    {
        // One that no system of this kind has.
        string absent = OperatingSystem.IsWindows() ? TerminalShells.Zsh : TerminalShells.CommandPrompt;
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Kept kept = new(rig, absent);
        rig.Window.TerminalWork.Launching = (_, _, _) => { };

        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);

        TerminalPanel panel = Panel(rig);
        Assert.Equal(TerminalShells.System(folder: null).Name, panel.Current!.Title);
        Assert.Equal(absent, rig.Window.Held.TerminalShell);

        rig.Window.TerminalWork.New(absent);

        string said = $"{TerminalShells.Name(absent)} was not found on this computer.";
        await Headless.Until(() => panel.Current!.Session.Screen.ScreenText().Contains(said, StringComparison.Ordinal), said);
        Assert.Equal(TerminalShells.Name(absent), panel.Current!.Title);
    });

    [Fact]
    public Task The_list_the_menu_and_the_palette_offer_the_shells_found() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Kept kept = new(rig, TerminalShells.SystemId);
        rig.Window.TerminalWork.Launching = (_, _, _) => { };
        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
        string[] ids = [.. TerminalShells.Known.Take(2)];
        string missing = TerminalShells.Known[2];
        TerminalShell[] found = [.. ids.Select(id => new TerminalShell(id, TerminalShells.Name(id), id, []))];

        using (InstalledShells.Holding(new ShellsFound(found, found[0].Name)))
        {
            string[] names = [.. found.Select(shell => shell.Name)];
            string[] commands = [.. names.Select(name => $"New {name} Terminal")];

            MenuFlyout list = await Listed(rig);
            Assert.Equal(names, list.Items.OfType<MenuItem>().Select(NameOf));
            list.Hide();

            Assert.Equal(commands, Shown(rig.Window.BuildMenu().Items).Where(IsNewShell));

            await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
            await rig.Type("Terminal");
            ListBox palette = rig.Window.GetVisualDescendants().OfType<ListBox>().First(box => box.Items.OfType<Choice>().Any());
            Assert.Equal(commands.Order(), palette.Items.OfType<Choice>().Select(choice => choice.Name).Where(IsNewShell).Order());
            await rig.Press(PhysicalKey.Escape);

            // A command whose shell is not there does nothing, whatever still asks for it.
            int open = Panel(rig).Handles.Count();
            rig.Window.Commands.Single(command => command.Name == $"New {TerminalShells.Name(missing)} Terminal").Run();
            Assert.Equal(open, Panel(rig).Handles.Count());
        }
    });

    [Fact]
    public Task The_list_opened_before_the_shells_are_found_says_so_and_fills_when_they_are() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        rig.Window.TerminalWork.Launching = (_, _, _) => { };
        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
        TerminalShell found = new(TerminalShells.Known[0], TerminalShells.Name(TerminalShells.Known[0]), "a", []);

        using (InstalledShells.Holding(null))
        {
            int listening = InstalledShells.Listeners;
            MenuFlyout waiting = await Listed(rig);
            MenuItem looking = Assert.Single(waiting.Items.OfType<MenuItem>());
            Assert.Equal((TerminalsWords.LookingForShells, false), (NameOf(looking), looking.IsEnabled));

            using (InstalledShells.Holding(new ShellsFound([found], found.Name)))
            {
                MenuFlyout filled = Panel(rig).ShellList!;
                await Headless.Until(() => filled.IsOpen && filled.Items.OfType<MenuItem>().All(item => item.Bounds.Height > 0), "the found shells to be drawn");
                Assert.Equal([found.Name], filled.Items.OfType<MenuItem>().Select(NameOf));
                filled.Hide();
                Assert.Equal(listening, InstalledShells.Listeners);
            }
        }
    });

    [Fact]
    public Task The_terminals_list_and_the_menu_are_drawn() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        rig.Window.TerminalWork.Launching = (_, _, _) => { };
        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
        await Headless.Until(() => InstalledShells.Searched, "the shells to be searched for");

        MenuFlyout list = await Listed(rig);
        await Headless.Until(() => list.Items.OfType<MenuItem>().First() is { Bounds.Height: > 0 } first && first.IsEffectivelyVisible, "the list to be drawn");
        // It fades in, a frame at a time.
        for (int frame = 0; frame < 10; frame++)
        {
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
        }
        Assert.All(list.Items.OfType<MenuItem>(), item => Assert.True(item.Bounds is { Width: > 0, Height: > 0 }, $"{NameOf(item)} is not drawn"));
        rig.Shot("terminal-shell-list");
        list.Hide();

        MenuFlyout menu = rig.Window.BuildMenu();
        menu.ShowAt(rig.Window.GetVisualDescendants().OfType<Button>().First(button => button.Name == "MenuButton"));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        menu.Items.OfType<MenuItem>().Single(item => NameOf(item) == "Tools").IsSubMenuOpen = true;
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        rig.Shot("terminal-shell-menu");
        menu.Hide();
    });

    /// <summary>A terminal of a shell opened by name stands in the open folder, and one by Open Terminal Here in the file's.</summary>
    private static Task StandsInTheFolder(string id) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Kept kept = new(rig, id);
        using Scratch home = new();
        Scratched(rig, home);
        string under = Directory.CreateDirectory(rig.PathOf("under here")).FullName;
        File.WriteAllText(Path.Combine(under, "b.txt"), "b\n");

        rig.Window.TerminalWork.New(id);
        TerminalPanel panel = Panel(rig);
        TerminalHandle first = panel.Current!;
        Assert.Equal(TerminalShells.Name(id), first.Title);
        await Ready(first.Session, id, rig.PathOf(string.Empty));
        await Writes(first.Session, rig.PathOf("stood.txt"));

        rig.Window.OpenFile(Path.Combine(under, "b.txt"));
        await Headless.Until(() => rig.Window.FrontTab is EditorTab { Path: var path } && path.EndsWith("b.txt", StringComparison.Ordinal), "the file under the folder");
        rig.Window.Commands.Single(command => command.Name == "Open Terminal Here").Run();
        TerminalHandle second = panel.Current!;
        Assert.NotSame(first, second);
        await Ready(second.Session, id, under);
        await Writes(second.Session, Path.Combine(under, "stood.txt"));

        await End(panel);
    });

    /// <summary>Gives the shells a home of their own: zsh asks a new user its questions unless there is a .zshrc. Ubuntu's own
    /// start file asks another where others may write to zsh's folders, as on CI's computers; this is its switch for that.</summary>
    private static void Scratched(Rig rig, Scratch home)
    {
        File.WriteAllText(Path.Combine(home.Path, ".zshrc"), string.Empty);
        File.WriteAllText(Path.Combine(home.Path, ".zshenv"), "skip_global_compinit=1\n");
        // An empty value takes the variable away.
        rig.Window.TerminalWork.Variables = new Dictionary<string, string> { ["HOME"] = home.Path, ["ZDOTDIR"] = string.Empty, ["XDG_CONFIG_HOME"] = string.Empty };
    }

    /// <summary>Waits for the shell's first prompt to be drawn: what is typed ahead of PowerShell's is taken as a new line, not
    /// run. PowerShell's and the Command Prompt's end in the folder; the others as a prompt does.</summary>
    private static async Task Ready(TerminalSession session, string id, string folder)
    {
        string at = Path.TrimEndingDirectorySeparator(folder);
        bool Prompted()
        {
            // A prompt longer than the terminal is wide goes over its lines.
            string screen = session.Screen.ScreenText().Replace("\r", string.Empty).Replace("\n", string.Empty).TrimEnd();
            return id switch
            {
                // "PS /the/folder>" as it comes; a person's own profile may leave the "PS " out.
                TerminalShells.PowerShell or TerminalShells.CommandPrompt => screen.EndsWith($"{at}>", StringComparison.OrdinalIgnoreCase),
                _ => screen.Length > 0 && "$#%>".Contains(screen[^1]),
            };
        }
        DateTime end = DateTime.UtcNow.AddSeconds(30);
        while (!Prompted())
        {
            Assert.True(DateTime.UtcNow < end, $"The shell's prompt never came. The terminal shows:\n{session.Screen.ScreenText()}");
            await Headless.Pass(TimeSpan.FromMilliseconds(20));
        }
    }

    /// <summary>Types the line every shell reads the same, and waits for the file where the shell should stand.</summary>
    private static async Task Writes(TerminalSession session, string file)
    {
        session.TypeLine("echo here > stood.txt");
        DateTime end = DateTime.UtcNow.AddSeconds(30);
        while (!File.Exists(file))
        {
            Assert.True(DateTime.UtcNow < end, $"'{file}' was never written. The terminal shows:\n{session.Screen.ScreenText()}");
            await Headless.Pass(TimeSpan.FromMilliseconds(20));
        }
    }

    private static async Task End(TerminalPanel panel)
    {
        Task ended = Task.WhenAll(panel.Handles.Select(handle => handle.EndAsync()));
        await Headless.Until(() => ended.IsCompleted, "the shells to end");
    }

    private static TerminalPanel Panel(Rig rig) => rig.Window.GetVisualDescendants().OfType<TerminalPanel>().Single();

    /// <summary>The terminal's list of shells, opened by its button.</summary>
    private static async Task<MenuFlyout> Listed(Rig rig)
    {
        await rig.Click(Panel(rig).ShellsButton);
        return Panel(rig).ShellList!;
    }

    private static string NameOf(MenuItem item) => AutomationProperties.GetName(item) ?? string.Empty;

    private static bool IsNewShell(string name) => TerminalShells.Known.Any(id => name == $"New {TerminalShells.Name(id)} Terminal");

    /// <summary>The names of a menu's items that show, its submenus' too.</summary>
    private static IEnumerable<string> Shown(IEnumerable<object?> items) => items.OfType<MenuItem>().Where(item => item.IsVisible)
        .SelectMany(item => Shown(item.Items.Cast<object?>()).Prepend(NameOf(item)));

    /// <summary>The kept shell set for a test, and put back after it: the settings are kept between tests.</summary>
    private sealed class Kept : IDisposable
    {
        private readonly Rig rig;
        private readonly string before;

        public Kept(Rig rig, string shell)
        {
            this.rig = rig;
            before = rig.Window.Held.TerminalShell;
            rig.Window.Held.TerminalShell = shell;
        }

        public void Dispose() => rig.Window.Held.TerminalShell = before;
    }

    private sealed class Scratch : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("nibbles-shell-home-").FullName;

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

/// <summary>Run with no other test beside it: its hook holds a search over the ends of tests.</summary>
[CollectionDefinition(nameof(Alone), DisableParallelization = true)]
public sealed class Alone;

[Collection(nameof(Alone))]
public sealed class InstalledShellsTests
{
    [Fact]
    public async Task A_search_that_ends_after_its_window_thread_has_gone_leaves_the_next_one_alone()
    {
        using ManualResetEventSlim gate = new();
        ShellsFound late = new([], "late");
        Thread? searched = null;
        IDisposable? hook = null;
        Task? search = null;
        await Headless.Run(() =>
        {
            hook = InstalledShells.Searching(_ =>
            {
                searched = Thread.CurrentThread;
                gate.Wait(TimeSpan.FromSeconds(30));
                return late;
            });
            InstalledShells.Look(folder: null);
            search = InstalledShells.Looking;
            return Task.CompletedTask;
        });
        // Each test has a dispatcher of its own: by the end of this one the search's is gone.
        await Headless.Run(() => Task.CompletedTask);

        gate.Set();
        await search!;

        // A dispatcher made on the pool's thread would be everyone's until the next test sets up, and fails that one where
        // it falls between its reset and its first use.
        Assert.Null(Dispatcher.FromThread(searched!));
        await Headless.Run(() =>
        {
            Assert.False(InstalledShells.Searched);
            hook!.Dispose();
            return Task.CompletedTask;
        });
    }
}
