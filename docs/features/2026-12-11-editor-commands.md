# The editor's commands, tabs, Git and moving around (the short list, 1 to 3)

status: approved
branch: feature/editor-commands

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-11) "lets go with item 1 - 3 in the short list as one feature". The short list
  (`docs/passenger-features.md`, "The short list"):
  1. "Offer the editor's own commands: fold levels, paste as plain text, new line above and below, delete to line end."
  2. "Close to the left and close unpinned; Commit and Push; compare two files; Go to Line with a column."
  3. "Last edit location; next and previous usage; method up and down; find in selection; the word at the caret."
- A2 (2026-12-11) On the questions: keys "VS Code's keys (Recommended)"; fold to definitions and doc comments "Include
  them"; Go to Line as a popup "how they both diff?"; next and previous usage with no server "Word's matches
  (Recommended)".
- A3 (2026-12-11) Go to Line, once told how the dialog and the popup differ: "Popup, remove dialog (Recommended)".
- A4 (2026-12-11) On the requirement: "Approve".

## What was compared

**Nibbles now** (`Shell/MainWindow.Actions.cs`): Fold All and Unfold All; Close Others and Close to the Right; Pin Tab;
Commit and Push apart; a diff tab for a change; Go to Line as a dialog taking a line; Back and Forward; Find Usages and
Next Occurrence (a selection's next match); a find bar without In Selection. The language servers' document symbols are
read already (`LspSession`, `LspDocument`); document highlights are not asked for.

**Passenger** (`AppActions.cs`, `MainWindow.Structure.cs`, `MainWindow.Tabs.cs`, `Navigation/`, `Editors/FindBar`):
- Folds: to a level 1 to 5, fold and unfold recursively, to definitions, doc comments.
- Close All Unpinned and Close All to the Left beside Close to the Right; Commit and Push from the commit view; Compare
  Files of two files chosen in the Explorer, in its diff.
- Go to Line as a popup taking `line` or `line:column`.
- Last Edit Location (VS Code: Ctrl+K Ctrl+Q), a place kept at each edit and stepped back through.
- Next and Previous Usage of the symbol under the caret, highlighted; Method Up and Down from the file's structure.
- Find Word at Caret (Ctrl+F3) forward and back (Ctrl+Shift+F3); the find bar's In Selection.

## Requirement

Approved by the owner: 2026-12-11 (A4)

Item 1, the editor's own commands:
- [ ] R1 Fold to level 1, 2, 3, 4 and 5 (each a command): folds at that depth and deeper close, those above open. (A1)
- [ ] R16 Fold to Definitions (every member's body closes, the declarations stay in sight) and Fold Doc Comments (each
      doc comment block closes), from the language server's folding ranges where it says their kind, else from the
      file's document symbols and comment lines. (A2)
- [ ] R2 Fold Recursively and Unfold Recursively at the caret: the fold holding the caret and all inside it. (A1)
- [ ] R3 Paste as Plain Text: the clipboard's text pasted as it is, without the editor's indent fixing or a format on
      paste. (A1)
- [ ] R4 New Line Below (Ctrl+Enter) and New Line Above (Ctrl+Shift+Enter): an indented empty line, caret on it, wherever
      the caret was on its line. (A1)
- [ ] R5 Delete to Line End and Delete to Line Start: from the caret, one undo step; never past the line. (A1)

Item 2, tabs, Git, files, lines:
- [ ] R6 Close to the Left and Close Unpinned, in the tab's menu and the palette; pinned tabs stay for both, an unsaved
      tab asks as closing does now. (A1)
- [ ] R7 Commit and Push: one command and a choice on the Commit button; it pushes only when the commit was made, and a
      failed push says so as Push does now. (A1)
- [ ] R8 Compare Files: two files chosen in the Explorer, compared in the diff tab there is, from the Explorer's menu
      and the palette (it asks for the second file when one is chosen). (A1)
- [ ] R9 Go to Line (it takes `line:column` already) also takes `:column`, as a popup on the shared popup frame under the title bar
      (as Go to File is), with the current line and the line count in its hint; the caret moves as it is typed, Esc
      puts it back where it was; a number past the end goes to the end; the dialog is removed. (A1, A3)

Item 3, moving around:
- [ ] R10 Last Edit Location (Ctrl+K Ctrl+Q): back to where the text was last changed, across files; again goes to the
      one before. (A1)
- [ ] R11 Next Usage and Previous Usage (F7, Shift+F7) of the symbol under the caret, from the language server's
      document highlights, each highlighted; with no server, the whole word's matches. (A1)
- [ ] R12 Method Up and Method Down: the caret to the start of the declaration above or below, from the file's
      document symbols; nothing happens where there are none. (A1)
- [ ] R13 Find in Selection: a toggle on the find bar (with `OptionToggles`, Alt+L) that keeps the find and replace to
      the selection it was opened with. (A1)
- [ ] R14 Find Word at Caret (Ctrl+F3) and back (Ctrl+Shift+F3): the word under the caret becomes the find's text and
      the next or previous whole-word match is chosen, the find bar unopened. (A1)

Every item:
- [ ] R15 Each is one `AppAction`, in the palette, its key named in `Shortcuts`, in the menu where its kind is (Edit,
      Selection, Go, tab menu); each has a test, and a picture of the new popup, find bar toggle and menus is looked at
      beside the reference. (A1)

## Questions

- Q1 Keys: VS Code's where it has one (Ctrl+Enter, Ctrl+Shift+Enter, Ctrl+K Ctrl+Q, F7, Shift+F7, Alt+L, Ctrl+F3,
  Ctrl+Shift+F3; folds to a level Ctrl+K Ctrl+1 to 5), none for the rest (palette and menus only). Method Up and Down get
  no key: Alt+Up and Down already move lines. — recommendation: as said — answer: VS Code's keys (A2)
- Q2 Fold to definitions and doc comments (Passenger has them; the short list says "fold levels"). — recommendation:
  leave them out of this feature — answer: include them (A2, R16)
- Q3 Go to Line: a popup in place of the dialog (R9). — recommendation: the popup, the dialog removed — answer: the popup, the dialog removed (A3)
- Q4 Next and Previous Usage with no language server: the word's matches (R11), or nothing. — recommendation: the word's
  matches — answer: the word's matches (A2)

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
