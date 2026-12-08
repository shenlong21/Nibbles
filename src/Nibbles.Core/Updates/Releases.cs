using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nibbles.Core.Updates;

/// <summary>A file a release carries: its name, where it downloads from, and its size as GitHub gives it.</summary>
public sealed record ReleaseFile(string Name, Uri Url, long Size);

/// <summary>A release newer than the running app: its version ("1.1.0"), its page, and the files it carries.</summary>
public sealed record Release(string Version, Uri Page, IReadOnlyList<ReleaseFile> Files)
{
    public ReleaseFile? File(string name) => Files.FirstOrDefault(file => file.Name == name);
}

/// <summary>What asking for the latest release came to.</summary>
public abstract record ReleaseAnswer
{
    public sealed record Newer(Release Release) : ReleaseAnswer;

    /// <summary>Nothing newer to offer.</summary>
    public sealed record Current : ReleaseAnswer;

    /// <summary>The question went unanswered or its answer did not read.</summary>
    public sealed record Failed(string Why) : ReleaseAnswer;
}

/// <summary>GitHub's list of Nibbles' releases, asked with one request and no token, and the download of a release's files.
/// Drafts and pre-releases are never offered. Nothing is sent but the app's name and version.</summary>
public static partial class Releases
{
    /// <summary>Names another list than GitHub's, to try an update before it is released.</summary>
    public const string Variable = "NIBBLES_RELEASES";

    private static readonly Uri GitHub = new("https://api.github.com/repos/shenlong21/Nibbles/releases");

    private static readonly TimeSpan AnswerWithin = TimeSpan.FromSeconds(15);

    /// <summary>The longest a download may go with nothing arriving.</summary>
    private static readonly TimeSpan Stall = TimeSpan.FromSeconds(60);

    /// <summary>Far more than a page of releases with their notes.</summary>
    private const int ListingLimit = 8 * 1024 * 1024;

    private const int Block = 128 * 1024;

    private static readonly HttpClient Web = new() { Timeout = Timeout.InfiniteTimeSpan, MaxResponseContentBufferSize = ListingLimit };

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public static Uri Listing =>
        Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } named && Uri.TryCreate(named, UriKind.Absolute, out Uri? other) && Trusted(other)
            ? other
            : GitHub;

    /// <summary>Whether an address may be asked: HTTPS, or this computer's own for a trial.</summary>
    public static bool Trusted(Uri address) => address.Scheme == Uri.UriSchemeHttps || (address.Scheme == Uri.UriSchemeHttp && address.IsLoopback);

    /// <summary>Asks the list and compares its newest release with the version running. A failure is an answer, never thrown;
    /// only <paramref name="cancel"/> throws.</summary>
    public static async Task<ReleaseAnswer> AskAsync(Uri listing, string running, CancellationToken cancel)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(AnswerWithin);
        try
        {
            using HttpRequestMessage request = Request(listing, running);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using HttpResponseMessage response = await Web.SendAsync(request, limit.Token).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ReleaseAnswer.Failed("No list of releases was found.");
            }
            response.EnsureSuccessStatusCode();
            return Compare(await response.Content.ReadAsStringAsync(limit.Token).ConfigureAwait(false), running);
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            return new ReleaseAnswer.Failed("GitHub did not answer in time.");
        }
        catch (HttpRequestException failed)
        {
            return new ReleaseAnswer.Failed(failed.Message);
        }
    }

    /// <summary>The newest release of a list (GitHub's JSON), offered where it is newer than the version running.</summary>
    public static ReleaseAnswer Compare(string listing, string running)
    {
        Listed?[]? listed;
        try
        {
            listed = JsonSerializer.Deserialize<Listed?[]>(listing, Json);
        }
        catch (JsonException)
        {
            return new ReleaseAnswer.Failed("The answer was not a list of releases.");
        }
        (Listed Release, Version Number)? newest = null;
        foreach (Listed? release in listed ?? [])
        {
            if (release is { Draft: false, Prerelease: false } && Number(release.TagName) is { } number
                && (newest is null || number > newest.Value.Number))
            {
                newest = (release, number);
            }
        }
        if (newest is not var (latest, version) || Number(running.Split('-')[0]) is not { } current || version <= current)
        {
            return new ReleaseAnswer.Current();
        }
        ReleaseFile[] files = [.. (latest.Assets ?? []).OfType<Asset>().Select(asset =>
            asset.Name is { Length: > 0 } name && Uri.TryCreate(asset.BrowserDownloadUrl, UriKind.Absolute, out Uri? url) && Trusted(url)
                ? new ReleaseFile(name, url, asset.Size)
                : null).OfType<ReleaseFile>()];
        Uri page = Uri.TryCreate(latest.HtmlUrl, UriKind.Absolute, out Uri? shown) && Trusted(shown) ? shown : GitHub;
        return new ReleaseAnswer.Newer(new Release(version.ToString(3), page, files));
    }

    public static async Task<string> ReadTextAsync(ReleaseFile file, string running, CancellationToken cancel)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(AnswerWithin);
        using HttpRequestMessage request = Request(file.Url, running);
        using HttpResponseMessage response = await Web.SendAsync(request, limit.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(limit.Token).ConfigureAwait(false);
    }

    /// <summary>Downloads a file to <paramref name="path"/>, telling how far it is in hundredths. One that runs past the size
    /// the release gives it, or stalls, fails.</summary>
    public static async Task DownloadAsync(ReleaseFile file, string path, string running, Action<int> progress, CancellationToken cancel)
    {
        using CancellationTokenSource stall = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        stall.CancelAfter(Stall);
        try
        {
            using HttpRequestMessage request = Request(file.Url, running);
            using HttpResponseMessage response = await Web.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stall.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            await using Stream from = await response.Content.ReadAsStreamAsync(stall.Token).ConfigureAwait(false);
            await using FileStream to = new(path, FileMode.Create, FileAccess.Write, FileShare.None);
            byte[] block = new byte[Block];
            long done = 0;
            int told = -1;
            while (await from.ReadAsync(block, stall.Token).ConfigureAwait(false) is > 0 and int read)
            {
                done += read;
                if (done > file.Size)
                {
                    throw new IOException($"{file.Name} is larger than the release says.");
                }
                await to.WriteAsync(block.AsMemory(0, read), stall.Token).ConfigureAwait(false);
                stall.CancelAfter(Stall);
                if ((int)(done * 100 / file.Size) is int now && now != told)
                {
                    progress(told = now);
                }
            }
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new IOException($"The download of {file.Name} stopped arriving.");
        }
    }

    private static HttpRequestMessage Request(Uri address, string running)
    {
        HttpRequestMessage request = new(HttpMethod.Get, address);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("Nibbles", running));
        return request;
    }

    /// <summary>A tag's version ("v1.2.3" or "1.2.3"); null for anything else, a pre-release's label included.</summary>
    private static Version? Number(string? tag) =>
        tag is not null && Tag().Match(tag) is { Success: true } found && Version.TryParse(found.Groups[1].Value, out Version? version)
            ? version
            : null;

    [GeneratedRegex(@"^[vV]?(\d+\.\d+\.\d+)$")]
    private static partial Regex Tag();

    private sealed record Listed(string? TagName, string? HtmlUrl, bool Draft, bool Prerelease, Asset?[]? Assets);

    private sealed record Asset(string? Name, string? BrowserDownloadUrl, long Size);
}
