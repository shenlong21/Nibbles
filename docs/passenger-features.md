# Every Passenger feature that isn't C# or .NET, against Nibbles

A comparison to choose from, not a list of work: what is chosen, and its order, is in `STATUS.md`.

10 December 2026, Passenger `a5b028d48` (0.5.2). Made fresh; the earlier list (8 December) is in Git:
`git show d28406b:docs/passenger-features.md`.

**Refreshed 15 December 2026,** Passenger `c0791cbc3` (0.5.5): the Nibbles marks follow what was built on 11 December
(the editor's commands, the settings window), and what Passenger's 488 commits since `c053ec86f` brought is in
"New in Passenger since 10 December" below. Read from the commit messages, not run.

**How it was made:** the README, Passenger's 668 action ids (`AppActions.cs`, `EditorActions.cs`) and the file summaries of
its feature folders (`Navigation`, `Editors`, `Explorer`, `Settings`, `Tables`, `ToolWindows`, `Welcome`, `State`,
`History`, `Updates`); then a search of Nibbles' source for each one. "Have" means the code is there, not that it was
used. Nothing was run.

**Left out as C# or .NET:** debugger, profiler, Hot Reload, designers and XAML, NuGet, MSBuild, Roslyn refactorings,
unit tests and coverage, Aspire, EF migrations, Unity, Godot, the IL viewer, the dependency map.

**Marks:** ✓ have · ½ partly · ✗ lack. **Size:** S a few hours, M a day or two, L more. **Decided** means
`docs/passenger-decisions.md` already settled it (its number).

## Opening and windows

| Passenger | Nibbles | Take? |
|---|---|---|
| Open folder, open file, new window | ✓ | |
| Recent folders (menu and welcome page) | ✓ | |
| Next and previous window (cycle the open windows) | ✗ | Yes, S |
| The system's recent lists: the Windows taskbar jump list, the Linux recently-used list | ✗ | Yes, S |
| Command line: `passenger-ide . --file x --caret 12:5`, handed to the window already running | ✗ | Already in "Later" (`nibbles .`); M |
| Portable copy: a `data` folder beside the app keeps settings and history | ✗ (`NIBBLES_HOME` only) | Maybe, S |
| Full screen | ✗ | Yes, S |
| Zoom the whole window, not only the text | ✗ (text only) | Yes, S–M; helps with the contrast and size complaints |
| Restore the default layout; hide the sides; collapse or expand all in a tree | ✗ | Yes, S each |
| A window reopens where it was, maximized or not | ✓ | |
| First-time questions: asked once, when it first matters, answer kept per repository | ½ (trusting a folder, 1 Jan) | The others: each with its feature |

## The editor

Many of these are already in the copied editor (`EditorActions`) and only need an `AppAction`: marked "offer".

| Passenger | Nibbles | Take? |
|---|---|---|
| Carets, column selection, occurrences, move, duplicate, delete and join lines, comments, case, matching bracket | ✓ | |
| Fold all and unfold all | ✓ | |
| Fold to a level (1–5), fold recursively, fold to definitions, fold doc comments | ✓ (11 Dec) | |
| Paste as plain text, transpose, overwrite mode, split line, new line above or below, cut or delete to line end or start | ½ (plain paste, new line above and below, delete to line end and start; 11 Dec) | The rest: offer, S |
| Paste from history (the last few copies) | ✓ (16 Dec) | |
| Extend and shrink selection (word, expression, block) | ✗ | Yes, M, from the language server's selection ranges, else brackets |
| Live templates, surround with | ✗ | Maybe, M; servers' snippets cover some of it |
| Next and previous usage of the symbol under the caret, highlighted | ✓ (11 Dec) | |
| Method up and down; select or go to the containing declaration; code block start and end | ½ (method up and down, 11 Dec) | The rest: yes, S |
| Regions: next, previous, go to | ✗ | Maybe, S |
| Split the editor right or down, move a tab to the other side, open a tab in a new window | ✗ | Already listed, M–L |
| Close tabs to the left, close unpinned | ✓ (to the left, 11 Dec; Close All keeps pinned tabs) | |
| Undo a change of several files at once (a rename), saying which files first | ✗ | Yes, M, once rename symbol is used much. Passenger (since 10 Dec): Undo in any of the files reaches it, asking; declining undoes that file's own last step |
| Show whitespace, word wrap, zoom | ✓ | |
| Vim with a mappings file | ½ | Decided 23: keep |
| Inlay hints | ✗ | Deferred by you |

## Finding your way

| Passenger | Nibbles | Take? |
|---|---|---|
| Go to File, Go to Line, command palette (Find Action), back and forward, Ctrl+Tab switcher | ✓ | |
| Go to Line taking `line:column`, as a popup | ✓ (11 Dec) | |
| Go to Symbol in the file | ✓ (in the palette, decided) | |
| Go to Symbol in the folder (workspace symbols) | ✗ | Already in "Later", M |
| Search Everywhere: files, commands and symbols in one list | ✗ | Ask, M |
| Recent Files, closed ones included | ✓ (16 Dec; not "Show edited only") | Recently Changed Files later |
| Recent Locations, with the lines around each | ✗ | Yes, M |
| Last and next edit location | ½ (last, 11 Dec) | Next: yes, S |
| Bookmarks: toggle, numbered 0–9, next and previous, a window listing them | ✗ | Yes, S–M; being built (`features/2026-12-15-bookmarks.md`) |
| Jump to the breadcrumbs by key | ✗ | Yes, S |
| Run Anything: type a command, run it in the folder | ✗ | Maybe, S–M |
| Find in selection; find the word at the caret (Ctrl+F3); incremental search | ½ (the first two, 11 Dec) | Incremental search: yes, S |

## Explorer

| Passenger | Nibbles | Take? |
|---|---|---|
| New, rename, delete, cut, copy, paste, copy path, show in file manager, terminal here, filter, locate the open file | ✓ | |
| Add to `.gitignore`; Git colours on names | ✓ | |
| Compare two chosen files | ✓ (11 Dec) | |
| New `.gitignore`, `.gitattributes`, `.editorconfig` from a template | ✗ | Yes, S |
| File nesting: `x.min.js` under `x.js`, a lock file under its manifest | ✗ | Maybe, S–M |
| Files with errors marked, and the folders above them | ✗ | Yes, S–M |
| Open an HTML file in the browser | ✗ | Yes, S |
| Cut and copy on the system's clipboard | ✗ | Decided 25: keep |

## Git

| Passenger | Nibbles | Take? |
|---|---|---|
| Commit, amend, stage and unstage, push, pull, fetch, stash and unstash, branches, new branch, clone, create repository, discard a change, change bars, file history, earlier messages, conflicts listed | ✓ | |
| Commit and Push in one | ✓ (a split Commit button, 11 Dec) | |
| Push to a chosen remote and branch | ✗ | Already listed, S–M |
| Continue or abort a merge, rebase, cherry-pick or revert | ✗ | Yes, S; links in the Git view, as VS Code |
| Compare with a branch or a commit; take a file from a branch | ✗ | Yes, M |
| History of a selection or a folder | ✗ (file only) | Yes, S–M |
| Tags, manage remotes | ✗ | Later, M |
| Update submodules | ✗ | Maybe, S |
| A quick menu of Git operations (one key) | ✗ | Yes, S; the palette's "Git:" covers most |
| Group changed files by folder | ✗ | Maybe, S |
| Log with graph, blame, three-way merge, worktrees, interactive rebase, signing | ✗ | Out of version 1 (REQUIREMENTS) |

## Terminal and output

| Passenger | Nibbles | Take? |
|---|---|---|
| Sessions, find, command marks | ✓ | |
| Links in the terminal: a file at a line opens in the editor, a folder in the file manager, an address in the browser | ✗ | Yes, S–M; in the backlog (`STATUS.md`) |
| Right-to-left text | ✗ | Maybe, M (an adapted copy) |
| Show the log; an Output window | ✗ | Yes, S (open the log folder); the window, later |

## Files other than text

| Passenger | Nibbles | Take? |
|---|---|---|
| Markdown preview | ✓ | |
| Markdown, SVG and HTML with three layouts: source, split, preview | ✗ | Yes, M, built once for all three |
| Images, with zoom and their size | ✗ | Yes, S–M |
| Fonts previewed | ✗ | No |
| CSV, TSV (and Excel) as a table: sort, search, copy as CSV, TSV or JSON | ✗ | Yes, M, without Excel |
| A binary file opened as text anyway | ✗ | Yes, S |
| A very large file | ✓ | |

## Panels

| Passenger | Nibbles | Take? |
|---|---|---|
| Problems, Structure, Find, Local History, Terminal, Git | ✓ | |
| Local History: labels, recent changes across the folder, a whole folder's history | ✗ (by file only, decided) | Labels and recent changes, S |
| Local History ignores a bulk arrival (a checkout or an unpacked tree) until a file is opened | ✗ | Yes, S; matters with Git |
| Bookmarks | ✗ | With bookmarks above |
| `.http` requests (Endpoints) | ✗ | Ask, M–L |
| Containers: lists, logs, a shell | ✗ | Ask, L |
| Databases (DB Deck) | ✗ | No |

## Settings and help

| Passenger | Nibbles | Take? |
|---|---|---|
| Settings window, theme picker | ✓ | |
| A tree of pages with a search over every setting | ✓ (11 Dec) | Passenger (since 10 Dec): a search that finds nothing says so in the page's place, with Clear Search; yes, S |
| Keymaps: Visual Studio, VS Code, IntelliJ | ✗ (VS Code's) | Decided: VS Code |
| Edit a shortcut; mouse shortcuts | ✗ | Out of version 1 (keybinding editor) |
| A theme gallery (every control in a theme) | ✗ | In `STATUS.md`, with the themes |
| Trusted folders listed and taken back | ✓ (1 Jan) | |
| The app in ten languages | ✗ | Needs your decision (see the architecture report) |
| Check for updates, release notes, report a problem, about | ✓ | |
| What's New shown after an update | ✗ (opens the web page) | Yes, S–M |
| Help for the thing in front (F1) | ✗ | No |

## Under the window

| Passenger | Nibbles | Take? |
|---|---|---|
| Crash log, said at the next start | ✓ | |
| A language server past half the machine's memory restarted, said once | ✗ | Yes, S–M |

The foundations (trust, state, programs started) are in `STATUS.md`; the window's parts and behaviour, popups and
rows included, are in `passenger-diff.md`.

## New in Passenger since 10 December

Passenger `c053ec86f`..`c0791cbc3` (0.5.3 to 0.5.5), 488 commits, the C# and .NET ones left out as above, and DB Deck,
the Async page, class diagrams, worktrees and the site with them. Most are fixes to things both have; the Nibbles column
says whether ours was looked at.

| Passenger | Nibbles | Take? |
|---|---|---|
| **Bookmarks window:** a row is the file's icon, `File.cs:5` and the line's code as far as the width allows | ✗ | With bookmarks (short list 4) |
| **Places written one way:** `File.cs:5` in Find in Files, usages, bookmarks and the hierarchy | Not checked | Yes, S |
| **Find in Files and the Find window:** a line listed once, every match on it bold; a match far along a long line cut around so it shows | Not checked | Compare ours, S |
| **Find Word at Caret, Find in Selection, Incremental Search** all go through the Find bar | Not checked (ours since 11 Dec) | Compare, S |
| **Every popup that removes its row** (Recent Locations, Run Anything, Unstash) takes the keymap's Delete one way | ✗ (no such popups yet) | With Recent Files and Locations |
| **Find Action opened empty** lists the actions run lately in this window first, then the rest by group | ✗ | Yes, S |
| **Completion and hover cards** stand where they show most of themselves: never over the line typed, fitting a short editor; Parameter Info of many overloads scrolls; a card that flipped between two sizes froze the window (0.5.5's fix) | Not checked | Yes, S–M; look for the same freeze |
| **A warning and a suggestion on the same code:** the warning's mark drawn whole whichever came last | Not checked | Yes, S |
| **Hover's "Show Full Documentation"** where the whole says more, reached by Tab | ✗ | Maybe, S (any server) |
| **Tabs past the row's end** go behind a Hidden Tabs button; none is left cut | ✗ | Yes, S–M |
| **The status bar's branch and the toolbar's widgets** as wide as their words | Not checked | Yes, S |
| **Problems' header:** Expand All and Collapse All, as every tree window's | ½ (Collapse All in places) | Yes, S |
| **A dialog's answers stacked** where they don't fit side by side, each as wide as the widest | Not checked | Yes, S |
| **An empty state's link** named by the action it runs | Not checked | Yes, S |
| **A scrollbar's thumb dragged** stays under the pointer (an Avalonia 12.2.1 fault) | Not checked | Check ours, S |
| **Dark and light switched** (by hand or the system at sunset) reach every colour at once | Not checked | With the theme sync (`STATUS.md`) |
| **The Commit form** scrolls so three rows of changes stay in sight | Not checked | Yes, S |
| **Leaving a folder ends the `git`** still running there (Windows keeps the folder locked) | Not checked | Yes, S; foundations |
| **Local History** no longer copies and hashes a file at every write another program makes | Not checked | Yes, S; foundations |
| **A console taking output a line at a time** no longer draws every row again | Not checked | Check the terminal, S |
| **A helper's log** writes straight to standard error, so a loud helper no longer locks against its own protocol pipe | Not checked | Check the language servers, S |
| **On Linux without a GPU** only what changed is drawn | Not checked | Maybe, M |
| **Restart to Update** starts the app again even when the update went missing | Not checked | With the next release (`STATUS.md`) |
| **`apm_modules`** passed over as `node_modules` is, through one list of dependency folders | ✗ (`node_modules` only) | Yes, S |
| **Text cut short** never splits an emoji or a letter from its marks (a build rule) | Not checked | Yes, S, a rule test |
| **GraphQL** coloured (`.graphql`, `.gql`, `.graphqls`, MIT grammar) | ✗ | Yes, S, one `Languages` entry |
| **Diff and merge soft-wrap,** both sides in the editor's font, spacing and ligatures | ✗ | Yes, S–M |
| **`.http` request variables** (`{{login.response.body.$.token}}`) | ✗ | With Endpoints (Ask) |
| **Vim mode:** a dozen fixes to undo, `.`, arrows in insert and replace mode | ½ | Compare, decided 23 |
| **Terminal:** Arabic words' spacing and ligatures | ✗ | With right-to-left text (Maybe) |
| **CSV table:** sorts in the reader's language, off the window's thread; an unreadable file says why in the table's place | ✗ | With CSV as a table (short list 7) |
| **Command line `--file F --caret L:C`** wins over the place the window kept | ✗ | With `nibbles .` (Later) |

## For version 2

- An MCP server that drives the IDE: `--mcp` (a headless copy of its own) and `--mcp-attach` (joins your window, asks
  before an agent comes in and before each tool that changes something: once, for the session, or never).
- Finding the AI agents installed and connecting them in one click, showing what it will change first.

## The short list

Small, useful every day, and mostly offering what the editor or the language server already does:

1. ~~Offer the editor's own commands: fold levels, paste as plain text, new line above and below, delete to line end.~~
   Done 11 Dec.
2. ~~Close to the left and close unpinned; Commit and Push; compare two files; Go to Line with a column.~~ Done 11 Dec.
3. ~~Last edit location; next and previous usage; method up and down; find in selection; the word at the caret.~~ Done
   11 Dec.
4. ~~Bookmarks.~~ Done 16 Dec.
5. ~~Recent Files with closed files; paste from history.~~ Done 16 Dec.
6. Terminal links. In the backlog (`STATUS.md`).
7. In the backlog too: images and the three-layout preview for Markdown, SVG and HTML; CSV as a table.
