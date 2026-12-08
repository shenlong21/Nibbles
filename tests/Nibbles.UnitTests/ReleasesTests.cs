using System.Net;
using System.Net.Sockets;
using System.Text;
using Nibbles.Core.Updates;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class ReleasesTests
{
    private static string Listed(string tag, string flags = "", string assets = "") =>
        $$"""{"tag_name":"{{tag}}","html_url":"https://github.com/shenlong21/Nibbles/releases/tag/{{tag}}"{{flags}},"assets":[{{assets}}]}""";

    [Fact]
    public void The_newest_full_release_is_offered_with_its_files()
    {
        string file = """{"name":"releases.win-x64.json","browser_download_url":"https://example.test/r.json","size":12}""";

        // Listed out of order: by the version, not the place.
        ReleaseAnswer answer = Releases.Compare($"[{Listed("v1.2.0")},{Listed("v1.10.0", assets: file)},{Listed("v1.9.0")}]", "1.0.0");

        Release found = Assert.IsType<ReleaseAnswer.Newer>(answer).Release;
        Assert.Equal("1.10.0", found.Version);
        Assert.Equal(12, found.File("releases.win-x64.json")!.Size);
    }

    [Theory]
    [InlineData("v1.0.0", "")]
    [InlineData("v0.9.0", "")]
    [InlineData("v2.0.0", ",\"prerelease\":true")]
    [InlineData("v2.0.0", ",\"draft\":true")]
    [InlineData("v2.0.0-beta.1", "")]
    [InlineData("nightly", "")]
    public void Nothing_older_unfinished_or_unnumbered_is_offered(string tag, string flags) =>
        Assert.IsType<ReleaseAnswer.Current>(Releases.Compare($"[{Listed(tag, flags)}]", "1.0.0"));

    [Fact]
    public void An_answer_that_is_no_list_is_a_failure() =>
        Assert.IsType<ReleaseAnswer.Failed>(Releases.Compare("""{"message":"API rate limit exceeded"}""", "1.0.0"));

    [Fact]
    public void A_file_from_anywhere_but_https_is_left_out()
    {
        string file = """{"name":"x","browser_download_url":"http://example.test/x","size":1}""";

        Release found = Assert.IsType<ReleaseAnswer.Newer>(Releases.Compare($"[{Listed("v2.0.0", assets: file)}]", "1.0.0")).Release;

        Assert.Empty(found.Files);
    }

    [Fact]
    public async Task A_list_is_asked_for_and_a_file_downloaded_no_larger_than_it_is_said_to_be()
    {
        TcpListener free = new(IPAddress.Loopback, 0);
        free.Start();
        string root = $"http://127.0.0.1:{((IPEndPoint)free.LocalEndpoint).Port}/";
        free.Stop();
        using HttpListener server = new() { Prefixes = { root } };
        server.Start();
        Task serving = Task.Run(async () =>
        {
            foreach (string body in new[] { $"[{Listed("v3.0.0")}]", "0123456789", "0123456789" })
            {
                HttpListenerContext asked = await server.GetContextAsync();
                byte[] bytes = Encoding.UTF8.GetBytes(body);
                await asked.Response.OutputStream.WriteAsync(bytes);
                asked.Response.Close();
            }
        });
        string path = Path.GetTempFileName();
        try
        {
            ReleaseAnswer answer = await Releases.AskAsync(new Uri(root), "1.0.0", CancellationToken.None);
            Assert.Equal("3.0.0", Assert.IsType<ReleaseAnswer.Newer>(answer).Release.Version);

            List<int> told = [];
            await Releases.DownloadAsync(new ReleaseFile("a", new Uri(root + "a"), 10), path, "1.0.0", told.Add, CancellationToken.None);
            Assert.Equal("0123456789", await File.ReadAllTextAsync(path));
            Assert.Equal(100, told[^1]);

            await Assert.ThrowsAsync<IOException>(() =>
                Releases.DownloadAsync(new ReleaseFile("a", new Uri(root + "a"), 4), path, "1.0.0", _ => { }, CancellationToken.None));
            await serving;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
