# Untitled files

status: done
branch: untitled-file, untitled-per-folder (merged into main)

## Asks

Written after the work, from the owner's messages, as the first ledger.

- A1 (2026-12-09) Open a temp, unsaved file by a double click on the tab bar or by Ctrl+N, as in VS Code and Zed.
- A2 (2026-12-09) Decided: the handler first, not kept across a restart (later replaced by A3).
- A3 (2026-12-09) Do not keep them in the OS temp folder: keep them per folder in the editor's own folder, so that closing
  the editor closes them and opening the folder opens them again, as in VS Code and Zed.
- A4 (2026-12-09) Saving opens a dialog of the folder being worked in, where a folder or a file name is typed and Enter
  saves.
- A5 (2026-12-09) Completion by hand (Tab) and a dropdown of the files and folders after a path separator in that dialog.

## Requirement

Approved by the owner: given as asks in the chat; checked by the owner by hand on 2026-12-09.

- [x] R1 Ctrl+N opens an empty "Untitled-N" tab, the lowest number not in use (A1) — evidence: UntitledTests.Ctrl_N_opens_a_numbered_empty_file_to_type_in
- [x] R2 A double click on the tab bar's empty room opens one; on a tab it does not (A1) — evidence: UntitledTests.A_double_click_on_the_bars_room_opens_one_and_one_on_a_tab_does_not
- [x] R3 Closing an untitled tab with text asks Save / Don't Save / Cancel; an empty one closes silently (A1) — evidence: UntitledTests.One_with_text_asks_and_Cancel_keeps_it_and_Dont_Save_lets_it_go, UntitledTests.An_empty_one_closes_without_a_question_and_its_number_is_used_again
- [x] R4 The text lives in the data folder, a folder per workspace, not the OS temp folder (A3) — evidence: UntitledTests.Closing_the_window_asks_nothing_and_the_text_is_there_when_the_folder_is_opened_again
- [x] R5 Closing the window asks nothing; reopening the folder brings the untitled files with text back (A3) — evidence: same test
- [x] R6 Save opens Nibbles' own Save As, starting at the folder; a name, a relative or a whole path is typed, Enter saves, the tab takes its place (A4) — evidence: UntitledTests.Save_asks_for_a_typed_place_that_starts_in_the_folder_and_Enter_keeps_the_file, SavePlaceTests, picture untitled-save-as
- [x] R7 A file already there is replaced only on a second Enter (A4) — evidence: UntitledTests.The_Save_As_box_lists_what_is_after_a_separator_and_Tab_completes_it
- [x] R8 Under the box, the files and folders after the last separator, narrowed as typed; Up/Down choose; Tab completes as far as the names agree; Enter or a click takes the chosen one (A5) — evidence: same test, PathChoicesTests, picture untitled-save-as-list

## Review

No reviewer agent yet (the process was made after). Full suite green at 53f6e3f; the owner checked it by hand.

## Audit

- Commits: 264d08d, 4813d27, 6e101cd, 53f6e3f.
- Not checked: a crash then restart (text since the last autosave is lost); two windows on one folder; Linux; a real
  mouse double click.
