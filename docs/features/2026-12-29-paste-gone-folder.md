# Paste makes a deleted folder again

status: done
path: small
branch: fix/paste-gone-folder

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-29) "Fix the paste fault. Adds the missing folder check to Paste with a test, reviewed before any merge" (the fault: copy a
  folder in the Explorer, choose a row in another, delete that other folder, paste at once: it is made again. Found by the third review of
  [the Explorer's chosen row](2026-12-26-explorer-refresh-choice.md))

## Requirement

A fix: the owner's asking is the yes (`README.md`, The small path).

- [x] R1 Paste into a folder that is gone does not make it again, and a test holds it (A1) — evidence: ExplorerFollowTests.A_paste_into_a_folder_just_deleted_does_not_make_it_again_and_what_was_taken_is_kept (4 rows).
  Nothing is pasted, the status bar says that the folder is no longer there, and what was copied or cut is still held and still where it
  was: a folder and a file, copied and cut

## Design

None: the small path. `NewPath` in `ExplorerController` has the check already, for New File, New Folder and Rename.

## Plan

One worker, in `.claude/worktrees/paste-gone-folder`:

1. The test first, seen to fail for a copied folder. It pastes before the tree is read again, as a person quick enough would.
2. The check of `NewPath` is made one method that `Paste` calls too, before anything is copied or moved. The words are those there are
   (`ExplorerWords.FolderGone`).
3. A line under 0.1.8's Fixed in `CHANGELOG.md`.

Files: src/Nibbles.App/Explorer/ExplorerController.cs, src/Nibbles.App/Explorer/ExplorerWords.cs
Files: tests/Nibbles.Tests/Window/ExplorerFollowTests.cs, CHANGELOG.md

## Crash check

None: a fix; it keeps, writes and starts nothing new.

## Review

`.claude/worktrees/paste-gone-folder`, holding `main` at 03c50fb. 2026-12-29, `reviewer`, on 75eed96.

**Verdict: pass with findings.** A1 is covered by R1, and R1's evidence holds. Finding 1 is to be committed before the merge; 2 and 3
are older than this fix and lose nothing.

1. **The commit alone fails a rule test** (this ledger, R1). In 75eed96 the evidence is on R1's second line, and
   `ProcessRulesTests.Every_ledger_has_a_status_asks_and_items_that_name_their_ask_and_their_evidence` reads only the first: it fails on
   the commit as it is. An edit not committed, not the reviewer's, has moved it to the first line; the suite below ran with that edit.
2. **A cut file pasted where it was, its folder gone, says nothing** (minor; `src/Nibbles.App/Explorer/ExplorerController.cs:335`). The
   early return comes before the check: the cut is let go and the status bar goes on saying "Cut k.txt: paste to move it." (tried).
   The file went with its folder, so Paste loses nothing, but R1's "the status bar says" and the CHANGELOG's line are not true there.
   The check before that return would mend it.
3. **A cut thing, with an editor that cannot be saved: the folder is not said to be gone** (note; `ExplorerController.cs:340`).
   `CanLeave` asks nothing: it saves every editor, and brings one it could not save to the front. Tried with an edited file of the gone
   folder: the folder is not made again, the edits and the cut file are kept, the status bar says nothing new. Saving makes no
   folder, so this order cannot bring the fault back.

The test: without the check (a copy outside the repository) all four rows fail. Only the copied folder was made again; the other three
fail on the words, the system's "Could not find a part of the path" in place of ours. With it, 15 runs of the four rows passed, 12 of
them six at once. By reading, a refresh still waiting from the set-up (300 ms) could come between the delete and the key and fail
it wrongly; it was not seen, and it could not make it pass wrongly.

Crash check: "None" holds; nothing new is kept, written or started. The diff: one check shared by `NewPath` and `Paste`, no words or
values in place. The CHANGELOG's line is right but for finding 2.

Tests (Release, Windows), `scripts/test.ps1` once: 2178 passed, 0 failed, 60 skipped, of 2238 listed. Nothing for `tests/FLAKES.md`.

Linux was not needed: the check is `Directory.Exists`, and no path is compared or built in a new way. Not checked: Linux, the Debug
build, the running app by hand, the 60 skipped tests, a folder that goes between the check and the copy.

### After the review

2026-12-30, by the main session; the findings by their numbers.

- **1. Mended:** the evidence is on R1's first line, committed with this.
- **2 and 3. Mended:** the check comes first in `Paste`, before both early returns. Held for 2 by
  `ExplorerFollowTests.A_cut_file_pasted_where_it_was_says_so_when_its_folder_is_gone` (failed before); 3 by reading only. The early returns
  are now inside `host.Try`, so the folder is read again after them too.
- Tests (Release, Windows): build with 0 warnings; `ExplorerFollowTests`, `FolderSwitchTests` and `ScriptArgumentsTests` 43 passed, the rule tests
  181 passed, the five rows of paste three times more; none failed. The whole suite was not run again.

### Second review

`.claude/worktrees/paste-gone-folder`, holding `main` at 03c50fb. 2026-12-30, `reviewer`, on 77aebdb alone.

**Verdict: pass.** The first review's three findings are met, and R1 now holds for a cut file pasted where it was too. No new findings.

- **An ordinary paste** does as before. The two early returns are now followed by one more reading of the folder, as every other paste
  is: the chosen row and the keys stay (tried with a file cut and pasted where it is).
- **What `Try` now catches from `CanLeave`:** a save catches its own disk errors and shows them on its tab, so little can reach it. What does
  is said in the status bar, nothing is moved and the cut is still held; before, it was caught by nothing in `Paste`.
- **The editor `CanLeave` brings to the front stays there** through the reading that follows (tried: still in front a second later, its
  edits kept, the cut file not moved).
- **Finding 3 has no test, which does not matter:** it is held by the same first line of `Paste` as finding 2, whose test fails if the check
  goes back below the first return. Only a check put between the two returns would escape it, and that would cost a message, not a file.
  Tried here with an edited file of the gone folder: it is said, the folder is not made again, the edits and the cut file are kept.

Tests (Release, Windows, a copy of 77aebdb outside the repository): build with 0 warnings; `ExplorerFollowTests` 25 passed, the five paste rows
among them, and the reviewer's three tries, not kept, passed; none failed. After this was written, `ProcessRulesTests` in the worktree.

Not checked: the whole suite again, Linux, the Debug build, the running app by hand, an error made to come out of `CanLeave` (by reading only).

## Audit

- Commits: 75eed96 (the check and its test), 77aebdb (the review's findings mended), 1b9ed1f (the second review); merged as 6f0fc01 on
  2026-12-30, on the owner's yes ("Merge it"). `main` had gained nothing since the worktree was cut. Not pushed.
- Checked: as the two reviews and After the review say. The whole suite was run once, on 75eed96 with R1's evidence moved.
- Not checked: the running app by hand; Linux; the whole suite since 77aebdb.
