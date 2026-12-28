using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Nibbles.App.ServerFiles;
using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What holds the site to the app and to the owner's asks: its colours are the palettes' own and are read at WCAG AA
/// in every theme it offers; its parts, its pictures, its story, its theme picker and its version; nothing from another host,
/// nothing built, and nothing that moves unasked (docs/features/2026-12-26-readme-and-site.md).</summary>
public sealed partial class SiteRulesTests
{
    private static string Sheet => Path.Combine(Window.Repo.Root, "site", "themes.css");

    [Fact]
    public void The_colours_are_the_palettes_of_today()
    {
        string made = SiteThemes.Css(Window.Repo.Root);
        if (Environment.GetEnvironmentVariable("NIBBLES_SITE_THEMES") == "write")
        {
            AtomicFile.Write(Sheet, made);
        }
        Assert.True(File.Exists(Sheet) && File.ReadAllText(Sheet).ReplaceLineEndings("\n") == made,
            "site/themes.css is behind the palettes: run ./scripts/site-themes.ps1");
    }

    [Fact]
    public void Every_theme_reads_at_AA()
    {
        List<string> wrong = [];
        foreach (SiteThemes.Look look in SiteThemes.Looks(Window.Repo.Root))
        {
            void Hold(string over, string under, double least)
            {
                double contrast = look.Colours[over].Contrast(look.Colours[under]);
                if (contrast < least)
                {
                    wrong.Add($"{look.Name} {(look.Dark ? "dark" : "light")}: {over} on {under} is {contrast:0.00}, under {least}");
                }
            }
            foreach (string ground in SiteThemes.Grounds)
            {
                foreach (string word in SiteThemes.Read)
                {
                    Hold(word, ground, SiteThemes.Words);
                }
                Hold("mark", ground, SiteThemes.Marks);
                Hold("edge", ground, SiteThemes.Marks);
            }
            Hold("accent-text", "accent", SiteThemes.Words);
            Hold("accent-text", "accent-hover", SiteThemes.Words);
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    private static string Read(string path) => File.ReadAllText(Path.Combine(Window.Repo.Root, path)).ReplaceLineEndings("\n");

    private static string Page => Read("site/index.html");

    [Fact]
    public void The_page_has_its_parts_in_order()
    {
        string[] parts = [.. Regex.Matches(Page, "<section\\b(?:[^>]*?\\bid=\"(?<id>[^\"]*)\")?").Select(match => match.Groups["id"].Value)];
        Assert.Equal(["opening", "story", "does", "fast", "safe", "themes", "download", "news"], parts);
    }

    /// <summary>The first screen's window is the app's own picture at each thing the heading names, light and dark, and wide
    /// enough for its words to be read.</summary>
    [Fact]
    public void The_opening_shows_the_app_at_each_thing_its_heading_names()
    {
        string opening = Part("opening");
        string[] shown = [.. Regex.Matches(opening, "<(?:source|img) [^>]*assets/images/([\\w/-]+\\.webp)\"").Select(match => match.Groups[1].Value)];
        Assert.Equal(["opening/passenger-light-terminal.webp", "opening/passenger-dark-terminal.webp"], shown);
        Assert.Contains("width=\"1920\" height=\"1080\"", opening, StringComparison.Ordinal);

        string[] named = [.. Regex.Matches(opening, "<span data-view=\"(\\w+)\">").Select(match => match.Groups[1].Value)];
        Assert.Equal(["scripts", "terminal", "git", "servers"], named);
        string script = Read("site/app.js");
        string scenes = Read("tests/Nibbles.Tests/Window/ReadmePictures.cs");
        Assert.All(named, view =>
        {
            Assert.True(script.Contains($"\n    {view}: ", StringComparison.Ordinal), $"app.js says what the picture '{view}' shows");
            Assert.True(scenes.Contains($"{{name}}-{view}.png", StringComparison.Ordinal), $"No scene in ReadmePictures.cs takes '{view}'");
        });
    }

    /// <summary>The story is a small copy of the app that can be clicked: three steps of three moments, each with its scene, all of it
    /// in the page itself, so that it is read without a script too. What it shows of the server's file is the demo's file.</summary>
    [Fact]
    public void The_story_is_three_steps_of_three_moments()
    {
        string story = Part("story");
        string[] steps = [.. story.Split("role=\"tabpanel\"").Skip(1)];
        Assert.Equal(3, steps.Length);
        Assert.Equal(3, Regex.Count(story, "role=\"tab\""));
        Assert.All(steps, step => Assert.Equal((3, 3), (Regex.Count(step, "<li data-beat>"), Regex.Count(step, "<div class=\"scene\" data-scene>"))));
        Assert.Contains("data-playing", story, StringComparison.Ordinal);

        string file = Read("docs/demo/ops-scripts/web01/logrotate.d/nginx").Trim();
        Assert.Equal(file, Editor(steps[0]));
        Assert.Equal(file.Replace("rotate 52", "rotate 14\n    compress", StringComparison.Ordinal), Editor(steps[1]));

        // The words in a step's first editor, without its line numbers and notes.
        static string Editor(string step)
        {
            string editor = Regex.Match(step, "<div class=\"code mono edit\">(.*?)\n                </div>\n                <div class=\"bar\">", RegexOptions.Singleline).Groups[1].Value;
            IEnumerable<string> lines = Regex.Matches(editor, "<div(?: class=\"\\w+\")?><span class=\"ln\">\\d+</span>(.*?)</div>")
                .Select(line => Regex.Replace(Regex.Replace(line.Groups[1].Value, "<span class=\"line note\">.*?</span>", string.Empty), "<[^>]*>", string.Empty));
            return System.Net.WebUtility.HtmlDecode(string.Join('\n', lines));
        }
    }

    /// <summary>What the story's window quotes of the app and of the demo is what they say.</summary>
    [Fact]
    public void The_story_quotes_the_app_and_the_demo()
    {
        string story = System.Net.WebUtility.HtmlDecode(Regex.Replace(Part("story"), "<[^>]*>", string.Empty));
        const string Address = "admin@web01.example.test";
        foreach (string said in new[]
        {
            ServerFilesWords.SaveWithSudo, ServerFilesWords.SavedWithSudo("nginx"), ServerFilesWords.Connected(Address),
            $"You may not write nginx on {Address} (Permission denied). Your edits are kept.",
            $"Password for sudo on {Address} (the password of admin):",
        })
        {
            Assert.True(story.Contains(said, StringComparison.Ordinal), $"The story quotes the app: {said}");
        }
        string words = Read("src/Nibbles.App/ServerFiles/ServerFilesWords.cs");
        Assert.Contains("$\"You may not write {name} on {address} (Permission denied). Your edits are kept.\"", words, StringComparison.Ordinal);
        Assert.Contains("Password for sudo on {address} (the password of {user}):", words, StringComparison.Ordinal);

        using JsonDocument servers = JsonDocument.Parse(Read("docs/demo/ops-scripts/servers.json"));
        foreach (JsonElement server in servers.RootElement.GetProperty("servers").EnumerateArray())
        {
            foreach (JsonElement disk in server.GetProperty("disks").EnumerateArray())
            {
                double size = disk.GetProperty("sizeGB").GetDouble(), free = disk.GetProperty("freeGB").GetDouble();
                string row = string.Create(CultureInfo.InvariantCulture,
                    $"{Regex.Escape(server.GetProperty("name").GetString()!)} +{Regex.Escape(disk.GetProperty("mount").GetString()!)} +{size} +{free:0.00} +{Math.Round(100 * free / size, 1):0.00} ");
                Assert.True(Regex.IsMatch(story, row), $"The report in the story has the demo's figures: {row}");
            }
        }
    }

    /// <summary>The drawings of what was measured are to the scale their cards name, of the figures beside them.</summary>
    [Fact]
    public void The_measures_are_drawn_to_scale()
    {
        string[] cards = [.. Regex.Matches(Part("fast"), "<article class=\"card.*?</article>", RegexOptions.Singleline).Select(match => match.Value)];
        (double Ours, double Theirs) Said(int card)
        {
            Match said = Regex.Match(cards[card], "<strong>([\\d.,]+)</strong>.*?VS Code: ([\\d.,]+)", RegexOptions.Singleline);
            return (double.Parse(said.Groups[1].Value, CultureInfo.InvariantCulture), double.Parse(said.Groups[2].Value, CultureInfo.InvariantCulture));
        }
        double Percent(string text, string pattern) => double.Parse(Regex.Match(text, pattern).Groups[1].Value, CultureInfo.InvariantCulture);

        // The track is a second and a half long.
        string sheet = Read("site/styles.css");
        Assert.Equal(Said(0).Ours / 1.5 * 100, Percent(sheet, "\\.run\\.ours \\{ width: ([\\d.]+)%"), 0.1);
        Assert.Equal(Said(0).Theirs / 1.5 * 100, Percent(sheet, "\\.run\\.theirs \\{ width: ([\\d.]+)%"), 0.1);
        Assert.Equal(Said(0).Ours / 1.5 * 100, Percent(cards[0], "mini ours\" style=\"--at: ([\\d.]+)%"), 0.1);
        Assert.Equal(Said(0).Theirs / 1.5 * 100, Percent(cards[0], "mini theirs\" style=\"--at: ([\\d.]+)%"), 0.1);

        // A square is 10 MB, and Nibbles' stand among the whole of VS Code's.
        int ours = Regex.Count(Regex.Match(cards[1], "class=\"ours\" d=\"([^\"]*)").Groups[1].Value, "M");
        int rest = Regex.Count(Regex.Match(cards[1], "class=\"theirs\" d=\"([^\"]*)").Groups[1].Value, "M");
        Assert.Equal(((int)Math.Round(Said(1).Ours / 10), (int)Math.Round(Said(1).Theirs / 10)), (ours, ours + rest));

        // A box is a process.
        Assert.Equal(Said(2).Ours + Said(2).Theirs, Regex.Count(cards[2], "<rect "));

        // A bar is 10 MiB: VS Code's are drawn, and Nibbles' cover them as far as its own reach (a bar 8.4 wide, one each 11.4).
        double bars = Said(3).Ours / 10;
        Assert.Equal(Said(3).Theirs / 10, Regex.Count(Regex.Match(cards[3], "<g class=\"theirs\">.*?</g>").Value, "<rect "));
        Assert.Equal(Math.Floor(bars) * 11.4 + (bars - Math.Floor(bars)) * 8.4, Percent(cards[3], "<clipPath id=\"nine\"><rect width=\"([\\d.]+)\""), 1.0);
    }

    /// <summary>A card shows its point, drawn from the page's own parts, and the drawing is not read out twice.</summary>
    [Fact]
    public void Every_card_shows_its_point()
    {
        foreach ((string part, int count) in new[] { ("does", 6), ("fast", 4), ("safe", 4) })
        {
            string[] cards = [.. Regex.Matches(Part(part), "<article class=\"card.*?</article>", RegexOptions.Singleline).Select(match => match.Value)];
            Assert.True(cards.Length == count, $"'{part}' has {cards.Length} cards, not {count}");
            Assert.All(cards, card => Assert.Matches("class=\"(art|drawing)\" aria-hidden=\"true\"", card));
        }
        Match held = Regex.Match(Page, "<(canvas|iframe|object|embed|video)\\b");
        Assert.False(held.Success, $"The page draws with its own parts and shows the app in pictures: {held.Value}");
    }

    /// <summary>A style whose class nothing has is what an earlier page left behind.</summary>
    [Fact]
    public void Every_class_of_the_sheet_is_used()
    {
        string sheet = Regex.Replace(Read("site/styles.css"), @"/\*.*?\*/|\{[^{}]*\}", " ", RegexOptions.Singleline);
        string used = Page + Read("site/app.js") + Read("site/theme.js");
        string[] unused = [.. Regex.Matches(sheet, @"\.([a-zA-Z][\w-]*)").Select(match => match.Groups[1].Value).Distinct()
            .Where(name => !Regex.IsMatch(used, $@"(?<![\w-]){Regex.Escape(name)}(?![\w-])"))];
        Assert.True(unused.Length == 0, $"styles.css styles classes that nothing has: {string.Join(", ", unused)}");
    }

    /// <summary>On a phone the header's links wrap under the name, and the opening's windows take their width from the page's:
    /// either one at its desktop width runs past the edge (docs/features/2026-12-27-site-phone-scroll.md).</summary>
    [Fact]
    public void On_a_phone_the_header_wraps_and_the_openings_windows_fit()
    {
        string phone = Regex.Match(Read("site/styles.css"), @"@media \(max-width: 640px\) \{(?:[^{}]*\{[^{}]*\})*\s*\}").Value;
        Assert.Matches(@"\.top \{[^}]*flex-wrap: wrap", phone);
        Assert.Matches(@"\.top nav \{[^}]*flex-wrap: wrap", phone);
        Assert.Matches(@"\.piece \{[^}]*width: min\([^)]*%\)", phone);
    }

    /// <summary>The page is quiet, so that the app stands out in it: nothing in spaced capitals, no wash or glow of colour behind
    /// what is read, headings no bolder than they need, and spaces in steps of 4 px (docs/features/2026-12-28-site-unslop.md).</summary>
    [Fact]
    public void The_page_is_quiet_and_its_spaces_are_steps()
    {
        string sheet = Regex.Replace(Read("site/styles.css"), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        Match capitals = Regex.Match(sheet, @"text-transform\s*:\s*uppercase|font-variant[\w-]*\s*:[^;{}]*caps");
        Assert.False(capitals.Success, $"styles.css: '{capitals.Value}': a label is written as it is read");
        Match bold = Regex.Match(sheet, @"(?<![\w-])font(-weight)?\s*:[^;{}]*\b([789]00|bold(er)?)\b");
        Assert.False(bold.Success, $"styles.css: '{bold.Value}': a heading is at 600");

        // The dots of a drawn window and the line under the heading's word are drawn with a gradient, each of one colour.
        string[] drawn = ["radial-gradient(circle, var(--edge) 3px, transparent 3.5px)", "linear-gradient(var(--mark), var(--mark))"];
        string washed = drawn.Aggregate(sheet, (rest, each) => rest.Replace(each, string.Empty, StringComparison.Ordinal));
        Assert.DoesNotContain("gradient(", washed, StringComparison.Ordinal);
        // A shadow that falls nowhere and is blurred wide is a glow; a ring has no blur.
        string[] glows = [.. Regex.Matches(sheet, @"shadow\b[^;{}]*?(?<!\d(?:px|rem|em)? )(?<![\w.])0(?:px)? 0(?:px)? (?<blur>\d*\.?\d+)(?<unit>px|rem|em)")
            .Where(glow => double.Parse(glow.Groups["blur"].Value, CultureInfo.InvariantCulture) * (glow.Groups["unit"].Value == "px" ? 1 : 16) > 4).Select(glow => glow.Value)];
        Assert.True(glows.Length == 0, $"styles.css: a glow: {string.Join(", ", glows)}");

        // Two are no spaces of the page: a line's border taken from its padding, and what hides words from the eye.
        string spaced = sheet.Replace("calc(1rem - 3px)", string.Empty, StringComparison.Ordinal).Replace("margin: -1px", string.Empty, StringComparison.Ordinal);
        string[] odd = [.. Regex.Matches(spaced, @"(?<![\w-])(?:margin|padding|(?:row-|column-)?gap)[\w-]*\s*:[^;{}]*").SelectMany(space => Regex.Matches(space.Value, @"(?<size>\d*\.?\d+)(?<unit>px|rem)")
            .Where(step => double.Parse(step.Groups["size"].Value, CultureInfo.InvariantCulture) % (step.Groups["unit"].Value == "px" ? 4 : 0.25) != 0).Select(_ => space.Value.Trim()))];
        Assert.True(odd.Length == 0, $"styles.css: a space is a step of 4px or 0.25rem: {string.Join(", ", odd)}");
    }

    /// <summary>A label over a heading says what the heading does not, in ordinary letters, and a section's heading has no full stop.</summary>
    [Fact]
    public void Labels_and_headings_are_plain()
    {
        string[] labels = [.. Regex.Matches(Page, "<p class=\"eyebrow[^>]*>(.*?)</p>").Select(label => Regex.Replace(label.Groups[1].Value, "<span data-release>.*?</span>", "(version)"))];
        Assert.Equal(["One job, start to finish", "Latest · (version)", "Next up"], labels);

        string[] headings = [.. Regex.Matches(Page, "<h2[^>]*>(.*?)</h2>", RegexOptions.Singleline).Select(heading => Regex.Replace(heading.Groups[1].Value, "<[^>]*>", string.Empty).Trim())];
        Assert.NotEmpty(headings);
        Assert.All(headings, words => Assert.False(words.EndsWith('.') || !words.Any(char.IsLower), $"A section's heading is in ordinary letters, with no full stop: {words}"));
    }

    [Fact]
    public void Every_font_is_used()
    {
        string sheet = Read("site/styles.css");
        string[] unused = [.. Directory.EnumerateFiles(Path.Combine(Window.Repo.Root, "site", "assets", "fonts"), "*.woff2").Select(file => Path.GetFileName(file))
            .Where(name => !sheet.Contains($"assets/fonts/{name}", StringComparison.Ordinal))];
        Assert.True(unused.Length == 0, $"Fonts that styles.css does not name: {string.Join(", ", unused)}");
    }

    private static string Part(string id) => Regex.Match(Page, $"<section id=\"{id}\".*?</section>", RegexOptions.Singleline).Value;

    [Fact]
    public void The_picker_offers_the_palettes()
    {
        IReadOnlyList<(string Slug, Core.Theming.ThemePalette Palette)> palettes = SiteThemes.Palettes(Window.Repo.Root);
        string[] offered = [.. Regex.Matches(Page, "<label class=\"swatch\" data-theme=\"([^\"]*)\"[^>]*><input [^>]*value=\"([^\"]*)\" />([^<]*)</label>")
            .Select(match => $"{match.Groups[1].Value} {match.Groups[2].Value} {match.Groups[3].Value}")];
        Assert.Equal(palettes.Select(each => $"{each.Slug} {each.Slug} {each.Palette.Name}"), offered);
        string[] darkOnly = [.. Regex.Matches(Regex.Match(Read("site/theme.js"), @"darkOnly = new Set\(\[(.*?)\]\)").Groups[1].Value, "'([^']*)'")
            .Select(match => match.Groups[1].Value)];
        Assert.Equal(palettes.Where(each => each.Palette.Light is null).Select(each => each.Slug), darkOnly);
        // Each look has its pictures, and there are no others: ReadmeRulesTests, which holds every picture.
    }

    [Fact]
    public void Every_version_is_the_released_one_and_no_theme_count_is_written()
    {
        string released = Regex.Match(Read("CHANGELOG.md"), @"^## (\d+\.\d+\.\d+)[^\n]*\(\d{4}-\d{2}-\d{2}\)", RegexOptions.Multiline).Groups[1].Value;
        string[] written = [.. Regex.Matches(Page, "<span data-release>([^<]*)</span>").Select(match => match.Groups[1].Value)];
        Assert.True(written.Length > 0 && written.All(each => each == released),
            $"Every data-release says {released}, the newest dated heading of CHANGELOG.md, not {string.Join(", ", written)}");
        foreach (string part in new[] { "<header .*?</header>", "<section id=\"download\".*?</section>", "<section id=\"news\".*?</section>" })
        {
            Assert.True(Regex.Match(Page, part, RegexOptions.Singleline).Value.Contains("data-release", StringComparison.Ordinal), $"The version stands in {part}");
        }

        // A drawing's path has numbers that look like a version.
        string rest = Regex.Replace(Page, "<span data-release>[^<]*</span>|<path [^>]*>|<(\\w+)[^>]*\\bdata-measured\\b.*?</\\1>", string.Empty, RegexOptions.Singleline)
            + Read("site/app.js") + Read("site/theme.js");
        Match other = Regex.Match(rest, @"(?<![\d.])\d+\.\d+\.\d+(?![\d.])");
        Assert.False(other.Success, $"The site writes a version ({other.Value}) outside data-release and data-measured");

        foreach (string file in new[] { "README.md", "site/index.html", "site/app.js", "site/theme.js", "site/README.md" })
        {
            Match count = ThemeCount().Match(Read(file));
            Assert.False(count.Success, $"{file} counts the themes ('{count.Value}'): the picker is the count");
        }
    }

    [Fact]
    public void Nothing_comes_from_another_host_and_nothing_is_built()
    {
        List<string> wrong = [];
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Window.Repo.Root, "site"), "*", SearchOption.AllDirectories))
        {
            string name = Path.GetRelativePath(Window.Repo.Root, file);
            if (Path.GetExtension(file) is not (".html" or ".css" or ".js" or ".md" or ".svg" or ".png" or ".webp" or ".gif" or ".mp4" or ".woff2" or ".txt"))
            {
                wrong.Add($"{name}: the site is plain HTML, CSS and JavaScript, with no packages and no build file");
            }
            // A script has no business with an address at all: what it builds or fetches is the site's own.
            if (Path.GetExtension(file) is ".html" or ".css" or ".js" or ".svg"
                && (Path.GetExtension(file) == ".js" ? Address() : Loaded()).Match(File.ReadAllText(file)) is { Success: true } far)
            {
                wrong.Add($"{name} loads from another host: {far.Value}");
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Nothing_moves_unasked_and_the_sheet_has_no_colour_of_its_own()
    {
        string sheet = Regex.Replace(Read("site/styles.css"), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        string still = StillMotion().Replace(sheet, string.Empty);
        Match moving = Regex.Match(still, @"(?<![\w-])(transition|animation|scroll-behavior)[\w-]*\s*:");
        Assert.False(moving.Success, $"styles.css: '{moving.Value}' goes inside @media (prefers-reduced-motion: no-preference)");
        Match script = Regex.Match(Page + Read("site/app.js") + Read("site/theme.js"), @"\bautoplay\b|behavior:\s*'smooth'|\.animate\(");
        Assert.False(script.Success, $"The site moves only when asked: {script.Value}");

        foreach (Match declared in Regex.Matches(sheet, @"(?<=[{;]\s*)(?<name>[\w-]+)\s*:\s*(?<value>[^;{}]+)(?=[;}])"))
        {
            string value = declared.Groups["value"].Value;
            Assert.False(ColourWritten().IsMatch(value), $"styles.css writes a colour ({declared.Value}): take one of themes.css's");
            Assert.False(declared.Groups["name"].Value == "color" && Regex.IsMatch(value, @"var\(--accent\s*[,)]"),
                "styles.css: --accent is a ground, not held to read as words; use --link or --text");
        }
    }

    [GeneratedRegex(@"\b(\d+|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|(thir|four|fif|six|seven|eigh|nine)teen|(twenty|thirty)(-\w+)?)\s+((built-in|colour|more|other)\s+)?themes\b", RegexOptions.IgnoreCase)]
    private static partial Regex ThemeCount();

    // What a page fetches as it is read: not a link's href, which only leads away.
    [GeneratedRegex(@"(\bsrc(set)?|poster)\s*=\s*""[^""]*//|<link (?![^>]*rel=""canonical"")[^>]*href=""(https?:)?//|url\(\s*['""]?(https?:)?//|@import[^;]*//", RegexOptions.IgnoreCase)]
    private static partial Regex Loaded();

    [GeneratedRegex(@"['""`](https?:)?//[^'""`\s]*")]
    private static partial Regex Address();

    // The block and the rules inside it, one level deep.
    [GeneratedRegex(@"@media\s*\(prefers-reduced-motion:\s*no-preference\)\s*\{([^{}]*\{[^{}]*\})*\s*\}")]
    private static partial Regex StillMotion();

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b|\b(rgb|hsl)a?\(|\b(hwb|lab|lch|oklab|oklch)\(|(?<![\w-])(white|black|red|green|blue|gr[ae]y|yellow|orange|purple)(?![\w-])")]
    private static partial Regex ColourWritten();
}
