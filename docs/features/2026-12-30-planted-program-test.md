# The test of a planted program fails where the temp folder is on another drive

status: done
path: small
branch: fix/planted-program-test

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-30) "windows test latest failed in CI and ubuntu ones cancelled", with the log of the Windows run: `ProgramsTests.A_program_planted_in_the_open_folder_the_current_one_or_a_relative_entry_is_not_found`
- A2 (2026-12-30) "Fix and merge. I fix the one test in its own worktree and merge if the review passes; no push"

## Requirement

A fix: the owner's asking is the yes (`README.md`, The small path).

- [x] R1 The test passes wherever the temp folder is, and still fails if a relative entry of the PATH is looked in (A1, A2) — evidence: ProgramsTests.A_program_planted_in_the_open_folder_the_current_one_or_a_relative_entry_is_not_found, tried three ways
  With the temp folder given another root (`\\?\C:\...`, as this computer has one drive) it failed before as in CI, and passes now; with the
  ordinary one it passes; with the check for a full path taken out of `ProgramPaths` it fails

Not in this: why the Ubuntu run was cancelled, which its log must say first.

## Design

None: the small path. The cause: CI has the repository on `D:` and the temp folder on `C:`. There is no relative path between two drives, so
`Path.GetRelativePath` gives the full one, which Nibbles rightly looks in. The test is at fault, not `ProgramPaths`.

## Plan

One group, in `.claude/worktrees/planted-program-test`: the relative entry is a folder made in the current one and named by its name alone.

Files: tests/Nibbles.UnitTests/ProgramsTests.cs

## Crash check

None: only a test is changed.

## Review

Reviewed in `.claude/worktrees/planted-program-test`, which holds `main` at `df53dd1`; `main` has gained only documents since.

**Verdict: pass with findings.** Nothing in the code must be mended. Finding 1 is a line in a document, to go in with this review's commit.

- **R1 holds** (A1, A2). The cause fits by reading: with the two folders on different drives `GetRelativePath` gives the full path, which
  `ProgramPaths.Folders` lets through, as it is neither the open folder nor the current one. `ci.yml` sets no drive; that it is `D:` and `C:` is
  the runner's own, not seen in a log here.
- **All three cases are still held**, on Linux too: the open folder (with a separator at its end), the current one, in full and as `.`, and a
  relative entry. The planted file is really where the relative entry leads, so looking in it would find it and fail the test.
- **Clean-up:** all that is made in the current folder is made inside the `try`, and what was not made yet is no fault in the `finally`. The
  names hold a new GUID and no other unit test lists that folder, so it is safe beside others. Nothing was left on either system.
- **Other tests:** none found, by searching both projects, that needs the temp folder and the repository on one drive. The other
  `GetRelativePath` calls in tests stay within the repository; moves and links stay within one scratch folder.

Findings:

1. Two window tests failed in the whole run, each at a 20 s wait, and passed alone; the change cannot reach them, as it is in the other test
   project. To be written in `tests/FLAKES.md` (Windows, the suite in parts at once, with a Linux build beside it for part of the run; likely
   load, not proven): `SourceControlTests.The_tabs_give_way_to_the_buttons_in_a_narrow_side` (280), "Waited 20 s for the stash and the change",
   and `DropDownTests.A_branch_is_asked_about_before_anything_is_done_with_it`, "Waited 20 s for the branch to be read".

Tests: `scripts/test.ps1 -Configuration Release` on Windows: 2213 passed, 2 failed, 60 skipped, of 2275; unit tests 1013 passed, 11 skipped, none
failed. The two alone, once each: passed. Linux was needed (programs and paths): `ProgramsTests` in WSL, in a copy, 14 of 14 passed.

Crash check: rightly none, only a test is changed.

Not checked: a real run with two drives (the next CI run shows it), and the builder's trials with `\\?\` and with the check taken out, which are
taken from the ledger and agree with the code as read.

## Audit

- Commits: a8fac98 (the test), adfae0f (the review, and two rows in `tests/FLAKES.md`); merged as 689ff02 on 2026-12-30, on the owner's yes given
  before the review ended (A2). `main` had gained only documents since the worktree was cut. Not pushed.
- The main session made the change itself, as it is one test; the review was the reviewer's.
- Not checked: CI on Windows, which the next push shows. The Ubuntu run was cancelled by the owner, not by a fault (told after the merge).
