using System.Buffers.Binary;
using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What holds the README a stranger reads first: its pictures are there, linked, of their size and small; the demo
/// they are taken from names nothing real; no text is broken by an escape written as words; the pictures come before the
/// install; the build is not above the features; the issue forms are there, and no pull request template while none are
/// taken (docs/features/2026-12-16-readme-rework.md).</summary>
public sealed partial class ReadmeRulesTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !File.Exists(Path.Combine(at, "Nibbles.slnx")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    private static string Readme => File.ReadAllText(Path.Combine(Root, "README.md"));

    private static string Images => Path.Combine(Root, "docs", "images");

    /// <summary>Each picture's width and height, as the picture tests draw them.</summary>
    private static readonly Dictionary<string, (int Width, int Height)> Sizes = new()
    {
        ["hero.png"] = (1280, 800),
        ["problem-card.png"] = (1280, 800),
        ["git.png"] = (1280, 800),
        ["server-explorer.png"] = (1280, 800),
        ["markdown-preview.png"] = (1280, 800),
        ["themes.png"] = (1280, 800),
        ["social.png"] = (1280, 640),
    };

    private const long MostPng = 500 * 1024;
    private const long MostGif = 3 * 1024 * 1024;

    [Fact]
    public void Every_picture_linked_is_there_and_every_picture_there_is_linked()
    {
        string[] linked = [.. Picture().Matches(Readme).Select(match => match.Groups["file"].Value)];
        string[] there = [.. Directory.EnumerateFiles(Images).Select(Path.GetFileName).OfType<string>()];

        string[] missing = [.. linked.Where(file => !there.Contains(file, StringComparer.Ordinal))];
        // The social preview is set in GitHub's settings, not shown in the README.
        string[] unlinked = [.. there.Where(file => file != "social.png" && !linked.Contains(file, StringComparer.Ordinal))];
        Assert.True(missing.Length == 0, $"The README shows pictures that are not in docs/images: {string.Join(", ", missing)}");
        Assert.True(unlinked.Length == 0, $"Pictures in docs/images that nothing shows, which only make the repository larger: {string.Join(", ", unlinked)}");
    }

    [Fact]
    public void Pictures_have_their_fixed_size_and_stay_small()
    {
        List<string> wrong = [];
        foreach (string file in Directory.EnumerateFiles(Images))
        {
            string name = Path.GetFileName(file);
            long length = new FileInfo(file).Length;
            if (name.EndsWith(".gif", StringComparison.Ordinal))
            {
                if (length >= MostGif)
                {
                    wrong.Add($"{name} is {length / 1024} KB; a GIF over 3 MB is slow to show on GitHub");
                }
                continue;
            }
            if (!Sizes.TryGetValue(name, out (int Width, int Height) size))
            {
                wrong.Add($"{name} has no size here: add it to {nameof(Sizes)} with the test that draws it");
                continue;
            }
            byte[] head = new byte[24];
            using (FileStream stream = File.OpenRead(file))
            {
                stream.ReadExactly(head);
            }
            // A PNG's IHDR comes first: its width and height are the big-endian numbers at 16 and 20.
            (int width, int height) = (BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(20)));
            if ((width, height) != size)
            {
                wrong.Add($"{name} is {width}x{height}, not {size.Width}x{size.Height}");
            }
            if (length > MostPng)
            {
                wrong.Add($"{name} is {length / 1024} KB, over 500 KB");
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void The_demo_names_nothing_real()
    {
        List<string> wrong = [];
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Root, "docs", "demo"), "*", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(file);
            string name = Path.GetRelativePath(Root, file);
            if (text.Contains(@"C:\Users\", StringComparison.OrdinalIgnoreCase))
            {
                wrong.Add($"{name} names a Windows user's folder");
            }
            foreach (Match home in HomeFolder().Matches(text).Where(match => match.Value != "/home/admin"))
            {
                wrong.Add($"{name} names {home.Value}");
            }
            foreach (Match host in HostName().Matches(text).Where(match => !match.Value.EndsWith(".example.test", StringComparison.OrdinalIgnoreCase)
                && !match.Value.EndsWith("example.invalid", StringComparison.OrdinalIgnoreCase)))
            {
                wrong.Add($"{name} names {host.Value}: a made-up host is under example.test");
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    /// <summary>A line once showed "change\n  marks": an escape written into Markdown is printed as it is.</summary>
    [Theory]
    [InlineData("README.md")]
    [InlineData("CONTRIBUTING.md")]
    public void No_escape_is_written_as_words(string document)
    {
        string text = CodeSpan().Replace(CodeBlock().Replace(File.ReadAllText(Path.Combine(Root, document)), string.Empty), string.Empty);
        Assert.False(text.Contains(@"\n", StringComparison.Ordinal), $@"{document} shows a \n as two characters");
    }

    [Fact]
    public void The_first_picture_comes_before_the_install()
    {
        string readme = Readme;
        int picture = Picture().Match(readme).Index;
        int install = readme.IndexOf("\n## Install", StringComparison.Ordinal);
        Assert.True(install > 0 && Picture().IsMatch(readme) && picture < install, "A visitor sees the window before being asked to install it");
    }

    [Fact]
    public void Building_and_releasing_are_for_contributors_not_above_the_features()
    {
        string readme = Readme;
        Assert.DoesNotContain("dotnet run", readme, StringComparison.Ordinal);
        Assert.DoesNotContain("release.yml", readme, StringComparison.Ordinal);
        string contributing = File.ReadAllText(Path.Combine(Root, "CONTRIBUTING.md"));
        Assert.Contains("dotnet test Nibbles.slnx", contributing, StringComparison.Ordinal);
        Assert.Contains("release.yml", contributing, StringComparison.Ordinal);
    }

    [Fact]
    public void Issue_forms_are_there_and_no_pull_request_template_while_none_are_taken()
    {
        string forms = Path.Combine(Root, ".github", "ISSUE_TEMPLATE");
        string fault = File.ReadAllText(Path.Combine(forms, "fault.yml"));
        foreach (string asked in new[] { "id: version", "id: system", "id: steps", "id: result", "crash.log" })
        {
            Assert.Contains(asked, fault, StringComparison.Ordinal);
        }
        Assert.True(File.Exists(Path.Combine(forms, "wish.yml")));
        Assert.Contains("blank_issues_enabled: false", File.ReadAllText(Path.Combine(forms, "config.yml")), StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(Root, ".github", "pull_request_template.md")), "Pull requests are not taken yet (CONTRIBUTING.md)");
        Assert.DoesNotContain("discussions", Readme + File.ReadAllText(Path.Combine(Root, "CONTRIBUTING.md")), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The pictures lay the demo at <c>C:\ops-scripts</c> and clear it after: a folder of that name that a person
    /// keeps there must never be what they clear.</summary>
    [Fact]
    public void A_folder_the_pictures_did_not_make_is_never_theirs_to_delete()
    {
        string scratch = Directory.CreateTempSubdirectory("nibbles-demo-guard").FullName;
        try
        {
            string real = Directory.CreateDirectory(Path.Combine(scratch, "ops-scripts")).FullName;
            string laid = Directory.CreateDirectory(Path.Combine(scratch, "laid", "ops-scripts")).FullName;
            string record = Path.Combine(scratch, "demo-laid.txt");

            Assert.False(Window.Demo.IsLaid(real, record), "With no record, no folder is the pictures' own");
            File.WriteAllText(record, Window.Demo.Stamp(laid));
            Assert.True(Window.Demo.IsLaid(laid, record));
            Assert.False(Window.Demo.IsLaid(real, record), "A record of another folder does not make this one the pictures'");
        }
        finally
        {
            Directory.Delete(scratch, true);
        }
    }

    [GeneratedRegex(@"!\[[^\]]*\]\(docs/images/(?<file>[^)]+)\)")]
    private static partial Regex Picture();

    [GeneratedRegex(@"/home/[a-z0-9_-]+")]
    private static partial Regex HomeFolder();

    // A script's own names (servers.json, config.yaml) end as files do; a host ends as one of these. The country codes are
    // the ones a host of a team's is most often under.
    [GeneratedRegex(@"\b[a-z0-9-]+(\.[a-z0-9-]+)*\.(com|net|org|io|dev|app|cloud|ai|me|co|biz|info|eu|uk|us|de|fr|nl|in|au|ca|jp|local|lan|corp|internal|home|test|invalid)\b", RegexOptions.IgnoreCase)]
    private static partial Regex HostName();

    [GeneratedRegex(@"```.*?```", RegexOptions.Singleline)]
    private static partial Regex CodeBlock();

    [GeneratedRegex(@"`[^`\n]*`")]
    private static partial Regex CodeSpan();
}
