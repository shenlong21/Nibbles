# Two window tests fail in CI before the release of 0.1.8

status: review
path: small
branch: fix/release-ci

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2027-01-01) "lets make a release", then the log of the Linux run, with no words of their own: `FolderTrustTests.Trust_taken_back_is_read_again_and_asks_nothing` and `EditorTests.TheCardStaysWhileThePointerGoesToItAndGoesWhenItLeaves` failed

## Requirement

A fix: the owner's asking is the yes (`README.md`, The small path).

- [x] R1 Trust taken back asks nothing about the files that are open, however slow the disk (A1) — evidence: FolderTrustTests.Trust_taken_back_asks_nothing_where_the_disk_is_slow_to_say_which_folders_stand_alone
  Seen to fail on Linux without the fix, and to pass with it
- [x] R2 The hover card's test passes whenever the notice of a missing language server comes (A1) — evidence: EditorTests.TheCardStaysWhileThePointerGoesToItAndGoesWhenItLeaves
  With the notice held back 650 ms the old test failed in CI's own words; the new one passes at eight delays from 450 to 1000 ms

## Design

None: the small path. R1 is a fault of Nibbles, brought by `f9ac263`: it read the disk before it marked the open files as not to be asked
about. What it read is now found once, as Nibbles starts, as `TrustedList` does. R2 is a fault of the test: the notice moves the text from under
the pointer.

## Plan

One group, in `.claude/worktrees/release-ci`.

Files: src/Nibbles.App/FolderTrust/FolderTrustController.cs, tests/Nibbles.Tests/Window/FolderTrustTests.cs, tests/Nibbles.Tests/Window/EditorTests.cs, tests/Nibbles.Tests/Window/Rig.cs, tests/FLAKES.md

## Crash check

None: nothing more is kept, written or started; one read of the disk is made earlier.

## Review

## Audit
