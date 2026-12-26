using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avalonia;
using Xunit;
using Nibbles.Ui;

namespace Nibbles.Tests;

/// <summary>The rules that keep the look from drifting: every spacing, size, radius, type size, fade and popup width is a
/// named token (src/Nibbles.Ui/Design), the XAML tokens say what the C# ones do, and nothing else writes a number of its
/// own where a token stands. A rule that fails says which file and line, and what to take instead.</summary>
public sealed partial class DesignRulesTests
{
    private static readonly string Root = FindRoot();

    private static readonly (Type Class, string Prefix)[] Tokens =
    [
        (typeof(Gaps), "Gap"),
        (typeof(Hairlines), "Hairline"),
        (typeof(Radii), "Radius"),
        (typeof(Sizes), "Size"),
        (typeof(TextSizes), "Text"),
        (typeof(Fades), "Fade"),
        (typeof(Insets), "Inset"),
        (typeof(PopupFrame), "Popup"),
    ];

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !Directory.Exists(Path.Combine(at, "src", "Nibbles.App")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    private static string AppFolder => Path.Combine(Root, "src", "Nibbles.App");

    /// <summary>The design system's project: the tokens and the shared controls.</summary>
    private static string UiFolder => Path.Combine(Root, "src", "Nibbles.Ui");

    /// <summary>The editor's project, held to the same tokens.</summary>
    private static string EditorFolder => Path.Combine(Root, "src", "Nibbles.Editor");

    private static IEnumerable<string> Files(string pattern) =>
        new[] { AppFolder, UiFolder, EditorFolder }.SelectMany(folder => Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    /// <summary>A dialog shown by hand throws where its window has closed meanwhile, on a path nothing catches.</summary>
    [Fact]
    public void Every_dialog_is_shown_through_Dialogs()
    {
        List<string> wrong = [.. Files("*.cs")
            .Where(file => Path.GetFileName(file) != "Dialogs.cs" && File.ReadAllText(file).Contains(".ShowDialog", StringComparison.Ordinal))
            .Select(Short)];
        Assert.True(wrong.Count == 0, "Show it with Dialogs.ShowAsync: " + string.Join(", ", wrong));
    }

    private static string Short(string file) => Path.GetRelativePath(Root, file);

    /// <summary>Every token of the C# classes, by the name XAML knows it as, with its value as text.</summary>
    private static Dictionary<string, string> CodeTokens()
    {
        Dictionary<string, string> found = [];
        foreach ((Type type, string prefix) in Tokens)
        {
            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                object? value = field.GetValue(null);
                string? text = value switch
                {
                    double number => number.ToString("R", CultureInfo.InvariantCulture),
                    Thickness thickness => thickness.ToString(),
                    CornerRadius radius => radius.ToString(),
                    _ => null,
                };
                if (text is not null)
                {
                    found[$"{prefix}.{field.Name}"] = Normal(text);
                }
            }
        }
        return found;
    }

    private static Dictionary<string, string> XamlTokens()
    {
        XDocument tokens = XDocument.Load(Path.Combine(UiFolder, "Design", "Tokens.axaml"));
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        return tokens.Root!.Elements().Where(e => e.Attribute(x + "Key") is not null && e.Name.LocalName is "Double" or "Thickness" or "CornerRadius")
            .ToDictionary(e => e.Attribute(x + "Key")!.Value, e => Normal(e.Value));
    }

    /// <summary>A value as numbers only, so "12,6", "12, 6" and Avalonia's own "12,6" agree; one number for a uniform one.</summary>
    private static string Normal(string value)
    {
        double[] numbers = [.. value.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(part => double.Parse(part, CultureInfo.InvariantCulture))];
        if (numbers.Length == 2)
        {
            numbers = [numbers[0], numbers[1], numbers[0], numbers[1]];
        }
        if (numbers.Length > 1 && numbers.All(n => n == numbers[0]))
        {
            numbers = [numbers[0]];
        }
        return string.Join(",", numbers.Select(n => n.ToString("R", CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void XamlAndCodeTokensAreTheSame()
    {
        Dictionary<string, string> code = CodeTokens();
        Dictionary<string, string> xaml = XamlTokens();
        List<string> wrong = [];
        wrong.AddRange(code.Keys.Except(xaml.Keys).Select(key => $"{key} is in code, not in Tokens.axaml"));
        wrong.AddRange(xaml.Keys.Except(code.Keys).Select(key => $"{key} is in Tokens.axaml, not in code"));
        wrong.AddRange(code.Where(pair => xaml.TryGetValue(pair.Key, out string? other) && other != pair.Value)
            .Select(pair => $"{pair.Key} is {pair.Value} in code and {xaml[pair.Key]} in Tokens.axaml"));
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void EveryGapIsOneOfTheScale()
    {
        double[] steps = [.. typeof(Gaps).GetFields().Select(field => (double)field.GetValue(null)!)];
        Assert.Equal(steps.OrderBy(step => step), steps);
        Assert.Equal(steps.Length, steps.Distinct().Count());
    }

    [Fact]
    public void ThePopupWidthsAreInTheScaleAndOneOrderOfWidth()
    {
        Assert.Equal(PopupFrame.Widths.OrderBy(width => width), PopupFrame.Widths);
        Assert.Equal(PopupFrame.Narrow, PopupFrame.Fitting(1));
        Assert.Equal(PopupFrame.Wide, PopupFrame.Fitting(PopupFrame.Widest * 2));
    }

    // ---- C# --------------------------------------------------------------------------------------------------------

    private static readonly Regex Sizing = SizingPattern();
    private static readonly Regex Shaped = ShapedPattern();
    private static readonly Regex Number = NumberPattern();
    private static readonly Regex Quoted = QuotedPattern();

    [GeneratedRegex(@"\b(Spacing|FontSize|Width|Height|MinWidth|MinHeight|MaxWidth|MaxHeight|LineHeight|StrokeThickness|Opacity)\s*=(?!=)\s*(?<value>[^;,}]*)")]
    private static partial Regex SizingPattern();

    [GeneratedRegex(@"(?:\bnew\s+(?:Avalonia\.)?(?:Thickness|CornerRadius|GridLength)|\bGridLength\s+\w+\s*=\s*new)\s*\((?<value>.*)")]
    private static partial Regex ShapedPattern();

    [GeneratedRegex(@"(?<![\w.#])\d+(?:\.\d+)?(?![\w])")]
    private static partial Regex NumberPattern();

    [GeneratedRegex("\"(?:[^\"\\\\]|\\\\.)*\"|'(?:[^'\\\\]|\\\\.)'")]
    private static partial Regex QuotedPattern();

    /// <summary>A line of code without its comment and its strings, which hold no layout.</summary>
    private static string Code(string line)
    {
        string bare = Quoted.Replace(line, "\"\"");
        int comment = bare.IndexOf("//", StringComparison.Ordinal);
        return comment >= 0 ? bare[..comment] : bare;
    }

    private static IEnumerable<string> Hardcoded(string file)
    {
        string[] lines = File.ReadAllLines(file);
        for (int i = 0; i < lines.Length; i++)
        {
            string code = Code(lines[i]);
            if (lines[i].Contains("design-rule: drawn", StringComparison.Ordinal))
            {
                continue;
            }
            foreach (Match match in Sizing.Matches(code))
            {
                bool fade = match.Groups[1].Value == "Opacity";
                string value = match.Groups["value"].Value;
                if (Number.Matches(value).Any(n => n.Value != "0" && !(fade && n.Value == "1")))
                {
                    yield return $"{Short(file)}:{i + 1}: {match.Value.Trim()}";
                }
            }
            foreach (Match match in Shaped.Matches(code))
            {
                if (Number.Matches(match.Groups["value"].Value).Any(n => n.Value != "0"))
                {
                    yield return $"{Short(file)}:{i + 1}: {match.Value.Trim()}";
                }
            }
        }
    }

    [Fact]
    public void CodeWritesNoNumberOfItsOwnWhereATokenStands()
    {
        string design = Path.Combine(UiFolder, "Design") + Path.DirectorySeparatorChar;
        List<string> found = [.. Files("*.cs").Where(file => !file.StartsWith(design, StringComparison.Ordinal)).SelectMany(Hardcoded)];
        Assert.True(found.Count == 0,
            "Take a step of Gaps, Sizes, Radii, TextSizes, Fades, Hairlines, Insets or PopupFrame (src/Nibbles.Ui/Design), "
            + "or mark a line that draws by pixels with // design-rule: drawn" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void WordsTakeTheirRoleByClass()
    {
        List<string> found = [];
        foreach (string file in Files("*.cs"))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                string code = Code(lines[i]);
                if (code.Contains("TextBlock", StringComparison.Ordinal) && HandSetWords.IsMatch(code))
                {
                    found.Add($"{Short(file)}:{i + 1}: {lines[i].Trim()}");
                }
            }
        }
        Assert.True(found.Count == 0,
            "Give the words a role's class (StyleClasses.Caption, Small, Muted, Strong, PaneTitle, Code) or a Tags maker, "
            + "not a size, weight or grey of their own" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void BadgesAreMadeOnlyByTags()
    {
        string[] classes = ["StyleClasses.CountBadge", "StyleClasses.Initials", "StyleClasses.BadgeText", "StyleClasses.KeyChip", "StyleClasses.WordChip"];
        List<string> found = [.. Files("*.cs")
            .Where(file => Path.GetFileName(file) != "Tags.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => classes.Any(name => at.line.Contains(name, StringComparison.Ordinal)))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "Make a badge with Tags.Count, Tags.Initials, Tags.Key or Tags.Word" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void SearchFieldsAreMadeOnlyBySearchBox()
    {
        List<string> found = [.. Files("*.cs").Concat(Files("*.axaml"))
            .Where(file => Path.GetFileName(file) != "SearchBox.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => at.line.Contains("InnerLeftContent", StringComparison.Ordinal) || at.line.Contains("StyleClasses.Search", StringComparison.Ordinal))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "Make a search field with SearchBox.Of or SearchBox.InPopup" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void ListsHearClicksOnlyThroughListKeys()
    {
        List<string> found = [.. Files("*.cs")
            .Where(file => Path.GetFileName(file) != "ListKeys.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => at.line.Contains(".Tapped +=", StringComparison.Ordinal) || at.line.Contains(".DoubleTapped +=", StringComparison.Ordinal))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "Give a list its clicks and keys with ListKeys.Act" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void MenuItemsAreMadeOnlyByListMenus()
    {
        List<string> found = [.. Files("*.cs")
            .Where(file => Path.GetFileName(file) != "ListMenus.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => MenuItemMade.IsMatch(at.line) || at.line.Contains('\u2713', StringComparison.Ordinal))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "Make a menu's item with ListMenus or MenuChoice (a tick is their style's)" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void IconButtonsAreMadeOnlyByToolButtons()
    {
        List<string> found = [.. Files("*.cs").Concat(Files("*.axaml"))
            .Where(file => Path.GetFileName(file) != "ToolButtons.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => IconButtonMade.IsMatch(at.line))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "Make an icon button with ToolButtons.Of, Glyph, Small or Give (ActionButtons for a command's)"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void TipsAreSetOnlyByTips()
    {
        List<string> found = [.. Files("*.cs")
            .Where(file => Path.GetFileName(file) != "Tips.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => at.line.Contains("ToolTip.SetTip", StringComparison.Ordinal))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "Set a tip with Tips.Set (a control that acts, with its keys) or Tips.Text (words about a thing)"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void BarsAreMadeOnlyByToolbarRow()
    {
        List<string> found = [.. Files("*.cs").Concat(Files("*.axaml"))
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => BarMade.IsMatch(at.line))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        string window = File.ReadAllText(Files("MainWindow.axaml").Single());
        if (!TitleBarRow().IsMatch(window))
        {
            found.Add("MainWindow.axaml: the title bar's row is not a ui:ToolbarRow");
        }
        Assert.True(found.Count == 0, "Lay out a bar (the title bar, a header) as a ToolbarRow of ShrinkingRows, so its parts give way in turn"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void StatusItemsAreDeclaredOnlyByStatusBar()
    {
        List<string> found = [.. Files("*.cs").Concat(Files("*.axaml"))
            .Where(file => Path.GetFileName(file) != "StatusItem.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => StatusItemMade().IsMatch(at.line))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "Declare a status bar's item with StatusBar.Add, in the order it stands"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [GeneratedRegex(@"StyleClasses\.Status\b|Classes=""[^""]*\bstatus\b[^""]*""|<ui:StatusItem\b")]
    private static partial Regex StatusItemMade();

    [Fact]
    public void ToolWindowTabsAreMadeOnlyByPanelTabs()
    {
        List<string> found = [.. Files("*.cs").Concat(Files("*.axaml"))
            .Where(file => Path.GetFileName(file) != "PanelTabs.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => TabMade().IsMatch(at.line))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "A tool window's tabs are a PanelTabs (an editor's are the tab bar's), so every tab looks and answers alike"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [GeneratedRegex(@"StyleClasses\.PanelTab\b|Classes=""[^""]*\bpanelTab\b[^""]*""|\bTabControl\b|\bTabItem\b")]
    private static partial Regex TabMade();

    [Fact]
    public void EveryButtonCentresItsContent()
    {
        // The theme leaves a button's words at its top when it is taller than they are; the design's base style centres
        // them for every kind of button at once.
        string styles = File.ReadAllText(Path.Combine(UiFolder, "Styles.axaml"));
        Assert.Matches(new Regex(@"<Style Selector="":is\(Button\)"">\s*<Setter Property=""VerticalContentAlignment"" Value=""Center"" />"), styles);
    }

    [Fact]
    public void ToolWindowsAreDeclaredAndPlacedOnlyThroughTheToolHost()
    {
        string docking = $"{Path.DirectorySeparatorChar}Docking{Path.DirectorySeparatorChar}";
        List<string> found = [.. Files("*.cs")
            .Where(file => !file.Contains(docking) && Path.GetFileName(file) != "MainWindow.ToolWindows.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => ToolWindowPlaced().IsMatch(at.line))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "Declare a tool window in MainWindow.ToolWindows.cs and let the ToolHost show, place and size it"
            + " (tools.Toggle, Show, Place, ShowSide, BottomHeight), never its stripe, panel, splitter or rows by hand"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    /// <summary>A tool window made, or the stripe, a panel, the bottom splitter or the rows and column they stand in touched.</summary>
    [GeneratedRegex(@"new ToolWindow\(|(?<![.\w])(SidePanel|RightPanel|BottomPanel|BottomSplitter|RightSplitter|Stripe|RightStripe)\.|\bWork\.RowDefinitions|\bBody\.ColumnDefinitions\[1\]")]
    private static partial Regex ToolWindowPlaced();

    [Fact]
    public void ExtensionsAreReadOnlyByLanguages()
    {
        List<string> found = [.. Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && Path.GetFileName(file) != "Languages.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => ExtensionRead().IsMatch(at.line))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, "What a kind of file is, is said once, in Core's Languages: ask Languages.Of(path), add a language there"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void EveryLanguageHasAnIconAColourAndAServerThatExist()
    {
        string icons = File.ReadAllText(Path.Combine(UiFolder, "Icons.axaml"));
        string[] hues = ["blue", "cyan", "green", "yellow", "red", "purple", "grey"];
        foreach (Core.Files.Language language in Core.Files.Languages.All)
        {
            Assert.True(icons.Contains($"x:Key=\"FileIcon.{language.Icon}\"", StringComparison.Ordinal), $"{language.Id}: no FileIcon.{language.Icon} in Icons.axaml");
            Assert.Contains(language.Tint, hues);
            Assert.True(language.Server is null || Core.Lsp.LspServers.All.Any(kind => kind.Id == language.Server), $"{language.Id}: no server {language.Server}");
        }
    }

    [GeneratedRegex(@"GetExtension\(|""\.[a-z0-9]{1,8}""\s+(or|=>)\s")]
    private static partial Regex ExtensionRead();

    /// <summary>A grammar loaded by whoever colours something is loaded again each time: for shell scripts a third of a
    /// second, which made them jerk as they were scrolled.</summary>
    [Fact]
    public void A_grammar_is_loaded_in_one_place() =>
        Outside("Take a grammar from Colouring/Grammars, which loads each once.", GrammarLoaded(), "Grammars.cs");

    [GeneratedRegex(@"\bLoadGrammar\(")]
    private static partial Regex GrammarLoaded();

    private static readonly Regex IconButtonMade = IconButtonMadePattern();

    private static readonly Regex BarMade = BarMadePattern();

    [GeneratedRegex(@"(new\s+(DockPanel|StackPanel|Grid)|(DockPanel|StackPanel|Grid)\s+\w+\s*=\s*new)\s*(\(\s*\))?\s*\{[^}]*Height\s*=\s*Sizes\.(Header|TitleBar)\b|<(DockPanel|StackPanel|Grid)\b[^>]*Size\.(Header|TitleBar)\b")]
    private static partial Regex BarMadePattern();

    [GeneratedRegex(@"x:Name=""TitleBar""[^>]*>\s*(<!--.*?-->\s*)*<ui:ToolbarRow\b", RegexOptions.Singleline)]
    private static partial Regex TitleBarRow();

    [GeneratedRegex(@"StyleClasses\.(Tool|Glyph|Strip)\b|StyleClasses\.Flat,\s*StyleClasses\.Small\b|Classes=""[^""]*\b(tool|glyph|strip)\b[^""]*""")]
    private static partial Regex IconButtonMadePattern();

    private static readonly Regex MenuItemMade = MenuItemMadePattern();

    [GeneratedRegex(@"new\s+MenuItem\b|MenuItem\s+\w+\s*=\s*new\s*\(")]
    private static partial Regex MenuItemMadePattern();

    private static readonly Regex HandSetWords = HandSetWordsPattern();

    [GeneratedRegex(@"FontSize\s*=\s*TextSizes\.(Caption|Small|Title)\b|FontWeight\s*=\s*FontWeight\.(SemiBold|Bold)\b|BrushKeys\.Muted\b|Brushes\.Gray\b")]
    private static partial Regex HandSetWordsPattern();

    // ---- Made in one place (docs/look.md) --------------------------------------------------------------------------

    [Fact]
    public void ButtonsWithWordsAreMadeOnlyByTheDesignSystem()
    {
        // The two that are not: a command's icon button, handed to ToolButtons at once, and the welcome page's own tiles.
        Outside("Make a button with Buttons.Of, Primary, Default, Compact, Split or PrimarySplit (an icon's with ToolButtons)",
            ButtonMade(), "ActionButtons.cs", "WelcomePage.cs");
    }

    [Fact]
    public void FormsAreLaidOutOnlyByFormRows()
    {
        List<string> found = [.. Files("*.cs")
            .Where(file => !file.StartsWith(UiFolder, StringComparison.Ordinal))
            .Where(file => File.ReadAllText(file) is var text && FormField().IsMatch(text) && !text.Contains("FormRows.", StringComparison.Ordinal))
            .Select(Short)];
        Assert.True(found.Count == 0, "Lay out a form's fields with FormRows.Page and FormRows.Row" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void EveryListTakesTheDesignsRows()
    {
        List<string> found = [.. Files("*.cs")
            .SelectMany(file => ListMade().Matches(File.ReadAllText(file)).Select(match => (file, match.Value)))
            .Where(at => !at.Value.Contains("StyleClasses.Rows", StringComparison.Ordinal) && !at.Value.Contains("StyleClasses.Popup", StringComparison.Ordinal))
            .Select(at => $"{Short(at.file)}: {at.Value.Trim()}")];
        Assert.True(found.Count == 0, "Give a list the rows class (or popup, where the list is the popup)" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    /// <summary>A list's or tree's row is chosen, and shows the pointer over it, only by the design system's style: the rounded
    /// wash inset from the list's sides, with the mark inside it (Styles.axaml). Nothing outside it draws its own.</summary>
    [Fact]
    public void RowsAreChosenOnlyByTheSharedStyle()
    {
        Regex rowStyle = new(@"Selector=""[^""]*(ListBoxItem|TreeViewItem)[^""]*:(selected|pointerover)");
        Regex rowTemplate = new(@"Selector=""[^""]*(ListBoxItem|TreeViewItem)[^""]*""[^>]*>\s*<Setter Property=""Template""");
        Regex ownPadding = new(@"<(TreeView|ListBox)\b[^>]*\sPadding=");
        Regex rowDrawn = new(@"(ListBoxItem|TreeViewItem)\b.*\b(Background|CornerRadius)\s*=|(ListBox|TreeView)\b.*\bPadding\s*=");
        List<string> found = [];
        foreach (string file in Files("*.axaml").Where(file => !file.EndsWith(Path.Combine("Nibbles.Ui", "Styles.axaml"), StringComparison.Ordinal)))
        {
            string text = File.ReadAllText(file);
            found.AddRange(new[] { rowStyle, rowTemplate, ownPadding }.SelectMany(rule => rule.Matches(text)).Select(match => $"{Short(file)}: {match.Value.Trim()}"));
        }
        // Outside the design system: no row of its own colour or corners, no list or tree of its own padding. A document's
        // table header is not a list's row (MarkdownView), so it may take the hover colour.
        foreach (string file in Files("*.cs").Where(file => !file.StartsWith(UiFolder, StringComparison.Ordinal)))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                bool brush = lines[i].Contains("BrushKeys.Selection", StringComparison.Ordinal)
                    || (lines[i].Contains("BrushKeys.Hover", StringComparison.Ordinal) && Path.GetFileName(file) != "MarkdownView.cs");
                if (brush || rowDrawn.IsMatch(lines[i]))
                {
                    found.Add($"{Short(file)}:{i + 1}: {lines[i].Trim()}");
                }
            }
        }
        Assert.True(found.Count == 0,
            "Choose a row only with the shared style (Styles.axaml): a list's class is rows, a tree's rows come as they are" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    /// <summary>Every scrollbar has one look, made in ScrollBars.axaml: no other style names a scrollbar or its thumb, and no
    /// code sets one's size or colours.</summary>
    [Fact]
    public void ScrollBarsAreStyledInOnePlace()
    {
        Regex styled = new(@"Selector=""[^""]*(ScrollBar|Thumb)");
        List<string> found = [.. Files("*.axaml")
            .Where(file => Path.GetFileName(file) != "ScrollBars.axaml")
            .SelectMany(file => styled.Matches(File.ReadAllText(file)).Select(match => $"{Short(file)}: {match.Value.Trim()}"))];
        found.AddRange(Files("*.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => at.line.Contains("BrushKeys.Thumb", StringComparison.Ordinal) || at.line.Contains("BrushKeys.ScrollTrack", StringComparison.Ordinal)
                || at.line.Contains("Sizes.ScrollBar", StringComparison.Ordinal) || at.line.Contains("Sizes.ScrollThumb", StringComparison.Ordinal))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}"));
        Assert.True(found.Count == 0, "Style a scrollbar only in ScrollBars.axaml" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void APopupsGroundIsGivenOnlyByItsClass()
    {
        Outside("Give a popup the popup class (and a Border's subclass its StyleKeyOverride), never its brushes", PopupGround());
    }

    [Fact]
    public void IconsAreDrawnOnlyInTheIconsFile()
    {
        // A document's own tick box is drawn, not an icon of the window.
        Outside("Put the path in Nibbles.Ui/Icons.axaml and name it in IconKeys", InlinePath(), "MarkdownView.cs", "Icons.axaml");
    }

    [Fact]
    public void NoControlIsGivenItsOwnWeightOrSize()
    {
        // A run inside a line (a search's match) and a document's headings are drawn as text is.
        Outside("Give the words a role's class (caption, small, strong, paneTitle), not a weight or size of their own",
            OwnWords(), "MarkdownView.cs", "InfoCard.cs", "Styles.axaml", "App.axaml", "Tokens.axaml");
    }

    [Fact]
    public void TheWindowsButtonsAreMadeOnlyByCaptionButtons()
    {
        Outside("Use ui:CaptionButtons", CaptionMade(), "CaptionButtons.cs", "Sizes.cs", "Tokens.axaml", "Styles.axaml");
    }

    private static void Outside(string instead, Regex made, params string[] allowed)
    {
        // The design system is where these are made; everywhere else takes them from it.
        List<string> found = [.. Files("*.cs").Concat(Files("*.axaml"))
            .Where(file => !allowed.Contains(Path.GetFileName(file)))
            .Where(file => !file.StartsWith(UiFolder, StringComparison.Ordinal) || Path.GetExtension(file) == ".axaml")
            .SelectMany(file => File.ReadAllLines(file).Select((line, i) => (file, line, i)))
            .Where(at => made.IsMatch(at.line))
            .Select(at => $"{Short(at.file)}:{at.i + 1}: {at.line.Trim()}")];
        Assert.True(found.Count == 0, instead + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [GeneratedRegex(@"new\s+(Button|SplitButton|DropDownButton)\b|\b(Button|SplitButton|DropDownButton)\s+\w+\s*=\s*new\b")]
    private static partial Regex ButtonMade();

    [GeneratedRegex(@"\b(ComboBox|NumericUpDown|CheckBox)\s+\w+\s*=\s*new\b")]
    private static partial Regex FormField();

    [GeneratedRegex(@"\bListBox\s+\w+\s*=\s*new\b[^;]*;")]
    private static partial Regex ListMade();

    [GeneratedRegex(@"BrushKeys\.Popup\b(?!Border)|BrushKeys\.PopupCrown\b")]
    private static partial Regex PopupGround();

    [GeneratedRegex(@"Geometry\.Parse\(""|\bData=""[MFmf][\d ]")]
    private static partial Regex InlinePath();

    [GeneratedRegex(@"(?<!new Run\(.*)\bFontWeight\s*=\s*(FontWeight\.|"")|\bFontSize=""")]
    private static partial Regex OwnWords();

    [GeneratedRegex(@"Sizes\.CaptionButton|Size\.CaptionButton")]
    private static partial Regex CaptionMade();

    // ---- XAML ------------------------------------------------------------------------------------------------------

    private static readonly Regex Attribute = AttributePattern();
    private static readonly Regex Setter = SetterPattern();
    private static readonly Regex Colour = ColourPattern();

    private const string Measures = "Padding|Margin|Spacing|FontSize|Width|Height|MinWidth|MinHeight|MaxWidth|MaxHeight|CornerRadius|BorderThickness|Opacity|LineHeight|RowDefinitions|ColumnDefinitions";

    [GeneratedRegex($"\\b(?<name>{Measures})=\"(?<value>[^\"]*)\"")]
    private static partial Regex AttributePattern();

    [GeneratedRegex($"Property=\"(?<name>{Measures})\"\\s+Value=\"(?<value>[^\"]*)\"")]
    private static partial Regex SetterPattern();

    [GeneratedRegex("#[0-9A-Fa-f]{6,8}\\b")]
    private static partial Regex ColourPattern();

    private static bool IsToken(string name, string value)
    {
        if (value.StartsWith('{'))
        {
            return true;
        }
        if (name == "Opacity")
        {
            return value is "0" or "1";
        }
        return value.Split(',', StringSplitOptions.TrimEntries).All(part => part is "0" or "*" or "Auto" or "NaN");
    }

    /// <summary>What a theme's shape sets (<see cref="ThemeShape"/>) is read again when the theme changes: a StaticResource or
    /// the token's own constant would keep the default's.</summary>
    [Fact]
    public void WhatAThemeShapesFollowsTheTheme()
    {
        Regex fixedOnce = new(@"\{StaticResource (Radius\.(Small|Control|Tool|Card|Count|Tab)|Size\.(TabStrip|Header)|Inset\.(Tree|TabLabel|ToolTitle)|Hairline\.Popup)\}"
            + @"|\bRadii\.(Small|Control|Tool|Card|Count|Tab)\b|\bSizes\.(TabStrip|Header)\b|\bInsets\.(Tree|TabLabel|ToolTitle)\b|\bHairlines\.Popup\b");
        List<string> found = [];
        foreach (string file in Files("*.axaml").Concat(Files("*.cs"))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}Design{Path.DirectorySeparatorChar}")))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                if (fixedOnce.IsMatch(lines[i]))
                {
                    found.Add($"{Short(file)}:{i + 1}: {lines[i].Trim()}");
                }
            }
        }
        Assert.True(found.Count == 0,
            "Take {DynamicResource ...}, or bind the ResourceKeys one, so the theme's shape holds" + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void XamlTakesItsMeasuresFromTheTokens()
    {
        List<string> found = [];
        foreach (string file in Files("*.axaml").Where(file => Path.GetFileName(file) is not ("Tokens.axaml" or "Icons.axaml")))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                foreach (Match match in Attribute.Matches(lines[i]).Concat(Setter.Matches(lines[i])))
                {
                    if (!IsToken(match.Groups["name"].Value, match.Groups["value"].Value))
                    {
                        found.Add($"{Short(file)}:{i + 1}: {match.Value}");
                    }
                }
            }
        }
        Assert.True(found.Count == 0,
            "Take {StaticResource Gap.*}, Size.*, Radius.*, Text.*, Fade.*, Hairline.*, Inset.* or Popup.* (Design/Tokens.axaml)"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void PopupsTakeTheSharedFrame()
    {
        List<string> found = [];
        foreach (string file in Files("*.cs").Concat(Files("*.axaml")))
        {
            found.AddRange(PopupFaults(Path.GetFileName(file), File.ReadAllText(file)).Select(fault => $"{Short(file)}: {fault}"));
        }
        Assert.True(found.Count == 0,
            "A popup is a PopupBox (Nibbles.Ui), which gives it the frame, the title row and the keys; its title is the PopupTitle's"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void ThePopupRuleFailsAPopupMadeWithoutTheFrame()
    {
        string[] faults = [.. PopupFaults("MadeUpPopup.cs", """
            internal sealed class MadeUpPopup : UserControl
            {
                public MadeUpPopup() => Content = new Border { Classes = { StyleClasses.Popup } };
            }
            """)];
        Assert.Equal(2, faults.Length);
        Assert.Contains(faults, fault => fault.Contains("does not derive from PopupBox", StringComparison.Ordinal));
        Assert.Contains(faults, fault => fault.Contains("popup class", StringComparison.Ordinal));
        Assert.Single(PopupFaults("Made.axaml", "<Border Classes=\"card popup\" />"));
        Assert.Single(PopupFaults("MadeUpPopup.cs", """
            internal sealed class MadeUpPopup : PopupBox
            {
                private readonly TextBlock title = new() { Classes = { StyleClasses.PaneTitle } };
            }
            """));
        Assert.Empty(PopupFaults("GoodPopup.cs", "internal sealed class GoodPopup : PopupBox { }"));
    }

    /// <summary>Files that set the <c>popup</c> class and are not popups over the window: the frame itself, and the cards
    /// and bars that stand over the code or a panel (each with its reason).</summary>
    private static readonly Dictionary<string, string> NotPopups = new()
    {
        ["PopupBox.cs"] = "the frame every popup is",
        ["InfoCard.cs"] = "a card of words (hover, a hint) that is no field to type in",
        ["FindBar.cs"] = "the editor's find bar, over its text",
        ["TerminalFindBar.cs"] = "the terminal's find bar, over its text",
        ["CompletionList.cs"] = "the list under the caret, over its text",
    };

    private static readonly Regex PopupType = new(@"\bclass\s+(?<name>\w*Popup|Palette)\b(?<rest>[^{]*)", RegexOptions.Compiled);

    private static readonly Regex PopupBoxSubclass = new(@"\bclass\s+\w+\s*:\s*PopupBox\b", RegexOptions.Compiled);

    private static readonly Regex PopupInXaml = new(@"Classes\s*=\s*""([^""]*\s)?popup(\s[^""]*)?""", RegexOptions.Compiled);

    /// <summary>What is wrong in a file's text about popups: the <c>popup</c> class set outside the frame and the things that
    /// are not popups, a type named for a popup (or the Palette) outside Nibbles.Ui that is not a <c>PopupBox</c>, and a
    /// title's name made by hand in one.</summary>
    private static IEnumerable<string> PopupFaults(string file, string text)
    {
        bool xaml = file.EndsWith(".axaml", StringComparison.Ordinal);
        if (xaml ? PopupInXaml.IsMatch(text) : text.Contains("StyleClasses.Popup", StringComparison.Ordinal))
        {
            if (!NotPopups.ContainsKey(file))
            {
                yield return "sets the popup class: a popup is a PopupBox, which has it (a card or a bar that is no popup is named in NotPopups, with its reason)";
            }
        }
        if (xaml)
        {
            yield break;
        }
        foreach (Match type in PopupType.Matches(text))
        {
            string name = type.Groups["name"].Value;
            if (!Regex.IsMatch(type.Groups["rest"].Value, @":\s*PopupBox\b"))
            {
                yield return $"{name} does not derive from PopupBox";
            }
        }
        if (PopupBoxSubclass.IsMatch(text) && text.Contains("StyleClasses.PaneTitle", StringComparison.Ordinal))
        {
            yield return "makes its own title text: use Title (PopupTitle.Text, Found, Link)";
        }
    }

    [Fact]
    public void ColoursAreWrittenOnlyInTheThemes()
    {
        List<string> found = [];
        foreach (string file in Files("*.axaml").Where(file => Path.GetFileName(file) is not ("Tokens.axaml" or "Icons.axaml")))
        {
            string[] lines = File.ReadAllLines(file);
            bool themes = Path.GetFileName(file) == "App.axaml";
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains("</ResourceDictionary.ThemeDictionaries>", StringComparison.Ordinal))
                {
                    themes = false;
                }
                if (!themes && Colour.IsMatch(lines[i]) && !lines[i].Contains("ColorPaletteResources", StringComparison.Ordinal))
                {
                    found.Add($"{Short(file)}:{i + 1}: {lines[i].Trim()}");
                }
            }
        }
        Assert.True(found.Count == 0,
            "Make the colour in ThemeBuilder (from the palette) and use it as {DynamicResource ...}"
            + Environment.NewLine + string.Join(Environment.NewLine, found));
    }
}
