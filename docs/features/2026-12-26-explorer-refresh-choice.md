# The Explorer loses its chosen row when files come and go

status: review
branch: fix/explorer-refresh-keeps-choice

## Asks

- A1 (2026-12-26) Not the owner's words: handed over by the session that ran the suite. "`ScriptArgumentsTests.They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete`
  fails every time, on Windows and on Linux [...] Find out which half does not happen [...] and why [...] Fix it at its cause
  without loosening the test."
- A2 (2026-12-27) The owner, on what the review found: "Fix everything found".

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 A row chosen in the Explorer keeps the choice and the keys while files come and go beside it, so F2 goes to it (A1) — evidence: ExplorerFollowTests.A_chosen_row_keeps_the_choice_and_the_keys_as_files_come_and_go_beside_it, in the open folder and in one inside it (both failed before)
- [x] R2 The test that failed passes, unedited (A1) — evidence: ScriptArgumentsTests.They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete (failed before)
- [x] R3 A chosen row that is gone from the tree, its folder deleted, is let go, and New File and New Folder then work in the open folder; other chosen rows stay chosen (A2) — evidence: ExplorerFollowTests.A_chosen_row_whose_folder_goes_away_is_let_go_and_a_new_item_goes_in_the_open_folder and .Of_several_chosen_rows_only_those_that_went_away_are_let_go (failed before)
- [x] R4 The review's smaller findings: rows that change places have a test, the comment is true, the flaky list has one row for the test (A2) — evidence: ExplorerFollowTests.Rows_that_change_places_are_moved_and_stay_the_same_rows; BookmarkTests.ChooseRow; tests/FLAKES.md

## Design

The file was not renamed: F2 reached the tree, but no row was chosen, so no name was asked. The test makes a folder and opens
files at once; the folder's watcher has the tree read again while the row is being chosen. `ExplorerNode.Refresh` emptied the
list and filled it again whenever anything in the folder had changed, though it kept the nodes, and an emptied list takes the choice
and the keys from the tree. The arguments, and how they follow a rename, were right.

So it was a fault of the app, not of the test: a build or a `git pull` that added a file beside the chosen one did the same to a person.
`Refresh` now takes out the rows that are gone and puts in the new ones, leaving the others alone.

The tree lets go of a chosen row that is itself taken out, but not of one inside a folder that is. So `ExplorerController.Refresh`
looks, after reading the folder, whether each chosen node is still held by the tree (`ExplorerNode.Holds`), and lets go of those that are not.

`BookmarkTests.ChooseRow` chooses again until it holds, which went around the same fault; it is left as it is.

## Review

2026-12-26, `reviewer`, on 8f5f8f2. **Verdict: fail**, for finding 1, which this change brings in. R1 and R2 hold.

1. **A chosen row whose folder goes away stays chosen, and New File / New Folder then act on the deleted folder** (major, a
   regression; `src/Nibbles.App/Explorer/ExplorerNode.cs:97`, read by `ExplorerController.TargetFolder`). `Children.RemoveAt` of
   a folder leaves `tree.SelectedItem` on a row inside it; the emptied list used to clear it. Open `dir/in.txt` (Always Select
   Opened File chooses its row) and delete `dir` outside the app, as a branch switch does. Then New Folder makes `dir` again with
   the new folder in it, and New File makes no file. Tried on both versions of `ExplorerNode`: on `main`'s nothing is chosen and
   both are made in the open folder. A chosen file, removed itself, does lose the choice. No test covers a chosen row that goes away.
2. **`tests/FLAKES.md` conflicts with `main`** (minor; `tests/FLAKES.md:9`). `main` has since gained its own row for the same
   `FirstTourTests` test; the two are to be made one.
3. **A comment is no longer true** (minor; `tests/Nibbles.Tests/Window/BookmarkTests.cs:762`): "A refresh of the tree clears and
   fills it again". Design leaves `ChooseRow` as it is, but not for its comment.
4. **The `Move` branch has no test** (note; `ExplorerNode.cs:109`). By reading, only names equal but for case, which Linux allows,
   can change order. Moving a row by hand kept the choice and lost the keys.

Held: order, added and removed rows, a file replaced by a folder of its name, and a choice inside an open folder as rows come
beside that folder. Nodes hold no watcher or subscription. A folder renamed only in case is a new row, closed, as before the change.
Cost of a refresh with its layout, one run each on a busy machine, before and now: one file added to 1,500, 4.2 s and 0.02 s; 1,499 added among
them, 7.7 s and 2.6 s; 1,500 removed of 3,000, 4.9 s and 0.8 s.

Evidence: with `main`'s `ExplorerNode`, both rows of R1's test fail (nothing chosen). R2's test, alone, failed 3 of 4 there
("Waited 20 s for a.sh to be b.sh"), so not every time; with the fix it passed 3 of 3 alone.

Tests (Release, Windows): build with 0 warnings. `Nibbles.UnitTests` 828 passed, 10 skipped, 0 failed. The Explorer's and
`ScriptArgumentsTests` 43 passed. The whole suite once: `Nibbles.Tests` 1003 passed, 49 skipped, 0 failed; `Nibbles.UnitTests` as above.

Not checked: Linux; the Debug build; the running app by hand; the branch merged with `main`; the 59 skipped tests.

## Audit

- Commits: c816742 (the fix and its test), and the one that adds this ledger.
- Checked 2026-12-26 on Windows (Release), the whole suite in four parts at once: `Nibbles.UnitTests` 828 passed, 10 skipped;
  `Nibbles.Tests` 999 passed, 49 skipped, 4 failed. The four passed alone, 3 of 3: two known in `tests/FLAKES.md`
  (`TerminalTypingTests.ReadyAsyncWaitsOn…`, `PathCrumbsTests.A_click_on_the_empty_end…`), `FirstTourTests.The_stashes_tab…`, written
  there now, and `LocalRunTests.Ctrl_C_in_a_local_bash_run…`, which `fix/script-arguments-test` mends.
- The two tests of R1 and R2 alone: 3 of 3 on Windows and 3 of 3 on Linux (WSL).
- Checked on Linux: `ScriptArgumentsTests`, the Explorer's, bookmarks' and recent files' tests, and the rule tests: 217 passed.
- Known: R2's test can still fail at its delete step, where the editor of the file just opened takes the keys late. That is the
  test's own, and is mended on `fix/script-arguments-test` (68e2871).
- After the review (2026-12-27), its four findings mended (R3, R4). `main` keeps the one row for `FirstTourTests.The_stashes_tab…`; the likely
  cause found here, by reading: it looks for the words "Version control" as soon as the window opens, without waiting for them.
- Checked 2026-12-27 on Windows (Release): the Explorer's follow tests, 16 passed, 3 of 3 runs; then the whole suite once, all passed:
  `Nibbles.UnitTests` 828 and 10 skipped, `Nibbles.Tests` 1010 and 49 skipped. In one of three runs of the related tests before it,
  `BookmarkTests.Kept_per_folder_and_back_on_carried_lines` failed; it is in `tests/FLAKES.md`, but this failure's message was not kept.
- Not checked: the running app by hand; Linux since the review; the suite with `main` merged in. The `reviewer` has not looked at R3 and R4.
