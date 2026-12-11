# The editor's commands, tabs, Git and moving around (the short list, 1 to 3)

status: done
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
- A5 (2026-12-11) On the design's questions: Ctrl+K keys "how much time for two key ones"; Close Unpinned "Keep Close All
  as is"; Commit and Push "One split button"; two files in the Explorer "Several rows (Recommended)".
- A6 (2026-12-11) Two-key keys, once told what they cost: "Two-key keys (Recommended)".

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
- [x] R1 Fold to level 1, 2, 3, 4 and 5 (each a command): folds at that depth and deeper close, those above open. (A1) — evidence: `EditorCommandTests.Fold_to_level_two_closes_the_second_depth_and_opens_the_first` (Ctrl+K Ctrl+1, 2 and 5 pressed as two keys; picture `fold-level-two`); the Code > Folding menu, picture `menu-code-dark`
- [x] R16 Fold to Definitions (every member's body closes, the declarations stay in sight) and Fold Doc Comments (each doc comment block closes), from the language server's folding ranges where it says their kind, else from the file's document symbols and comment lines. (A2) — evidence: `EditorCommandTests.Fold_doc_comments_closes_a_comment_block_over_a_function_with_no_server_and_leaves_the_body`, `JsonAndFoldTests` (`Classify`: bodies from symbols, doc comments from the marker); Fold to Definitions' bodies come only from a server's symbols, so no headless window test shows them: by hand with a server — unticked by the reviewer, 2026-12-11: half the item rests on a hand check not yet made (as R11's does); see Review F4 — re-ticked, 2026-12-11: checked by hand (Debug build at 7c55691 through Passenger's `run`, a scratch `.ps1` with two functions, a `<# #>` and a `##` doc comment, PowerShell Editor Services): Fold to Definitions from the palette closed both function bodies with `function Get-Total {` and `function Show-Total {` left in sight, and the leading `<# #>` block; the first press, while the server was starting, folded nothing (as R11's first F7)
- [x] R2 Fold Recursively and Unfold Recursively at the caret: the fold holding the caret and all inside it. (A1) — evidence: `EditorCommandTests.Fold_and_unfold_recursively_take_the_block_at_the_caret_and_those_inside_it`
- [x] R3 Paste as Plain Text: the clipboard's text pasted as it is, without the editor's indent fixing or a format on paste. (A1) — evidence: `PasteTests.Plain_paste_keeps_the_clipboards_indentation_where_Paste_fixes_it` (from the palette: its key, Ctrl+Alt+Shift+V, is AltGr's to a headless Windows window, so the key itself is not pressed in a test)
- [x] R4 New Line Below (Ctrl+Enter) and New Line Above (Ctrl+Shift+Enter): an indented empty line, caret on it, wherever the caret was on its line. (A1) — evidence: `EditorCommandTests.Ctrl_Enter_and_Ctrl_Shift_Enter_open_an_indented_line_below_and_above`
- [x] R5 Delete to Line End and Delete to Line Start: from the caret, one undo step; never past the line. (A1) — evidence: `EditorCommandTests.Delete_to_line_end_and_start_take_the_rest_of_the_line_in_one_undo_step_and_never_the_break`, `LineEditsTests`

Item 2, tabs, Git, files, lines:
- [x] R6 Close to the Left, in the tab's menu and the palette; pinned tabs stay, an unsaved tab asks as closing does now. (A1) — evidence: `ContextMenuTests.Close_tabs_to_the_left_closes_those_before_keeps_pinned_ones_and_asks_for_an_unsaved_untitled_one` (picture `menu-tab-left`); the palette lists it (`MenuRulesTests.Every_command_is_in_a_menu_or_named_palette_only`); a terminal tab staying is not shown by a test (none opens headless)
- ~~R6b Close Unpinned~~ — dropped: owner, 2026-12-11 (A5: "Keep Close All as is"; Close All already leaves pinned tabs open)
- [x] R7 Commit and Push: one command, and one split Commit button whose drop-down holds Commit and Push in place of the two buttons there are (A5); it pushes only when the commit was made, and a failed push says so as Push does now. (A1) — evidence: SourceControlTests.The_git_view_has_one_split_Commit_button_whose_drop_down_commits_and_pushes, ContextMenuTests.The_palettes_Commit_and_Push_commits_the_message_and_pushes_it
- [x] R8 Compare Files: two files chosen in the Explorer, compared in the diff tab there is, from the Explorer's menu and the palette (it asks for the second file when one is chosen). (A1) — evidence: `ExplorerMenuTests.Ctrl_click_chooses_several_rows_and_Compare_Files_opens_one_diff_tab_of_the_two` (picture `compare-files`), `ExplorerMenuTests.With_one_file_chosen_Compare_With_asks_for_the_second_from_the_file_list`, `DiffTests.Two_files_compared_show_both_sides_and_cannot_be_edited`, `ContextMenuTests.The_palettes_Compare_Files_compares_the_two_files_chosen_in_the_Explorer`, `ContextMenuTests.A_comparison_of_two_files_stays_when_the_repository_is_read_again` (in a Git repository), `ContextMenuTests.A_popup_a_palette_command_opens_stays_open_and_takes_the_keys` (the one-file path from the palette)
- [x] R9 Go to Line (it takes `line:column` already) also takes `:column`, as a popup on the shared popup frame under the title bar (as Go to File is), with the current line and the line count in its hint; the caret moves as it is typed, Esc puts it back where it was; a number past the end goes to the end; the dialog is removed. (A1, A3) — evidence: `GoToLineTests` (typing, `:column`, past the end, Escape, Enter then Back; picture `go-to-line`), `NavigationPlaceTests`, `EditorCommandTests.The_keys_and_the_status_bar_item_open_the_go_to_line_popup` (Ctrl+G and the caret item); `MainWindow.GoToLine` and its dialog are gone, and `LinePlace.Of` with it

Item 3, moving around:
- [x] R10 Last Edit Location (Ctrl+K Ctrl+Q): back to where the text was last changed, across files; again goes to the one before. (A1) — evidence: `NavigationTests.Last_edit_location_goes_back_across_files_one_edit_at_a_time`, `NavigationPlaceTests`, `EditorCommandTests.Ctrl_K_Ctrl_Q_goes_back_to_the_last_edit_and_the_status_bar_says_it_waits` (the two keys; the status bar says it waits), `EditorCommandTests.Escape_or_another_key_ends_the_wait_for_a_second_key`
- [x] R11 Next Usage and Previous Usage (F7, Shift+F7) of the symbol under the caret, from the language server's document highlights, each highlighted; with no server, the whole word's matches. (A1) — evidence: no server, `NavigationTests.Next_and_previous_usage_step_through_the_words_matches_with_no_server`; with a server, checked by hand 2026-12-11 (Debug build at 39dcd41 through Passenger's `run`, a scratch `.ps1`, PowerShell Editor Services): on `$total` F7 lit `$total` on lines 3, 5 and 7 only (not "Total" in the function names nor "total" in a string, which word matches would take) and stepped 3 → 5 → 7, Shift+F7 back to 5:9; the first F7, pressed as the server was starting, did nothing visible, so the ask now has a time limit (`LspSession.QuickAnswer`, 2 s) after which the word's matches are used: `LspTests.A_silent_server_gives_no_highlights_once_the_time_is_up_and_a_late_one_is_not_waited_for`, and the request itself `LspTests.Highlights_and_folding_ranges_are_asked_of_the_server_by_place_and_read`
- [x] R12 Method Up and Method Down: the caret to the start of the declaration above or below, from the file's document symbols; nothing happens where there are none. (A1) — evidence: `NavigationTests.Method_down_and_up_go_between_a_markdown_files_headings`, `NavigationTests.Method_down_does_nothing_in_a_file_with_no_symbols`, `SymbolTests`
- [x] R13 Find in Selection: a toggle on the find bar (with `OptionToggles`, Alt+L) that keeps the find and replace to the selection it was opened with. (A1) — evidence: `LookTests.In_selection_keeps_the_find_and_replace_all_to_the_selection_the_bar_was_opened_with` (Alt+L, the count, Replace All inside the selection, one undo; pictures `find-in-selection-dark`, `find-in-selection-light`)
- [x] R14 Find Word at Caret (Ctrl+F3) and back (Ctrl+Shift+F3): the word under the caret becomes the find's text and the next or previous whole-word match is chosen, the find bar unopened. (A1) — evidence: `EditorCommandTests.Find_word_at_caret_chooses_the_next_whole_word_and_back_with_the_bar_shut`

Every item:
- [x] R15 Each is one `AppAction`, in the palette, its key named in `Shortcuts`, in the menu where its kind is (Edit, Selection, Go, tab menu); each has a test, and a picture of the new popup, find bar toggle and menus is looked at beside the reference. (A1) — evidence: `MenuRulesTests.Every_command_is_in_a_menu_or_named_palette_only` (each command is in the main menu, the editor's or the tab's menu, or named `PaletteOnly`: JSON Format, Compare Files, Vim Keys, Switch Tab Backwards), `MenuRulesTests.No_two_commands_share_keys_or_a_name`, `EditorKeyTests.TheEditorHoldsNoKeyOfTheWindow` (the new keys, chords too), `ContextMenuTests.The_menus_new_commands_are_shown_where_their_kind_is` (pictures `menu-edit-*`, `menu-navigate-*`, `menu-code-*`, `menu-git-*`, `menu-tab-left`, light and dark), and each command's own test above; looked at beside `reference/passenger-look.png`: the menus, submenus and the find bar's toggle keep the look; not shown by a test: Fold to Definitions' bodies (needs a server) and Paste as Plain Text's own key

## Questions

- Q1 Keys: VS Code's where it has one (Ctrl+Enter, Ctrl+Shift+Enter, Ctrl+K Ctrl+Q, F7, Shift+F7, Alt+L, Ctrl+F3,
  Ctrl+Shift+F3; folds to a level Ctrl+K Ctrl+1 to 5), none for the rest (palette and menus only). Method Up and Down get
  no key: Alt+Up and Down already move lines. — recommendation: as said — answer: VS Code's keys (A2)
- Q2 Fold to definitions and doc comments (Passenger has them; the short list says "fold levels"). — recommendation:
  leave them out of this feature — answer: include them (A2, R16)
- Q3 Go to Line: a popup in place of the dialog (R9). — recommendation: the popup, the dialog removed — answer: the popup, the dialog removed (A3)
- Q4 Next and Previous Usage with no language server: the word's matches (R11), or nothing. — recommendation: the word's
  matches — answer: the word's matches (A2)
- Q5 (architect) Ctrl+K is Open Folder here, and the window has no two-key chords, so Ctrl+K Ctrl+Q (R10) and Ctrl+K
  Ctrl+1 to 5 (Q1) cannot be pressed as things stand. (a) The window learns chords and Open Folder moves to VS Code's
  Ctrl+K Ctrl+O; (b) Ctrl+K stays Open Folder, Last Edit Location takes Ctrl+Shift+Backspace (Passenger's and Rider's) and
  the fold levels have no key. — recommendation: (a), as VS Code's keys (A2) mean; it changes a key the owner uses — answer: (a), two-key keys, Open Folder on Ctrl+K Ctrl+O (A6)
- Q6 (architect) Close All Tabs already leaves pinned tabs open (`TabsController.CloseAll`), so Close Unpinned (R6) would do
  just what it does. (a) Close All closes pinned tabs too, as Passenger's does, and Close Unpinned does what Close All does
  now; (b) leave Close All as it is and add Close Unpinned anyway. — recommendation: (a) — answer: Close All stays as it is,
  Close Unpinned dropped (A5)
- Q7 (architect) The Git view already has a Commit and Push button beside Commit (`ChangesPage`, as Passenger's Commit
  window has). R7's "a choice on the Commit button": (a) keep the two buttons and add the command; (b) make Commit one split
  button with a menu holding Commit and Push. — recommendation: (a), Passenger's way and already built — answer: (b), one split button (A5)
- Q8 (architect) The Explorer chooses one row at a time. R8 needs two: (a) the tree takes Ctrl+click and Shift+click (only
  Compare Files reads more than one row; Cut, Copy, Rename and Delete still act on the row in front); with one file chosen,
  the second is picked from the Go to File list. — recommendation: (a) — answer: (a) (A5)

## Design

Written 2026-12-11 by the architect. Sources: Passenger's `AppActions.cs`, `MainWindow.Structure.cs`, `MainWindow.Tabs.cs`,
`MainWindow.Vcs.cs`, `MainWindow.Compare.cs`, `Navigation/GoToLinePopup`, `Navigation/NavigationHistory`,
`Editors/FindBar.axaml.cs`, `ToolWindows/CommitView.cs`; Nibbles at `8d1d2f5`.

**Said first:**

- **Two-key keys (Q5, A6).** Ctrl+K was Open Folder and `AppAction` took one press only. The window now learns two-key
  keys, and Open Folder moves to VS Code's Ctrl+K Ctrl+O, so R10's Ctrl+K Ctrl+Q and Q1's Ctrl+K Ctrl+1 to 5 can be pressed.
- **Close All stays as it is (Q6, A5).** It already leaves pinned tabs open. Close Unpinned is dropped (R6b); R6 is Close
  to the Left only.
- **One split Commit button (Q7, A5).** `ChangesPage`'s two buttons, Commit and Commit and Push, become one split button:
  its main part commits, and its drop-down holds Commit and Commit and Push. Nibbles has no split button, so one is made in
  `Buttons` first. The Commit and Push command is added too (palette, Git menu).
- **Several rows in the Explorer (Q8, A5).** The tree takes Ctrl+click and Shift+click; only Compare Files reads more than
  one row.
- **R16, from the server's kinds.** The protocol's folding ranges have three kinds only: comment, imports, region. No kind
  marks a member's body. So Fold to Definitions always takes the bodies from the document symbols. Only Fold Doc Comments
  can use a kind the server gives (comment). Python's docstrings are strings, not comments, so they are not folded.
- **R5 is not the editor's own Delete to Line End.** Passenger's `TextEditing.DeleteToLineEnd` takes the line break at a
  line's end. R5 says "never past the line", so Nibbles makes its own (below). `external/passenger` is not edited.
- **R14 "the find bar unopened"** is not Passenger's way: Passenger's `FindAtCaret` shows the bar. The requirement is followed.
- **Most of item 1 is in the editor already.** `EditorActions` has `PasteAsPlainText`, `StartNewLine`,
  `StartNewLineBefore`, `FoldRecursively`, `UnfoldRecursively`, `FoldToDefinitions` and `FoldDocComments`, and
  `FoldActions.ToLevel` is public. VS Code's keymap already binds Ctrl+Enter, Ctrl+Shift+Enter and Ctrl+Alt+Shift+V.
  Its Ctrl+F3 is Select Next Occurrence, which R14 takes away from it.

### How it works

**Shared parts, made first**

- Core
  - `Text/LinePlace` also reads `:12` (a column on the current line). It returns `(int? Line, int Column)`.
  - `Text/PlaceHistory` keeps a list of the places edited beside Back and Forward: `Edited(Place)` and
    `LastEdit(Place? here, exists)`. Places close together are one, as `Near` decides now. A new edit starts again from
    the latest. A step that goes back passes over files that are gone and places where the caret already is. Places are
    line numbers, as Back already keeps (decision of 2026-12-08).
  - `Text/Folds`: `Fold` gains a `FoldPart Kind` (`Code`, `Body`, `DocComment`, `Comment`, `Header`). A new
    `Folds.Classify(folds, lines, declarations, commentRanges, language)` does this:
    - A fold whose first line is a member declaration (a method, function, constructor or property) is a `Body`.
    - A run of comment lines, or a block comment, is a `DocComment` when it opens with the language's doc marker or ends
      on the line right above a declaration. It comes from the server's comment ranges, else from the file's comment
      lines. Such a run is added as a fold when the indentation gave none.
  - `Text/LineEdits` (new): the stretch from the caret to its line's end or start, never past the line, for each caret.
    A selection gives its own stretch.
  - `Lsp/Declarations` (new): the start of the declaration above or below a line, from document symbols. It counts types
    and members, and Markdown headings. It leaves out variables, keys and fields of a JSON file.
  - `Lsp/LspTypes`: `LspSymbol` gains `Range` (the whole declaration), and `MarkdownHeadings` fills it. Two readers are
    added: `LspHighlight(Range, Write)` and `LspFoldingRange(StartLine, EndLine, Kind)`.
  - `Lsp/LspSession`: the client says it can take `documentHighlight` and `foldingRange`. It gains `HighlightsAsync` and
    `FoldingRangesAsync`.
  - `Files/Languages`: a `DocComment` marker for each language that has one. C# `///` and `/**`; JS and TS `/**`;
    PowerShell `<#` and `##`.
  - `SourceControl/VersionDiff` moves from `App/History`, as two features now use it: two texts to `DiffLine`s. (Not done:
  it stayed `internal` in `App/History`, as Core may not take Passenger, which `LayeringTests` holds; `VersionDiffTests` is in
  `tests/Nibbles.Tests`.)
  - `Theming`: `BrushKeys.EditorUsageRead` and `EditorUsageWrite`, made in `ThemeBuilder`.
- Ui
  - `Controls/AskPopup` (new) is a `PopupBox` holding one field (`SearchBox.InPopup`) and a hint line under it (`caption`,
    `muted`). It raises `Typed(string)` on each change, `Chosen` on Enter and `GaveUp` on Escape. Its width is
    `PopupFrame.Narrow`. Go to Line is its first use.
  - `Controls/KeyWords.Chord("Ctrl+K Ctrl+Q")` reads one or two gestures (Q5).
  - `Buttons.Split(words, run, params (string Words, Action Run)[] choices)` (new), with `Buttons.PrimarySplit` for the
    accent's. It is Avalonia's `SplitButton`: the main part runs `run`, and the arrow part (`IconKeys.ChevronDown`) drops a
    `MenuFlyout` of `ListMenus.Item`s, one for each choice. `IsEnabled` greys both parts. Its look is a new class
    `StyleClasses.Split` in `Styles.axaml`, with the same height, padding, corners and accent as `Buttons.Of` and
    `Primary`, so Fluent's own sizes do not leak in; the line between the two parts is a `Hairlines` token in a theme
    brush. `ButtonsWithWordsAreMadeOnlyByTheDesignSystem` (`DesignRulesTests`) is widened to fail a `SplitButton` or
    `DropDownButton` made outside `Buttons`.
  - `IconKeys.Selection` and its path in `Icons.axaml`, taken from Passenger's In Selection icon (MIT).
- Editor
  - `EditorTab.Structure`: `RunFold(action)` lays the folds out again and then runs the editor's action, as `FoldAll`
    does now. `FoldToLevel(n)` sets regions from `FoldActions.ToLevel(regions, n - 1)`: level `n` and deeper fold, those
    above open. `FoldKindsAsync()` gets the symbols and folding ranges, runs `Folds.Classify`, and gives each region its
    Passenger `FoldKind` before the fold action runs. Kinds are asked for when a command runs, not at each edit.
  - New partial `EditorTab.Commands.cs`:
    - `DeleteAlongLine(toEnd)` applies `LineEdits` as one undo step.
    - `ShowUsages(IReadOnlyList<UsageHighlight>)` and `StepUsage(next)` move to the next highlighted use's start.
    - `WordMatches()` gives the whole word's matches under the caret, as uses `ByText`.
    - `FindAtCaret(forward)`.
  - `FindBar`: `FindOptions` gains `InSelection` (Alt+L). When the bar opens it keeps the selection as it stood, as an
    anchored range (`TextDocument.MarkAt`). The toggle keeps the search, the count and Replace All inside it
    (`SearchResult.Within`). Closing the bar lets the range go. `FindAtCaret(forward)` puts the word at the caret in the
    field, turns Words on, and chooses the next or previous match. The bar stays hidden and nothing else is lit.
  - `CodeEditors.Keys` takes Ctrl+F3 from Select Next Occurrence. `EditorKeyTests` fails until it does.
  - `LspDocument` gains `HighlightsAsync(offset)` and `FoldingRangesAsync()`.
  - `PassengerTheme` maps `Editor_UsageRead` and `Editor_UsageWrite` to the new brushes.
- App (Q5): `AppAction` takes a chord. `MainWindow.OnShortcut` keeps the first press. While it waits, it hears the next
  press on the tunnel, before the editor does. The status bar says it is waiting, and Escape or any other key ends the wait.

**Item 1 (R1–R5, R16)**

- Each is an `AppAction` that calls the editor through the parts above:
  - R1: Fold to Level 1 to 5 call `FoldToLevel`.
  - R2: Fold Recursively and Unfold Recursively call `RunFold`.
  - R16: Fold to Definitions and Fold Doc Comments run `FoldKindsAsync`, then `RunFold`.
  - R3: Paste as Plain Text uses the `Editing` helper with `PasteAsPlainText`, keyed `Shortcuts.PasteAsPlainText`
    (Ctrl+Alt+Shift+V, which the editor already hears).
  - R4: New Line Below and Above use `Editing` with `StartNewLine` and `StartNewLineBefore`.
  - R5: Delete to Line End and Start call `DeleteAlongLine`. They are greyed on text that is only read.
- The fold commands go in Code, in a Folding submenu with Fold All and Unfold All. Paste as Plain Text goes in Edit, after
  Paste. The new-line and delete commands go in Edit > Lines. The editor's right-click menu gets the Folding submenu.

**Item 2 (R6–R9)**

- R6, tabs. `TabsController.CloseOthers` gains `onlyBefore`. Pinned tabs and terminals stay, and an unsaved tab asks
  through `Close`, as now. Close to the Left goes in the tab menu (`MainWindow.ContextMenus`), beside Close to the Right,
  and in the palette. `CloseAll` is not touched.
- R7, Git.
  - `ChangesPage` puts one `Buttons.PrimarySplit("Commit", …)` in place of its `commit` and `commitPush` buttons. Its
    drop-down holds Commit and Commit and Push, both calling the `Commit(push)` there is. `Enable` greys it as it greys
    the two now, and Ctrl+Enter in the message still commits.
  - The new `CommitAndPush` command calls `SourceControlController.CommitAndPush()`, then `GitPanel`, then
    `ChangesPage.Commit(push: true)`. Where the Git view cannot commit yet (no message, nothing ticked), the command shows
    the view and puts the keys in the message, as Passenger's does.
  - The push, and what a failed push says, stay what `ChangesPage` does now. The command goes in the Git menu.
- R8, Compare Files.
  - The Explorer tree takes several rows (`SelectionMode` Multiple, in `ExplorerView.axaml`), and `ExplorerController`
    gains `ChosenFiles`.
  - The tree's menu offers "Compare Files" with two files chosen, else "Compare With…". Compare With… picks the second
    file from the Go to File list: `MainWindow.Commands` gains `PickFile(title, then)`, which `GoToFile` uses too.
  - The palette's command compares the Explorer's two files, else the file in front and one picked.
  - `SourceControlController.CompareFiles(left, right)` opens a new kind of `DiffTab`, read-only: `DiffTab(left, right,
    look)`, titled "a ↔ b". Its `VersionDiff.Of(leftText, rightText)` takes an open tab's text over the file's. Its banner
    has Side by side and Open file. The Explorer reaches it through `IExplorerHost.CompareFiles`.
- R9, Go to Line. `NavigationController.GoToLine()` shows an `AskPopup` on the popup layer, under the title bar as Go to
  File is (`INavigationHost.ShowPopup`).
  - The hint reads, for example, "Line 12 of 340. Type a line, line:column or :column". The words are in
    `Navigation/NavigationWords.cs`.
  - Each change parses with `LinePlace.Of`, and the caret goes there with `EditorTab.Go`, which already clamps a line or
    column past the end.
  - Escape puts back the caret, the selection and the scroll. Enter puts the starting place in Back's history (`Left`).
  - The Ctrl+G command and the status bar's caret item both call it. `MainWindow.GoToLine` and its
    `Dialogs.AskAsync` go.

**Item 3 (R10–R14)**

- R10. `ITabsHost.Configure` hands each editor to `navigation.Watch(tab)`. Each document change then calls `Edited` at the
  caret. The Last Edit Location command jumps through `LastEdit`, as a jump that Back returns from, and its own move is
  not counted as an edit. It goes in Navigate.
- R11, R12. A new partial `LanguageServersController.Moves.cs` (it already reads symbols and usages).
  - Next and Previous Usage take the server's highlights at the caret (`tab.HighlightsAsync`). With no server, or none
    answering, they take `WordMatches()`. They show them with `ShowUsages` and step with `StepUsage`.
  - The highlights go at an edit (the editor clears them) or with Escape. With nothing to step to, the status bar says so,
    as Passenger refuses.
  - Method Up and Down take `tab.SymbolsAsync()`, then `Declarations.Next`, then `tab.Go`. They do nothing where there
    are no symbols. Both go in Navigate.
- R13. The Find in Selection command (Alt+L) opens the bar if it is shut and turns In Selection over (Passenger's
  `ToggleInSelection`). Inside the bar, Alt+L is heard by `OptionToggles.Hear`. Edit menu.
- R14. Find Word at Caret (Ctrl+F3) and Find Previous Word at Caret (Ctrl+Shift+F3) call `tab.FindAtCaret`. Edit menu.

**Every item (R15).** Each command is one `AppAction` in `Actions.All`, so it is in the palette. Its key is in `Shortcuts`.
Its menu is one of Edit, Code, Navigate (Nibbles' name for Go), Git, the tab menu or the Explorer menu.

### Differences from Passenger (for `docs/passenger-decisions.md`)

- Edit places are line numbers, not anchors, as Back already keeps.
- Find Word at Caret leaves the bar shut (R14).
- Delete to Line End and Start never take a line break (R5).
- Compare With… picks the second file from the Go to File list, not the system's file picker. It is read-only on both
  sides, where Passenger lets the right side be edited when that file is open.
- No Close Unpinned, and Close All leaves pinned tabs open (Passenger has both commands, and its Close All closes pinned
  tabs).
- Commit and Commit and Push are one split button; Passenger has two buttons.
- The fold kinds are asked for when a fold command runs. Passenger's parser marks them as it reads the file.
- Open Folder is Ctrl+K Ctrl+O, VS Code's, and the window hears two-key keys.

### R item → proof

| R | Unit test (`tests/Nibbles.UnitTests`) | Window test (`tests/Nibbles.Tests/Window`), picture |
|---|---|---|
| R1 | `JsonAndFoldTests`: the depths `ToLevel(n-1)` leaves folded | `EditorCommandTests.Fold_to_level_two_closes_the_second_depth_and_opens_the_first` |
| R16 | `JsonAndFoldTests`: `Classify` makes bodies from symbols, doc comments from the marker and from "above a declaration", the server's comment ranges over comment lines | `EditorCommandTests`: Fold Doc Comments folds a `##` block over a PowerShell function, with no server |
| R2 | | `EditorCommandTests`: recursive fold and unfold of the block at the caret and those inside it |
| R3 | | `PasteTests`: plain paste keeps the clipboard's indentation where Paste re-indents |
| R4 | | `EditorCommandTests`: Ctrl+Enter and Ctrl+Shift+Enter from the middle of a line make an indented empty line with the caret on it |
| R5 | `LineEditsTests`: carets at the middle, the end and the start of a line, and a selection | `EditorCommandTests`: one Undo puts it back, and at the end of a line nothing is taken |
| R6 | | `ContextMenuTests`: Close to the Left closes the tabs before the one asked on and keeps pinned tabs and terminals; an unsaved untitled tab asks |
| R7 | | `SplitButtonTests` (new, the shared part): the main part runs its action; the arrow opens a menu of the choices and one runs; greyed, neither part runs. `DesignRulesTests` fails a `SplitButton` made outside `Buttons`. `SourceControlTests`: the Git view has one Commit split button and no Commit and Push button; its drop-down's Commit and Push and the palette's command commit and push to a bare remote; with no message, the command shows the view with the keys in the message; a failed push says so. `Rig.Shot("commit-split-button")` with the drop-down open, light and dark |
| R8 | `VersionDiffTests` (moved logic) | `ExplorerMenuTests`: Ctrl+click two files, then Compare Files opens one diff tab; with one file chosen, Compare With… opens the file list. `DiffTests`: both sides shown, read-only. `Rig.Shot("compare-files")` |
| R9 | `NavigationPlaceTests`: `12`, `12:5`, `:5`, `0`, `abc` | `GoToLineTests`: the caret follows typing; Escape puts it back; `99999` goes to the last line; Enter, then Alt+Left, comes back; the status bar item opens it. `Rig.Shot("go-to-line")` |
| R10 | `NavigationPlaceTests`: edits in two files, stepping back twice, a new edit starting again, a gone file passed over | `NavigationTests`: edit a.txt, then b.txt, open c.txt; Last Edit Location goes to b, then a |
| R11 | `LspTests`: `ReadHighlights` (read and write) | `NavigationTests`: with no server, F7 and Shift+F7 step through a word's whole-word matches, all lit (`UsageHighlights` count). The server's path is checked by hand (no server runs headless) |
| R12 | `SymbolTests`: `Declarations.Next` up and down, none past the last | `NavigationTests`: Method Down and Up over a Markdown file's headings; nothing happens in a plain text file |
| R13 | | `LookTests`: with a three-line selection, Alt+L makes the count and Replace All keep inside it. `Rig.Shot("find-in-selection")`, light and dark |
| R14 | | `EditorCommandTests`: Ctrl+F3 on `foo` in `foo food foo` chooses the third word, Ctrl+Shift+F3 comes back, and the bar stays hidden |
| R15 | | `EditorKeyTests` gets the new editor keys in `TheEditors` and fails Ctrl+F3 while the editor holds it. New rule `MenuRulesTests.Every_command_is_in_a_menu_or_named_palette_only` reads `Actions.All` against the built menus. `KeyWordsTests` reads a chord. `ContextMenuTests` and `Rig.Shot` of the Code > Folding, Navigate and tab menus |

The rule test for a fault of this kind is `MenuRulesTests`: a command left out of every menu is the fault R15 guards
against, and it could come again with any command. Popups are held already by `DesignRulesTests.PopupsTakeTheSharedFrame`,
which takes in `AskPopup`.

### Worker groups (no file in two groups)

Order: G1, G2 and G3 at once; then G4 and G5 at once; G6 last, as it wires what the others made.

- **G1 Core** owns:
  - `src/Nibbles.Core/Text/LinePlace.cs`, `PlaceHistory.cs`, `Folds.cs`, `LineEdits.cs` (new)
  - `src/Nibbles.Core/Lsp/Declarations.cs` (new), `LspTypes.cs`, `LspSession.cs`, `MarkdownHeadings.cs`
  - `src/Nibbles.Core/Files/Languages.cs`
  - `src/Nibbles.Core/SourceControl/VersionDiff.cs` (moved from `src/Nibbles.App/History/VersionDiff.cs`, which it deletes)
  - `src/Nibbles.App/History/HistoryController.cs` (its call only)
  - `src/Nibbles.Core/Theming/BrushKeys.cs`, `ThemeBuilder.cs`
  - Tests: `tests/Nibbles.UnitTests/JsonAndFoldTests.cs`, `LspTests.cs`, `SymbolTests.cs`, `GitCloneTests.cs` (the
    `LinePlace` rows move out), and the new `NavigationPlaceTests.cs`, `LineEditsTests.cs`, `VersionDiffTests.cs`
- **G2 Ui** owns:
  - `src/Nibbles.Ui/Controls/AskPopup.cs` (new), `KeyWords.cs`, `Buttons.cs`
  - `src/Nibbles.Ui/Keys/IconKeys.cs`, `StyleClasses.cs`, `src/Nibbles.Ui/Icons.axaml`, `src/Nibbles.Ui/Styles.axaml`
  - Tests: `tests/Nibbles.Tests/KeyWordsTests.cs`, `DesignRulesTests.cs`, `tests/Nibbles.Tests/Window/SplitButtonTests.cs`
    (new)
- **G3 Editor** owns:
  - `src/Nibbles.Editor/EditorTab.Structure.cs`, `EditorTab.Commands.cs` (new), `EditorTab.Language.cs`
  - `src/Nibbles.Editor/FindBar.cs`, `CodeEditors.cs`
  - `src/Nibbles.Editor/LanguageServers/LspDocument.cs`, `src/Nibbles.Editor/Colouring/PassengerTheme.cs`
- **G4 Moving around** owns:
  - `src/Nibbles.App/Navigation/NavigationController.cs`, `INavigationHost.cs`, `NavigationWords.cs` (new)
  - `src/Nibbles.App/Shell/MainWindow.Navigation.cs`, `MainWindow.Tabs.cs`
  - `src/Nibbles.App/LanguageServers/LanguageServersController.Moves.cs` (new)
  - Tests: `tests/Nibbles.Tests/Window/NavigationTests.cs`, `GoToLineTests.cs` (new)
- **G5 Tabs, Git, Compare** owns:
  - `src/Nibbles.App/Shell/TabsController.cs`, `MainWindow.Commands.cs`, `MainWindow.Explorer.cs`,
    `MainWindow.SourceControl.cs`
  - `src/Nibbles.App/SourceControl/SourceControlController.cs`, `ISourceControlHost.cs`, `GitPanel.cs`, `ChangesPage.cs`,
    `DiffTab.cs`
  - `src/Nibbles.App/Explorer/ExplorerController.cs`, `ExplorerView.axaml`, `ExplorerView.axaml.cs`, `IExplorerHost.cs`
  - Tests: `tests/Nibbles.Tests/Window/SourceControlTests.cs`, `ExplorerMenuTests.cs`, `DiffTests.cs`
- **G6 Commands and menus** owns:
  - `src/Nibbles.App/Shell/MainWindow.Actions.cs`, `AppAction.cs`, `MainWindow.axaml.cs` (the chord), `MainWindow.Menu.cs`
    (the dialog goes), `MainWindow.ContextMenus.cs`
  - `src/Nibbles.App/Ui/Shortcuts.cs`, `src/Nibbles.App/FindInFiles/FindInFilesPopup.cs` (`Options` with In Selection)
  - `README.md` (the keys table)
  - Tests: `tests/Nibbles.Tests/Window/EditorKeyTests.cs`, `EditorCommandTests.cs`, `PasteTests.cs`,
    `ContextMenuTests.cs`, `LookTests.cs`, and the new `tests/Nibbles.Tests/MenuRulesTests.cs`
  - Writes the differences into `docs/passenger-decisions.md`.

### Open points

1. R16 can take only doc comments from the server's kinds, and Python's docstrings are left out (said above). If the owner
   wanted more, the requirement needs a word changed.
2. R11's server path (document highlights) has no headless test, as no server runs there. It is checked by hand with
   Passenger's `run` and `app_key` tools on a scratch `NIBBLES_HOME`, and the audit says so.
3. Last Edit Location counts every change to a document, a reload from disk or a format included. It is not limited to
   typing.

## Plan

The Design's six groups, each owning the files it lists there; no file is in two groups. G3 stands on G1's Core types, so
it does not run beside G1. Two workers at once each work in their own worktree (two builds in one tree lock each other's
output), and their branches are merged into `feature/editor-commands` before the next step.

1. G1 Core and G2 Ui at once (worktrees), merged.
2. G3 Editor.
3. G4 Moving around and G5 Tabs, Git, Compare at once (worktrees), merged.
4. G6 Commands and menus, which wires every command, key and menu.
5. The whole suite (`dotnet test Nibbles.slnx -c Release`), then the reviewer.

Each worker: builds with warnings as errors, runs the tests it owns, ticks only the R items it proves with evidence, and
commits on its branch at the end of its group.

## Review

Reviewed 2026-12-11 at `39dcd41` (range `a427a3c..HEAD`), against the Asks and the answers under Questions.

**Verdict: fail.** One fault breaks an ask where the owner works (F1: Compare Files in a Git repository); R8 and R16 are
unticked (below), R11 stays open.

**Gates.** `dotnet build Nibbles.slnx -c Release`: 0 warnings, 0 errors. `dotnet test Nibbles.slnx -c Release`:
`Nibbles.UnitTests` 330 passed of 330, `Nibbles.Tests` 459 passed of 459. The rule tests alone (`DesignRulesTests`,
`KeyRulesTests`, `LayeringTests`, `MenuRulesTests`, `ProcessRulesTests`, `EditorKeyTests`, `KeyWordsTests`): 63 passed of 63.

**Asks to R items.** Each ask is covered: A1's fifteen commands by R1–R14 (Close Unpinned dropped by A5), A2 by R16, R11
and the keys of R15, A3 by R9, A5 by R7, R8 and R6b, A6 by the chord (R1, R10). Open Folder moving to Ctrl+K Ctrl+O (A6)
has no R item and no test that presses it (F8).

**Each R item.**
- R1 holds: Ctrl+K Ctrl+1, 2, 5 pressed as two keys, folds checked, picture `fold-level-two` right. `JsonAndFoldTests` holds no
  `ToLevel` test, though it is named as evidence (F9).
- R16 unticked: Fold Doc Comments is proved (window test, `Classify` units). Fold to Definitions' bodies are not: the item
  itself defers them to a hand check not made, as R11 does, and with no server (C# has none in `Languages`) Fold to
  Definitions folds only the doc comments (F4).
- R2 holds, weakly: the caret is on the outermost block, so the test cannot tell Fold Recursively from Fold All (F7).
- R3, R4, R5 hold (the tests assert the exact text, the caret, one undo, and no line break taken).
- R6 holds (pinned kept, untitled asks, greyed with nothing to the left; picture `menu-tab-left`). A terminal tab is not shown.
- R7 holds: drop-down Commit and Push reaches a bare remote, the main part commits without pushing, a failed push is said,
  the palette's command commits and pushes; pictures `commit-split-button-*` keep the button's height and accent.
- R8 unticked: every Compare Files test runs in a folder with no Git repository. In one, the tab is overwritten (F1). The
  palette's one-file path is not shown (F3).
- R9 holds by the keys, the status item and the menu. From the palette it likely shows nothing (F2). Picture `go-to-line`:
  the popup sits under the title bar on the shared frame, its hint in `caption muted`, as Go to File's.
- R10 holds (across files, one edit at a time, the chord, the wait said). Counting a format or any change once dirty is
  known (Open point 3).
- R11 open, as the ledger says. Code read of the server path: `LspSession` now announces `documentHighlight`;
  `LspDocument.HighlightsAsync` asks only when the server is ready and says `documentHighlightProvider`, flushing the pending
  edits first; `EditorTab.HighlightsAsync` turns the ranges into offsets after the answer (against the text as it is then);
  `LanguageServersController.StepUsage` takes them, and falls back to the word's matches when the server says nothing or
  faults (`IsServerFault`). Two things to watch by hand: no time limit (`CancellationToken.None`), so a server that does not
  answer leaves F7 doing nothing with nothing said; and a server answering one use says "No other use", never the word's
  matches. A session-level test against the fake piped server `LspTests` already has was possible and not written (F10).
- R12, R13, R14 hold (Markdown headings up and down, nothing in plain text; Alt+L keeps the count and Replace All inside, one
  undo, pictures `find-in-selection-*`; Ctrl+F3 skips `food`, the bar stays shut).
- R15 holds: `MenuRulesTests` reads `Actions.All` against the three built menus, no key or name shared; pictures `menu-*`
  looked at beside `reference/passenger-look.png`: rows, keys, separators and greying keep the menus' look. (A submenu row,
  Folding or Lines, shows no chevron; that was so before.)

**Findings**, most serious first.

1. **High. Compare Files is wiped in a Git repository.** `SourceControlController.cs:376` re-reads every `DiffTab` with
   `Version is null` at each status read. A compared tab has no Version, Commit or Stash, so it falls to the working-tree
   branch: its `Change` is `new GitChange(right, 'M')` with a full path (`DiffTab.cs:94`), never in `Status.Unstaged`'s
   relative paths, and the tab is shown as "No changes left here." at the next save or file change. The tests miss it, as
   none runs in a repository. Wants a test in `Repository()` and `Compared` left out of that loop (or of `IsCurrent`'s
   callers).
2. **Medium, by code read. Go to Line from the palette likely shows nothing.** The palette's `Pick` closes the layer and then
   runs the command (`Palette.cs:156`). `NavigationController.GoToLine` shows its popup at once and only posts the focus
   (`NavigationController.cs:130-132`), and `PopupLayer`'s queued `LostFocus` check (`PopupLayer.cs:40`) runs first and
   closes it. This is the path the ledger gives for Go to File. That one is not new: `Palette.cs` and `PopupLayer.cs` are
   untouched in `git diff a427a3c HEAD`, and Go to File was a palette command before. But before this branch Go to Line was
   a dialog and opened from the palette. No test runs Go to Line from the palette. To check by hand, and to test.
3. **Medium. A known fault has no test.** The palette's Compare Files with one file chosen (and Go to File from the palette)
   shows nothing. It is written up in R8, but no test fails on it (engineering rules: a found fault gets a test). The same
   test would hold F2.
4. **Medium. R16's Fold to Definitions has no evidence** (unticked). Its bodies come only from a server's document symbols.
   No test runs that path, and C# has no server here, so on a `.cs` file the command folds only doc comments. Either the
   owner hears that, or the item waits for the hand check with R11.
5. **Low. Near copy.** `EditorTab.Commands.cs:84-89` (`AddFindBar`) repeats the bar's making in `EditorTab.cs:172-176`
   (`Find`). Engineering rules: code is written once.
6. **Low. Words in place.** The chord's wait (`MainWindow.Actions.cs:45`) and the Explorer's compare words and notice
   (`ExplorerController.cs:233`, `236`, `266`) are written where they are used. The design made `NavigationWords` for this
   feature's words; these are left out of it.
7. **Low. R2's test cannot fail for the right reason** (`EditorCommandTests.cs:143`). With the caret on line 1 every fold is
   the block's own, so Fold All passes it too. A caret inside `if (x)`, leaving `if (z)` open, would prove "the fold holding
   the caret".
8. **Low. `Ctrl_K_Ctrl_O_is_Open_Folder_and_Ctrl_K_alone_waits_for_it` (`EditorCommandTests.cs:257`) never presses Ctrl+O.**
   It checks the constant and the wait. The owner's changed Open Folder key (A6) is not shown to open anything.
9. **Low. Evidence named that is not there.** R1 names `JsonAndFoldTests` for the levels (none tests `ToLevel`). The design's
   move of `VersionDiff` to Core (`G1`) was not made: it stays `internal` in `src/Nibbles.App/History/VersionDiff.cs`, and
   `VersionDiffTests` sits in `tests/Nibbles.Tests`, not `Nibbles.UnitTests`. The ledger does not say so.
10. **Low. R11's request is untested where it could be.** `LspSession.HighlightsAsync` and `FoldingRangesAsync`
    (`LspSession.cs:306-315`) could be asked of the piped fake server in `LspTests`. Only the readers are tested.
11. **Low. The new shared parts are not named where the next feature looks.** `Buttons.Split`/`PrimarySplit`, `AskPopup`
    and `KeyWords.Chord` are missing from CLAUDE.md's list of shared controls and from `docs/look.md`.
12. **Known, weighed.** Multi-row Explorer selection leaves Cut, Copy, Rename and Delete on `tree.SelectedItem`
    (`ExplorerController.cs:244`). The menu offers them enabled with two rows chosen (picture `compare-files`) and acts on
    one; Q8(a) allowed this. Last Edit Location also forgets edits made in an untitled tab: its place fails `File.Exists`
    and is dropped (`NavigationController.cs:61-66`, `PlaceHistory.LastEdit`).

**Fixes after the review** (2026-12-11, by the worker; finding by finding):
- F1 fixed: a compared tab is left out of the status read's re-read (`SourceControlController.ReadDiffsAndMarksAsync`).
  Test `ContextMenuTests.A_comparison_of_two_files_stays_when_the_repository_is_read_again` (a Git repository; fails without
  the fix). R8 ticked again.
- F2 fixed at the root: `PopupLayer` ignores a focus-loss check queued before a new popup was shown (a command picked from
  the palette closes the palette, then opens its own popup). Test `ContextMenuTests.A_popup_a_palette_command_opens_stays_open_and_takes_the_keys`
  (Go to Line, Go to File and Compare Files with one file chosen, each from the palette; the headless window does show it, and
  the test fails without the fix at Go to Line).
- F3 fixed by the same test.
- F4 not changed: R16 stays unticked, waiting for the hand check with a server.
- F5 fixed: one `EditorTab.Bar` makes the find bar for `Find` and `FindAtCaret`.
- F6 fixed: `ExplorerWords` (compare words, notice) and `ShellWords` (the chord's wait).
- F7 fixed: `EditorCommandTests.Fold_and_unfold_recursively_take_the_block_at_the_caret_and_those_inside_it` puts the caret in
  the first inner block and checks the outer and the second inner block stay open.
- F8 fixed: `EditorCommandTests.Ctrl_K_Ctrl_O_is_Open_Folder_and_Ctrl_K_alone_waits_for_it` presses the chord; a test seam
  (`MainWindow.FolderPicker`, internal) stands in for the system's folder dialog and counts the ask.
- F9 fixed: R1 no longer cites `JsonAndFoldTests`; the Design notes that `VersionDiff` stayed in `App/History`.
- F10 fixed: `LspTests.Highlights_and_folding_ranges_are_asked_of_the_server_by_place_and_read` and the silent-server test.
- F11 fixed: `Buttons.Split`, `AskPopup` and `KeyWords.Chord` are in CLAUDE.md's list and `docs/look.md`.
- F12, the untitled tab: could not be reproduced (an untitled tab's scratch file exists while it is open, so its place counts);
  `NavigationTests.Last_edit_location_counts_an_edit_made_in_an_untitled_tab_while_it_is_open` holds it. Cut, Copy, Rename and
  Delete on one of several rows stays as Q8(a) allowed.

**Checked and clean:** layering (Core takes no Avalonia; `Folds` and `Declarations` stay in Core); one `AppAction` per command;
keys only in `Shortcuts`; brushes made in `ThemeBuilder` and mapped in `PassengerTheme`; style class, icon and tokens in their
homes (`Styles.axaml`'s `White` foreground is the accent buttons' existing pattern); `Selection` icon covered by
`THIRD_PARTY_NOTICES.md`'s Passenger/Fluent entry; no private names, paths or e-mails in the diff (author is the GitHub
no-reply address).

**Not checked:** the running app (no `run`/`app_*` used); R11 and R16 with a live server; F2 by pressing it; Linux; a
terminal tab with Close to the Left.

### Second round

Re-reviewed 2026-12-11 at `d94d08d` (the fixes `7c55691` and the R16 hand check; `git diff bb845bf HEAD`).

**Verdict: pass with findings.** Each first-round finding is fixed or answered. R8 and R16 hold again. What is left is
small, or a fault that is older than this branch (S1).

**Gates.** `dotnet build Nibbles.slnx -c Release`: 0 warnings, 0 errors. `dotnet test Nibbles.slnx -c Release`:
`Nibbles.UnitTests` 332 of 332, `Nibbles.Tests` 462 of 462. The rule tests alone (the same seven): 63 of 63.

**The fixes, against the findings.**
- F1: holds. The compared tab is left out of the status re-read (`SourceControlController.cs:376`).
  `A_comparison_of_two_files_stays_when_the_repository_is_read_again` runs in a Git repository. I made a scratch worktree with
  the one-line fix put back, and the test failed there, so it fails without the fix.
- F2, F3: hold. `PopupLayer` stamps each `Show`, and a focus-loss check queued before it leaves the new popup alone. That
  check only stops closes that were queued before a `Show`; a popup that really loses the keys still closes.
  `A_popup_a_palette_command_opens_stays_open_and_takes_the_keys` covers Go to Line, Go to File and the one-file Compare
  Files from the palette. In the same scratch worktree, with the stamp's check taken out, it failed.
- F4: answered by the hand check. R16 is re-ticked: Fold to Definitions with PowerShell Editor Services, at `7c55691`, the
  build, file and outcome written on the item. That is enough evidence for a hand check.
- F5 (`EditorTab.Bar`), F6 (`ExplorerWords`, `ShellWords`), F9 (ledger), F11 (CLAUDE.md, `docs/look.md`): hold.
- F7: holds. With the caret in `if (x)`, only line 1 folds, which Fold All cannot pass.
- F8: holds. The chord is pressed, and the picker seam counts one ask.
- F10: holds. The requests are read off the wire (method, position, uri) and answered. The silent-server test proves the
  2 s limit gives way to the text, and that a caller's own cancel is still thrown.
- F12: the untitled tab's edit is now proved to count (`NavigationTests`). My first-round reading was wrong.

**R8, R16 again.** R8 holds: the repository test, and the palette's one-file path, now under test. R16 holds by the
window test for doc comments and the recorded hand check for bodies.

**The new code, against the standards.**
- `PopupLayer.showings`: sound, and in the shell's own layer. The handler is still a lambda, as before.
- `MainWindow.FolderPicker`: acceptable. It is an `internal` hook that is null in the app and is set only by a test, in the
  same way as the window's other `internal` test entries (`ShowGoToLine`, `Commands`, `BuildMenu`). The cleaner shape is an
  `IFolderPicker` behind the window's host, worth doing when a second system dialog needs one. Not a finding.
- `LspSession.QuickAnswer`: a named value, `public static readonly` in Core, beside the other waits. Its use is only for
  highlights, and fine. Fold to Definitions' `FoldKindsAsync` keeps its own 5 s literal (`EditorTab.Structure.cs:179`), the
  existing pattern.
- `ExplorerWords`, `ShellWords`: the words' homes, as `NavigationWords`. `ShellWords` is named for the folder `Shell/`, which
  is not a type, so the namespace rule holds.

**Findings, second round**, most serious first.
1. **S1. Medium, older than this branch. A palette Enter can run the wrong command, which is what the hand check saw run.**
   The palette filters on `TextChanged`, which Avalonia raises a moment after the text changes (the comment at
   `Palette.cs:55` says so). `PickChosen` (`Palette.cs:122`) picks `list.SelectedItem` without filtering first. So an
   Enter that comes right after the letters picks the row the old filter left on top. With nothing filtered yet, that is
   the first command in `Actions.All`, which is `RunScript`, and a `.ps1` file is in front.
   - That is the "Run: folds.ps1" terminal seen during the hand check: `app_key` sends keys faster than the filter follows.
     A quick typist can do the same.
   - `Palette.cs` is unchanged on this branch, so it is not this feature's fault. But it runs a script unasked.
   - It wants its own fix ledger: `PickChosen` filters when `typed.Text != filtered`, with a test that types a command and
     presses Enter with no `Pass` between, in a `.ps1`.
2. **S2. Low. The first Fold to Definitions while the server starts does nothing, and says nothing.** `LspDocument.SymbolsAsync`
   gives none until the server is ready (`LspDocument.cs:205`). `FoldKindsAsync` then finds no bodies, and only doc
   comments fold. F7 is no longer silent in the same case, as `HighlightsAsync` gives none, so the word's matches are used.
   A status-bar notice ("the language server is starting") where the server is not ready, as other server commands say
   through `NothingFor`, would tell the person why. The coordinator saw this by hand; it is weighed as low, since a second
   press works.
3. **S3. Low. The F1 test waits a guessed time.** `A_comparison_of_two_files_stays_when_the_repository_is_read_again` passes
   500 ms after `Refresh()` instead of waiting until the read is done (engineering rules: wait for what you check). It
   failed without the fix here. On a slow machine it could pass with the read not yet done. Better to wait until the
   status shows `c.txt`, then assert.

**Not checked, second round:** the running app (the hand checks are the coordinator's, read from the ledger); Linux.

## Audit

**Commits** on `feature/editor-commands`, from `main` at a427a3c: 8d1d2f5 (ledger), 2eae595 (design), 8c1f4c9 (plan),
e865d33 (Ui: split button, AskPopup, two-key chords), 1532bc4 (Core), cd3b25f (Editor), 87a17f7 (moves), be28ff1 (tabs,
Git, Compare), fa4f867 (commands, keys, menus), 92502f9 (faults after the build), 7c55691 (first review's findings),
d94d08d (R16 by hand), and the closing commit (the S3 wait, this audit, STATUS).

**Checked**
- The whole suite in Release at the close: Nibbles.UnitTests 332 of 332, Nibbles.Tests 462 of 462; the build has no
  warnings. The rule tests (design, keys, layering, menus, process, editor keys, key words) pass, with the new
  `MenuRulesTests` (every command in a menu or named palette-only; no two commands share keys or a name).
- Each R item ticked with its test or picture (the Requirement says which). The two fixes that matter were shown to fail
  without them (the reviewer, second round; S3's test again at the close).
- By hand in the built app (Debug, through Passenger's `run`, a scratch folder, the owner's settings backed up and put
  back each time): R11 with PowerShell Editor Services (F7 and Shift+F7 lit and stepped `$total` alone); R16's Fold to
  Definitions with the same server; Go to File and Go to Line picked from the palette open their popups.
- The pictures of the menus, the find bar's In Selection, the Go to Line popup, the split Commit button and Compare
  Files, beside the reference (workers and reviewer).
- Review: first round failed (Compare Files emptied in a repository, palette popups closing); fixed; second round passed.
  S3 (a test waiting a guessed time) is fixed at the close: the test waits until the repository's read has ended.

**Not checked, or left**
- S1, older than this branch: the palette can run the wrong command when Enter follows the letters at once (it picks
  before it filters); seen once by hand as a script run. A fix of its own.
- S2: the first Fold to Definitions while a language server is still starting folds nothing and says nothing (F7 falls
  back to the word's matches after 2 s).
- Fold to Definitions also closes a doc comment at the file's first line (seen by hand); Fold Doc Comments is apart.
- Close to the Left with a terminal tab (none opens headless); Plain paste by its key (Ctrl+Alt+Shift+V is AltGr to a
  headless window); Linux and macOS; other language servers than PowerShell's.
- With several Explorer rows chosen, Cut, Copy, Rename and Delete act on one row (the owner's answer to Q8).
- Last Edit Location counts every change to an unsaved file, a format too.
