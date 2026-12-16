# Recent Files and Paste from History

status: done
branch: feature/recent-files-paste-history

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-16) "lets go next in the line": the short list's item 5 (`passenger-features.md`), "Recent Files with
  closed files; paste from history."
- A2 (2026-12-16) On the design's D1 (a file icon on each Recent Files row): "Add icons to both" (Recent Files and Go
  to File).
- A3 (2026-12-16) On the design's D2 (History's Copy Hash, Problems' Copy): "Yes, every window copy"; the password copy
  stays out.
- A4 (2026-12-16) On the pictures for R9: "Yes, use my Passenger" (a scratch folder opened in the owner's Passenger and its
  two popups taken with `app_screenshot`, kept in `reference/`).
- A5 (2026-12-16) On the review's F3 (the terminal's Copy is not remembered): "Yes, remember them".

## Requirement

Approved by the owner: 2026-12-16 ("Approved")

How Passenger does it (`c0791cbc3`): Recent Files (`MainWindow.Search.cs` `ShowRecentFiles`, `ProjectSession.Opened`)
lists the 25 files opened last in the folder, the latest first, the one in front left out, narrowed by name, kept with the
folder; its "Show edited only" option is Recently Changed Files. Paste from History (`MainWindow.Clipboard.cs`) remembers
the window's last 100 copies, newest first, each once, with whether it was whole lines; the clipboard's own text comes
first where another program put it; each row is its first line in the code's font; the one chosen is pasted as Paste
pastes it and goes on the clipboard. The copies are not saved.

### Recent Files

- [x] R1 (A1) A Recent Files command (one `AppAction`: the menu, the palette and `Ctrl+E`) opens a popup on the shared popup frame listing the folder's files opened lately, the latest first, open and closed alike, the one in front left out. (A1) — evidence: RecentFilesTests.Ctrl_E_menu_and_palette_open_it, RecentFilesTests.Latest_first_open_and_closed_without_the_front
- [x] R2 Typing narrows the list by the file's name, as Go to File does; an empty list says why ("No recent files"). (A1) — evidence: RecentFilesTests.Typing_narrows_by_name, RecentFilesTests.Empty_says_no_recent_files (shot recent-files-empty)
- [x] R3 (A1) The list is kept per folder across a restart, at most 25 files; a file gone from the disk is left out; a file renamed or moved in Nibbles keeps its place under its new path (as bookmarks are carried). (A1) — evidence: RecentFilesTests.Kept_per_folder_across_a_restart, A_gone_file_is_left_out, At_most_25_files_are_kept, Rename_in_explorer_keeps_its_place, Cut_and_paste_in_explorer_moves_it, Folder_rename_carries, Delete_in_explorer_drops
- [x] R4 The file chosen opens as Go to File opens it, in the window's editor. (A1) — evidence: RecentFilesTests.Chosen_opens_in_the_editor
- [x] R5 Delete on a row takes that file off the list. (A1) — evidence: RecentFilesTests.Delete_takes_the_row_off, RecentFilesTests.Delete_with_text_after_the_caret_edits_the_field

### Paste from History

- [x] R6 (A1) Each copy and cut in an editor, and each Copy Path and Copy Relative Path, is remembered for the window, newest first, each text once, at most 100, with whether it was whole lines; nothing is written to disk. (A1) — evidence: PasteHistoryTests.Copy_and_cut_are_remembered_newest_first_once, Copy_path_and_relative_path_are_remembered, A_diff_editors_copy_is_remembered, Nothing_is_written; ClipboardRulesTests; unit CopyHistoryTests (At_most_100 is Group A's)
- [x] R7 (A1) A Paste from History command (one `AppAction`: the menu, the palette and `Ctrl+Shift+Insert`) opens a popup on the shared frame: each copy as its first line in the code font, the clipboard's own text first where another program put it there, narrowed as words are typed; an empty list says "Nothing copied yet". (A1) — evidence: PasteHistoryTests.Ctrl_Shift_Insert_menu_and_palette_open_it, Rows_are_first_lines_in_the_code_font_newest_first (shot paste-history), Another_programs_clipboard_text_comes_first, Our_own_clipboard_text_is_not_doubled, Typing_narrows_by_the_whole_text, Empty_says_nothing_copied_yet (shot paste-history-empty)
- [x] R8 (A1) The copy chosen is pasted at the editor's carets as Paste pastes it (a whole-line copy pastes as lines), and goes on the clipboard. (A1) — evidence: PasteHistoryTests.Chosen_is_pasted_at_every_caret, A_whole_line_copy_pastes_above_the_caret_line, Chosen_goes_on_the_clipboard, Greyed_in_a_read_only_editor_saying_why

### Both

- [x] R9 A window test for each popup, and pictures of both looked at beside Passenger's own two popups. (A1, A4) — evidence: RecentFilesTests and PasteHistoryTests (above); shots recent-files-passenger-dark and paste-history-passenger-light (main session, 2026-12-16) looked at beside Passenger's Recent Files (Ctrl+E) and Paste from History (Ctrl+Shift+Insert) taken from the owner's Passenger with `app_screenshot`: both on the same frame, the title over the field, the chosen row's wash and bar; Recent Files' rows the tinted file icon, the name and the folder at the right as Passenger's; Paste from History's rows in the code font. Differences seen and kept: Passenger's title row has "Show edited only" (Q3, later) and lists files outside the folder (Design's list); the placeholders' words differ ("A file's name", "Search copied texts" there). Passenger's pictures were not saved (its Paste from History showed the owner's own clipboard).
- [x] R10 (A2) Each row of Recent Files and of Go to File shows the file's icon, from `Languages.Of`, as the Explorer's rows do. (A2; approved by the owner's answer, 2026-12-16) — evidence: RecentFilesTests.Rows_show_the_files_icon_here_and_in_Go_to_File (shot recent-files)
- [x] R11 (A3) Every copy the window makes (Copy Hash, Problems' Copy and any other), but the password copy, is remembered as R6's are. (A3; approved by the owner's answer, 2026-12-16) — evidence: PasteHistoryTests.A_password_copy_is_never_remembered_nor_offered, CopyHistoryTests.Offered_never_takes_in_the_secret_the_window_put_there, PasteHistoryTests.Problems_copy_is_remembered, PasteHistoryTests.Copy_path_and_relative_path_are_remembered, ClipboardRulesTests.Only_CopyText_and_the_listed_files_put_text_on_the_clipboard, ClipboardRulesTests.A_password_copy_never_goes_through_the_windows_remembering_copy
- [x] R12 (A5) A copy made in the terminal is remembered as R6's are. (A5; approved by the owner's answer, 2026-12-16) — evidence: PasteHistoryTests.A_terminals_copy_is_remembered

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

Every R item can be met as written; no ask is missing from the Requirement. Two points are left to the owner (D1, D2, at
the end); the design below takes their recommendations.

**How it works, as seen.** Ctrl+E (Navigate > Recent Files, or the palette) drops the palette's box at the window's top:
"Recent Files", a search field, then the folder's files lately in front, the latest first, each its name with its folder
beside it as Go to File's rows are; the file in front is not there. Typing narrows by the name; Enter or a click opens the
file; Delete takes the chosen row off (the field's own Delete still works while there is text after its caret). Empty, the
box says "No recent files". Ctrl+Shift+Insert (Edit > Paste from History, or the palette) drops the same box: "Paste from
History", each copy as its first line in the code font, "+3 lines" beside one of several lines, the newest first; the
clipboard's own text first where another program put it. Enter pastes the copy at the editor's carets as Ctrl+V would (a
whole-line copy goes in above the caret's line) and puts it on the clipboard. Empty, it says "Nothing copied yet".

**Shared parts, made or extended first**
- Core `State/MostRecent<T>`: a list newest first, each item once by a comparer, at most N: `Use(item)`, `Remove(item)`,
  `RemoveWhere(pred)`, `Replace(from, to)`, `Items`. Both lists below are one; the next "lately used" list (folders,
  searches) is another.
- Core `Files/RecentPaths : MostRecent<string>` (by `Paths.Comparer`), `Most = 25`: `Opened(path, folder)` (only a file
  `Paths.Within` the folder), `Forget(path)`, `Move(from, to)` and `Drop(path)` for a file or a folder (through
  `Paths.Moved` and `Paths.Within`, as `BookmarkList` does), `Kept`, `Restore(kept, exists)` (drops what is gone).
  `Shown(front, exists)`: the list less the front file and files gone.
- Core `Text/CopyHistory : MostRecent<Copied>` (`Copied(Text, WholeLines)`, ordinal by text), `Most = 100`:
  `Remember(text, wholeLines)`, `Offered(clipboard)` (the clipboard's text remembered first where no copy holds it, as
  Passenger), `FirstLine(text)` and `MoreLines(text)` (the count after the first). Never saved: it has no `Kept`.
- Core `State/Session.cs`: `FolderState` gains `IReadOnlyList<string>? Recent` (full paths, newest first), null in an
  older session, which then seeds the list from its tabs (the active one first).
- `Nibbles.Editor`: `EditorCopy.CopiedEvent`, a bubbling routed event raised by every editor `CodeEditors.Create` makes,
  from Passenger's `CodeEditor.Copied` (text and whole lines, for Copy and Cut alike). The window hears every editor in it
  with one handler, the diffs and the search preview too; nothing is hooked per tab. Paste uses Passenger's
  `CodeEditor.PasteText(text, wholeLines)` as it is (whole lines above the caret's line, reindented as a paste, refused
  read-only, put on the clipboard, which raises `Copied` again and so brings the copy to the top). `external/passenger/` is
  not edited.
- Ui `ListKeys.Search(search, list, enter, remove)`: Delete with no modifier, while the field has nothing after its
  caret and nothing selected, runs `remove`; otherwise it stays the field's. Any search over a list can take rows out.
- App `Shell/Palette` and `Choice` (the box every list popup is): `Choice.Remove` (an `Action?`, init): Delete takes that
  row out of the box and runs it, the next row chosen; `Choice.Code`: the name in the `code` class (`StyleClasses.Code`);
  `Choice.Matched` (the text typing narrows by, the name by default). `Palette.Open(..., empty)`: an `EmptyState` in the
  body says `empty` while there are no choices at all (narrowed to none stays as today). Go to File, the tab switcher and
  the project list are unchanged.
- App `Shell/MainWindow.CopyText`: the one way the window puts text on the clipboard; it remembers what it puts there.
  Copy Path (tab, Explorer, Source Control), Copy Relative Path, History's Copy Hash, and Problems' Copy (moved onto it
  from its own `SetTextAsync`) go through it. Connections' password copy does not (`PrivateClipboard`, cleared after 30 s)
  and is never remembered.

**The features**
- `src/Nibbles.App/RecentFiles/` (`Nibbles.App.RecentFiles`): `RecentFilesController(IRecentFilesHost)` owns the folder's
  `RecentPaths`. `Shown(path)` from `ShowActive` (not while `restoring`, so restored tabs do not reorder it); `Load(kept)`
  beside `LoadBookmarks` in `Restore` and `OpenFolderAt`; `Kept` written by `RememberSession`; `Moved`/`Removed` from the
  Explorer's existing `IExplorerHost.Moved`/`Removed` (the window passes them to both controllers). `Show()` offers the
  choices (name, folder relative to the root, `Remove` = `Forget`); `Lately` is what Go to File puts first, replacing
  `MainWindow.LatelyUsed`, so the two lists agree and Go to File's survives a restart. `IRecentFilesHost`
  (`Shell/MainWindow.RecentFiles.cs`): `Folder`, `FrontPath`, `Open(path)` (Go to File's `OpenFile`), `Offer(title,
  placeholder, choices, empty)` (the palette). `RecentFilesWords.cs`: title, placeholder, "No recent files".
- `src/Nibbles.App/PasteHistory/` (`Nibbles.App.PasteHistory`): `PasteHistoryController(IPasteHistoryHost)` owns the
  window's `CopyHistory`. `Remember(text, wholeLines)` from the `CopiedEvent` handler and `CopyText`. `ShowAsync()` takes
  the editor in front as it opens, reads the clipboard, offers each copy (`FirstLine`, `MoreLines` words as the note,
  `Code`, `Matched` = the whole text); the chosen one goes to that editor's `PasteText`, and the editor takes focus.
  `IPasteHistoryHost` (`Shell/MainWindow.PasteHistory.cs`): `ActiveEditor`, `ReadClipboardAsync`, `Offer`.
  `PasteHistoryWords.cs`: title, placeholder, "Nothing copied yet", `MoreLines(n)`.
- `Ui/Shortcuts.cs`: `RecentFiles = "Ctrl+E"`, `PasteFromHistory = "Ctrl+Shift+Insert"`. `MainWindow.Actions.cs`:
  `RecentFiles` (`OverShell`, as Go to File) and `PasteFromHistory` (`Can`: Paste's, an editor that takes text; `Why`
  from its words). `MainWindow.Menu.cs`: Recent Files after Go to File in Navigate; Paste from History after Paste in
  Edit.

**R item → proof** (window tests in `tests/Nibbles.Tests/Window/RecentFilesTests.cs` and `PasteHistoryTests.cs`, unit
tests in `tests/Nibbles.UnitTests/` as named)
- R1: `Ctrl_E_menu_and_palette_open_it`; `Latest_first_open_and_closed_without_the_front`. Unit `RecentPathsTests`:
  `Opened_puts_first_once`, `Shown_leaves_out_the_front`, `Outside_the_folder_is_not_kept`.
- R2: `Typing_narrows_by_name`; `Empty_says_no_recent_files`.
- R3: `Kept_per_folder_across_a_restart` (A, B, A, and a new window started from the saved session); `A_gone_file_is_left_out`;
  `Rename_in_explorer_keeps_its_place`, `Cut_and_paste_in_explorer_moves_it`, `Folder_rename_carries`,
  `Delete_in_explorer_drops` (the Explorer's own Rename, Move and Delete through the seams Bookmarks made: `NameAsker`,
  `DeleteAnswer`, `Remover`; each waiting for the row a refresh makes, not a guessed time). Unit: `At_most_25`,
  `Move_file_and_folder`, `Drop_file_and_folder`, `Restore_drops_missing`, `MostRecentTests`, and `SessionTests` (round
  trip; an older session seeds from its tabs).
- R4: `Chosen_opens_in_the_editor` (the tab in front, its path, as Go to File's test checks).
- R5: `Delete_takes_the_row_off` (gone from the box at once, after it reopens, and from Go to File's first rows);
  `Delete_with_text_after_the_caret_edits_the_field`. `PopupKeysTests` gains the rule: in the palette, Delete edits the
  field while it has text after the caret, and removes only a row with `Remove`.
- R6: `Copy_and_cut_are_remembered_newest_first_once` (Ctrl+C on an empty selection is a whole-line copy, held as such);
  `Copy_path_and_relative_path_are_remembered` (tab menu and Explorer); `A_diff_editors_copy_is_remembered`;
  `A_password_copy_is_not_remembered`; `Nothing_is_written` (session.json after a copy holds none of its text). Unit
  `CopyHistoryTests`: `Newest_first_once`, `At_most_100`, `Keeps_whole_lines`. Rule test `ClipboardRulesTests`: no
  `SetTextAsync` or `ClipboardText.CopyAsync` in `src/Nibbles.App` outside `CopyText` and the listed exceptions
  (Connections' secret, About's report, the terminal), so a new copy cannot miss the history.
- R7: `Ctrl_Shift_Insert_menu_and_palette_open_it`; `Rows_are_first_lines_in_the_code_font_newest_first` (the `code`
  class, the "+N lines" note); `Another_programs_clipboard_text_comes_first`; `Typing_narrows_by_the_whole_text`;
  `Empty_says_nothing_copied_yet`. Unit: `Offered_puts_a_foreign_clipboard_first`, `Offered_does_not_double_our_own`,
  `FirstLine_and_MoreLines`.
- R8: `Chosen_is_pasted_at_every_caret`; `A_whole_line_copy_pastes_above_the_caret_line`; `Chosen_goes_on_the_clipboard`
  (and a later Ctrl+V pastes it as lines); `Greyed_in_a_read_only_editor_saying_why`.
- R9: the tests above; `Rig.Shot("recent-files")` and `Rig.Shot("paste-history")`, light and Passenger dark, and
  `Rig.Shot("recent-files-empty")`. `reference/passenger-look.png` shows neither popup, so the comparison is made beside a
  picture of Passenger's own popups (its Recent Files and Paste from History, taken with Passenger's `app_screenshot` of
  its IDE window on a scratch folder, kept in `reference/`, not committed) and its `SymbolPopup`/`ChoicePopup` rows; what
  was compared is written in the evidence. Rule tests that take the feature without change: `EditorKeyTests` (the
  editor holds neither key), `KeyWordsTests` (both parse), `MenuRulesTests`, `KeyRulesTests`, `DesignRulesTests`
  (`PopupsTakeTheSharedFrame`), `LayeringTests` (`MostRecent`, `RecentPaths`, `CopyHistory` take no Avalonia).

**Where Nibbles goes another way than Passenger** (the worker writes these in `docs/passenger-decisions.md`)
- Delete takes a row off Recent Files; Passenger's has no removal.
- The list is kept in `session.json`'s `FolderState`, as tabs and bookmarks are, not in a workspace file of its own.
- No "Show edited only" (Recently Changed Files, Q3: later).
- A file opens as Go to File opens it (R4), not where its caret was left; files outside the folder are not listed.
- ~~Rows have no file icon, as Go to File's here (D1).~~ The owner chose icons on both lists (A2, R10): `Choice` gains an
  `Icon` (an `IconKeys` key, from `Languages.Of(path)`), drawn before the name in the palette's row, for Go to File too.
- Ctrl+E (Passenger's default is Ctrl+,, which is Settings here).

**Risks**
- Go to File's first rows now come from the kept list, not the tabs' order this run: tests that read its order
  (`PopupTests`, `RowTests`) may change and are checked again.
- Ctrl+E or Ctrl+Shift+Insert may be held by the editor's VS Code keymap; `EditorKeyTests` would fail, and the key is
  then taken off in `CodeEditors.Keys()` as F3's is.
- A copy of a very large text is kept whole in memory (at most 100); narrowing scores the whole text. Not measured.
- Two windows writing `session.json` over each other (already in STATUS) can lose the recent list as it can tabs.
- The terminal's and the find fields' copies are not remembered (R6 names the editor and the paths only).

**Open points**
- D1 A file icon on each Recent Files row, as Passenger's. Recommendation: not now; the rows follow Go to File's, and an
  icon for both is a change to Go to File that the asks do not name. It could be a later item for both lists.
- D2 Copies made through the window's other copy commands (History's Copy Hash, Problems' Copy). Recommendation: remember
  them too, since `CopyText` is the one way in and Passenger remembers every copy its window makes; the password copy
  stays out.
- Answers (owner, 2026-12-16): D1 icons on both lists (A2, R10); D2 every window copy (A3, R11); Passenger's pictures
  taken from the owner's Passenger (A4).

## Plan

Groups A and B run at once (no file shared); C starts when both are merged on the branch. The pictures of Passenger's
popups (A4) are taken by the main session, not a worker.

**Group A: Core's lists (worker A)**
- New `src/Nibbles.Core/State/MostRecent.cs`, `src/Nibbles.Core/Files/RecentPaths.cs`, `src/Nibbles.Core/Text/CopyHistory.cs`
  as the Design says.
- `src/Nibbles.Core/State/Session.cs`: `FolderState.Recent` (null in an older session).
- Tests: new `tests/Nibbles.UnitTests/MostRecentTests.cs`, `RecentPathsTests.cs`, `CopyHistoryTests.cs`; the session round
  trip in the existing session tests file of `tests/Nibbles.UnitTests`.
- Proves the unit parts of R1, R3, R6, R7.

**Group B: the shared popup, keys and editor event (worker B)**
- `src/Nibbles.Ui` `ListKeys.cs`: `Search(..., remove)` and Delete as the Design says.
- `src/Nibbles.App/Shell/Palette.cs`: `Choice.Remove`, `Choice.Code`, `Choice.Matched`, `Choice.Icon` (drawn before the
  name), `Open(..., empty)` with an `EmptyState`; any style class or key it needs added to its home (`StyleClasses`,
  `Styles.axaml`).
- `src/Nibbles.Editor`: `EditorCopy.CopiedEvent` (new file) raised from `CodeEditors.Create`'s editors.
- Tests: `tests/Nibbles.Tests/.../PopupKeysTests.cs` (the Delete rule); a test in `tests/Nibbles.Tests` that an editor's
  Copy and Cut raise `CopiedEvent` with whole lines.
- Touches no `Shell/MainWindow.*` file.

**Group C: the two features (worker C, after A and B)**
- New `src/Nibbles.App/RecentFiles/` (`RecentFilesController`, `IRecentFilesHost`, `RecentFilesWords`) and
  `src/Nibbles.App/PasteHistory/` (`PasteHistoryController`, `IPasteHistoryHost`, `PasteHistoryWords`).
- New `Shell/MainWindow.RecentFiles.cs`, `Shell/MainWindow.PasteHistory.cs`; changed `Shell/MainWindow.Commands.cs` (Go to
  File's lately-used rows from the list, icons on its rows, R10), `MainWindow.Actions.cs`, `MainWindow.Menu.cs`,
  `MainWindow.Session.cs`, `MainWindow.Explorer.cs`, `MainWindow.Tabs.cs` (or wherever `ShowActive` is),
  `MainWindow.ContextMenus.cs`, `MainWindow.Problems.cs`, `MainWindow.History.cs` and `MainWindow.axaml.cs` as needed for
  `CopyText` and the wiring; `Ui/Shortcuts.cs`.
- Tests: new `tests/Nibbles.Tests/Window/RecentFilesTests.cs`, `PasteHistoryTests.cs`, `ClipboardRulesTests.cs`; existing
  Go to File order tests fixed where the order rightly changed.
- `docs/passenger-decisions.md`: the differences listed in the Design.
- Proves R1–R8, R10, R11, and R9's tests and `Rig.Shot` pictures.

## Review

Reviewer, 2026-12-16, range `5d3f11a..26deda6` plus the uncommitted ledger in the working tree.

**Verdict: fail** (one fault against the owner's words, A3; one gate that fails at HEAD). Both are small to mend.

**Gates** (`-c Release`): build clean, no warnings. Unit 385/385. `Nibbles.Tests` 567/568 at HEAD: the one failure is
`ProcessRulesTests.Every_ledger_has_a_status_asks_and_items_that_name_their_ask_and_their_evidence`, because the committed
ledger wraps `— evidence:` onto a second line (R1–R8, R10, R11). The working tree's ledger, with each item joined onto
one line, passes it (re-run with `ClipboardRulesTests`: 11/11), but it is not committed.

**Each R item** (test read, shot looked at)
- R1 pass: Ctrl+E, the menu item and the palette each open it; order and the front file left out asserted; a closed file
  stays.
- R2 pass: narrowing and "No recent files" asserted; shots recent-files-empty, -empty-passenger-dark/-light seen.
- R3 pass: restart (new window from the saved session), gone file (now and after restart), 25 cap, rename, cut and paste,
  folder rename, delete; each waits on a condition. Unit `RecentPathsTests`, `SessionTests` (older session seeds) present.
- R4 pass. R5 pass (gone at once, after reopening, and from Go to File; the field keeps Delete with text after the caret;
  `PopupKeysTests` holds the rule for any palette).
- R6 pass for what it names (editor copy and cut, whole lines, Copy Path and Relative Path, a diff editor's copy, session
  file holds no copy). `Nothing_is_written` reads `session.json` only; the "nothing anywhere" is by construction
  (`CopyHistory` has no `Kept`).
- R7 pass: `code` class and "+2 lines" asserted; foreign clipboard first, own not doubled, narrowing by the whole text;
  shots paste-history, -empty, -passenger-dark/-light seen (code font, note on the right, empty words centred).
- R8 pass: two carets, whole line above the caret line, on the clipboard and a later Ctrl+V pastes it as a line, greyed with
  the reason in a read-only editor.
- R9 open, as agreed: tests and shots exist; the comparison with Passenger's popups is the main session's.
- R10 pass: glyph and tint asserted against `FileLook.File` on both lists; recent-files shot shows the icons.
- R11 **unticked** (F1).

**Findings, most serious first**
- F1 (A3, fault) The password copy is remembered. `ConnectionsController.CopySecret` (src/Nibbles.App/Connections/ConnectionsController.cs:200, :204)
  puts the password on the clipboard; if Paste from History opens within the 30 s, `PasteHistoryController.ShowAsync`
  (src/Nibbles.App/PasteHistory/PasteHistoryController.cs:25) reads it and `CopyHistory.Offered`
  (src/Nibbles.Core/Text/CopyHistory.cs:31) takes it in as another program's text: it is shown as a row, kept in memory
  after the clipboard is cleared, and choosing it puts it back on the ordinary clipboard (Windows' clipboard history
  included), undoing `PrivateClipboard`'s exclusion. The owner said "the password copy stays out". Needs a window test
  (copy a password, open Paste from History, it is not offered) and the fix (e.g. the window tells the history the text
  it must never take, or `Offered` skips the text Connections last copied).
- F2 (gate) The committed ledger fails `ProcessRulesTests` (see Gates); commit the joined lines.
- F3 (ask coverage, for the owner) A3 is "Yes, every window copy"; the terminal's Copy (src/Nibbles.Terminal/TerminalView.cs:862,
  its copy button and selection copy) is a copy the window makes and is not remembered. The Design names it as a risk and
  `passenger-decisions.md` §8 records it, but that was written before the owner's answer, and no R item says it is out.
  Either an R item for it or the owner's word that it stays out. (The find fields' TextBox copies are a lesser case of the
  same.)
- F4 (rule test strength) `ClipboardRulesTests` allows the whole of `MainWindow.ContextMenus.cs` (tests/Nibbles.Tests/ClipboardRulesTests.cs:16):
  a second `SetTextAsync` added there passes. Narrow it to the one `CopyText` method. The rule also scans only
  `src/Nibbles.App`, so a copy added in `Nibbles.Ui` or `Nibbles.Editor` (outside `CodeEditors.Create`) would miss it.
- F5 (design, judged as asked) `RecentFilesController.Moved` sets `carrying` and clears it by a posted job
  (src/Nibbles.App/RecentFiles/RecentFilesController.cs:54-55). Not racy today: `ExplorerController.Move`
  (src/Nibbles.App/Explorer/ExplorerController.cs:357-370) closes and reopens the tabs synchronously in the same dispatcher
  turn, and `Tabs.SelectionChanged` calls `ShowActive` synchronously, so every `Shown` it causes lands before the job
  runs. It is fragile: it depends on the Explorer's reopen staying synchronous (an awaited open would let a carried file
  jump to the front), and it is a hidden time-based coupling. A scope the Explorer opens and closes around the move
  (or the window suppressing `Shown` while it carries tabs) would say it outright. Not blocking.
- F6 (tests) Copy Hash and Problems' Copy have no window test; they are held only by the rule test (both call `host.CopyText`,
  checked by reading `HistoryController.cs:49` and `MainWindow.Problems.cs:30`). Acceptable given F4 is tightened; a one-line
  window test for Problems' Copy would make R11's evidence direct.
- F7 (minor) Both `Open` helpers wait a fixed 50 ms after the popup is found (tests/Nibbles.Tests/Window/RecentFilesTests.cs:57,
  PasteHistoryTests.cs:42). `docs/engineering-rules.md` allows `Headless.Pass` only to let a frame draw; the assertions that
  follow read rows, which a `Headless.Until` on the rows would wait for.

**Builder's points, judged**
- `IExplorerHost.Moved`/`Removed` moved from `MainWindow.Bookmarks.cs` to `MainWindow.Explorer.cs`: right; the Explorer's
  host answers there and fans out to both controllers; order kept (bookmarks first).
- `BookmarkTests.Row`/`ChooseRow` made internal and reused: fine; a shared Explorer test helper would be tidier but this
  is not a near copy.

**Rules checked in the diff**: no size, colour, key or class literal found (`Gaps.Tight`, `StyleClasses.Code`,
`Shortcuts.RecentFiles`/`PasteFromHistory`, `FileLook.File`); two `AppAction`s on menu, palette and keys; feature folders
`RecentFiles/` and `PasteHistory/` with controller, host interface and words; Core types take no Avalonia; path
comparisons go through `Paths`; `Choice`/`Palette` and `ListKeys.Search` extended in place for every popup, not copied. No
private names or paths in the diff.

**Not checked**: Linux (WSL) run; the comparison with Passenger's own popups (R9, main session); a copy of a very large
text (the Design's risk); two windows writing the session at once.

**Fixes** (after the review)
- F1: the window knows the password it put on the clipboard (`ConnectionsController.SecretOnClipboard`, set by the password
  copy, cleared with it); `PasteHistoryController` passes it to `CopyHistory.Offered(clipboard, secret)`, which never takes
  that text in. Held by `PasteHistoryTests.A_password_copy_is_never_remembered_nor_offered` (a seam,
  `ConnectionsController.PutPrivately`, keeps the owner's clipboard out of it) and `CopyHistoryTests.Offered_never_takes_in_the_secret_the_window_put_there`.
- F3 / R12 (A5): `TerminalView.CopiedEvent` (bubbling, raised after the terminal's copy) is heard by the window with one
  handler and remembered; `PasteHistoryTests.A_terminals_copy_is_remembered`.
- F4: `ClipboardRulesTests` allows `MainWindow.ContextMenus.cs` only inside the `CopyText` method, scans `Nibbles.App`,
  `Nibbles.Ui`, `Nibbles.Editor` and `Nibbles.Terminal`, lists each exception with its reason (Connections' secret, About's
  report, the terminal's event) and fails an exception that no longer writes.
- F5: the posted `carrying` flag is gone. `IExplorerHost.Reopening()` is a scope the Explorer opens around reopening the
  moved editors (`ExplorerController.Move`); `RecentFilesController.Carrying()` counts it, so `Shown` is skipped exactly
  inside it. `Rename_in_explorer_keeps_its_place`, `Cut_and_paste_in_explorer_moves_it`, `Folder_rename_carries` stay green.
- F6: `PasteHistoryTests.Problems_copy_is_remembered` (the Problems host's Copy; Copy Hash is held by the rule test).
- F7: both `Open` helpers wait until the popup shows its rows or its empty words (`RecentFilesTests.Drawn`), not 50 ms.

## Audit

Closed 2026-12-16 on `feature/recent-files-paste-history` (from `main` at 5d3f11a).

- Commits: 82c96cf, 7febf1f (ledger, design, plan); f610a34 (group A, Core's lists); df5e907 (group B, the shared
  popup and the editor's copy event); d5e3550, 42bdb67, 2f1f9f4 (ledger form, R9, the review and A5); 366b695, 26deda6
  (group C, the two features and their tests); f2e79ee (the review's fixes: F1, F4–F7, R12).
- Checked: `dotnet test Nibbles.slnx -c Release` at f2e79ee by the main session, 386 unit and 572 window and rule tests
  passing, no warnings. Every R item ticked with its tests. The shots `recent-files*` and `paste-history*` looked at (dark
  and light), and compared beside Passenger's own two popups taken from the owner's Passenger (R9). The review's F2
  (the ledger's form) fixed in 42bdb67; F3 put to the owner (A5) and built (R12).
- Not checked: Linux (the WSL suite was not run; on Linux the password copy is noted without `PrivateClipboard`); the
  running app by hand; very large copies (kept whole, at most 100); two windows writing `session.json` at once (a known
  fault in STATUS); Copy Hash has no window test of its own (held by `ClipboardRulesTests`); a terminal copy is held as
  not whole lines.
- Left for later: Recently Changed Files ("Show edited only", Q3); the placeholders' words differ from Passenger's.
