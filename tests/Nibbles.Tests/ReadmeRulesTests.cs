using System.Buffers.Binary;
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
        // app.js builds these names from the swatch and the heading's word; the palettes are the swatches.
        foreach (string built in new[] { "assets/images/opening/${look}-${view}.webp", "assets/images/themes/${look}-${size}.webp" })
        {
            Assert.True(Read("site/app.js").Contains(built, StringComparison.Ordinal),
                $"site/app.js builds the theme pictures' names: it no longer has '{built}', so change what this test expands");
        }
        string[] views = [.. Regex.Matches(Page, "data-view=\"(\\w+)\"").Select(match => $"opening/{{0}}-{match.Groups[1].Value}.webp")];
        IEnumerable<string> linked = SiteThemes.Looks(Root)
            .SelectMany(look => views.Concat(["themes/{0}-1x.webp", "themes/{0}-2x.webp"])
                .Select(name => name.Replace("{0}", $"{look.Slug}-{(look.Dark ? "dark" : "light")}", StringComparison.Ordinal)))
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
        Dictionary<string, long> sets = new() { ["opening/"] = 0, ["themes/"] = 0 };
        foreach (string file in Directory.EnumerateFiles(Images, "*", SearchOption.AllDirectories))
        {
            string name = Path.GetRelativePath(Images, file).Replace('\\', '/');
            long length = new FileInfo(file).Length;
            string set = name[..(name.IndexOf('/', StringComparison.Ordinal) + 1)];
            if (sets.ContainsKey(set))
            {
                sets[set] += length;
            }
            string kind = set + name[(name.LastIndexOfAny(['-', '/']) + 1)..];
            // The sizes the picture tests draw; the weights are limits a page can bear.
            ((int Width, int Height) size, long most) = kind switch
            {
                "opening/terminal.webp" or "opening/scripts.webp" or "opening/git.webp" or "opening/servers.webp" => ((1920, 1080), 200 * KB),
                "themes/1x.webp" => ((1040, 640), 80 * KB),
                "themes/2x.webp" => ((2080, 1280), 200 * KB),
                "2x.webp" => ((1840, 1120), 260 * KB),
                "film.gif" => ((920, 560), 3 * MB),
                "social.png" => ((1280, 640), 500 * KB),
                _ => ((0, 0), 0L),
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
            if (SizeOf(file) is var real && real != size)
            {
                wrong.Add($"{name} is {real.Width}x{real.Height}, not {size.Width}x{size.Height}");
            }
        }
        wrong.AddRange(sets.Where(set => set.Value > 8 * MB).Select(set => $"{set.Key} is {set.Value / KB} KB, over 8 MB"));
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
        const string MadeUp = "The servers and figures are made up.";
        Assert.True(Readme.Contains(MadeUp, StringComparison.Ordinal) && Page.Contains(MadeUp, StringComparison.Ordinal),
            $"Both say: {MadeUp}");

        // The README tells it in pictures and the site in a window to click: the same server, fault, fix and end.
        string told = Section(Readme, "One low disk");
        string shown = Text(Regex.Match(Page, "<section id=\"story\".*?</section>", RegexOptions.Singleline).Value);
        foreach (string fact in new[] { "web01's", "10.5% free", "/etc/logrotate.d", "nginx", "14 days", "compress", "Save with sudo…", "ommit" })
        {
            Assert.True(told.Contains(fact, StringComparison.Ordinal) && shown.Contains(fact, StringComparison.Ordinal),
                $"The low disk's story says '{fact}' in the README and on the site");
        }
    }

    [Fact]
    public void A_shared_link_shows_the_sites_heading()
    {
        string heading = Text(Regex.Match(Page, "<h1>(.*?)</h1>", RegexOptions.Singleline).Groups[1].Value);
        Assert.True(Read("tests/Nibbles.Tests/Window/ReadmePictures.cs").Contains($"Headline = \"{heading}\"", StringComparison.Ordinal),
            $"social.png is drawn with the site's heading, '{heading}': change Headline and take it again (scripts/pictures.ps1 -Filter The_social)");
    }

    [Fact]
    public void The_sentence_is_the_same_everywhere()
    {
        string sentence = Blocks(Readme)[1];
        // The site's heading has said what is in the window, so its first line keeps to what Nibbles is and for whom.
        string what = sentence[..sentence.IndexOf(':', StringComparison.Ordinal)];
        Assert.True(Page.Contains($"<p class=\"hero-sub\">{what}", StringComparison.Ordinal), $"The site's first line does not begin: {what}");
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
        Match processes = Require(compare, @"\| Memory[^|]*\|[^|]*in (\d+) process \|[^|]*in (\d+) processes", "the processes in its Memory row");
        Match installer = Require(compare, @"\| Windows installer \| (\d+) MiB \| (\d+) MiB", "its installer row");
        string ours = $@"Nibbles {Regex.Escape(names.Groups[1].Value)}\D*?{Regex.Escape(start.Groups[1].Value)} s\D*?{memory.Groups[1].Value} MB";
        string theirs = $@"VS Code {Regex.Escape(names.Groups[2].Value)}\D*?{Regex.Escape(start.Groups[2].Value)} s\D*?{memory.Groups[2].Value} MB";
        Assert.True(Regex.IsMatch(Readme, $"{ours}.*?{theirs}", RegexOptions.Singleline),
            "README.md gives each product's version, start and memory together, as docs/compare.md has them");
        // Any other start or memory figure would have no version of its own beside it.
        Assert.True(Regex.Count(Readme, @"\d s\b") == 2 && Regex.Count(Readme, @"\d MB\b") == 2, "README.md has a start or memory figure besides the two measured ones");

        // The site names the versions once, over the cards; each card has one measure, ours and theirs.
        string fast = Regex.Match(Page, "<section id=\"fast\".*?</section>", RegexOptions.Singleline).Value;
        Assert.Contains($"<p data-measured>Nibbles {names.Groups[1].Value} beside VS Code {names.Groups[2].Value}, ", fast, StringComparison.Ordinal);
        string[] cards = [.. Regex.Matches(fast, "<p class=\"big\"><strong>([^<]*)</strong>([^<]*)</p>.*?<p class=\"other\">VS Code: ([^<]*)</p>", RegexOptions.Singleline)
            .Select(card => $"{card.Groups[1].Value}{card.Groups[2].Value}".Trim() + " / " + card.Groups[3].Value)];
        Assert.Equal(
            [
                $"{start.Groups[1].Value} s / {start.Groups[2].Value} s",
                $"{memory.Groups[1].Value} MB / {memory.Groups[2].Value} MB",
                $"{processes.Groups[1].Value} / {processes.Groups[2].Value}",
                $"{installer.Groups[1].Value} MiB / {installer.Groups[2].Value} MiB",
            ], cards);
        Assert.False(Regex.IsMatch(Text(Page.Replace(fast, string.Empty, StringComparison.Ordinal)), @"\d (MB|MiB)\b"), "The site's measures stand in one part, under their versions");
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
    public void What_it_does_is_one_short_list_above_the_story()
    {
        string does = Section(Readme, "What it does");
        int things = Regex.Count(does, "^- \\*\\*", RegexOptions.Multiline);
        int cards = Regex.Count(Regex.Match(Page, "<section id=\"does\".*?</section>", RegexOptions.Singleline).Value, "<article class=\"card");
        Assert.True(things == cards, $"The README lists {things} things Nibbles does, the site shows {cards}");
        Assert.True(Readme.IndexOf("\n## What it does", StringComparison.Ordinal) < Readme.IndexOf("\n## One low disk", StringComparison.Ordinal),
            "What it does stands above the story");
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
