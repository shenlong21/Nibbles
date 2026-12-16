using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Every copy the window makes goes through its one <c>CopyText</c>, which remembers it for Paste from History, so a
/// new copy cannot miss the history. What may put text on the clipboard another way is listed here, each with its reason.</summary>
public sealed partial class ClipboardRulesTests
{
    private static readonly string Root = FindRoot();

    /// <summary>The files that may write to the clipboard themselves: the one way (<c>CopyText</c>), a saved password (never
    /// remembered, cleared after 30 seconds), and About's report of the product's version (not a copy of the person's).</summary>
    private static readonly string[] Allowed =
    [
        Path.Combine("Shell", "MainWindow.ContextMenus.cs"),
        Path.Combine("Connections", "ConnectionsController.cs"),
        Path.Combine("About", "AboutWindow.cs"),
    ];

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !File.Exists(Path.Combine(at, "Nibbles.slnx")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    private static IEnumerable<string> AppFiles() =>
        Directory.EnumerateFiles(Path.Combine(Root, "src", "Nibbles.App"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    [GeneratedRegex(@"\.SetTextAsync\(|ClipboardText\s*\.\s*CopyAsync\(|SetDataObjectAsync\(")]
    private static partial Regex Writes();

    [Fact]
    public void Only_CopyText_and_the_listed_files_put_text_on_the_clipboard()
    {
        List<string> wrong = [];
        foreach (string file in AppFiles())
        {
            string relative = Path.GetRelativePath(Path.Combine(Root, "src", "Nibbles.App"), file);
            if (!Allowed.Contains(relative) && Writes().IsMatch(File.ReadAllText(file)))
            {
                wrong.Add(relative);
            }
        }
        Assert.True(wrong.Count == 0,
            $"These put text on the clipboard without going through MainWindow.CopyText, so Paste from History would not hold it: {string.Join(", ", wrong)}");
    }

    [Fact]
    public void A_password_copy_never_goes_through_the_windows_remembering_copy()
    {
        string secret = File.ReadAllText(Path.Combine(Root, "src", "Nibbles.App", "Connections", "ConnectionsController.cs"));
        Assert.DoesNotContain("CopyText(", secret, StringComparison.Ordinal);
        Assert.Contains("PrivateClipboard.Set(", secret, StringComparison.Ordinal);

        string window = File.ReadAllText(Path.Combine(Root, "src", "Nibbles.App", "Shell", "MainWindow.ContextMenus.cs"));
        Assert.Contains("pasteHistory.Remember(", window, StringComparison.Ordinal);
    }
}
