# Lines that keep their old colours below an edit that adds lines

status: done
path: small
branch: fix/old-colours

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-30) "Check and fix it", with "Test the real editor; if it shows old colours, fix it in its own ledger and worktree", in answer to
  whether to look at what a review saw in a stand-in for the editor ([its ledger](2026-12-30-flaky-tests.md), Second look)
- A2 (2026-12-31) "Merge it", with "Merges into local main, removes worktree and branch, closes the ledger. No push"

## Requirement

A fix: the owner's asking is the yes (`README.md`, The small path).

- [x] R1 Every line the editor has drawn gets its new colours after an edit that adds lines above it, whatever stands between (A1) — evidence: ColouringTests.EveryLineDrawnIsToldOfThoughAnEditMovedItDown, which fails without the fix; the real editor's pixels, with the fix the same as a fresh reading's in the three cases that were tried, two of which differed before

## Questions

None.

## Design

None: the small path. What was found on 2026-12-30, in a copy outside the repository, by drawing the real editor after an edit and again with a
fresh highlighter, and comparing the pixels:

- It is real. Ten lines, the third to the eighth of them blank; `<#` and four line breaks put at the top: the two lines of code below the blank ones
  keep the colours of code, though they are in the comment now. With two line breaks they do not.
- `GrammarHighlighter.wanted`, the last line the editor asked for, does not move when lines are added above it. What is below it is read again only
  if the editor asks. The editor redraws what it is told of and asks for a line or two more each time, so the colours mostly creep down to
  the end; at lines whose colours stay the same, as blank ones do, it is told of nothing and that stops.
- Random edits seldom show it: 0 of 129 steps. The check can fail: with a highlighter that says nothing of its changes, 27 of 129 did.

## Plan

One group, in `.claude/worktrees/old-colours`: `wanted` moves with the lines, and a test asks as the editor does, only for what it is told of.

Files: src/Nibbles.Editor/Colouring/GrammarHighlighter.cs, tests/Nibbles.Tests/Window/ColouringTests.cs, CHANGELOG.md

## Crash check

None: a fix; it keeps, writes and starts nothing.

## Review

Folder `.claude/worktrees/old-colours`, holding `main` at 7439433 (`main` has not moved since).

**Verdict: pass with findings.** The colours are right; one finding, on what the fix costs, is worth mending before the merge.

R1 holds; A1 is covered by it. In a copy outside the repository:

- The new test fails without the fix in each of its three cases ("Waited 60 s for the editor to be told of the last line") and passes with it.
  It waits for what it checks, up to 60 s, and guesses no time.
- The real editor, drawn after one to four steps (one to three edits at once, or an undo; the window's work run in full, in part or not at all
  between them), against the same editor with a fresh highlighter: with the fix 0 of 200 random texts differ, without it 5 of 200.

Findings:

1. **An edit that spans the last line asked for has the file read to the edit's end, though nobody looks there.** `GrammarHighlighter.cs:145-149`:
   where `wanted` is inside the edit it becomes `newLast`, and several edits at once count as one from the first to the last. A
   replace-all, or Format Document, in a long file seen only at its top does this. Measured with 20,000 lines (1 MB, the most that is coloured) and 40 seen: an edit
   at both ends at once read 44 lines before the fix and 20,001 now, 7.5 s of work; the whole text replaced, 44 and 20,001, 12 s. It is done in slices of
   25 ms between the window's other work, so the window is not held, and once. It is not needed: the editor lets go of every row from the
   first edit to the last (`LineViews.Follow`) and asks for them again. With `if (wanted > oldLast) { wanted += added; }` instead, both read
   67 lines or fewer, 0 of 200 random texts differ, and the three cases of the new test pass.
2. Minor, left as it is: 20,000 lines put in above a line that was drawn are all read (42 lines before, 12 s now), with the narrower condition too.
   A paste shows its end, which has them read anyway. Only `IHighlighter.Showing`, saying what is on screen now, would spare the rest.

Asked of the review and found in order:

- `wanted` after lines added or removed above, across and below, several edits, an undo, and before anything was asked for: never above a row
  the editor keeps, and never past the last line. It can be below the last row drawn, which is finding 1.
- What `OnChanged` resets (`changedFrom`, `changedTo`) is not lost: `missed` still covers those lines, and the turn already queued tells of them.
  A change told in one text and taken up in the next makes the editor compare every row it keeps.
- `Showing` is not needed for right colours: every row drawn was asked for once, and `wanted` now moves with it.
- Typing or Enter at the top of 20,000 lines after having been at the end: 1 and 2 lines read, as before the fix.

Tests: `pwsh scripts/test.ps1 -Configuration Release` at 0c9c2ed: 2334 passed, 0 failed, 64 skipped, of 2398. The crash check's "None" is right.
Linux was not needed: no programs, paths, terminal or ssh. Not checked: the running app by hand, soft wrap, folded lines, lines over 2,048 characters,
and grammars other than PowerShell's in the comparison of pixels.

Mended after it, by the main session: 1, with the condition named there; `ColouringTests.EditsPastWhatWasDrawnDoNotHaveTheRestRead` holds it and fails
with the first condition. 2 is left.

## Audit

- Commits: 0c9c2ed (built), 200f895 (the review's finding mended); merged as 1a15c89 on 2026-12-31, on the owner's yes (A2). `main` had gained nothing
  since the worktree was cut. Not pushed.
- Checked: the whole suite at 0c9c2ed, on Windows: 2334 passed, 0 failed, 64 skipped. At 200f895, the merged code: the colouring and process rule tests
  (24 passed); with the same highlighter, the editor and the other rule tests, and the real editor's pixels in the three cases tried.
- Not checked: the whole suite at 200f895; the mending, by the reviewer, who tried its condition in a copy; Linux; the running app by hand; soft wrap,
  folded lines, lines over 2,048 characters, and the pixels of grammars other than PowerShell's.
- Left: many lines put in above a line that was drawn are all read, in the background (the review's finding 2).
