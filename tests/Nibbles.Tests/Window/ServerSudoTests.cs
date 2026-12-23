using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App.ServerFiles;
using Nibbles.App.Shell;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Nibbles.Editor;
using Nibbles.Testing;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Saving a remote file with sudo (R1 to R6 and R9 of the sudo-saves ledger): the offer after a refused save, the
/// password asked once for a server, the notice and the check for a sudoers file, a drop, the pictures. All against
/// <see cref="FakeServer"/>, whose fake sudo counts every try and every line; no test here logs in to a real server.</summary>
public sealed class ServerSudoTests
{
    private const string Folder = "/etc/nginx";
    private const string Conf = Folder + "/nginx.conf";
    private const string Mime = Folder + "/mime.types";
    private const string Live = Folder + "/live.conf";
    private const string Sudoers = "/etc/sudoers.d/web";
    private const string Old = "worker_processes 1;\n";

    private static readonly (ThemeVariant Variant, string Name)[] Looks = [(ThemeVariant.Light, "light"), (ThemeVariant.Dark, "dark")];

    /// <summary>A window and a server whose <c>/etc</c> files this login may read and not write; what sudo and the dialogs are
    /// asked is answered here and kept.</summary>
    private sealed class Case : IDisposable
    {
        private readonly Queue<string?> typed;

        private Case(ServerChangesTests.Setup set, FakeServer server, string?[] typed)
        {
            Set = set;
            this.typed = new Queue<string?>(typed);
            Server = server;
            Work.SecretAnswer = (title, question) =>
            {
                Asks.Add((title, question));
                if (title != ServerFilesWords.SudoTitle)
                {
                    return Task.FromResult(LoginSecret);
                }
                return Task.FromResult(this.typed.Count > 0 ? this.typed.Dequeue() : null);
            };
            Work.ConfirmAnswer = (title, question, action) =>
            {
                Confirms.Add((title, question, action));
                return Task.FromResult(Confirmed);
            };
        }

        public ServerChangesTests.Setup Set { get; }

        public FakeServer Server { get; }

        public ServerFilesController Work => Set.Work;

        public ServerPage? Page { get; private set; }

        /// <summary>The password dialog's asks: its title and its question.</summary>
        public List<(string Title, string Question)> Asks { get; } = [];

        public List<(string Title, string Question, string Action)> Confirms { get; } = [];

        public bool Confirmed { get; set; } = true;

        /// <summary>What a login's own question is answered, where the connection has no secret saved.</summary>
        public string? LoginSecret { get; set; }

        public IEnumerable<(string Title, string Question)> PasswordAsks => Asks.Where(ask => ask.Title == ServerFilesWords.SudoTitle);

        public static Case Open(FakeSudo sudo, params string?[] typed)
        {
            FakeServer? made = null;
            ServerChangesTests.Setup set = ServerChangesTests.Setup.Open(server =>
            {
                made = server;
                server.Sudo = sudo;
                server.AddFolder(Folder, 0x1ED, 0, 0);
                server.AddFile(Conf, Old, 0x1A4, 0, 0);
                server.AddFile(Mime, "text/html html;\n", 0x1A4, 0, 0);
                server.AddLink(Live, Conf);
                server.AddFolder("/etc/sudoers.d", 0x1ED, 0, 0);
                server.AddFile(Sudoers, "Defaults !lecture\n", 0x120, 0, 0);
                server.AddLink("/home/user/sudoers-link", Sudoers);
                server.AddFile("/etc/passwd", "root:x:0:0:root:/root:/bin/bash\nuser:x:1000:1000:User:/home/user:/bin/bash\n");
                foreach (string folder in new[] { Folder, "/etc/sudoers.d" })
                {
                    server.Unwritable(folder);
                }
                foreach (string file in new[] { Conf, Mime, Live, Sudoers, "/home/user/sudoers-link" })
                {
                    server.DenyWrite(file);
                }
            });
            return new Case(set, made!, typed);
        }

        /// <summary>Opens a file of the server in a tab, going to its folder first.</summary>
        public async Task<EditorTab> OpenAsync(string path)
        {
            ServerPage page = await GoToAsync(RemotePath.Parent(path));
            return await Set.Open(page, RemotePath.Name(path));
        }

        /// <summary>Shows the server's page at a folder.</summary>
        public async Task<ServerPage> GoToAsync(string folder)
        {
            Page ??= await Set.Explore();
            Set.Rig.Window.ShowTab(Page);
            await Headless.Until(() => Page.View.IsEffectivelyVisible && Page.View.Bounds.Height > 0, "the page to show");
            if (Page.Folder != folder)
            {
                ServerChangesTests.Setup.ListOf(Page).ContainerFromIndex(0)!.Focus();
                await Set.Rig.Press(PhysicalKey.L, RawInputModifiers.Control);
                TextBox field = Page.View.GetVisualDescendants().OfType<TextBox>().First(box => box.IsEffectivelyVisible);
                field.Text = folder;
                await Set.Rig.Press(PhysicalKey.Enter);
                await Headless.Until(() => Page.Folder == folder && Page.Entries.Any(), $"{folder} to be listed");
            }
            return Page;
        }

        /// <summary>Puts the whole text in the tab, as a paste would, line breaks and all.</summary>
        public static void SetText(EditorTab tab, string text) => tab.Editor.Document.Rewrite(0, tab.Editor.Document.Snapshot.Length, text);

        public async Task TypeAsync(EditorTab tab, string text)
        {
            tab.Editor.Focus();
            await Headless.Pass(TimeSpan.FromMilliseconds(30));
            await Set.Rig.Type(text);
        }

        /// <summary>Ctrl+S, and the wait for the server's refusal to be said.</summary>
        public async Task SaveRefusedAsync(EditorTab tab)
        {
            string? before = tab.Problem;
            await Set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);
            await Headless.Until(() => tab.Problem is not null && tab.Problem != before, "the refusal to be said");
        }

        public Banner Notice => Set.Rig.Window.FindControl<Banner>("Notice")!;

        public IReadOnlyList<string> Buttons => [.. Notice.GetVisualDescendants().OfType<Button>().Select(button => (string)button.Content!)];

        /// <summary>Presses a banner's button, as a click does.</summary>
        public void Press(string label) =>
            Notice.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, label)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        public string? Chip => Set.Rig.Window.FindControl<ContentControl>("PathState")!.Content is Border chip
            ? chip.GetVisualDescendants().OfType<TextBlock>().Single().Text
            : null;

        public string? Said => Set.Rig.Window.GetVisualDescendants().OfType<StatusBar>().First().Said;

        public void Dispose() => Set.Dispose();
    }

    // ---- R1: the offer ----

    [Fact]
    public Task A_refused_save_offers_Save_with_sudo_and_nothing_runs_until_it_is_clicked() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");

        await run.SaveRefusedAsync(tab);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.Equal(ServerFilesWords.Denied("nginx.conf", "user@example.test"), tab.Problem);
        Assert.Equal([ServerFilesWords.SaveWithSudo, ServerFilesWords.SaveAgain, ServerFilesWords.ReloadFromServer], run.Buttons);
        Assert.Equal(0, run.Server.CommandLogins);
        Assert.Empty(run.Server.CommandLines);
        Assert.Equal(Old, run.Server.Text(Conf));
        Assert.True(tab.Dirty);
        Assert.Null(run.Chip);
    });

    [Fact]
    public Task Only_a_refused_write_offers_sudo() => Headless.Run(async () =>
    {
        // A server that wrote the file but reads back other bytes, and one that dropped: neither is a refusal of permission.
        using Case run = Case.Open(FakeSudo.NoPassword);
        run.Server.AddFile("/home/user/mine.txt", "one\n");
        EditorTab tab = await run.OpenAsync("/home/user/mine.txt");
        await run.TypeAsync(tab, "x");
        run.Server.ReadBackDiffers(path => path.StartsWith("/home/user/", StringComparison.Ordinal));

        await run.SaveRefusedAsync(tab);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.Contains("does not hold what was saved", tab.Problem, StringComparison.Ordinal);
        Assert.DoesNotContain(ServerFilesWords.SaveWithSudo, run.Buttons);
        Assert.False(run.Work.CanSaveWithSudo);

        run.Server.DropMidWrite(2, overFile: false);
        await run.Set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => tab.Problem?.Contains("lost", StringComparison.Ordinal) == true, "the drop to be said");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.DoesNotContain(ServerFilesWords.SaveWithSudo, run.Buttons);
        Assert.Empty(run.Server.CommandLines);
    });

    // ---- R2: the tab keeps using sudo ----

    [Fact]
    public Task After_a_sudo_save_Ctrl_S_uses_sudo_without_asking_and_the_path_bar_says_so() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.WithPassword("pw-1"), "pw-1");
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save");

        Assert.StartsWith("mine ", run.Server.Text(Conf), StringComparison.Ordinal);
        Assert.Equal(ServerFilesWords.SavedWithSudo("nginx.conf"), run.Said);
        Assert.Equal(ServerFilesWords.SavedWithSudoChip, run.Chip);
        Border chip = (Border)run.Set.Rig.Window.FindControl<ContentControl>("PathState")!.Content!;
        Assert.Equal(ServerFilesWords.SavedWithSudoTip, ToolTip.GetTip(chip));
        Assert.Single(run.PasswordAsks);
        int operations = run.Server.Operations.Count;

        await run.TypeAsync(tab, "again ");
        await run.Set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => !tab.Dirty, "the next save");

        Assert.StartsWith("mine again ", run.Server.Text(Conf), StringComparison.Ordinal);
        Assert.Single(run.PasswordAsks);
        Assert.DoesNotContain(run.Server.Operations.Skip(operations), line => line.StartsWith("create /etc/", StringComparison.Ordinal)
            || line.StartsWith("open-nontruncating /etc/", StringComparison.Ordinal) || line.StartsWith("swap ", StringComparison.Ordinal));
        Assert.Equal(ServerFilesWords.SavedWithSudoChip, run.Chip);
    });

    [Fact]
    public Task A_reopened_tab_saves_normally_first() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save");
        run.Set.Rig.Window.CloseTab(tab);
        await Headless.Until(() => !run.Set.Rig.Window.OpenTabs.Contains(tab), "the tab to close");
        int lines = run.Server.CommandLines.Count;

        EditorTab again = await run.OpenAsync(Conf);
        await run.TypeAsync(again, "second ");
        await run.SaveRefusedAsync(again);

        Assert.Contains(FakeServer.DeniedWords, again.Problem, StringComparison.Ordinal);
        Assert.Equal(lines, run.Server.CommandLines.Count);
        Assert.Null(run.Chip);
    });

    // ---- R3: the password ----

    [Fact]
    public Task The_password_is_asked_once_for_two_files_of_one_server_naming_server_and_user() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.WithPassword("pw-1"), "pw-1");
        EditorTab first = await run.OpenAsync(Conf);
        await run.TypeAsync(first, "a ");
        await run.SaveRefusedAsync(first);
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !first.Dirty, "the first save");

        EditorTab second = await run.OpenAsync(Mime);
        await run.TypeAsync(second, "b ");
        await run.SaveRefusedAsync(second);
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !second.Dirty, "the second save");

        (string title, string question) = Assert.Single(run.PasswordAsks);
        Assert.Equal("Save with sudo", title);
        Assert.Equal("Password for sudo on user@example.test (the password of user):", question);
        Assert.Equal(1, run.Server.CommandLogins);
        Assert.StartsWith("b ", run.Server.Text(Mime), StringComparison.Ordinal);
    });

    [Fact]
    public Task A_NOPASSWD_login_is_asked_nothing() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save");

        Assert.Empty(run.PasswordAsks);
        Assert.All(run.Server.CommandInputs, input => Assert.Equal(string.Empty, input));
        Assert.Equal(0, run.Server.SudoAttempts);
    });

    [Fact]
    public Task The_saved_login_password_is_never_given_to_sudo() => Headless.Run(async () =>
    {
        // The connection's saved secret is "hunter2", which this sudo also takes: the dialog is cancelled, so nothing is sent.
        using Case run = Case.Open(FakeSudo.WithPassword("hunter2"));
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => tab.Problem == ServerFilesWords.SudoCancelled("nginx.conf"), "the cancel to be said");

        Assert.Single(run.PasswordAsks);
        Assert.DoesNotContain(run.Server.CommandInputs, input => input.Contains("hunter2", StringComparison.Ordinal));
        Assert.Equal(0, run.Server.SudoAttempts);
        Assert.Equal(Old, run.Server.Text(Conf));
    });

    [Fact]
    public Task The_password_is_in_no_file_log_or_crash_log() => Headless.Run(async () =>
    {
        const string Marker = "marker-password-7c41e";
        DateTime start = DateTime.UtcNow.AddSeconds(-1);
        using Case run = Case.Open(FakeSudo.WithPassword(Marker), Marker);
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save");

        // A fault after the save is written to the crash log, as the crash handler does (its own count of entries is for the
        // whole run, so a late test cannot rely on it): the log is in the places searched.
        CrashLog.Write("Nibbles test", "after the sudo save", new InvalidOperationException("a fault after the sudo save"), endsProcess: false);
        Assert.Contains("a fault after the sudo save", File.ReadAllText(CrashLog.Path), StringComparison.Ordinal);

        List<string> found = [];
        EnumerationOptions all = new() { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (string root in new[] { DataFolder.Root, run.Set.Rig.PathOf(string.Empty), Path.GetTempPath() }.Where(Directory.Exists))
        {
            bool temp = Nibbles.Core.Files.Paths.Same(root, Path.GetTempPath());
            foreach (string file in Directory.EnumerateFiles(root, "*", all))
            {
                try
                {
                    FileInfo info = new(file);
                    if (temp && (info.LastWriteTimeUtc < start || info.Length > 4_000_000))
                    {
                        continue;
                    }
                    if (File.ReadAllText(file).Contains(Marker, StringComparison.Ordinal))
                    {
                        found.Add(file);
                    }
                }
                catch (IOException)
                {
                    // A file in use is not one of ours.
                }
                catch (UnauthorizedAccessException)
                {
                    // Nor is one that may not be read.
                }
            }
        }
        Assert.True(found.Count == 0, "The sudo password reached a file: " + string.Join(", ", found));
        Assert.DoesNotContain(run.Server.CommandLines, line => line.Contains(Marker, StringComparison.Ordinal));
        Assert.DoesNotContain(run.Server.Operations, line => line.Contains(Marker, StringComparison.Ordinal));
    });

    [Fact]
    public Task Closing_the_session_wipes_it() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.WithPassword("pw-1"), "pw-1", "pw-1");
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save");
        Assert.Single(run.PasswordAsks);

        run.Set.Rig.Window.CloseTab(tab);
        run.Set.Rig.Window.CloseTab(run.Page!);
        await Headless.Until(() => run.Work.Sessions == 0, "the last page and file to close");

        ServerPage page = await run.Set.Explore();
        EditorTab again = await run.OpenAsync(Conf);
        await run.TypeAsync(again, "later ");
        await run.SaveRefusedAsync(again);
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !again.Dirty, "the save in the new session");

        Assert.Equal(2, run.PasswordAsks.Count());
        Assert.NotNull(page);
    });

    // ---- R4: what sudo answers ----

    [Fact]
    public Task A_wrong_password_says_so_and_asks_again_and_nothing_retries() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.WithPassword("right"), "wrong", "right");
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save after the second answer");

        (string Title, string Question)[] asks = [.. run.PasswordAsks];
        Assert.Equal(2, asks.Length);
        Assert.StartsWith("The password was not accepted.\n", asks[1].Question, StringComparison.Ordinal);
        Assert.DoesNotContain("not accepted", asks[0].Question, StringComparison.Ordinal);
        // One try for each password typed, each one line.
        Assert.Equal(2, run.Server.SudoAttempts);
        Assert.Contains("wrong\n", run.Server.CommandInputs);
        Assert.All(run.Server.CommandInputs.Where(input => input.Length > 0), input => Assert.Single(input.Split('\n', StringSplitOptions.RemoveEmptyEntries)));
    });

    [Fact]
    public Task Not_in_sudoers_says_the_servers_words_and_keeps_the_edits() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NotAllowed);
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => tab.Problem?.Contains("sudoers", StringComparison.Ordinal) == true, "the server's words");

        Assert.Equal("me is not in the sudoers file. Your edits are kept.", tab.Problem);
        Assert.True(tab.Dirty);
        Assert.Contains("mine ", tab.Editor.Text, StringComparison.Ordinal);
        Assert.Equal(Old, run.Server.Text(Conf));
    });

    [Fact]
    public Task Requiretty_and_no_sudo_say_so() => Headless.Run(async () =>
    {
        using (Case tty = Case.Open(FakeSudo.NeedsTty))
        {
            EditorTab one = await tty.OpenAsync(Conf);
            await tty.TypeAsync(one, "mine ");
            await tty.SaveRefusedAsync(one);
            tty.Press(ServerFilesWords.SaveWithSudo);
            await Headless.Until(() => one.Problem?.Contains("terminal", StringComparison.Ordinal) == true, "the words");
            Assert.Equal("sudo on user@example.test needs a terminal, so Nibbles cannot save with it. Your edits are kept.", one.Problem);
            Assert.True(one.Dirty);
        }

        using Case none = Case.Open(FakeSudo.None);
        EditorTab other = await none.OpenAsync(Conf);
        await none.TypeAsync(other, "mine ");
        await none.SaveRefusedAsync(other);
        none.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => other.Problem?.Contains("no sudo", StringComparison.Ordinal) == true, "the words");
        Assert.Equal("user@example.test has no sudo. Your edits are kept.", other.Problem);
        Assert.True(other.Dirty);
    });

    [Fact]
    public Task Cancel_keeps_the_edits_and_the_offer() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.WithPassword("pw-1"));
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => tab.Problem == ServerFilesWords.SudoCancelled("nginx.conf"), "the cancel to be said");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.True(tab.Dirty);
        Assert.Contains(ServerFilesWords.SaveWithSudo, run.Buttons);
        Assert.Equal(0, run.Server.SudoAttempts);
        Assert.Equal(Old, run.Server.Text(Conf));
        Assert.True(run.Work.CanSaveWithSudo);
    });

    // ---- R5: a read-back that differs ----

    [Fact]
    public Task A_read_back_that_differs_keeps_the_tab_dirty_and_says_so_with_sudo() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        run.Server.SudoReadBackDiffers = true;

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => tab.Problem?.Contains("does not hold what was saved", StringComparison.Ordinal) == true, "the difference to be said");

        Assert.True(tab.Dirty);
        Assert.Contains("mine ", tab.Editor.Text, StringComparison.Ordinal);
        Assert.Null(run.Chip);
    });

    // ---- R6: a drop ----

    [Fact]
    public Task A_drop_mid_sudo_save_keeps_the_edits_and_Reconnect_saves_again() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        run.Server.DropBeforeCommand = true;

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => tab.Problem?.Contains("was lost", StringComparison.Ordinal) == true, "the drop to be said");

        Assert.True(tab.Dirty);
        Assert.Equal(Old, run.Server.Text(Conf));
        Assert.Single(run.Work.LeftBehind);
        Assert.Contains(".nibbles-", run.Work.LeftBehind[0], StringComparison.Ordinal);
        int logins = run.Server.Logins;
        int commandLogins = run.Server.CommandLogins;

        run.Work.Reconnect(run.Set.Connection);
        await Headless.Until(() => run.Work.LeftBehind.Count == 0, "the copy to be swept after Reconnect");
        Assert.DoesNotContain(run.Server.Names("/home/user"), name => name.StartsWith(".nibbles-", StringComparison.Ordinal));
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the save after Reconnect");

        Assert.StartsWith("mine ", run.Server.Text(Conf), StringComparison.Ordinal);
        Assert.Equal(logins + 1, run.Server.Logins);
        Assert.Equal(commandLogins + 1, run.Server.CommandLogins);
    });

    // The owner's A7: a link is never saved with sudo; the person opens the file it leads to.
    [Fact]
    public Task A_link_is_not_saved_with_sudo_and_says_to_open_the_file_it_leads_to() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Live);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => tab.Problem?.Contains("is a link", StringComparison.Ordinal) == true, "the refusal");

        Assert.Equal("live.conf is a link, which Nibbles does not save with sudo: open the file it leads to and save that. Your edits are kept.", tab.Problem);
        Assert.True(tab.Dirty);
        Assert.Equal(Old, run.Server.Text(Conf));
        Assert.Empty(run.Server.CommandLines);
        Assert.Empty(run.Work.LeftBehind);
        Assert.DoesNotContain(ServerFilesWords.Restore, run.Buttons);
    });

    // Found in the fourth review (K1): a folder turned into a link after the tab opened, and Overwrite chosen for the change.
    [Fact]
    public Task A_folder_turned_into_a_link_after_the_tab_opened_is_not_written_even_on_Overwrite() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        run.Server.AddFolder("/srv/other", 0x1ED, 0, 0);
        run.Server.AddFile("/srv/other/nginx.conf", "root's own\n", 0x1A0, 0, 0);
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        run.Server.TurnIntoLink(Folder, "/srv/other");
        run.Work.ChoiceAnswer = (_, _, answers) => Task.FromResult<string?>(answers.Contains(ServerFilesWords.Overwrite) ? ServerFilesWords.Overwrite : null);

        string? refused = tab.Problem;
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => tab.Problem != refused, "the refusal");

        Assert.Contains("is not where it was opened", tab.Problem, StringComparison.Ordinal);
        Assert.True(tab.Dirty);
        Assert.Equal("root's own\n", run.Server.Text("/srv/other/nginx.conf"));
        Assert.DoesNotContain(run.Server.CommandLines, line => line.Contains(" sh -c ", StringComparison.Ordinal));
    });

    // Found in the fifth review (L1): the file was read before its folder was found, so a folder swapped between the two
    // could leave one folder's text in a tab that writes to another. The file is now read in the folder found.
    [Fact]
    public Task A_file_is_read_in_the_folder_its_tab_will_write_to() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Conf);

        string folderAsked = run.Server.Operations.Last(line => line.StartsWith("canonical ", StringComparison.Ordinal));
        int found = run.Server.Operations.ToList().IndexOf(folderAsked);
        int read = run.Server.Operations.ToList().FindLastIndex(line => line == "read " + Conf);
        Assert.Equal("canonical " + Folder, folderAsked);
        Assert.True(found >= 0 && read > found, "the folder is found before the file is read, and the file is read in it");
        Assert.Equal(Old, tab.Editor.Text);
    });

    // Found in the sixth review (M3, M2): a file opened through a folder that is a link is read in the real folder, and
    // renaming that link leaves where a sudo save writes as it was.
    [Fact]
    public Task A_file_opened_through_a_linked_folder_is_read_there_and_saves_after_the_link_is_renamed() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        run.Server.AddFolder("/srv/real", 0x1ED, 0, 0);
        run.Server.AddFile("/srv/real/nginx.conf", Old, 0x1A0, 0, 0);
        run.Server.TurnIntoLink(Folder, "/srv/real");
        // The fake denies by the path as written: the real folder and file are denied too, as a server would.
        run.Server.Unwritable("/srv/real");
        run.Server.Unwritable(Folder);
        run.Server.DenyWrite("/srv/real/nginx.conf");
        run.Server.DenyWrite(Conf);
        EditorTab tab = await run.OpenAsync(Conf);

        Assert.Contains("read /srv/real/nginx.conf", run.Server.Operations);
        Assert.DoesNotContain("read " + Conf, run.Server.Operations);

        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        ServerPage page = await run.GoToAsync("/etc");
        await run.Set.Pick(page, "nginx");
        run.Set.NameAnswer = "nginx-link";
        await run.Set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => run.Server.Exists("/etc/nginx-link"), "the link renamed");
        run.Set.Rig.Window.ShowTab(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save into the real folder");

        Assert.StartsWith("mine ", run.Server.Text("/srv/real/nginx.conf"), StringComparison.Ordinal);
    });

    // Found in the seventh review (N1): renaming a file opened through a linked folder keeps where a sudo save writes.
    [Fact]
    public Task A_file_opened_through_a_linked_folder_saves_with_sudo_after_it_is_renamed() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        run.Server.AddFolder("/srv/real", 0x1ED, 0, 0);
        run.Server.AddFile("/srv/real/nginx.conf", Old, 0x1A0, 0, 0);
        run.Server.TurnIntoLink(Folder, "/srv/real");
        EditorTab tab = await run.OpenAsync(Conf);
        ServerPage page = await run.GoToAsync(Folder);
        await run.Set.Pick(page, "nginx.conf");
        run.Set.NameAnswer = "site.conf";
        await run.Set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => run.Server.Exists("/srv/real/site.conf"), "the file renamed");
        // The fake denies by the path as written: both ways to the folder and the file are denied, as a server would.
        foreach (string folder in new[] { "/srv/real", Folder })
        {
            run.Server.Unwritable(folder);
            run.Server.DenyWrite(folder + "/site.conf");
        }
        run.Set.Rig.Window.ShowTab(tab);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save under the new name");

        Assert.StartsWith("mine ", run.Server.Text("/srv/real/site.conf"), StringComparison.Ordinal);
    });

    // Found in the fifth review (L2): a file Nibbles itself moved keeps saving with sudo in its new folder.
    [Fact]
    public Task A_moved_open_file_still_saves_with_sudo_in_its_new_folder() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        ServerPage page = await run.GoToAsync("/etc");
        await run.Set.Pick(page, "nginx");
        run.Set.NameAnswer = "nginx2";
        await run.Set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => run.Server.Exists("/etc/nginx2/nginx.conf"), "the folder renamed");
        run.Set.Rig.Window.ShowTab(tab);

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save in the new folder");

        Assert.StartsWith("mine ", run.Server.Text("/etc/nginx2/nginx.conf"), StringComparison.Ordinal);
    });

    [Fact]
    public Task The_login_for_sudo_asks_a_secret_that_is_not_saved_saying_it_is_for_that_login() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        run.Server.Password = "login-secret";
        run.LoginSecret = "login-secret";
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        Assert.Single(run.Asks, ask => ask.Title == "web");

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty, "the sudo save");

        // The secret is not saved, so the second login asks for it again, and the question says what it is for.
        (string Title, string Question)[] logins = [.. run.Asks.Where(ask => ask.Title == "web")];
        Assert.Equal(2, logins.Length);
        Assert.Equal("Password: ", logins[0].Question);
        Assert.Equal(ServerFilesWords.ForSudoLogin("Password: "), logins[1].Question);
        Assert.Empty(run.PasswordAsks);
    });

    // ---- R9: sudoers files ----

    [Fact]
    public Task A_sudoers_file_says_first_that_visudo_checks_it() => Headless.Run(async () =>
    {
        // By its name: in the refusal, and in the password's question; no second question.
        using (Case run = Case.Open(FakeSudo.WithPassword("pw-1"), "pw-1"))
        {
            EditorTab tab = await run.OpenAsync(Sudoers);
            await run.TypeAsync(tab, "# ");
            await run.SaveRefusedAsync(tab);

            Assert.EndsWith(ServerFilesWords.SudoersLine, tab.Problem, StringComparison.Ordinal);
            run.Press(ServerFilesWords.SaveWithSudo);
            await Headless.Until(() => !tab.Dirty, "the checked save");

            Assert.Contains(ServerFilesWords.SudoersLine, run.PasswordAsks.Single().Question, StringComparison.Ordinal);
            Assert.Empty(run.Confirms);
            Assert.Equal("# Defaults !lecture\n", run.Server.Text(Sudoers));
            Assert.Equal(0x120, run.Server.ModeOf(Sudoers));
            Assert.Equal(0u, run.Server.OwnerOf(Sudoers));
        }

        // With no password asked: its own question, answered once; no is no save.
        using Case plain = Case.Open(FakeSudo.NoPassword);
        plain.Confirmed = false;
        EditorTab asked = await plain.OpenAsync(Sudoers);
        await plain.TypeAsync(asked, "# ");
        await plain.SaveRefusedAsync(asked);

        plain.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => plain.Confirms.Count == 1 && asked.Problem == ServerFilesWords.SudoersDeclined("web"), "the question, said no to");
        Assert.Equal((ServerFilesWords.SudoTitle, ServerFilesWords.SudoersLine, ServerFilesWords.CheckAndSave), plain.Confirms.Single());
        Assert.Equal("Defaults !lecture\n", plain.Server.Text(Sudoers));

        plain.Confirmed = true;
        plain.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !asked.Dirty, "the save after yes");
        Assert.Equal(2, plain.Confirms.Count);
        Assert.Equal("# Defaults !lecture\n", plain.Server.Text(Sudoers));
        Assert.Equal(0x120, plain.Server.ModeOf(Sudoers));
    });

    [Fact]
    public Task A_bad_sudoers_file_shows_visudos_line_and_keeps_the_edits() => Headless.Run(async () =>
    {
        using (Case run = Case.Open(FakeSudo.NoPassword))
        {
            EditorTab tab = await run.OpenAsync(Sudoers);
            Case.SetText(tab, FakeServer.BadSudoersLine + "\nDefaults !lecture\n");
            await run.SaveRefusedAsync(tab);

            run.Press(ServerFilesWords.SaveWithSudo);
            await Headless.Until(() => tab.Problem?.StartsWith("visudo refused", StringComparison.Ordinal) == true, "visudo's refusal");

            Assert.StartsWith("visudo refused the file; it was not saved. Your edits are kept.\n/etc/sudoers.d/web:1:1: syntax error", tab.Problem, StringComparison.Ordinal);
            Assert.True(tab.Dirty);
            Assert.Contains(FakeServer.BadSudoersLine, tab.Editor.Text, StringComparison.Ordinal);
            Assert.Equal("Defaults !lecture\n", run.Server.Text(Sudoers));
            Assert.DoesNotContain(run.Server.Names("/etc/sudoers.d"), name => name.Contains(".nibbles-", StringComparison.Ordinal));
            Assert.Null(run.Chip);

            // The tab can be fixed and saved: sudo (and the check) still work.
            Case.SetText(tab, "Defaults !lecture\n# fixed\n");
            run.Press(ServerFilesWords.SaveWithSudo);
            await Headless.Until(() => !tab.Dirty, "the fixed file to be saved");
            Assert.Equal("Defaults !lecture\n# fixed\n", run.Server.Text(Sudoers));
        }

        using Case none = Case.Open(FakeSudo.NoPassword);
        none.Server.NoVisudo = true;
        EditorTab other = await none.OpenAsync(Sudoers);
        await none.TypeAsync(other, "# ");
        await none.SaveRefusedAsync(other);
        none.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => other.Problem?.Contains("no visudo", StringComparison.Ordinal) == true, "the words");
        Assert.Equal("user@example.test has no visudo, so a sudoers file cannot be checked and is not saved. Your edits are kept.", other.Problem);
    });

    // The owner's A8.
    [Fact]
    public Task A_server_whose_mv_has_no_T_is_named_and_nothing_is_written() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        run.Server.NoMoveOver = true;
        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        await run.SaveRefusedAsync(tab);
        string? refused = tab.Problem;

        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => tab.Problem != refused, "the words");

        Assert.Equal("mv on user@example.test has no -T, which Nibbles needs to put a file in place with sudo safely, so nothing was written. Your edits are kept.", tab.Problem);
        Assert.True(tab.Dirty);
        Assert.Equal(Old, run.Server.Text(Conf));
    });

    // ---- the palette's entry ----

    [Fact]
    public Task The_palette_entry_runs_where_the_offer_stands_and_says_why_where_it_does_not() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        AppAction action = run.Set.Rig.Window.Commands.Single(command => command.Name == ServerFilesWords.SaveWithSudoAction);
        Assert.True(action.PaletteOnly);
        Assert.False(action.Can());
        Assert.Equal(ServerFilesWords.SaveWithSudoWhy, action.Why);

        EditorTab tab = await run.OpenAsync(Conf);
        await run.TypeAsync(tab, "mine ");
        Assert.False(action.Can());
        await run.SaveRefusedAsync(tab);
        Assert.True(action.Can());

        action.Run();
        await Headless.Until(() => !tab.Dirty, "the sudo save");
        Assert.Equal(ServerFilesWords.SavedWithSudoChip, run.Chip);
    });

    // ---- the pictures ----

    private static async Task Look(Case run, ThemeVariant variant)
    {
        // Set before a dialog shows, as LookTests does: a window set after it is drawn keeps its first look.
        Avalonia.Application.Current!.RequestedThemeVariant = variant;
        run.Set.Rig.Window.RequestedThemeVariant = variant;
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
    }

    [Fact]
    public Task The_offer_after_a_refused_save_in_light_and_Passenger_dark() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Conf);
        Case.SetText(tab, "worker_processes 4;\n");
        await run.SaveRefusedAsync(tab);

        foreach ((ThemeVariant variant, string name) in Looks)
        {
            await Look(run, variant);
            run.Set.Rig.Shot($"server-sudo-offer-{name}");
        }
        Assert.Equal(ServerFilesWords.SaveWithSudo, run.Buttons[0]);
    });

    [Fact]
    public Task The_password_dialog_in_light_and_Passenger_dark() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.WithPassword("pw-1"));
        run.Work.SecretAnswer = null;
        EditorTab tab = await run.OpenAsync(Conf);
        Case.SetText(tab, "worker_processes 4;\n");
        await run.SaveRefusedAsync(tab);

        foreach ((ThemeVariant variant, string name) in Looks)
        {
            await Look(run, variant);
            run.Press(ServerFilesWords.SaveWithSudo);
            await Headless.Until(() => run.Set.Rig.Window.OwnedWindows.Count == 1, "the password dialog");
            Avalonia.Controls.Window dialog = run.Set.Rig.Window.OwnedWindows[0];
            await Headless.Pass(TimeSpan.FromMilliseconds(150));
            dialog.GetVisualDescendants().OfType<TextBox>().Single().Text = "hunter2hunter2";
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Assert.Contains("Password for sudo on user@example.test (the password of user):", dialog.GetVisualDescendants().OfType<TextBlock>().Select(words => words.Text), StringComparer.Ordinal);
            Rig.Shot(dialog, $"server-sudo-password-{name}");
            dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Cancel")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Headless.Until(() => run.Set.Rig.Window.OwnedWindows.Count == 0, "the dialog to close");
            await Headless.Until(() => tab.Problem == ServerFilesWords.SudoCancelled("nginx.conf"), "the cancel to be said");
        }
    });

    [Fact]
    public Task The_saved_tab_with_its_chip_in_light_and_Passenger_dark() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Conf);
        Case.SetText(tab, "worker_processes 4;\n");
        await run.SaveRefusedAsync(tab);
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => !tab.Dirty && run.Chip is not null, "the sudo save");

        foreach ((ThemeVariant variant, string name) in Looks)
        {
            await Look(run, variant);
            run.Set.Rig.Shot($"server-sudo-saved-{name}");
        }
    });

    [Fact]
    public Task The_sudoers_notice_and_the_refusal_in_light_and_Passenger_dark() => Headless.Run(async () =>
    {
        using Case run = Case.Open(FakeSudo.NoPassword);
        EditorTab tab = await run.OpenAsync(Sudoers);
        Case.SetText(tab, FakeServer.BadSudoersLine + "\nDefaults !lecture\n");
        await run.SaveRefusedAsync(tab);

        foreach ((ThemeVariant variant, string name) in Looks)
        {
            await Look(run, variant);
            run.Set.Rig.Shot($"server-sudo-sudoers-{name}");
        }
        run.Press(ServerFilesWords.SaveWithSudo);
        await Headless.Until(() => tab.Problem?.StartsWith("visudo refused", StringComparison.Ordinal) == true, "visudo's refusal");
        foreach ((ThemeVariant variant, string name) in Looks)
        {
            await Look(run, variant);
            run.Set.Rig.Shot($"server-sudo-sudoers-refused-{name}");
        }
        Assert.Equal("Defaults !lecture\n", run.Server.Text(Sudoers));
    });
}
