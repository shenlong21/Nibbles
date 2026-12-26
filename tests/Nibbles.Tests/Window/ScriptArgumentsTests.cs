using System.Reflection;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Preferences;
using Nibbles.App.ScriptArguments;
using Nibbles.App.ServerFiles;
using Nibbles.App.ServerScripts;
using Nibbles.App.Shell;
using Nibbles.Core.Features;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Arguments for scripts (the script arguments ledger): the button, the palette, the notice, every run that passes
/// them, how long they are kept, and the switch, for a local script and a server's. Nothing is started: a launch is recorded,
/// and the real shells are tried by <c>ShellsTests</c>.</summary>
public sealed class ScriptArgumentsTests
{
    private const int Executable = 0x1ED; // 0755
    private const string SshPath = "/usr/bin/ssh";

    // ---- R1: the button and the palette ----

    [Fact]
    public Task The_button_and_the_palette_set_a_local_scripts_arguments() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo a\n");
        Assert.True(Button(rig).IsVisible);

        await rig.Click(Button(rig));
        Avalonia.Controls.Window dialog = await Dialog(rig);
        Assert.Equal("Arguments for a.sh", dialog.Title);
        Box(dialog).Text = "-a 1";
        await Ok(rig, dialog);
        await Headless.Until(() => NoticeText(rig) == "Runs with arguments: -a 1", "the notice");

        await Command(rig, "Set Script Arguments");
        dialog = await Dialog(rig);
        TextBox box = Box(dialog);
        Assert.Equal("-a 1", box.Text);
        Assert.Equal((0, 4), (Math.Min(box.SelectionStart, box.SelectionEnd), Math.Max(box.SelectionStart, box.SelectionEnd)));
        box.Text = string.Empty;
        await Ok(rig, dialog);

        await Headless.Until(() => NoticeText(rig) == string.Empty, "an empty line to clear them");
        Assert.Null(Of(rig));
    });

    [Fact]
    public Task A_file_that_is_not_run_has_neither() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        AppAction set = Set(rig);
        Assert.False(Button(rig).IsVisible);
        Assert.False(set.Can());

        rig.Window.Commands.Single(action => action.Name == "New Untitled File").Run();
        await Headless.Until(() => Front(rig).IsUntitled, "the untitled file");
        Assert.False(Button(rig).IsVisible);
        Assert.False(set.Can());
    });

    // ---- R2: the notice ----

    [Fact]
    public Task The_notice_says_them_and_Clear_takes_them_away() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo a\n");
        Assert.Equal(string.Empty, NoticeText(rig));

        await Give(rig, "a \"b c\"");

        Assert.Equal("Runs with arguments: a \"b c\"", NoticeText(rig));
        Button clear = Notice(rig).GetVisualDescendants().OfType<Button>().Single();
        Assert.Equal(ScriptArgumentsWords.Clear, clear.Content);
        Press(clear);
        await Headless.Until(() => NoticeText(rig) == string.Empty, "Clear to take it away");
        Assert.Null(Of(rig));
    });

    [Fact]
    public Task A_files_own_notice_comes_before_them() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo " + new string('a', LargeText.HugeLine) + "\n");
        string own = Front(rig).Notice!;
        Assert.Contains("cannot be edited", own, StringComparison.Ordinal);

        rig.Window.ArgumentWork.ArgumentsAnswer = _ => Task.FromResult<string?>("-a 1");
        await rig.Window.ArgumentWork.SetAsync(Front(rig));

        Assert.Equal("-a 1", Of(rig));
        Assert.Equal(own, NoticeText(rig));
    });

    // ---- R3: every run ----

    [Fact]
    public Task Every_run_of_the_whole_file_passes_them() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo a\n");
        List<Dictionary<string, string>> launched = Launches(rig);
        EditorTab tab = Front(rig);
        await Give(rig, "-x 1");

        tab.Editor.Focus();
        await rig.Press(PhysicalKey.F5);
        await Headless.Until(() => launched.Count == 1, "F5's run");
        Click(rig.Window.EditorMenu().Items.OfType<MenuItem>().Single(item => AutomationProperties.GetName(item) == "Run Script or Selection"));
        await Headless.Until(() => launched.Count == 2, "the menu's run");
        tab.Editor.Focus();
        await Command(rig, "Run Script or Selection");
        await Headless.Until(() => launched.Count == 3, "the palette's run");
        FireGutterRun(tab, null);
        await Headless.Until(() => launched.Count == 4, "the gutter's run");

        Assert.All(launched, variables => Assert.Equal("-x 1", variables[Shells.ArgumentsVariable]));
    });

    [Fact]
    public Task A_selection_runs_without_them() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo a\necho b\n");
        List<Dictionary<string, string>> launched = Launches(rig);
        await Give(rig, "-x 1");
        rig.Editor.Select(new Passenger.Text.TextRange(0, 6));
        rig.Editor.Focus();

        await rig.Press(PhysicalKey.F5);
        await Headless.Until(() => launched.Count == 1, "the run");

        Assert.Equal(string.Empty, launched[0][Shells.ArgumentsVariable]);
    });

    // ---- R4: kept while the window is open ----

    [Fact]
    public Task They_outlive_the_tab_and_not_the_window() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo a\n");
        File.WriteAllText(rig.PathOf("b.sh"), "echo b\n");
        await Give(rig, "-x");
        rig.Window.OpenFile(rig.PathOf("b.sh"));
        await Headless.Until(() => Front(rig).Name == "b.sh", "the other file");
        Assert.Equal(string.Empty, NoticeText(rig));

        rig.Window.OpenFile(rig.PathOf("a.sh"));
        await Headless.Until(() => Front(rig).Name == "a.sh", "the first");
        await rig.Press(PhysicalKey.W, RawInputModifiers.Control);
        await Headless.Until(() => Front(rig).Name == "b.sh", "its tab to close");
        rig.Window.OpenFile(rig.PathOf("a.sh"));
        await Headless.Until(() => NoticeText(rig) == "Runs with arguments: -x", "the arguments on reopening");

        ScriptArgumentsController closed = rig.Window.ArgumentWork;
        await rig.Reopen();
        // The switch outlives the window: a window that closed must have let go of it.
        Delegate? heard = (Delegate?)typeof(Feature).GetField("Changed", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(AppFeatures.ScriptArguments);
        Assert.DoesNotContain(heard?.GetInvocationList() ?? [], one => one.Target == closed);
        rig.Window.OpenFile(rig.PathOf("a.sh"));
        await Headless.Until(() => Front(rig).Name == "a.sh", "the file in the new window");

        Assert.Null(Of(rig));
        Assert.Equal(string.Empty, NoticeText(rig));
    });

    // ---- R5: renamed, moved and deleted ----

    [Fact]
    public Task They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo a\n");
        Directory.CreateDirectory(rig.PathOf("sub"));
        File.WriteAllText(rig.PathOf(Path.Combine("sub", "job.sh")), "echo job\n");
        rig.Window.OpenFile(rig.PathOf(Path.Combine("sub", "job.sh")));
        await Headless.Until(() => Front(rig).Name == "job.sh", "the job");
        await Give(rig, "-j");
        rig.Window.OpenFile(rig.PathOf("a.sh"));
        await Headless.Until(() => Front(rig).Name == "a.sh", "a.sh");
        await Give(rig, "-a");

        // The open tab's notice and button are right straight after each rename.
        await Rename(rig, "a.sh", "b.sh");
        Assert.Equal("b.sh", Front(rig).Name);
        Assert.Equal("Runs with arguments: -a", NoticeText(rig));
        Assert.True(Button(rig).IsVisible);
        await Rename(rig, "b.sh", "b.txt");
        Assert.Equal(string.Empty, NoticeText(rig));
        Assert.False(Button(rig).IsVisible);
        await Rename(rig, "b.txt", "b.ps1");
        Assert.Equal("Runs with arguments: -a", NoticeText(rig));
        Assert.True(Button(rig).IsVisible);

        await Rename(rig, "sub", "tools");
        rig.Window.OpenFile(rig.PathOf(Path.Combine("tools", "job.sh")));
        await Headless.Until(() => NoticeText(rig) == "Runs with arguments: -j", "the folder's script to keep its arguments");

        rig.Window.DeleteAnswer = _ => Task.FromResult(true);
        rig.Window.Remover = File.Delete;
        await Choose(rig, "b.ps1");
        await rig.Press(PhysicalKey.Delete);
        await Headless.Until(() => !File.Exists(rig.PathOf("b.ps1")), "the delete");
        File.WriteAllText(rig.PathOf("b.ps1"), "'again'\n");
        rig.Window.OpenFile(rig.PathOf("b.ps1"));
        await Headless.Until(() => Front(rig).Name == "b.ps1", "a new file of the name");

        Assert.Null(Of(rig));
        Assert.Equal(string.Empty, NoticeText(rig));
    });

    // ---- R6: a refused line ----

    [Fact]
    public Task A_refused_line_shows_under_the_box() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "'a'\n");
        await rig.Click(Button(rig));
        Avalonia.Controls.Window dialog = await Dialog(rig);

        Box(dialog).Text = "\"a";
        await Headless.Pass(TimeSpan.FromMilliseconds(60));
        Assert.Contains(dialog.GetVisualDescendants().OfType<TextBlock>(), block => block.IsVisible && block.Text == RemoteRun.QuoteWhy);
        await Ok(rig, dialog);
        Assert.True(dialog.IsVisible, "OK does nothing while the line is refused");
        Assert.Null(Of(rig));

        // PowerShell's rules, not bash's: a # is a letter here.
        Box(dialog).Text = "a # b";
        await Ok(rig, dialog);
        await Headless.Until(() => Of(rig) == "a # b", "the line to be set");
    });

    // ---- R10: the switch ----

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task With_the_switch_off_nothing_of_it_is_there(bool server) => Headless.Run(async () =>
    {
        using Script script = await Script.Open(server);
        Rig rig = script.Rig;
        Settings settings = rig.Window.Held;
        await Give(rig, "-x");
        try
        {
            settings.Change(Declared.ScriptArguments, false);

            Assert.False(Button(rig).IsVisible);
            Assert.Equal(string.Empty, NoticeText(rig));
            Assert.False(Set(rig).Offered);
            Assert.False(Set(rig).Can());
            Assert.Equal(script.Expected(string.Empty), await script.Run());
            if (script.Page is { } page)
            {
                Assert.DoesNotContain(ServerFilesWords.SetArguments, await script.Menu(page));
            }
        }
        finally
        {
            settings.Reset(Declared.ScriptArguments);
        }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Turning_it_off_and_on_holds_at_once(bool server) => Headless.Run(async () =>
    {
        using Script script = await Script.Open(server);
        Rig rig = script.Rig;
        Settings settings = rig.Window.Held;
        EditorTab tab = Front(rig);
        await Give(rig, "-x");
        try
        {
            settings.Change(Declared.ScriptArguments, false);
            settings.Change(Declared.ScriptArguments, true);
            Assert.True(Button(rig).IsVisible);
            Assert.Equal("Runs with arguments: -x", NoticeText(rig));

            settings.Change(Declared.ScriptArguments, false);
            await script.ShowText();
            settings.Change(Declared.ScriptArguments, true);
            // Nothing of it over a file that is not run.
            Assert.False(Button(rig).IsVisible);
            Assert.Equal(string.Empty, NoticeText(rig));

            rig.Window.ShowTab(tab);
            await Headless.Until(() => NoticeText(rig) == "Runs with arguments: -x", "the notice back with its script");
            Assert.True(Button(rig).IsVisible);
            Assert.Equal(script.Expected("-x"), await script.Run());
            if (script.Page is { } page)
            {
                Assert.Contains(ServerFilesWords.SetArguments, await script.Menu(page));
            }
        }
        finally
        {
            settings.Reset(Declared.ScriptArguments);
        }
    });

    [Fact]
    public Task A_rename_while_the_switch_is_off_is_still_followed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo a\n");
        Settings settings = rig.Window.Held;
        await Give(rig, "-x");
        try
        {
            settings.Change(Declared.ScriptArguments, false);
            await Rename(rig, "a.sh", "b.sh");
            settings.Change(Declared.ScriptArguments, true);

            Assert.Equal("Runs with arguments: -x", NoticeText(rig));
        }
        finally
        {
            settings.Reset(Declared.ScriptArguments);
        }
    });

    // ---- the pictures ----

    [Fact]
    public Task A_local_scripts_button_and_notice_in_light_and_Passenger_dark() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("deploy.ps1", "param($Name, [switch]$Force)\n\"deploying $Name\"\n");
        await Give(rig, "-Name \"web 1\" -Force");

        foreach ((Avalonia.Styling.ThemeVariant variant, string name) in new[]
        {
            (Avalonia.Styling.ThemeVariant.Light, "light"),
            (Avalonia.Styling.ThemeVariant.Dark, "dark"),
        })
        {
            Avalonia.Application.Current!.RequestedThemeVariant = variant;
            rig.Window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(150));
            rig.Shot($"script-arguments-{name}");
        }

        // The theme is set before the dialog shows: a window set after it is drawn keeps its first look.
        await rig.Click(Button(rig));
        Avalonia.Controls.Window dialog = await Dialog(rig);
        Box(dialog).Text = "-Name \"web";
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Rig.Shot(dialog, "script-arguments-refused-dark");
        dialog.Close();
        Assert.Equal("-Name \"web 1\" -Force", Of(rig));
    });

    // ---- helpers ----

    /// <summary>A script in front, local or on a server, what runs it, and what a run is expected to pass.</summary>
    private sealed class Script : IDisposable
    {
        private readonly ServerChangesTests.Setup? set;
        private readonly List<Dictionary<string, string>> launched = [];
        private readonly List<string> typed = [];
        private EditorTab tab = null!;

        private Script(Rig rig, ServerChangesTests.Setup? set)
        {
            Rig = rig;
            this.set = set;
        }

        public Rig Rig { get; }

        /// <summary>The server's page; null for a local script.</summary>
        public ServerPage? Page { get; private set; }

        public static async Task<Script> Open(bool server)
        {
            if (!server)
            {
                Script local = new(await Rig.Open("a.sh", "echo a\n"), null);
                local.Rig.Window.TerminalWork.Launching = (_, _, variables) => local.launched.Add(variables);
                local.tab = Front(local.Rig);
                return local;
            }
            ServerChangesTests.Setup set = ServerChangesTests.Setup.Open(fake => fake.AddFile("/home/user/mine.sh", "#!/bin/sh\n", Executable));
            Script remote = new(set.Rig, set);
            set.Rig.Window.TerminalWork.Launching = (_, _, _) => { };
            set.Rig.Window.TerminalWork.LoginReady = _ => Task.FromResult(true);
            set.Rig.Window.TerminalWork.Typed = (_, line) => remote.typed.Add(line);
            set.Rig.Window.TerminalWork.Alive = _ => true;
            set.Rig.Window.ConnectionWork.FindSsh = () => SshPath;
            set.Rig.Window.ScriptWork.RunAnswer = _ => Task.FromResult(new RunReply(true, false));
            remote.Page = await set.Explore();
            remote.tab = await set.Open(remote.Page, "mine.sh");
            return remote;
        }

        /// <summary>What a run passes: a local one's variable, or the line typed into the server's terminal.</summary>
        public string Expected(string arguments) =>
            set is null ? arguments : RemoteRun.Line("/home/user", "mine.sh", arguments);

        public async Task<string> Run()
        {
            Rig.Window.ShowTab(tab);
            tab.Editor.Focus();
            await Headless.Pass(TimeSpan.FromMilliseconds(30));
            int before = set is null ? launched.Count : typed.Count;
            await Rig.Press(PhysicalKey.F5);
            await Headless.Until(() => (set is null ? launched.Count : typed.Count) > before, "the run");
            return set is null ? launched[^1][Shells.ArgumentsVariable] : typed[^1];
        }

        /// <summary>Brings a text file to the front.</summary>
        public async Task ShowText()
        {
            if (set is null)
            {
                File.WriteAllText(Rig.PathOf("notes.txt"), "n\n");
                Rig.Window.OpenFile(Rig.PathOf("notes.txt"));
            }
            else
            {
                Rig.Window.ShowTab(Page!);
                await set.Open(Page!, "notes.txt");
            }
            await Headless.Until(() => Front(Rig).Name == "notes.txt", "the text file in front");
        }

        /// <summary>The items of the menu of the script's row on the page.</summary>
        public async Task<string[]> Menu(ServerPage page)
        {
            Rig.Window.ShowTab(page);
            await Headless.Until(() => page.View.IsEffectivelyVisible && page.View.Bounds.Height > 0, "the page to show");
            await set!.Pick(page, "mine.sh");
            ListBox list = ServerChangesTests.Setup.ListOf(page);
            ContextMenu menu = list.ContextMenu!;
            await Rig.RightClick(list.Items.OfType<ListBoxItem>().First(item => item.IsSelected));
            await Headless.Pass(TimeSpan.FromMilliseconds(60));
            menu.Close();
            return [.. menu.Items.OfType<MenuItem>().Select(item => AutomationProperties.GetName(item) ?? string.Empty)];
        }

        public void Dispose()
        {
            Rig.Window.TerminalWork.Launching = null;
            if (set is null)
            {
                Rig.Dispose();
            }
            else
            {
                set.Dispose();
            }
        }
    }

    private static EditorTab Front(Rig rig) => (EditorTab)rig.Window.FrontTab!;

    private static string? Of(Rig rig) => rig.Window.ArgumentWork.Of(Front(rig));

    private static AppAction Set(Rig rig) => rig.Window.Commands.Single(action => action.Name == ScriptArgumentsWords.SetArguments);

    private static Button Button(Rig rig) => rig.Window.FindControl<Button>("ArgumentsButton")!;

    private static Banner Notice(Rig rig) => rig.Window.FindControl<Banner>("Notice")!;

    /// <summary>What the notice says; nothing where it is a language server's offer, which takes its place where that server is
    /// not installed on the computer the test runs on.</summary>
    private static string NoticeText(Rig rig)
    {
        string said = Notice(rig).IsVisible
            ? Notice(rig).GetVisualDescendants().OfType<TextBlock>().First(words => words.FindAncestorOfType<Button>() is null).Text ?? string.Empty
            : string.Empty;
        return rig.Window.FrontTab is EditorTab { ServerNotice: { } offer } && offer == said ? string.Empty : said;
    }

    /// <summary>Sets the arguments of the script in front, the dialog answered.</summary>
    private static async Task Give(Rig rig, string arguments)
    {
        rig.Window.ArgumentWork.ArgumentsAnswer = _ => Task.FromResult<string?>(arguments);
        await rig.Window.ArgumentWork.SetAsync(Front(rig));
        rig.Window.ArgumentWork.ArgumentsAnswer = null;
        await Headless.Until(() => NoticeText(rig) == ScriptArgumentsWords.RunsWith(arguments), "the notice");
    }

    private static List<Dictionary<string, string>> Launches(Rig rig)
    {
        List<Dictionary<string, string>> launched = [];
        rig.Window.TerminalWork.Launching = (_, _, variables) => launched.Add(variables);
        return launched;
    }

    private static async Task<Avalonia.Controls.Window> Dialog(Rig rig)
    {
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "a dialog");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return rig.Window.OwnedWindows[0];
    }

    private static TextBox Box(Avalonia.Controls.Window dialog) => dialog.GetVisualDescendants().OfType<TextBox>().Single();

    private static async Task Ok(Rig rig, Avalonia.Controls.Window dialog)
    {
        await Headless.Pass(TimeSpan.FromMilliseconds(60));
        Press(dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "OK")));
        await Headless.Pass(TimeSpan.FromMilliseconds(60));
    }

    private static void Press(Button button) => button.RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));

    private static void Click(MenuItem item) => ServerChangesTests.Setup.Click(item);

    private static async Task Command(Rig rig, string name)
    {
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type(name);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    /// <summary>Does what a click on the gutter's Run does: the tab's own event.</summary>
    private static void FireGutterRun(EditorTab tab, string? selection)
    {
        object? field = typeof(EditorTab).GetField("RunRequested", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(tab);
        ((Action<string?>)field!)(selection);
    }

    private static TreeViewItem? Row(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<TreeViewItem>()
        .FirstOrDefault(row => row.IsEffectivelyVisible && row.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text == name);

    /// <summary>Chooses a row of the Explorer without opening it, and gives the tree the keys.</summary>
    private static async Task Choose(Rig rig, string name)
    {
        await Headless.Until(() => Row(rig, name) is { Bounds.Height: > 0 }, $"{name} in the tree");
        rig.Find<TreeView>()!.SelectedItem = Row(rig, name)!.DataContext;
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
        Row(rig, name)!.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
    }

    /// <summary>Renames a row in the Explorer, as F2 does.</summary>
    private static async Task Rename(Rig rig, string from, string to)
    {
        rig.Window.NameAsker = (_, _) => Task.FromResult<string?>(to);
        await Choose(rig, from);
        await rig.Press(PhysicalKey.F2);
        await Headless.Until(() => Path.Exists(rig.PathOf(to)) && Row(rig, to) is not null, $"{from} to be {to}");
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
    }
}
