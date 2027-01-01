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

R1 and R2 were reviewed at a07b639, as above. R3 was reviewed afterwards, at a190041, which still holds `main` at a320d2a.

**Verdict on R3: pass with findings; nothing need be mended before the merge.** It holds, by reading.

- The cause is as the ledger says: `Reshape` sets new folds 400 ms after an edit, and `KeepPlace` or `KeepTopLine` raises `ScrollChanged` whether
  or not the view moved. Both set the view's place before they raise it, so folds or rows above that do move the word are seen to, and both close.
- Text changed and `SelectionChanged` still to come: the guard is enough. The caret's reveal scrolls in between, with the rows already those of
  the new text; `EditorLayer.Of` holds its own end within the text, and the start is checked. `Follow` then places the list anew.
- Wrapping while typing: the rows are made ahead of `SelectionChanged`, so the list is placed by the new row, and the later notice finds it there.
- The comparison is exact, and may be: with nothing moved the same sum is worked out again and gives the same number.
- The test makes the notice by setting folds itself, checks that it came, and checks that a real scroll still closes both. No waiting in it.

Findings on R3, most serious first, all small; 1 to 3 are left as they were before the fix, 4 is new:

1. **A hover still being asked for is dropped by the same empty notice** (`HoverHost.cs:83-89`). With no card shown, every `ScrollChanged` cancels
   the asking. Quick Information asked for within 400 ms of typing, from a server slower than what is left of that, shows nothing. It is the
   same fault in the one place the fix leaves it. Mending: remember the view's place as the asking starts, and cancel only where it differs.
2. **Typing on past the view's right edge closes the list** (`CompletionList.cs:54-60`). The view scrolls sideways before `SelectionChanged`, so
   the word has truly moved and the list goes, though `Follow` would have placed it anew.
3. **The folds can move the view by less than a pixel, and both then close.** `KeepTopLine` holds the part of the top row out of view to a row
   less one pixel; a view left within that last pixel by a fine scroll is moved, once. Allowing a pixel would hold it.
4. **Wrapping turned on with the list open and the view scrolled sideways may leave the list beside its word.** `SoftWrap` raises the notice
   before it sets the sideways scroll to nothing, and not again in a short text. Before the fix the list closed at that notice.

Not checked for R3: nothing was built or run, as the whole Windows suite was running here. The failing run without the fix and the 12 on a starved
core are the main session's; findings 1 to 4 are by reading, not made to happen.

## Audit

Commits: a07b639 (R1, R2), a190041 (R3).

Checked at a190041: the whole suite on Windows, 2535 passed, 0 failed, 64 skipped; on Linux (WSL), both projects at once on four cores with
`CI` set as GitHub runs them, 2584 passed, 0 failed, 15 skipped; the trust and hover card tests ten times more on two cores, no failure. Each new
test was seen to fail without its fix.

Not checked: GitHub's own run, which comes with the owner's push; the running app, by hand. The review's findings are left as they are: the
question asked again after an answer in another window, and the four small ones on R3.
