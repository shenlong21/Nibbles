namespace Nibbles.Core.Theming;

/// <summary>What a palette comes to for one variant: every brush the window uses by its resource key, and the colours the
/// code's kinds are drawn in.</summary>
public sealed record ThemeColours(IReadOnlyDictionary<string, Fill> Brushes, IReadOnlyDictionary<string, Colour> Syntax, bool Dark)
{
    public Colour Solid(string key) => Brushes[key].First;
}

/// <summary>Works every colour out from a palette's few, then moves each in lightness until it reads on the grounds it sits on
/// (WCAG: words at 4.5:1, marks and edges at 3:1), so that a palette never has to be tuned colour by colour. Each ground is
/// a step in lightness from the editor's: the frame round the edges deepest, the tool windows a step lighter, the editor the
/// page (the other way about by day). Ported from the generator of Passenger (MIT).</summary>
public static class ThemeBuilder
{
    /// <summary>The least contrast of words (WCAG AA's 4.5, with a margin) and of marks and edges (3, with a margin).</summary>
    public const double Words = 4.6, Marks = 3.1;

    public static ThemeColours Build(PaletteVariant v, ThemePalette palette, bool dark)
    {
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
        Colour hover = dark ? text.Mix(ink, 0.4).WithAlpha(0x14 / 255.0) : text.WithAlpha(0x12 / 255.0);
        Colour selected = dark ? text.Mix(ink, 0.4).WithAlpha(0x24 / 255.0) : text.WithAlpha(0x21 / 255.0);

        // The accent, with words on it that read, and a mark that reads on the panel.
        Colour white = Colour.Rgb(255, 255, 255);
        Colour black = dark ? frame.Shift(-0.03) : Colour.Rgb(0x14, 0x14, 0x14);
        Colour accentText = white.Contrast(v.Accent) >= black.Contrast(v.Accent) ? white : black;
        bool darkWords = accentText != white;
        Colour accent = v.Accent.Legible([accentText], Words, darkWords);
        accent = accent.Legible([panel], Marks - 0.05, dark);
        Colour accentHover = accent.Shift(darkWords ? 0.04 : -0.04);
        Colour accentPressed = accentHover.Shift(accentHover.Lightness - accent.Lightness);
        Colour buttonHover = hover.Over(button), buttonPressed = selected.Over(button);
        Colour row = panel.Mix(accent, dark ? 0.24 : 0.16);
        Colour banner = editor.Mix(accent, 0.12);
        Colour tile = Solid("tile", editor.Mix(panel, 0.5));
        Colour[] textGrounds =
            [panel, frame, field, popup, list, hover.Over(panel), hover.Over(frame), selected.Over(panel), row, editor, button, banner, tile,
             buttonHover, buttonPressed];

        Colour edge = panel.Mix(text, 0.2);
        Colour fieldBorder = Solid("fieldBorder", edge.Legible([field, panel, popup], Marks - 0.05, dark));
        Colour popupBorder = Solid("popupBorder", popup.Mix(text, 0.16));
        Colour textOn = text.Legible(textGrounds, Words, dark);
        Colour mutedOn = muted.Legible(textGrounds, Words, dark);
        Colour[] marks = [panel, frame, popup, editor];
        Colour icon = text.Mix(muted, 0.5).Legible(marks, Marks, dark);
        Colour link = Hue("blue").Legible(marks, Words, dark);
        Colour error = Hue("red").Legible(marks, Words, dark);
        Colour warning = (dark ? Hue("yellow") : Hue("orange")).Legible(marks, Words, dark);
        Colour selection = editor.Mix(Hue("blue"), dark ? 0.3 : 0.22);
        selection = selection.Legible([textOn], Words, !dark);
        Colour current = editor.Shift(dark ? 0.025 : -0.018);
        Colour[] codeGrounds = [editor, current];

        // ---- the window ----
        b["PanelBrush"] = panel;
        b["FrameBrush"] = frame;
        b["EditorBrush"] = editor;
        b["FieldBrush"] = field;
        b["FieldBorderBrush"] = fieldBorder;
        b["ButtonBrush"] = button;
        b["ButtonHoverBrush"] = buttonHover;
        b["ButtonPressedBrush"] = buttonPressed;
        b["PopupBrush"] = popup;
        b["PopupBorderBrush"] = popupBorder;
        // The line along a popup's top and round it: the palette's sweep of two colours, or the popup's own edge.
        b["PopupCrownBrush"] = v.Overrides.TryGetValue("popupCrown", out Fill crown) ? crown : new Fill(popupBorder);
        b["PopupShadowBrush"] = Solid("popupShadow", dark ? Colour.Parse("#80000000") : Colour.Parse("#2E000000"));
        b["TabShadowBrush"] = Colour.Parse("#1F000000");
        // The welcome page's action tiles: the tile, its edge, and the chip its icon stands on.
        Colour chip = Solid("chip", row);
        b["WelcomeTileBrush"] = tile;
        b["WelcomeTileBorderBrush"] = Solid("tileBorder", tile.Mix(text, 0.12));
        b["WelcomeChipBrush"] = chip;
        b["WelcomeChipIconBrush"] = Solid("chipIcon", link.Legible([chip], Marks, dark));
        b["BorderLineBrush"] = divider;
        b["TextBrush"] = textOn;
        b["MutedBrush"] = mutedOn;
        b["IconBrush"] = icon;
        b["AccentBrush"] = accent;
        b["AccentHoverBrush"] = accentHover;
        b["AccentPressedBrush"] = accentPressed;
        b["AccentTextBrush"] = accentText;
        b["HoverBrush"] = hover;
        b["SelectionBrush"] = row;
        b["NoticeBrush"] = banner;
        b["WarningBrush"] = editor.Mix(Hue("yellow"), dark ? 0.2 : 0.3).Legible([textOn], Words, !dark);
        b["DropHintBrush"] = accent.WithAlpha(dark ? 0.15 : 0.12);
        b["FocusRingBrush"] = accent.WithAlpha(0.5);
        b["BadgeBrush"] = glance;
        b["BadgeTextBrush"] = dark ? field : white;
        b["ThumbBrush"] = dark ? Colour.Parse("#59808080") : Colour.Parse("#33000000");
        b["ThumbHoverBrush"] = dark ? Colour.Parse("#8C808080") : Colour.Parse("#80000000");
        b["CloseHoverBrush"] = Colour.Parse("#E81123");
        b["ClosePressedBrush"] = Colour.Parse("#C50F1F");
        b["TabCloseHoverBrush"] = dark ? Colour.Parse("#33FFFFFF") : Colour.Parse("#1A000000");
        b["DiagnosticErrorBrush"] = error;
        b["DiagnosticWarningBrush"] = warning;
        b["DiagnosticHintBrush"] = muted.Legible([editor], Marks, dark);
        b["RunBrush"] = Hue("green").Legible([panel, frame], Marks, dark);
        b["MarkdownCodeBrush"] = Hue("string").Legible(codeGrounds, Words, dark);

        // The title bar: the frame, or what the palette fixes (a sweep from one colour to another).
        Fill bar = v.Overrides.TryGetValue("titleBar", out Fill fixedBar) ? fixedBar : new Fill(frame);
        Colour[] bars = bar.Second is { } last ? [bar.First, last] : [bar.First];
        Colour barHover = dark ? Colour.Parse("#26FFFFFF") : Colour.Parse("#2E06143A");
        b["TitleBrush"] = bar;
        // Its words are the window's own, or white or near black where the bar's colours need that to read.
        Colour barText = text.Legible(bars, Words, dark);
        if (bars.Any(stop => barText.Contrast(stop) < Words))
        {
            Colour near = Colour.Rgb(0x14, 0x14, 0x14);
            barText = bars.Min(stop => white.Contrast(stop)) >= bars.Min(stop => near.Contrast(stop)) ? white : near;
        }
        b["TitleTextBrush"] = barText;
        b["TitleHoverBrush"] = barHover;

        Colour stripe = frame.Mix(accent, dark ? 0.28 : 0.2);
        b["StripeSelectedBrush"] = stripe;
        b["StripeSelectedIconBrush"] = text.Mix(accent, 0.55).Legible([stripe, row], Marks, dark);
        Colour tab = palette.FlatTabs || !dark ? editor : panel.Mix(accent, 0.14);
        b["TabActiveBrush"] = tab;
        b["ChosenMarkBrush"] = Solid("chosenMark", accent.Legible([panel, frame, tab], Marks, dark));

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
            "FieldHoverBorderBrush", "ComboBoxDropDownGlyphForeground", "MenuFlyoutItemKeyboardAcceleratorTextForeground");
        Set(accent, "TextControlBorderBrushFocused", "ComboBoxBorderBrushPressed", "ComboBoxBackgroundBorderBrushFocused",
            "CheckBoxCheckBackgroundFillChecked", "CheckBoxCheckBackgroundStrokeChecked");
        Set(accentHover, "CheckBoxCheckBackgroundFillCheckedPointerOver", "CheckBoxCheckBackgroundStrokeCheckedPointerOver");
        Set(accentPressed, "CheckBoxCheckBackgroundFillCheckedPressed");
        Set(accentText, "CheckBoxCheckGlyphForegroundChecked", "CheckBoxCheckGlyphForegroundCheckedPointerOver");
        Set(hover, "CheckBoxCheckBackgroundFillUncheckedPointerOver", "MenuFlyoutItemBackgroundPointerOver", "TreeViewItemBackgroundPointerOver");
        Set(popup, "ComboBoxDropDownBackground", "MenuFlyoutPresenterBackground", "FlyoutPresenterBackground", "ToolTipBackground");
        Set(popupBorder, "MenuFlyoutPresenterBorderBrush", "FlyoutBorderThemeBrush", "ToolTipBorderBrush", "ComboBoxDropDownBorderBrush");
        Set(b["ThumbBrush"], "ScrollBarThumbFill");
        Set(b["ThumbHoverBrush"], "ScrollBarThumbFillPointerOver", "ScrollBarThumbFillPressed");
        Set(row, "MenuFlyoutItemBackgroundPressed", "TreeViewItemBackgroundSelected", "TreeViewItemBackgroundSelectedPointerOver",
            "TreeViewItemBackgroundSelectedPressed");
        Set(textOn, "MenuFlyoutItemForeground", "MenuFlyoutItemForegroundPointerOver");

        // ---- the editor ----
        Colour editorText = text.Legible([editor, current, selection], Words, dark);
        b["EditorTextBrush"] = editorText;
        b["LineNumberBrush"] = muted.Mix(editor, 0.25).Legible([editor], Words, dark);
        b["LineNumberCurrentBrush"] = glance.Legible([editor], Words, dark);
        b["LineBrush"] = current;
        b["EditorSelectionBrush"] = selection;
        b["CaretBrush"] = glance.Legible(codeGrounds, Marks, dark);
        b["Syntax.Link"] = link;
        b["Editor.LinkUnderline"] = Hue("blue");

        // ---- the terminal, on the editor's ground, its colours the palette's hues ----
        b["Terminal.Background"] = editor;
        b["Terminal.Foreground"] = text.Legible([editor], Words, dark);
        b["Terminal.Cursor"] = glance.Legible([editor], Marks, dark);
        b["Terminal.Selection"] = selection;
        string[] ansi = ["red", "green", "yellow", "blue", "purple", "cyan"];
        double up = dark ? 0.07 : -0.07 * 0.6;
        b["Terminal.Ansi0"] = dark ? editor.Mix(text, 0.2) : text.Shift(-0.1);
        for (int i = 0; i < ansi.Length; i++)
        {
            Colour basic = dark ? Hue(ansi[i]) : Hue(ansi[i]).Legible([editor], Marks - 0.1, dark);
            b[$"Terminal.Ansi{i + 1}"] = basic;
            b[$"Terminal.Ansi{i + 9}"] = basic.Shift(up);
        }
        b["Terminal.Ansi7"] = muted.Mix(text, 0.3);
        b["Terminal.Ansi8"] = editor.Mix(text, 0.42);
        b["Terminal.Ansi15"] = dark ? text.Shift(0.08) : editor.Mix(text, 0.32);

        // ---- Git, diffs and files ----
        b["DiffAddedBrush"] = editor.Mix(Hue("green"), dark ? 0.15 : 0.14).Legible([editorText], Words, !dark);
        b["DiffRemovedBrush"] = editor.Mix(Hue("red"), dark ? 0.15 : 0.14).Legible([editorText], Words, !dark);
        b["GitAddedBrush"] = Hue("green").Legible([editor], Marks, dark);
        b["GitModifiedBrush"] = Hue("blue").Legible([editor], Marks, dark);
        b["GitDeletedBrush"] = muted.Mix(panel, 0.15).Legible([editor], Marks, dark);
        b["GitConflictBrush"] = Hue("red").Legible([editor], Marks, dark);
        foreach (string name in new[] { "red", "orange", "yellow", "green", "cyan", "blue", "purple", "pink" })
        {
            b[$"File.{name}"] = Hue(name).Legible([panel], Marks, dark);
        }
        b["File.grey"] = text.Mix(muted, 0.8).Legible([panel], Marks, dark);
        b["File.folder"] = text.Mix(muted, 0.6).Legible([panel], Marks, dark);

        // ---- the code's colours ----
        Colour Code(string role) => palette.Code[role] == "text" ? text : Hue(palette.Code[role]);
        Colour Read(Colour colour) => colour.Legible(codeGrounds, Words, dark);
        Dictionary<string, Colour> syntax = new()
        {
            ["text"] = editorText,
            ["keyword"] = Read(Code("keyword")),
            ["comment"] = Read(Hue("comment")),
            ["docComment"] = Read(Hue("comment").Mix(Code("type"), 0.35)),
            ["string"] = Read(Code("string")),
            ["escape"] = Read(Code("escape")),
            ["number"] = Read(Code("number")),
            ["preprocessor"] = Read(muted.Mix(text, 0.2)),
            ["type"] = Read(Code("type")),
            ["struct"] = Read(Code("struct").Mix(text, 0.25)),
            ["method"] = Read(Code("method")),
            ["variable"] = Read(Code("member")),
            ["constant"] = Read(Code("number")),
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
        return new ThemeColours(b, syntax, dark);
    }
}
