# Lines that keep their old colours below an edit that adds lines

status: review
path: small
branch: fix/old-colours

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-30) "Check and fix it", with "Test the real editor; if it shows old colours, fix it in its own ledger and worktree", in answer to
  whether to look at what a review saw in a stand-in for the editor ([its ledger](2026-12-30-flaky-tests.md), Second look)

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

## Audit
