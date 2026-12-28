using System.Globalization;
using System.Text.Json.Nodes;

namespace Nibbles.Core.Lsp;

/// <summary>The versions of the language servers Nibbles installs, each written once: PowerShell Editor Services' here,
/// an npm server's in the <c>package.json</c> and lock file of <c>Lsp/Npm</c>, which ship inside Core.
/// <c>scripts/server-versions.ps1</c> raises them.</summary>
public static class ServerVersions
{
    public const string PowerShell = "4.7.0";

    /// <summary>The SHA-256 of that version's PowerShellEditorServices.zip.</summary>
    public const string PowerShellSha256 = "5084f0326cc88539e9d880b08f6c52ce5be4672bb8ecee8921e35f8895a6b9d7";

    /// <summary>An npm server's version, by its kind's id and its package's name.</summary>
    public static string Of(string id, string package) =>
        JsonNode.Parse(File(id, "package.json"))!["dependencies"]![package]!.GetValue<string>();

    /// <summary>The oldest Node.js that everything in a server's lock file says it runs on.</summary>
    public static Version Node(string id)
    {
        Version needed = new(0, 0);
        foreach ((_, JsonNode? package) in JsonNode.Parse(File(id, "package-lock.json"))!["packages"]!.AsObject())
        {
            if (package?["engines"]?["node"]?.GetValue<string>() is { } range && Lowest(range) is { } lowest && lowest > needed)
            {
                needed = lowest;
            }
        }
        return needed;
    }

    /// <summary>A file of an npm server as it ships.</summary>
    public static byte[] File(string id, string name)
    {
        using Stream shipped = typeof(ServerVersions).Assembly.GetManifestResourceStream($"npm.{id}.{name}")
            ?? throw new InvalidOperationException($"{name} of the {id} server does not ship with this build.");
        using MemoryStream bytes = new();
        shipped.CopyTo(bytes);
        return bytes.ToArray();
    }

    /// <summary>The lowest version a range such as "18 || 20 || &gt;=22" lets in; null for any.</summary>
    private static Version? Lowest(string range) => range.Split("||")
        .Select(choice => choice.Trim().TrimStart('>', '=', '^', '~', 'v', ' ').Split(' ')[0])
        .Select(number => Version.TryParse(number.Contains('.') ? number : number + ".0", out Version? version) ? version
            : int.TryParse(number, CultureInfo.InvariantCulture, out int major) ? new Version(major, 0) : null)
        .Min();
}
