using System.Text.RegularExpressions;
using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What holds the site to the app and to the owner's asks: its colours are the palettes' own and are read at WCAG AA
/// in every theme it offers; its five parts, its pictures, its theme picker and its one version; nothing from another host,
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
    public void The_page_has_its_five_parts_in_order()
    {
        string[] parts = [.. Regex.Matches(Page, "<section\\b(?:[^>]*?\\bid=\"(?<id>[^\"]*)\")?").Select(match => match.Groups["id"].Value)];
        Assert.Equal(["opening", "story", "safe", "themes", "download"], parts);
    }

    [Fact]
    public void The_opening_picture_is_wide_enough_to_read()
    {
        string opening = Regex.Match(Page, "<section id=\"opening\".*?</section>", RegexOptions.Singleline).Value;
        string[] wide = [.. Regex.Matches(opening, "<(source|img) [^>]*1x\\.webp [^>]*>").Select(match => match.Value)];
        Assert.True(wide.Length == 2 && wide.All(tag => Regex.IsMatch(tag, "1x\\.webp 1280w, [^\"]*2x\\.webp 2560w\"")
            && Regex.IsMatch(tag, "sizes=\"[^\"]*\\b1280px")),
            "The opening's light and dark pictures offer 1280w and 2560w, and sizes offers 1280px");
    }

    /// <summary>The story shows the app, not a drawing of it, and each still is one a picture test takes.</summary>
    [Fact]
    public void The_story_is_pictures_of_the_app()
    {
        Match drawn = Regex.Match(Page, "<(canvas|iframe|svg|object|embed)\\b|class=\"[^\"]*\\b(mock|fake|titlebar|traffic)");
        Assert.False(drawn.Success, $"The site shows real pictures, not a drawn window: {drawn.Value}");
        string scenes = Read("tests/Nibbles.Tests/Window/ReadmePictures.cs");
        string story = Regex.Match(Page, "<section id=\"story\".*?</section>", RegexOptions.Singleline).Value;
        string[] stills = [.. Regex.Matches(story, @"assets/images/(\w+)-(?:1x|2x|phone)\.webp").Select(match => match.Groups[1].Value).Distinct()];
        Assert.Equal(5, stills.Length);
        Assert.All(stills, still => Assert.True(scenes.Contains($"\"{still}\"", StringComparison.Ordinal), $"No scene in ReadmePictures.cs takes '{still}'"));
    }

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
        // Each look has its three pictures, and there are no others: ReadmeRulesTests, which holds every picture.
    }

    [Fact]
    public void The_version_has_one_home_and_no_theme_count_is_written()
    {
        string released = Regex.Match(Read("CHANGELOG.md"), @"^## (\d+\.\d+\.\d+)[^\n]*\(\d{4}-\d{2}-\d{2}\)", RegexOptions.Multiline).Groups[1].Value;
        string[] written = [.. Regex.Matches(Page, "<span data-release>([^<]*)</span>").Select(match => match.Groups[1].Value)];
        Assert.True(written is [var one] && one == released, $"The page's one data-release says {released}, the newest dated heading of CHANGELOG.md");

        string rest = Regex.Replace(Page, "<span data-release>[^<]*</span>|<(\\w+)[^>]*\\bdata-measured\\b.*?</\\1>", string.Empty, RegexOptions.Singleline)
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
