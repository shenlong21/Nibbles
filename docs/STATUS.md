# Status

Where Nibbles stands: what is built, what is known to be wrong or unchecked, and what is planned. `REQUIREMENTS.md` says
what it should do; this says how far it has got. Version 0.1.0, not yet released. Updated 2026-12-02.

## How this is being worked

Early work added features faster than it finished them, and the look drifted from its references one colour at a time. From
here:

1. **Finish before adding.** No new feature until the screens that exist look and behave right.
2. **Colours come from a palette,** never by hand (`docs/themes.md`). A look is compared with its reference as a whole
   window, in every state, not one control at a time.
3. **Say what was seen.** A change is marked checked only if it was run and looked at; what was only built or tested is
   listed under *Not yet checked*.
4. **The reference is Passenger** (https://github.com/Zaneris/passenger, MIT) for the look, VS Code for the keys.

## Done

### Editor
- Syntax colours (TextMate grammars) for Bash, PowerShell, Markdown, YAML, JSON and more; folding; sticky lines; breadcrumbs;
  find and replace; word wrap (Alt+Z); line endings and encodings kept; autosave; a change made outside is noticed.
- JSON: format (Shift+Alt+F), and the error underlined as you type; comments only in `.jsonc`.
- Very long lines: a JSON line over a million characters opens laid out in lines; any other is shown in pieces, read only.
  Files over 1 MB, or with a line over 10,000 characters, are shown without colours.
- Problems underlined (wave, dashes, dots by severity), marked down the scrollbar, told on a hover card (Ctrl+Q at the caret).
- Markdown preview (tables, task lists, images).

### Language servers
- PowerShell (PowerShell Editor Services, over a named pipe), Bash, YAML and JSON: problems, hover, completion, signature help,
  Go to Definition (F12), Rename (F2), Format Document. Found on the path or in `%LOCALAPPDATA%\Nibbles\servers`; if missing, a
  banner offers to install it after saying what it will run. A server's questions reach the user in a dialog. A server's fault
  is told in the status bar and never ends the window.

### Git
- Changes, stage and unstage, commit, fetch, pull, push, branches, change marks in the margin, through the user's `git`.
- Inline diff; the working tree's changes can be **edited in the diff** (removed lines locked) and are saved to the file as you
  type; staged and stash diffs are read only. An Open file button on every diff.
- A separate Stash pane: open a stash to its files and diffs; apply, pop, drop.

### Terminal and connections
- PowerShell and Git Bash terminals in the panel or among the tabs; run a script or the selected lines from the gutter.
- Saved SSH connections per folder, with the password kept encrypted by Windows, supplied on login, and a Copy password button.

### Navigation and window
- Go to File, Find in Files, command palette, Go to Line, menus, settings, tips with keys, session restore (tabs, cursors, layout).

### Look
- **Themes are palettes.** A palette is a few colours per variant; every colour the window paints is worked out from it and moved
  until it reads (WCAG 4.5:1 words, 3:1 marks), by a port of Passenger's theme generator (`Nibbles.Core/Theming`). Built in:
  **Passenger** (default) and **Dracula**. The user's own are JSON files in `%APPDATA%\Nibbles\themes`. Themes switch live;
  Appearance (System, Dark, Light) is chosen apart from the theme.
- Design tokens (`Design/`) for every size, gap, radius, text size and fade, with tests that fail on a number or a colour written
  in a style or window; shared components (hover card, banner, tips, empty states, splitter, copy button, error stripe).
- Bundled fonts (JetBrains Mono, Inter), own dialog chrome, welcome screen, icon.

### Measured (Release, Windows 11, 2026-12-02)
- Starts in 0.56 to 0.89 s; 115 MB private working set (190 to 215 MB with shared pages); a 10 MB log opens in about 1 s.

## Known to be wrong

- **No shadow on menus and flyouts** (a hint to the window manager had no effect).
- **A wrapped line does not keep its indentation.**
- **A huge one-line file still takes about 560 MB** (the editor lays out whole lines).
- **The hover card blinked** when it opened under a resting pointer. A fix is in (the card stays while the pointer is on it, and
  does not reopen on a word it was dismissed from) but could not be reproduced with the test harness, which has no real pointer.
- **Contrast and colour choices are not settled.** Passenger's look is reproduced from its own colours; Dracula is the official
  Dracula palette placed in Passenger's layering (its side panel is lighter than its editor, which Dracula's own is not).
- **Light variants have not been looked at since the move to palettes.** Dracula has no light variant of its own and borrows Passenger's.

## Not yet checked

Built or tested, but not seen running:
- Light themes (both); the terminal's recolouring when the theme changes in the same variant; a user-made palette file; the
  settings migration from a file that names "Dark" or "Light" as the theme.
- YAML and JSON language servers (the install and launch code is shared with Bash, which works); signature help on screen;
  Bash hover (the server may have no documentation for most words).
- The banner's Overwrite and Reload buttons, the splitter's hover colour, the copy button's "Copied" state, the stash Drop dialog.
- Editing a line that already existed in the file, in the diff (typing on an added line and the locked removed line were checked).

## Planned

### Next: finish what exists
1. **A theme gallery:** one window with every control and state (tabs, lists, menus, banners, hover card, completion, diff, Git,
   terminal) in the chosen theme, to judge a theme at once and to screenshot after every change.
2. **A polish pass against the references,** screen by screen: explorer, editor with tabs, Git, hover, completion, menus,
   dialogs. Needs reference screenshots at 100% scale in the same states. Includes the contrast complaints (the explorer list,
   the selected row and tab, borders), and the light variants.
3. **Check everything under *Not yet checked*.**
4. **Fix what is under *Known to be wrong*** that can be fixed (menu shadows, wrapped-line indentation).

### Then
- **First release, 0.1.0:** when the polish pass is done and the number is announced. No tag or release before.
- **More of the language server protocol:** code actions and quick fixes, find usages, workspace symbols, semantic colours,
  ShellCheck as the Bash linter (needs `shellcheck`), TOML and other servers.
- **A large-file viewer** (memory-mapped, virtualised, read only) for files the editor cannot lay out.
- TOML and `.env` highlighting, Python, macOS and Linux.
- `nibbles .` on the command line (postponed).

### Version 2
- Multiple cursors; an MCP server (an agent reads and edits files, searches, lists tabs and reads Git status, without running
  commands, committing or pushing); a portable zip, no auto-update.

### Out of scope for version 1
Extensions, a keybinding editor, a debugger, a build or test system, .NET project features, built-in AI chat, a merge conflict
tool, blame, a branch graph, WSL, Explorer right-click, auto-update.

## History

| | |
|---|---|
| Milestones 0 to 8 | requirements; prototypes; app shell; terminal and Run; Git; Markdown, search, palette, sessions; JSON, folding; menus, settings; connections |
| 9 | restyle: fonts, dialog chrome, welcome screen, shared styles, icon |
| 10 | design tokens and the rules that enforce them; shared components |
| 11 | word wrap; very long lines; measured targets |
| 12 | Git polish; the Git and Stash panes |
| 13 | language servers (PowerShell, Bash, YAML, JSON); editing in the Git diff |
| 14 | themes made from palettes (Passenger, Dracula, the user's own) |

`git log` has each step.
