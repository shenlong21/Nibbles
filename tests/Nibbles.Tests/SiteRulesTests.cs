using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What holds the site to the app: its colours are the palettes' own and are read at WCAG AA in every theme it offers
/// (docs/features/2026-12-26-readme-and-site.md).</summary>
public sealed class SiteRulesTests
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
}
