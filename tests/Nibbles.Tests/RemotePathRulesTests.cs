using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What keeps a file on a server from being treated as one on this disk, and a write to it from emptying it: a remote
/// path is a POSIX path in <c>RemotePath</c>'s own code, never through <c>Path</c>, <c>Paths</c>, <c>File</c> or
/// <c>Directory</c> (on Windows <c>sftp://user@host/etc</c> is not even a path, and on Linux it is a valid relative one); and
/// nothing in <c>Nibbles.Remote</c> opens a file so that it is truncated, or writes a whole file in one call.</summary>
public sealed partial class RemotePathRulesTests
{
    private static readonly string Root = FindRoot();

    /// <summary>The one file of the remote code that reads this computer's files: the user's and the system's known hosts.</summary>
    private const string TheException = "KnownHosts.cs";

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !Directory.Exists(Path.Combine(at, "src", "Nibbles.App")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    /// <summary>Where a remote path is handled: the feature's folder, Core's remote types, and the library over SSH.NET.</summary>
    private static IEnumerable<string> RemoteCode() =>
    [
        .. Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.App", "ServerFiles"), "*.cs"),
        .. Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.Core", "Remote"), "*.cs").Where(file => Remote(file) || OfTheSeam(file)),
        .. Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.Core", "Transfers"), "*.cs").Where(Remote),
        .. Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.Remote"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)),
    ];

    private static bool Remote(string file) => Path.GetFileName(file).StartsWith("Remote", StringComparison.Ordinal);

    private static bool OfTheSeam(string file) => Path.GetFileName(file) is "IRemoteLink.cs" or "SafeSave.cs" or TheException;

    /// <summary>The code of a file, its comments and strings left out, so that words about <c>File.</c> do not count.</summary>
    private static IEnumerable<(int Line, string Code)> CodeOf(string file)
    {
        string[] lines = File.ReadAllLines(file);
        for (int at = 0; at < lines.Length; at++)
        {
            string line = Strings().Replace(lines[at], "\"\"");
            int comment = line.IndexOf("//", StringComparison.Ordinal);
            yield return (at + 1, comment >= 0 ? line[..comment] : line);
        }
    }

    [Fact]
    public void A_remote_path_never_goes_through_Path_Paths_File_or_Directory()
    {
        List<string> faults = [];
        foreach (string file in RemoteCode().Where(file => Path.GetFileName(file) != TheException))
        {
            foreach ((int line, string code) in CodeOf(file))
            {
                if (OnThisDisk().IsMatch(code))
                {
                    faults.Add($"{Path.GetRelativePath(Root, file)}:{line}: {code.Trim()}");
                }
            }
        }
        Assert.True(faults.Count == 0,
            "A path on a server is RemotePath's, never Path, Paths, File or Directory:" + Environment.NewLine + string.Join(Environment.NewLine, faults));
    }

    [Fact]
    public void The_exception_is_still_needed()
    {
        string known = RemoteCode().Single(file => Path.GetFileName(file) == TheException);
        Assert.True(CodeOf(known).Any(line => OnThisDisk().IsMatch(line.Code)),
            $"{TheException} no longer reads this computer's files: take it off the rule's list of exceptions.");
    }

    [Fact]
    public void Nothing_in_the_remote_library_empties_a_file_or_writes_it_whole()
    {
        List<string> faults = [];
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.Remote"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
        {
            foreach ((int line, string code) in CodeOf(file))
            {
                if (Emptying().IsMatch(code))
                {
                    faults.Add($"{Path.GetRelativePath(Root, file)}:{line}: {code.Trim()}");
                }
            }
        }
        Assert.True(faults.Count == 0,
            "A write over a file opens it without truncating, writes from its start and then sets its length (R17); a new file is made exclusively:"
            + Environment.NewLine + string.Join(Environment.NewLine, faults));
    }

    [Fact]
    public void A_file_is_swapped_over_or_deleted_on_a_server_only_by_the_code_that_keeps_it_safe()
    {
        string[] swappers = ["SafeSave.cs", "RemoteTree.cs", "SshNetLink.cs"];
        string[] deleters = ["SafeSave.cs", "RemoteTree.cs", "RemoteSide.cs", "SshNetLink.cs"];
        List<string> faults = [];
        foreach (string file in RemoteCode())
        {
            string name = Path.GetFileName(file);
            foreach ((int line, string code) in CodeOf(file))
            {
                if (Swapping().IsMatch(code) && !swappers.Contains(name))
                {
                    faults.Add($"{Path.GetRelativePath(Root, file)}:{line}: {code.Trim()}");
                }
                if (Deleting().IsMatch(code) && !deleters.Contains(name))
                {
                    faults.Add($"{Path.GetRelativePath(Root, file)}:{line}: {code.Trim()}");
                }
            }
        }
        Assert.True(faults.Count == 0,
            "SwapAsync replaces a file and DeleteAsync, DeleteFolderAsync remove one: only SafeSave, RemoteTree (RemoteSide, for its own temporary files) and the link itself may call them, so no new way to overwrite or delete is made unasked:"
            + Environment.NewLine + string.Join(Environment.NewLine, faults));
    }

    [Fact]
    public void The_transfer_sides_and_the_tree_are_covered_by_the_remote_path_rule()
    {
        string[] covered = [.. RemoteCode().Select(Path.GetFileName)!];

        Assert.Contains("RemoteSide.cs", covered);
        Assert.Contains("RemoteTree.cs", covered);
    }

    [GeneratedRegex("\"(?:[^\"\\\\]|\\\\.)*\"")]
    private static partial Regex Strings();

    [GeneratedRegex(@"(?<![\w.])(?:System\.IO\.)?(?:Path|Paths|File|Directory)\.")]
    private static partial Regex OnThisDisk();

    [GeneratedRegex(@"(?<!RemoteTree)\.SwapAsync\(")]
    private static partial Regex Swapping();

    [GeneratedRegex(@"(?<!RemoteTree)\.(?:DeleteAsync|DeleteFolderAsync)\(")]
    private static partial Regex Deleting();

    [GeneratedRegex(@"FileMode\.(?:Create|Truncate)\b|WriteAllBytes|WriteAllText|UploadFile|WriteAllLines")]
    private static partial Regex Emptying();
}
