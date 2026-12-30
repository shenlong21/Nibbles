using System.IO.Compression;
using System.Net;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Core.Lsp;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The servers' folder, the web and the PATH are the whole process's: these tests run by themselves.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ServerInstallCollection
{
    public const string Name = "server install";
}

/// <summary>What a person reads before a language server is installed, and when it is not.</summary>
[Collection(ServerInstallCollection.Name)]
public sealed class ServerInstallTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-install-").FullName;
    private readonly string root = LspServers.Root;
    private readonly HttpClient web = LspServers.Web;

    public ServerInstallTests()
    {
        // No server and no program is found, and the web is this archive, which is not the one named.
        LspServers.Root = Path.Combine(folder, "servers");
        LspServers.SearchPath = folder;
        LspServers.Web = new HttpClient(new Archive());
    }

    public void Dispose()
    {
        LspServers.Root = root;
        LspServers.SearchPath = null;
        LspServers.Web = web;
        Directory.Delete(folder, true);
    }

    private sealed class Archive : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            MemoryStream bytes = new();
            using (ZipArchive zip = new(bytes, ZipArchiveMode.Create, leaveOpen: true))
            {
                zip.CreateEntry("PowerShellEditorServices/Start-EditorServices.ps1");
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes.ToArray()), RequestMessage = request });
        }
    }

    private static string Words(Avalonia.Controls.Window dialog) =>
        string.Join('\n', dialog.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text));

    [Theory]
    [InlineData("a.ps1", "PowerShell Editor Services 4.7.0", "checksum differs")]
    [InlineData("a.sh", "bash-language-server 5.8.1", "npm, which was not found")]
    public Task The_question_names_the_version_and_a_failure_is_told(string file, string named, string told) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open(file, "x\n");
        Button? Install() => rig.Window.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.IsEffectivelyVisible && Equals(button.Content, "Install…"));
        await Headless.Until(() => Install() is not null, "the offer to install");
        await rig.Click(Install()!);

        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "the question");
        Avalonia.Controls.Window question = rig.Window.OwnedWindows[0];
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Contains(named, Words(question));
        Rig.Shot(question, "install-question-" + file[2..]);
        question.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

        await Headless.Until(() => rig.Window.OwnedWindows.Any(owned => owned != question && Words(owned).Contains(told)), "the failure to be told");
        Avalonia.Controls.Window failure = rig.Window.OwnedWindows.Single(owned => owned != question);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Rig.Shot(failure, "install-failed-" + file[2..]);
        Assert.False(Directory.Exists(LspServers.All.Single(kind => kind.Id == LspServers.For(file)!.Id).Folder), "Something was left installed");
        failure.Close();
    });
}
