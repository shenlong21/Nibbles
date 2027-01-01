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
- [x] R3 The completion list and the hover card stay as the folds are read again, and go as the text scrolls (A1) — evidence: EditorTests.TheListAndTheCardStayAsTheFoldsAreReadAgainAndGoAsTheTextScrolls
  Found in the whole suite on Linux while R1 and R2 were checked, after the review was asked for. The test fails without the fix; the one that
  failed then, the third of its runs on a starved core, passes 12 of 12 there with it

## Design

None: the small path. R1 is a fault of Nibbles, brought by `f9ac263`: it read the disk before it marked the open files as not to be asked
about. What it read is now found once, as Nibbles starts, as `TrustedList` does. R2 is a fault of the test: the notice moves the text from under
the pointer. R3 is a fault of Nibbles since 0.1.1: the editor says it scrolled whenever its folds are set, 400 ms after an edit, and the list
closed at that. Both now look whether their word has moved.

## Plan

One group, in `.claude/worktrees/release-ci`.

Files: src/Nibbles.App/FolderTrust/FolderTrustController.cs, src/Nibbles.Editor/CompletionList.cs, src/Nibbles.Editor/HoverHost.cs, CHANGELOG.md, tests/Nibbles.Tests/Window/FolderTrustTests.cs, tests/Nibbles.Tests/Window/EditorTests.cs, tests/Nibbles.Tests/Window/Rig.cs, tests/FLAKES.md

## Crash check

None: nothing more is kept, written or started; one read of the disk is made earlier.

## Review

In `.claude/worktrees/release-ci` at a07b639, which holds `main` at a320d2a (nothing of `main` is missing).

**Verdict: pass with findings; nothing need be mended before the merge.** A1 names two tests; R1 and R2 cover them, and both hold.

- R1: holds, by reading. Trust taken back on the window's thread queues the end of each file's server, then `FollowAsync`. `SettleAsync` now
  marks the open files before it first gives the thread up, so a file's look-up, whose answer can only come after that, finds it marked. The
  test holds the read the old code waited for, and looks for a question after the file has been looked into.
- R2: holds, by reading. The test waits until the server is ready or said to be missing, and for the layout after it, before it takes the
  word's place. What it checks of the card is unchanged.
- `f9ac263`, read whole as no review had: the order in `SettleAsync` was its one fault found that matters. `Nearest(gone) != true` is right for
  a yes or a no that gives way to a yes above it, old or new. In `TrustedFolders.Answer` the yes for the folder itself is now added only where a
  no over its history still stands. A clone's source that cannot be read is left out of the question only: `CloneAsync` looks at each again
  and refuses it. The words after a commit that was ended or refused match what each path can have done.

Tests, Windows, Release, filtered: the folder trust, server trust, trust rule and process rule tests and the hover card's, 104 passed, 0 failed.
No picture is named by an item.

Findings, most serious first, none brought by this fix:

1. **A folder just answered for can be asked about once more** (`FolderTrustController.cs:82-97`, by reading, not made to happen). `Opened` looks
   the folder up, then looks for Git. If the same folder is answered for in another window in between, and that answer is settled first, `Opened`
   goes on with what it read before: it puts up a question already answered, and `FolderStands` is given the old answer, so Trust Folder…
   shows or hides wrongly until the next change. Grants are not touched. It takes two windows and an answer within that moment. Mending: look
   again where `change` is no longer the one it began with. For the backlog.
2. **R1's test holds one read, not the rule** (`FolderTrustTests.cs`, the new test). It makes only `TrustedFolders.Alone` slow; another wait put
   before the marking, such as one for `trust.Look`, would bring the fault back unseen on a fast disk. The comment in `SettleAsync` is what guards
   that. Acceptable.

Not checked: the whole suite on either system, the failing run without the fix, and the eight delays of R2, all of which the main session ran or
runs; the unit tests of `f9ac263`, which were read and not run; the running app.

## Audit
