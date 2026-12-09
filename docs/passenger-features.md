# Every Passenger feature that isn't C# or .NET, against Nibbles

10 December 2026, Passenger `a5b028d48` (0.5.2). Made fresh; the earlier list (8 December) is in Git:
`git show d28406b:docs/passenger-features.md`.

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
| First-time questions: asked once, when it first matters, answer kept per repository | ✗ | With trust, S |

## The editor

Many of these are already in the copied editor (`EditorActions`) and only need an `AppAction`: marked "offer".

| Passenger | Nibbles | Take? |
|---|---|---|
| Carets, column selection, occurrences, move, duplicate, delete and join lines, comments, case, matching bracket | ✓ | |
| Fold all and unfold all | ✓ | |
| Fold to a level (1–5), fold recursively, fold to definitions, fold doc comments | ✗ | Offer, S |
| Paste as plain text, transpose, overwrite mode, split line, new line above or below, cut or delete to line end or start | ✗ in menus or palette | Offer, S |
| Paste from history (the last few copies) | ✗ | Yes, S–M |
| Extend and shrink selection (word, expression, block) | ✗ | Yes, M, from the language server's selection ranges, else brackets |
| Live templates, surround with | ✗ | Maybe, M; servers' snippets cover some of it |
| Next and previous usage of the symbol under the caret, highlighted | ✗ | Yes, S, from the server's document highlights |
| Method up and down; select or go to the containing declaration; code block start and end | ✗ | Yes, S, from document symbols and brackets |
| Regions: next, previous, go to | ✗ | Maybe, S |
| Split the editor right or down, move a tab to the other side, open a tab in a new window | ✗ | Already listed, M–L |
| Close tabs to the left, close unpinned | ✗ (others and to the right ✓) | Yes, S |
| Undo a change of several files at once (a rename), saying which files first | ✗ | Yes, M, once rename symbol is used much |
| Show whitespace, word wrap, zoom | ✓ | |
| Vim with a mappings file | ½ | Decided 23: keep |
| Inlay hints | ✗ | Deferred by you |

## Finding your way

| Passenger | Nibbles | Take? |
|---|---|---|
| Go to File, Go to Line, command palette (Find Action), back and forward, Ctrl+Tab switcher | ✓ | |
| Go to Line taking `line:column`, as a popup | ½ (a dialog) | Yes, S |
| Go to Symbol in the file | ✓ (in the palette, decided) | |
| Go to Symbol in the folder (workspace symbols) | ✗ | Already in "Later", M |
| Search Everywhere: files, commands and symbols in one list | ✗ | Ask, M |
| Recent Files, closed ones included | ½ (open tabs only) | Yes, S |
| Recent Locations, with the lines around each | ✗ | Yes, M |
| Last and next edit location | ✗ | Yes, S |
| Bookmarks: toggle, numbered 0–9, next and previous, a window listing them | ✗ | Yes, S–M |
| Jump to the breadcrumbs by key | ✗ | Yes, S |
| Run Anything: type a command, run it in the folder | ✗ | Maybe, S–M |
| Find in selection; find the word at the caret (Ctrl+F3); incremental search | ✗ | Yes, S each |

## Explorer

| Passenger | Nibbles | Take? |
|---|---|---|
| New, rename, delete, cut, copy, paste, copy path, show in file manager, terminal here, filter, locate the open file | ✓ | |
| Add to `.gitignore`; Git colours on names | ✓ | |
| Compare two chosen files | ✗ | Yes, S; the diff exists |
| New `.gitignore`, `.gitattributes`, `.editorconfig` from a template | ✗ | Yes, S |
| File nesting: `x.min.js` under `x.js`, a lock file under its manifest | ✗ | Maybe, S–M |
| Files with errors marked, and the folders above them | ✗ | Yes, S–M |
| Open an HTML file in the browser | ✗ | Yes, S |
| Cut and copy on the system's clipboard | ✗ | Decided 25: keep |

## Git

| Passenger | Nibbles | Take? |
|---|---|---|
| Commit, amend, stage and unstage, push, pull, fetch, stash and unstash, branches, new branch, clone, create repository, discard a change, change bars, file history, earlier messages, conflicts listed | ✓ | |
| Commit and Push in one | ✗ | Yes, S |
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
| Links in the terminal: a file at a line opens in the editor, a folder in the file manager, an address in the browser | ✗ | Yes, S–M; already in STATUS's backlog |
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
| Settings window, theme picker | ✓ (one page) | |
| A tree of pages with a search over every setting | ✗ | When the page no longer fits |
| Keymaps: Visual Studio, VS Code, IntelliJ | ✗ (VS Code's) | Decided: VS Code |
| Edit a shortcut; mouse shortcuts | ✗ | Out of version 1 (keybinding editor) |
| A theme gallery (every control in a theme) | ✗ | Already in STATUS, step 3 |
| Trusted folders listed and taken back | ✗ | With trusting a folder (STATUS's backlog) |
| The app in ten languages | ✗ | Needs your decision (see the architecture report) |
| Check for updates, release notes, report a problem, about | ✓ | |
| What's New shown after an update | ✗ (opens the web page) | Yes, S–M |
| Help for the thing in front (F1) | ✗ | No |

## Under the window

| Passenger | Nibbles | Take? |
|---|---|---|
| Crash log, said at the next start | ✓ | |
| A language server past half the machine's memory restarted, said once | ✗ | Yes, S–M |

The foundations (trust, state, programs started) are in STATUS's backlog; the window's parts and behaviour, popups and
rows included, are in `passenger-diff.md`.

## For version 2

- An MCP server that drives the IDE: `--mcp` (a headless copy of its own) and `--mcp-attach` (joins your window, asks
  before an agent comes in and before each tool that changes something: once, for the session, or never).
- Finding the AI agents installed and connecting them in one click, showing what it will change first.

## The short list

Small, useful every day, and mostly offering what the editor or the language server already does:

1. Offer the editor's own commands: fold levels, paste as plain text, new line above and below, delete to line end.
2. Close to the left and close unpinned; Commit and Push; compare two files; Go to Line with a column.
3. Last edit location; next and previous usage; method up and down; find in selection; the word at the caret.
4. Bookmarks.
5. Recent Files with closed files; paste from history.
6. Terminal links (already in STATUS's backlog).
7. Images and the three-layout preview for Markdown, SVG and HTML; CSV as a table.
