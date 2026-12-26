using System.Buffers.Binary;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Nibbles.App;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What holds the README a stranger reads first and what it shares with the site: the pictures are there, linked,
/// of their size and small; both tell the same story in the same words; the numbers stand beside their versions; the demo
/// and the pages name nothing real; the first screen, the steps and the pages moved to docs keep their shape; the build is
/// not above the features; the issue forms are there, and no pull request template while none are taken
/// (docs/features/2026-12-26-readme-and-site.md).</summary>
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

    private static string Readme => Read("README.md");

    private static string Read(string path) => File.ReadAllText(Path.Combine(Root, path)).ReplaceLineEndings("\n");

    private static string Page => Read("site/index.html");

    /// <summary>The pages a reader is sent to from the README.</summary>
    private static readonly string[] Pages = ["docs/shortcuts.md", "docs/updates.md", "docs/compare.md"];

    /// <summary>One home for every picture, shown by the README and the site.</summary>
    private static string Images => Path.Combine(Root, "site", "assets", "images");

    private const long KB = 1024, MB = 1024 * KB;

    [Fact]
    public void Every_picture_linked_is_there_and_every_picture_there_is_linked()
    {
        const string Built = "assets/images/opening/${look}-${size}.webp";
        Assert.True(Read("site/app.js").Contains(Built, StringComparison.Ordinal),
            $"site/app.js builds the theme pictures' names: it no longer has '{Built}', so change what this test expands");
        // app.js builds these from the swatch's name; the palettes are the swatches.
        IEnumerable<string> linked = SiteThemes.Looks(Root)
            .SelectMany(look => new[] { "1x", "2x", "phone" }.Select(size => $"opening/{look.Slug}-{(look.Dark ? "dark" : "light")}-{size}.webp"))
            .Concat(Picture().Matches(Readme).Select(match => match.Groups["file"].Value))
            .Concat(SiteFile().Matches(Page).Select(match => match.Groups["file"].Value));
        string[] shown = [.. linked.Distinct(StringComparer.Ordinal)];
        string[] there = [.. Directory.EnumerateFiles(Images, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Images, file).Replace('\\', '/'))];

        string[] missing = [.. shown.Except(there, StringComparer.Ordinal)];
        string[] unlinked = [.. there.Except(shown, StringComparer.Ordinal)];
        Assert.True(missing.Length == 0, $"Shown, but not in site/assets/images: {string.Join(", ", missing)}");
        Assert.True(unlinked.Length == 0, $"In site/assets/images and shown by nothing, which only makes the repository larger: {string.Join(", ", unlinked)}");
    }

    [Fact]
    public void Pictures_have_their_fixed_size_and_stay_small()
    {
        List<string> wrong = [];
        long opening = 0;
        foreach (string file in Directory.EnumerateFiles(Images, "*", SearchOption.AllDirectories))
        {
            string name = Path.GetRelativePath(Images, file).Replace('\\', '/');
            long length = new FileInfo(file).Length;
            bool first = name.StartsWith("opening/", StringComparison.Ordinal);
            opening += first ? length : 0;
            string kind = name[(name.LastIndexOfAny(['-', '/']) + 1)..];
            // The sizes the picture tests draw; the weights are limits a page can bear, each opening picture its own.
            ((int Width, int Height)? size, long most) = (kind, first) switch
            {
                ("1x.webp", true) => (((int, int)?)(1280, 720), 500 * KB),
                ("2x.webp", true) => ((2560, 1440), 500 * KB),
                ("phone.webp", true) => ((1280, 1400), 500 * KB),
                ("1x.webp", false) => ((920, 560), 110 * KB),
                ("2x.webp", false) => ((1840, 1120), 260 * KB),
                ("phone.webp", false) => ((1280, 1120), 200 * KB),
                ("film.gif", false) => ((920, 560), 3 * MB),
                ("film.mp4", false) => (null, 3 * MB / 2),
                ("social.png", false) => ((1280, 640), 500 * KB),
                _ => (null, 0L),
            };
            if (most == 0)
            {
                wrong.Add($"{name} has no size here: add it with the test that draws it");
                continue;
            }
            if (length > most)
            {
                wrong.Add($"{name} is {length / KB} KB, over {most / KB} KB");
            }
            if (size is { } fixedSize && SizeOf(file) is var real && real != fixedSize)
            {
                wrong.Add($"{name} is {real.Width}x{real.Height}, not {fixedSize.Width}x{fixedSize.Height}");
            }
        }
        if (opening > 8 * MB)
        {
            wrong.Add($"opening/ is {opening / KB} KB, over 8 MB");
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    /// <summary>A picture's width and height from its header: PNG, GIF, or WebP in its three forms.</summary>
    private static (int Width, int Height) SizeOf(string file)
    {
        byte[] head = new byte[30];
        using (FileStream stream = File.OpenRead(file))
        {
            stream.ReadExactly(head);
        }
        int Little(int at, int bytes) => Enumerable.Range(0, bytes).Sum(i => head[at + i] << (8 * i));
        if (file.EndsWith(".png", StringComparison.Ordinal))
        {
            return (BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(20)));
        }
        if (file.EndsWith(".gif", StringComparison.Ordinal))
        {
            return (Little(6, 2), Little(8, 2));
        }
        return Encoding.ASCII.GetString(head, 12, 4) switch
        {
            "VP8 " => (Little(26, 2) & 0x3FFF, Little(28, 2) & 0x3FFF),
            "VP8L" => ((Little(21, 4) & 0x3FFF) + 1, ((Little(21, 4) >> 14) & 0x3FFF) + 1),
            "VP8X" => (Little(24, 3) + 1, Little(27, 3) + 1),
            _ => throw new InvalidDataException($"{file} is not a picture this test reads"),
        };
    }

    [Fact]
    public void The_README_and_the_site_tell_the_same_story()
    {
        const string MadeUp = "The app in these pictures is real. The servers and figures are made up.";
        Assert.True(Readme.Contains(MadeUp, StringComparison.Ordinal) && Page.Contains(MadeUp, StringComparison.Ordinal),
            $"Both say: {MadeUp}");

        Match[] told = [.. ReadmeStep().Matches(Section(Readme, "One low disk")).Cast<Match>()];
        Match[] shown = [.. SiteStep().Matches(Page).Cast<Match>()];
        Assert.True(told.Length == 5 && shown.Length == 5, $"Five steps in both: the README has {told.Length}, the site {shown.Length}");
        for (int i = 0; i < told.Length; i++)
        {
            string title = told[i].Groups["title"].Value;
            Assert.Equal((i + 1, title), (int.Parse(told[i].Groups["number"].Value, CultureInfo.InvariantCulture), shown[i].Groups["title"].Value));
            string mine = Picture().Match(told[i].Groups["body"].Value).Groups["file"].Value;
            // The third step is the film: the README shows it as a GIF, the site as a video over the save's still.
            string[] theirs = mine == "film.gif" ? ["assets/images/save-1x.webp", "assets/images/film.mp4"] : [$"assets/images/{mine.Replace("-2x", "-1x", StringComparison.Ordinal)}"];
            Assert.True(mine.Length > 0 && theirs.All(file => shown[i].Groups["body"].Value.Contains(file, StringComparison.Ordinal)),
                $"Step '{title}' shows {mine} in the README: the site's step shows {string.Join(" and ", theirs)}");
        }
    }

    [Fact]
    public void The_sentence_is_the_same_everywhere()
    {
        string sentence = Blocks(Readme)[1];
        string visible = Text(Page[Page.IndexOf("<body", StringComparison.Ordinal)..]);
        Assert.True(visible.Contains(sentence, StringComparison.Ordinal), $"The site's text does not say the README's sentence: {sentence}");
        foreach (string meta in new[] { "name=\"description\"", "property=\"og:description\"" })
        {
            Assert.True(Page.Contains($"{meta} content=\"{sentence}\"", StringComparison.Ordinal), $"The site's {meta} is not the README's sentence: {sentence}");
        }
    }

    [Fact]
    public void The_measured_numbers_stand_beside_their_versions()
    {
        string compare = Read("docs/compare.md");
        Match names = Require(compare, @"\| \| Nibbles (\d+\.\d+\.\d+) \| VS Code (\d+\.\d+\.\d+) \|", "the table's head");
        Match start = Require(compare, @"\| Start[^|]*\| ([\d.]+) s \| ([\d.]+) s \|", "its Start row");
        Match memory = Require(compare, @"\| Memory[^|]*\| ([\d,]+) MB[^|]*\| ([\d,]+) MB", "its Memory row");
        string ours = $@"Nibbles {Regex.Escape(names.Groups[1].Value)}\D*?{Regex.Escape(start.Groups[1].Value)} s\D*?{memory.Groups[1].Value} MB";
        string theirs = $@"VS Code {Regex.Escape(names.Groups[2].Value)}\D*?{Regex.Escape(start.Groups[2].Value)} s\D*?{memory.Groups[2].Value} MB";
        foreach ((string where, string text) in new[] { ("README.md", Readme), ("site/index.html", Text(Page)) })
        {
            Assert.True(Regex.IsMatch(text, $"{ours}.*?{theirs}", RegexOptions.Singleline),
                $"{where} gives each product's version, start and memory together, as docs/compare.md has them");
            // Any other start or memory figure would have no version of its own beside it. "10 s later" is when memory is read.
            string rest = text.Replace("10 s later", string.Empty, StringComparison.Ordinal);
            Assert.True(Regex.Count(rest, @"\d s\b") == 2 && Regex.Count(rest, @"\d MB\b") == 2,
                $"{where} has a start or memory figure besides the two measured ones");
        }
        Assert.Contains("](docs/compare.md)", Readme, StringComparison.Ordinal);
        Assert.Contains("docs/compare.md", Page, StringComparison.Ordinal);
    }

    [Fact]
    public void Other_tools_are_not_named()
    {
        foreach (string file in PublicText())
        {
            Match named = Regex.Match(Read(file), "Termius|WinSCP|PuTTY", RegexOptions.IgnoreCase);
            Assert.False(named.Success, $"{file} names {named.Value}: the owner asked that it is not named");
        }
    }

    /// <summary>The README, the pages it sends to, and the site's text.</summary>
    private static IEnumerable<string> PublicText() => new[] { "README.md" }.Concat(Pages)
        .Concat(Directory.EnumerateFiles(Path.Combine(Root, "site"), "*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file) is ".html" or ".js" or ".css" or ".md" or ".svg")
            .Select(file => Path.GetRelativePath(Root, file)));

    [Fact]
    public void The_demo_names_nothing_real()
    {
        List<string> wrong = [];
        // The hosts the public pages really lead to; the demo leads nowhere.
        string[] real = ["github.com", "shenlong21.github.io"];
        string[] demo = [.. Directory.EnumerateFiles(Path.Combine(Root, "docs", "demo"), "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Root, file))];
        foreach (string name in demo.Concat(PublicText()))
        {
            string text = File.ReadAllText(Path.Combine(Root, name));
            bool open = !demo.Contains(name);
            if (text.Contains(@"C:\Users\", StringComparison.OrdinalIgnoreCase))
            {
                wrong.Add($"{name} names a Windows user's folder");
            }
            foreach (Match home in HomeFolder().Matches(text).Where(match => match.Value != "/home/admin"))
            {
                wrong.Add($"{name} names {home.Value}");
            }
            foreach (Match host in HostName().Matches(text).Where(match => !match.Value.EndsWith(".example.test", StringComparison.OrdinalIgnoreCase)
                && !match.Value.EndsWith("example.invalid", StringComparison.OrdinalIgnoreCase)
                && !(open && (real.Contains(match.Value) || IsCode(text, match)))
                && !(match.Value == "www.w3.org" && name.EndsWith(".svg", StringComparison.Ordinal))))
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
    [InlineData("docs/shortcuts.md")]
    [InlineData("docs/updates.md")]
    [InlineData("docs/compare.md")]
    public void No_escape_is_written_as_words(string document)
    {
        string text = CodeSpan().Replace(CodeBlock().Replace(File.ReadAllText(Path.Combine(Root, document)), string.Empty), string.Empty);
        Assert.False(text.Contains(@"\n", StringComparison.Ordinal), $@"{document} shows a \n as two characters");
    }

    [Fact]
    public void Every_shortcut_of_the_app_is_on_the_shortcuts_page()
    {
        HashSet<string> told = [];
        foreach (Match row in Regex.Matches(Read("docs/shortcuts.md"), @"^\| (?<keys>.+?) \|", RegexOptions.Multiline))
        {
            foreach (string keys in row.Groups["keys"].Value.Split([" / ", " or "], StringSplitOptions.TrimEntries))
            {
                // "Ctrl+1 to 9" is nine keys.
                Match range = Regex.Match(keys, @"^(?<start>.*)(?<from>\d) to (?<to>\d)$");
                if (!range.Success)
                {
                    told.Add(keys);
                    continue;
                }
                for (char digit = range.Groups["from"].Value[0]; digit <= range.Groups["to"].Value[0]; digit++)
                {
                    told.Add(range.Groups["start"].Value + digit);
                }
            }
        }
        string[] missing = [.. typeof(Shortcuts).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => ((string)field.GetRawConstantValue()!).Split([" / ", " or ", ", "], StringSplitOptions.TrimEntries).Any(keys => !told.Contains(keys)))
            .Select(field => $"{field.Name} ({field.GetRawConstantValue()})")];
        Assert.True(missing.Length == 0, "docs/shortcuts.md lacks: " + string.Join(", ", missing));
    }

    [Fact]
    public void The_first_screen_is_the_name_the_sentence_a_picture_and_the_downloads()
    {
        string[] first = Blocks(Readme[..Readme.IndexOf("\n## ", StringComparison.Ordinal)]);
        const string Want = "above the first ## there are only: the name, the sentence, one picture, the download links";
        Assert.True(first.Length == 4, $"{Want}. There are {first.Length} blocks");
        Assert.True(first[0] == "# Nibbles" && !first[1].Contains('[', StringComparison.Ordinal) && !first[1].Contains('\n', StringComparison.Ordinal), Want);
        Assert.True(Picture().Match(first[2]).Value.Length == first[2].Length, Want);
        Assert.True(Regex.IsMatch(first[3], @"^\*\*Download:\*\*( (· )?\[[^\]]+\]\(https://github\.com/shenlong21/Nibbles/releases/latest/download/[^)]+\))+$"), Want);
    }

    [Fact]
    public void The_story_is_five_short_steps_with_a_picture_each()
    {
        Match[] steps = [.. ReadmeStep().Matches(Section(Readme, "One low disk")).Cast<Match>()];
        Assert.True(steps.Length == 5, $"The story is five '### N. ' steps, not {steps.Length}");
        foreach (Match step in steps)
        {
            string[] lines = [.. step.Groups["body"].Value.Split('\n', StringSplitOptions.RemoveEmptyEntries)];
            string[] words = [.. lines.Where(line => !line.StartsWith("![", StringComparison.Ordinal))];
            // As GitHub wraps them: about 110 letters to a line.
            int shown = words.Sum(line => (line.Length + 109) / 110);
            Assert.True(lines.Length - words.Length == 1 && shown <= 3,
                $"Step '{step.Groups["title"].Value}' has one picture and at most three lines of text: it has {lines.Length - words.Length} and {shown}");
        }
    }

    [Fact]
    public void What_moved_to_docs_is_linked_and_every_link_leads_to_a_file()
    {
        List<string> wrong = [.. Pages.Where(page => !Readme.Contains($"]({page})", StringComparison.Ordinal)).Select(page => $"README.md does not link {page}")];
        foreach (string document in Pages.Prepend("README.md"))
        {
            foreach (Match link in Link().Matches(CodeBlock().Replace(Read(document), string.Empty)))
            {
                string to = link.Groups["to"].Value.Split('#')[0];
                if (to.Length > 0 && !to.Contains(':', StringComparison.Ordinal)
                    && !Path.Exists(Path.Combine(Root, Path.GetDirectoryName(document)!, to)))
                {
                    wrong.Add($"{document} links {to}, which is not there");
                }
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
        Assert.False(Regex.IsMatch(Readme, @"^\|.*\b(Ctrl|Shift|Alt|F\d)", RegexOptions.Multiline), "The shortcut table belongs in docs/shortcuts.md");
    }

    [Fact]
    public void What_is_missing_is_one_short_list()
    {
        Assert.True(Regex.Count(Readme, "^## Not yet", RegexOptions.Multiline) == 1, "One '## Not yet' says what Nibbles does not do");
        string[] lines = Section(Readme, "Not yet").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.True(lines.Length is > 0 and <= 6 && lines.All(line => line.StartsWith("- ", StringComparison.Ordinal)),
            "'## Not yet' is a list of at most six things, one line each");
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

    /// <summary>A script's call (a regular expression's <c>.test(</c>) and a folder of the source (<c>src/Nibbles.App</c>)
    /// end as a host does.</summary>
    private static bool IsCode(string text, Match found) =>
        text.AsSpan(found.Index + found.Length).StartsWith("(") || text.AsSpan(0, found.Index).EndsWith("src/");

    private static Match Require(string text, string pattern, string what)
    {
        Match found = Regex.Match(text, pattern);
        Assert.True(found.Success, $"docs/compare.md's measured table has changed shape: {what} is not found");
        return found;
    }

    /// <summary>The blocks of a Markdown text, as blank lines part them.</summary>
    private static string[] Blocks(string markdown) =>
        markdown.ReplaceLineEndings("\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>What stands under the "## " heading that begins so, up to the next.</summary>
    private static string Section(string markdown, string heading) =>
        Regex.Match(markdown.ReplaceLineEndings("\n"), $@"^## {heading}[^\n]*\n(?<body>.*?)(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline)
            .Groups["body"].Value;

    /// <summary>A page's words without its tags.</summary>
    private static string Text(string html) => Regex.Replace(Regex.Replace(html, "<[^>]*>", string.Empty), @"\s+", " ");

    [GeneratedRegex(@"!\[[^\]]*\]\(site/assets/images/(?<file>[^)]+)\)")]
    private static partial Regex Picture();

    [GeneratedRegex(@"assets/images/(?<file>[\w./-]+\.\w+)")]
    private static partial Regex SiteFile();

    [GeneratedRegex(@"^### (?<number>\d)\. (?<title>[^\n]+)\n(?<body>.*?)(?=^### |\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex ReadmeStep();

    [GeneratedRegex(@"<li class=""step"">.*?<h3[^>]*>(?<title>[^<]+)</h3>(?<body>.*?)</li>", RegexOptions.Singleline)]
    private static partial Regex SiteStep();

    [GeneratedRegex(@"\]\((?<to>[^)\s]+)\)")]
    private static partial Regex Link();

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
