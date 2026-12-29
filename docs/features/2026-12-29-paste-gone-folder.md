# Paste makes a deleted folder again

status: review
path: small
branch: fix/paste-gone-folder

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-29) "Fix the paste fault. Adds the missing folder check to Paste with a test, reviewed before any merge" (the fault: copy a
  folder in the Explorer, choose a row in another, delete that other folder, paste at once: it is made again. Found by the third review of
  [the Explorer's chosen row](2026-12-26-explorer-refresh-choice.md))

## Requirement

A fix: the owner's asking is the yes (`README.md`, The small path).

- [x] R1 Paste into a folder that is gone does not make it again, and a test holds it (A1). Nothing is pasted, the status bar says that the
  folder is no longer there, and what was copied or cut is still held and still where it was: a folder and a file, copied and cut — evidence: ExplorerFollowTests.A_paste_into_a_folder_just_deleted_does_not_make_it_again_and_what_was_taken_is_kept (4 rows)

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

(reviewer: verdict, each R item checked, tests run, findings)

## Audit

(commits, what was checked, what was not)
