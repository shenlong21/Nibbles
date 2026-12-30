# How a piece of work is run

Every request from the owner is either a **fix** (a fault, small and clear) or a **feature** (anything new, or anything
with more than one ask). Both are kept in a ledger, one file a feature: `docs/features/<yyyy-mm-dd>-<slug>.md`, made from
`_template.md`. The ledger is how nothing the owner said is lost, and how the work is audited later.

The **main folder** stays on `main`: asks, requirement, design and plan are written there, and only documents are changed
there. Code and tests are changed in the feature's own **worktree**, on its own branch, so that two tasks do not disturb
each other. This file is the one place that says how; the other documents point here.

## The steps of a feature

| Step | Who | Folder | What comes out | Ledger `status:` |
|---|---|---|---|---|
| 1. Intake | main session | main | Each ask, in the owner's words, under **Asks** (A1, A2, ...) | `refining` |
| 2. Refinement | main session, with the owner | main | Each ask cut into small, testable items under **Requirement** (R1, R2, ...), each naming the ask it serves; every open question put to the owner at once, with a recommendation | `refining` |
| 3. Approval | the owner | main | "Approved" with the date under **Requirement**. Nothing is designed before it | `approved` |
| 4. Design | `architect` (Opus) | main | **Design**: how it works, what is reused from `Nibbles.Ui` / Core, what shared part is made first, how each R item is shown to work (test, picture) | `approved` |
| 5. Plan | main session | main | **Plan**: file-level steps with their `Files:`, grouped so that no two workers touch one file; committed on `main` | `building` |
| 6. Build | main session cuts the worktree; `worker` (Sonnet), one per group | worktree | Code, tests, pictures; R items ticked with evidence | `building` |
| 7. Crash check | main session | worktree | **Crash check** | `building` |
| 8. Review | main session brings `main` in; `reviewer` (Opus) | worktree | **Review**: each R item checked against the owner's words, the tests run, the diff read for the standards | `review` |
| 9. Merge | the owner's yes, then main session | main | The branch in `main`, the worktree taken away | `review` |
| 10. Close | main session | main | **Audit**: commits, what was checked, what was not; taken out of Now in `docs/STATUS.md` | `done` |

A feature the owner sets aside is `waiting`, with their words as an ask, set on `main` and linked in the Backlog of
`docs/STATUS.md`. Every other open ledger is linked in Now. A rule test holds both.

- A new ask in the middle of a feature is added under **Asks** (never edited in place), refined into new R items, and
  approved by the owner before it is built. Asks are only ever added.
- An item is ticked only with evidence: `- [x] R3 ... — evidence: UntitledTests.Closing_the_window_asks_nothing`. A
  picture, a commit or "checked by the owner" counts; "should work" does not. The ask and the evidence stand on the
  item's first line, which is all the hook and the rule test read; more words go on the lines below.
- An item that is let go is struck, with the owner's word for it: `- [x] ~~R4 ...~~ — dropped: owner, 2026-12-09`.
- The reviewer checks against **Asks** and **Requirement**, not against the design: a design that missed an ask is
  the reviewer's finding.

## No more than two at once

At most two ledgers are in `building` or `review`; fixes count too. A session that would start a third does not: it says
which two are open and what each waits for. Any number may be refined, designed or waiting. For an urgent fix the owner
sets one of the two `waiting`.

A plan names the files it changes, on `Files:` lines under **Plan**, with commas between (`Files: src/a.cs, src/b/*.cs`).
Two features that change the same file are built one after the other, or one plan says why it is safe, a line a file:
`Shared: <file>: <why>`. A long list is several `Files:` lines. Run `ProcessRulesTests` before the plan is committed: it finds such a
file before anything is built.

## The small path

Work is **small** when all three hold: one worker can do it; it is built from parts that exist; it touches none of these:
how files are saved, passwords, servers, starting programs, what is kept on disk beyond a plain setting. If one is in
doubt, it is not small. The ledger says which it is: `path: small` or `path: full`.

Small work has its asks, a short requirement, the owner's yes, a plan of one `Files:` line, one worker in a worktree, one
review and the merge. No architect and no groups.

A **fix** is small work whose requirement is "R1 it no longer happens, and a test holds it" (and a rule test where the
fault could come again elsewhere); the owner's asking is the yes. A one-line change the owner asked for in so many words
needs no ledger; it too is made in a worktree and merged.

Work that turns out not to be small stops, its ledger says `path: full, was small: <why>`, and the architect designs it, in
the worktree if there is one, on the copy that is live.

## The worktree

- **Cut it** from the main folder once the plan is committed, on the branch the ledger's `branch:` line names, then enter
  it: `git worktree add .claude/worktrees/<slug> -b <branch> main`, then EnterWorktree with that path. EnterWorktree alone
  cuts from the server's `main`, which lacks what the owner has not pushed. The session enters before it sends a worker,
  and no agent has a worktree of its own. Claude Code then refuses edits in the main folder.
- **One place holds a ledger:** `main`'s copy until the worktree is cut, the worktree's from then until the merge. A new
  ask in that time goes into the worktree's copy. `docs/STATUS.md` is changed on `main` only.
- **The main session commits there**, after each group's work and after the review; workers and the reviewer do not. The hook
  guards `main`'s copy of the ledger from the branch's first commit on.
- **Set `waiting` half way**, only the `status:` line and the owner's words change in `main`'s copy, and the worktree stays. To take it
  up again, `main`'s copy is first set `building` and moved back to Now, committed on `main`, where the hook counts it. Then `main`
  is brought into the worktree, and the work goes on in the worktree's copy.
- **A session that finds itself in another worktree** leaves it before it writes asks; if it cannot, it says so.
- **Two workers at once** in one worktree each get build output of their own (`-p:ArtifactsPath=...` under `artifacts/`),
  since they would lock each other's.
- **Before the review**, `main` is brought into the worktree (`git merge main`), so that what is reviewed is what lands.

## Commits and the merge

- **In the main folder a commit names its files:** `git add <file>` for a new one, then `git commit -F - -- <files>`, both in one
  command, so that nothing is left staged. That takes only those files, whatever another session has staged. `docs/STATUS.md` is one file for every session: change it and
  commit it in one go. If Git says the index is locked, wait and try again; the lock is never deleted.
- **Code reaches `main` only by merging its branch.** Never cherry-pick, revert, rebase, am or pull code in the main folder:
  Git runs no pre-commit hook for those.
- **Merging:** once the review has passed, the session asks the owner, and after the yes to that feature: ExitWorktree
  (keep), then `git merge --no-ff <branch>` in the main folder, one feature at a time. If `main` gained code since the
  review, it is brought into the worktree again first, and the build, the rule tests and the feature's own tests are run
  again. If Git refuses because another session has something staged, wait; never unstage it. If `docs/STATUS.md` conflicts, keep both
  sides' lines, `git add` it and end the merge with `git commit --no-edit`, naming no files. Pushing is the owner's alone.
- **Taking away:** `git worktree remove <path>`, then `git branch -d <branch>`, both without force. Git refuses the first
  while a file is uncommitted and the second while a commit is unmerged. If refused, it stays and the owner is told why.
- **`done` is set on `main`**, after the merge, in a documents commit with `docs/STATUS.md`.

## The crash check

Each new feature has one, for the feature as a whole. After the last worker, the main session starts Nibbles from the
worktree's build with a scratch `NIBBLES_HOME` and a scratch folder (Passenger's `run`), uses the feature, leaves it half
way, kills that one process by its id (never by name) and starts Nibbles again. Under **Crash check** it fills four lines,
each with its answer on the line: `Killed while:`, `Files and unsaved text:`, `Settings:`, `Left behind:`. A feature that
keeps, writes and starts nothing, or a fix, has one line instead: `None: <why>`. The reviewer checks what it says.

## Tests

| Who, when | What is run |
|---|---|
| A worker | The tests of what it changed |
| The reviewer, after `main` is in | The whole suite, once a feature: `pwsh scripts/test.ps1` |
| After mending | Only the tests of what was mended |
| A change of documents alone | The rule tests: `dotnet test Nibbles.slnx --filter "FullyQualifiedName~RulesTests&FullyQualifiedName!~Window"` |

A test that fails in the whole run is run alone once and written in `tests/FLAKES.md`. The whole suite on Linux is run by
CI, and in WSL before a release; for one feature only if it touches programs, paths, the terminal or ssh, and the reviewer
says which it was.

## What the hooks hold

- **Git's own pre-commit** (`.githooks/pre-commit`, set once a clone: `docs/working-agreement.md`): the main folder commits
  on `main` only; on `main` only documents (an `.md` outside `.claude/`, `src/` and `site/`), one ledger a commit, none
  whose live copy is on an unmerged branch (unless it is set `waiting`), and no third feature in `building` or `review`; on
  any other branch, no `docs/STATUS.md`. A merge being concluded passes.
- **Before a command** (`.claude/hooks/guard-git.ps1`): no push; no `--no-verify`; `core.hooksPath` is not set; no forced
  removal of a worktree or a branch; no commit at all until `core.hooksPath` is set.
- **Before an edit** (`.claude/hooks/guard-files.ps1`): in the main folder only documents and ignored files.
- **Stop:** in a worktree, its branch's ledger in `review` or `done` with an open item, or with an item ticked without
  evidence, stops the turn from ending; one in `building` makes the answer name its open items. Nothing is held in the main
  folder or for a subagent.
- **UserPromptSubmit:** each message is told which features are open and which is this session's, so a new ask goes into
  its ledger.

No hook can tell that a review was good or that the owner said yes: those are read from the ledger.
