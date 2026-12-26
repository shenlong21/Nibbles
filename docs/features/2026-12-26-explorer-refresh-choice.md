# The Explorer loses its chosen row when files come and go

status: review
branch: fix/explorer-refresh-keeps-choice

## Asks

- A1 (2026-12-26) Not the owner's words: handed over by the session that ran the suite. "`ScriptArgumentsTests.They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete`
  fails every time, on Windows and on Linux [...] Find out which half does not happen [...] and why [...] Fix it at its cause
  without loosening the test."

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 A row chosen in the Explorer keeps the choice and the keys while files come and go beside it, so F2 goes to it (A1) — evidence: ExplorerFollowTests.A_chosen_row_keeps_the_choice_and_the_keys_as_files_come_and_go_beside_it, in the open folder and in one inside it (both failed before)
- [x] R2 The test that failed passes, unedited (A1) — evidence: ScriptArgumentsTests.They_follow_a_rename_and_a_moved_folder_and_go_with_a_delete (failed before)

## Design

The file was not renamed: F2 reached the tree, but no row was chosen, so no name was asked. The test makes a folder and opens
files at once; the folder's watcher has the tree read again while the row is being chosen. `ExplorerNode.Refresh` emptied the
list and filled it again whenever anything in the folder had changed, though it kept the nodes, and an emptied list takes the choice
and the keys from the tree. The arguments, and how they follow a rename, were right.

So it was a fault of the app, not of the test: a build or a `git pull` that added a file beside the chosen one did the same to a person.
`Refresh` now takes out the rows that are gone and puts in the new ones, leaving the others alone.

`BookmarkTests.ChooseRow` chooses again until it holds, which went around the same fault; it is left as it is.

## Review

(reviewer)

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
- Not checked: the running app by hand; the rest of the suite on Linux; the two branches together. The `reviewer` has not looked at it.
