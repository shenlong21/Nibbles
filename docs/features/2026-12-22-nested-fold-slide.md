# A fold round code already folded slides too

status: done
branch: feature/sidebar-slide

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-22) "when one code is folded in the editor, and another fold is there which includes the lines already folded,
  animations get skipped, fix this."

## Requirement

- [x] R1 (A1) — evidence: `EditorCommandTests.A_fold_round_code_already_folded_slides_shut_and_open` (one and two inside; both fail on the code before), pictures code-fold-nested-sliding-1 and -open-1
  A fold with one or more folds shut inside it slides as it is shut and as it is opened, and a test holds it

## Design

`FindSingleChangedRange` slid only where there was one hidden range more or less than before. Shutting a fold round a shut one
puts one wide range in place of those inside it, so the count could stay the same or fall. Now what is the same at both ends of
the two lists is passed over, and it is one fold's change where one range is left on one side and holds all that is left on the
other. The rows that slide begin after the fold's first line, which shows either way: its first hidden line may still be
hidden, by a fold that starts on the same line.

## Review

**Pass with findings** (2026-12-22): no fault in the fix; two small findings, one of them older than this diff.

A1 is covered by R1, and R1's evidence holds: the test asserts a slide on shutting and on opening, with one and two blocks shut
inside; by reading, the old comparison returns nothing for both. The four pictures show it part way and at rest.

1. `EditorCommandTests.cs`, the new test: it asserts that a slide runs (`FoldSliding`), not which rows move. The new start row
   (`CodeEditor.Folding.cs`, `StartFoldSlide`) is held by no assertion: a wrong one would pass, seen only in a picture. The case
   the Design gives for it, two folds starting on one line, cannot arise in Nibbles today (`Folds` makes one fold a line).
2. Older than this diff, by reading, not reproduced: `StepFoldSlide` ends a slide on a scroll or a changed text, not on folds
   changed by another way (`Unfold` for a caret landing in a fold, `SetFoldRegions` for Fold All and Fold to Level). Done while a
   slide runs, the rest of it is drawn with the old rows, for no longer than the slide lasts.

Checked: a scratch model of `Join`, `FindSingleChangedRange` and the start row, 300,000 random nestings (same first line, same
last line, joined ranges, up to four deep, wrapped lines, rows above lines, folds to the last line; one fold toggled, a block
recursively, several at random). Every single toggle that changed the rows slid, and no slide had a wrong start or length. A
caret put back on the fold's first line opens no other fold. The docs changed say what the code does.

Tests: the Release suite, run in five parts by the coordinator and read here: 1,492 passed, 0 failed, 35 skipped (669 of the
passes are the unit tests). The test build is newer than both changed code files.

Not checked: the build was not run here; the running app was not looked at; the model is a copy in Python, not the editor
itself, so soft wrap and the end of the file were not seen on screen.

## Audit

One commit on `feature/sidebar-slide` ("A fold with another shut inside it slides too").

After the review, its first finding was fixed: a slide ends as soon as other lines are hidden than those it is going to (Fold
All while a fold slides), held by `EditorCommandTests.Folding_and_unfolding_a_block_animates_across_frames_before_settling`,
which failed before. That change was not reviewed again. The second stands: which rows move is held by the pictures alone.

Checked on Windows in Release: the whole suite, in five parts, on the code as committed; the two pictures of one fold inside.
Not checked: the running app by hand, Linux, a slide with word wrap on.

Left as it is: Fold All and Fold to Level go at once (`docs/feature-switches.md`).
