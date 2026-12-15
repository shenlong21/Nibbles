# Bookmarks (the short list, 4)

status: approved
branch: feature/bookmarks

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-15) "yes refresh it and start with the bookmarks ones." The bookmarks ones, as `docs/passenger-features.md`
  lists them: "Bookmarks: toggle, numbered 0–9, next and previous, a window listing them" (Finding your way), "Bookmarks"
  (Panels), "4. Bookmarks." (the short list), and from Passenger since 10 December: "Bookmarks window: a row is the
  file's icon, `File.cs:5` and the line's code as far as the width allows".
- A2 (2026-12-15) On the questions: keys "Passenger's VS Code keys (Recommended)"; numbered "1–9 on keys, 0 in palette
  (Recommended)"; window "Left side, under Explorer (Recommended)"; untitled "Not offered (Recommended)".
- A3 (2026-12-15) On the requirement: "Approve".

## What was compared

**Nibbles now:** no bookmarks. Moving around has Back and Forward and Last Edit Location (`Navigation/`,
`NavigationController`); the gutter has its own columns (`Nibbles.Editor/Gutter.cs`, `ChangeColumn.cs`); a folder's
session is kept by Core's `State/Session.cs`. Taken keys that touch Passenger's: Ctrl+0 is Zoom Reset; Ctrl+K Ctrl+1 to 5
fold to a level; Ctrl+K Ctrl+O, Ctrl+K Ctrl+Q. Ctrl+1 to 9, Ctrl+Shift+0 to 9 and Ctrl+K Ctrl+K, N, P and W are free.

**Passenger** (`c0791cbc3`: `Navigation/Bookmarks.cs`, `Navigation/BookmarkColumn.cs`, `MainWindow.Bookmarks.cs`,
`ToolWindows/BookmarksView.cs`, `AppActions.cs`):
- A bookmark is a file and a line. In an open file it is anchored in the text, so it moves with its line as lines are
  added or removed above it; two that land on one line become one (a numbered one wins).
- Toggle Bookmark on the caret's line. Next and Previous go through every file's bookmarks in path and line order and
  wrap round past the last; with none they are greyed, saying why.
- Numbered bookmarks 0 to 9: Toggle Bookmark N sets digit N on the caret's line, taking it from the line that had it;
  on the line that has it, it removes it. Go to Bookmark N, greyed when no bookmark has that digit.
- The gutter: a ribbon left of the line numbers on each bookmarked line, a numbered one's digit in its place.
- The Bookmarks window (a tool window at the left, bottom): one row a bookmark, in the order they were set: the file's
  icon, `Name.cs:5` (the digit before it for a numbered one; a project name after it where two files share a name), then
  the line's code, muted, which gives way first as the window narrows. Enter or a double-click goes there; Delete and
  the row's menu remove it. Empty, it says what shows there and offers Toggle Bookmark.
- Kept per folder (`bookmarks.json` in the folder's state), restored when the folder opens; another folder's are its
  own. A file moved or renamed carries its bookmarks.
- Keys in its VS Code keymap: Ctrl+K Ctrl+K toggle, Ctrl+K Ctrl+N next, Ctrl+K Ctrl+P previous, Ctrl+K Ctrl+W (and
  Alt+2) the window; Ctrl+digit goes to a numbered one, Ctrl+Shift+digit toggles it (but 5). A Navigate > Bookmarks menu
  holds Toggle, Next, Previous and the window.

## Requirement

Approved by the owner: 2026-12-15 (A3)

- [ ] R1 Toggle Bookmark sets a bookmark on the caret's line, or removes the one there, from the menu, the palette and
  its key. In an untitled file it is greyed, saying it needs a saved file. (A1, A2)
- [ ] R2 A bookmarked line shows a mark in the gutter left of the line numbers, drawn from the theme's brushes; a
  numbered one shows its digit. (A1)
- [ ] R3 A bookmark moves with its line as text is typed, pasted or deleted above it; two brought onto one line become
  one, a numbered one kept. (A1)
- [ ] R4 Next Bookmark and Previous Bookmark go through every bookmark of the folder in file and line order, opening the
  file, and wrap round past the last; with none they are greyed and say why. (A1)
- [ ] R5 Toggle Bookmark 0 to 9 set that digit's bookmark on the caret's line (taking the digit from the line that had
  it), or remove it on its own line; Go to Bookmark 0 to 9 open its file at its line, greyed and saying why when that
  digit has none. Keys for 1 to 9: Ctrl+Shift+digit toggles, Ctrl+digit goes; 0 from the palette only, Ctrl+0 staying
  Zoom Reset. (A1, A2)
- [ ] R6 A Bookmarks side window at the left, under the Explorer's stripe (A2), declared once in
  `MainWindow.ToolWindows.cs` and built as `docs/side-panels.md` says:
  one row a bookmark in the order set, each the file's icon, `name:line` (a numbered one's digit before it, a folder told
  apart where two files share a name), then the line's code, muted and cut first as it narrows. Enter or a double-click
  goes there; Delete and the row's menu remove it. Empty, an `EmptyState` saying what shows there, offering Toggle
  Bookmark. (A1)
- [ ] R7 Bookmarks are kept per folder and come back when the folder is opened again, on the lines they were carried
  to; a file renamed or moved in Nibbles keeps its bookmarks; a file deleted loses them. (A1)
- [ ] R8 A Bookmarks submenu in the Navigate menu holds Toggle, Next, Previous and Show Bookmarks; each
  command is one `AppAction`, its keys named once in `Shortcuts.cs`: Ctrl+K Ctrl+K toggle, Ctrl+K Ctrl+N next, Ctrl+K
  Ctrl+P previous, Ctrl+K Ctrl+W the window. (A1, A2)
- [ ] R9 A window test per item above, a picture of the gutter and of the window beside Passenger's, and the rule tests
  passing. (A1)

## Questions

- Q1 Keys — recommendation: Passenger's VS Code keymap: Ctrl+K Ctrl+K toggle, Ctrl+K Ctrl+N and Ctrl+K Ctrl+P next and
  previous, Ctrl+K Ctrl+W the window — answer: as recommended (A2)
- Q2 Numbered bookmarks' keys, as Ctrl+0 is Zoom Reset here — recommendation: Ctrl+Shift+digit toggles and Ctrl+digit
  goes, for 1 to 9; digit 0 only from the palette, so Ctrl+0 stays Zoom Reset — answer: as recommended (A2)
- Q3 Where the Bookmarks window stands — recommendation: a side window at the left, under the Explorer's stripe, as
  Passenger's (LeftBottom) — answer: as recommended (A2)
- Q4 A bookmark in an untitled file — recommendation: not offered (greyed, saying it needs a saved file), as Passenger
  needs a file's path; an untitled file has no place to come back to after it closes — answer: as recommended (A2)

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
