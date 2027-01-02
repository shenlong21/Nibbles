# Where Nibbles' engineering differs from Passenger's

`passenger-diff.md` compares the look. This compares how things work, and says for each difference whether to take
Passenger's way. Read from Passenger's source at `91ab762a2` (2026-12-03), mostly its `CLAUDE.md`, which records its rules
and traps. **Nothing here is decided yet.**

## What went wrong

Nibbles followed Passenger's look and its folder shape, and made its own choice wherever behaviour was concerned: the
quickest thing Avalonia or a library offered. Passenger's choice was read only once ours broke. The hover card is the
example: a popup window was the obvious control, and Passenger had already moved its cards inside the window.

Two causes sit under it:

- **Behaviour cannot be tested.** Passenger drives its whole window headless, with real keys, clicks and hover, and takes
  screenshots from the command line. Nibbles tests logic and design rules only, so a fault like the hover card or the
  terminal covering the editor is found by the owner, by hand.
- **No rule said to look first.** A difference was never written down, so it was never a decision.

## The foundations

| # | Subject | Passenger | Nibbles | What it costs | Verdict |
|---|---|---|---|---|---|
| 1 | Tests of the window | Headless Avalonia with real Skia and input; `--screenshot` with `--key`, `--click`, `--hover`, `--drag` | None | Faults of hover, focus, drag and layout reach the owner | **Take, first** |
| 2 | Popups | Cards and lists drawn on a layer in the window, one placer for all | Hover now so. Completion and its card are AvaloniaEdit's popup windows; the signature card shares the hover's | The same class of fault as the hover card, in completion | **Take** |
| 3 | The editor | Its own `CodeEditor` and rope (`Passenger.Editor`, `Passenger.Text`) | AvaloniaEdit | Wrapped lines lose their indent; a huge one-line file takes 560 MB; every feature is worked around a control we do not own | **Decide after a trial** (below) |
| 4 | Faults | Unhandled and unobserved exceptions are caught, a crash is kept in `logs/crash.log` and said at the next start | No handler at all | A fault closes the window with nothing to report | **Take** |
| 5 | Async work | Analyzers fail `async void`, blocking waits and unawaited tasks; background work is counted so tests can wait for it | 31 `async void`, 27 discarded tasks, no rule | Lost errors, work racing a closing tab | **Take** the rules (needed by 1) |
| 6 | Programs started | All through `ChildProcesses`, with a watchdog, so none outlives the IDE | One starter (`ChildProcesses`), each child ended with Nibbles however it ends (2026-12-28) | Nothing left of the fault | **Taken**, a smaller form (see Programs started below) |
| 7 | An untrusted folder | Nothing of its code runs until the person trusts it | Git and language servers start only in a trusted folder (2027-01-01) | Nothing left of the fault | **Taken**, a smaller form (see Trusting a folder below) |
| 8 | State files | One store: versioned, clamped, debounced, locked across processes, a bad file set aside as `.bad` | Written atomically; one Nibbles writes them for all its windows; a bad file is set aside as `.bad`, a held one is not written over (2026-12-27) | Nothing left of the two faults | **Taken**: the `.bad` copy, and one owner in place of a merge on write |
| 9 | Autosave's safety net | Local History keeps what each save replaced | None, with autosave on | A saved mistake is gone once the tab closes | **Later**: a feature, not a foundation |

## Smaller differences

| # | Subject | Passenger | Nibbles | Verdict |
|---|---|---|---|---|
| 10 | Rules about code | Its own Roslyn analyzers | Regex tests over the source | **Keep**; add analyzers only where a regex cannot see (5) |
| 11 | Colour contrast | A test holds every colour to WCAG AA on what it is read on | None; contrast is a known complaint | **Take** the test |
| 12 | Package versions | Lock files, locked restore in CI | Central versions, no lock files | **Take**, cheap |
| 13 | Control styles | Restyles Fluent too, mapping Fluent's keys once | Restyles Fluent by selectors | **Keep**; map keys when a Fluent size leaks |
| 14 | Docking | Many anchors, drag, kept layouts | Six places (two a side, two under the editor), set by the theme; no drag | **Keep**: Nibbles is meant to be small. A side runs the full height and the bottom panel stands between the sides, a line between (Passenger runs its bottom panel under them) |
| 15 | Language server client | StreamJsonRpc | Hand-written | **Keep**: it is small and does what we ask of it |
| 16 | Publishing | Self-contained, ReadyToRun | The same | No difference (an earlier draft here wrongly said ours was compiled ahead of time) |
| 17 | Themes | Tokens per theme, a tool makes the others | Made from palettes in code | **Keep** |
| 18 | Terminal | Has shell marks, accessibility, a macOS pseudo-terminal | A copy of an earlier shape of it, without those | **Keep**; compare when a terminal fault appears |
| 19 | Git view | The Commit window | The same two tabs, with new files in the one Changes list (the owner's choice) | **Taken** (see Git window below) |
| 20 | Forms and dialog buttons | `FormRows`, `DialogFooter` (order per platform, buttons stack when narrow) | The same form rows; `Buttons` in one order (default, then Cancel), no stacking | **Keep**: our dialogs have two or three short buttons and no macOS build |
| 21 | Breadcrumbs | Path and symbols, in the status bar | Path over the editor, each step a menu; shortened as Passenger's `PathCrumbs` does | **Keep**: ours has no symbols to show |
| 22 | Right-click menus | Built from every action, with submenus (Git, Local History); a tab's actions are told which tab was asked on | Short lists of the window's commands; a right-click brings the tab to the front, so the same commands serve the menu and the palette | **Keep** |
| 23 | Vim mode | The whole of it: command line, quickfix, mappings from a `.ideavimrc` | The editor's Vim keys, off by default; the window does `:w`, `:q`, `:e` and `=` and says no to the rest; Ctrl keys the window has stay its own | **Keep** until someone asks for more |
| 24 | Project and branch drop-downs | Menus with submenus; favourite branches; other open windows | One searchable list for both, as the command palette; choosing a branch or a remote opens a second list; no favourites, no list of windows, no deleting a remote's branch | **Keep**: typing narrows without a second way to build lists |
| 25 | Files cut and copied in the tree | On the system's clipboard, so they paste into the file manager too | Kept by the Explorer for itself; a pasted name that is taken gets "- copy", with no question | **Keep** until someone needs to paste across programs |
| 26 | Pinned tabs and F8 | Pinned tabs lose their close button; F8 walks every file's errors | A pinned tab keeps its × (closing one tab is deliberate); F8 walks the file in front | **Keep**: Problems lists the other files |
| 20 | .NET | 11 | 10 | **Keep** until the trial in 3 says otherwise |

## The editor

This is the one difference that gets dearer with every feature. Twelve files stand on AvaloniaEdit.

- **For taking Passenger's:** it is MIT, and `Passenger.Editor` needs only Avalonia, `Passenger.Text` and parts of
  `Passenger.Core`. Hover, wrapping, folding, markers, the stripe and the gutter come already made to work together.
- **Against:** about 25,000 lines of editor and 11,000 of text, about half of the editor being Vim, accessibility and IDE
  features. Colouring lives elsewhere in Passenger and would be written again. Sticky lines, which Passenger does not have,
  would be rebuilt. We would own what we copy.
- **Not known:** whether it builds on .NET 10, compiles ahead of time, and does better with the huge one-line file.

### The trial (2026-12-07, branch `trial/passenger-editor`)

Passenger's editor and text engine **build on .NET 10 with no change to their code**, and publish self-contained with
ReadyToRun as Nibbles does. Taken: the editor (26,800 lines), the text engine (10,800) and 24 of `Passenger.Core`'s 135
files (4,000). Added by us: the theme key names Passenger generates, and the editor's theme file.

Both editors in one small window, plain text with no colouring, Windows 11, three runs each:

| File | AvaloniaEdit: shown, private memory | Passenger's: shown, private memory |
|---|---|---|
| A short script, wrapped | 133 to 312 ms, 128 MB | 152 to 225 ms, 130 MB |
| A 10 MB log | 249 to 339 ms, 326 MB | 148 to 180 ms, 169 MB |
| The same, wrapped | 264 to 302 ms, 325 MB | 224 to 335 ms, 179 MB |
| 10 MB on one line | not shown within 90 s | 205 to 236 ms, 171 MB |
| The same, wrapped | not shown within 90 s | 214 to 228 ms, 177 MB |

Typing kept to one frame a key in both, wherever the file showed. A wrapped line kept its indentation in Passenger's and
not in AvaloniaEdit, with the option for it set. Nibbles lays a huge one-line file out in lines before AvaloniaEdit sees
it, so its users do not meet the 90 s.

**Not tried:** anything on Linux, and everything Nibbles builds around its editor, which would need writing against the
new one: colouring (Passenger's lives outside the editor), the Run button in the gutter, sticky lines (Passenger has
none), problems, folding, hover, completion (Passenger's list is part of its app), find and replace, the diff, the theme.
Twelve files.

**Recommendation: take it.** The gains are real and the unknowns that could have stopped it did not. Move one editor
feature at a time on the branch, and merge only when the twelve files are all moved.

### The move (2026-12-08)

Done on the branch: the app's editor, diff and search preview are Passenger's, and AvaloniaEdit is gone. Two choices differ
from Passenger: sticky lines are ours (it has none), and the find bar and completion list are ours (its are part of its app).
`docs/STATUS.md` says what is not yet checked.

### Dialogs (2026-12-08)

- **Where a folder opens** is asked only when a folder is open and files are open in it: a window with no folder takes the
  folder and keeps them, since nothing is being left (2026-12-30).
- **"Don't ask again"** sits under the question, not left of the buttons as in Passenger: our dialogs' footer holds only
  buttons.
- **Git's questions** (login, passphrase, new host) are not asked in a window as Passenger does. Git fails and says to use
  the terminal or ssh-agent, which keeps secrets out of Nibbles.

### Larger everyday things (2026-12-08)

- **Trimming on save** is also a setting (off), where Passenger leaves it to `.editorconfig`; it skips Markdown, whose
  trailing spaces mean a line break.
- **Back and Forward** keep line numbers, not anchors that follow edits: far less code, and a place a few lines off is
  still found.
- **Go to Symbol** is a list in the palette, not a popup of its own.
- **Keys** are VS Code's: Alt+Left and Right, Ctrl+Shift+O, Shift+F12, Ctrl+F and Ctrl+Up and Down in the terminal.

### Git extras (2026-12-08)

- **Side by side** is a switch on each comparison, read only, with empty rows to keep the sides level. Passenger's right
  side is the file itself, and bands join the changes; inline editing covers that here.
- **File history** is a Git tab of the History window, beside Local History. Passenger puts it in its Git log, which is
  not taken.
- **The change popup** offers Discard and Show diff. Previous, next and the marking of changed words are not taken.

### Git window (2026-12-08)

- **One list for changed and new files**, as VS Code shows them; Passenger keeps new files under Unversioned Files.
- **While Git's index holds something**, the list is of Staged and Unstaged and Commit takes the index. A tick box then
  stages or unstages. Passenger does the same only for a merge or a partly staged file.
- **Pull, Push, Fetch** stay in the header's menu.
- **Not taken:** tabs for several repositories, signing keys, committing only some changes of a file, links to continue or
  abort a merge or rebase, and the Git log.

### Panels (2026-12-08)

- **Structure and Local History** stand in the one side panel; Passenger has them at the right and the bottom. There is
  one side panel, and a comparison needs the editor's room.
- **The Find window** keeps 8 searches. It has no preview and does not group by kind of use or project.
- **Local History** is by file, not by folder, with no labels: 30 days and 100 versions of each, saves within a minute
  counted as one. Passenger keeps 5 days of activity over a whole workspace. Restoring is one version of one file, in
  the editor, so Ctrl+Z takes it back.

### Updates (2026-12-08)

As Passenger: GitHub's list of releases, drafts and pre-releases never offered; Velopack on Windows with full packages
checked against the feed's SHA-256; installed as the app closes or on a restart asked for, held back while another window
runs; a copy that is not installed only says a newer one is out. Different:

- **Update.exe is started by Velopack itself,** not by a batch file that tries three times. Where it fails, the next start
  says the version was not installed and offers it again.
- **Linux only says a newer release is out.** Passenger swaps its installed folder itself; Nibbles has no install script
  there and has been seen little on Linux.
- **No marking of security releases,** and nothing read from Velopack's log.
- **The updates belong to the owner of the windows,** not to one window that watches and hands them on as it closes. It looks
  once for them all, and installs as the last window closes.

### Themes (2026-12-09)

- **By day the search marks are a clean yellow in every theme** (2026-12-26), as in Passenger's own and Harbour. Its other light
  themes mix them from a yellow dark enough for words, which comes out brown.
- **Nocturne is called Dracula** (2026-12-26), as its colours are Dracula's and people look for it by that name. It keeps the
  Explorer on the left, Dracula's purple accent (Passenger's reading of the VS Code theme makes it grey), and has a light variant,
  Alucard. A kept Nocturne becomes Dracula.
- **Nightjar has a light variant**, Night Owl Light, read as Passenger reads a VS Code theme. Passenger's is dark only.
- **Of what Passenger reads from a VS Code theme, not taken:** a field's edge too faint to see (3:1 is kept), quieter words as strong as
  the words, and an error in the plain words' colour (Night Owl Light).
- **A removed line in a diff is red** in every theme, where Passenger's is grey.
- **A theme is still a palette.** Passenger's files list every token; ours name a shape (`pill`, `card`, `soft`, `square`,
  `stark`, `glass`) and fix only the colours that differ from what is worked out.
- **Tool windows by name** are names written down the stripes. Passenger removes the stripes and puts tabs at the foot of
  each place.
- **A layout's places hold while its theme does, and the person's moves stand over every theme** (2026-12-10, as
  Passenger): a window moved with Move to stays where it was put when another theme is chosen and at the next start, until
  Reset Layout. Open windows and sizes are taken once, as the theme is chosen.
- **Left out:** the windows Nibbles does not have (build, run, debug, tests), `closedWindows` (our windows
  have no close apart from hiding), a picture's `tint` (none of the built-in themes uses one), and Reef, which is a colour
  scheme for code and not a theme of the window.

### Tool windows (2026-12-10)

- **Move to is the only way to place a window** (decision 14 stands): no dragging, no float, no View Mode (Dock, Float,
  Window, Editor Tab). Options has the window's own items, Move to, Maximize or Restore Size, Reset Layout and Hide;
  Passenger's Dock, Auto Hide and Close are not here (a window only hides).
- **One window a place.** A window moved to a place that is taken takes it, and the other is put away, keeping its stripe
  button. Passenger puts several windows in a place with tabs at its foot; that is a later piece.
- **Any window in any of the six places,** a side's `PanelView` at the foot and a bottom `BottomView` at a side. A side window at
  the foot is under its pane's header; a bottom window brings its own.
- **Sizes belong to the area,** as Passenger's (the left side's width, the right's, the bottom panel's height), not to the
  window: a moved window shows at its new area's size.
- **Maximize any place:** a side as wide as the editor's share allows, the bottom as tall, from Options, the double click on a
  header, or the menu's Maximize Tool Window. The size from before is held and never kept in the session.
- **Reset Layout** (Passenger: Restore Default Layout, Shift+F12) brings back the theme's places, sizes and open windows. It
  has no key here, and sits after Maximize in Options.

## Popups, title bar and status bar (2026-12-11)

- **Find Usages opens the Usages popup** (Passenger has Show Usages and Find Usages apart). Its link, or Shift+F12 pressed
  again, keeps the usages in the Find window. The owner chose this over a separate Show Usages command.
- **Find in Files' count and link stand in the popup's title row**, as Nibbles has no scope tabs for them to stand under
  (Passenger puts them on a row under its scopes).
- **The magnifier in the title bar runs Find in Files** until Nibbles has Search Everywhere.
- **The status bar has no solution-wide analysis, and hints are not counted** in the problems' marks.
- **The indentation names only an `.editorconfig` as its source**; Passenger's "detected" and "default" words are not taken.
- **Popups are not resizable** (Passenger's `ResizeGrip`) and are not `FittingFrame`s.

## The settings window (2026-12-11)

Nibbles' Settings is Passenger's in shape (pages down the left under a search box, a declaration a setting, a row greyed with
why, the `.editorconfig` shown). Where it differs, and why:

1. **Changes are in force at once, with "Reset to default" on each changed row.** No OK, Cancel, Apply or preview of the
   look (the owner's answer, ledger Q1).
2. **The declaration's shape is in Core, generic over the kept object** (`Nibbles.Core.Preferences`); the declarations are
   the App's (`Preferences/Declared.cs`), since they name `Settings` and the design's tokens. Passenger keeps all in the App.
3. **A declaration's member is written with `nameof`**, not found by serialising (Passenger's `SettingMembers`);
   `SettingsRulesTests` checks that every member kept has one declaration and every declaration one member.
4. **The terminal's shell is a choice, not a command line** (`ProgramSetting`). "System default" is what Passenger's empty setting is:
   `$SHELL`, else bash, else sh; PowerShell on Windows. After it stand the shells Nibbles knows that are on this computer
   (`TerminalShells`). A kept one that is not there gives way to the system's and stays kept. A `$SHELL` that is no shell to work in
   (`nologin`, `false`) is passed over, and one Nibbles does not know is given no arguments, where Passenger gives every one `-l`.
5. **Confirm before closing is on or off**, asked by each window as it closes; Exit closes the current window alone (the owner's
   answer, 2026-12-27), so Passenger's "when quitting" has no place. A log-off or shutdown is not held up by it.
6. **The font list is every installed family**, not only monospaced ones; a name that is not installed is kept and shown as such.
7. **What an `.editorconfig` sets is read as Settings opens**, not watched while it is open.
8. **No keymap, trusted folders or code colour schemes** in this round. Windows see each other's changes since 2026-12-27.

Also: a button row (the themes folder) is an `ActionSetting`, a declaration that keeps nothing, so that no row is built by
hand; Ctrl+wheel zoom is on by default as Passenger's (the owner's answer, A3).

## The editor's commands (2026-12-11, `docs/features/2026-12-11-editor-commands.md`)

Folds, lines, tabs, Git, Go to Line and moving around are Passenger's commands in Nibbles' shape. Where it differs, and why:

1. **Edit places are line numbers, not anchors**, as Back already keeps (decision of 2026-12-08).
2. **Find Word at Caret leaves the find bar shut** (the owner's requirement); Passenger's shows it.
3. **Delete to Line End and Start never take a line break** ("never past the line"); Passenger's `DeleteToLineEnd` does at
   a line's end. `external/passenger` is not edited, so Nibbles makes its own (`LineEdits`).
4. **Compare With… picks the second file from the Go to File list**, not the system's file picker. It is read-only on both
   sides, where Passenger lets the right side be edited when that file is open.
5. **No Close Unpinned, and Close All leaves pinned tabs open** (the owner's answer, A5); Passenger has both commands and its
   Close All closes pinned tabs.
6. **Commit and Commit and Push are one split button**; Passenger has two buttons.
7. **The fold kinds are asked for when a fold command runs**; Passenger's parser marks them as it reads the file.
8. **Open Folder is Ctrl+K Ctrl+O**, VS Code's, and the window hears two-key keys (the status bar says it waits for the
   second; Escape or any other key ends the wait). Nibbles' editor leaves Ctrl+K chords to the window.

## Bookmarks (2026-12-15, `docs/features/2026-12-15-bookmarks.md`)

1. **The store is split.** Its logic is in Core (`LineMarks<T>`, `BookmarkList`) and the anchors that carry a line with its text
   are in `Nibbles.Editor` (`LineAnchors<T>`), because Core may not take Passenger's `TextDocument`. Passenger keeps both in the App.
2. **Bookmarks are kept in `session.json`'s `FolderState`**, not a `bookmarks.json` per folder: Nibbles has no per-folder state
   folder, and the folder's tabs are kept there.
3. **Two files of one name are told apart by a folder** (`NamesApart`), not a project: Nibbles has no projects.
4. **Keys:** Ctrl+Shift+5 has keys, because nothing here takes it; digit 0 has none (Ctrl+0 is Reset Zoom), so it is in the
   palette only. There is no Alt+2 or Ctrl+` for the window, and no plain-K second key (an `AppAction` holds one chord).
5. **A closed file's row shows its code**, read from disk once and kept until the file changes; Passenger's shows none.
6. **A file deleted in Nibbles loses its bookmarks**, and so does one gone when its folder opens; one deleted outside while the
   folder is open keeps them until then (going to one drops it and says so in the status bar).
7. **A command whose keys cannot run says why in the status bar** (`ShellWords.CannotRun`), for every `AppAction` with a `Why`
   (Back and Forward too); Passenger greys it only.

## Recent Files and Paste from History (2026-12-16, `docs/features/2026-12-16-recent-files-paste-history.md`)

1. **Delete takes a row off Recent Files**; Passenger's has no removal.
2. **The list is kept in `session.json`'s `FolderState`**, as the tabs and bookmarks are, not in a workspace file of its own.
3. **No "Show edited only"** (Passenger's Recently Changed Files): left for later (Q3).
4. **A file opens as Go to File opens it**, not where its caret was left; files outside the open folder are not listed.
5. **A file icon on each row** of Recent Files and of Go to File (the owner's choice, A2), from `Languages.Of` as the
   Explorer's rows have it. Passenger's Recent Files has one; its Go to File here had none.
6. **Ctrl+E** opens Recent Files; Passenger's default is Ctrl+, which is Settings here. Paste from History is
   **Ctrl+Shift+Insert**, as Ctrl+Shift+V is the Markdown preview.
7. **Every copy the window makes is remembered**, through the one `CopyText` (Copy Path, Copy Hash, Problems' Copy too), and
   a rule test fails a new copy that goes round it. A saved password's copy stays out and is never remembered. The copies are
   held in memory only.
8. **The terminal's and the find fields' copies are not remembered**; only an editor's Copy and Cut and the window's own copies.

## Saving a file (2026-12-16, `docs/features/2026-12-16-safety-fixes.md`)

Passenger's `AtomicFile` keeps a replaced file's mode, owner, group, ACL and extended attributes, and its Windows access list.

1. **Only the mode is kept.** The owner and group, POSIX ACLs, extended attributes (an SELinux label) and a Windows access
   list are not: a file of another user's, saved through group write, becomes the saver's. Taking them needs Passenger's
   `UnixFileMetadata` and `WindowsFileAccess` (native calls for each); worth it when Nibbles is used on shared servers'
   files through a mount. Saving over SSH (the Server Explorer) is its own writer and is not touched.
2. **Nibbles' own small `FileLinks`**, not Passenger's: `LayeringTests` keeps Core off Passenger's code, and only a link's end
   and a link count are needed. macOS counts every file as one link until macOS is built.
3. **A hard-linked file is written in place on Windows too**; Passenger does so only off Windows. Windows' `File.Replace`
   breaks a hard link as a rename does.
4. **A held file is tried again for half a second**, where Passenger renames over it with POSIX semantics, which a reader
   that shares deletion lets through. Ours waits for any reader, then fails.

## The README and its pictures (2026-12-16, `docs/features/2026-12-16-readme-rework.md`)

1. **The pictures are WebP in `site/assets/images`, with a GIF and an MP4, one set for the README and the site.** Passenger
   also keeps `.webp` pictures with its site, made by a `just` recipe from sample projects it commits. Ours were PNGs in
   `docs/images` until 2026-12-26 (`docs/features/2026-12-26-readme-and-site.md`); they moved so that the README and the
   site cannot show different things, and nothing is kept twice. They come from xUnit tests (skipped unless
   `NIBBLES_PICTURES` is set) that draw the window headless from the made-up `docs/demo` folder; `scripts/pictures.ps1`
   runs them, and ffmpeg turns their PNGs and film frames into WebP, GIF and MP4.
2. **Issues only, no pull requests yet** (the owner, A3); Passenger takes pull requests.
3. **No GitHub Discussions** for now (A9).

## Running a script on a server (2026-12-18, `docs/features/2026-12-18-server-scripts.md`)

Passenger runs nothing over SSH and has no remote files; its README (the only part read here) keeps a program's arguments in
a run configuration, chosen in Edit Configurations and saved with the solution. Not read line by line.

1. **Arguments are kept per script and server for the window's life, set from a button in the path bar.** Nibbles follows the
   owner (A2): one line, shown over the editor as "Runs with arguments: …" with Clear, passed by every run of that file. They
   are not saved with the folder, as Passenger's run configurations are; a script on a server has no solution to hold them.
2. **A run is a line typed into the server's one terminal, not a process Nibbles starts.** Each server has one such terminal
   (a login as a Connections terminal makes it); the first run opens it and waits for the login, a later one is typed into
   it, whatever runs there (the owner, A5). Passenger has no counterpart; the line (`cd '<folder>' && (trap : INT; ./'<name>' <arguments>;
   echo "[finished with exit code $?]")`: the subshell outlives Ctrl+C, so a stopped script still says how it ended) is made in Core's `RemoteRun`, and only the one controller that runs scripts builds
   or sends it (`RemoteRunRulesTests`).
3. **Every run asks first, naming the server, until turned off for it** (the owner, A3): the script runs on the server, not on
   this computer. Passenger's runs are local and ask nothing.
4. **No `sudo`.** A script is run as the login that is open; running as another user is the next item's.

## Animations and feature switches (2026-12-22, `docs/features/2026-12-22-feature-switches.md`)

1. **Side panels, folders and the code's folds slide** (the owner, A1), each with a switch and one over them all. The copy of
   Passenger's `CodeEditor` here moved its rows at once.
2. **`external/passenger` is changed for the folds' slide**, the first change of ours there: a row's place is private to
   `CodeEditor`. It is listed in that folder's README and does nothing unless it is given a time.
3. **Every new feature has a switch** (the owner, A3). How Passenger turns its own features off was not looked at.

## Arguments for local scripts (2026-12-26, `docs/features/2026-12-26-script-arguments.md`)

1. **Kept for each file while the window is open** (the owner, A2), not saved. Passenger keeps a script's arguments as one
   command line in a saved run (its `RunsFile.cs`; how it splits them was not found).
2. **PowerShell's line is split into words, each passed after `-File`**, so nothing in it is evaluated. What follows is
   PowerShell's own, and held in a test: `-Force:$false` and `:$true` are a real false and true in PowerShell 7 and fail in
   Windows PowerShell with its own message (`-Force`, or leaving it out, works in both); and `--%`, quoted or not, is dropped
   by PowerShell, which passes the words after it.

## Proposed order

1. The headless harness with `--screenshot` and `--hover`, and a test for each fault already found by hand.
2. Faults, async rules and programs started (4, 5, 6).
3. The editor trial (3), then decide.
4. Popups (2), on whichever editor wins.
5. Trust, state, contrast, lock files (7, 8, 11, 12).

And one rule for `CLAUDE.md` from now: **before building something Passenger has, read how Passenger does it; a different
choice is written here with its reason.**

## One Nibbles (2026-12-27, `docs/features/2026-12-26-two-windows-state.md`)

As Passenger: one process with its windows, a later start handing over to it, one way for everything that opens a folder, a
folder open elsewhere brought to the front, one store of the state. Different:

1. **A lock file and one pipe,** not a socket a process tried in turn. The lock is let go by the system after a crash, needs no
   name worked out from a path, and is seen from a program run as administrator.
2. **The owner of the windows is an object,** not static, so each test has its own.
3. **A Nibbles that cannot be reached gives a window that keeps nothing,** where Passenger starts an ordinary one: nothing of
   the running one's is written over.
4. **The updates belong to the owner** (above).
5. **Not done:** bringing back every window at the next start (the last folder comes, as before); a list of windows in the
   menu; several paths in one start; Paste from History shared by the windows; a clean end on Linux's SIGTERM; reaching a
   Nibbles 0.1.6 that still runs, which can write over the files until it is closed.

## Programs started (2026-12-28, `docs/features/2026-12-28-programs-and-secrets.md`)

As Passenger: one class starts every program, and each is tied to the life of the one that started it. Different:

1. **No runtime files are followed.** A program is looked for on the PATH alone, in its absolute folders.
2. **On .NET 10, not 11,** a child cannot be started inside a job: it is put in just after its start on Windows, and on Linux
   it starts through `setsid`, with a `/bin/sh` watching a pipe only Nibbles holds.
3. **Git has limits:** a time for a look and for a change, and for a clone a time of silence, with Stop for a fetch, pull,
   push or commit.
4. **The crash log is masked with keyed hashes** of the secrets, so that no list of them is held for masking.
5. **Output is read on threads of its own, and until it is read** (2027-01-02,
   `docs/features/2027-01-02-program-output-cut.md`). Passenger reads on the pool and gives 2 seconds after the program's end;
   on a busy machine that cut Git's answer short. What holds the output open afterwards is let go of, where Passenger ends it.

## A window with no folder (2026-12-30, `docs/features/2026-12-30-no-folder.md`)

As Passenger: no folder is null, a command that needs one says "No folder is open", the general tool windows stay, and a
terminal opens in the home folder. Different:

1. **The title is "Nibbles"** (the ledger's R2); Passenger titles such a window as its Welcome screen.
2. **A folder cannot be closed.** It was not asked for; Passenger can.
3. **A C# file opened alone opens no folder.** Passenger opens a file-based C# program's folder with it.

## The marks beside changed lines (2026-12-31, `docs/features/2026-12-31-live-change-marks.md`)

| Subject | Passenger | Nibbles | Why |
|---|---|---|---|
| When they are worked out | At each edit, in memory, off the window's thread | The same | **Taken** |
| Against what | The last commit's text | What is staged | As the diff and the discard are |
| Where that text is from | Read from Git and freed of its line endings | Worked out from Git's own diff and the saved text | A file kept with other line endings or by a filter is not marked all over |

## Trusting a folder (2027-01-01, `docs/features/2026-12-31-folder-trust.md`)

As Passenger: one dialog with three answers, no key that gives trust, a no that is kept, the nearest answer over a folder, a
repository answered for as a whole, never a whole home folder or disk, and a list in Settings. Different:

1. **No Git at all in an untrusted folder.** Passenger runs a guarded one, which is a list to keep of every Git setting that can
   name a program.
2. **The nearest repository counts,** as Git finds it, and Git is held to it.
3. **Trusting a parent leaves a neighbour's no standing.**
4. **A worktree of a repository is answered for by itself.**
5. **Settings has Forget on each folder,** in place of a tick box, and asks first where it would stop a commit or a push.
