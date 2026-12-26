namespace Nibbles.Core.Theming;

/// <summary>What a palette comes to for one variant: every brush the window uses by its resource key, and the colours the
/// code's kinds are drawn in.</summary>
public sealed record ThemeColours(IReadOnlyDictionary<string, Fill> Brushes, IReadOnlyDictionary<string, Colour> Syntax, bool Dark)
{
    /// <summary>The TextMate scopes the palette colours on their own.</summary>
    public IReadOnlyDictionary<string, Colour> Scopes { get; init; } = new Dictionary<string, Colour>();

    public Colour Solid(string key) => Brushes[key].First;
}

/// <summary>Works every colour out from a palette's few, then moves each in lightness until it reads on the grounds it sits on
/// (WCAG: words at 4.5:1, marks and edges at 3:1; in a high contrast palette 7:1 and 4.5:1), so that a palette never has to be tuned colour by colour. Each ground is
/// a step in lightness from the editor's: the frame round the edges deepest, the tool windows a step lighter, the editor the
/// page (the other way about by day). Ported from the generator of Passenger (MIT).</summary>
public static class ThemeBuilder
{
    /// <summary>The least contrast of words (WCAG AA's 4.5, with a margin) and of marks and edges (3, with a margin).</summary>
    private const double NormalWords = 4.6, NormalMarks = 3.1, HighWords = 7.1, HighMarks = 4.6;

    public static ThemeColours Build(PaletteVariant v, ThemePalette palette, bool dark)
    {
        double Words = palette.HighContrast ? HighWords : NormalWords;
        double Marks = palette.HighContrast ? HighMarks : NormalMarks;
        Dictionary<string, Fill> b = [];
        Colour Hue(string name) => v.Hue(name);
        Colour Solid(string role, Colour worked) => v.Overrides.TryGetValue(role, out Fill fixedOne) ? fixedOne.First : worked;

        Colour text = v.Text, muted = v.Muted, glance = v.Glance;
        Colour editor = v.Ground;
        Colour frame, panel, field, list, button, popup, divider;
        if (dark)
        {
            frame = editor.Shift(-0.04);
            panel = editor.Shift(0.035);
            field = editor.Shift(-0.012);
            list = editor.Shift(-0.02);
            button = panel.Shift(0.03);
            popup = panel.Shift(0.025);
            divider = frame;
        }
        else
        {
            frame = editor.Shift(-0.075);
            panel = editor.Shift(-0.03);
            field = list = button = popup = editor.Lightness < 0.98 ? editor.Shift(0.02) : editor;
            divider = frame.Shift(-0.04);
        }
        frame = Solid("frame", frame);
        panel = Solid("panel", panel);
        field = Solid("field", field);
        list = Solid("list", list);
        button = Solid("button", button);
        popup = Solid("popup", popup);
        divider = Solid("divider", divider);

        Colour ink = dark ? Colour.Rgb(255, 255, 255) : Colour.Rgb(0, 0, 0);
        Colour hover = Solid("hover", dark ? text.Mix(ink, 0.4).WithAlpha(0x14 / 255.0) : text.WithAlpha(0x12 / 255.0));
        Colour selected = Solid("pressed", dark ? text.Mix(ink, 0.4).WithAlpha(0x24 / 255.0) : text.WithAlpha(0x21 / 255.0));

        // The accent, with words on it that read, and a mark that reads on the panel.
        Colour white = Colour.Rgb(255, 255, 255);
        Colour black = dark ? frame.Shift(-0.03) : Colour.Rgb(0x14, 0x14, 0x14);
        Colour accentText = Solid("accentText", white.Contrast(v.Accent) >= black.Contrast(v.Accent) ? white : black);
        bool darkWords = accentText.Lightness < 0.5;
        Colour accent = v.Accent.Legible([accentText], Words, darkWords);
        accent = accent.Legible([panel], Marks - 0.05, dark);
        Colour accentHover = Solid("accentHover", accent.Shift(darkWords ? 0.04 : -0.04));
        Colour accentPressed = Solid("accentPressed", accentHover.Shift(accentHover.Lightness - accent.Lightness));
        Colour buttonHover = Solid("buttonHover", hover.Over(button)), buttonPressed = Solid("buttonPressed", selected.Over(button));
        Colour row = Solid("row", panel.Mix(accent, dark ? 0.24 : 0.16));
        // What a list's row draws reads on its ground, chosen and under the pointer too.
        Colour[] rows = [panel, row, hover.Over(panel)];
        Colour banner = Solid("banner", editor.Mix(accent, 0.12));
        Colour tile = Solid("tile", editor.Mix(panel, 0.5));
        Colour[] textGrounds =
            [panel, frame, field, popup, list, hover.Over(panel), hover.Over(frame), selected.Over(panel), row, editor, button, banner, tile];

        Colour edge = panel.Mix(text, 0.2);
        Colour fieldBorder = Solid("fieldBorder", edge.Legible([field, panel, popup], Marks - 0.05, dark));
        Colour popupBorder = Solid("popupBorder", popup.Mix(text, 0.16));
        Colour textOn = text.Legible([.. textGrounds, buttonHover, buttonPressed], Words, dark);
        Colour mutedOn = muted.Legible(textGrounds, Words, dark);
        Colour[] marks = [panel, frame, popup, editor, .. rows];
        Colour icon = Solid("icon", text.Mix(muted, 0.5).Legible(marks, Marks, dark));
        Colour link = Hue("blue").Legible(marks, Words, dark);
        Colour error = Solid("error", Hue("red").Legible(marks, Words, dark));
        Colour warning = Solid("warning", (dark ? Hue("yellow") : Hue("orange")).Legible(marks, Words, dark));
        Colour selection = Solid("textSelection", editor.Mix(Hue("blue"), dark ? 0.3 : 0.22).Legible([textOn], Words, !dark));
        Colour current = Solid("line", editor.Shift(dark ? 0.025 : -0.018));
        Colour[] codeGrounds = [editor, current];

        // ---- the window ----
        b[BrushKeys.Panel] = panel;
        b[BrushKeys.Frame] = frame;
        b[BrushKeys.Editor] = editor;
        b[BrushKeys.Field] = field;
        b[BrushKeys.FieldBorder] = fieldBorder;
        b[BrushKeys.Button] = button;
        b[BrushKeys.ButtonHover] = buttonHover;
        b[BrushKeys.ButtonPressed] = buttonPressed;
        b[BrushKeys.Popup] = popup;
        b[BrushKeys.PopupBorder] = popupBorder;
        // The line along a popup's top and round it: the palette's sweep of two colours, or the popup's own edge.
        b[BrushKeys.PopupCrown] = v.Overrides.TryGetValue("popupCrown", out Fill crown) ? crown : new Fill(popupBorder);
        b[BrushKeys.PopupShadow] = Solid("popupShadow", dark ? Colour.Parse("#80000000") : Colour.Parse("#2E000000"));
        b[BrushKeys.TabShadow] = Colour.Parse("#1F000000");
        // The welcome page's action tiles: the tile, its edge, and the chip its icon stands on.
        Colour chip = Solid("chip", row);
        b[BrushKeys.WelcomeTile] = tile;
        b[BrushKeys.WelcomeTileBorder] = Solid("tileBorder", tile.Mix(text, 0.1));
        b[BrushKeys.WelcomeChip] = chip;
        b[BrushKeys.BorderLine] = divider;
        b[BrushKeys.Text] = textOn;
        b[BrushKeys.Muted] = mutedOn;
        b[BrushKeys.Icon] = icon;
        b[BrushKeys.Accent] = accent;
        b[BrushKeys.AccentHover] = accentHover;
        b[BrushKeys.AccentPressed] = accentPressed;
        b[BrushKeys.AccentText] = accentText;
        b[BrushKeys.Hover] = hover;
        b[BrushKeys.Pressed] = selected;
        b[BrushKeys.Selection] = row;
        b[BrushKeys.Notice] = banner;
        b[BrushKeys.Warning] = editor.Mix(Hue("yellow"), dark ? 0.2 : 0.3).Legible([textOn], Words, !dark);
        b[BrushKeys.DropHint] = accent.WithAlpha(dark ? 0.15 : 0.12);
        b[BrushKeys.FocusRing] = accent.WithAlpha(0.5);
        b[BrushKeys.Badge] = glance;
        b[BrushKeys.BadgeText] = dark ? field : white;
        b[BrushKeys.Thumb] = Solid("thumb", dark ? Colour.Parse("#59808080") : Colour.Parse("#33000000"));
        b[BrushKeys.ThumbHover] = Solid("thumbHover", dark ? Colour.Parse("#8C808080") : Colour.Parse("#80000000"));
        b[BrushKeys.ScrollTrack] = Colour.Parse("#1A808080");
        b[BrushKeys.CloseHover] = Colour.Parse("#E81123");
        b[BrushKeys.ClosePressed] = Colour.Parse("#C50F1F");
        b[BrushKeys.TabCloseHover] = dark ? Colour.Parse("#33FFFFFF") : Colour.Parse("#1A000000");
        b[BrushKeys.DiagnosticError] = error;
        b[BrushKeys.DiagnosticWarning] = warning;
        b[BrushKeys.DiagnosticHint] = muted.Legible([editor], Marks, dark);
        b[BrushKeys.Run] = b[BrushKeys.Passed] = Solid("run", Hue("green").Legible([.. rows, frame], Marks, dark));
        b[BrushKeys.MarkdownCode] = Hue("string").Legible(codeGrounds, Words, dark);

        // The title bar: the frame, or what the palette fixes (a sweep from one colour to another).
        Fill bar = v.Overrides.TryGetValue("titleBar", out Fill fixedBar) ? fixedBar : new Fill(frame);
        Colour[] bars = bar.Second is { } last ? [bar.First, last] : [bar.First];
        // Under the pointer and pressed: a step from the bar and one more, or washes over a sweep.
        Colour barHover = Solid("titleHover", bar.IsGradient ? Colour.Parse(dark ? "#1FFFFFFF" : "#14000000") : bar.First.Shift(dark ? 0.05 : -0.05));
        Colour barPressed = bar.IsGradient ? Colour.Parse(dark ? "#33FFFFFF" : "#24000000") : bar.First.Shift(dark ? 0.08 : -0.08);
        bars = [.. bars, .. bars.SelectMany(stop => new[] { barHover.Over(stop), barPressed.Over(stop) })];
        b[BrushKeys.Title] = bar;
        // Its words are the window's own, or white or near black where the bar's colours need that to read.
        Colour barText = text.Legible(bars, Words, dark);
        if (bars.Any(stop => barText.Contrast(stop) < Words))
        {
            Colour near = Colour.Rgb(0x14, 0x14, 0x14);
            barText = bars.Min(stop => white.Contrast(stop)) >= bars.Min(stop => near.Contrast(stop)) ? white : near;
        }
        b[BrushKeys.TitleText] = Solid("titleText", barText);
        b[BrushKeys.TitleHover] = barHover;

        Colour stripe = Solid("stripe", frame.Mix(accent, dark ? 0.28 : 0.2));
        b[BrushKeys.StripeSelected] = stripe;
        // The rule parting a stripe's windows, as Passenger's StripeSeparator: the frame a little of the way to the text.
        b[BrushKeys.StripeRule] = Solid("stripeRule", frame.Mix(text, 0.22));
        b[BrushKeys.StripeSelectedIcon] = Solid("stripeIcon", text.Mix(accent, 0.55).Legible([stripe, row], Marks, dark));
        b[BrushKeys.WelcomeChipIcon] = Solid("chipIcon", b[BrushKeys.StripeSelectedIcon].First.Legible([chip], Marks, dark));
        Colour tab = Solid("tab", palette.FlatTabs || !dark ? editor : panel.Mix(accent, 0.14));
        b[BrushKeys.TabActive] = tab;
        b[BrushKeys.ChosenMark] = Solid("chosenMark", accent.Legible([.. rows, frame, popup, list, selected.Over(panel), selected.Over(frame), selected.Over(popup), tab, stripe, editor], Marks, dark));

        // ---- Fluent's own keys, which the controls read ----
        void Set(Fill fill, params string[] keys)
        {
            foreach (string key in keys)
            {
                b[key] = fill;
            }
        }
        Set(button, "ButtonBackground", "ButtonBackgroundDisabled");
        Set(buttonHover, "ButtonBackgroundPointerOver");
        Set(buttonPressed, "ButtonBackgroundPressed");
        Set(Colour.Parse("#00000000"), "ButtonBorderBrush", "ButtonBorderBrushPointerOver", "ButtonBorderBrushPressed",
            "CheckBoxCheckBackgroundFillUnchecked", "ScrollBarTrackFill", "ScrollBarTrackFillPointerOver", "ScrollBarTrackStroke",
            "ScrollBarTrackStrokePointerOver");
        Set(field, "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused", "ComboBoxBackground",
            "ComboBoxBackgroundPointerOver", "ComboBoxBackgroundPressed");
        Set(fieldBorder, "TextControlBorderBrush", "ComboBoxBorderBrush", "CheckBoxCheckBackgroundStrokeUnchecked");
        Set(mutedOn, "TextControlBorderBrushPointerOver", "ComboBoxBorderBrushPointerOver", "CheckBoxCheckBackgroundStrokeUncheckedPointerOver",
            "FieldHoverBorderBrush", "ComboBoxDropDownGlyphForeground",
            // The hint in an empty field, which Fluent washes out by day.
            "TextControlPlaceholderForeground", "TextControlPlaceholderForegroundPointerOver", "TextControlPlaceholderForegroundFocused", "MenuFlyoutItemKeyboardAcceleratorTextForeground");
        Set(accent, "TextControlBorderBrushFocused", "ComboBoxBorderBrushPressed", "ComboBoxBackgroundBorderBrushFocused",
            "CheckBoxCheckBackgroundFillChecked", "CheckBoxCheckBackgroundStrokeChecked");
        Set(accentHover, "CheckBoxCheckBackgroundFillCheckedPointerOver", "CheckBoxCheckBackgroundStrokeCheckedPointerOver");
        Set(accentPressed, "CheckBoxCheckBackgroundFillCheckedPressed");
        Set(accentText, "CheckBoxCheckGlyphForegroundChecked", "CheckBoxCheckGlyphForegroundCheckedPointerOver");
        Set(hover, "CheckBoxCheckBackgroundFillUncheckedPointerOver", "MenuFlyoutItemBackgroundPointerOver", "TreeViewItemBackgroundPointerOver");
        Set(popup, "ComboBoxDropDownBackground", "MenuFlyoutPresenterBackground", "FlyoutPresenterBackground", "ToolTipBackground");
        Set(popupBorder, "MenuFlyoutPresenterBorderBrush", "FlyoutBorderThemeBrush", "ToolTipBorderBrush", "ComboBoxDropDownBorderBrush");
        Set(b[BrushKeys.Thumb], "ScrollBarThumbFill");
        Set(b[BrushKeys.ThumbHover], "ScrollBarThumbFillPointerOver", "ScrollBarThumbFillPressed");
        Set(row, "MenuFlyoutItemBackgroundPressed", "TreeViewItemBackgroundSelected", "TreeViewItemBackgroundSelectedPointerOver",
            "TreeViewItemBackgroundSelectedPressed");
        Set(textOn, "MenuFlyoutItemForeground", "MenuFlyoutItemForegroundPointerOver");

        // ---- the editor ----
        Colour editorText = Solid("editorText", text.Legible([editor, current, selection], Words, dark));
        b[BrushKeys.EditorText] = editorText;
        b[BrushKeys.LineNumber] = Solid("lineNumber", muted.Mix(editor, 0.25).Legible([editor], Words, dark));
        b[BrushKeys.LineNumberCurrent] = Solid("lineNumberCurrent", glance.Legible([editor], Words, dark));
        b[BrushKeys.Line] = current;
        b[BrushKeys.EditorSelection] = selection;
        Colour Mark(string role, Colour hue, double much) => Solid(role, editor.Mix(hue, much).Legible([editorText], Words, !dark));
        // By day the palette's yellow is dark enough to read as words, which washes out to mud: a marker's is the night's.
        Colour marker = dark ? Hue("yellow") : palette.Dark.Hue("yellow");
        b[BrushKeys.EditorSearchMatch] = Mark("searchMatch", marker, dark ? 0.22 : 0.45);
        b[BrushKeys.EditorSearchCurrent] = Mark("searchCurrent", marker, dark ? 0.45 : 0.95);
        b[BrushKeys.EditorBrace] = Mark("brace", accent, dark ? 0.3 : 0.25);
        // The uses of the symbol at the caret (Next Usage): a read in the accent's family, a write in red's.
        b[BrushKeys.EditorUsageRead] = Mark("usageRead", Hue("blue"), dark ? 0.18 : 0.12);
        b[BrushKeys.EditorUsageWrite] = Mark("usageWrite", Hue("red"), dark ? 0.2 : 0.14);
        b[BrushKeys.Caret] = Solid("caret", glance.Legible(codeGrounds, Marks, dark));
        b[BrushKeys.SyntaxLink] = link;
        b[BrushKeys.EditorLinkUnderline] = Hue("blue");

        // ---- the terminal, on the editor's ground, its colours the palette's hues ----
        b[BrushKeys.TerminalBackground] = editor;
        b[BrushKeys.TerminalForeground] = text.Legible([editor], Words, dark);
        b[BrushKeys.TerminalCursor] = glance.Legible([editor], Marks, dark);
        b[BrushKeys.TerminalSelection] = selection;
        string[] ansi = ["red", "green", "yellow", "blue", "purple", "cyan"];
        double up = dark ? 0.07 : 0.07 * 0.6;
        b[BrushKeys.TerminalAnsi0] = Solid("ansi0", dark ? editor.Mix(text, 0.2) : text.Shift(-0.1));
        for (int i = 0; i < ansi.Length; i++)
        {
            Colour basic = dark ? Hue(ansi[i]) : Hue(ansi[i]).Legible([editor], Marks - 0.1, dark);
            b[$"Terminal.Ansi{i + 1}"] = basic = Solid($"ansi{i + 1}", basic);
            b[$"Terminal.Ansi{i + 9}"] = Solid($"ansi{i + 9}", basic.Shift(up));
        }
        b[BrushKeys.TerminalAnsi7] = Solid("ansi7", muted.Mix(text, 0.3));
        b[BrushKeys.TerminalAnsi8] = Solid("ansi8", editor.Mix(text, 0.42));
        b[BrushKeys.TerminalAnsi15] = Solid("ansi15", dark ? text.Shift(0.08) : editor.Mix(text, 0.32));

        // ---- Git, diffs and files ----
        b[BrushKeys.DiffAdded] = Mark("diffAdded", Hue("green"), dark ? 0.15 : 0.14);
        b[BrushKeys.DiffRemoved] = Mark("diffRemoved", Hue("red"), dark ? 0.15 : 0.14);
        // A changed file's letter is a word in a row; the gutter's bars take the same.
        Colour[] letters = [editor, .. rows];
        b[BrushKeys.GitAdded] = Solid("added", Hue("green").Legible(letters, Words, dark));
        b[BrushKeys.GitModified] = Solid("modified", Hue("blue").Legible(letters, Words, dark));
        b[BrushKeys.GitDeleted] = Solid("deleted", muted.Mix(panel, 0.25).Legible(letters, Words, dark));
        b[BrushKeys.GitConflict] = Solid("conflict", Hue("red").Legible(letters, Words, dark));
        b[BrushKeys.Bookmark] = Solid("bookmark", Hue("blue").Legible([editor], Marks, dark));
        foreach (string name in PaletteVariant.IconHues)
        {
            b[$"File.{name}"] = Solid($"icon.{name}", Hue(name).Legible(rows, Marks, dark));
        }
        b[BrushKeys.FileGrey] = Solid("icon.grey", text.Mix(muted, 0.8).Legible(rows, Marks, dark));
        b[BrushKeys.FileFolder] = Solid("folder", text.Mix(muted, 0.6).Legible(rows, Marks, dark));

        // ---- the code's colours ----
        Colour Code(string role) => palette.Code[role] == "text" ? text : Hue(palette.Code[role]);
        Colour Read(Colour colour) => colour.Legible(codeGrounds, Words, dark);
        // A kind a list's row draws its words in too (a number, a method) reads there as well.
        Colour InRows(Colour colour) => colour.Legible([.. codeGrounds, row, hover.Over(panel)], Words, dark);
        Dictionary<string, Colour> syntax = new()
        {
            ["text"] = editorText,
            ["keyword"] = Read(Code("keyword")),
            ["comment"] = Read(Hue("comment")),
            ["docComment"] = Read(Hue("comment").Mix(Code("type"), 0.35)),
            ["string"] = Read(Code("string")),
            ["escape"] = Read(Code("escape")),
            ["number"] = InRows(Code("number")),
            ["preprocessor"] = Read(muted.Mix(text, 0.2)),
            ["type"] = Read(Code("type")),
            ["struct"] = Read(Code("struct").Mix(text, 0.25)),
            ["method"] = InRows(Code("method")),
            ["variable"] = Read(Code("member")),
            ["constant"] = InRows(Code("number")),
            ["event"] = Read(Code("event")),
            ["tag"] = Read(Code("tag")),
            ["attribute"] = Read(Code("attribute")),
            ["jsonKey"] = Read(Code("member")),
            ["yamlKey"] = Read(Code("keyword")),
            ["heading"] = Read(Code("heading")),
            ["code"] = Read(Code("string")),
            ["quote"] = Read(Hue("comment")),
            ["link"] = Read(Hue("blue")),
        };
        foreach (string kind in PaletteVariant.CodeKinds)
        {
            syntax[kind] = Solid($"code.{kind}", syntax[kind]);
        }
        // A kind badge's ground is its kind's colour in the code, its letter the badges' (BadgeText), as Passenger's.
        b[BrushKeys.KindKeyword] = syntax["keyword"];
        b[BrushKeys.KindType] = syntax["type"];
        b[BrushKeys.KindStruct] = syntax["struct"];
        b[BrushKeys.KindMethod] = syntax["method"];
        b[BrushKeys.KindMember] = syntax["variable"];
        b[BrushKeys.KindConstant] = syntax["constant"];
        b[BrushKeys.KindEvent] = syntax["event"];
        return new ThemeColours(b, syntax, dark)
        {
            Scopes = palette.Scopes.ToDictionary(scope => scope.Key, scope => Read(Hue(scope.Value))),
        };
    }
}
