using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Every copy the window makes goes through its one <c>CopyText</c>, which remembers it for Paste from History, so a
/// new copy cannot miss the history. What may put text on the clipboard another way is listed here, each with its reason.</summary>
public sealed partial class ClipboardRulesTests
{
    private static readonly string Root = FindRoot();

    /// <summary>The projects whose code could put text on the clipboard.</summary>
    private static readonly string[] Projects = ["Nibbles.App", "Nibbles.Ui", "Nibbles.Editor", "Nibbles.Terminal"];

    /// <summary>The files that may write to the clipboard themselves, each with its reason. The window's <c>CopyText</c> is not
    /// here: it is allowed as that one method only (<see cref="CopyTextFile"/>).</summary>
    private static readonly (string File, string Why)[] Allowed =
    [
        (Path.Combine("Nibbles.App", "Connections", "ConnectionsController.cs"), "a saved password: never remembered, cleared after 30 seconds"),
        (Path.Combine("Nibbles.App", "About", "AboutWindow.cs"), "About's report of the product's version, not a copy of the person's"),
        (Path.Combine("Nibbles.Terminal", "TerminalView.cs"), "the terminal cannot take the App; it raises CopiedEvent, which the window remembers"),
    ];

    private static readonly string CopyTextFile = Path.Combine("Nibbles.App", "Shell", "MainWindow.ContextMenus.cs");

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !File.Exists(Path.Combine(at, "Nibbles.slnx")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    private static IEnumerable<string> SourceFiles() =>
        Projects.SelectMany(project => Directory.EnumerateFiles(Path.Combine(Root, "src", project), "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    [GeneratedRegex(@"\.SetTextAsync\(|ClipboardText\s*\.\s*CopyAsync\(|SetDataObjectAsync\(|\.SetDataAsync\(")]
    private static partial Regex Writes();

    /// <summary>The text of the <c>CopyText</c> method: from its declaration to the first closing brace at its own indent.</summary>
    private static string CopyTextMethod(string source)
    {
        int start = source.IndexOf("void CopyText(", StringComparison.Ordinal);
        Assert.True(start >= 0, "MainWindow's CopyText was not found");
        Match end = Regex.Match(source[start..], @"\r?\n    \}");
        Assert.True(end.Success, "the end of CopyText was not found");
        return source.Substring(start, end.Index + end.Length);
    }

    [Fact]
    public void Only_CopyText_and_the_listed_files_put_text_on_the_clipboard()
    {
        List<string> wrong = [];
        foreach (string file in SourceFiles())
        {
            string relative = Path.GetRelativePath(Path.Combine(Root, "src"), file);
            string source = File.ReadAllText(file);
            int writes = Writes().Count(source);
            if (writes == 0 || Allowed.Any(allowed => allowed.File == relative))
            {
                continue;
            }
            // The window's one copy method may write, and nothing else in its file.
            if (relative == CopyTextFile && Writes().Count(CopyTextMethod(source)) == writes)
            {
                continue;
            }
            wrong.Add(relative);
        }
        Assert.True(wrong.Count == 0,
            $"These put text on the clipboard without going through MainWindow.CopyText, so Paste from History would not hold it: {string.Join(", ", wrong)}");
    }

    [Fact]
    public void The_server_pages_Copy_Path_and_Copy_as_scp_go_through_the_hosts_CopyText()
    {
        string changes = File.ReadAllText(Path.Combine(Root, "src", "Nibbles.App", "ServerFiles", "ServerFilesController.Changes.cs"));
        string copy = changes[changes.IndexOf("private void CopyPaths(", StringComparison.Ordinal)..];
        copy = copy[..copy.IndexOf("// ---- new ----", StringComparison.Ordinal)];

        Assert.Contains("host.CopyText(", copy, StringComparison.Ordinal);
        Assert.Contains("RemotePath.ScpForm(", copy, StringComparison.Ordinal);
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.App", "ServerFiles"), "*.cs"))
        {
            Assert.False(Writes().IsMatch(File.ReadAllText(file)), $"{Path.GetFileName(file)} puts text on the clipboard itself: it asks the host's CopyText");
        }
    }

    [Fact]
    public void Every_listed_file_still_writes_and_says_why()
    {
        foreach ((string file, string why) in Allowed)
        {
            Assert.False(string.IsNullOrWhiteSpace(why), $"{file} is listed without its reason");
            Assert.True(Writes().IsMatch(File.ReadAllText(Path.Combine(Root, "src", file))), $"{file} no longer writes to the clipboard: take it off the list");
        }
    }

    [Fact]
    public void A_password_copy_never_goes_through_the_windows_remembering_copy()
    {
        string secret = File.ReadAllText(Path.Combine(Root, "src", "Nibbles.App", "Connections", "ConnectionsController.cs"));
        Assert.DoesNotContain("CopyText(", secret, StringComparison.Ordinal);
        Assert.Contains("PrivateClipboard.Set(", secret, StringComparison.Ordinal);

        string window = File.ReadAllText(Path.Combine(Root, "src", "Nibbles.App", "Shell", "MainWindow.ContextMenus.cs"));
        Assert.Contains("pasteHistory.Remember(", CopyTextMethod(window), StringComparison.Ordinal);
    }
}
