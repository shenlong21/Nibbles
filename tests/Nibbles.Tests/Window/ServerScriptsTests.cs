using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App.ScriptArguments;
using Nibbles.App.ServerFiles;
using Nibbles.App.ServerScripts;
using Nibbles.App.Shell;
using Nibbles.App.Terminals;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Nibbles.Core.Transfers;
using Nibbles.Editor;
using Nibbles.Testing;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Running a script on a server (R1, R2, R5 to R8 and R10 of the server scripts ledger): the page's Run, Make
/// Executable and Run, F5 and the editor's Run, the question before each, the arguments set from the path bar, and the page's
/// Terminal, all against <see cref="FakeServer"/>. The terminal is the recording one: its launch and the lines typed into it
/// are noted, nothing starts <c>ssh</c>. The real runs are <c>RealServerTests</c>.</summary>
public sealed class ServerScriptsTests
{
    private const int Plain = 0x1A4;      // 0644
    private const int Executable = 0x1ED; // 0755
    private const string SshPath = "/usr/bin/ssh";

    /// <summary>One window and server whose terminal records and whose questions are answered as set here.</summary>
    private sealed class Run : IDisposable
    {
        private readonly ServerChangesTests.Setup set;

        public Run(ServerChangesTests.Setup set)
        {
            this.set = set;
            Terminals.Launching = (title, command, _) =>
            {
                if (command.Program == SshPath)
                {
                    Launches.Add((title, command));
                }
            };
            Terminals.LoginReady = _ => Task.FromResult(true);
            Terminals.Typed = (handle, line) => Typed.Add((handle, line));
            Terminals.Alive = handle => !Ended.Contains(handle);
            set.Rig.Window.ConnectionWork.FindSsh = () => SshPath;
            set.Rig.Window.ScriptWork.RunAnswer = ask =>
            {
                Asked.Add(ask);
                return Task.FromResult(Reply);
            };
        }

        public ServerChangesTests.Setup Set => set;

        public List<(string Title, LaunchCommand Command)> Launches { get; } = [];

        public List<(TerminalHandle Handle, string Line)> Typed { get; } = [];

        public List<RunAsk> Asked { get; } = [];

        public HashSet<TerminalHandle> Ended { get; } = [];

        public RunReply Reply { get; set; } = new(true, false);

        public TerminalsController Terminals => set.Rig.Window.TerminalWork;

        public ServerScriptsController Scripts => set.Rig.Window.ScriptWork;

        public ScriptArgumentsController Arguments => set.Rig.Window.ArgumentWork;

        public string? ArgumentsOf(EditorTab tab) => Arguments.Of(tab);

        public string? ArgumentsOf(Connection connection, string path) => Arguments.Of(ScriptKey.OnServer(connection.Id, path));

        /// <summary>Asks a server script's arguments, as the page's Set Arguments does.</summary>
        public Task SetArgumentsAsync(Connection connection, string path) =>
            Arguments.AskAsync(new ScriptTarget(ScriptKey.OnServer(connection.Id, path), RemotePath.Name(path), ShellType.GitBash));

        public IEnumerable<string> Lines => Typed.Select(typed => typed.Line);

        public void Dispose()
        {
            Terminals.Launching = null;
            set.Dispose();
        }
    }

    /// <summary>The files a run is tried on, and an /etc/passwd that lists the login (1000) and one other.</summary>
    private static Run Open(Action<FakeServer>? prepare = null) => new(ServerChangesTests.Setup.Open(server =>
    {
        server.AddFile("/home/user/mine.sh", "#!/bin/sh\necho hi\n", Executable);
        server.AddFile("/home/user/plain.sh", "#!/bin/sh\necho plain\n", Plain);
        server.AddFile("/home/user/tool.bash", "#!/bin/bash\n", Executable);
        server.AddFolder("/home/user/bin");
        server.AddFile("/home/user/bin/job.sh", "#!/bin/sh\n", Executable);
        prepare?.Invoke(server);
    }));

    private static string LineOf(string folder, string name, string arguments = "") => RemoteRun.Line(folder, name, arguments);

    private static async Task<MenuItem[]> MenuFor(ServerChangesTests.Setup set, ServerPage page, string name)
    {
        await Show(set, page);
        await set.Pick(page, name);
        ContextMenu menu = ServerChangesTests.Setup.ListOf(page).ContextMenu!;
        await set.Rig.RightClick(ServerChangesTests.Setup.ListOf(page).Items.OfType<ListBoxItem>().First(item => item.IsSelected));
        await Headless.Pass(TimeSpan.FromMilliseconds(60));
        menu.Close();
        return [.. menu.Items.OfType<MenuItem>()];
    }

    private static MenuItem Item(IEnumerable<MenuItem> items, params string[] names) =>
        items.First(item => names.Contains(AutomationProperties.GetName(item)));

    private static void Click(MenuItem item) => ServerChangesTests.Setup.Click(item);

    private static string? Said(ServerChangesTests.Setup set) => set.Rig.Window.GetVisualDescendants().OfType<StatusBar>().First().Said;

    private static Banner Notice(ServerChangesTests.Setup set) => set.Rig.Window.FindControl<Banner>("Notice")!;

    private static Button ArgumentsButton(ServerChangesTests.Setup set) => set.Rig.Window.FindControl<Button>("ArgumentsButton")!;

    private static string NoticeText(ServerChangesTests.Setup set) =>
        Notice(set).IsVisible ? Notice(set).GetVisualDescendants().OfType<TextBlock>().First(words => words.FindAncestorOfType<Button>() is null).Text ?? string.Empty : string.Empty;

    private static Button TerminalButton(ServerPage page) =>
        page.View.GetVisualDescendants().OfType<Button>().First(button => ToolTip.GetTip(button) as string == ServerFilesWords.TerminalTip("web"));

    private static async Task Show(ServerChangesTests.Setup set, ServerPage page)
    {
        set.Rig.Window.ShowTab(page);
        await Headless.Until(() => page.View.IsEffectivelyVisible && page.View.Bounds.Height > 0, "the page to show");
    }

    /// <summary>Opens a file of the page in a tab, the page first brought to the front where a tab hides it.</summary>
    private static async Task<EditorTab> OpenTab(Run run, ServerPage page, string name)
    {
        await Show(run.Set, page);
        return await run.Set.Open(page, name);
    }

    private static async Task Type(ServerChangesTests.Setup set, EditorTab tab, string text)
    {
        tab.Editor.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(30));
        await set.Rig.Type(text);
    }

    private static async Task<Avalonia.Controls.Window> Dialog(ServerChangesTests.Setup set)
    {
        await Headless.Until(() => set.Rig.Window.OwnedWindows.Count == 1, "a dialog");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return set.Rig.Window.OwnedWindows[0];
    }

    private static Button Named(Avalonia.Controls.Window window, string words) =>
        window.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, words));

    private static void Press(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    // ---- R1: Run ----

    [Fact]
    public Task Run_on_a_script_this_login_may_run_opens_the_servers_terminal_and_types_the_line() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();

        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 1, "the line to be typed");

        (string title, LaunchCommand command) = Assert.Single(run.Launches);
        Assert.Equal("web", title);
        Assert.Equal(SshPath, command.Program);
        Assert.Equal(Ssh_Arguments(run.Set.Connection), command.Arguments);
        Assert.Equal(LineOf("/home/user", "mine.sh"), run.Typed[0].Line);
        Assert.Equal("cd '/home/user' && (trap : INT; ./'mine.sh'; echo \"[finished with exit code $?]\")", run.Typed[0].Line);
        Assert.Equal(run.Set.Connection.Id, run.Typed[0].Handle.ServerTerminalOf);
        // The script's own folder, whatever folder the page shows.
        Assert.Equal(0, run.Set.Server.Count("mode"));
    });

    private static IReadOnlyList<string> Ssh_Arguments(Connection connection) => Nibbles.Core.Remote.Ssh.Arguments(connection);

    [Fact]
    public Task A_script_in_another_folder_is_run_in_its_own_folder_and_a_name_with_a_quote_is_quoted() => Headless.Run(async () =>
    {
        using Run run = Open(server => server.AddFile("/home/user/bin/it's.sh", "x", Executable));
        ServerPage page = await run.Set.Explore();
        await run.Set.Pick(page, "bin");
        await run.Set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/bin" && page.Entries.Any(entry => entry.Name == "job.sh"), "the folder");

        Click(Item(await MenuFor(run.Set, page, "it's.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 1, "the line");

        Assert.Equal("cd '/home/user/bin' && (trap : INT; ./'it'\\''s.sh'; echo \"[finished with exit code $?]\")", run.Typed[0].Line);
    });

    // ---- R2: Make Executable and Run ----

    [Fact]
    public Task A_script_this_login_may_not_run_offers_Make_Executable_and_Run_which_sets_the_mode_then_runs() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Terminals.Typed = (handle, line) =>
        {
            // The mode is already 0755 when the line is typed.
            Assert.Equal(Executable, run.Set.Server.ModeOf("/home/user/plain.sh"));
            run.Typed.Add((handle, line));
        };

        Click(Item(await MenuFor(run.Set, page, "plain.sh"), ServerFilesWords.MakeExecutableAndRun));
        await Headless.Until(() => run.Typed.Count == 1, "the line to be typed");

        RunAsk ask = Assert.Single(run.Asked);
        Assert.True(ask.MakesExecutable);
        Assert.Equal(LineOf("/home/user", "plain.sh"), run.Typed[0].Line);
        Assert.Equal(Executable, run.Set.Server.ModeOf("/home/user/plain.sh"));
    });

    [Fact]
    public Task A_refused_mode_types_nothing() => Headless.Run(async () =>
    {
        using Run run = Open(server =>
        {
            server.AddFile("/home/user/held.sh", "x", 0x800 | Plain);
            server.RefuseMode = true;
        });
        ServerPage page = await run.Set.Explore();

        Click(Item(await MenuFor(run.Set, page, "held.sh"), ServerFilesWords.MakeExecutableAndRun));
        await Headless.Until(() => Said(run.Set)?.StartsWith("Could not make held.sh executable", StringComparison.Ordinal) == true, "the refusal");
        await run.Set.Settle();

        Assert.Empty(run.Typed);
        Assert.Empty(run.Launches);
    });

    [Fact]
    public Task Still_not_runnable_after_the_change_types_nothing() => Headless.Run(async () =>
    {
        // Nothing may read it, so a run bit changes nothing and the login still cannot run it.
        using Run run = Open(server => server.AddFile("/home/user/sealed.sh", "x", 0));
        ServerPage page = await run.Set.Explore();
        RemoteEntry sealedEntry = page.Entries.Single(entry => entry.Name == "sealed.sh");

        await run.Scripts.RunEntryAsync(run.Set.Connection, sealedEntry);

        Assert.Equal("sealed.sh still cannot be run by user: ---------.", Said(run.Set));
        Assert.Empty(run.Typed);
    });

    // ---- R6: the question before every run ----

    [Fact]
    public Task Every_run_asks_naming_the_server_and_Cancel_types_nothing() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Reply = new RunReply(false, false);
        EditorTab tab = await OpenTab(run, page, "mine.sh");

        // The page's Run, Make Executable and Run, F5 and the editor's Run each ask, and Cancel types and changes nothing.
        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Asked.Count == 1, "the page's Run to ask");
        Click(Item(await MenuFor(run.Set, page, "plain.sh"), ServerFilesWords.MakeExecutableAndRun));
        await Headless.Until(() => run.Asked.Count == 2, "Make Executable and Run to ask");
        run.Set.Rig.Window.ShowTab(tab);
        await run.Set.Rig.Press(PhysicalKey.F5);
        await Headless.Until(() => run.Asked.Count == 3, "F5 to ask");
        FireGutterRun(tab, "echo hi");
        await Headless.Until(() => run.Asked.Count == 4, "the editor's Run to ask");
        await run.Set.Settle();

        Assert.Equal([false, true, false, false], run.Asked.Select(ask => ask.MakesExecutable));
        Assert.All(run.Asked, ask => Assert.True(ask.CanTurnOff));
        Assert.All(run.Asked, ask => Assert.Equal(run.Set.Connection.Name, ask.Connection.Name));
        Assert.Empty(run.Typed);
        Assert.Empty(run.Launches);
        Assert.Equal(Plain, run.Set.Server.ModeOf("/home/user/plain.sh"));
    });

    [Fact]
    public Task The_nudge_is_a_dialog_naming_the_server_and_the_line_with_its_box_and_Run_goes_on() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Set.Rig.Window.ScriptWork.RunAnswer = null;

        Click(Item(await MenuFor(run.Set, page, "plain.sh"), ServerFilesWords.MakeExecutableAndRun));
        Avalonia.Controls.Window dialog = await Dialog(run.Set);

        Assert.Equal(ServerScriptsWords.NudgeTitle, dialog.Title);
        string words = string.Join("\n", dialog.GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text));
        Assert.Contains("plain.sh runs on web (user@example.test), in its terminal, not on this computer.", words, StringComparison.Ordinal);
        Assert.Contains(LineOf("/home/user", "plain.sh"), words, StringComparison.Ordinal);
        Assert.Contains("Its run bit is added first: rw-r--r-- becomes rwxr-xr-x.", words, StringComparison.Ordinal);
        Assert.Equal(ServerScriptsWords.DontAskAgain, dialog.GetVisualDescendants().OfType<CheckBox>().Single().Content);
        Button go = Named(dialog, ServerFilesWords.MakeExecutableAndRun);
        Assert.Contains(dialog.GetVisualDescendants().OfType<Button>(), button => Equals(button.Content, "Cancel"));
        Press(go);

        await Headless.Until(() => run.Typed.Count == 1, "the line to be typed");
        Assert.Equal(Executable, run.Set.Server.ModeOf("/home/user/plain.sh"));
    });

    [Fact]
    public Task Dont_ask_again_is_kept_with_the_connection_and_the_next_run_is_not_asked() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Reply = new RunReply(true, true);

        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 1, "the first run");
        Assert.Single(run.Asked);

        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 2, "the second run");

        // The second ran with no question; the first's choice was kept.
        Assert.Single(run.Asked);
        Assert.True(run.Set.Rig.Window.ConnectionWork.Current(run.Set.Connection.Id)!.RunsUnasked);
    });

    [Fact]
    public Task A_run_the_server_does_not_ask_about_still_asks_to_make_it_executable_alone() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Reply = new RunReply(true, true);
        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 1, "the run that turned the question off");

        // Now off for this server: a script that is not executable still asks its one question, without the box.
        Click(Item(await MenuFor(run.Set, page, "plain.sh"), ServerFilesWords.MakeExecutableAndRun));
        await Headless.Until(() => run.Typed.Count == 2, "the second line");

        Assert.Equal(2, run.Asked.Count);
        Assert.True(run.Asked[1].MakesExecutable);
        Assert.False(run.Asked[1].CanTurnOff);
    });

    [Fact]
    public Task Where_the_question_is_off_the_alone_question_is_a_dialog_without_the_box() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Set.Rig.Window.ScriptWork.RunAnswer = null;
        await run.Set.Rig.Window.ConnectionWork.KeepRunsUnasked(run.Set.Connection);

        Click(Item(await MenuFor(run.Set, page, "plain.sh"), ServerFilesWords.MakeExecutableAndRun));
        Avalonia.Controls.Window dialog = await Dialog(run.Set);

        Assert.Equal(ServerScriptsWords.MakeTitle, dialog.Title);
        Assert.Empty(dialog.GetVisualDescendants().OfType<CheckBox>());
        Press(Named(dialog, ServerFilesWords.MakeExecutableAndRun));
        await Headless.Until(() => run.Typed.Count == 1, "the line");
    });

    // ---- R5: F5 and the editor's Run ----

    [Fact]
    public Task F5_on_a_remote_script_saves_then_runs() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        EditorTab tab = await OpenTab(run, page, "mine.sh");
        await Type(run.Set, tab, "# edited\n");
        Assert.True(tab.Dirty);

        await run.Set.Rig.Press(PhysicalKey.F5);
        await Headless.Until(() => run.Typed.Count == 1, "the line to be typed");

        Assert.False(tab.Dirty);
        Assert.Contains("# edited", run.Set.Server.Text("/home/user/mine.sh"), StringComparison.Ordinal);
        Assert.Equal(LineOf("/home/user", "mine.sh"), run.Typed[0].Line);
    });

    [Fact]
    public Task Run_Script_is_named_for_the_whole_file_while_a_remote_script_is_in_front() => Headless.Run(async () =>
    {
        // F3: on a server only the whole file runs, so the command does not promise a selection there.
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        AppAction command = run.Set.Rig.Window.Commands.Single(action => action.Keys == Nibbles.App.Shortcuts.RunScript && action.Name.StartsWith("Run Script", StringComparison.Ordinal));

        await OpenTab(run, page, "mine.sh");

        Assert.Equal(ServerScriptsWords.RunScript, command.Name);
        string[] items = [.. run.Set.Rig.Window.EditorMenu().Items.OfType<MenuItem>().Select(item => AutomationProperties.GetName(item) ?? string.Empty)];
        Assert.Contains(ServerScriptsWords.RunScript, items);
        Assert.DoesNotContain(items, words => words.Contains("Selection", StringComparison.Ordinal));
    });

    [Fact]
    public Task An_unsaved_or_refused_save_runs_nothing() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        EditorTab tab = await OpenTab(run, page, "mine.sh");
        run.Set.Server.NoPosixRename = true;
        run.Set.Server.DenyWrite("/home/user/mine.sh");
        await Type(run.Set, tab, "# edited\n");

        await run.Set.Rig.Press(PhysicalKey.F5);
        await Headless.Until(() => Said(run.Set)?.StartsWith("mine.sh was not run", StringComparison.Ordinal) == true, "the words");
        await run.Set.Settle();

        Assert.True(tab.Dirty);
        Assert.Empty(run.Asked);
        Assert.Empty(run.Typed);
        Assert.Empty(run.Launches);
    });

    [Fact]
    public Task F5_on_a_script_that_is_not_executable_asks_once_with_Make_Executable_and_Run() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        EditorTab tab = await OpenTab(run, page, "plain.sh");

        await run.Set.Rig.Press(PhysicalKey.F5);
        await Headless.Until(() => run.Typed.Count == 1, "the line to be typed");

        RunAsk ask = Assert.Single(run.Asked);
        Assert.True(ask.MakesExecutable);
        Assert.Equal(Executable, run.Set.Server.ModeOf("/home/user/plain.sh"));
        Assert.Equal(LineOf("/home/user", "plain.sh"), run.Typed[0].Line);
        Assert.False(tab.Dirty);
    });

    [Fact]
    public Task The_gutters_Run_shows_on_a_remote_script_and_runs_the_whole_file_even_with_a_selection() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        EditorTab script = await OpenTab(run, page, "mine.sh");
        EditorTab notes = await OpenTab(run, page, "notes.txt");
        // The gutter is wider where it holds the Run button.
        Assert.True(script.Editor.GutterPoint(0).X > notes.Editor.GutterPoint(0).X, "the script's gutter has the Run button's room");

        FireGutterRun(script, "echo hi");
        await Headless.Until(() => run.Typed.Count == 1, "the line");

        // The whole file runs, never the selection, and no file is written for one.
        Assert.Equal(LineOf("/home/user", "mine.sh"), run.Typed[0].Line);
        Assert.DoesNotContain("echo hi", run.Typed[0].Line, StringComparison.Ordinal);
    });

    [Fact]
    public Task F5_on_the_page_still_refreshes() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        await OpenTab(run, page, "mine.sh");
        run.Set.Rig.Window.ShowTab(page);
        await Show(run.Set, page);
        await run.Set.Pick(page, "mine.sh");
        int listings = run.Set.Server.Listings;

        await run.Set.Rig.Press(PhysicalKey.F5);
        await Headless.Until(() => run.Set.Server.Listings > listings, "the folder to be listed again");

        Assert.Empty(run.Asked);
        Assert.Empty(run.Typed);
    });

    /// <summary>Does what a click on the gutter's Run does: the tab's own event, with a selection.</summary>
    private static void FireGutterRun(EditorTab tab, string selection)
    {
        object? field = typeof(EditorTab).GetField("RunRequested", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(tab);
        ((Action<string?>)field!)(selection);
    }

    // ---- R7: arguments ----

    [Fact]
    public Task The_path_bars_button_sets_arguments_shown_in_the_notice_and_Clear_takes_them_away() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        EditorTab txt = await OpenTab(run, page, "notes.txt");
        Assert.False(ArgumentsButton(run.Set).IsVisible);

        EditorTab tab = await OpenTab(run, page, "mine.sh");
        Assert.True(ArgumentsButton(run.Set).IsVisible);
        Assert.Equal("Set Arguments", ToolTip.GetTip(ArgumentsButton(run.Set)));
        Assert.Equal(string.Empty, NoticeText(run.Set));
        List<string> offered = [];
        run.Arguments.ArgumentsAnswer = now =>
        {
            offered.Add(now);
            return Task.FromResult<string?>("a \"b c\"");
        };

        await run.Set.Rig.Click(ArgumentsButton(run.Set));
        await Headless.Until(() => NoticeText(run.Set) != string.Empty, "the notice");

        Assert.Equal("Runs with arguments: a \"b c\"", NoticeText(run.Set));
        Assert.Equal([string.Empty], offered);
        Button clear = Notice(run.Set).GetVisualDescendants().OfType<Button>().Single();
        Assert.Equal(ScriptArgumentsWords.Clear, clear.Content);

        // Another file has none, and the first still has its own on coming back.
        run.Set.Rig.Window.ShowTab(txt);
        await Headless.Until(() => NoticeText(run.Set) == string.Empty, "the notice to go with the other file");
        run.Set.Rig.Window.ShowTab(tab);
        await Headless.Until(() => NoticeText(run.Set) != string.Empty, "the notice to come back");

        Press(Notice(run.Set).GetVisualDescendants().OfType<Button>().Single());
        await Headless.Until(() => NoticeText(run.Set) == string.Empty, "Clear to take it away");
        Assert.Null(run.ArgumentsOf(tab));

        // An empty line clears too, and the dialog offers what is set.
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("x");
        await run.Set.Rig.Click(ArgumentsButton(run.Set));
        await Headless.Until(() => run.ArgumentsOf(tab) == "x", "x to be set");
        run.Arguments.ArgumentsAnswer = now =>
        {
            offered.Add(now);
            return Task.FromResult<string?>("  ");
        };
        await run.Set.Rig.Click(ArgumentsButton(run.Set));
        await Headless.Until(() => run.ArgumentsOf(tab) is null, "an empty line to clear");
        Assert.Equal([string.Empty, "x"], offered);
    });

    [Fact]
    public Task Arguments_are_kept_per_file_and_server_and_reach_every_run() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        Connection other = new(Guid.NewGuid(), "other", "other.example.test", 22, "user");
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("one \"two three\" $HOME");
        await run.SetArgumentsAsync(run.Set.Connection, "/home/user/mine.sh");
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("--yes");
        await run.SetArgumentsAsync(run.Set.Connection, "/home/user/plain.sh");

        // Not another file's, not another server's.
        Assert.Equal("one \"two three\" $HOME", run.ArgumentsOf(run.Set.Connection, "/home/user/mine.sh"));
        Assert.Null(run.ArgumentsOf(run.Set.Connection, "/home/user/tool.bash"));
        Assert.Null(run.ArgumentsOf(other, "/home/user/mine.sh"));
        Assert.Null(run.ArgumentsOf(run.Set.Connection, "/HOME/user/mine.sh"));

        // The page's Run, F5, and Make Executable and Run each pass them, as written.
        // (A run puts the keys in the terminal, so the file is opened first.)
        EditorTab tab = await OpenTab(run, page, "mine.sh");
        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 1, "the page's run");
        run.Set.Rig.Window.ShowTab(tab);
        await run.Set.Rig.Press(PhysicalKey.F5);
        await Headless.Until(() => run.Typed.Count == 2, "F5's run");
        Click(Item(await MenuFor(run.Set, page, "plain.sh"), ServerFilesWords.MakeExecutableAndRun));
        await Headless.Until(() => run.Typed.Count == 3, "Make Executable and Run");

        Assert.Equal(LineOf("/home/user", "mine.sh", "one \"two three\" $HOME"), run.Typed[0].Line);
        Assert.Equal(run.Typed[0].Line, run.Typed[1].Line);
        Assert.Equal("cd '/home/user' && (trap : INT; ./'plain.sh' --yes; echo \"[finished with exit code $?]\")", run.Typed[2].Line);
        Assert.False(tab.Dirty);
    });

    [Fact]
    public Task A_refused_line_shows_under_the_box() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        EditorTab tab = await OpenTab(run, page, "mine.sh");

        await run.Set.Rig.Click(ArgumentsButton(run.Set));
        Avalonia.Controls.Window dialog = await Dialog(run.Set);
        TextBox box = dialog.GetVisualDescendants().OfType<TextBox>().Single();
        box.Text = "a 'b";
        await Headless.Pass(TimeSpan.FromMilliseconds(60));

        Assert.Contains(dialog.GetVisualDescendants().OfType<TextBlock>(), block => block.IsVisible && block.Text == RemoteRun.QuoteWhy);
        Press(Named(dialog, "OK"));
        await Headless.Pass(TimeSpan.FromMilliseconds(60));
        Assert.True(dialog.IsVisible, "Enter does nothing while the line is refused");
        Assert.Null(run.ArgumentsOf(tab));

        box.Text = "a 'b'";
        await Headless.Pass(TimeSpan.FromMilliseconds(60));
        Press(Named(dialog, "OK"));
        await Headless.Until(() => run.ArgumentsOf(tab) == "a 'b'", "the line to be set");
    });

    [Fact]
    public Task Set_Arguments_on_the_page_is_the_same_as_the_path_bars() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        EditorTab tab = await OpenTab(run, page, "mine.sh");
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("-v");

        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.SetArguments));
        await Headless.Until(() => run.ArgumentsOf(tab) == "-v", "the arguments to be set from the page");

        // The path bar's notice is the same file's.
        run.Set.Rig.Window.ShowTab(tab);
        await Headless.Until(() => NoticeText(run.Set) == "Runs with arguments: -v", "the notice");
    });

    [Fact]
    public Task Arguments_follow_a_rename() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("-v");
        await run.SetArgumentsAsync(run.Set.Connection, "/home/user/mine.sh");
        await run.SetArgumentsAsync(run.Set.Connection, "/home/user/bin/job.sh");

        await run.Set.Pick(page, "mine.sh");
        run.Set.NameAnswer = "yours.sh";
        await run.Set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => run.ArgumentsOf(run.Set.Connection, "/home/user/yours.sh") == "-v", "the arguments to follow");
        Assert.Null(run.ArgumentsOf(run.Set.Connection, "/home/user/mine.sh"));

        // A folder moved takes the arguments of what is in it.
        await run.Set.Pick(page, "bin");
        run.Set.NameAnswer = "tools";
        await run.Set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => run.ArgumentsOf(run.Set.Connection, "/home/user/tools/job.sh") == "-v", "the folder's arguments to follow");
        Assert.Null(run.ArgumentsOf(run.Set.Connection, "/home/user/bin/job.sh"));
    });

    [Fact]
    public Task Arguments_follow_a_script_dragged_onto_a_folder() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("-v");
        await run.SetArgumentsAsync(run.Set.Connection, "/home/user/mine.sh");
        await run.Set.Pick(page, "mine.sh");

        ListBox list = ServerChangesTests.Setup.ListOf(page);
        ListBoxItem target = list.Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == "bin");
        Avalonia.Point at = target.TranslatePoint(new Avalonia.Point(target.Bounds.Width / 2, target.Bounds.Height / 2), run.Set.Rig.Window)!.Value;
        DataTransfer data = new();
        data.Add(DataTransferItem.Create(DragAndDrop.Format, new DragItems([], new ServerDrag(run.Set.Connection.Id, [page.Entries.First(entry => entry.Name == "mine.sh")]))));
        run.Set.Rig.Window.DragDrop(at, RawDragEventType.DragOver, data, DragDropEffects.Move, RawInputModifiers.None);
        run.Set.Rig.Window.DragDrop(at, RawDragEventType.Drop, data, DragDropEffects.Move, RawInputModifiers.None);

        await Headless.Until(() => run.ArgumentsOf(run.Set.Connection, "/home/user/bin/mine.sh") == "-v", "the arguments to follow the drag");
        Assert.Null(run.ArgumentsOf(run.Set.Connection, "/home/user/mine.sh"));
    });

    [Fact]
    public Task Arguments_follow_a_script_cut_and_pasted() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("-v");
        await run.SetArgumentsAsync(run.Set.Connection, "/home/user/mine.sh");

        await run.Set.Pick(page, "mine.sh");
        await run.Set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await run.Set.Pick(page, "bin");
        await run.Set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/bin" && page.Entries.Any(entry => entry.Name == "job.sh"), "the folder");
        await run.Set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);

        await Headless.Until(() => run.ArgumentsOf(run.Set.Connection, "/home/user/bin/mine.sh") == "-v", "the arguments to follow the paste");
        Assert.Null(run.ArgumentsOf(run.Set.Connection, "/home/user/mine.sh"));
    });

    [Fact]
    public Task A_folder_moved_only_in_part_takes_only_the_arguments_of_the_files_that_went() => Headless.Run(async () =>
    {
        using Run run = Open(server =>
        {
            server.AddFile("/home/user/bin/new.sh", "#!/bin/sh\n", Executable);
            server.AddFolder("/home/user/other");
            server.AddFolder("/home/user/other/bin");
            server.AddFile("/home/user/other/bin/job.sh", "#!/bin/sh\n# there\n", Executable);
        });
        ServerPage page = await run.Set.Explore();
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("-a");
        await run.SetArgumentsAsync(run.Set.Connection, "/home/user/bin/job.sh");
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("-b");
        await run.SetArgumentsAsync(run.Set.Connection, "/home/user/bin/new.sh");

        // job.sh has its name taken in the folder merged into, and is skipped: it stays where it was.
        run.Set.Work.ClashAnswer = _ => Task.FromResult(new ClashAnswer(ClashChoice.Skip));
        await run.Set.Pick(page, "bin");
        await run.Set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await run.Set.Pick(page, "other");
        await run.Set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/other", "the folder");
        await run.Set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);

        await Headless.Until(() => run.ArgumentsOf(run.Set.Connection, "/home/user/other/bin/new.sh") == "-b", "new.sh's arguments to follow");
        Assert.True(run.Set.Server.Exists("/home/user/bin/job.sh"));
        Assert.Equal("-a", run.ArgumentsOf(run.Set.Connection, "/home/user/bin/job.sh"));
        Assert.Null(run.ArgumentsOf(run.Set.Connection, "/home/user/other/bin/job.sh"));
        Assert.Null(run.ArgumentsOf(run.Set.Connection, "/home/user/bin/new.sh"));
    });

    [Fact]
    public Task A_run_from_a_row_goes_by_the_mode_the_server_has_now_not_the_listings() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        await Show(run.Set, page);

        // Listed not runnable, made runnable since: Make Executable and Run only runs.
        run.Set.Server.Chmod("/home/user/plain.sh", Executable);
        Click(Item(await MenuFor(run.Set, page, "plain.sh"), ServerFilesWords.MakeExecutableAndRun));
        await Headless.Until(() => run.Typed.Count == 1, "the line");
        Assert.False(run.Asked[0].MakesExecutable);

        // Listed runnable, made not runnable since: Run makes it executable first, and says so.
        run.Set.Server.Chmod("/home/user/mine.sh", Plain);
        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 2, "the second line");
        Assert.True(run.Asked[1].MakesExecutable);
        Assert.Equal(Executable, run.Set.Server.ModeOf("/home/user/mine.sh"));
    });

    // ---- R8: nothing runs unasked ----

    [Fact]
    public Task Double_click_and_Enter_on_a_script_open_it_and_type_nothing() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();

        await OpenTab(run, page, "mine.sh");
        await Show(run.Set, page);
        await run.Set.Pick(page, "tool.bash");
        await run.Set.Rig.DoubleClick(ServerChangesTests.Setup.ListOf(page).Items.OfType<ListBoxItem>().First(item => item.IsSelected));
        await run.Set.Settle();

        Assert.Empty(run.Asked);
        Assert.Empty(run.Typed);
        Assert.Empty(run.Launches);
    });

    // ---- R10: the page's Terminal ----

    [Fact]
    public Task Terminal_with_none_open_logs_in_and_types_cd_to_the_pages_folder() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        await run.Set.Pick(page, "bin");
        await run.Set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/bin" && page.Entries.Any(entry => entry.Name == "job.sh"), "the folder");
        await Show(run.Set, page);

        await run.Set.Rig.Click(TerminalButton(page));
        await Headless.Until(() => run.Typed.Count == 1, "cd to be typed");

        (string title, LaunchCommand command) = Assert.Single(run.Launches);
        Assert.Equal("web", title);
        Assert.Equal(Ssh_Arguments(run.Set.Connection), command.Arguments);
        Assert.Equal("cd '/home/user/bin'", run.Typed[0].Line);
        Assert.Empty(run.Asked);
    });

    [Fact]
    public Task Terminal_with_one_open_brings_it_forward_and_types_cd() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        await Show(run.Set, page);
        await run.Set.Rig.Click(TerminalButton(page));
        await Headless.Until(() => run.Typed.Count == 1, "the first cd");
        TerminalHandle server = run.Typed[0].Handle;
        run.Terminals.New(TerminalShells.PowerShell);
        TerminalPanel panel = run.Set.Rig.Find<TerminalPanel>()!;
        Assert.NotSame(server, panel.Current);

        await run.Set.Rig.Click(TerminalButton(page));
        await Headless.Until(() => run.Typed.Count == 2, "the second cd");

        Assert.Single(run.Launches);
        Assert.Equal(["cd '/home/user'", "cd '/home/user'"], run.Lines);
        Assert.Same(server, run.Typed[1].Handle);
        Assert.Same(server, panel.Current);
    });

    [Fact]
    public Task A_later_run_is_typed_into_the_open_terminal_whatever_runs_there() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();

        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 1, "the first run");
        // The script may still be running there: the next line is typed all the same (A5).
        Click(Item(await MenuFor(run.Set, page, "tool.bash"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 2, "the second run");

        Assert.Single(run.Launches);
        Assert.Same(run.Typed[0].Handle, run.Typed[1].Handle);
        Assert.Equal([LineOf("/home/user", "mine.sh"), LineOf("/home/user", "tool.bash")], run.Lines);
    });

    [Fact]
    public Task An_ended_terminal_is_opened_afresh_for_the_next_run_and_nothing_types_exit() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 1, "the first run");
        run.Ended.Add(run.Typed[0].Handle);

        Click(Item(await MenuFor(run.Set, page, "mine.sh"), ServerFilesWords.Run));
        await Headless.Until(() => run.Typed.Count == 2, "the second run");

        Assert.Equal(2, run.Launches.Count);
        Assert.NotSame(run.Typed[0].Handle, run.Typed[1].Handle);
        Assert.DoesNotContain(run.Lines, line => System.Text.RegularExpressions.Regex.IsMatch(line, @"(^|[;&|]\s*)exit\b"));
    });

    // ---- the pictures ----

    private static readonly (Avalonia.Styling.ThemeVariant Variant, string Name)[] Looks =
    [
        (Avalonia.Styling.ThemeVariant.Light, "light"),
        (Avalonia.Styling.ThemeVariant.Dark, "dark"),
    ];

    [Fact]
    public Task The_nudge_in_light_and_Passenger_dark() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        run.Set.Rig.Window.ScriptWork.RunAnswer = null;
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("--yes \"two words\"");
        await run.SetArgumentsAsync(run.Set.Connection, "/home/user/plain.sh");

        foreach ((Avalonia.Styling.ThemeVariant variant, string name) in Looks)
        {
            // The theme is set before the dialog shows (as LookTests does): a window set after it is drawn keeps its first look.
            Avalonia.Application.Current!.RequestedThemeVariant = variant;
            run.Set.Rig.Window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Click(Item(await MenuFor(run.Set, page, "plain.sh"), ServerFilesWords.MakeExecutableAndRun));
            Avalonia.Controls.Window ask = await Dialog(run.Set);
            await Headless.Pass(TimeSpan.FromMilliseconds(150));
            Rig.Shot(ask, $"server-run-nudge-{name}");
            Press(Named(ask, "Cancel"));
            await Headless.Until(() => run.Set.Rig.Window.OwnedWindows.Count == 0, "the question to close");
        }
        Assert.Empty(run.Typed);
    });

    [Fact]
    public Task The_arguments_notice_and_the_path_bars_button_in_light_and_Passenger_dark() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        EditorTab tab = await OpenTab(run, page, "mine.sh");
        run.Arguments.ArgumentsAnswer = _ => Task.FromResult<string?>("--target web-1 \"two words\"");
        await run.Set.Rig.Click(ArgumentsButton(run.Set));
        await Headless.Until(() => NoticeText(run.Set) != string.Empty, "the notice");

        foreach ((Avalonia.Styling.ThemeVariant variant, string name) in Looks)
        {
            run.Set.Rig.Window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(150));
            run.Set.Rig.Shot($"server-run-arguments-{name}");
        }

        // The dialog that sets them, with a line it refuses: drawn in Passenger dark, the theme set before it shows.
        Avalonia.Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        run.Set.Rig.Window.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        run.Arguments.ArgumentsAnswer = null;
        await run.Set.Rig.Click(ArgumentsButton(run.Set));
        Avalonia.Controls.Window dialog = await Dialog(run.Set);
        dialog.GetVisualDescendants().OfType<TextBox>().Single().Text = "a 'b";
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Rig.Shot(dialog, "server-run-arguments-refused-dark");
        dialog.Close();
        Assert.Equal("--target web-1 \"two words\"", run.ArgumentsOf(tab));
    });

    [Fact]
    public Task The_pages_header_with_Terminal_in_light_and_Passenger_dark() => Headless.Run(async () =>
    {
        using Run run = Open();
        ServerPage page = await run.Set.Explore();
        await Show(run.Set, page);
        Button terminal = TerminalButton(page);

        foreach ((Avalonia.Styling.ThemeVariant variant, string name) in Looks)
        {
            run.Set.Rig.Window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(150));
            // A tip is placed at the pointer: it is put over the button first, or the tip opens at the window's corner.
            run.Set.Rig.Window.MouseMove(terminal.TranslatePoint(new Point(terminal.Bounds.Width / 2, terminal.Bounds.Height / 2), run.Set.Rig.Window)!.Value);
            ToolTip.SetIsOpen(terminal, true);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            run.Set.Rig.Shot($"server-page-terminal-{name}");
            ToolTip.SetIsOpen(terminal, false);
        }
    });
}
