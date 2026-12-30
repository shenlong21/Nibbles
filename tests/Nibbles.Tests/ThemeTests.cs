using System.Text.RegularExpressions;
using Nibbles.Core.Theming;
using Xunit;

namespace Nibbles.Tests;

public partial class ThemeTests
{
    private static string Repo()
    {
        string? folder = AppContext.BaseDirectory;
        while (folder is not null && !File.Exists(Path.Combine(folder, "Nibbles.slnx")))
        {
            folder = Path.GetDirectoryName(folder);
        }
        return folder ?? throw new InvalidOperationException("The repository was not found.");
    }

    private static IEnumerable<(string File, ThemePalette ThemePalette)> BuiltIn() =>
        Directory.GetFiles(Path.Combine(Repo(), "src", "Nibbles.App", "Themes", "palettes"), "*.json")
            .Select(file => (file, ThemePalette.Parse(File.ReadAllText(file))));

    public static IEnumerable<object[]> Variants() =>
        BuiltIn().SelectMany(p => (p.ThemePalette.Light is null ? new[] { true } : [true, false]).Select(dark => new object[] { p.ThemePalette.Name, dark }));

    private static ThemeColours Colours(string name, bool dark, string? shape = null)
    {
        ThemePalette palette = BuiltIn().Single(p => p.ThemePalette.Name == name).ThemePalette;
        return ThemeBuilder.Build((dark ? palette.Dark : palette.Light)!, shape is null ? palette : palette with { Shape = shape }, dark);
    }

    /// <summary>A theme's colours with its tabs rounded and with them flat: Settings' Corners can give it either.</summary>
    private static IEnumerable<ThemeColours> BothForms(string name, bool dark) => new[] { "pill", "flat" }.Select(shape => Colours(name, dark, shape));

    [Fact]
    public void Colours_are_read_and_written_as_hex()
    {
        Assert.Equal(new Colour(255, 0x2F, 0x6B, 0xF2), Colour.Parse("#2F6BF2"));
        Assert.Equal("#802F6BF2", Colour.Parse("#802F6BF2").ToString());
        Assert.False(Colour.TryParse("blue", out _));
        Assert.False(Colour.TryParse("#12345", out _));
        Assert.Throws<FormatException>(() => Colour.Parse("#GGGGGG"));
    }

    [Fact]
    public void Contrast_follows_wcag()
    {
        Assert.Equal(21, Colour.Parse("#000000").Contrast(Colour.Parse("#FFFFFF")), 1);
        Assert.Equal(1, Colour.Parse("#777777").Contrast(Colour.Parse("#777777")), 3);
        // A grey on a dark ground, moved until it reads.
        Colour ground = Colour.Parse("#1E1F22");
        Colour read = Colour.Parse("#4B5059").Legible([ground], 4.6, dark: true);
        Assert.True(read.Contrast(ground) >= 4.6);
        Assert.True(read.Lightness > Colour.Parse("#4B5059").Lightness);
    }

    [Fact]
    public void Lightness_moves_with_hue_kept()
    {
        Colour blue = Colour.Parse("#2F6BF2");
        Assert.True(blue.Shift(0.1).Lightness > blue.Lightness);
        Assert.True(blue.Shift(-0.1).Lightness < blue.Lightness);
        Colour mixed = Colour.Parse("#000000").Mix(Colour.Parse("#FFFFFF"), 0.5);
        Assert.InRange(mixed.R, 80, 130);
    }

    [Fact]
    public void A_palette_that_is_wrong_says_what_is_wrong()
    {
        Assert.Contains("name", Assert.Throws<PaletteException>(() => ThemePalette.Parse("{}")).Message);
        Assert.Contains("dark", Assert.Throws<PaletteException>(() => ThemePalette.Parse("""{"name":"X"}""")).Message);
        Assert.Equal("The JSON is broken at line 1, column 13.", Assert.Throws<PaletteException>(() => ThemePalette.Parse("{\"name\": 1 }}")).Message);
        string text = File.ReadAllText(Path.Combine(Repo(), "src", "Nibbles.App", "Themes", "palettes", "dracula.json"));
        Assert.Contains("\"ground\"", Assert.Throws<PaletteException>(() => ThemePalette.Parse(text.Replace("\"ground\": \"#282A36\",", string.Empty))).Message);
        Assert.Contains("not a colour", Assert.Throws<PaletteException>(() => ThemePalette.Parse(text.Replace("\"ground\": \"#282A36\"", "\"ground\": \"grey\""))).Message);
        Assert.Contains("hue", Assert.Throws<PaletteException>(() => ThemePalette.Parse(text.Replace("\"keyword\": \"pink\"", "\"keyword\": \"mauve\""))).Message);
    }

    [Fact]
    public void The_built_in_palettes_are_there()
    {
        string[] names = [.. BuiltIn().Select(p => p.ThemePalette.Name).Order(StringComparer.Ordinal)];
        // Passenger's own, those it carries and those of its themes repository, and Dracula.
        Assert.Equal(
            ["Bonbon", "Cubicle", "Dracula", "Harbour", "High Contrast", "Ledger", "Moss", "Nightjar", "Orbit", "Passenger",
             "Phosphor", "Saffron", "Slate", "Sorbet"], names);
        // Slate's source, One Dark Pro, has no light theme.
        Assert.Equal(["Slate"], BuiltIn().Where(p => p.ThemePalette.Light is null).Select(p => p.ThemePalette.Name));
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Words_read_on_every_ground_they_sit_on(string name, bool dark)
    {
        foreach (ThemeColours t in BothForms(name, dark))
        {
            string[] grounds = ["PanelBrush", "FrameBrush", "EditorBrush", "FieldBrush", "PopupBrush", "ButtonBrush", "NoticeBrush"];
            foreach (string ground in grounds)
            {
                Assert.True(t.Solid("TextBrush").Contrast(t.Solid(ground)) >= 4.5, $"{name} {(dark ? "dark" : "light")}: text on {ground}");
                Assert.True(t.Solid("MutedBrush").Contrast(t.Solid(ground)) >= 4.5, $"{name} {(dark ? "dark" : "light")}: muted on {ground}");
            }
            Colour accent = t.Solid("AccentBrush");
            Assert.True(t.Solid("AccentTextBrush").Contrast(accent) >= 4.5, $"{name}: words on the accent");
            Assert.True(accent.Contrast(t.Solid("PanelBrush")) >= 3, $"{name}: the accent on the panel");
            Colour bar = t.Brushes["TitleBrush"].First;
            Assert.True(t.Solid("TitleTextBrush").Contrast(bar) >= 4.5, $"{name}: the title");
        }
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void The_stripes_rule_shows_against_the_stripe(string name, bool dark)
    {
        foreach (ThemeColours t in BothForms(name, dark))
        {
            // The stripe stands on the frame; the rule is the frame a little of the way to the text.
            double seen = t.Solid(BrushKeys.StripeRule).Contrast(t.Solid(BrushKeys.Frame));
            Assert.True(seen >= 1.3, $"{name} {(dark ? "dark" : "light")}: the rule against the stripe is {seen:0.00}:1");
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void High_contrast_reads_at_seven_to_one(bool dark)
    {
        ThemeColours t = Colours("High Contrast", dark);
        foreach (string ground in new[] { "PanelBrush", "FrameBrush", "EditorBrush", "FieldBrush", "PopupBrush", "ButtonBrush" })
        {
            foreach (string words in new[] { "TextBrush", "MutedBrush" })
            {
                double ratio = t.Solid(words).Contrast(t.Solid(ground));
                Assert.True(ratio >= 7, $"{words} on {ground} is {ratio:0.0}:1");
            }
        }
        Colour editor = t.Solid("EditorBrush");
        foreach ((string kind, Colour colour) in t.Syntax)
        {
            Assert.True(colour.Contrast(editor) >= 7, $"{kind} is {colour.Contrast(editor):0.0}:1");
        }
        Assert.True(t.Solid("FieldBorderBrush").Contrast(t.Solid("PanelBrush")) >= 3, "a field's edge");
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Code_reads_on_the_editor(string name, bool dark)
    {
        foreach (ThemeColours t in BothForms(name, dark))
        {
            Colour editor = t.Solid("EditorBrush");
            foreach ((string kind, Colour colour) in t.Syntax)
            {
                Assert.True(colour.Contrast(editor) >= 4.5, $"{name} {(dark ? "dark" : "light")}: {kind} on the editor is {colour.Contrast(editor):0.0}:1");
            }
            foreach (string key in new[] { "LineNumberBrush", "LineNumberCurrentBrush", "DiagnosticErrorBrush", "DiagnosticWarningBrush", "Syntax.Link" })
            {
                Assert.True(t.Solid(key).Contrast(editor) >= 4.5, $"{name}: {key} on the editor");
            }
            // A bookmark's ribbon is a mark, not words: the marks' ratio on the gutter.
            Assert.True(t.Solid(BrushKeys.Bookmark).Contrast(editor) >= (name == "High Contrast" ? 4.5 : 3), $"{name} {(dark ? "dark" : "light")}: a bookmark on the gutter");
            Assert.True(t.Solid("EditorTextBrush").Contrast(t.Solid("EditorSelectionBrush")) >= 4.5, $"{name}: text on a selection");
            Assert.True(t.Solid("EditorTextBrush").Contrast(t.Solid("LineBrush")) >= 4.5, $"{name}: text on the current line");
        }
    }

    /// <summary>The colours of Dracula's specification, which contrast may move by no more than the eye lets pass.</summary>
    [Fact]
    public void Dracula_by_day_is_Alucard()
    {
        ThemeColours t = Colours("Dracula", dark: false);
        Assert.Equal(Colour.Parse("#FFFBEB"), t.Solid(BrushKeys.Editor));
        Assert.Equal(Colour.Parse("#CFCFDE"), t.Solid(BrushKeys.EditorSelection));
        foreach ((string kind, string colour) in new[]
        {
            ("keyword", "#A3144D"), ("string", "#846E15"), ("number", "#644AC9"), ("type", "#036A96"), ("method", "#14710A"),
            ("comment", "#6C664B"), ("text", "#1F1F1F"),
        })
        {
            Colour asked = Colour.Parse(colour), made = t.Syntax[kind];
            Assert.True(Math.Abs(asked.R - made.R) <= 8 && Math.Abs(asked.G - made.G) <= 8 && Math.Abs(asked.B - made.B) <= 8, $"{kind} is {made}, not {asked}");
        }
    }

    /// <summary>What Passenger draws, by its own theme files and its reading of the VS Code themes, at its 7cdc69f: a few of
    /// each theme's marks, so that a change to how colours are worked out does not move them unseen.</summary>
    [Theory]
    [InlineData("Bonbon", true, BrushKeys.Bookmark, "#7FC4FA")]
    [InlineData("Bonbon", false, "Terminal.Ansi9", "#D14B59")]
    [InlineData("Saffron", true, BrushKeys.GitDeleted, "#A3A8B1")]
    [InlineData("Saffron", false, BrushKeys.TitleText, "#3D454C")]
    [InlineData("Cubicle", true, BrushKeys.TitleHover, "#293B5C")]
    [InlineData("High Contrast", true, BrushKeys.GitConflict, "#FFCDCA")]
    [InlineData("Passenger", true, "Terminal.Ansi3", "#A68A0D")]
    [InlineData("Passenger", false, BrushKeys.Run, "#0E8A5A")]
    [InlineData("Harbour", true, BrushKeys.LineNumberCurrent, "#F5C76E")]
    [InlineData("Harbour", false, BrushKeys.GitAdded, "#256B36")]
    [InlineData("Slate", true, BrushKeys.StripeSelectedIcon, "#D7DAE0")]
    [InlineData("Nightjar", true, BrushKeys.Selection, "#234D70")]
    [InlineData("Nightjar", false, BrushKeys.Editor, "#FBFBFB")]
    [InlineData("Dracula", true, BrushKeys.Panel, "#21222C")]
    public void A_themes_colour_is_Passengers(string name, bool dark, string brush, string theirs)
    {
        Colour asked = Colour.Parse(theirs), made = Colours(name, dark).Solid(brush);
        Assert.True(Math.Abs(asked.R - made.R) <= 6 && Math.Abs(asked.G - made.G) <= 6 && Math.Abs(asked.B - made.B) <= 6, $"{name}: {brush} is {made}, not {theirs}");
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Hints_and_what_is_marked_can_be_read(string name, bool dark)
    {
        foreach (ThemeColours t in BothForms(name, dark))
        {
            void Reads(string words, string ground, double least)
            {
                double seen = t.Solid(words).Contrast(t.Solid(ground));
                Assert.True(seen >= least, $"{name} {(dark ? "dark" : "light")}: {words} on {ground} is {seen:0.0}:1");
            }
            foreach (string state in new[] { string.Empty, "PointerOver", "Focused" })
            {
                Reads("TextControlPlaceholderForeground" + state, BrushKeys.Field, 4.5);
            }
            foreach (string mark in new[]
            {
                BrushKeys.Line, BrushKeys.EditorSelection, BrushKeys.EditorSearchMatch, BrushKeys.EditorSearchCurrent, BrushKeys.EditorBrace,
                BrushKeys.EditorUsageRead, BrushKeys.EditorUsageWrite, BrushKeys.DiffAdded, BrushKeys.DiffRemoved,
            })
            {
                Reads(BrushKeys.EditorText, mark, 4.5);
            }
            Reads(BrushKeys.Text, BrushKeys.TabActive, 4.5);
            Reads(BrushKeys.Text, BrushKeys.Selection, 4.5);
            Reads(BrushKeys.FileFolder, BrushKeys.Panel, 3);
            Reads(BrushKeys.GitModified, BrushKeys.Panel, 3);
            Reads(BrushKeys.StripeSelectedIcon, BrushKeys.StripeSelected, 3);
            Reads(BrushKeys.ChosenMark, BrushKeys.TabActive, 3);
        }
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void The_areas_of_the_window_are_told_apart(string name, bool dark)
    {
        foreach (ThemeColours t in BothForms(name, dark))
        {
            Colour editor = t.Solid("EditorBrush"), panel = t.Solid("PanelBrush"), title = t.Brushes["TitleBrush"].First;
            // The title bar is not the side panel's colour, and the side panel is not the editor's.
            Assert.True(Math.Abs(title.Cielab - panel.Cielab) >= 2.5 || title != panel, $"{name}: title bar and side panel");
            Assert.True(Math.Abs(panel.Cielab - editor.Cielab) >= 2.5, $"{name}: side panel and editor");
            Assert.NotEqual(title, panel);
        }
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Only_the_open_tab_and_its_mark_take_a_colour_from_the_shape(string name, bool dark)
    {
        ThemeColours own = Colours(name, dark);
        foreach (string shape in ThemePalette.Shapes)
        {
            ThemeColours other = Colours(name, dark, shape);
            string[] moved = [.. own.Brushes.Keys.Where(key => own.Brushes[key] != other.Brushes[key]).Except([BrushKeys.TabActive, BrushKeys.ChosenMark])];
            Assert.True(moved.Length == 0, $"{name} {(dark ? "dark" : "light")}: choosing {shape} corners recolours {string.Join(", ", moved)}");
            Assert.Equal(own.Syntax, other.Syntax);
            Assert.Equal(own.Scopes, other.Scopes);
        }
    }

    [Fact]
    public void Every_built_in_theme_but_the_first_names_its_shape_and_is_told_of_in_the_docs()
    {
        string docs = File.ReadAllText(Path.Combine(Repo(), "docs", "themes.md"));
        foreach ((string file, ThemePalette palette) in BuiltIn())
        {
            Assert.Contains(palette.Name, docs);
            if (palette.Name != "Passenger")
            {
                Assert.True(File.ReadAllText(file).Contains("\"shape\""), $"{palette.Name} names no shape");
            }
        }
    }

    [Fact]
    public void A_themes_layout_names_only_windows_there_are_and_its_pictures_are_carried()
    {
        string[] windows = [.. typeof(Nibbles.App.Docking.ToolWindowIds).GetFields().Select(field => (string)field.GetRawConstantValue()!)];
        string pictures = Path.Combine(Repo(), "src", "Nibbles.App", "Themes", "pictures");
        foreach ((_, ThemePalette palette) in BuiltIn())
        {
            foreach (string id in palette.Layout.Places.Keys.Concat(palette.Layout.Open))
            {
                Assert.Contains(id, windows);
            }
            foreach (ThemeBackground? background in new[] { palette.DarkBackground, palette.LightBackground })
            {
                if (background is not null)
                {
                    Assert.True(File.Exists(Path.Combine(pictures, background.Image)), $"{palette.Name}: {background.Image}");
                }
            }
        }
    }

    [Fact]
    public void The_docs_a_session_starts_from_are_there_and_the_rules_name_them()
    {
        string rules = File.ReadAllText(Path.Combine(Repo(), "CLAUDE.md"));
        foreach (string doc in new[] { "docs/working-agreement.md", "docs/STATUS.md", "docs/architecture.md", "docs/themes.md", "docs/look.md", "docs/passenger-decisions.md" })
        {
            Assert.True(File.Exists(Path.Combine(Repo(), doc)), doc);
        }
        Assert.Contains("docs/working-agreement.md", rules);
    }

    [Fact]
    public void Every_brush_the_window_uses_is_made_from_a_palette()
    {
        HashSet<string> made = [.. Colours("Passenger", true).Brushes.Keys];
        HashSet<string> used = [];
        foreach (string file in new[] { "Nibbles.App", "Nibbles.Ui", "Nibbles.Editor" }
            .SelectMany(project => Directory.GetFiles(Path.Combine(Repo(), "src", project), "*.*", SearchOption.AllDirectories))
            .Where(f => f.EndsWith(".axaml") || f.EndsWith(".cs"))
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)))
        {
            string text = File.ReadAllText(file);
            foreach (Match m in DynamicResource().Matches(text))
            {
                used.Add(m.Groups[1].Value);
            }
            if (file.EndsWith(".cs"))
            {
                foreach (Match m in BrushName().Matches(text))
                {
                    used.Add(m.Groups[1].Value);
                }
            }
        }
        // Resources that are not brushes of a palette.
        // PopupShadow and TabShadow are shadows made from the PopupShadowBrush and TabShadowBrush the palette gives.
        string[] others = ["CodeFont", "TabCorner", "TabInset", "TabHeight", "TabMarkSide", "PopupShadow", "TabShadow", "RowCorner", "RowInset"];
        string[] missing = [.. used.Where(key => !made.Contains(key) && !others.Contains(key)
            && !key.StartsWith("Radius.") && !key.StartsWith("Gap.") && !key.StartsWith("Size.") && !key.StartsWith("Inset.")
            && !key.StartsWith("Text.") && !key.StartsWith("Fade.") && !key.StartsWith("Hairline.") && !key.StartsWith("Popup.")
            && !key.StartsWith("Shadow.") && !key.StartsWith("Icon.") && !key.StartsWith("Glyph.") && !key.StartsWith("FileIcon"))
            .Order()];
        Assert.True(missing.Length == 0, "Used but made from no palette: " + string.Join(", ", missing));
    }

    [GeneratedRegex(@"DynamicResource\s+([A-Za-z][\w.]*)")]
    private static partial Regex DynamicResource();

    [GeneratedRegex("\"([A-Za-z][A-Za-z.]*(?:Brush))\"")]
    private static partial Regex BrushName();
}
