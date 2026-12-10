# The settings window, as Passenger's

status: approved
branch: feature/settings-window

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-11) "before this, lets do something of the settings window. check ours and what all we are ofering with the
  how passenger is doing it and how we can do it the best."
- A2 (2026-12-11) On the questions: applying "At once (Recommended)"; new settings "Editor (Recommended), General
  (Recommended), Explorer (Recommended), Terminal (Recommended)"; the requirement "Approve".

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

- [ ] R1 Settings has its pages down the left under a search box, the chosen page's options at the right, as Passenger's. (A1)
- [ ] R2 A search keeps the pages with an option whose label, note or search words match, and shows only those options; the page's name matching shows the whole page; nothing matching says so. (A1)
- [ ] R3 Each setting is declared once (where it is kept, what it allows, its page, label, note, search words), and the window, the search and the loading's clamp all come from that; a rule test fails a setting kept in `settings.json` with no declaration, or a row built by hand. (A1)
- [ ] R4 A row that another setting turns off is greyed and says why; a row an `.editorconfig` can say over names its keys and shows what the open folder's `.editorconfig` sets, as Passenger's. (A1)
- [ ] R5 A change is put in force and kept at once, as now; a row changed from its default has "Reset to default", which puts the default back. (A1, A2)
- [ ] R6 Settings opens on a page from elsewhere: a "Settings" link in a menu or a tip can open it at its row (the Explorer's options menu at Explorer, the indentation at Saving). (A1)

The pages (what Nibbles offers now, placed; then what it gains, per Q2)

- [ ] R7 Appearance: theme, light or dark, the themes folder; under it Layout: editor tabs' place, tool window buttons. Accessibility: High Contrast with the system. (A1)
- [ ] R8 Editor: font size, whitespace, word wrap (now only in the View menu); Typing: Vim keys; Saving: trim, final new line. (A1)
- [ ] R9 Explorer: follows the editor, delete without asking. Version Control: diff side by side, changes by folder, sign-off (now only in the panel). General: where folders open, local history, updates; the version goes to an About line at the foot. (A1)
- [ ] R10 Editor gains font family, line spacing, ligatures, line numbers and Ctrl+wheel zoom, each one declaration with a test that the editor follows it. (A2)
- [ ] R11 General gains reopen the last folder at start and confirm before closing; Explorer gains open a file with one click; each with a test that the app follows it. (A2)
- [ ] R12 Terminal gains its shell, font, size, cursor style and copy on selection, each with a test that the terminal follows it. (A2)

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

## Plan

## Review

## Audit
