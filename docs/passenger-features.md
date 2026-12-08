# What else to take from Passenger

Looked at on 2026-12-08, at Passenger `c89e40903` (0.5.1). Only what is not about C# or .NET. Sizes are rough guesses:
S a few hours, M a day or two, L more. Nothing here is built or decided.

"Have" was checked by searching Nibbles' source, not by using the app.

## 1. Take the newer editor first (M): done 2026-12-08

Our copy is from `91ab762a2`. Passenger's `Editor` and `Text` have changed a lot since (187 files). In it, and useful here:

- A tab reaches the next tab stop (tab-separated files and tab-aligned comments line up).
- Find reaches every match in a file with more than a thousand.
- Paste with several carets gives each caret its own line back.
- Right-to-left text is marked where it is drawn.
- Middle-click autoscroll.

Our copy has no changes of our own, so it is a replacement, then the tests.

## 2. In the editor we already have, not offered (S): done

- Move line, duplicate, delete line, join lines, change case, column selection, select all occurrences, matching
  bracket: in the editor, but not in the menu or the palette.
- Show whitespace: a setting to turn on.
- Vim mode: a setting to turn on (optional; ask first).
- Zoom the text with Ctrl and plus or minus: to be written.

## 3. Everyday things we lack

Done on `everyday`: next and previous problem, recent files and Ctrl+Tab, pinned tabs, indentation and encoding, and
the narrowed list of tabs.

| Thing | Size |
| --- | --- |
| Git: discard a file's or a few lines' changes | S–M |
| Explorer menu: copy path, copy relative path, show in file manager, open a terminal here, compare two files | S |
| Tabs: close others, close to the right, pin | S |
| Recent files, and a Ctrl+Tab switcher | S |
| Next and previous problem (F8) | S |
| Back and forward through where you have been | M |
| Replace in files | M |
| Find in the terminal | S–M |
| Command marks in the terminal: jump between commands, see which failed (PowerShell, bash) | M |
| `.editorconfig`, and on save: trim trailing space, end with a newline | M |
| Outline of a file and go to symbol (from the language server) | M |
| Find usages (from the language server) | M |

## 4. Panels

| Panel | What it is | Size | Advice |
| --- | --- | --- | --- |
| Structure | the file's outline | M | take |
| Find | results of a search or of usages, kept | M | take, with replace in files |
| Local History | every version of a file Nibbles has seen, with a diff and a way back | L | take: it saves scripts that are not in Git |
| Bookmarks | marked lines, listed | S–M | later |
| Containers | Docker's containers, logs, shells | L | ask |
| Database (DB Deck) | connections, queries, grids | very large | leave |

Docking: maximise the bottom panel and hide all panels are worth taking (S). Dragging windows between edges and
floating them are not (`passenger-decisions.md`, 14).

## 5. Files other than text

- CSV and TSV as a table (M); images and SVG shown (S–M).
- `.http` files: send a request and see the answer (M–L).
- Markdown with the source and preview side by side (S–M, optional in REQUIREMENTS).
- Split the editor (M–L).

## 6. Git beyond version 1

Commit and push, amend and earlier commit messages (S). History of a file and side-by-side diff (M).
`REQUIREMENTS.md` puts blame, the branch graph and a merge conflict tool out of version 1.

## 7. Menus

### Right-click menus (done, but for what STATUS names)

Ours were checked by searching the source. The editor's, a file tab's and a changed file's have since been built
(`docs/STATUS.md`); the table says how things stood before.

| Where | Passenger | Ours | Worth taking | Size |
| --- | --- | --- | --- | --- |
| Editor | quick fix; cut, copy, paste; usages; Go To; folding; reformat; Local History; Git (diff, history, roll back lines) | none | clipboard, go to definition, rename, format, folding, run; roll back lines with discard | S |
| File tab | close, others, all, left, right; split; pin; new window; copy path; Open In; reopen closed | none (a terminal's tab only: move, close) | close, others, all, to the right, copy path, show in file manager, open a terminal here, reopen | S |
| Explorer row | New; cut, copy, paste; copy path; delete, rename; find and replace in it; Open In; compare two; Local History; Git (history, add to `.gitignore`) | New File, New Folder, Rename, Delete | copy path, Open In, find in this folder, add to `.gitignore`; cut, copy, paste of files | S–M |
| Git's changed file | resolve; copy path; roll back; delete; add to `.gitignore` | none | discard, open, copy path, ignore | S |
| Terminal | copy, select all, clear | copy, paste, clear | select all | S |
| Problems row | copy message, open its link | go to, copy message | nothing | |

The menu key (Shift+F10) opens the menu of whatever has the focus: take it with these (S).

### The menu bar (done, but for what STATUS names)

Ours has most of what applies. Worth adding: File → Recent Folders; View → maximise the bottom panel and hide all
panels; Window → the open files; Help → release notes, open the log, report a problem (S each). A greyed item in
Passenger says why it is greyed (S–M).

### The project drop-down (done)

Ours opens the system's folder picker at once. Passenger's drops a menu: New, Open Folder, Open File, Clone
Repository; then the other open windows, this one ticked; then the recent folders. Its button has a badge with the
project's two letters. Take: the menu, with Open Folder, Open File, New Window and the recent folders (S). The
session already keeps the recent folders for the welcome page. Clone Repository (S–M) goes there once built.

### The branch drop-down (done)

Ours: New branch, then every local and remote branch; choosing one switches to it. Passenger's:

- Update, Fetch, New Branch, Commit, Push, Stash and Unstash at the top.
- Typing narrows the list.
- At most ten local branches (current, favourites, newest), and a submenu for each remote.
- A branch opens its own menu (checkout, merge into current, and so on), so a click does not switch by mistake.
- With no repository: Create Repository, or why Git cannot be used.

Take: typing to narrow, the short list, the Git commands at the top, Create Repository (S–M). A menu for each branch
with merge and delete (M).

### Status bar and tab bar drop-downs

- Indentation: ours has the choices; Passenger adds "automatic" and converting the file to tabs or spaces (S).
- Encoding: ours shows it and cannot change it; Passenger's menu reloads or converts the file (M).
- Line endings: both have it.
- A click on the line and column opens Go to Line: both do.
- Hidden tabs: Passenger's list is narrowed by typing (S).

## 8. Dialogs

| Passenger | Ours | Worth taking | Size |
| --- | --- | --- | --- |
| Confirm, with the list of what is affected and "Don't ask again" | Confirm, words only | both | S–M |
| Choice of several ways, a greyed one saying why | Choose | greyed with a reason, if needed | S |
| Open here or in a new window | none | take, with the project drop-down | S |
| About: version, commit, licences, Copy for a bug report | a line of words | take | S |
| Clone Repository, with progress and Cancel | none | take | S–M |
| Git asks: login, passphrase, trust this host | none | check what a push needing a password does, then decide | S–M |
| Push: which remote and branch | pushes at once | with Push To, later | S–M |
| Manage Remotes; New Tag; Unstash with a preview | stashes are listed in the Git view | later | M |
| Conflicts | none | out of version 1 | |
| Keyboard shortcut, keymap page | none | later: shortcuts of your own | M–L |

Its dialogs also share a few fixed widths (`DialogWidths`) and put "Don't ask again" at the left of the buttons: take
both with the first dialog that needs them (S).

**Settings.** Passenger's is a window with a tree of pages and a search over all settings. Ours is one page, which is
right for its few settings; take the pages and search when they no longer fit.

## 9. Popups

| Popup | Ours | Size |
| --- | --- | --- |
| Command palette, Go to File, Find in Files | have | |
| Go to Line, taking `line:column`, as a popup | a dialog taking a line | S |
| Switcher (Ctrl+Tab): open files and tool windows | none | S |
| Recent Locations, with the lines around each | none, goes with back and forward | M |
| Go to Symbol, Usages | none (section 3) | M |
| Search Everywhere (files, commands, symbols in one) | separate | M, ask |

## Leave

Debugger, profiler, tests, build and run configurations, NuGet, designers, Godot, Unity, web requests and migrations,
translations, self-update. An MCP server is already in version 2's list.
