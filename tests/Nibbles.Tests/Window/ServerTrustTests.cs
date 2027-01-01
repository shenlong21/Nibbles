using System.IO.Pipelines;
using System.Text.Json.Nodes;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>A language server runs for a file only where the file's folder and the window's are trusted. In the collection
/// of the install tests, as one test changes where servers are looked for.</summary>
[Collection(ServerInstallCollection.Name)]
public sealed class ServerTrustTests : IDisposable
{
    private readonly string elsewhere = Directory.CreateTempSubdirectory("nibbles-elsewhere-").FullName;

    public void Dispose() => Directory.Delete(elsewhere, recursive: true);

    [Fact]
    public Task An_untrusted_folder_has_no_server_until_it_is_trusted_and_asked_again() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty(trusted: false);
        Stand stand = new(rig.Window);
        EditorTab tab = await Open(rig.Window, Written(rig.PathOf("."), "a.sh"), LspState.Untrusted);

        Assert.Equal(0, stand.Made);
        Assert.Null(tab.ServerNotice);
        Assert.Null(tab.Language!.Session);

        rig.Owner.Trust.Trust(rig.PathOf("."));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal(LspState.Untrusted, tab.Language.State);
        tab.RestartLanguage(rig.Window.LanguageServers.Hub, Folder(rig));
        await Headless.Until(() => tab.Language is { State: LspState.Ready }, "the server, once trusted");
        Assert.Equal(1, stand.Made);
    });

    [Fact]
    public Task A_file_from_a_folder_not_trusted_never_reaches_the_windows_running_server() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        Stand stand = new(rig.Window);
        await Open(rig.Window, Written(rig.PathOf("."), "a.sh"), LspState.Ready);

        string other = Written(elsewhere, "b.sh");
        EditorTab tab = await Open(rig.Window, other, LspState.Untrusted);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.Equal(1, stand.Made);
        Assert.DoesNotContain(stand.Opened, uri => uri.EndsWith("b.sh", StringComparison.Ordinal));
        Assert.Null(tab.Language!.Session);
    });

    [Fact]
    public Task A_window_on_a_folder_not_trusted_starts_nothing_for_a_trusted_file_elsewhere() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty(trusted: false);
        Stand stand = new(rig.Window);
        rig.Owner.Trust.Trust(elsewhere);

        await Open(rig.Window, Written(elsewhere, "b.sh"), LspState.Untrusted);

        Assert.Equal(0, stand.Made);
    });

    [Fact]
    public Task A_window_with_no_folder_judges_each_file_by_its_own_and_asks_again_given_one() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty(trusted: false);
        MainWindow window = rig.Another();
        Stand stand = new(window);
        await Open(window, Written(elsewhere, "b.sh"), LspState.Untrusted);
        Assert.Equal(0, stand.Made);

        string trusted = Directory.CreateDirectory(Path.Combine(elsewhere, "trusted")).FullName;
        rig.Owner.Trust.Trust(trusted);
        EditorTab tab = await Open(window, Written(trusted, "c.sh"), LspState.Ready);
        Assert.Equal(1, stand.Made);

        // Given a folder that is not trusted, the file is asked about again.
        OpenFolder(window, Directory.CreateDirectory(Path.Combine(elsewhere, "untrusted")).FullName);
        await Headless.Until(() => tab.Language is { State: LspState.Untrusted }, "the file to be asked about again");
        Assert.Equal(1, stand.Made);
    });

    [Fact]
    public Task Trust_taken_back_ends_the_server_and_nothing_starts_it_again() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        Stand stand = new(rig.Window);
        EditorTab tab = await Open(rig.Window, Written(rig.PathOf("."), "a.sh"), LspState.Ready);
        await Headless.Until(() => stand.Opened.Count == 1, "the file to reach the server");
        await stand.Servers[0].NotifyAsync("textDocument/publishDiagnostics", new JsonObject
        {
            ["uri"] = stand.Opened[0],
            ["diagnostics"] = new JsonArray(new JsonObject
            {
                ["range"] = LspText.Range(new LspRange(new LspPosition(0, 0), new LspPosition(0, 1))),
                ["message"] = "wrong",
                ["severity"] = 1,
            }),
        });
        await Headless.Until(() => tab.Problems.Count == 1, "the server's problem");

        rig.Owner.Trust.TakeBack(rig.Owner.Trust.Answers.Trusted.Single());

        Assert.Equal(LspState.Untrusted, tab.Language!.State);
        await Headless.Until(() => stand.Ended(0), "the server to be ended");
        await Headless.Until(() => tab.Problems.Count == 0 && tab.Language.Session is null, "its words to go with it");
        EditorTab second = await Open(rig.Window, Written(rig.PathOf("."), "b.sh"), LspState.Untrusted);
        Assert.Equal(1, stand.Made);
        Assert.Null(second.ServerNotice);
    });

    [Fact]
    public Task Trust_taken_back_for_a_file_from_elsewhere_ends_the_server_it_joined() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        Stand stand = new(rig.Window);
        rig.Owner.Trust.Trust(elsewhere);
        EditorTab own = await Open(rig.Window, Written(rig.PathOf("."), "a.sh"), LspState.Ready);
        EditorTab other = await Open(rig.Window, Written(elsewhere, "b.sh"), LspState.Ready);
        Assert.Equal(1, stand.Made);

        rig.Owner.Trust.TakeBack(Paths.Real(elsewhere));

        await Headless.Until(() => stand.Ended(0), "the server to be ended");
        Assert.Equal(LspState.Untrusted, own.Language!.State);
        Assert.Equal(LspState.Untrusted, other.Language!.State);
        // The window's own file is still trusted, and asking again gives it a server of its own.
        own.RestartLanguage(rig.Window.LanguageServers.Hub, Folder(rig));
        other.RestartLanguage(rig.Window.LanguageServers.Hub, Folder(rig));
        await Headless.Until(() => own.Language is { State: LspState.Ready } && other.Language is { State: LspState.Untrusted },
            "only the trusted file to have a server again");
        Assert.Equal(2, stand.Made);
        Assert.Equal(1, stand.Opened.Count(uri => uri.EndsWith("b.sh", StringComparison.Ordinal)));
    });

    [Fact]
    public Task Trust_taken_back_while_a_server_starts_ends_it() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        // It is never answered, as a server still loading.
        Stand stand = new(rig.Window) { Silent = true };
        EditorTab tab = await Open(rig.Window, Written(rig.PathOf("."), "a.sh"), LspState.Starting);
        await Headless.Until(() => stand.Made == 1, "the server to be made");
        string trusted = rig.Owner.Trust.Answers.Trusted.Single();

        // From another thread, as another window may: nothing may be thrown there.
        await Task.Run(() => rig.Owner.Trust.TakeBack(trusted));

        await Headless.Until(() => stand.Ended(0) && tab.Language is { State: LspState.Untrusted }, "the server to be ended");
        EditorTab second = await Open(rig.Window, Written(rig.PathOf("."), "b.sh"), LspState.Untrusted);
        Assert.Equal(1, stand.Made);
        Assert.Null(second.Language!.Session);
    });

    [Theory]
    [InlineData(false, LspState.Missing)]
    [InlineData(true, LspState.Untrusted)]
    public Task Only_a_server_that_is_installed_waits_for_trust(bool installed, LspState expected) => Headless.Run(async () =>
    {
        string root = LspServers.Root;
        LspServers.Root = Path.Combine(elsewhere, "servers");
        LspServers.SearchPath = elsewhere;
        try
        {
            if (installed)
            {
                Program(elsewhere, "bash-language-server");
            }
            using Rig rig = Rig.Empty(trusted: false);

            EditorTab tab = await Open(rig.Window, Written(rig.PathOf("."), "a.sh"), expected);

            Assert.Equal(installed, tab.ServerNotice is null);
        }
        finally
        {
            LspServers.Root = root;
            LspServers.SearchPath = null;
        }
    });

    /// <summary>A file by this name that is found as a program, and does nothing.</summary>
    private static void Program(string folder, string name)
    {
        if (OperatingSystem.IsWindows())
        {
            File.WriteAllText(Path.Combine(folder, name + ".cmd"), "@exit 0\r\n");
            return;
        }
        string file = Path.Combine(folder, name);
        File.WriteAllText(file, "#!/bin/sh\nexit 0\n");
        File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    private static string Folder(Rig rig) => Path.GetDirectoryName(rig.PathOf("a.sh"))!;

    private static string Written(string folder, string name)
    {
        string path = Path.GetFullPath(Path.Combine(folder, name));
        File.WriteAllText(path, "echo a\n");
        return path;
    }

    private static async Task<EditorTab> Open(MainWindow window, string file, LspState state)
    {
        window.OpenFile(file);
        EditorTab Tab() => Tabs(window).Single(tab => Paths.Same(tab.Path, file));
        await Headless.Until(() => Tabs(window).Any(tab => Paths.Same(tab.Path, file)) && Tab().Language?.State == state,
            $"{Path.GetFileName(file)} to be {state}");
        return Tab();
    }

    /// <summary>A stand-in for the servers of a window, over streams: how many were made, what was opened in them, and
    /// whether the window let each go.</summary>
    private sealed class Stand
    {
        private readonly List<Func<bool>> ended = [];

        public Stand(MainWindow window) => window.LanguageServers.Hub.StandIn = _ => Make();

        /// <summary>One that reads and never answers.</summary>
        public bool Silent { get; init; }

        public int Made => ended.Count;

        public List<LspConnection> Servers { get; } = [];

        public List<string> Opened { get; } = [];

        public bool Ended(int server) => ended.Count > server && ended[server]();

        private LspSession Make()
        {
            Pipe toServer = new();
            Pipe fromServer = new();
            if (Silent)
            {
                Task reading = toServer.Reader.AsStream().CopyToAsync(Stream.Null);
                ended.Add(() => reading.IsCompleted);
            }
            else
            {
                // It answers every request with nothing, which introduces it.
                LspConnection server = new(toServer.Reader.AsStream(), fromServer.Writer.AsStream());
                server.Notified += (method, parameters) =>
                {
                    if (method == "textDocument/didOpen")
                    {
                        Opened.Add(parameters!["textDocument"]!["uri"]!.GetValue<string>());
                    }
                };
                Servers.Add(server);
                ended.Add(() => server.IsClosed);
            }
            return new LspSession(new LspConnection(fromServer.Reader.AsStream(), toServer.Writer.AsStream()));
        }
    }
}
