# The Explorer loses its chosen row when files come and go

status: done
branch: fix/explorer-refresh-keeps-choice

## Asks

- A1 (2026-12-26) Not the owner's words: handed over by the session that ran the suite. "`ScriptArgumentsTests.They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete`
  fails every time, on Windows and on Linux [...] Find out which half does not happen [...] and why [...] Fix it at its cause
  without loosening the test."
- A2 (2026-12-27) The owner, on what the review found: "Fix everything found".
- A3 (2026-12-27) The owner, on what the second review found: "Fix both faults", with tests, the Paste test and the flaky list's entry.

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 A row chosen in the Explorer keeps the choice and the keys while files come and go beside it, so F2 goes to it (A1) — evidence: ExplorerFollowTests.A_chosen_row_keeps_the_choice_and_the_keys_as_files_come_and_go_beside_it, in the open folder and in one inside it (both failed before)
- [x] R2 The test that failed passes, unedited (A1) — evidence: ScriptArgumentsTests.They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete (failed before)
- [x] R3 A chosen row that is gone from the tree, its folder deleted, is let go, and New File and New Folder then work in the open folder; other chosen rows stay chosen (A2) — evidence: ExplorerFollowTests.A_chosen_row_whose_folder_goes_away_is_let_go_and_a_new_item_goes_in_the_open_folder and .Of_several_chosen_rows_only_those_that_went_away_are_let_go (failed before)
- [x] R4 The review's smaller findings: rows that change places have a test, the comment is true, the flaky list has one row for the test (A2) — evidence: ExplorerFollowTests.Rows_that_change_places_are_moved_and_stay_the_same_rows; BookmarkTests.ChooseRow; tests/FLAKES.md
- [x] R5 Another folder opened in the same window has no row of the last one chosen, so New File goes in the folder opened (A3) — evidence: FolderSwitchTests.Another_folder_opened_lets_go_of_the_row_chosen_and_a_new_file_goes_in_it (failed before)
- [x] R6 A folder deleted while a new name is asked is not made again, and the status bar says so (A3) — evidence: ExplorerFollowTests.A_folder_gone_while_the_name_is_asked_is_not_made_again_and_it_is_said, for a file and a folder (failed before)
- [x] R7 Paste after the chosen row's folder is gone has a test, and the bookmark test's failure is in the flaky list (A3) — evidence: ExplorerFollowTests.What_was_copied_or_cut_is_pasted_in_the_open_folder_once_the_chosen_rows_folder_is_gone; tests/FLAKES.md

## Design

The file was not renamed: F2 reached the tree, but no row was chosen, so no name was asked. The test makes a folder and opens
files at once; the folder's watcher has the tree read again while the row is being chosen. `ExplorerNode.Refresh` emptied the
list and filled it again whenever anything in the folder had changed, though it kept the nodes, and an emptied list takes the choice
and the keys from the tree. The arguments, and how they follow a rename, were right.

So it was a fault of the app, not of the test: a build or a `git pull` that added a file beside the chosen one did the same to a person.
`Refresh` now takes out the rows that are gone and puts in the new ones, leaving the others alone.

The tree lets go of a chosen row that is itself taken out, but not of one inside a folder that is. So `ExplorerController.Refresh`
looks, after reading the folder, whether each chosen node is still held by the tree (`ExplorerNode.Holds`), and lets go of those that are not.
`ShowTree` lets go of every row as another folder's tree is put up. `NewPath`, which New File, New Folder and Rename share, refuses a
folder that is no longer there: the new item is not put elsewhere, since the person asked for it in that folder.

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

### Second review

2026-12-27, `reviewer`, on `8f5f8f2..d9b2634` alone, against A2, R3 and R4. **Verdict: pass with findings.** R3 and R4 hold, and the
first review's four findings are mended. None of the findings below is brought in by this commit; 1 and 2 are the same on `main`.

1. **Opening another folder in the same window keeps the old folder's row chosen, and New File then writes into the old folder**
   (major, older than this branch; `src/Nibbles.App/Explorer/ExplorerController.cs:104`, `ShowTree`). The new tree is shown without
   going through `Refresh`, so nothing lets go. Choose `dir/in.txt`, open another folder in this window, New File: the file is made in
   the first folder's `dir`. Tried on `main` and here. Here the next `Refresh` (a change on the disk, or the window brought to the front) lets
   go of it; on `main` a refresh does not.
2. **A name dialog already open acts on the deleted folder** (minor, older than this branch; `ExplorerController.cs:202`, `Create`).
   The folder is taken before the name is asked. New Folder on `dir/in.txt`, `dir` deleted while the name is typed, OK: `dir` is made
   again with the new folder in it. The same on `main`. An open menu does not have this: it had closed once the folder was gone.
3. **The failure of `BookmarkTests.Kept_per_folder_and_back_on_carried_lines` that Audit tells of is not in `tests/FLAKES.md`**
   (minor; `tests/FLAKES.md:8`). The row there is the earlier failure; other rows say "Again" with the date.
4. **Paste after the folder goes away has no test** (note). In a scratch test a copied and a cut file both go in the open folder.

Tried and held: a folder deleted and made again between two reads keeps its row, choice and keys; one replaced by a file, or renamed only in case,
lets go. Of several chosen, the others all stay chosen and drawn, `SelectedItem` becomes the first of them, and Shift+click
goes on from it; one `SelectionChanged` a row let go. Where the row let go had the keys, nothing has them afterwards, as on `main`.
`MainWindow.Refresh` is the one caller of the tree's refresh; opening a folder's row reads it only the first time, which takes no real row away.
Cost, one run: with 3,000 rows chosen a refresh took 0.1 s, and 1.8 s when their folder went (2.9 s without the letting go).

Evidence: with the loop taken out of `Refresh`, both rows of R3's first test and its second test fail. R4's test covers `Move`; it passes
without this commit's fix, as it should. The merge with `main` has no conflict, and one `FirstTourTests` row.

Tests (Release, Windows): build with 0 warnings; the Explorer's, `BookmarkTests`, `ScriptArgumentsTests` and the rule tests, 211 passed,
0 failed, 0 skipped, `Kept_per_folder…` among them.

Not checked: the whole suite again; Linux; links in the tree (by reading only: rows are compared by the path they were reached by); the
running app by hand; the tests with `main` merged in.

### Third review

2026-12-29, `reviewer`, in `.claude/worktrees/unruffled-lichterman-167b00`, which holds `main` at fb00f22. On c1d128a alone, against A3 and
R5 to R7, with the code as it is now. **Verdict: pass with findings.** A3 is covered, R5 to R7 hold, and nothing below is brought in by the commit.

1. **A copied folder pasted just after the chosen row's folder went makes that folder again** (minor, older than this branch;
   `src/Nibbles.App/Explorer/ExplorerController.cs:333`, `Paste`, and `src/Nibbles.Core/Files/FileCopies.cs:48`). `Paste` does not look whether
   its folder is there, as `NewPath` now does, and `FileCopies.Copy` makes every folder on the way. It needs the paste to come before
   the tree is read again, which is 300 ms after the watcher hears of the change. Tried: copy `src`, choose `dir/in.txt`, delete `dir`, Ctrl+V at
   once: `dir` is there again and the status bar still says "Copied src.". Nothing is lost or written over. By reading, a copied file, and
   anything cut, fails with the system's message instead. The same check in `Paste`, with a test, would mend it.
2. **Rename of a row whose folder went has no test** (note; `ExplorerController.cs:471`). It does not matter much: tried in a scratch test, it says
   "The folder dir is no longer there.", makes nothing and puts nothing in the open folder. With the check taken out it still makes nothing; only the
   words are worse ("Could not find file …"). R6's test holds the check itself, which New File, New Folder and Rename share.
3. **Two rows of `tests/FLAKES.md` are out of order** (note; `tests/FLAKES.md:29`): those of 2026-12-27 are under older ones, and the file says
   newest first.

Where a new item goes, by reading: `ShowTree` has one caller, `MainWindow.OpenFolder`, which runs from `Open` to `ShowTree` without a wait, so
no command comes between the two. Create and Rename keep the folder or row they were asked on, and check it after the name is given.

Evidence, in a copy outside the repository: without `Clear` in `ShowTree`, R5's test fails ("The new file went into the folder that was left");
without the check in `NewPath`, both rows of R6's fail; without the letting go in `Refresh`, both rows of R7's fail.

Tests (Release, Windows): build with 0 warnings. `ExplorerFollowTests` and `FolderSwitchTests` 23 passed, the rule tests 181 passed; 0 failed,
0 skipped.

Not checked: the whole suite (a review of mending); Linux (nothing in the commit is of one system); the running app by hand; a drop from a
server's page onto a row whose folder went; R1 to R4 again.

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
- After the second review (2026-12-27), its findings mended (R5 to R7). Checked on Windows (Release), the whole suite in four parts at once:
  `Nibbles.UnitTests` 828 passed, 10 skipped; `Nibbles.Tests` 1014 passed, 49 skipped, 1 failed: `EditorTests.ReplaceAllIsOneStepToUndo`, on
  a picture two parts save at once, written in `tests/FLAKES.md`; alone 5 of 5 passed. The Explorer's follow and folder switch tests again: 23 passed.
- Not checked after that: the running app by hand; Linux; the suite with `main` merged in; Rename of a row whose folder went, which has the
  check but no test. The `reviewer` has not looked at R5 to R7.
- Closed 2026-12-29, after the third review, as the owner said ("do as recommended"): merged (01f564b) and in 0.1.7. That review's one fault,
  a copied folder pasted as its target goes, is older than this fix and is in `docs/STATUS.md`, Known to be wrong. Still not checked: the
  running app by hand; Linux since the first review.
