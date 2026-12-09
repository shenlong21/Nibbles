# Status

Where Nibbles stands: what is built, what is known to be wrong or unchecked, and what is planned. `REQUIREMENTS.md` says
what it should do; this says how far it has got. Version 0.1.1 is released (2026-12-08);
0.1.0 was a preview.

## How this is being worked

Early work added features faster than it finished them, and the look drifted from its references one colour at a time. From
here:

1. **Finish before adding.** No new feature until the screens that exist look and behave right.
2. **Colours come from a palette,** never by hand (`docs/themes.md`). A look is compared with its reference as a whole
   window, in every state, not one control at a time.
3. **Say what was seen.** A change is marked checked only if it was run and looked at; what was only built or tested is
   listed under *Not yet checked*.
4. **The reference is Passenger** (https://github.com/Zaneris/passenger, MIT) for the look, VS Code for the keys.

## Passenger's themes (merged 2026-12-09)

All thirteen themes Passenger comes with, with their colours, shapes, fonts, pictures and layouts; High Contrast follows
the system. What they are made of: `docs/themes.md`; what was done differently: `docs/passenger-decisions.md`.

**Checked** by the tests and by looking at their pictures: every variant's contrast, shapes and tabs of several themes,
Moss's, Sorbet's, Nocturne's and Orbit's pictures, the layouts of Orbit, Ledger, Cubicle and Slate. The built app was
started with Ledger, Orbit, High Contrast and Phosphor and stayed up.

**Not checked:** nobody has used the themes in the running app (no look at it, no clicks); a real Windows contrast theme
turned on and off; themes' own fonts where installed (only Cascadia was); menus, popups and dialogs in the new shapes;
dragging the dividers of a split side or panel; dragging a terminal out and back with the panel split; light variants of
most themes by eye; Linux.

## Stability week: paste crash and crash log (branch `fix-paste-crash`)

Only bug fixes and stability until the owner says otherwise (one feature is allowed first: an unsaved file from Ctrl+N or
a double click on the tab bar, no restart survival).

- **Paste ended the window** (found 2026-12-09 in the Windows Event Log): the app never called `BackgroundWork.Install`, so
  Ctrl+V threw in the editor. Fixed in `App`; `PasteTests` fails without it.
- **Crash log:** `Core/State/CrashLog` writes `crash.log` in the data folder (`%APPDATA%\Nibbles` on Windows,
  `~/.config/Nibbles` on Linux; the older half moves to `crash.old.log` past 256 KB). `App/Crashes/CrashHandler` sends it
  the process's unhandled errors, unobserved tasks and `UnawaitedWork`, and goes on after a UI thread's error (an `async void`
  method's) with a line in the status bar; an error that ends the process is told at the next start.
- The log at once showed a fault nobody had seen: `WorkingRing` ran its looping animation with `RunAsync`, which Avalonia
  refuses ("Looping animations must not use the Run method"), 50 times in one test run. It is now a style of the ring's own, as
  Avalonia's docs have looping animations; `WorkingRingTests` holds that it turns and stops. (Whether the old ring turned
  on screen was not found out: the test passed on the old code too.)
- Checked headless: unit tests of the log; a UI-thread error logged, told, and the window kept.
- **Not checked:** a real crash ending the process and the next start's line; the status line by eye; Linux. The log holds an
  exception whole, so a secret in a message would be in it (nothing masks it yet).

## Untitled files (branch `untitled-file`)

Ctrl+N (File → New Untitled File) or a double click on the tab bar's empty room opens an empty "Untitled-N" tab. Save
(Ctrl+S) opens Nibbles' own Save As: a box that starts at the folder being worked in, where a file name, a path from the
folder or a whole path is typed and Enter keeps it (the line under it says where; a folder alone keeps "Untitled-N.txt"; a
file already there is replaced on a second Enter; a folder not yet there is made; under the box the files and folders after the last separator are listed, narrowed as you type: Up/Down choose, Tab completes as far as the names agree, a click or Enter takes the chosen one). The saved file takes the tab's place.
Closing one tab with text asks Save / Don't Save / Cancel; an empty one closes silently. Closing the window asks nothing: the
untitled files with text are there again when the folder is opened (as in VS Code and Zed), an empty one is let go.

- How: the text lives in a scratch file in the data folder, `untitled/<hash of the folder>/Untitled-N.txt`
  (`Core/Files/Scratch`), so what asks a tab for its file keeps working; the editor's autosave writes it. `Core/Files/SavePlace`
  reads what is typed. Not in Local History, not in Reopen Closed Tab or Go to File. Opening another folder in the window
  keeps the old folder's untitled files for its next opening and brings the new folder's.
- Checked headless: Ctrl+N numbering and typing; the double click on the room; the empty and the Cancel / Don't Save closes;
  the typed Save As (Enter, picture) and its path rules (unit tests); a Save given up; window closed and reopened with the text
  back and nothing asked.
- **Not checked:** a crash then restart (text since the last autosave is lost); two windows on one folder (both would open
  the same untitled files); Linux; a real mouse double click; the language of the file stays plain text until saved (no picker
  yet).

## Updates and the 0.1.1 release (2026-12-08)

An installer for Windows and a self-update, modelled on Passenger's (`docs/passenger-decisions.md`). The code is in
`Core/Updates` (the list of releases, downloads) and `App/Updates`; `scripts/package.ps1` makes a release's files and
`.github/workflows/release.yml` publishes them.

- Seen working (2026-12-08), with Velopack's relocatable layout in a scratch folder and a list of releases served from this
  computer (trial versions): 0.9.0 found 1.0.0, downloaded it and restarted into it; "Updated to" was said after; a package with one byte
  changed was refused; with two windows open, closing one installed nothing and closing the last installed 1.0.1.
- Released by `.github/workflows/release.yml` from the tag `v0.1.1`: a normal release (not a pre-release) with the
  installer, the portable zip, the Linux tar, the update package and feed, and `SHA256SUMS.txt`. The owner saw the Linux
  build open on Ubuntu. Every test passes on Windows and on Linux (WSL).
- **Not checked:** the Setup.exe (install, Start menu entry, uninstall); an update from the real GitHub releases, which
  needs 0.1.2; an update with a terminal open (its `OpenConsole.exe` runs from the install's folder); the portable and
  Linux notices on screen; on Linux the terminal, running a script, Git, the language servers and connections by hand.

### For 0.1.2

- **A Linux AppImage that updates itself,** through Velopack as on Windows. Needed: `scripts/package.ps1` and the release
  workflow make it; `VelopackUpdater` takes Linux; the other-windows check and New Window go by the AppImage file, as
  each start runs from a temporary folder of its own. Whether it needs FUSE is to be checked.
- Update an installed 0.1.1 to it before telling anyone else to expect the update.

## Stabilising (branch `stabilize`)

The app run by hand (Windows) on a throwaway repository, before the first release that is given to others.

- Seen working: Source Control's two tabs, Commit and Push to a bare repository on the same disk, both diff views, the
  change bars and their card, Stashes, file history and a commit shown, word wrap keeping a line's indentation,
  Structure, running a PowerShell script, Find in Files, completion with its card, Markdown preview, the menu, the
  command palette, Settings.
- Fixed: a save failing while another program held the file (found by a History test that failed now and then); F5 did
  nothing (running a script had no key); a long signature cut off in cards; Settings' labels out of line; the
  side-by-side headings against the banner; a Markdown heading's badge a dot.
- **Not checked:** Linux; ssh connections; Push to a remote over the network; menus' shadows on a real desktop (the tool
  draws the window itself, so it cannot see them).

## Git extras (merged 2026-12-08)

Discarding single changes, a side-by-side diff and a file's history from Git.

- Checked on Windows, headless: every test; putting changed, added and removed lines back at the start, middle and end of
  a file, with and without a last line break and with CRLF; the change card, the keys and the diff's button; the two
  columns; a file's history through a rename, a commit's changes shown and a version restored; pictures of each.
- Found on the way: the editor had drawn no change bars since the move to Passenger's editor (the gutter column was never
  added, and no test looked); a refresh could move the chosen stash to the newest one; and a list made again between a
  press and its release could lose the click on Pop, Apply, Drop or a History row.
- **Not yet checked:** by hand in a real window; Linux; a history of many commits; merge commits in a history; files that
  are not UTF-8.
- Known limits: the side-by-side view is read only and marks whole lines, not words; a change discarded from a diff is
  taken back through Local History, not Ctrl+Z; a file's history stops at 200 commits.

## Git window (merged 2026-12-08)

Source Control as Passenger's Commit window: tabs Changes and Stashes, tick boxes, one list with new files in it.

- Checked on Windows, headless: every test; committing the ticked files, a new one among them; staging by a box and by
  Space while something is staged; a commit refused leaving files unstaged; amending only a message; a stash opened and
  popped; the folder grouping; the discard menu; pictures of both tabs.
- **Not yet checked:** by hand in a real window; Linux; Commit and Push against a remote; the Amend box and the earlier
  messages list in the window; conflicts during a merge; Apply and Drop from the new buttons; a very long list.
- Ticks are kept while the window is open, not across restarts.

## Panels (merged 2026-12-08)

Structure, Find and Local History.

- Checked on Windows, headless: every test; the Structure of a Markdown file following the caret, edits and tabs; a
  search kept, gone through, run again and closed; usages from the bash and PowerShell servers in the Find window; a
  version listed, compared, restored and the restore undone; what Replace in Files wrote to a closed file being kept;
  pictures of the three.
- **Not yet checked:** by hand in a real window; Linux; Structure of JSON, YAML, bash and PowerShell files; that a
  discard keeps the file first (no test); the "Keep earlier versions" setting; edits made in a Git diff being kept.
- Known limits: the Find window's line numbers do not follow later edits; Local History is by path, so a renamed file
  starts afresh, and a deleted file's versions cannot be opened; it holds each file's text as it is, secrets too, in
  the Nibbles data folder; files over 2 MB are not kept.
- A language server just given a file sometimes answers with no names; the Structure window asks again.

## Passenger's editor (merged 2026-12-08)

`docs/passenger-decisions.md` says why.

- Done: the app is on Passenger's editor and AvaloniaEdit is gone: the tab, the Run button, sticky lines, problems, folding,
  hover, completion, find and replace, the diff and the search preview.
- Checked headless on Windows, by tests and by looking at their pictures: typing, undo, autosave, find and replace, hover,
  problems, sticky lines, wrapped lines keeping their indent, the diff, the search preview, and completion from the real
  PowerShell server.
- Tried by hand in a real window on Windows: the editor and the terminal look right.
- **Not yet checked:** Linux, very large files, an input method, the git change marks in the
  gutter, and how folding feels by mouse.
- Known: JetBrains Mono is carried twice (the editor's project embeds its own). A long line in a completion's card scrolls
  sideways where the old popup could hang past the window.
- To look at: `LargeText` was made for AvaloniaEdit; the new editor may not need it.

## Side panels (merged 2026-12-08)

Explorer, Source Control and Connections are built from the same parts, after Passenger's explorer; the rules are in
`docs/side-panels.md`.

- Checked headless on Windows, by tests and by looking at their pictures in light and dark: the three lists, the filtered
  Explorer, a chosen change with its button, an opened stash, and the header's three buttons.
- **Not yet checked:** by hand in a real window (the hover over rows and headings, the menus, the keys on a heading),
  Linux, a narrow panel, and a long list scrolling.
- The stripe takes Passenger's spacing and chosen mark: checked by a test and a headless picture in light, not yet seen in
  a real window. Passenger also puts buttons that do not fit behind a More button; ours has five and does not.
- The splitters draw their own ground and line: a test reads the line's pixels beside the problems, and the picture was
  looked at in light. Their highlight under the pointer shows for the first time and has not been seen.
- Problems and the terminal share a bar (`BottomView`): checked by a test and headless pictures in light. Not seen: dark,
  a narrow window, many terminal tabs, and the Copy password button of a connection's terminal.

## Larger everyday things (merged 2026-12-08)

- Checked on Windows, headless: every test; an `.editorconfig` trimming, ending the file and setting the indentation with
  the caret left where it was; Replace in Files asked, done and undone in the open file; Back and Forward across a jump
  and two files; find in a terminal; a failed command marked and stepped to in PowerShell, and told in Git Bash; Go to
  Symbol over Markdown, bash and PowerShell, Find Usages over bash and PowerShell (the real servers); pictures of each.
- **Not yet checked:** by hand in a real window; Linux; the mouse's side buttons; `charset` and `end_of_line` of an
  `.editorconfig`; command marks with a prompt theme (oh-my-posh and the like); symbols of JSON and YAML; usages across
  several files.
- Known limits: Back's places are line numbers, so edits above one move it; a diff's save and a rename's edits to closed
  files do not follow the `.editorconfig`; the terminal's find reads what is there when typed, not output that comes
  after.

## Dialogs (merged 2026-12-08)

- Checked on Windows, headless: every test; cloning a local repository, a failed clone leaving nothing, a folder with
  something in it refused; About; Go to Line `3:4`; the question where a folder opens; the delete question; pictures of
  About, Clone, both questions and Settings.
- **Not yet checked:** by hand in a real window; Linux; cloning over the network, its progress and stopping it midway; a
  new window actually starting from the question; the list of files when discarding several; a push to a real server that
  wants a password or passphrase.
- Fault found: Windows' own OpenSSH waits for ever for a passphrase when there is no console (seen with `ssh-keygen` on a
  throwaway key). Git is now told to ask a program that is not there, so it fails at once.

## Small everyday things (merged 2026-12-08)

- Checked on Windows, headless: every test; F8 on a JSON mistake; Ctrl+Tab once and twice; pinning then Close All; the
  list of tabs narrowed; indentation converted; a file saved as Windows-1252; pictures of the switcher, a pinned tab, the
  tab list and the indentation menu.
- **Not yet checked:** by hand in a real window (above all that letting Ctrl go picks), Linux, reopening in another
  encoding, a pinned tab across a restart, and Go to File's order.
- Fault found: the palette's field reports its cleared text late, which reset a choice made at once. The switcher's test
  holds it.

## The rest of the menus (merged 2026-12-08)

- Checked on Windows, headless: every test; a copy pasted and a cut file moved; hiding and restoring the panels; a
  picture of the Explorer's menu.
- **Not yet checked:** by hand in a real window, Linux (Delete there too), the terminal's Select All, Find in Folder,
  Add to `.gitignore` from the Explorer, Maximise Bottom Panel, the menu bar's new items and the two web pages.
- Not built: comparing two files, saying why a menu item is greyed, and opening a log (Nibbles writes `crash.log` now; no menu item opens it).

## Project and branch drop-downs (merged 2026-12-08)

Both are the command palette's list, dropped under their button (`Palette`, `PopupLayer.Show(popup, under)`).

- Checked on Windows, headless: every test; opening a folder lately open; making a repository; switching a branch after
  being asked; typing to narrow; merge, delete and new-from in Git's own tests; pictures of both.
- **Not yet checked:** by hand in a real window, Linux, a repository with remotes (the remotes' rows) or many branches,
  and the Delete question.
- The branch button now shows "Version control" where there is no repository.

## The editor's own commands (merged 2026-12-08)

Line, comment and caret commands in the menu and palette; zoom; Show Whitespace; Vim keys (off by default, `Modes/`);
each language's comment signs (`Languages`).

- Checked on Windows, headless: every test; the keys for moving, duplicating, deleting and commenting lines; zoom; column
  selection's status item; in Vim mode `j`, `dd`, `i` and `:w`; pictures of whitespace, Vim's command line and Settings.
- **Not yet checked:** by hand in a real window, Linux, an input method or a non-US keyboard (Ctrl+=, Ctrl+/ and
  Ctrl+Shift+\ are named for a US one), and the rest of Vim.
- Vim: `:w`, `:wa`, `:q`, `:wq`, `:e` and `=` are done by the window; others it asks of a host say they are not there.
  Keys the window has (Ctrl+W, Ctrl+O and the like) stay the window's.

## Newer editor, and shell scripts scrolling (merged 2026-12-08)

The editor and text engine are Passenger's at `c89e40903` (0.5.1), with the generator its words need
(`external/passenger/README.md`). Scrolling a `.sh` file jerked: the sticky lines loaded the grammar for every row they
drew. Grammars are now loaded once (`Colouring/Grammars`).

- Checked on Windows: every test; a release publish; headless, the time of a wheel notch in a made-up script (median
  185 ms before, 11 ms after).
- **Not yet checked:** scrolling by hand in a real window, Linux, and what the newer editor brings (tab stops, Find past
  a thousand matches, multi-caret paste, middle-click scrolling), which was not tried.
- Opening the first shell script still waits about a third of a second for its grammar.

## Right-click menus (merged 2026-12-08)

The editor, a file's tab and a changed file in Source Control. Discard puts a file back to what is staged, after asking; a
new file goes to the Recycle Bin on Windows and is deleted elsewhere.

- Checked headless on Windows: by tests, the editor's menu by mouse and Shift+F10, closing other tabs and those to the
  right, and discarding an edit; by pictures, the three menus and the question in light, the editor's in dark. Git's
  discard (deleted and new files included) and ignore are tested against a real repository.
- **Not yet checked:** by hand in a real window, Linux, Copy Path, Show in File Explorer, Open Terminal Here, a new file
  reaching the Recycle Bin, the menu of staged changes and of several chosen files.
- Not built: discarding some lines only; a menu in the diff view.
- Seen on the way, not fixed: the Explorer's Delete asks for the Recycle Bin, which .NET offers on Windows only, so on
  Linux it should fail (not tried). `Files/Trash` is what it would use.

## One look (merged 2026-12-08)

Every area of the window was searched for parts built in place; what was found now comes from the design system, and
`docs/look.md` says what each area is made from. Moved: dialog and form buttons, the two forms, the breadcrumbs, the
window's own buttons, the editor's tab, the find bar's look, the palette's rows, a few weights set by hand. Seven rule
tests fail on the code as it was.

- Checked headless on Windows by tests and pictures: both forms in light and dark; the palette in light and dark; the find
  bar, tabs and shortened breadcrumbs with their menu in light; the title bar's buttons.
- **Not yet checked:** any of it by hand in a real window, Linux, the connection dialog in key-file mode, a stash's compact
  buttons, the breadcrumbs of a file outside the folder, and a very deep path.

## Done

### Editor
- Syntax colours (TextMate grammars) for Bash, PowerShell, Markdown, YAML, JSON and more; folding; sticky lines; breadcrumbs;
  find and replace; word wrap (Alt+Z); line endings and encodings kept; autosave; a change made outside is noticed.
- The kinds of file are one list (`Languages` in Core): the Explorer's icon, the status bar's name, the grammar, the language
  server and Run Script all ask it. A new language is one entry there.
- JSON: format (Shift+Alt+F), and the error underlined as you type; comments only in `.jsonc`.
- Very long lines: a JSON line over a million characters opens laid out in lines; any other is shown in pieces, read only.
  Files over 1 MB, or with a line over 10,000 characters, are shown without colours.
- Problems underlined (wave, dashes, dots by severity), marked down the scrollbar, told on a hover card (Ctrl+Q at the caret).
- Markdown preview (tables, task lists, images), as Passenger's: text 14 on a 21 line, headings 20 and 17, code blocks in a
  box of the field's edge on the editor's ground, tables framed and rounded with the header row on the hover's tint, quotes on a
  grey bar.

### Language servers
- PowerShell (PowerShell Editor Services, over a named pipe), Bash, YAML and JSON: problems, hover, completion, signature help,
  Go to Definition (F12), Rename (F2), Format Document. The completion list is Passenger's: a kind badge per row (`KindBadges`),
  the name in the code font, the server's detail at the row's end, the documentation in a card beside the list. Found on the path or in `%LOCALAPPDATA%\Nibbles\servers`; if missing, a
  banner offers to install it after saying what it will run. A server's questions reach the user in a dialog. A server's fault
  is told in the status bar and never ends the window.

### Git
- The view follows VS Code's Source Control (the owner's choice): the message and Commit at the top; Staged Changes, Changes
  and Stashes as sections that fold, with counts; stage all, unstage all, several rows picked with Ctrl or Shift.
- Changes, stage and unstage, commit, fetch, pull, push, branches, change marks in the margin, through the user's `git`.
- Inline diff; the working tree's changes can be **edited in the diff** (removed lines locked) and are saved to the file as you
  type; staged and stash diffs are read only. An Open file button on every diff.
- Stashes are a section of the view: open a stash to its files and diffs; apply, pop, drop.

### Terminal and connections
- PowerShell and Git Bash terminals in the panel or among the tabs; run a script or the selected lines from the gutter.
- Saved SSH connections per folder, with the password kept encrypted by Windows (on Linux, in the keyring, or a file only
  the user can read), supplied on login, and a Copy password button.

### Problems
- A Problems window under the editor (Ctrl+Shift+M), as Passenger's: the current file's or every open file's problems (each
  file over its problems, its folder and count beside it), errors and warnings shown and hints counted, each severity a
  counted toggle, a filter by text; Enter or a double click goes to a problem. The status bar counts the current file's
  errors and warnings and opens it. Problems and the terminal stand at the stripe's foot and take turns in the bottom panel.

### Navigation and window
- While a terminal has the keys, the window still hears the commands VS Code lets skip the shell (`AppAction.OverShell`): the
  tool windows, Ctrl+B, Ctrl+P, the command palette, Find in Files, the tabs, a new window, Settings. Every other key is the shell's.
- Go to File, Find in Files (a popup, as Passenger's, with case, word and regex toggles and a preview), command palette, Go to
  Line, menus, settings, tips with keys, session restore (tabs, cursors, layout). The palette, the menu and the keys read one
  list of commands.

### Look
- **Themes are palettes.** A palette is a few colours per variant; every colour the window paints is worked out from it and moved
  until it reads (WCAG 4.5:1 words, 3:1 marks), by a port of Passenger's theme generator (`Nibbles.Core/Theming`). Built in:
  **Passenger** (default) and **Dracula**. The user's own are JSON files in `%APPDATA%\Nibbles\themes`. Themes switch live;
  Appearance (System, Dark, Light) is chosen apart from the theme.
- Design tokens (`Design/`) for every size, gap, radius, text size and fade, with tests that fail on a number or a colour written
  in a style or window; shared components (hover card, banner, tips, empty states, splitter, copy button, error stripe).
- Bundled fonts (JetBrains Mono, Inter), own dialog chrome, welcome screen, icon.
- **Built from components, as Passenger is** (`docs/architecture.md`, `docs/passenger-diff.md`): tool windows declared once
  (`ToolWindow`, `ToolHost`, `Stripe`, `ToolPane`); every bar a `ToolbarRow` of `ShrinkingRow`s whose parts give way in turn as
  the window narrows (title bar, headers, terminal bar, dialog strip); the status bar a `StatusBar` whose items are declared;
  every icon button from `ToolButtons`, every tip from `Tips` (keys in parentheses), every command an `AppAction`. Rule tests
  refuse a hand-made copy of each.

### Linux
- Runs on Linux (x64): published from Windows with `scripts/package.ps1 -Runtime linux-x64` as a `.tar.gz` whose `nibbles`
  keeps its executable flag. Seen in WSL's Ubuntu 24.04 (WSLg, 2026-12-04): the window opens on a file and its folder,
  closes when the window manager asks, and saves its session to `~/.config/Nibbles`.
- Off Windows: the terminal's shell is `$SHELL` (else bash), scripts run in `bash` and `pwsh` from the PATH, `ssh` and `git`
  come from the PATH, a folder opens with the system's opener. Paths are told apart by case (`Files/Paths`), where Windows
  ignores it.
- Saved SSH passwords (`Core/Remote/Secrets.cs`): Windows encrypts them; on Linux the keyring keeps them, reached over D-Bus
  by the Secret Service API (`Keyring.cs`, with Tmds.DBus.Protocol, which Avalonia already carries). Where no keyring answers,
  they go to `~/.config/Nibbles/secrets.json`, mode 0600, once the user has agreed (asked once, `Settings.PlainSecrets`). The
  dialog says under the password box where it will be kept. Copy password uses the ordinary clipboard there (Windows' keeps
  it out of its history), cleared after 30 seconds if unchanged. Checked in WSL (2026-12-04) against GNOME Keyring: saved,
  read back, saved again in place of the first (one item, which `secret-tool` reads, labelled "Nibbles: user@host"), and
  forgotten; and with no keyring: the same through the file, 0600. Not yet seen: a locked keyring's unlock prompt.
- A program in the terminal gets its arguments apart off Windows (Windows takes one quoted command line): quoted into one, a
  connection's ssh read "-p" followed by the rest as its port (found on Linux, 2026-12-05). Checked in WSL: ssh started
  through the pseudo-terminal as a connection starts it reads its port, user, host, options and a key path with a space.

### Developer tooling
- CI (`.github/workflows/ci.yml`, GitHub Actions on Windows and Ubuntu): restore, a Release build with warnings as errors, every test, and
  the package published (it uploads nothing; a failed run keeps its test results for 7 days).
- Releases: `.github/workflows/release.yml`, run by hand from a version tag; its dry run publishes nothing (the steps are
  in the README).
- `scripts/package.ps1`: publishes self-contained and packs it with the licence and notices, into
  `artifacts/package/<runtime>/release` (installer, portable zip and update files for Windows; a `.tar.gz` for Linux). It
  tags and releases nothing.
- Rule tests for the design (tokens, brushes, keys, shared components, tool windows placed only through the ToolHost, extensions
  read only by `Languages`) and the layering.

### Measured (Release, Windows 11, 2026-12-02)
- Starts in 0.56 to 0.89 s; 115 MB private working set (190 to 215 MB with shared pages); a 10 MB log opens in about 1 s.

## Known to be wrong

- **No shadow on menus and flyouts** (a hint to the window manager had no effect).
- **A huge one-line file still takes about 560 MB** (the editor lays out whole lines).
- **Source Control writes a folder two ways on Windows:** `src\deep` beside a file in the plain list, `src/deep` on a
  folder's row.
- **Contrast and colour choices are not settled.** Passenger's look is reproduced from its own colours; Dracula is the official
  Dracula palette placed in Passenger's layering (its side panel is lighter than its editor, which Dracula's own is not).
- **Dracula has no light variant of its own.** It borrows Passenger's, whose light takes Passenger Light's own values for its
  text, icon, hover, chosen row, marks and selection (seen running 2026-12-04). Dracula's bright yellow and bright cyan show
  near white in the terminal: that is the official palette.

## Not yet checked

On Linux, not yet seen (WSL has no .NET 10 SDK, and no tool there presses keys in a window): the terminal and its shell,
running a script, Git, the language servers, connections over ssh, a locked keyring's unlock prompt, opening the themes
folder. The tests pass on CI's Ubuntu as on its Windows.

Built or tested, but not seen running (seen on 2026-12-04: Dracula in light; the terminal recoloured when the theme changes in
the same variant; a user's palette file, and a broken one reported in Settings by line and column; the settings migration from
a file that names "Dark" as the theme; restarting with the side panel hidden; the banner shown when a save fails):
- Signature help on screen.
  JSON and YAML were checked on 2026-12-04 (YAML installed by the banner): a local schema's problems (`$schema` in JSON, the
  `# yaml-language-server: $schema=` line in YAML), hover, completion of names and enum values, Format Document.
  PowerShell's server answers signature help only for a place inside a command, not at the space after it where typing asks,
  so in practice it shows none (VS Code's extension, on the same server, is the same).

Checked by hand on 2026-12-07: the save banner's Overwrite and Reload, the splitters' hover colour, editing an old line in
the diff, the stash Drop dialog, Bash hover, a long status bar message, Copy password's "Copied" state; and, once fixed, the hover card kept while the pointer is on it
(it had closed while being reached) and the terminal dragged up as far as it goes.

## Planned

### Next: finish what exists
(See also the first thing to do, above: the audit's fixes come first.)
1. **A theme gallery:** one window with every control and state (tabs, lists, menus, banners, hover card, completion, diff, Git,
   terminal) in the chosen theme, to judge a theme at once and to screenshot after every change.
2. **A polish pass against the references,** screen by screen: explorer, editor with tabs, Git, hover, completion, menus,
   dialogs. Needs reference screenshots at 100% scale in the same states. Includes the contrast complaints (the explorer list,
   the selected row and tab, borders), and the light variants.
3. **Check everything under *Not yet checked*.**
4. **Fix what is under *Known to be wrong*** that can be fixed (menu shadows).

### Not built, from REQUIREMENTS (optional)
- A side-by-side Markdown split (only full-width preview or source, with a toggle).

### Then
- **Inlay hints** (a call's parameter names before its arguments, as Rider's): none of the four servers offers them; PowerShell's
  could be made from its signature help. Deferred by the owner.
- **More of the language server protocol:** code actions and quick fixes, find usages, workspace symbols, semantic colours,
  ShellCheck as the Bash linter (needs `shellcheck`), TOML and other servers.
- **A large-file viewer** (memory-mapped, virtualised, read only) for files the editor cannot lay out.
- TOML and `.env` highlighting, Python, macOS.
- `nibbles .` on the command line (postponed).

### Version 2
- An MCP server (an agent reads and edits files, searches, lists tabs and reads Git status, without running commands,
  committing or pushing).

### Out of scope for version 1
Extensions, a keybinding editor, a debugger, a build or test system, .NET project features, built-in AI chat, a merge conflict
tool, blame, a branch graph, WSL, Explorer right-click.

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
| 15 | Passenger's shared pieces: search box, option toggles, list rows and keys, menus, tags, text roles, the popup layer, the action registry, the working ring (`docs/passenger-diff.md`) |
| 16 | Passenger's architecture: tool buttons and tips, tool windows, toolbar rows that give way, the status bar component; completion with kind badges and a card; Markdown's boxes |
| 17 | the bottom panel made by the ToolHost, the terminal moved to the stripe's foot; Problems; Passenger Light's colours |
| 18 | one look for every tool window's tab (`PanelTabs`); one registry of the kinds of file (`Languages`), which alone reads an extension |
| 19 | JSON and YAML servers checked and their completion fixed; CI on Windows, a packaging script, a rule for the tool windows |
| 20 | every button centres its content; the side panel's drag limits; a sweep of what was unchecked |
| 21 | Linux: shells, programs and paths found and compared as Linux has them; a Linux package; CI on Ubuntu; saved SSH passwords in the keyring, or an owner-only file |
| 22 | release 0.1.0, a preview; the hover card drawn inside the window; the panels stop short of the editor's room |
| 23 | Passenger's thirteen themes: colours, shapes, fonts, pictures and layouts; a right side and split panels |

`git log` has each step.

## Handover: for the next agent

Read `docs/working-agreement.md` (how the owner wants the work done) first, then `CLAUDE.md` (the project rules), `docs/architecture.md` (how the code is put together), `REQUIREMENTS.md`
(what it should do) and `docs/themes.md` (how a look is made).

### What the owner wants, and how
- **Ask when in doubt; do not assume.** This is a standing instruction. Use the question tool for choices that are the owner's
  (what to build, which look, where something goes). Give a recommendation with the question, not a survey.
- **Quality over breadth.** The owner has said, with reason, that the product feels rushed and unfinished next to Passenger.
  Do not add features before the *Next* list above is done. The owner's best feedback is an annotated screenshot (arrows on the
  image); ask for reference screenshots at 100% scale instead of guessing colours from memory.
- **Git panels follow VS Code's Source Control view** (no-nonsense, the owner's words), not Passenger's; the owner sent screenshots of it. Everything else follows Passenger exactly (`docs/passenger-diff.md` lists each component, what is done and what is not).
- **The look:** Passenger's Dark is the default and the reference; Dracula and Passenger's own themes are the others. The IntelliJ/Rider "Darcula"
  look was tried and removed at the owner's request. Keys follow VS Code.
- **No release until told.** 0.1.1 is out and installed copies update from what is published, so do not bump, tag or
  publish until the owner says so.
- **Public repository.** No private or work names, paths or screenshots in anything committed. `reference/` is local only.
- **Do not take actions the owner did not ask for** in their environment (e.g. killing processes by name); installed language
  servers live in `%LOCALAPPDATA%\Nibbles\servers` and are the user's.
- Commit at the end of each small milestone; end commit messages with the attribution line the harness gives.

### Build, run, test
- .NET 10 SDK. `dotnet build src/Nibbles.App`, `dotnet run --project src/Nibbles.App -- <folder|file>`,
  `dotnet test Nibbles.slnx` (`tests/Nibbles.UnitTests` for Core, `tests/Nibbles.Tests` for the rules and the app).
- Warnings are errors; `src/BannedSymbols.txt` and `LayeringTests` hold the build rules (CLAUDE.md lists them).
- **A running copy of Nibbles locks the Debug build** (`MSB3027` on `nibbles.exe`). Use `-c Release` for tests and builds
  meanwhile, and Release when driving the app for screenshots.
- The design-rule tests (`DesignRulesTests`) fail on a number written where a token belongs and on a colour written outside the
  themes; `ThemeTests` fail if a brush the window uses is not made by `ThemeBuilder` or a built-in theme does not read.
  Escape hatch for a line that draws by pixels: `// design-rule: drawn`.

### Looking at the app (what worked)
- A UI-driving tool (Passenger's MCP, `run` with a file argument, then screenshots, clicks and keys by control or by
  coordinates) is how changes have been looked at. Coordinates are in the window's units, not the screenshot's pixels when the
  window is scaled (the screenshot's note gives the ratio).
- **Back up `%APPDATA%\Nibbles\settings.json` and `session.json` before every run, and restore them after;** a test run
  rewrites them (theme, open tabs).
- A dialog opened by the app is a separate window: list windows, then click or type into it by its id. A combo box's popup is
  not in the tree; move through it with the arrow keys and Enter.
- The tool cannot move a real pointer, so **hover by pointer cannot be tested** this way (Ctrl+Q shows the same card at the caret).
  The tool's permission prompt for IDE actions can time out unless the owner answers it.
- Test material: a scratch folder with a `.ps1`, a `.sh` and a small Git repo with one modified file in the temp directory.

### Where things are
- `docs/architecture.md`: the projects, the Core and App feature folders, the controllers and their seams, and the rules
  that hold them. Read it before moving or adding code.
- Brushes are looked up by key (`BrushKeys`). To add a colour: make it in `ThemeBuilder.Build`, add its key to `BrushKeys`.
  To add a theme: a palette JSON (`docs/themes.md`); built-ins go in `src/Nibbles.App/Themes/palettes` (embedded by a glob).

### Things learned the hard way
- **PowerShell Editor Services does not answer over its standard streams** when started as here; it works over a **named pipe**
  (`-LanguageServicePipeName`, the pipe named in the session file). The others (Bash, YAML, JSON) use stdio. Servers may declare
  capabilities late or not at all: ask only for what `Has(...)` says.
- A `JsonNode` taken from a response has a parent: copy it before putting it in another array (`ReadLocations` once crashed the app
  on this). Failures from a server must be told in the status bar, never allowed to end the window (`IsServerFault`).
- Avalonia: style selectors match the exact type (a subclass needs `StyleKeyOverride`); a popup is outside the styled tree; a
  custom `ThemeVariant` cannot key a `FluentTheme` palette; theme dictionaries are replaced in code to switch themes live.
- `LargeText` exists because AvaloniaEdit laid out whole lines (about 1 s and 80 MB per million characters of one line).
- When generating source with a script, a backslash or `
` inside a replacement is turned into a real character: build strings
  with placeholders or `chr(92)`, and check the file compiles. (The repository's shell here has no `python3`; use `py`.)

### The first thing to do
The owner has said what comes next, in this order:
1. **The foundations backlog** in `reference/audit-2026-12-08.md` (local only: it lists unfixed faults of a released build, so
   it is not in the repository). Its fix order: safety first (a save on Linux keeps the file's mode and links; a file with a
   byte order mark and a bad byte must not crash; a crash handler and log; a garbled language server message must end the
   server, not hang it; terminal links), then one locked state store for settings and session and one starter for programs,
   then rules for background work and lock files, then everyday edges, then trusting a folder. Mark each done in that file.
2. **0.1.2** with those fixes, and a Linux AppImage (the owner's wish); release only when told.
3. **Look at the themes in the running app** (see *Passenger's themes* above for what was not checked), fix what shows, and
   build the **theme gallery** (one window with every control and state) to judge a theme at once.
4. The *Next* list below.
