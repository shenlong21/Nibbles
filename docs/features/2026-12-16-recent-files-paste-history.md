# Recent Files and Paste from History

status: refining
branch: feature/recent-files-paste-history

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-16) "lets go next in the line": the short list's item 5 (`passenger-features.md`), "Recent Files with
  closed files; paste from history."

## Requirement

Approved by the owner: not yet

How Passenger does it (`c0791cbc3`): Recent Files (`MainWindow.Search.cs` `ShowRecentFiles`, `ProjectSession.Opened`)
lists the 25 files opened last in the folder, the latest first, the one in front left out, narrowed by name, kept with the
folder; its "Show edited only" option is Recently Changed Files. Paste from History (`MainWindow.Clipboard.cs`) remembers
the window's last 100 copies, newest first, each once, with whether it was whole lines; the clipboard's own text comes
first where another program put it; each row is its first line in the code's font; the one chosen is pasted as Paste
pastes it and goes on the clipboard. The copies are not saved.

### Recent Files

- [ ] R1 A Recent Files command (one `AppAction`: the menu, the palette and `Ctrl+E`) opens a popup on the shared popup
  frame listing the folder's files opened lately, the latest first, open and closed alike, the one in front left out. (A1)
- [ ] R2 Typing narrows the list by the file's name, as Go to File does; an empty list says why ("No recent files"). (A1)
- [ ] R3 The list is kept per folder across a restart, at most 25 files; a file gone from the disk is left out; a file
  renamed or moved in Nibbles keeps its place under its new path (as bookmarks are carried). (A1)
- [ ] R4 The file chosen opens as Go to File opens it, in the window's editor. (A1)
- [ ] R5 Delete on a row takes that file off the list. (A1)

### Paste from History

- [ ] R6 Each copy and cut in an editor, and each Copy Path and Copy Relative Path, is remembered for the window, newest first, each text once, at most 100, with
  whether it was whole lines; nothing is written to disk. (A1)
- [ ] R7 A Paste from History command (one `AppAction`: the menu, the palette and `Ctrl+Shift+Insert`) opens a popup on the shared frame: each copy as its first line in
  the code font, the clipboard's own text first where another program put it there, narrowed as words are typed; an
  empty list says "Nothing copied yet". (A1)
- [ ] R8 The copy chosen is pasted at the editor's carets as Paste pastes it (a whole-line copy pastes as lines), and
  goes on the clipboard. (A1)

### Both

- [ ] R9 A window test for each popup, and pictures of both looked at beside Passenger's. (A1)

## Questions

- Q1 Keys — recommendation: Recent Files `Ctrl+E` (free in Nibbles; VS Code's Quick Open key, Passenger's in its VS Code
  and Visual Studio keymaps); Paste from History `Ctrl+Shift+Insert` (`Ctrl+Shift+V` is Markdown preview, as in VS Code;
  Passenger's VS Code keymap does the same). — answer: as recommended (owner, 2026-12-16)
- Q2 Saving — recommendation: Recent Files saved with the folder's session; copies kept in memory only, since a copy
  may hold a password or a key. — answer: as recommended (owner, 2026-12-16)
- Q3 Recently Changed Files ("Show edited only" in the popup) — recommendation: leave for later; this feature stays the two
  asks. — answer: later (owner, 2026-12-16)
- Q4 Copies made outside the editor (Copy Path, Copy Relative Path) — recommendation: remembered too, as Passenger does. —
  answer: yes, remembered (owner, 2026-12-16)

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
