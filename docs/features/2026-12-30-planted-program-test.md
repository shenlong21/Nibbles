# The test of a planted program fails where the temp folder is on another drive

status: review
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

(reviewer: verdict, each R item checked, tests run, findings)

## Audit

(commits, what was checked, what was not)
