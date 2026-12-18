using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What keeps a transfer from writing a local file any way but whole or not at all: in Core's <c>Transfers</c> nothing
/// copies, moves or replaces a file by itself, nothing opens a file for writing, and local bytes go through
/// <c>AtomicFile</c> alone (a download stopped half-way leaves nothing half-written).</summary>
public sealed partial class TransferRulesTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !Directory.Exists(Path.Combine(at, "src", "Nibbles.App")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    [Fact]
    public void Nothing_in_Transfers_writes_a_local_file_but_through_AtomicFile()
    {
        string folder = Path.Combine(Root, "src", "Nibbles.Core", "Transfers");
        string[] files = [.. Directory.EnumerateFiles(folder, "*.cs")];
        Assert.NotEmpty(files);
        List<string> faults = [];
        foreach (string file in files)
        {
            string[] lines = File.ReadAllLines(file);
            for (int at = 0; at < lines.Length; at++)
            {
                string line = Strings().Replace(lines[at], "\"\"");
                int comment = line.IndexOf("//", StringComparison.Ordinal);
                string code = comment >= 0 ? line[..comment] : line;
                if (Writing().IsMatch(code))
                {
                    faults.Add($"{Path.GetRelativePath(Root, file)}:{at + 1}: {code.Trim()}");
                }
            }
        }
        Assert.True(faults.Count == 0,
            "A local file is written through AtomicFile.WriteAsync alone (beside it, then swapped in), never by File.Copy, File.Move, File.Replace, FileMode.Create or a writing FileStream:"
            + Environment.NewLine + string.Join(Environment.NewLine, faults));
    }

    [GeneratedRegex("\"(?:[^\"\\\\]|\\\\.)*\"")]
    private static partial Regex Strings();

    [GeneratedRegex(@"File\.(?:Copy|Move|Replace|Create|OpenWrite|AppendAll|WriteAll)|FileMode\.(?:Create|CreateNew|Truncate|Append|OpenOrCreate)|FileAccess\.Write|FileAccess\.ReadWrite|\.OpenWrite\(|\.CreateText\(|StreamWriter")]
    private static partial Regex Writing();
}
