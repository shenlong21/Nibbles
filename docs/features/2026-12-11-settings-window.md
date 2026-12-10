# The settings window, as Passenger's

status: done
branch: feature/settings-window

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-11) "before this, lets do something of the settings window. check ours and what all we are ofering with the
  how passenger is doing it and how we can do it the best."
- A2 (2026-12-11) On the questions: applying "At once (Recommended)"; new settings "Editor (Recommended), General
  (Recommended), Explorer (Recommended), Terminal (Recommended)"; the requirement "Approve".
- A3 (2026-12-11) On the Design's open points: start without reopening "Welcome page (Recommended)"; Ctrl+wheel zoom "On
  by default"; passwords kept unencrypted "Yes, a row (Recommended)"; indentation where nothing says "Later (Recommended)".

## What was compared

**Nibbles now** (`Preferences/SettingsWindow.cs`, `Settings.cs`): one narrow dialog, one long column of 17 rows, each built
by hand, each change in force at once and saved. Theme, Appearance, High Contrast with the system, the themes folder, editor
tabs' place, tool window buttons, font size, show whitespace, Vim keys, trim on save, final new line, local history, where
folders open, Explorer follows the editor, delete without asking, check for updates, the version. Kept in `settings.json` but
changed only from menus and panels, never here: word wrap, the diff side by side, changes by folder, sign-off. No search; no
way to find a setting but to read down the list; nothing says what an `.editorconfig` sets over a row beyond a note.

**Passenger** (`Settings/SettingsDialog*.cs`, `Setting.cs`, `Declared.cs`):
- Pages in a tree down the left under a search box; the chosen page's options at the right. A search keeps the pages with
  an option whose words match (with the pages above them) and shows only those options.
- Every setting is declared once (`Declared`): how it is kept, what it allows (a number's range, a list's values), its page,
  label, search words and note. The window, the search and the clamp all come from that one declaration; a rule holds that
  each setting has its row.
- A row is label, editor, note; a row another setting turns off is greyed with why ("while wrapping is off"); a row an
  `.editorconfig` can say over names its keys and shows what the open folder's `.editorconfig` sets ("indent_size = 2").
- OK, Cancel and Apply: the options edit a copy; what changes the look is previewed at once and undone by Cancel.
- `settings.json` watched, so two windows see each other's changes.
- Pages (settings each): Appearance (theme, look, code colours, window font, scale) with Layout (main menu, editor tabs, tool
  window look, closed tool windows, wide layout, find results); Accessibility (follow system contrast, state palette, sound
  cues); General (reopen projects, confirm before closing, check for updates) with Trusted Folders, Diagnostics; Keymap (a
  keymap chosen, every shortcut rebound); Editor (font, size, line spacing, ligatures, wheel zoom, middle click, caret width,
  line numbers, navigation bar, whitespace, rainbow braces, wrap indent) with Typing (Vim, close tags, ...), Analysis and
  Hints, Code Folding, Saving (save when the window loses focus, reformat, final line break), Code Style, Live Templates;
  Explorer (follow, single click opens, nest files, folder icons); Terminal (shell, font, size, cursor style and blinking,
  copy on selection); Version Control (where diffs open, diff highlighting, changes at checkout); Build, Run and Debug;
  Languages and Frameworks; Agents.

**What is best for Nibbles:** Passenger's shape (pages, search, one declaration a setting, greyed with why, the
`.editorconfig` shown) fits Nibbles' rule that nothing is built for one place: the next setting is one declaration, not a
hand-built row. Its pages for building, debugging, C# style, Godot, Docker and agents have nothing to set in Nibbles yet and
are left out. Apply at once (Nibbles today) against OK/Cancel/Apply (Passenger) is the owner's choice (Q1).

## Requirement

Approved by the owner: 2026-12-11 (A2), with Q1 and Q2 answered as recommended.

The window

- [x] R1 Settings has its pages down the left under a search box, the chosen page's options at the right, as Passenger's. (A1) — evidence: SettingsWindowTests.Pages_stand_down_the_left_under_the_search_and_the_chosen_page_shows_its_rows; pictures settings-appearance-dark/light
- [x] R2 A search keeps the pages with an option whose label, note or search words match, and shows only those options; the page's name matching shows the whole page; nothing matching says so. (A1) — evidence: SettingsSearchTests (unit), SettingsWindowTests.A_search_keeps_only_matching_rows_and_says_when_nothing_matches; pictures settings-search, settings-nothing
- [x] R3 Each setting is declared once (where it is kept, what it allows, its page, label, note, search words), and the window, the search and the loading's clamp all come from that; a rule test fails a setting kept in `settings.json` with no declaration, or a row built by hand. (A1) — evidence: SettingsRulesTests (four rules), SettingsWindowTests.Each_setting_stands_on_its_page, A_settings_file_written_before_this_loads_with_the_same_meanings_and_the_new_settings_at_their_defaults, The_file_from_before_themes_were_told_from_appearance_still_loads, Settings_json_with_values_out_of_range_loads_clamped
- [x] R4 A row that another setting turns off is greyed and says why; a row an `.editorconfig` can say over names its keys and shows what the open folder's `.editorconfig` sets, as Passenger's. (A1) — evidence: SettingsWindowTests.A_row_turned_off_is_greyed_and_says_why, SettingsLinksTests.Saving_shows_what_the_folder_editorconfig_sets, SettingsLinksTests.A_folder_with_many_lines_says_the_first_and_how_many_more; picture settings-saving
- [x] R5 A change is put in force and kept at once, as now; a row changed from its default has "Reset to default", which puts the default back. (A1, A2) — evidence: SettingsWindowTests.A_change_is_in_force_and_kept_at_once, A_row_shows_Reset_only_while_changed_and_a_toggle_goes_back_to_its_default; picture settings-reset
- [x] R6 Settings opens on a page from elsewhere: a "Settings" link in a menu or a tip can open it at its row (the Explorer's options menu at Explorer, the indentation at Saving). (A1) — evidence: SettingsLinksTests.The_indentation_menu_opens_settings_at_Saving, Local_history_off_links_to_its_row; GeneralSettingsTests.Explorer_options_open_settings_at_Explorer; picture explorer-options

The pages (what Nibbles offers now, placed; then what it gains, per Q2)

- [x] R7 Appearance: theme, light or dark, the themes folder; under it Layout: editor tabs' place, tool window buttons. Accessibility: High Contrast with the system. (A1) — evidence: SettingsWindowTests.Each_setting_stands_on_its_page, Each_page_is_drawn_dark_and_light
- [x] R8 Editor: font size, whitespace, word wrap (now only in the View menu); Typing: Vim keys; Saving: trim, final new line. (A1) — evidence: SettingsWindowTests.Each_setting_stands_on_its_page, A_row_shows_Reset_only_while_changed_and_a_toggle_goes_back_to_its_default (word wrap)
- [x] R9 Explorer: follows the editor, delete without asking. Version Control: diff side by side, changes by folder, sign-off (now only in the panel). General: where folders open, local history, updates; the version goes to an About line at the foot. (A1) — evidence: SettingsWindowTests.Each_setting_stands_on_its_page, What_was_only_in_the_panels_is_set_here_and_the_panel_follows, The_version_stands_at_the_foot_and_Close_closes
- [x] R10 Editor gains font family, line spacing, ligatures, line numbers and Ctrl+wheel zoom, each one declaration with a test that the editor follows it. (A2) — evidence: EditorSettingsTests (The_font_family_is_the_one_chosen_in_an_open_editor_and_a_new_one, Line_spacing_sets_the_height_of_a_line_in_an_open_editor_and_a_new_one, Ligatures_are_on_or_off_in_an_open_editor_and_a_new_one, Line_numbers_show_or_not_and_the_editor_is_laid_out_again, Ctrl_wheel_changes_the_size_through_the_settings_when_on_and_does_nothing_when_off); picture editor-font-spacing-no-numbers.png
- [x] R12 Terminal gains its shell, font, size, cursor style and copy on selection, each with a test that the terminal follows it. (A2) — evidence: TerminalSettingsTests (A_new_terminal_starts_the_chosen_shell_and_an_open_one_keeps_its_own, The_terminal_font_is_its_own_else_the_code_font, The_terminal_size_is_its_own_or_follows_the_editors, The_cursor_takes_the_chosen_shape_and_a_picture_shows_it, A_selection_is_copied_only_while_copy_on_selection_is_on)
- [x] R11 General gains reopen the last folder at start and confirm before closing; Explorer gains open a file with one click; each with a test that the app follows it. (A2) — evidence: StartFolderTests (reopen on and off; App.axaml.cs calls StartFolder.Choose with settings.ReopenLastFolder), GeneralSettingsTests.Closing_asks_while_confirm_is_on_and_not_when_off, One_click_opens_a_file_only_while_it_is_on, With_one_click_off_a_double_click_opens_the_file

For every item: a window test and a picture beside Passenger's Settings (no picture of it in `site/images`: taken from
Passenger by the owner, or judged against its code).

Not in this feature: a keymap page that rebinds shortcuts (its own ledger, it needs the shortcuts kept as data); trusted
folders (waits for folder trust); the theme picker's code colour schemes and Open VSX themes (with the theme sync, STATUS
Next 5); two windows seeing each other's changes (the foundations backlog's one locked state store).

## Questions

- Q1 Apply at once as now, or OK, Cancel and Apply with the look previewed as Passenger? At once is simpler and Nibbles' way
  today; Passenger's lets a theme or font be tried and given up. (Recommended: at once, with a "Reset to default" on each
  changed row.) Answered (A2): at once (R5).
- Q2 Which new settings, from Passenger's, in this round? Cheap and useful for scripts and text: editor font family, line
  spacing, ligatures, line numbers, wheel zoom; reopen the last folder at start, confirm before closing; the Explorer opens a
  file with one click; the terminal's shell, font, size, cursor and copy on selection. (Recommended: all of these.)
  Answered (A2): all of them (R10, R11, R12).

## Design

By the `architect`, 2026-12-11. Read against Passenger's `Settings/Setting.cs`, `Declared.cs`, `OptionRow.cs`,
`FolderEditorConfigs.cs`, `SettingMembers.cs`, `SettingsDialog.cs`.

**Said first (the R items as written against what Nibbles already does):**
- **R11 "gains" two things Nibbles already does.** Nibbles reopens the last folder at start (`App.axaml.cs`) and the
  Explorer already opens a file on one click (`ExplorerController`, `ListActs.Click`). Both become settings that default
  *on*, so nothing changes for the owner until one is turned off. Turned off: the Explorer opens a file on a double click
  (a click only picks the row). For the start, Nibbles always has a folder open, so "off" must open some folder: the
  design opens the person's home folder with the Welcome page (Q3 below).
- **R6 "a link in a tip":** a tooltip cannot be clicked. The links go in menus and in an empty panel's link
  (`EmptyState`); a tip may name the place ("Settings › Editor › Saving") but holds no link.
- **R6 "the indentation at Saving":** Nibbles has no indentation setting, only the status bar's menu and `.editorconfig`.
  The indentation menu gets "Settings…", which opens Saving, where the `.editorconfig` rows are. A row for "indent where
  nothing says" is not in any R item (Q4).
- **R3 and the values kept that are not choices:** `FontSizeChosen`, `InstallingUpdate` and `PlainSecrets` are kept in
  `settings.json` and none has a row today. Each is declared *without a row* (as Passenger allows), so the rule still holds
  that every member kept is declared. Whether `PlainSecrets` should get a General row is Q5.

### How it works, as the person sees it

Settings (the same `AppAction`, the gear and File › Settings) opens a dialog as wide as `PopupFrame.Widest`, tall
`Sizes.DialogTall`, resizable down to the window's least size. At the left, under a search box, the pages as a tree; at the
right the chosen page's name and its rows; at the foot "Nibbles 1.2.3" (the About line, `caption muted`) and Close.

Pages, in Passenger's order and names: **Appearance** (Theme, Light or dark, the themes folder) › **Layout** (Editor
tabs, Tool window buttons); **Accessibility** (High Contrast with the system); **General** (Reopen the last folder at
start, Confirm before closing, Where folders open, Local history, Check for updates); **Editor** (Font, Font size, Line
spacing, Ligatures, Line numbers, Ctrl+wheel zooms, Show whitespace, Word wrap) › **Typing** (Vim keys) › **Saving** (Trim
space at line ends, End with a new line); **Explorer** (Always select the opened file, Open a file with one click, Delete
without asking); **Terminal** (Shell, Font, Font size, Cursor, Copy on selection); **Version Control** (Diffs side by
side, Changes by folder, Sign off commits).

A row is label, editor, note (Passenger's `OptionRow`): a check box, a number box (with its unit, and for the terminal's
font and size a "Same as the editor" check that greys the box), a drop-down, or a font list (the carried JetBrains Mono
first, then the installed families, found off the UI thread). Each change is in force and saved at once (R5); a row whose
value is not its default shows a "Reset to default" link under it. A row another setting or the system turns off is
greyed with one line saying why (Theme and Light or dark "while the system asks for high contrast and High Contrast is
on"; Delete without asking "nothing on this computer keeps what is deleted"). A row an `.editorconfig` may say over
names its keys in its note ("An .editorconfig's trim_trailing_whitespace says over this") and, under it, what the open
folder's files set ("./.editorconfig sets trim_trailing_whitespace = true for [*]", at most 4 lines, the last "and N more").

Typing in the search keeps the pages with a row whose label, note, search words or page path match every word typed
(ordinal, case ignored), the pages above them opened, and shows only those rows; the first kept page is chosen. A page
name matching keeps all its rows (its path is part of each row's text, as Passenger's `Seen`). Nothing kept: the tree
gives way to `EmptyState` "No settings match". A page with no rows of its own (none in this round, but the tree allows
it) lists links to the pages under it.

Opened from elsewhere (R6): the Explorer's ⋮ Options gets "Explorer Settings…", the indentation status menu "Settings…"
(Saving), and History's "Local history is off" empty state a link to General at Local history. The dialog opens on that
page with the row scrolled into view and its editor focused.

### Where things live

**Core, `src/Nibbles.Core/Preferences/` (namespace `Nibbles.Core.Preferences`, no Avalonia)** — the shape, generic over the
kept object `T` (`where T : class, new()`), so `Nibbles.UnitTests` can test it with a store of its own:
- `Setting<T>`: `Member` (the JSON name, given as `nameof(Settings.X)`), `Row` (`SettingRow?`), `IsDefault(T)`,
  `Reset(T)`, `Clamp(T)`, each with Passenger's defaults (the default is `new T()`'s value) and an optional override (font
  size's default is "no size chosen", see below). Kinds: `ToggleSetting<T>` (bool), `NumberSetting<T>` (double: least,
  most, step, decimals, unit; optional `Follows` words for a nullable number that follows another value while null),
  `ChoiceSetting<T>` (string values, each with the words shown, the list given by a function so Theme can list the palettes
  found; an unknown value clamps to the default), `TextSetting<T>` (string?, blank kept as null; for `InstallingUpdate`),
  `FontSetting<T>` (a family name or null for "as the theme" / "same as the editor"; Core says only that; the list of
  families is Ui's). `Value<V>(T)` and `Set(T, V)` are typed on each kind.
- `SettingRow(string Page, string Label, string? Note, string SearchWords)` with `When` (`SettingWhen<T>(Func<T,bool>
  Holds, string Why)`) and `Over` (`EditorConfigOver(IReadOnlyList<string> Keys)`, the note's words made from the keys).
- `SettingsPage(string Id, string Name, string? Parent)` and `SettingsPages` (the tree: `PathOf`, `Under`).
- `SettingsSearch.Keep(pages, settings, query)` → the kept pages (with those above them), the kept settings, and
  `Nothing`. All of R2 is here, unit-tested.
- `DeclaredSettings<T>`: the list in order, `Clamp(T)` (every declaration's clamp: the one load-time clamp), `Of(member)`.
- `State/StartFolder.Choose(given, isFile, lastFolder, reopen, home)` → the folder to open (the start's choice taken out
  of `App.axaml.cs` so R11 is a unit test).

**Nibbles.Editor** — `FolderConventions.ReadAsync(string folder, IReadOnlyList<EditorConfigOver> overs)` (in
`src/Nibbles.Editor/FolderConventions.cs`): Passenger's `EditorConfigLines.Read` cut down. It walks the folder for
`.editorconfig` files (`Workspace.Find`, which skips build folders), reads them and those above with Passenger.Text's
`EditorConfigFolder.Read` (already in `external/passenger`, which only the editor stands on, so not Core), and returns per
`EditorConfigOver` the `SetKey.Said(folder)` lines, at most 4. Run off the UI thread; read once each time Settings opens
(not watched while it is open: Passenger watches, decision below). `CodeEditors.Apply(CodeEditor, EditorLook)` puts the
editor's settings on any editor (`EditorLook` record: size, line spacing, ligatures, line numbers, wheel zoom, wrap),
invalidating the editor's measure where a plain property (`ShowLineNumbers`) does not.

**Nibbles.Ui (shared parts, each general)**
- `OptionRow` (new, `Controls/OptionRow.cs`), Passenger's: label column `Sizes.FormLabel`, editor up to
  `Sizes.OptionEditor`, stacked when narrow, under the editor the note, the greyed-why line, the said-over lines (`caption
  muted`, the lines `code`) and the "Reset to default" link. Made only through `FormRows.Setting(...)`, so
  `FormsAreLaidOutOnlyByFormRows` keeps holding every form.
- `SettingEditors.For<T>(Setting<T>, T, Action changed)` (new, `Controls/SettingEditors.cs`): the editor control from a
  declaration's kind; the font list fills itself off the UI thread through the project's unawaited-work helper.
- `OptionPages<T>` (new, `Controls/OptionPages.cs`): search box (`SearchBox.Of`), page tree (a `ListBox` with the `rows`
  class, each row a `ListRow.Tree`, keys by `ListKeys`), page heading (`paneTitle`), the rows scrolled, `EmptyState` for
  nothing matching, a `HairlineSplitter`-free hairline between the panes (`Hairlines.Width`, brush by name). API:
  `Query`, `Page`, `Show(page, setting?)`, `Shown` (labels of the rows shown), `Listed` (pages listed), `SayOver(over,
  lines)`, `Changed` (event). After each change it re-reads every row's `When` and Reset link (one change may grey
  another). Its own words ("Search settings", "No settings match", "Reset to default", "Same as the editor") are constants
  at its top, as `Dialogs` keeps "Don't ask again".
- `Buttons.Link(words, run)` (new): the one way to make a link button (`flat link`); `EmptyState` and `PopupTitle` keep their
  own until touched.
- `DialogWindow(title, width, height)` (new overload): a fixed-size, resizable dialog, least size `Sizes.WindowLeastWidth`
  and `WindowLeastHeight`.
- Tokens (C# and `Tokens.axaml` both): `Sizes.DialogTall` (640), `Sizes.PagesColumn` (220), `Sizes.OptionEditor` (400),
  `Sizes.NumberField` (140); `TextSizes.EditorLeadingLeast` (1.0), `EditorLeadingMost` (2.0). `ResourceKeys.TerminalFont`.
  No new style class, icon or brush is needed; if one is, it goes to its home.

**App, `src/Nibbles.App/Preferences/` (a view: no controller; it edits `Settings` and nothing else)**
- `SettingsPages.cs`: page ids (consts) and the tree, names from `SettingsWords`.
- `SettingsWords.cs`: every word of the window, its rows, notes, search words, choices, whys, the links' "X Settings…",
  and the close question's words (one home, written once; the groups after the foundation only read it).
- `Declared.cs`: every setting of `Settings`, one `static readonly` each, in page order; rowless ones last.
- `SettingsWindow.cs`: a `DialogWindow` holding `OptionPages<Settings>` over `Declared.All`, the foot as above.
  `new SettingsWindow(settings, folder, page?, setting?)`; the eight callbacks go.

**App, `Settings.cs`** — the new members with today's behaviour as default: `EditorFont` (string?, null), `LineSpacing`
(`TextSizes.EditorLeading`), `Ligatures` (false), `LineNumbers` (true), `WheelZoom` (false), `ReopenLastFolder` (true),
`ConfirmBeforeClosing` (false), `OpenOnOneClick` (true), `TerminalShell` ("PowerShell", a `ShellType` name),
`TerminalFont` (string?, null: the editor's), `TerminalFontSize` (double?, null: the editor's, zoom included, as today),
`TerminalCursor` ("Block", a `CursorShape` name), `TerminalCopyOnSelection` (false). No member is renamed or changes
meaning; System.Text.Json fills a missing member with its default, so old files load. `Load` keeps the old Theme
migration and then calls `Declared.Clamp`, which replaces the hand-written font-size clamp.
`Change<V>(setting, value)` (and `Reset(setting)`) sets, saves and raises `Changed(Setting<Settings>)`. **Every** place that
changes a setting goes through it: the View menu's Word Wrap, `ModesController` (whitespace, Vim), zoom, the Explorer's
Options toggle and delete question, Source Control's by folder and sign-off, the diff's side by side (Source Control and
History), where folders open, the password question, updates. So the window, the menus and the panels are always alike.
Font size: its declaration's `IsDefault` is "no size chosen" (`!FontSizeChosen`), its editor shows `EditorSize` (the
theme's size where none is chosen), setting it sets `FontSizeChosen`, Reset clears both.

**App, putting a change in force** — `Shell/MainWindow.Settings.cs` (new partial) subscribes to `settings.Changed` and
sends each change to the one place it acts: theme, light or dark, contrast → `ApplyTheme` (and `OpenAsThemeSays` as
`ChooseTheme` does); editor tabs, tool window buttons → `FollowTheme`; editor font, terminal font → `Themes.UseFonts`
(`ResourceKeys.CodeFont` from `EditorFont` ?? the theme's; `ResourceKeys.TerminalFont` from `TerminalFont` ?? the code
font; `TerminalHandle` binds to `TerminalFont`); editor size, line spacing, ligatures, line numbers, wheel zoom, wrap →
`FollowEditorSettings()` (every `EditorTab` and `DiffTab`, and the terminal's size while it follows); whitespace, Vim →
`modes`; terminal shell, cursor, copy, size → `terminal.FollowSettings()`; by folder, sign-off → `scm.FollowSettings()`;
updates → `updates.SettingChanged()`. The rest are read where they act (trim and final line on save, local history, where
folders open, delete, follow, one click, reopen, confirm, diff side by side at the next diff). New editors take
`EditorLook` where tabs are made (`MainWindow.Tabs.cs`); `ZoomRequested` from the wheel runs the window's `Zoom`.
Terminals: `New`, `Opened`, `Key` and the panel's + button open `settings.TerminalShell` in place of `ShellType.PowerShell`
(the + menu still offers both); a new `TerminalHandle` takes cursor and copy-on-selection.
Start and close: `App.axaml.cs` asks `StartFolder.Choose`; `OnClosing` asks "Close Nibbles?" with `Dialogs.NeverAgain()`
(ticked: `ConfirmBeforeClosing` off) before today's unsaved-changes question, while `ConfirmBeforeClosing` holds.
Explorer: `IExplorerHost.OpensOnOneClick` read at each click: on, `Click` activates (today); off, `Click` only picks and the
double click (`ListActs.Open`) activates, the tunnel handler that swallows a double click only while on.
`MainWindow.Menu.cs`: `ShowSettings(string? page = null, Setting<Settings>? row = null)`; `IExplorerHost` and
`IHistoryHost` gain `OpenSettings(page, row)`.

### Choices that differ from Passenger (the worker writes them in `docs/passenger-decisions.md`)

1. Changes are in force at once with a Reset on each changed row; no OK, Cancel, Apply or preview (the owner, Q1).
2. The declaration's shape is in Core, generic over the kept object; the declarations are the App's (they name its
   `Settings` and Ui's tokens). Passenger keeps all of it in the App.
3. `Member` is written with `nameof`, not found by serialising (`SettingMembers`); the rule test checks it.
4. The terminal's shell is a choice of the shells Nibbles knows (`ShellType`), not a command line (`ProgramSetting`).
5. Confirm before closing is on or off: each Nibbles window is a process of its own, so Passenger's "when quitting" and
   "every window" are one.
6. The font list is every installed family, not only monospaced ones; a name not installed is kept and shown as such.
7. What an `.editorconfig` sets is read as Settings opens, not watched while it is open.
8. No keymap, trusted folders, code colour schemes, or two windows seeing each other's changes (as the Requirement says).

### R item → proof

Window tests in `tests/Nibbles.Tests/Window/`, unit tests in `tests/Nibbles.UnitTests/`; pictures by `Rig.Shot`, judged
against Passenger's `SettingsDialog` code (no picture of Passenger's Settings is in `site/images`; the owner may give one).

| R | Proof |
|---|---|
| R1 | `SettingsWindowTests.Pages_stand_down_the_left_under_the_search_and_the_chosen_page_shows_its_rows` (`Listed` is the tree in order; choosing Editor shows its labels). Picture `settings-appearance.png`. |
| R2 | Unit `SettingsSearchTests` (label, note, search words, page name keeps the page, ancestors kept, nothing → `Nothing`). Window `A_search_keeps_only_matching_rows_and_says_when_nothing_matches`. Pictures `settings-search.png`, `settings-nothing.png`. |
| R3 | Rule `SettingsRulesTests`: every member `JsonSerializer` writes for `new Settings()` has one declaration (`Member` exists and is unique); every row's page is in the tree; no `FormRows.Row`, `new CheckBox`, `new ComboBox`, `new NumericUpDown` or `new TextBox` in `Preferences/`. Window: each page shows exactly its declarations with rows. Unit `SettingKindsTests` (clamp, unknown choice, reset, IsDefault). App: `Settings_json_with_values_out_of_range_loads_clamped` and `An_old_settings_file_loads` (a file of today's members, and the pre-theme one). |
| R4 | Window `A_row_turned_off_is_greyed_and_says_why` (Delete without asking on a store whose `When` fails; Theme while contrast is in force). Window `Saving_shows_what_the_folder_editorconfig_sets` (Rig folder with an `.editorconfig`). Picture `settings-saving.png`. |
| R5 | Window `A_change_is_in_force_and_kept_at_once` (font size: editor's size and `Settings.Load()`), `Reset_to_default_shows_only_on_a_changed_row_and_puts_the_default_back` (and for font size, the theme's size back). Picture `settings-reset.png`. |
| R6 | Window `Explorer_options_open_settings_at_Explorer`, `The_indentation_menu_opens_settings_at_Saving`, `Local_history_off_links_to_its_row` (page chosen, row in view, editor focused). |
| R7–R9 | Window `Each_setting_stands_on_its_page` (a `[Theory]` row per setting: page and label), and Word Wrap, side by side, by folder and sign-off changed in the window are seen by the View menu and the panel (and the other way). The version on the About line. Pictures of each page. |
| R10 | Window `EditorSettingsTests`: font family (the code font resource and an open editor's `FontFamily`), line spacing, ligatures, line numbers (gutter width changes), Ctrl+wheel zoom (size steps with it on, not off), each on an open tab and a new one. |
| R11 | Unit `StartFolderTests` (reopen on and off, a given folder or file wins). Window `Closing_asks_while_confirm_is_on_and_not_when_off` and its "Don't ask again". Window `One_click_opens_a_file_only_while_it_is_on` (off: a click picks, a double click opens). |
| R12 | Window `TerminalSettingsTests`: the shell a new terminal starts (its title), its font (`TerminalFont` resource and the view), its size and "same as the editor", cursor style, copy on selection (the clipboard after a selection). |

Every new Ui control is used by `LookTests`' dialog pass (the existing `SettingsWindow` cases there move to the new
constructor), so `DesignRulesTests`, `KeyRulesTests` and `LayeringTests` see them; no rule test is weakened.

### Risks

- `ShowLineNumbers` is a plain property of Passenger's editor; changed on an open editor it may not lay out again until
  something else does. `CodeEditors.Apply` must make it (no change to `external/passenger`).
- `FontSize`'s theme default is the one setting whose "default" is not `new Settings()`'s value; its override must be
  tested on Reset, zoom and a theme change.
- The modal dialog and the menus/panels now share `Settings.Change`; a panel that sets its own control from the setting
  and also listens could loop. `FollowSettings()` sets the control only when it differs.
- Walking a large folder for `.editorconfig` files as Settings opens: off the UI thread, lines shown when they land; a
  test that the dialog shows before the walk ends.
- The installed fonts are many: the list fills after the dialog opens, as Passenger's does.

### Open points (for the owner)

- **Q3** With "Reopen the last folder at start" off, which folder does a start with no folder given open? Recommended:
  the home folder, the Welcome page in front (Nibbles has no "no folder" state).
- **Q4** Should Saving gain "Indentation where nothing says" (tabs or spaces, size), which `.editorconfig`'s
  `indent_style`/`indent_size` say over? Not in R10; recommended: a later round.
- **Q5** Should "Keep passwords unencrypted where no keyring runs" (`PlainSecrets`, asked once today) get a General row?
  Recommended: yes, rowless until the owner says.
- **Q6** Ctrl+wheel zoom off by default (today there is none), as VS Code; Passenger's default is on. Recommended: off.

Answered (A3): Q3 the Welcome page in front (the home folder behind it only because Nibbles needs a folder; the Welcome
page and its recent folders are what shows); Q4 later; Q5 a General row now; Q6 **on** by default, as Passenger.

## Plan

Groups by files owned; no file is in two groups. A and B run in turn; C, D, E and F then run at the same time, each in a
worktree of its own branched from B's commit, and are merged back one by one (each runs its tests and the whole suite
after merging). Docs: `docs/passenger-decisions.md`, `docs/look.md` and `docs/side-panels.md` are B's.

**A. Shared parts (foundation, first; its own worktree is fine).** R2, R3 (Core side).
- Core: `src/Nibbles.Core/Preferences/` `Setting.cs` (base and kinds), `SettingRow.cs` (`SettingRow`, `SettingWhen`,
  `EditorConfigOver`), `SettingsPages.cs`, `SettingsSearch.cs`, `DeclaredSettings.cs`; `src/Nibbles.Core/State/StartFolder.cs`.
- Ui: `Controls/OptionRow.cs`, `Controls/OptionPages.cs`, `Controls/SettingEditors.cs`, `Controls/FormRows.cs`
  (`Setting`), `Controls/Buttons.cs` (`Link`), `Controls/DialogWindow.cs` (sized overload), `Design/Sizes.cs`,
  `Design/TextSizes.cs`, `Design/Tokens.axaml`, `Keys/ResourceKeys.cs` (`TerminalFont`), `Styles.axaml` if a style is needed.
- Tests: `tests/Nibbles.UnitTests/SettingsSearchTests.cs`, `SettingKindsTests.cs`, `StartFolderTests.cs`;
  `tests/Nibbles.Tests/DesignRulesTests.cs` (`FormRows.Setting` counted as a form) only if needed.

**B. The window and the settings there are now (after A).** R1–R5, R7–R9; R10–R12's rows (not yet in force).
- `src/Nibbles.App/Settings.cs`; `Preferences/SettingsWindow.cs`, `SettingsPages.cs`, `SettingsWords.cs` (all words,
  those of C–F included), `Declared.cs` (all declarations, new ones included).
- `Shell/MainWindow.Settings.cs` (new: the dispatcher, calling `FollowEditorSettings()`, `terminal.FollowSettings()`,
  `scm.FollowSettings()`), `Shell/MainWindow.EditorSettings.cs` (new: today's `ApplyFontSize` and wrap loop moved here as
  `FollowEditorSettings()`), `Shell/MainWindow.Menu.cs` (`ShowSettings(page,row)`, word wrap and font size through
  `Change`), `Ui/Themes.cs` (`UseFonts` with the chosen code and terminal fonts), `Modes/ModesController.cs`,
  `SourceControl/SourceControlController.cs` (`FollowSettings`, changes through `Change`), `History/HistoryController.cs`
  (side by side through `Change`), `Shell/MainWindow.Explorer.cs` (follow, delete through `Change`),
  `Shell/MainWindow.Connections.cs`, `Shell/MainWindow.axaml.cs` (where folders open through `Change`),
  `Updates/UpdatesController.cs` if touched, `Terminals/TerminalsController.cs` (an empty `FollowSettings()` only).
- Tests: `tests/Nibbles.Tests/SettingsRulesTests.cs`, `Window/SettingsWindowTests.cs`, `Window/LookTests.cs`,
  `Window/ExplorerFollowTests.cs` (new constructor), a settings-file test in `SettingsWindowTests`.
- Docs: `docs/passenger-decisions.md` (the eight choices), `docs/look.md` (the Settings row: `OptionPages`, `OptionRow`),
  `docs/architecture.md` (Core `Preferences/`, the new Ui controls).

**C. Editor (after B, own worktree).** R10.
- `Shell/MainWindow.EditorSettings.cs`, `Shell/MainWindow.Tabs.cs`, `Shell/MainWindow.Modes.cs` (wheel zoom),
  `src/Nibbles.Editor/CodeEditors.cs` (`Apply`, `EditorLook`). Tests: `Window/EditorSettingsTests.cs`.

**D. Terminal (after B, own worktree).** R12.
- `Terminals/TerminalsController.cs`, `TerminalPanel.cs`, `TerminalHandle.cs`, `ITerminalsHost.cs`,
  `Shell/MainWindow.Terminals.cs`. Tests: `Window/TerminalSettingsTests.cs`.

**E. Start, closing, Explorer (after B, own worktree).** R11, and R6's Explorer link.
- `App.axaml.cs`, `Shell/MainWindow.axaml.cs` (`OnClosing`), `Explorer/ExplorerController.cs` (one click, "Explorer
  Settings…"), `Explorer/IExplorerHost.cs`, `Shell/MainWindow.Explorer.cs`. Tests: `Window/GeneralSettingsTests.cs`
  (closing, one click, the Explorer link).

**F. Opening from elsewhere and the `.editorconfig` lines (after B, own worktree).** R4's said-over lines, R6.
- `src/Nibbles.Editor/FolderConventions.cs`, `Preferences/SettingsWindow.cs` (reads and shows them),
  `Shell/MainWindow.Status.cs` (indentation "Settings…"), `History/HistoryController.cs` and `History/IHistoryHost.cs`,
  `Shell/MainWindow.History.cs`. Tests: `Window/SettingsLinksTests.cs`, the `.editorconfig` test in it.

Each group ticks its R items with the test names above and a looked-at picture; the main session runs `dotnet test
Nibbles.slnx` after the last merge.

## Review

By the `reviewer`, 2026-12-11, over `83525e1..HEAD` (78c0d5e).

**Verdict: fail.** One finding blocks (1): an old `settings.json` no longer always loads with the same meaning. The fix is
small. The rest do not block.

**Gates (Debug, the Release copy left running):** `dotnet build Nibbles.slnx -c Debug`: 0 warnings, 0 errors.
`dotnet test Nibbles.slnx -c Debug`: unit 287 passed, 0 failed; window and rules 399 passed, 0 failed. This includes every
rule and feature test the brief names.

**Asks against the R items.** A1 (compare with Passenger and do it best) is covered by R1 to R12. A2 (at once; Editor,
General, Explorer, Terminal; approve) is covered by R5, R10, R11 and R12. A3's four answers: Q4 "later" is honoured. Q5 (a
`PlainSecrets` row) and Q6 (wheel zoom on) are done (`Declared.PlainSecrets` on General; `Settings.WheelZoom = true`), but
neither is named in any R item's evidence. Q3 "Welcome page in front" is only half held (finding 4).

**R items (each test named in the evidence was found and read):**
- R1 holds: `Listed` is the tree in order and the Editor and Saving labels are checked. The pictures were looked at.
- R2 holds: unit tests plus the window's "wrap", "terminal" and nothing searches. The pictures were looked at.
- R3 holds, apart from finding 1: four rules, the old-file and clamp tests, and a `[Theory]` row for each setting.
- R4 holds: Theme and Light or dark are greyed while high contrast is asked. The `.editorconfig` lines and the "and N more"
  line are tested. Delete without asking's `When` is not tested. In `settings-saving` the said-over lines wrap at
  `OptionEditor` mid-phrase ("= true / for *") (finding 9).
- R5 holds: font size and word wrap are in force, kept, and reset.
- R6 holds: the indentation and Local History links open their pages (History's with the row focused). The Explorer link
  opens the page with no row (finding 8).
- R7, R8 and R9 hold through `Each_setting_stands_on_its_page`. `What_was_only_in_the_panels...` covers the panels and the
  About line test covers the version.
- R10 holds for code tabs only (finding 5).
- R11 holds, with weak proof (findings 4 and 7).
- R12 holds. The shell test returns early, and passes, where Git Bash is not installed.

**Findings, most serious first:**

1. **Blocks.** `src/Nibbles.Core/Preferences/Setting.cs:142` (`ChoiceSetting.Clamp`, ordinal) with
   `src/Nibbles.App/Preferences/Declared.cs:23`: Theme is now clamped at load to the palettes found. Before, the name was
   kept and `Themes.Find` (case ignored, `Themes.cs:153`) fell back only while drawing. This breaks two things:
   - A hand-written `"theme":"dracula"` that differs only in case now resets to the default.
   - A user theme whose file fails to load at this start (a JSON typo while editing it, which the themes folder row
     invites, or a folder not yet there) loses its name. The next save of any setting writes the default over it.

   That breaks "old files load with the same meanings". No test covers it. Fix: keep an unknown Theme name, or compare
   case-insensitively and leave a missing palette's name alone. Add a test for each case.
2. Does not block. `src/Nibbles.App/Shell/MainWindow.Actions.cs:253`: "New PowerShell Terminal" still carries
   `Shortcuts.NewTerminal`, but that key (heard by `TerminalsController.Key`) now opens the shell Settings chose. With Git
   Bash chosen, the menu and palette show Ctrl+Shift+` beside a command the key no longer runs. Fix: move the shortcut to a
   "New Terminal" action that opens the chosen shell.
3. Does not block. `src/Nibbles.App/Preferences/SettingsWindow.cs:39`: `folder ?? (Owner as MainWindow)?.FolderShown`. A
   `Preferences/` view reaches into `Shell.MainWindow`, and `ShowSettings` (`MainWindow.Settings.cs:17`) passes no folder,
   although the Design's constructor took it. Pass `Folder` from `ShowSettings` and drop the `Owner` cast. The walk is also
   never cancelled when the window closes: no token is passed.
4. Does not block. R11 "reopen off" is only a unit test of `StartFolder.Choose` plus one call in `App.axaml.cs:44`, which
   nothing tests. Q3's answer was "the Welcome page in front", but `window.Restore(session)` restores the home folder's own
   saved tabs and untitled files where it has any. In that case the Welcome page does not show, against the row's note
   ("Nibbles starts on the Welcome page"). Neither case is tested.
5. Does not block. `src/Nibbles.App/Shell/MainWindow.EditorSettings.cs:26-29`: diff tabs (`DiffTab`, `SideBySideView`)
   and the Find in Files preview (`FindInFilesPopup.cs:297`) take only the size, not line spacing, ligatures or wheel zoom.
   They take the font family through the resource. R10 says "the editor", so it holds for code tabs. Either route every
   `CodeEditors.Create` through `CodeEditors.Apply`, or write the exception in `passenger-decisions.md`.
6. Does not block. `tests/Nibbles.Tests/Window/TerminalSettingsTests.cs:21-22` reads `MainWindow`'s private `settings` by
   reflection; C added `internal Settings Held` (`MainWindow.EditorSettings.cs:11`) for this. A rename fails only at run
   time. Use `rig.Window.Held`.
7. Does not block. `tests/Nibbles.Tests/Window/GeneralSettingsTests.cs:98` raises `DoubleTappedEvent` by hand, because the
   headless input makes no double-tap. That proves the handler, not the gesture. It also sets `settings.OpenOnOneClick`
   directly (line 64); the window reads it at each click, so that is valid.
8. Does not block. `src/Nibbles.App/Explorer/ExplorerController.cs:146` and `IExplorerHost.ShowSettings(string page)`:
   the Explorer link opens the page with no row focused. The Design's links scroll to and focus a row. The R6 test checks
   the page only.
9. Does not block (look). `src/Nibbles.Ui/Controls/OptionRow.cs`: the said-over `code` lines wrap at the editor's
   `OptionEditor` width while the pane has room, which splits "… = true" from "for *" (`settings-saving.png`). The "Reset
   to default" link stands a button's padding right of the note's left edge (`settings-reset.png`).
10. Does not block (code). `src/Nibbles.App/Terminals/TerminalsController.cs:54-57`: `FontSize { set => FollowSettings(); }`
    is a write-only property that ignores its value. Make it a method (`EditorSizeChanged()`).
    `TerminalHandle.cs:78`: `=>Dispatcher` is missing a space.
11. Does not block. `src/Nibbles.App/Shell/MainWindow.axaml.cs:416-430`: once the close question is answered yes,
    `closeAgreed` stays true. If the unsaved-changes question that follows is cancelled, the next close is not asked
    again.
12. Does not block (words in place). `src/Nibbles.Editor/FolderConventions.cs:73` writes "and {n} more", and
    `SettingEditors.cs:15` writes "(not installed)". Both are words outside `SettingsWords`. They are kept as constants
    the way `Dialogs` keeps its own, which is allowed for Ui but not stated for Editor.

**Points asked and found sound:**
- `Settings.Change` is the only way declared members are assigned in `src/Nibbles.App`. A grep for direct assignment and
  for `Save()` found none outside `Settings.cs` (the old Theme migration) and `Declared.cs`. `ChooseTheme` uses `Set` and
  `Announce` on purpose, so the same theme chosen again is applied again.
- Changing the theme while Settings is open cannot leave the Font size row stale: Settings is modal, and Theme and Font
  size are on different pages, whose rows are rebuilt when chosen.
- The docs B touched (`passenger-decisions.md`, `look.md`, `architecture.md`, this ledger) have nothing mangled: LF in the
  index, CRLF only in the working copy as `text=auto` gives, no literal `\n`.
- Core `Preferences/` takes no Avalonia (`LayeringTests` passes).
- New tokens are in both `Sizes`/`TextSizes` and `Tokens.axaml`.
- No private names, paths or emails in the diff.

**Not checked:**
- The app run by hand (no `run` or `app_*` by brief).
- The real double-click gesture on a real desktop (the headless platform's clicks are tested, finding 7).
- Start with reopen off, end to end in the built app (`MainWindow.Start` is tested; `App` only calls it).
- Linux and macOS.
- Fonts listed from a real install.
- A large folder's `.editorconfig` walk timing.
- A picture of Passenger's Settings: judged against its code, which has no Reset link (decision 1 says so).

**Fixed** (after the review, all twelve):

1. Theme keeps a name no palette matches (`ChoiceSetting` `keepsUnknown`, set on Theme in `Declared`), so a name that differs
   in case and a user theme that failed to load keep their name; `Themes.Find` falls back at use. Test:
   `SettingsWindowTests.A_theme_name_that_differs_in_case_or_matches_no_palette_survives_load_and_a_later_save`.
2. Ctrl+Shift+` is the "New Terminal" action (the chosen shell, `TerminalsController.NewChosen`); "New PowerShell Terminal"
   and "New Git Bash Terminal" have no key. Test: `TerminalSettingsTests.The_New_Terminal_command_that_carries_the_key_opens_the_chosen_shell`
   (skips where Git Bash is not installed).
3. `ShowSettings` passes `Folder`; the `Owner as MainWindow` cast and `FolderShown` are gone; the walk is cancelled when
   Settings closes. Test: `SettingsLinksTests.Closing_settings_cancels_the_walk_of_the_folder_and_says_nothing_after`.
4. `MainWindow.Start` (the start path `App` now calls) chooses the folder and restores the tabs only where
   `StartFolder.RestoresTabs` says (a bare start with reopen off shows the Welcome page). Tests:
   `GeneralSettingsTests.A_start_that_does_not_reopen_shows_the_welcome_page_over_the_saved_tabs`,
   `StartFolderTests.Only_a_bare_start_that_does_not_reopen_leaves_the_saved_tabs`.
5. Diff tabs (inline and side by side) and the Find in Files preview take the whole `EditorLook` through `CodeEditors.Apply`
   (`EditorLook.ForDiff` leaves the diff's own number column and keeps its lines level, so no wrap there); the hosts give
   `Look`, not `FontSize`. Test: `DiffTests.The_diff_in_either_view_follows_the_editors_look`.
6. `TerminalSettingsTests` reads `rig.Window.Held`.
7. The double-click test makes two real clicks through the headless input (the second is a click count of 2) and the headless
   platform does raise the gesture: `GeneralSettingsTests.With_one_click_off_a_double_click_opens_the_file` no longer raises
   the event by hand.
8. "Explorer Settings…" opens Explorer at `OpenOnOneClick`, focused: `GeneralSettingsTests.Explorer_options_open_settings_at_Explorer`.
9. The said-over lines take the pane's width and the Reset link's words stand at the note's left edge (`OptionRow`);
   `settings-saving` and `settings-reset` were retaken and looked at.
10. `TerminalsController.FontSize` is gone (`FollowSettings()` is called); the space in `TerminalHandle` is added.
11. `closeAgreed` is cleared when the unsaved-changes question is cancelled. Test:
    `GeneralSettingsTests.Closing_stays_asked_after_the_unsaved_question_is_cancelled`.
12. "and {n} more" is `SettingsWords.AndMore`, given to `FolderConventions.ReadAsync`; "(not installed)" is
    `OptionWords.NotInstalled`, the Ui's own words.

Also: A3's Q5 and Q6 are proved by `SettingsWindowTests.The_passwords_row_stands_on_General_and_the_wheel_zooms_by_default`;
R4's "Delete without asking" greyed where nothing keeps what is deleted by
`SettingsWindowTests.Delete_without_asking_is_greyed_with_its_reason_where_nothing_keeps_what_is_deleted` (it holds only
the arm of the platform it runs on: on Windows the Recycle Bin keeps it, so the row is not greyed).

## Audit

Commits: 4eb5fad (A, shared parts), 6e60ec8 (B, the window and today's settings), fffdda8 (C, editor), 2699128 (F merged,
links and `.editorconfig` lines), ddbb7e4 (D merged, terminal), f422ca6 (a terminal opened from the Explorer takes the
chosen shell), 4d8b0fa (E merged, start, closing, Explorer), 6428af9 (two tests after the merges), 78c0d5e (to review),
dabd960 (the review's twelve findings), b561a62 (the shell tests start from the default shell).

Checked:
- The whole suite at b561a62, Debug: 288 unit and 407 window tests passed, 0 failed; build 0 warnings. The first whole runs
  after the merges and after the fixes each failed once (a menu list and a discarded task; then two shell tests leaving Git
  Bash chosen in the settings the tests share): each was fixed and the suite run again.
- The reviewer read every R item against the asks and every tick's tests (R1–R12 hold); its one blocking finding (a theme
  name lost at load) and the eleven others are fixed, each with a test (Review, Fixed).
- Old `settings.json` files load with the same meanings (three loading tests); every change in the App goes through
  `Settings.Change` (a rule test).
- Pictures looked at: `options-pages-Dark`, `settings-general-dark` (pages, rows in one column, notes, the version at the
  foot), `settings-saving` (the `.editorconfig` lines under Trim, wrapping at the pane), the editor without line numbers,
  the closing question and the Explorer's options menu (by the workers).

Not checked:
- The app used by hand: nobody has opened this Settings in the running window.
- A picture of Passenger's Settings (there is none): the look was judged against its code.
- Linux and macOS (the Recycle Bin arm of "Delete without asking", fonts, the shells).
- The shell tests and the New Terminal test skip where Git Bash is not installed (it is here).
- The cancel of the `.editorconfig` walk from the window's own close, and its time on a large folder.
- Left for later, as the owner chose: indentation where nothing says (Q4), a keymap page, trusted folders, code colour
  schemes, two windows seeing each other's changes.
