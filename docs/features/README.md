# How a piece of work is run

Every request from the owner is either a **fix** (a fault, small and clear) or a **feature** (anything new, or anything
with more than one ask). Both are kept in a ledger, one file a feature: `docs/features/<yyyy-mm-dd>-<slug>.md`, made from
`_template.md`. The ledger is how nothing the owner said is lost, and how the work is audited later.

## The steps of a feature

| Step | Who | What comes out | Ledger `status:` |
|---|---|---|---|
| 1. Intake | main session | Each ask, in the owner's words, under **Asks** (A1, A2, ...) | `refining` |
| 2. Refinement | main session, with the owner | Each ask cut into small, testable items under **Requirement** (R1, R2, ...), each naming the ask it serves; every open question put to the owner at once, with a recommendation | `refining` |
| 3. Approval | the owner | "Approved" with the date under **Requirement**. Nothing is designed before it | `approved` |
| 4. Design | `architect` (Opus) | **Design**: how it works, what is reused from `Nibbles.Ui` / Core, what shared part is made first, how each R item is shown to work (test, picture) | `approved` |
| 5. Plan | main session (orchestrator) | **Plan**: file-level steps, grouped so that no two workers touch one file | `building` |
| 6. Build | `worker` (Sonnet), one per group | Code, tests, pictures; R items ticked with evidence | `building` |
| 7. Review | `reviewer` (Opus) | **Review**: each R item checked against the owner's words, the rule tests run, the diff read for the standards | `review` |
| 8. Close | main session | **Audit**: commits, what was checked, what was not; taken out of Now in `docs/STATUS.md` | `done` |

A feature the owner sets aside is `waiting`, with their words as an ask, and is linked in the Backlog of `docs/STATUS.md`; its
ledger goes to `main`, so that it is not lost on a branch. Every other open ledger is linked in Now. A rule test holds both.

- A new ask in the middle of a feature is added under **Asks** (never edited in place), refined into new R items, and
  approved by the owner before it is built. Asks are only ever added.
- An item is ticked only with evidence: `- [x] R3 ... — evidence: UntitledTests.Closing_the_window_asks_nothing`. A
  picture, a commit or "checked by the owner" counts; "should work" does not.
- An item that is let go is struck, with the owner's word for it: `- [x] ~~R4 ...~~ — dropped: owner, 2026-12-09`.
- The reviewer checks against **Asks** and **Requirement**, not against the design: a design that missed an ask is
  the reviewer's finding.

## A fix

A fix skips steps 2 to 5: the main session writes one ledger with the fault as A1 and "R1 it no longer happens, and a
test holds it" (and a rule test where the fault could come again elsewhere), fixes it or has a worker fix it, and the
reviewer checks it. A one-line change the owner asked for in so many words needs no ledger.

## What the hooks hold (`.claude/settings.json`, `.claude/hooks/`)

- **Stop:** a feature in `review` or `done` with an open item, or an item ticked without evidence, stops the turn
  from ending; a feature in `building` with open items makes the answer name them.
- **UserPromptSubmit:** each message is told which features are open, so a new ask goes into its ledger.
- **Bash:** no `git push` (the owner pushes), no commit on `main` (work on a branch), no `--no-verify`.
