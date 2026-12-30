# The message hook names the right copy of a ledger, and evidence has its place

status: done
path: small
branch: fix/live-ledger-copy

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-30) "Fix both. I fix the message hook and the template note as one small piece, reviewed before merge" (the two faults found
  while [how work is run](2026-12-29-how-work-is-run.md) was tried: the hook calls a worktree's copy of a ledger live after its branch is merged,
  though `main`'s is newer; and nothing says that an item's evidence must stand on its first line)

## Requirement

A fix: the owner's asking is the yes (`README.md`, The small path).

- [x] R1 Once a branch is merged, the message hook reads `main`'s copy of its ledger and does not call the worktree's live; a test holds it (A1). — evidence: HookRulesTests.The_copy_of_a_merged_branch_is_not_called_live, HookRulesTests.The_copy_in_a_worktree_just_cut_is_the_live_one
  Until then it goes on naming the worktree's copy, also in a worktree just cut, with nothing committed yet
- [x] R2 The template and `docs/features/README.md` say that an item's ask and its evidence stand on its first line (A1) — evidence: the sentence in each; ProcessRulesTests passes with the template's

## Design

None: the small path. "The branch has no commit that `main` lacks" is not enough for R1: that is so of a worktree just cut too, whose copy is
the live one. Merged is: the branch's last commit is in `main`, but not on `main`'s own line of commits (`--first-parent`), since
branches are merged with `--no-ff`. A branch that was moved on to `main`'s newest commit counts as just cut.

## Plan

One worker, in `.claude/worktrees/live-ledger-copy`:

1. In `HookRulesTests`, beside `The_open_features_are_named_from_their_live_copies`: a merged branch whose worktree still stands, with an older copy
   of the ledger there (seen to fail first); and a worktree just cut, with no commit of its own, still named as live.
2. `prompt-ledger.ps1`: a merged branch's worktree is passed over.
3. The words: one sentence in the template's Requirement and one in the README's rule on evidence.

Files: .claude/hooks/prompt-ledger.ps1, tests/Nibbles.Tests/HookRulesTests.cs
Files: docs/features/_template.md, docs/features/README.md

## Crash check

None: no part of Nibbles itself is changed.

## Review

Folder: `.claude/worktrees/live-ledger-copy` at 8876741, holding `main` at ecd9dc5 (all of it).

**Verdict: pass with findings; nothing need be mended before the merge.** A1 is covered whole by R1 and R2, and both hold.

- R1: read and tried. In a scratch clone the merged test fails with the old script, and the just-cut one when the
  `--first-parent` part is taken out (the merged one then passes). Tried in a scratch repository: a branch merged with `--no-ff` is read
  from `main`; still live are one just cut, one just cut with `main` moved on, one moved on to `main`'s newest commit, and one with
  commits of its own that brought `main` in. An empty, zero or unknown tip, and Git failing, count as not merged, as before the fix.
  `$LASTEXITCODE` is Git's after `@(...)`. With nothing open the hook prints nothing and ends with 0.
- R2: the sentence is in both files, and true: `Ledgers.ps1` and `ProcessRulesTests` match line by line (the ask is read by the
  rule test alone, the evidence by both). A new ledger made from the template, its path filled in and linked in Now, passes `ProcessRulesTests`.

Findings:

1. Minor, `.claude/hooks/prompt-ledger.ps1:25` (`Test-Merged`): a worktree cut from another merged branch's last commit, with no
   commit of its own, is taken for merged, and `main`'s copy is named. The rules cut from `main`, and its first commit ends it. May stay.

Tests: the whole suite once, Release, Windows: 2181 passed, 0 failed, 60 skipped, of 2241 listed (380 s); no flake. The skipped ones
are those of real servers, sudo, the network and the README's pictures. The crash check's "None" is right: only a hook, its tests and documents changed.

Time: the two Git calls take about 60 ms for a merged or just-cut branch, 30 ms for one with commits of its own, on `main`'s 288
commits; the whole hook took about 0.72 s against 0.68 s before, with two ledgers open.

Not checked: Linux, which was not needed (Git's answers are compared as text; no path or program is new).

## Audit

- Commits: 8876741 (the hook, its tests, the words), 0221304 (the review); merged as 8444efc on 2026-12-30, on the owner's yes given before
  the review ended ("Merge if it passes"). `main` had gained nothing since the worktree was cut. Not pushed.
- Checked: as the Review says; and after the merge, with the worktree still there, the hook run on this repository named `main`'s copy.
- Left: the review's finding 1, which may stay. Not checked: Linux.
