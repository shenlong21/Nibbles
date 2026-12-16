# Bookmarks (the short list, 4)

status: done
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
- A4 (2026-12-15) On the design's D1 (a file deleted outside Nibbles): "Yes, keep them".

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

- [x] R1 Toggle Bookmark sets a bookmark on the caret's line, or removes the one there, from the menu, the palette and its key. In an untitled file it is greyed, saying it needs a saved file. (A1, A2) — evidence: BookmarkTests.Toggle_sets_and_removes_from_keys_menu_and_palette, BookmarkTests.Toggle_is_greyed_in_an_untitled_file_saying_why, BookmarkListTests.Toggle_adds_then_removes
- [x] R2 A bookmarked line shows a mark in the gutter left of the line numbers, drawn from the theme's brushes; a numbered one shows its digit. (A1) — evidence: BookmarkTests.Gutter_shows_a_ribbon_and_a_digit (decorations and the strip's pixels in BrushKeys.Bookmark), picture bookmarks-gutter, ThemeTests
- [x] R3 A bookmark moves with its line as text is typed, pasted or deleted above it; two brought onto one line become one, a numbered one kept. (A1) — evidence: BookmarkTests.Bookmark_rides_its_line_as_lines_are_typed_pasted_and_deleted_above, BookmarkTests.Two_brought_onto_one_line_become_one_keeping_the_numbered, BookmarkListTests.Carried_merges_keeping_the_numbered
- [x] R4 Next Bookmark and Previous Bookmark go through every bookmark of the folder in file and line order, opening the file, and wrap round past the last; with none they are greyed and say why. (A1) — evidence: BookmarkTests.Next_and_previous_go_through_files_in_order_and_wrap, BookmarkTests.Next_is_greyed_with_none_saying_why, BookmarkListTests.Next_orders_by_path_then_line_and_wraps
- [x] R5 Toggle Bookmark 0 to 9 set that digit's bookmark on the caret's line (taking the digit from the line that had it), or remove it on its own line; Go to Bookmark 0 to 9 open its file at its line, greyed and saying why when that digit has none. Keys for 1 to 9: Ctrl+Shift+digit toggles, Ctrl+digit goes; 0 from the palette only, Ctrl+0 staying Zoom Reset. (A1, A2) — evidence: BookmarkTests.Ctrl_Shift_digit_toggles_and_takes_the_digit, Ctrl_digit_goes_to_it, Ctrl_0_stays_zoom_reset_and_bookmark_0_is_from_the_palette, Go_to_a_digit_with_none_is_greyed_saying_why, KeyWordsTests.The_shortcuts_words_name_their_keys (digits 6 to 9), BookmarkListTests.ToggleNumbered_*
- [x] R6 A Bookmarks side window at the left, under the Explorer's stripe, declared once in `MainWindow.ToolWindows.cs` and built as `docs/side-panels.md` says: one row a bookmark in the order set, each the file's icon, `name:line` (a numbered one's digit before it, a folder told apart where two files share a name), then the line's code, muted and cut first as it narrows. Enter or a double-click goes there; Delete and the row's menu remove it. Empty, an `EmptyState` saying what shows there, offering Toggle Bookmark. (A1, A2) — evidence: BookmarkTests.Window_stands_left_bottom_under_the_explorer_stripe, Rows_in_order_set_with_icon_place_and_code, Same_names_are_told_apart_by_folder, Enter_and_double_click_go, Delete_and_the_menu_remove, Empty_offers_toggle, Window_pictures_wide_and_narrow (pictures bookmarks-window-wide, bookmarks-window-narrow), PanelTests.Bookmark_rows_are_as_high_as_the_trees_and_start_where_their_icons_do, NamesApartTests
- [x] R7 Bookmarks are kept per folder and come back when the folder is opened again, on the lines they were carried to; a file renamed or moved in Nibbles keeps its bookmarks; a file deleted loses them, and one deleted outside Nibbles keeps them until the folder next opens. (A1, A4) — evidence: BookmarkTests.Kept_per_folder_and_back_on_carried_lines, A_file_deleted_outside_keeps_its_bookmarks_until_the_folder_opens_again_or_it_is_gone_to, Cut_and_paste_in_explorer_carries (the Explorer's one Move), Rename_in_explorer_carries (F2 through the Explorer's own Rename, its name prompt answered by the NameAsker seam), Folder_rename_carries, Delete_in_explorer_drops (Delete through the Explorer, its confirmation and the removal answered by the DeleteAnswer and Remover seams), Delete_declined_keeps_the_bookmarks, BookmarkListTests.Move_file_and_folder, Drop_file_and_folder, Restore_drops_missing_and_keeps_a_taken_digit, SessionTests.BookmarksComeBackWithTheFolderAndAnOlderSessionHasNone, FolderSwitchTests.A_folder_left_and_opened_again_has_its_tabs_back (A, B, A). Nibbles has no drag and drop of files, so there is no drag test
- [x] R8 A Bookmarks submenu in the Navigate menu holds Toggle, Next, Previous and Show Bookmarks; each command is one `AppAction`, its keys named once in `Shortcuts.cs`: Ctrl+K Ctrl+K toggle, Ctrl+K Ctrl+N next, Ctrl+K Ctrl+P previous, Ctrl+K Ctrl+W the window. (A1, A2) — evidence: BookmarkTests.Navigate_bookmarks_submenu_holds_four_with_their_keys, BookmarkTests.Ctrl_K_chords_run_them
- [x] R9 A window test per item above, a picture of the gutter and of the window beside Passenger's, and the rule tests passing. (A1) — evidence: every item above has its window test and Group A's unit tests; the rule tests pass (KeyWordsTests.Every_gesture_of_every_shortcut_parses_to_the_key_its_words_name holds every Shortcuts key against the parser). Compared with Passenger: its BookmarksView and BookmarkColumn (a row is the file's icon, the digit, the place File.cs:5 in the strong weight, then the code a wide step after it, muted; the gutter a ribbon with the digit in bold) and its Docking/Stripe.cs lines 46-61 (a 1 px rule, 22 px wide, a wide step each side, between the stripe's upper and lower groups of windows), and reference/passenger-look.png for the stripe and side panels. Pictures looked at: bookmarks-gutter (ribbon on line 3, digit 3 bold on line 6, ticks in the strip), bookmarks-window-wide and bookmarks-window-narrow (the Bookmarks window under the Explorer, a rule in the stripe before its button; the place stays whole as the code is cut); PanelTests.The_stripe_parts_its_upper_and_lower_windows_with_a_rule (Dark and Light: the rule's pixels differ from the stripe's; pictures stripe-rule-dark and stripe-rule-light looked at; its own StripeRuleBrush, the frame mixed 0.22 toward the text as Passenger's StripeSeparator, held by ThemeTests.The_stripes_rule_shows_against_the_stripe in every palette) and Bookmark_rows_are_as_high_as_the_trees_and_start_where_their_icons_do; Window_pictures_wide_and_narrow checks the place is not cut. dotnet test Nibbles.slnx -c Release passes at the end; build 0 warnings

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

Every R item can be met as written; no ask is missing from the Requirement. One point is left to the owner (D1, at the end).

**How it works, as seen.** Ctrl+K Ctrl+K on a saved file's line puts a ribbon left of its number (a digit in its place
for a numbered one), and the same mark on the error stripe; again, it goes. The marks ride their lines as text is
typed above. Ctrl+K Ctrl+N and Ctrl+K Ctrl+P step through every bookmark of the folder, opening files, and Back returns
from each step. Ctrl+Shift+1 to 9 set a digit and Ctrl+1 to 9 go to it; 0 is in the palette only. The Bookmarks window
(Ctrl+K Ctrl+W, Navigate > Bookmarks > Show Bookmarks) stands at the left, bottom: rows in the order set, the file's icon,
`3  name.txt:12` (`name.txt:12 (src)` where two files share a name), then the line's code, muted and cut first.

**Shared parts, made or extended first**
- Core `Text/` (beside `PlaceHistory`; no Avalonia, no Passenger text):
  - `LineMarks<T> where T : LineMark`. Marks on files' lines in the order made, as Passenger's `AnchoredMarks`, without
    the anchors: `In(path)`, `Carried(path, (mark, line)…)` (lines an edit carried them to; two on one line become one,
    `Keeps(a, b)` choosing), `Move(from, to)` for a file or a folder, `Drop(path)` for a file or a folder, `Changed(path)`.
    The next kind of line mark (a pinned value, a breakpoint) is another `T`.
  - `Bookmark : LineMark` (with `Digit`) and `BookmarkList : LineMarks<Bookmark>`: `Toggle`, `ToggleNumbered` (taking the
    digit from the line that had it; on its own line, removing it), `Numbered(digit)`, `Next(path, line, step)` in
    `Paths.Comparer` and line order, wrapping round, `Keeps` the numbered one, `Kept` and `Restore(kept, exists)`. The
    App's folder is `Bookmarks/`, so no Core type is named `Bookmarks`.
- Core `Files/`: `Paths.Within(path, folder)` and `Paths.Moved(path, from, to)` (`ExplorerController.TabsUnder` does
  this by hand today and takes them up), and `NamesApart.Of(paths, folder)`: the shortest folder that tells two files of
  one name apart. Editor tabs that share a name can take it later.
- Core `State/Session.cs`: `FolderState` gains `IReadOnlyList<KeptBookmark>? Bookmarks` (path, line, digit), null in
  an older session. Bookmarks are kept where the folder's tabs are, and written at the same moments.
- `Nibbles.Editor`:
  - `LineAnchors<T>`. Passenger's `AnchoredLine` for many lines of one open `TextDocument`: an anchor at each line's
    start, put back to the start after an edit; `Set((key, line)…)`, `Follow()` gives the keys whose lines moved.
    It knows nothing of bookmarks.
  - `BookmarkColumn`. Passenger's, beside `ChangeColumn`: a fixed strip left of the `Gutter`
    (`SetGutterColumns([bookmarks, gutter], [Changes])`) that draws a ribbon, or the digit with `frame.Label`, from
    `Editor.Decorations.BookmarksByLine` and `BookmarkMnemonics`, with `BrushKeys.Bookmark`. It passes every press. Its
    drawn sizes are marked `// design-rule: drawn`.
  - `EditorTab.ShowBookmarks(lines, digits)` sets the decorations, which the stripe already draws.
- Core `Theming`: `BrushKeys.Bookmark`, made in `ThemeBuilder` (a hue legible on the gutter, as `Run`), and mapped to
  `TokenKeys.Editor_Bookmark` in `PassengerTheme` for the stripe. Ui: `IconKeys.Bookmark` with its glyph in
  `Icons.axaml` (Passenger's).
- Ui `ListRow.Content`: its detail can be code (the `code` class, muted, cut at its end), as `detailIsPath` is for a
  path. The row is then the shared row (rule 5 of `side-panels.md`) and needs no new row kind.
- Ui `ListMenus.Item` takes a `why`: a greyed item's tip (`Tips.Text`, shown while disabled). `MainWindow.Entry` passes
  `AppAction.Why`, so every greyed command in a menu says why, not only these.
- App `Docking/ToolWindow`: `Spot` (a `ToolSpot`, the window's home when no theme or move says otherwise), which
  `ToolHost.SpotOf` reads before `Place`'s default. Bookmarks is the first window whose home is `LeftBottom`.
- App `Shell/ITabsHost.Closed(EditorTab)`, called from `TabsController.Remove` and `Clear`: what watches a tab can let
  it go. Bookmarks is its first user.

**The feature**: folder `src/Nibbles.App/Bookmarks/`, namespace `Nibbles.App.Bookmarks`.
- `BookmarksController(IBookmarksHost, BookmarksView)` owns the folder's `BookmarkList`. `Watch(tab)` (from
  `ITabsHost.Opened`, saved files only) makes a `LineAnchors<Bookmark>` over its document; on `Document.Changed`, it
  calls `Carried`. `Unwatch(tab)` is called from `Closed`. On the list's `Changed(path)` it anchors again, calls
  `ShowBookmarks` on that path's tabs and refreshes the view. It also does `Toggle`, `ToggleNumbered(d)`, `Step(±1)`,
  `GoTo(d)`, `Load(kept)` and `Kept`, and `Moved(from, to)` and `Removed(path)`. A bookmark whose file is gone when it
  is gone to is dropped, and the status bar says so.
- `IBookmarksHost` (implemented in `Shell/MainWindow.Bookmarks.cs`): `ActiveEditor`, `OpenEditors`, `Folder`,
  `GoTo(Place)` (done as `navigation.Jump`, so Back returns), `Say(text)`.
- `BookmarksView : PanelView`: a `rows` list, each row `ListRow.Content` (the `FileLook` icon; the digit, two spaces
  and `name:line`, with `NamesApart` where needed; the code as detail; the whole path as tip). `ListKeys` does Enter and
  double-click to go, and Delete to remove; `ListMenus` gives Go to and Remove Bookmark. An `EmptyState` says
  "Bookmarks you set show here" and offers Toggle Bookmark. A line's code comes from the open tab's text, else is read
  from the file once and kept until the file changes. A file `LargeText` would not show whole gets no code.
- `BookmarksWords.cs`: every word (titles, the reasons, the empty state's line, the status bar's).
- Declared once in `MainWindow.ToolWindows.cs`: `ToolWindow(ToolWindowIds.Bookmarks = "bookmarks", "Bookmarks",
  IconKeys.Bookmark, ToolPlace.Side) { Spot = LeftBottom, Keys = Shortcuts.ShowBookmarks }`. A theme's layout naming
  `bookmarks` (Passenger's name) now places it.
- `MainWindow.Actions.cs`: `ToggleBookmark` (`Can`: a saved file in front; `Why`: needs a saved file), `NextBookmark`
  and `PreviousBookmark` (`Can`: any; `Why`: no bookmarks), `ShowBookmarks` ("Show Bookmarks"), and twenty
  numbered ones, `PaletteOnly`: Toggle Bookmark 0–9 and Go to Bookmark 0–9 (`Why`: no bookmark N). Keys always run
  them, as every command's do. One that cannot run says its `Why` in the status bar.
- `Shortcuts.cs`: `ToggleBookmark` "Ctrl+K Ctrl+K", `NextBookmark` "Ctrl+K Ctrl+N", `PreviousBookmark` "Ctrl+K Ctrl+P",
  `ShowBookmarks` "Ctrl+K Ctrl+W", and `ToggleBookmark1`…`9` "Ctrl+Shift+N", `GoToBookmark1`…`9` "Ctrl+N". These are
  constants, not an array: `EditorKeyTests` reads each field's constant. Digit 0 has no keys.
- `MainWindow.Menu.cs`: Navigate gets a `Bookmarks` submenu (Toggle, Next, Previous, a separator, then Show Bookmarks),
  after Last Edit Location.
- Kept per folder: `RememberSession` writes `bookmarks.Kept` into `FolderState`. `Restore` (whether or not tabs come
  back) and `OpenFolderAt` call `Load` for the folder, which first clears the last folder's bookmarks and drops those whose
  file is gone. Lines past a file's end are put on its last line as it opens.
- Rename, move and delete: `ExplorerController` raises `Moved(from, to)` after the disk move and before it opens the
  tabs again, and `Removed(path)` after `Trash.Remove`. The window passes both to the controller. Nothing else in Nibbles
  moves or deletes a user's file.

**R item → proof** (window tests in `tests/Nibbles.Tests/Window/BookmarkTests.cs`, unit tests in
`tests/Nibbles.UnitTests/BookmarkListTests.cs` unless named)
- R1: `Toggle_sets_and_removes_from_keys_menu_and_palette`; `Toggle_is_greyed_in_an_untitled_file_saying_why` (the
  menu item disabled with its tip, the palette leaving it out, the key saying it in the status bar). Unit:
  `Toggle_adds_then_removes`.
- R2: `Gutter_shows_a_ribbon_and_a_digit` (the decorations, and the column's strip drawing the bookmark brush at that
  line), with `Rig.Shot("bookmarks-gutter")` set beside a picture of Passenger's gutter. `ThemeTests` holds
  `BrushKeys.Bookmark` in every palette.
- R3: `Bookmark_rides_its_line_as_lines_are_typed_pasted_and_deleted_above`;
  `Two_brought_onto_one_line_become_one_keeping_the_numbered`. Unit: `Carried_merges_keeping_the_numbered`.
- R4: `Next_and_previous_go_through_files_in_order_and_wrap` (opens the file; Back returns);
  `Next_is_greyed_with_none_saying_why`. Unit: `Next_orders_by_path_then_line_and_wraps`, `Next_from_no_file`.
- R5: `Ctrl_Shift_digit_toggles_and_takes_the_digit`, `Ctrl_digit_goes_to_it`, `Ctrl_0_stays_zoom_reset`,
  `Bookmark_0_from_the_palette`, `Go_to_a_digit_with_none_is_greyed_saying_why`. Unit: `ToggleNumbered_*` (takes,
  removes on its line, numbers a plain one).
- R6: `Window_stands_left_bottom_under_the_explorer_stripe`; `Rows_in_order_set_with_icon_place_and_code`;
  `Same_names_are_told_apart_by_folder`; `Enter_and_double_click_go`; `Delete_and_the_menu_remove`;
  `Empty_offers_toggle`. Two pictures, wide and narrow, show the code giving way first (`Rig.Shot("bookmarks-window")`,
  beside Passenger's). `PanelTests` adds the window (row height, icon alignment). Unit (`NamesApartTests`).
- R7: `Kept_per_folder_and_back_on_carried_lines` (A, then B, then A again); `Cut_and_paste_in_explorer_carries`,
  `Rename_in_explorer_carries`, `Folder_rename_carries`, `Delete_in_explorer_drops`. Unit: `Move_file_and_folder`,
  `Drop_file_and_folder`, `Restore_drops_missing_and_keeps_a_taken_digit`, `PathsTests` (`Within`, `Moved`, case as
  the system has it), `SessionTests` (a session with bookmarks round-trips; an older one reads none).
- R8: `Navigate_bookmarks_submenu_holds_four_with_their_keys`; `Ctrl_K_chords_run_them`.
- R9: the above, and `dotnet test Nibbles.slnx`. Rule tests that take the feature without change: `MenuRulesTests`
  (numbered ones palette-only, no shared keys), `EditorKeyTests` (the editor holds none of the new keys),
  `KeyRulesTests` (`IconKeys.Bookmark`, `BrushKeys.Bookmark`, no literals), `DesignRulesTests` (the column's drawn
  constants, the row by the shared style), `ToolWindowRulesTests`, `LayeringTests` (the Core part takes no Avalonia or
  Passenger text). No new rule test is needed: each fault of a kind that could come again (a key the editor holds, a
  command in no menu, a literal key) already has its rule.

**Where Nibbles goes another way than Passenger** (the worker writes these in `docs/passenger-decisions.md`, and
removes "bookmarks" from the Themes section's "Left out")
- The store is split. Its logic is in Core and the anchors are in `Nibbles.Editor`, because Core may not take Passenger's
  `TextDocument`. Passenger keeps both in the App.
- Bookmarks are kept in `session.json`'s `FolderState`, not a `bookmarks.json` per folder. Nibbles has no per-folder
  state folder, and the tabs are kept there.
- Two files of one name are told apart by a folder, not a project. Nibbles has no projects.
- Ctrl+Shift+5 has keys, because nothing here takes it. Digit 0 has none, because of Zoom Reset. There is no Alt+2 or
  Ctrl+` for the window, and no plain-K second key (`AppAction` holds one chord).
- A closed file's row shows its code, read from disk. Passenger's shows none.
- A file deleted in Nibbles loses its bookmarks, and so does one gone when its folder opens.

**Risks**
- The bookmark strip is always there, as Passenger's, so the code stands a strip further right in every editor. Pictures
  and tests that measure the gutter's width or the text's left edge (`EditorTests`, `PanelTests`, shots) are expected to
  change and are checked again.
- `Session` keeps the last 30 folders. A folder left longer ago loses its bookmarks with its tabs.
- Two windows each write the whole `session.json`. That is already so for tabs. A window can write a folder's stale state
  over the other's, and losing bookmarks that way costs more than losing tabs. This is not fixed here; it is a fault for
  STATUS.
- Ctrl+Shift+digit is read by `Key.D1` to `D9`. On a layout whose digits need Shift (AZERTY), these keys may not arrive
  as written. The palette always reaches them. This is noted, not tested.
- Undo does not bring back bookmarks merged by an edit, as in Passenger.

**Open points**
- D1 A file deleted outside Nibbles (another program, a branch switch) while the folder is open. Recommendation: keep
  its bookmarks until the folder is next opened and drop them then if the file is still gone. Going to one in the
  meantime drops it and says so. This keeps them through a branch switch that brings the file back. — answer: as
  recommended (A4)

## Plan

Two groups, built one after the other (B stands on A). No file is in both.

**Group A: the shared parts** (Core, Editor, Ui; unit tests)
1. Core `Text/LineMarks.cs` (`LineMark`, `LineMarks<T>`), `Text/BookmarkList.cs` (`Bookmark`, `KeptBookmark`,
   `BookmarkList`).
2. Core `Files/Paths.cs`: `Within`, `Moved`. Core `Files/NamesApart.cs`.
3. Core `State/Session.cs`: `FolderState.Bookmarks`.
4. Core `Theming/BrushKeys.cs`, `Theming/ThemeBuilder.cs` (and `PassengerTheme`'s map to `TokenKeys.Editor_Bookmark`):
   `BrushKeys.Bookmark`.
5. `Nibbles.Editor/LineAnchors.cs`, `Nibbles.Editor/BookmarkColumn.cs`, `Nibbles.Editor/EditorTab.cs`
   (`ShowBookmarks`, the column set in the gutter).
6. Ui `IconKeys` + `Icons.axaml` (`Bookmark`); `ListRow.Content`'s code detail; `ListMenus.Item`'s `why`.
7. Unit tests: `tests/Nibbles.UnitTests/BookmarkListTests.cs`, `NamesApartTests.cs`, and the new cases in the
   existing `PathsTests` and `SessionTests`; `ThemeTests` for the brush.

**Group B: the feature** (App; window tests; docs)
1. `Docking/ToolWindow.cs`, `Docking/ToolHost.cs`: `Spot`.
2. `Shell/ITabsHost.cs`, `Shell/TabsController.cs`: `Closed(EditorTab)`.
3. `Explorer/ExplorerController.cs` (and its host interface): `Moved`, `Removed`; `TabsUnder` takes `Paths.Within`.
4. `Bookmarks/BookmarksController.cs`, `IBookmarksHost.cs`, `BookmarksView.cs`, `BookmarksWords.cs`;
   `Shell/MainWindow.Bookmarks.cs`.
5. `Shell/MainWindow.ToolWindows.cs`, `Shell/MainWindow.Actions.cs` (`Entry` passing `Why`), `Ui/Shortcuts.cs`,
   `Shell/MainWindow.Menu.cs`, `Shell/MainWindow.Session.cs` (keep and load).
6. `tests/Nibbles.Tests/Window/BookmarkTests.cs`, `PanelTests` (the window), gutter-width tests and pictures that move.
7. `docs/passenger-decisions.md` (the six differences; "bookmarks" out of "Left out"); `docs/STATUS.md`'s "Known to be
   wrong" gets the two windows writing `session.json` over each other.

## Review

Reviewed 2026-12-15 against A1–A4, on `git diff main...feature/bookmarks` at b41b847.

**Verdict: fail.** R7 and R9 are unticked (below); the rest hold. Nothing is wrong in what a person does, but two
items' evidence does not show what they say, and there are two faults with no rule test.

**Gates.** `dotnet build Nibbles.slnx`: 0 warnings, 0 errors. `dotnet test Nibbles.slnx -c Release`: 354 unit and 493
window tests pass, 0 fail.

**Each R item against the asks**
- R1 holds (A1, A2 "untitled: Not offered"): the key, menu and palette toggle; untitled greys the menu item with "needs a
  saved file" as its tip shown while it is disabled, the palette leaves it out, and the key says it in the status bar.
- R2 holds: decorations and strip pixels in `BrushKeys.Bookmark`; the gutter picture shows ribbon and digit. The column's
  sizes are Passenger's `BookmarkColumn` to the pixel.
- R3, R4, R8 hold as tested.
- R5 holds: Ctrl+Shift+1–9 and Ctrl+1–9 driven by keys; digit 0 is palette-only; Ctrl+0 is Reset Zoom's alone. The test
  checks that Ctrl+0 does not move the caret, not that the zoom resets.
- R6 holds. Showing the window does not give its list the keys, but no other side window does that (Explorer, Structure
  and History's `Shown` don't focus), and Passenger's Bookmarks view doesn't either. This is not a finding.
- **R7 unticked.** Two of its clauses have no evidence that a person's action brings them about. "A file deleted loses
  them": `Delete_drops` calls `IExplorerHost.Removed` by hand. The Explorer's Delete (`ExplorerController.cs:460-473`,
  `host.Removed` at 472) is read but run by no test, because `ConfirmDeleteAsync` and `Trash.Remove` have no seam.
  `Drag_move_carries` names a move that does not exist: the Explorer has no drag and drop (`Explorer/` has no
  `DragDrop`), and the test calls `IExplorerHost.Moved` by hand. `Rename_in_explorer_carries` drives cut and paste, not
  Rename. Both go through the one `Move`, which is acceptable, but the name should say so. To tick it again:
  - give the delete confirmation a seam, as `FolderPicker` is one, and drive the Explorer's real Delete (into a temp
    folder's file);
  - drop `Drag_move_carries` or rename it to what it does.
  The D1 clause (A4) holds: `A_file_deleted_outside_…` deletes behind Nibbles' back, nothing is dropped, going to one
  drops it and says "c.txt is gone: its bookmarks are dropped", and `Load` drops only those still gone. It stands in
  `Load` for a real reopen, which `Kept_per_folder_and_back_on_carried_lines` drives.
- **R9 unticked.** The item says the pictures are set "beside Passenger's". The evidence says only "looked at", and
  `reference/passenger-look.png` shows neither a bookmark nor a Bookmarks window, so no comparison is on record. Read
  beside Passenger's code (`Docking/Stripe.cs`, `ToolWindows/BookmarksView.cs`), the pictures show two differences that
  neither the ledger nor `passenger-decisions.md` mentions:
  - Passenger's stripe puts a separator between its upper and lower groups (`Stripe.cs:46-61`, `StripeSeparator`).
    Nibbles' `Docking/Stripe.cs` has none, so Bookmarks, the first window whose home is the lower group, reads as a
    sixth top button under History.
  - Passenger's row shows `File.cs:5` in `strong` with `Gaps.Wide` before the code. Nibbles' `ListRow.Content` shows it
    in the normal weight with `Gaps.Normal`.
  To tick it again: either make the stripe's group gap a part of the `ToolHost`'s stripe, or write it as a known
  difference, and write the row's weight in `passenger-decisions.md` (it follows `side-panels.md` rule 5).

**Findings, most serious first**
1. `src/Nibbles.Ui/Controls/KeyWords.cs:39-42`: a fault fixed (a lone digit 6–9 parsed as Avalonia's `Key` value, so
   "Ctrl+6" was Ctrl+Enter) with only four `[InlineData]` rows. The same fault comes back for the next single character
   a shortcut names that the switch lacks (`;`, `[`, `'`). It needs a rule test: every `Shortcuts` constant, each
   gesture through `KeyWords.Gesture`, gives a key whose name matches what the words say (or round-trips through the
   tip's words).
2. R7's delete and drag evidence (above).
3. R9's comparison, and the stripe without a group separator (above).
4. `src/Nibbles.App/Shell/MainWindow.Actions.cs:572-588`: "a command's keys, pressed where it cannot run, say its Why in
   the status bar" is a behaviour of every `AppAction` with a `Why`, built in a bookmark-only helper (`Marking`) with its
   words in `BookmarksWords.Cannot` (`BookmarksWords.cs:40`). Back and Forward have a `Why` and still say nothing on
   their keys. This belongs to `AppAction` or the window's key dispatch, with the words in the Shell's home (CLAUDE.md:
   nothing built for one place).
5. `src/Nibbles.App/Shell/MainWindow.axaml.cs:410-415`: the reorder fixes a fault older than this feature (folder A, then
   B, then A lost A's tabs, because `ShowActive` wrote the empty state first). It is held only by a step inside
   `Kept_per_folder_and_back_on_carried_lines` (`BookmarkTests.cs:464`), which is named for bookmarks. It is not written
   as a fault (STATUS, or an ask of a fix ledger), and has no test named for the tabs.
6. A1's first words ("refresh it": `docs/passenger-features.md`) have no R item. The refresh was done (the diff, and
   STATUS's note), but no item records it.
7. Waits by guessed time, against `engineering-rules.md` ("Wait for what you check"):
   - `BookmarkTests.cs:174-176`: `Pass(500)`, then asserting Back's place;
   - `BookmarkTests.cs:250`;
   - `BookmarkTests.cs:686` (`OpenFolder`'s `Pass(300)`).
   Also, `Window_pictures_wide_and_narrow` (`:430`) asserts only that the code stays inside its row, not that the title is
   whole when narrow; the picture shows it is.
8. `src/Nibbles.Core/Theming/BrushKeys.cs:14`: `BorderLine ="BorderLineBrush"` lost its space in the edit that added
   `Bookmark`.

**Checked and holding**
- Layering: Core `LineMarks`/`BookmarkList`/`NamesApart` take no Avalonia; `LineAnchors` and `BookmarkColumn` are in the
  editor.
- The feature's folder, controller and `IBookmarksHost`; one `AppAction` a command.
- Keys named once in `Shortcuts.cs`; `IconKeys.Bookmark` and `BrushKeys.Bookmark` in their homes, the brush made in
  `ThemeBuilder` and held in every palette by `ThemeTests`.
- Paths through `Paths.Within`/`Moved`/`Comparer`; the drawn sizes are marked `design-rule: drawn`.
- The view: a `PanelView` with a `rows` list of `ListRow.Content`, `ListKeys`, `ListMenus` and `EmptyState`.
- `passenger-decisions.md` has the six differences, and "bookmarks" is out of "Left out". `STATUS.md` has the two
  windows writing `session.json` over each other.
- No private names, paths or emails in the diff.

**Not checked**
- The running app by hand (keys on a real keyboard, AZERTY digits, a menu's disabled tip on hover).
- The Linux suite (WSL).
- A theme's layout naming `bookmarks`.
- Performance of `Refresh` (it runs `NamesApart` and stats each closed file on every change) with many bookmarks.

### Second review

Reviewed 2026-12-16 on the fixes in 6f80b76 (`git show 6f80b76`), against the first review's findings 1–5, 7 and 8 (finding 6
is left to the audit).

**Verdict: pass with findings.** Every R item holds and R7 and R9 stay ticked. Findings 1 and 2 below should be fixed
before the merge. One is a flaky test, reproduced here. The other is the new stripe rule, which no dark theme draws.

**Gates.** `dotnet build Nibbles.slnx` (Debug) and `-c Release`: 0 warnings, 0 errors. `dotnet test Nibbles.slnx -c Release`,
two full runs: 354 unit and 498 window tests passed, 0 failed, both times. `Delete_in_explorer_drops` was then run 18 more
times on its own or with one other test. It failed once: "Waited 20 s for a.txt to be selected and focused."

**The first review's findings, checked**
1. Holds. `KeyWordsTests.Every_gesture_of_every_shortcut_parses_to_the_key_its_words_name` reads every `Shortcuts`
   constant by reflection and checks each gesture's last word against `KeyWords.Gesture`. A single character the test does
   not know counts as a fault, so a new `;` or `[` fails it.
2. Holds, apart from finding 1 below. `Rename_in_explorer_carries` presses F2 on the tree, and `Delete_in_explorer_drops`
   presses Delete. Both go through the Explorer's own `Rename` and `Delete` (`ExplorerController.cs:435-475`).
   `Drag_move_carries` is gone and the cut-and-paste test is named for what it does. The seams are shaped like `FolderPicker`
   (`MainWindow.axaml.cs:342`): `internal` nullable delegates on the window, null in production so the real dialog or
   `Trash.Remove` runs, and seen only by `Nibbles.Tests` (`InternalsVisibleTo`). They are not a back door.
   `IExplorerHost.AskNameAsync`/`Remove` only pass the call to the window, which is the host's job.
3. The row holds: `ListRow.cs:84-95` makes the place strong with `Gaps.Wide` before the code, as `BookmarksView.cs:99`
   in Passenger does, and the pictures show it. The stripe rule has the right shape: `Sizes.StripeRule` 22, a hairline,
   `Gaps.Wide` each side, held by `PanelTests.The_stripe_parts_…`. It is not seen in dark themes (finding 2).
4. Holds. `RunByKeys` (`MainWindow.Actions.cs:79-87`) says `ShellWords.CannotRun` for every `AppAction` with a `Why`.
   `Marking` no longer guards; the controller's own checks (`BookmarksController.cs:78-112`) cover a run from elsewhere.
   `FolderSwitchTests.Back_and_Forward_keys_say_why_where_they_cannot_run` holds Back and Forward.
5. The test holds: `FolderSwitchTests.A_folder_left_and_opened_again_has_its_tabs_back` goes A, B, A. The fault is still not
   written as a fault found and fixed (STATUS or the Audit): finding 4.
7. Holds. The three guessed waits are now `Until`s on what is checked. The narrow picture now checks that the place is not
   cut: it compares its laid-out width with its width measured without limit.
8. Holds.

**Pictures.** `bookmarks-gutter`, `bookmarks-window-wide` and `-narrow` (light, retaken in these runs) show the ribbon and
the bold digit, the strong place, the code muted and cut first, and the place whole when narrow. They also show a rule
between History and Bookmarks. It is faint: (211,218,230) on (226,231,240). `editor-stripe-passenger-dark` shows no rule at
all: every pixel between History and Bookmarks is the stripe's ground (8,11,17). `reference/passenger-look.png` shows a
plain rule between the upper and lower groups.

**Findings, most serious first**
1. `tests/Nibbles.Tests/Window/BookmarkTests.cs:592-618`: `Delete_in_explorer_drops` is flaky (failed once in 18 runs
   here, and once in the builder's full run). It writes `b.txt` (`:595`) after the window has read the folder, so the
   watcher's 300 ms refresh (`MainWindow.axaml.cs:40`, `:203`, `:221-223`) comes at a time nothing waits for. The
   test's wait for "the tree" (`:601`) holds at once, because `a.txt`'s row was there from the start. When the refresh
   lands inside `ChooseRow` (`:753-760`), `ExplorerNode.Refresh` clears and refills the children (`ExplorerNode.cs:102-108`).
   That drops the row's container and its focus, so the `Until` on "selected and focused" never holds and times out at
   20 s. The Delete path itself is not at fault: `Remove` and `Removed` run one after the other on the UI thread
   (`ExplorerController.cs:471-472`), so the asserts after "the file to be deleted" are sound. What would make it wait for
   the right thing: wait for `Row(rig, "b.txt")` (what the refresh makes) before choosing a row, or write `b.txt` before the
   tree is first read. `ChooseRow` could also set the selection and focus inside its wait, so that a refresh is
   outlasted. Any later test that writes a file and then calls `ChooseRow` on a row that was already there has the same race.
2. `src/Nibbles.App/Docking/Stripe.cs:30`: the stripe rule is drawn in `BrushKeys.BorderLine`, which every dark theme
   makes equal to the stripe's own ground (`ThemeBuilder.cs:41`, `divider = frame`). So the rule is invisible in every
   dark theme, the Passenger look included. In light themes it is faint. Passenger draws it in a brush of its own,
   `StripeSeparator` = `Mix(frame, text, 0.22)` (`Stripe.cs:54` there, `ThemePalettes.cs:107`). The rule test
   (`PanelTests.cs:72`) checks only that `Background` is not null, so it passes while nothing shows. It needs a brush made
   in `ThemeBuilder` (a `BrushKeys` entry held by `ThemeTests`), and a test that checks the rule's pixels stand apart from
   the stripe's ground in a dark and a light theme.
3. `tests/Nibbles.Tests/Window/BookmarkTests.cs:621-633`: `Delete_declined_keeps_the_bookmarks` waits a guessed
   `Pass(100)` (`:629`) and never checks that the confirmation was asked. If Delete never reached the Explorer it would
   still pass. It should wait for `DeleteAnswer` to have been called, as `Delete_in_explorer_drops` does.
4. The older fault fixed by the reorder (A, B, A lost A's tabs) has its own test now. It is still not written down as a fault
   found and fixed (STATUS or the Audit).
5. Ledger R7 (line 55) names `Delete_drops (the window's hand-off)` as evidence, but no such test exists any more: it
   became `Delete_in_explorer_drops`. The clause is held by the tests named beside it. Also, `passenger-decisions.md` items
   7 and 8 are in a list of places where Nibbles goes another way. Item 7 records that Nibbles now does as Passenger does,
   which is not a difference.

**State of every R item:** R1 to R9 ticked. R7 holds, but its delete clause rests on a test that is flaky (finding 1).
R9 holds for the pictures named, which are light. The dark look of its stripe rule does not hold (finding 2).

**Not checked:** the running app by hand; the Linux suite (WSL); hovering a greyed menu item for its tip; themes other
than the default light and Passenger dark, for the rule.

## Audit

Closed 2026-12-16 by the main session, after the second review passed with findings and they were fixed.

**Commits on `feature/bookmarks`:**
- `9f6fadf`: `passenger-features.md` refreshed against Passenger `c0791cbc3`. This answers A1's "refresh it", which has no R item of its own.
- `ec6f2f2`, `dd4afba`, `a605a84`, `b8b3cb7`, `ac3d111`: the ledger, the approval, the design and the plan.
- `ee08493`: group A, the shared parts.
- `b41b847`: group B, the feature.
- `6f80b76`: the first review's fixes.
- `47d5741`: the second review's fixes.

**Checked:**
- `dotnet build Nibbles.slnx` gives 0 warnings.
- `dotnet test Nibbles.slnx -c Release` passes: 354 unit and 529 window tests at `47d5741`, as the builder ran it. The second reviewer ran it twice at `6f80b76`, and it passed both times.
- `Delete_in_explorer_drops` and `Delete_declined_keeps_the_bookmarks` passed 20 runs in a row after the fix. Each run was a fresh process, not under the full suite's load.
- Pictures, looked at by the main session:
  - `bookmarks-gutter`: a ribbon, and the digit in its place.
  - `bookmarks-window-wide`: the window under the Explorer; each row is the icon, a strong place, then muted code.
  - `stripe-rule-dark`: the rule between History and Bookmarks, visible on the dark stripe.

**Faults found and fixed on the way** (older than this feature, now each held by a test):
- `Ctrl+6` to `Ctrl+9` were read as Ctrl+Enter, which `KeyWords` lacked.
  - Held by `KeyWordsTests.Every_gesture_of_every_shortcut_parses_to_the_key_its_words_name`.
- A folder left and opened again in one window lost its tabs: `OpenFolderAt` wrote the session before `RestoreTabs` read it.
  - Held by `FolderSwitchTests.A_folder_left_and_opened_again_has_its_tabs_back`.
- A command's key that could not run said nothing; now every one says its reason in the status bar.
  - Held by `FolderSwitchTests.Back_and_Forward_keys_say_why_where_they_cannot_run`.

**Not checked:**
- The running app by hand, apart from the pictures.
- The Linux suite in WSL.
- A greyed menu item's tip on hover.
- The stripe rule in themes other than the Passenger look and the default light. `ThemeTests` holds its contrast in every palette.
- How fast the window refreshes with many bookmarks.
- Ctrl+Shift+digit on layouts like AZERTY.

**Left open:** two windows writing `session.json` over each other can lose bookmarks, in STATUS's "Known to be wrong". The first review's text names `Delete_drops`, since removed; the second review notes it.
