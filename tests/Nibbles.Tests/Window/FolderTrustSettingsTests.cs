using System.Diagnostics;
using System.IO.Pipelines;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.FolderTrust;
using Nibbles.App.History;
using Nibbles.App.Preferences;
using Nibbles.App.ServerFiles;
using Nibbles.App.Shell;
using Nibbles.App.SourceControl;
using Nibbles.Core.Features;
using Nibbles.Core.Lsp;
using Nibbles.Core.Remote;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Trust;
using Nibbles.Editor.LanguageServers;
using Nibbles.Testing;
using Nibbles.Ui;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>The answered folders in Settings, trust taken back there or by the switch (R13, R15), and what an untrusted
/// folder does all the same (R3). In the collection of the install tests, as tests here turn a feature.</summary>
[Collection(ServerInstallCollection.Name)]
public sealed class FolderTrustSettingsTests : IDisposable
{
    private readonly string elsewhere = Directory.CreateTempSubdirectory("nibbles-elsewhere-").FullName;

    public void Dispose()
    {
        AppFeatures.FolderTrust.Turn(true);
        try
        {
            FakeGit.Remove(elsewhere);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Git or a watcher may hold it a moment longer; it is a temporary folder.
        }
    }

    [Fact]
    public Task Each_answered_folder_is_listed_with_what_was_said_of_it_in_every_Settings_window() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty(trusted: false);
        MainWindow second = rig.Another(Made("second"));
        SettingsWindow one = await Settings(rig.Window);
        SettingsWindow two = await Settings(second);
        Assert.Equal([SettingsWords.AnsweredFolders.None], Words(one));
        Assert.Empty(Forgets(one));
        Pictures(one, "answered-folders-none");

        string yes = Answered(rig, Made("a-trusted-one"), TrustAnswer.Trust);
        string below = Answered(rig, Made(Path.Combine("a-trusted-one", "below")), TrustAnswer.Trust);
        string no = Answered(rig, Made("b-not-trusted"), TrustAnswer.Refuse);
        string noBelow = Answered(rig, Made(Path.Combine("a-trusted-one", "refused")), TrustAnswer.Refuse);
        string home = Answered(rig, rig.Home, TrustAnswer.Trust);
        string deep = Path.Combine("c-a-folder-with-a-very-long-name-indeed", "and-another-one-below-it", "yet-more-levels-of-folders",
            "the-project-itself-which-goes-on");
        string far = Answered(rig, Made(deep), TrustAnswer.Refuse);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        foreach (SettingsWindow settings in new[] { one, two })
        {
            Assert.Equal(6, Forgets(settings).Count);
            Assert.Equal(FolderTrustWords.Trusted, DetailOf(settings, yes));
            Assert.Equal(FolderTrustWords.NotTrusted, DetailOf(settings, no));
            Assert.Equal($"{FolderTrustWords.Trusted} {FolderTrustWords.StaysTrusted}", DetailOf(settings, below));
            Assert.Equal($"{FolderTrustWords.NotTrusted} {FolderTrustWords.WouldBeTrusted}", DetailOf(settings, noBelow));
            Assert.Equal($"{FolderTrustWords.Trusted} {FolderTrustWords.ForItselfAlone}", DetailOf(settings, home));
            Assert.Equal(FolderTrustWords.NotTrusted, DetailOf(settings, far));
        }
        // Tall enough for every row to be seen at once.
        one.Height = PopupFrame.Widest * 2;
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        Pictures(one, "answered-folders");

        one.Body.Query = "forget";
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal([SettingsWords.AnsweredFolders.Label], one.Body.Shown);
    });

    [Theory]
    [InlineData(TrustAnswer.Trust)]
    [InlineData(TrustAnswer.Refuse)]
    public Task Forget_takes_an_answer_back_and_the_open_folder_is_asked_about_only_at_its_next_open(TrustAnswer answer) => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.Empty(trusted: false);
        string folder = Answered(rig, repo, answer);
        rig.Window.OpenFolder(repo);
        if (answer == TrustAnswer.Trust)
        {
            await Headless.Until(() => rig.Window.SourceControl.Repository is not null, "the repository");
        }
        SettingsWindow settings = await Settings(rig.Window);

        await Forget(settings, folder);

        await Headless.Until(() => Forgets(settings).Count == 0, "the row to go");
        Assert.Empty(rig.Owner.Trust.Answers.Trusted);
        Assert.Empty(rig.Owner.Trust.Answers.Refused);
        // No Git was at work: nothing was asked, and no question comes over Settings or after it.
        Assert.Empty(settings.OwnedWindows);
        await Headless.Until(() => rig.Window.SourceControl.Repository is null, "the repository to be let go");
        settings.Close();
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.Empty(rig.Window.OwnedWindows);

        rig.Window.OpenFolder(elsewhere);
        rig.Window.OpenFolder(repo);
        Assert.IsType<TrustDialog>(await Dialog(rig.Window));
    });

    [Fact]
    public Task Forget_ends_a_server() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        LspConnection? server = null;
        rig.Window.LanguageServers.Hub.StandIn = _ =>
        {
            Pipe toServer = new();
            Pipe fromServer = new();
            server = new LspConnection(toServer.Reader.AsStream(), fromServer.Writer.AsStream());
            return new Core.Lsp.LspSession(new LspConnection(fromServer.Reader.AsStream(), toServer.Writer.AsStream()));
        };
        File.WriteAllText(rig.PathOf("a.sh"), "echo a\n");
        rig.Window.OpenFile(rig.PathOf("a.sh"));
        await Headless.Until(() => Tabs(rig.Window) is [{ Language.State: LspState.Ready }], "the server");
        SettingsWindow settings = await Settings(rig.Window);

        await Forget(settings, rig.Owner.Trust.Answers.Trusted.Single());

        await Headless.Until(() => server!.IsClosed && Tabs(rig.Window)[0].Language is { State: LspState.Untrusted, Session: null },
            "the server to be ended");
    });

    [Fact]
    public Task Forget_over_a_push_asks_first_and_Cancel_leaves_it_running() => Held(async held =>
    {
        int git = await held.Push();
        SettingsWindow settings = await Settings(held.Rig.Window);

        await Forget(settings, held.Folder);
        Avalonia.Controls.Window dialog = await Confirmation(settings);

        string said = Said(dialog);
        Assert.Contains("Pushing in ", said);
        Assert.Contains(Path.GetFileName(held.Folder), said);
        Assert.Contains("A push may already have reached the server", said);
        Assert.Contains("lock file", said);
        Pictures(dialog, "forget-over-a-push");
        await Press(dialog, "Cancel");

        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.True(Runs(git), "The push was ended by a Cancel.");
        Assert.Equal([held.Folder], held.Rig.Owner.Trust.Answers.Trusted);
        Assert.Single(Forgets(settings));

        await Forget(settings, held.Folder);
        await Press(await Confirmation(settings), FolderTrustWords.ForgetAndStop);

        await Headless.Until(() => !Runs(git), "the push to be ended");
        Assert.Empty(held.Rig.Owner.Trust.Answers.Trusted);
        await Headless.Until(() => held.Bar?.Contains("trust", StringComparison.OrdinalIgnoreCase) == true, "the panel to say why");
        Assert.Contains("may already have reached the server", held.Bar);
        // Still there after what the taking back had read again.
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.Contains("may already have reached the server", held.Bar);

        // Of that folder only: another one has nothing of it.
        settings.Close();
        held.Rig.Window.OpenFolder(elsewhere);
        await Headless.Until(() => held.Bar is null, "the words to go with their folder");
    });

    [Fact]
    public Task A_job_that_ends_while_the_question_is_up_is_no_reason_to_fail_and_one_that_begins_is_asked_about() => Held(async held =>
    {
        await held.Push();
        SettingsWindow settings = await Settings(held.Rig.Window);
        await Forget(settings, held.Folder);
        Avalonia.Controls.Window first = await Confirmation(settings);

        // The push it names ends, and another begins.
        held.Command("Stop Git");
        await Headless.Until(() => held.Bar?.StartsWith("Git was stopped.", StringComparison.Ordinal) == true, "the stop");
        await Headless.Until(() => !held.Rig.Window.ReadingRepository, "the folder to be read");
        int second = await held.Push();
        await Press(first, FolderTrustWords.ForgetAndStop);

        Avalonia.Controls.Window again = await Confirmation(settings, after: first);
        Assert.True(Runs(second), "The push begun meanwhile was cut unasked.");
        Assert.Single(held.Rig.Owner.Trust.Answers.Trusted);

        // That one ends too: the answer given is still acted on.
        held.Command("Stop Git");
        await Headless.Until(() => !Runs(second), "the stop");
        await Headless.Until(() => held.Bar?.StartsWith("Git was stopped.", StringComparison.Ordinal) == true, "the stop to be told");
        await Press(again, FolderTrustWords.ForgetAndStop);

        await Headless.Until(() => held.Rig.Owner.Trust.Answers.Trusted.Count == 0, "the answer to go");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Empty(settings.OwnedWindows);
    });

    [Fact]
    public Task A_yes_the_disk_will_not_take_back_is_told() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        string folder = rig.Owner.Trust.Answers.Trusted.Single();
        SettingsWindow settings = await Settings(rig.Window);
        string kept = rig.Owner.Trust.Kept.Path;
        File.Delete(kept);
        // A folder where the file would go: no system writes a file onto one.
        Directory.CreateDirectory(kept);

        await Forget(settings, folder);

        Avalonia.Controls.Window dialog = await Confirmation(settings);
        Assert.Contains("trusted again at the next start", Said(dialog));
        Assert.Empty(rig.Owner.Trust.Answers.Trusted);
        Directory.Delete(kept);
    });

    [Fact]
    public Task The_switch_off_starts_what_waited_and_on_again_ends_what_no_yes_is_behind() => Headless.Run(async () =>
    {
        string repo = Repository("repo");
        using Rig rig = Rig.On(repo, 1100, 800, trusted: false);
        Settings kept = rig.Owner.Settings;
        try
        {
            Assert.IsType<TrustDialog>(await Dialog(rig.Window));
            await Press(rig.Window.OwnedWindows[0], FolderTrustWords.Refuse);
            SettingsWindow settings = await Settings(rig.Window);

            await Turn(settings);

            Assert.False(kept.FolderTrust);
            await Headless.Until(() => rig.Window.SourceControl.Repository is not null, "what waited to start");
            // The list is greyed, and the answers stay.
            Assert.False(settings.Body.RowOf(Declared.AnsweredFolders)!.Editor.IsEffectivelyEnabled);
            Assert.Single(rig.Owner.Trust.Answers.Refused);
            Pictures(settings, "answered-folders-off");

            await Turn(settings);

            Assert.True(kept.FolderTrust);
            Assert.Empty(settings.OwnedWindows);
            await Headless.Until(() => rig.Window.SourceControl.Repository is null, "the repository to be let go");
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Assert.Empty(settings.OwnedWindows);
            Assert.True(settings.Body.RowOf(Declared.AnsweredFolders)!.Editor.IsEffectivelyEnabled);
        }
        finally
        {
            kept.Change(Declared.FolderTrust, true);
        }
    });

    [Fact]
    public Task The_switch_on_over_a_push_asks_first_and_stays_off_and_shows_it_after_Cancel() => Held(async held =>
    {
        Settings kept = held.Rig.Owner.Settings;
        try
        {
            // Not answered for: Git works in it only because the switch is off.
            held.Rig.Owner.Trust.TakeBack(held.Folder);
            SettingsWindow settings = await Settings(held.Rig.Window);
            await Turn(settings);
            await Headless.Until(() => held.Rig.Window.SourceControl.Repository is not null && !held.Rig.Window.ReadingRepository, "the repository");
            int git = await held.Push();

            await Turn(settings);
            Avalonia.Controls.Window dialog = await Confirmation(settings);

            Assert.Contains("Pushing in ", Said(dialog));
            Assert.False(kept.FolderTrust);
            Assert.False(Box(settings).IsChecked);
            Pictures(dialog, "turn-on-over-a-push");
            await Press(dialog, "Cancel");
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Assert.True(Runs(git), "The push was ended by a Cancel.");
            Assert.False(kept.FolderTrust);
            Assert.False(AppFeatures.FolderTrust.IsOn);
            Assert.False(Box(settings).IsChecked);

            await Turn(settings);
            await Press(await Confirmation(settings, after: dialog), FolderTrustWords.TurnOnAndStop);

            await Headless.Until(() => !Runs(git), "the push to be ended");
            Assert.True(kept.FolderTrust);
            Assert.True(AppFeatures.FolderTrust.IsOn);
            Assert.True(Box(settings).IsChecked);
            await Headless.Until(() => held.Rig.Window.SourceControl.Repository is null, "the repository to be let go");
        }
        finally
        {
            kept.Change(Declared.FolderTrust, true);
        }
    });

    [Fact]
    public Task An_untrusted_folder_is_edited_saved_searched_and_its_files_made_renamed_and_deleted() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "cat one\n", trusted: false);
        FakeGit.Run(Path.GetDirectoryName(rig.PathOf("a.txt"))!, "init", "-q");

        rig.Editor.ApplyEdits([new Passenger.Text.TextEdit(0, 0, "dog\n")]);
        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => File.ReadAllText(rig.PathOf("a.txt")) == "dog\ncat one\n", "the text to be saved");

        await rig.Press(PhysicalKey.F, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("cat");
        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "1 match in 1 file"), "the match");
        await rig.Press(PhysicalKey.Escape);

        rig.Window.NameAsker = (_, _) => Task.FromResult<string?>("made.txt");
        Run(rig.Window, "New File…");
        await Headless.Until(() => File.Exists(rig.PathOf("made.txt")), "the new file");

        rig.Window.NameAsker = (_, _) => Task.FromResult<string?>("renamed.txt");
        await Menu(rig, "made.txt", "Rename…");
        await Headless.Until(() => File.Exists(rig.PathOf("renamed.txt")) && !File.Exists(rig.PathOf("made.txt")), "the new name");

        rig.Window.DeleteAnswer = _ => Task.FromResult(true);
        rig.Window.Remover = File.Delete;
        await Menu(rig, "renamed.txt", "Delete");
        await Headless.Until(() => !File.Exists(rig.PathOf("renamed.txt")), "it to be deleted");
        Assert.Null(rig.Window.SourceControl.Repository);
    });

    [Fact]
    public Task Local_History_in_an_untrusted_folder_keeps_and_restores() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo one\n", trusted: false);
        await rig.Click(rig.Find<Nibbles.App.Docking.Stripe>()!.GetVisualDescendants().OfType<Button>()
            .Single(button => button.GetVisualDescendants().OfType<PathIcon>().Any(each => each.Data == Icons.Get(IconKeys.History))));
        ListBox List() => rig.Find<HistoryView>()!.GetVisualDescendants().OfType<ListBox>().Single(list => list.IsEffectivelyVisible);
        await Headless.Until(() => rig.Find<HistoryView>() is not null && List().ItemCount == 1, "the file as opened");
        rig.Editor.ApplyEdits([new Passenger.Text.TextEdit(0, 0, "echo two\n")]);
        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => List().ItemCount == 2, "the save to be kept");

        await rig.Click((Control)List().ContainerFromIndex(1)!);
        Button? Restore() => rig.Window.GetVisualDescendants().OfType<Button>()
            .SingleOrDefault(button => button.IsEffectivelyVisible && Equals(button.Content, "Restore this version"));
        await Headless.Until(() => Restore() is not null, "the comparison");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Click(Restore()!);

        await Headless.Until(() => File.ReadAllText(rig.PathOf("a.sh")) == "echo one\n", "the first text back");
    });

    [Fact]
    public Task A_servers_file_is_opened_and_saved_from_a_folder_not_trusted() => Headless.Run(async () =>
    {
        FakeServer server = new();
        server.AddFile("/home/user/notes.txt", "one\n");
        server.AddFile("/etc/passwd", "user:x:1000:1000:User:/home/user:/bin/bash\n");
        server.AddFile("/etc/group", "user:x:1000:\n");
        string hosts = Path.Combine(elsewhere, "known");
        using Rig rig = Rig.Empty(trusted: false);
        ServerFilesController work = rig.Window.ServerWork;
        work.Links = server;
        work.Hosts = new KnownHosts([hosts], []);
        work.Reveal = _ => Task.FromResult("hunter2");
        // The server's key, which is another matter than a folder's trust.
        work.TrustAnswer = _ => Task.FromResult(true);
        Connection connection = new(Guid.NewGuid(), "web", "example.test", 22, "user");

        work.Explore(connection);
        ServerPage page = work.Pages.Single();
        await Headless.Until(() => page.Entries.Any(entry => entry.Name == "notes.txt"), "the page to list");
        ListBox list = page.View.GetVisualDescendants().OfType<ListBox>().First();
        await Headless.Until(() => list.Items.OfType<ListBoxItem>().Any(item => (item.Tag as RemoteEntry)?.Name == "notes.txt"), "the row");
        list.SelectedItem = list.Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == "notes.txt");
        list.ContainerFromItem(list.SelectedItem!)?.Focus();
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => work.Files.Any(tab => tab.Editor.Bounds.Height > 0), "the file to open");
        work.Files.First().Editor.ApplyEdits([new Passenger.Text.TextEdit(0, 0, "two\n")]);
        work.Files.First().Editor.Focus();
        await rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        await Headless.Until(() => server.Text("/home/user/notes.txt") == "two\none\n", "it to be saved");
        Assert.Empty(rig.Window.OwnedWindows);
    });

    private string Made(string name) => Directory.CreateDirectory(Path.Combine(elsewhere, name)).FullName;

    private string Repository(string name)
    {
        string repo = Made(name);
        FakeGit.Run(repo, "init", "-q", "--initial-branch=main");
        return repo;
    }

    /// <summary>Answers for a folder, and gives the path it is listed by.</summary>
    private static string Answered(Rig rig, string folder, TrustAnswer answer)
    {
        TrustPlace place = rig.Owner.Trust.Look(folder).Place!;
        rig.Owner.Trust.Answer(place, answer);
        return place.Covers;
    }

    private static async Task<SettingsWindow> Settings(MainWindow window)
    {
        window.ShowSettings(Pages.VersionControl);
        await Headless.Until(() => window.OwnedWindows.OfType<SettingsWindow>().Any(), "Settings");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        return window.OwnedWindows.OfType<SettingsWindow>().Single();
    }

    private static Control List(SettingsWindow settings) => settings.Body.RowOf(Declared.AnsweredFolders)!.Editor;

    private static List<string?> Words(SettingsWindow settings) => [.. List(settings).GetVisualDescendants().OfType<TextBlock>()
        .Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text)).Select(text => text.Text)];

    private static List<Button> Forgets(SettingsWindow settings) => [.. List(settings).GetVisualDescendants().OfType<Button>()
        .Where(button => Equals(button.Content, FolderTrustWords.Forget))];

    private static Button ForgetOf(SettingsWindow settings, string folder) =>
        Forgets(settings).Single(button => AutomationProperties.GetName(button) == $"{FolderTrustWords.Forget} {folder}");

    /// <summary>What is said under a folder's name.</summary>
    private static string? DetailOf(SettingsWindow settings, string folder) =>
        ((Grid)ForgetOf(settings, folder).Parent!).Children.OfType<TextBlock>().Single(text => text.Text != folder).Text;

    private static async Task Forget(SettingsWindow settings, string folder)
    {
        Button button = ForgetOf(settings, folder);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
    }

    private static CheckBox Box(SettingsWindow settings) => (CheckBox)settings.Body.RowOf(Declared.FolderTrust)!.Editor;

    /// <summary>Ticks or unticks the switch with the keys, as a person does.</summary>
    private static async Task Turn(SettingsWindow settings)
    {
        Box(settings).Focus(NavigationMethod.Tab);
        settings.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
        settings.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
    }

    private static async Task<Avalonia.Controls.Window> Confirmation(Avalonia.Controls.Window over, Avalonia.Controls.Window? after = null)
    {
        await Headless.Until(() => over.OwnedWindows.Count == 1 && over.OwnedWindows[0] != after, "a question");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return over.OwnedWindows[0];
    }

    private static string Said(Avalonia.Controls.Window dialog) =>
        string.Join('\n', dialog.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text));

    private static async Task Press(Avalonia.Controls.Window dialog, string words)
    {
        dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, words))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
    }

    private static void Pictures(Avalonia.Controls.Window window, string name)
    {
        foreach ((ThemeVariant variant, string tone) in new[] { (ThemeVariant.Dark, "dark"), (ThemeVariant.Light, "light") })
        {
            Application.Current!.RequestedThemeVariant = variant;
            window.RequestedThemeVariant = variant;
            Rig.Shot(window, $"{name}-{tone}");
        }
        Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        window.RequestedThemeVariant = ThemeVariant.Default;
    }

    private static async Task Menu(Rig rig, string file, string item)
    {
        TreeViewItem? Row() => rig.Window.GetVisualDescendants().OfType<TreeViewItem>().FirstOrDefault(row => row.IsEffectivelyVisible
            && row.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text == file);
        MenuItem? Item() => rig.Window.GetVisualDescendants().OfType<MenuItem>()
            .SingleOrDefault(menu => menu.IsEffectivelyVisible && AutomationProperties.GetName(menu) == item);
        await Headless.Until(() => Row() is { Bounds.Height: > 0 }, $"{file} in the tree");
        await rig.RightClick(Row()!.GetVisualDescendants().OfType<TextBlock>().First());
        await Headless.Until(() => Item() is not null, "the row's menu");
        Item()!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await rig.Press(PhysicalKey.Escape);
    }

    private static bool Runs(int id)
    {
        try
        {
            using Process process = Process.GetProcessById(id);
            return !process.HasExited;
        }
        catch (Exception failed) when (failed is ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    private static Task Held(Func<HeldRepository, Task> test) => Headless.Run(async () =>
    {
        using HeldRepository held = await HeldRepository.Start();
        await test(held);
    });

    /// <summary>A trusted window on a repository of one commit, its Source Control open, worked by a Git that does as
    /// told.</summary>
    private sealed class HeldRepository : IDisposable
    {
        private readonly string fakes = Directory.CreateTempSubdirectory("nibbles-fakegit-").FullName;

        private HeldRepository(Rig rig)
        {
            Rig = rig;
            Fake = new FakeGit(fakes);
            Folder = rig.Owner.Trust.Answers.Trusted.Single();
        }

        public Rig Rig { get; }

        public FakeGit Fake { get; }

        public string Folder { get; }

        private GitPanel Panel => Rig.Window.GetVisualDescendants().OfType<GitPanel>().Single();

        public string? Bar => Panel.GetVisualDescendants().OfType<PanelNotice>().Single() is { IsEffectivelyVisible: true } notice
            ? notice.GetVisualDescendants().OfType<SelectableTextBlock>().Single().Text : null;

        public static async Task<HeldRepository> Start()
        {
            Rig rig = await Rig.Open("a.txt", "one\n");
            HeldRepository held = new(rig);
            foreach (string[] arguments in new string[][]
            {
                ["init", "-q", "--initial-branch=main"], ["config", "user.name", "Test"], ["config", "user.email", "test@example.invalid"],
                ["config", "commit.gpgsign", "false"], ["add", "a.txt"], ["commit", "-q", "-m", "first"],
            })
            {
                FakeGit.Run(held.Folder, arguments);
            }
            await rig.Press(PhysicalKey.G, RawInputModifiers.Control | RawInputModifiers.Shift);
            // A read still under way would keep the repository it opened with the machine's own Git.
            await Headless.Until(() => !rig.Window.ReadingRepository, "the folder to be read");
            rig.Window.SourceControl.Limits = new GitLimits { SearchPath = held.Fake.Folder };
            rig.Window.SourceControl.Read();
            await Headless.Until(() => rig.Window.SourceControl.Repository is not null && !rig.Window.ReadingRepository, "the repository");
            return held;
        }

        public void Command(string name) => Rig.Window.Commands.Single(action => action.Name == name).Run();

        /// <summary>Begins a push that hangs, and gives its process.</summary>
        public async Task<int> Push()
        {
            Fake.Tell("hang=push");
            Panel.OptionItems().OfType<MenuItem>().Single(item => AutomationProperties.GetName(item) == "Push")
                .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            return await Fake.Reached("push");
        }

        public void Dispose()
        {
            Fake.Tell();
            Command("Stop Git");
            Rig.Dispose();
            try
            {
                FakeGit.Remove(Folder);
                Directory.Delete(fakes, true);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
            {
                // A Git just ended may hold it a moment longer; it is a temporary folder.
            }
        }
    }
}
