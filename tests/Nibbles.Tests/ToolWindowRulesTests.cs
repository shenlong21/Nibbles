using Xunit;

namespace Nibbles.Tests;

/// <summary>What holds for every tool window's header and menu, whoever builds the window.</summary>
public sealed class ToolWindowRulesTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        string? folder = AppContext.BaseDirectory;
        while (folder is not null && !File.Exists(Path.Combine(folder, "Nibbles.slnx")))
        {
            folder = Path.GetDirectoryName(folder);
        }
        return folder ?? throw new InvalidOperationException("The solution folder was not found.");
    }

    private static IEnumerable<string> Sources(string pattern) => Directory.EnumerateFiles(Path.Combine(Root, "src"), pattern, SearchOption.AllDirectories)
        .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    [Fact]
    public void OneMenuButtonForEveryWindow()
    {
        // The dots of an Options menu are the tool header's alone: a window has no menu button of its own.
        string[] allowed = ["ToolHeader.cs", "IconKeys.cs", "Icons.axaml"];
        List<string> found = [.. Sources("*.cs").Concat(Sources("*.axaml"))
            .Where(file => !allowed.Contains(Path.GetFileName(file)))
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => at.line.Contains("IconKeys.More", StringComparison.Ordinal) || at.line.Contains("Icon.More", StringComparison.Ordinal))
            .Select(at => $"{Path.GetRelativePath(Root, at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "A window's menu is its Options (ToolWindow.Options), opened from the header's ⋮" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }
}
