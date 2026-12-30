# How work is run: main, worktrees, and fewer test runs

status: waiting
branch: docs/how-work-is-run

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-29) "At present we are having while making any feature we are having requirements refined, then a architect, and then the orchestrator spawns the agents and then the reviewer reviewes, this was going well earlier, but now if i start 2 tasks at ones they intervene with each other. So we need to make some changes."
- A2 (2026-12-29) "The requirement specification and designing part needed to be done in main branch and in the main folder. (main folder is intended to be at the main branch) and then the workers (the actual work) that will always be done in the worktrees, so something that the next task is analysing is not getting any surprises. Now in the reviewer analyses in the worktree only, when the task is complete the worktree's branch will be merged in the main and changes comes to it."
- A3 (2026-12-29) "also there is one more thing that the tests we are running are taking too much time, any change and there are two suits of the test series that we need to check. So now, most of the time is going into the test runs then in developmenet. we need to do something of it."
- A4 (2026-12-29) "lets wait till the two open things build up, then write the ledger, cover the workfliw, a two feature limit, a lighter path, a crash recovery check in every new feature (not every requirement)"
- A5 (2026-12-29) "do as recommended" (set this ledger `waiting` until the first real feature has shown its open items; it is merged and in use)

## Requirement

Approved by the owner: 2026-12-29 ("Approve it all. I'll take the proposed items and all four recommendations, then start the design")

Items marked *proposed* were the agent's, not the owner's words; the owner took them all.

**The main folder and the worktrees**

- [x] R1 The main folder stays on `main`. Asks, requirement, design and plan are written there and committed on `main`, a feature's own ledger and the documents only (A2) — evidence: HookRulesTests.The_main_folder_commits_on_main_and_one_ledger_at_a_time, docs/features/README.md, the Review
- [x] R2 Code and tests are never changed in the main folder: a commit on `main` that holds anything but documents is refused, saying what to do instead. A merge of a finished branch is let through (A2) — evidence: HookRulesTests.Only_documents_are_committed_on_main, HookRulesTests.Code_is_not_edited_in_the_main_folder
- [x] R3 Each feature is built in one worktree of its own, on one branch cut from `main` once its plan is committed. Its workers all work there (A2) — evidence: the first fix run this way (Audit)
- [x] R4 The reviewer reads, runs the tests and writes the Review in that worktree (A2) — evidence: the first fix run this way (Audit)
- [x] R5 When the review passes, the branch is merged into `main`, one feature at a time, and its worktree is taken away once nothing in it is left unmerged (A2, Q1) — evidence: HookRulesTests.A_worktree_goes_only_without_force, the first fix run this way (Audit)
- [x] R6 Two tasks at once do not hold each other up: a session's end is stopped only for the feature it works on, and a commit is judged by the branch of the folder it is made in, not the main folder's. A command that only has the word in its text is let through (A1) — evidence: HookRulesTests.A_session_is_held_for_its_own_feature_alone, HookRulesTests.A_word_in_a_text_is_not_a_command, HookRulesTests.Only_documents_are_committed_on_main
- [x] R7 *Proposed:* one place holds a ledger at a time. `main`'s copy until the building starts, the worktree's from then until the merge. `docs/STATUS.md` is changed on `main` only (A1) — evidence: HookRulesTests.A_ledger_and_the_status_page_have_one_place, the Review
- [x] R8 *Proposed:* a plan names the files it changes. Two features that change the same file are built one after the other, or the plan says why it is safe (A1) — evidence: ProcessRulesTests.Two_plans_that_change_one_file_say_why
- [ ] R9 *Proposed:* `main` is brought into the worktree before the review, so that what is reviewed is what lands (A2)

**No more than two features**

- [x] R10 At most two features are in `building` or `review` at once. A third is not started: the session says which two are open and what each waits for. Any number may be refined, designed or waiting (A4, Q2) — evidence: HookRulesTests.A_third_feature_is_not_started, docs/features/README.md, After the review (2)

**A lighter path**

- [x] R11 Small work takes a lighter path: the asks and a short requirement, the owner's yes, one worker in a worktree, one review, the merge. No architect and no groups. `docs/features/README.md` says what counts as small (A4, Q3) — evidence: the first fix run this way (Audit)
- [ ] R12 Work that turns out not to be small goes over to the full path, and the ledger says so (A4)

**The crash recovery check**

- [x] R13 Every new feature has one crash recovery check, for the feature as a whole and not for each requirement: Nibbles is killed while the feature is in use and started again, and the ledger says what became of the person's files, unsaved text and settings, and what was left behind. A feature that keeps, writes and starts nothing says so in one line instead (A4) — evidence: ProcessRulesTests.A_feature_is_not_done_without_its_crash_check
- [x] R14 The ledger's template has a place for that check, and a feature cannot be `done` while it is empty. Ledgers from before this are left as they are (A4) — evidence: ProcessRulesTests.A_feature_is_not_done_without_its_crash_check

**The tests**

- [x] R15 *Proposed:* a worker runs the tests of what it changed. The whole suite is run once a feature, at the review after R9, and again only for what the review's mending touched. A change of documents alone runs the rule tests alone (A3) — evidence: the first fix run this way (Audit)
- [x] R16 *Proposed:* one script runs the whole suite in parts at once, each part with folders of its own for pictures and data, and ends with one list of what failed. Every test runs in one part and only one (A3) — evidence: TestPartsTests.Every_class_is_in_one_part, TestPartsTests.A_run_fails_for_a_failed_a_missing_and_a_doubled_test, What B measured
- [ ] R17 *Proposed:* the whole suite on Linux is run by CI and before a release, not for each feature, unless the feature touches what differs there: programs, paths, the terminal, ssh (A3, Q4)

**The rules say the same everywhere**

- [x] R18 `CLAUDE.md`, `docs/working-agreement.md`, `docs/features/README.md`, the template, the three agents and the hooks all say the new way, and nothing of the old is left in them (A1, A2, A4) — evidence: ProcessRulesTests.The_rules_say_the_new_way, the Review, After the review (2 to 5)
- [x] R19 What a hook or a rule test can hold of the above is held by one, each tried on a case it must refuse and one it must let through (A1) — evidence: HookRulesTests, ProcessRulesTests, TestPartsTests, After the review (1)

Not in this: fixing the tests that fail now and then, and making a window test cheaper. Each is a piece of work of its own,
to come after this one.

## Questions

- Q1 Who merges a finished branch into `main`? Today the owner is given the commands. — recommendation: the session merges
  once the owner says yes to that feature; pushing stays the owner's alone — answer: as recommended (owner, 2026-12-29)
- Q2 Five features are in `review` now, so the limit is passed from the first day. — recommendation: those five are closed
  first, or set `waiting` by the owner; until then nothing new is built but this — answer: as recommended (owner, 2026-12-29)
- Q3 What counts as small? — recommendation: one worker can do it, it is built from parts that exist, and it touches none of
  these: how files are saved, passwords, servers, starting programs, what is kept on disk beyond a plain setting. By that, the
  background picture and corners options are small — answer: as recommended (owner, 2026-12-29)
- Q4 May Linux be left to CI for most features? CI runs only once `main` is pushed or a pull request is opened, so a fault
  there is found after the merge. — recommendation: yes — answer: as recommended (owner, 2026-12-29)

## What was found

Measured or read on 2026-12-29, for the design.

- The hooks read the main folder, also for a session in a worktree. So `stop-ledger.ps1` stopped a session over a feature it was
  not working on, and `guard-git.ps1` judges a commit in a worktree by the main folder's branch. With that on `main`, as R1
  has it, it refused the command that wrote this ledger, which only had the word "commit" in its text.
- `docs/STATUS.md` was changed by 61 commits on `main` from 2026-12-15, more than any other file.
- The window tests took 347 s in four parts at once beside the unit tests (1,084 tests, Debug); the unit tests took 117 s
  (871). A run's window tests share one UI thread, so more test threads in one run do not help. Alone, 27 bookmark tests took
  26 s and 19 Source Control tests 43 s, nearly all of it processor time.
- Parts at once share the pictures' folder, which has likely failed a test before (`tests/FLAKES.md`, `EditorTests.ReplaceAllIsOneStepToUndo`).

## Design

### Risks, and what is not met as written

- **One setting of Git is needed, and it is the owner's to make** (D1 below). A commit is judged by a hook of Git's own, not by
  reading the command. Git runs it only after `git config core.hooksPath .githooks`, once, in the main folder. It then judges
  the owner's own commits on `main` too; they can pass it with `--no-verify`, Claude cannot.
- **R3, R4, R5, R9, R15 and R17 are only partly held by a hook.** No script can tell that a review was good or that a person said
  yes. They are steps in the instructions, and what they leave in the ledger is looked at.
- **The guard stops mistakes and short cuts, not a will to get past it:** a script file that pushes is not seen, as today.
- **`docs/STATUS.md` is one file for all sessions in the main folder.** A commit of it takes every line changed in it, also another
  session's. It is changed and committed in one go, and that is accepted.
- **CI sees a fault on Linux, or between two features, only after the merge** (Q4, accepted).
- **Four parts may not be quicker by much.** The unit tests take one of the four places, to stay at the number the machine
  bears. The time is measured before R16 is ticked; fewer flakes count as much as minutes.

To be checked by the worker first, with a hook that only writes its input to the scratchpad:
- `cwd` in the hook's input is the worktree after EnterWorktree, and the new folder after `cd` (Claude Code's documents say so).
- `agent_id` is there for a subagent, and Stop does not run for one (the documents only imply it).
- Which copy of `settings.json` a session in a worktree reads. By the documents a desktop session reads the main folder's, and some
  others the worktree's. The scripts work in both: they ask Git for the main folder and never take it from their own place.

### Who does what, and where

| Step | Who | Folder | Ledger |
|---|---|---|---|
| Asks, requirement, approval | main session, owner | main folder, on `main` | `refining`, `approved` |
| Design | architect | main folder | `approved` |
| Plan, with its `Files:` | main session | main folder | `building`, in the plan's commit on `main` |
| Cut the worktree | main session | from the main folder | `main`'s copy is now left alone |
| Build | workers, one a group | the worktree | `building`, the worktree's copy |
| Crash check | main session | the worktree | the worktree's copy |
| Bring `main` in, then review | main session, then reviewer | the worktree | `review`, the worktree's copy |
| The owner's yes, merge | owner, then main session | main folder | comes to `main` with the merge |
| Close | main session | main folder | `done`, in a documents commit with `docs/STATUS.md` |

- **Cutting:** `git worktree add .claude/worktrees/<slug> -b <branch> main`, then EnterWorktree with that path. EnterWorktree alone
  cuts from the server's `main`, which lacks a plan the owner has not pushed. Subagents start in the session's folder, so the
  session enters the worktree before it sends a worker; no agent has a worktree of its own.
- **Inside the worktree** Claude Code itself refuses edits in the main folder. A new ask goes into the worktree's copy.
- **Merging:** ExitWorktree (keep), `git merge --no-ff <branch>` in the main folder, one feature at a time. If `main` gained code
  since the review, it is brought in again first, and the build, the rule tests and the feature's own tests are run again.
- **Taking away:** `git worktree remove <path>`, then `git branch -d <branch>`, both without force. Git refuses the first while a file
  is uncommitted and the second while a commit is unmerged. If refused, it stays and the owner is told why. The old
  worktrees under `.claude/worktrees` are not touched by this work.
- **`done` is set on `main`, after the merge**, since the rule test wants a done ledger out of Now, and Now is changed on `main` only.
- **A session that finds itself in some other worktree** leaves it before it writes asks; if it cannot, it says so.
- **Commits in the main folder name their files:** `git add <file>` for a new one, then `git commit -F - -- <files>`. That takes only those
  files, whatever another session has staged. If Git says the index is locked, wait and try again; the lock is never deleted.

### The hooks

**`.githooks/pre-commit`** (new, `sh`, always LF by `.gitattributes`). Git runs it in the repository the commit is really made in, with the
files it really holds, so `git -C`, `cd`, `-a`, several commands and either shell make no difference. In order:
1. A merge being concluded passes. A merge without conflict never runs this hook.
2. In the main folder on any branch but `main`: refused (R1).
3. On `main`: a file that is not a document is refused, with "cut a worktree" as what to do (R2). A document is an `.md` file outside
   `.claude/`, `src/` and `site/`.
4. On `main`: more than one ledger in a commit is refused (R1). This also catches another session's staged ledger.
5. On `main`: a ledger in `building` or `review` whose branch has commits `main` lacks is refused, as its live copy is in the
   worktree, unless it is being set `waiting` (R7).
6. On `main`: refused if more than two ledgers would be `building` or `review` and that is more than before the commit (R10). It names
   those open. Today's five can so be closed one by one.
7. On another branch: `docs/STATUS.md` is refused (R7).

The limit needs no look into worktrees: `main`'s copy says `building` from the plan's commit until the feature is closed.

**`guard-git.ps1`** no longer judges a commit's branch. It refuses:
- `push` as Git's subcommand, after any options, so `git stash push` and `git add docs/push.md` pass;
- `--no-verify`, and its short form `-n` on a commit;
- setting `core.hooksPath` in any way; `git worktree remove` with force; `git branch -D`;
- any commit while the main folder's `core.hooksPath` is not `.githooks`, giving the owner's command. Without this a machine not set up
  would have no guard at all. A commit in another repository, such as a test's, is refused then too.

What is only text is taken out first: the body of a here-document or here-string, and a quoted string with a space in it. It
is kept, and so judged, where it could run: when a shell or interpreter is named outside it (`bash`, `sh`, `pwsh`, `powershell`, `python`,
`py`, `eval`, `iex`, `xargs`, `ssh`), or when it can hold a substitution (`$(` or a backtick, not in single quotes). In doubt it refuses, and says
to put the text in a file. A quoted path to `git.exe` counts as `git`.

**`guard-files.ps1`** (new; before Edit, Write and NotebookEdit): refuses a file in the main folder that is not a document (R2). It lets
through whatever is outside it, under `.claude/worktrees`, or ignored by Git. It stops the surprise before the commit does.

**`stop-ledger.ps1`** (R6): the session's feature is the ledger whose `branch:`, its first word, is the branch of the folder in `cwd`, read
from that worktree's copy. No state file. So: in the main folder, or outside the repository, it holds nothing; a session that
moves to another worktree is held for that one; a subagent (`agent_id`) is never held.

**`prompt-ledger.ps1`**: names the open features from the main folder's copies. For those in `building` or `review` it reads the live copy from
the worktree on that branch (one `git worktree list`), and it says which one is this session's.

### Small work, and the crash check

**Small** is all three: one worker can do it; it is built from parts that exist; it touches none of these: how files are
saved, passwords, servers, starting programs, what is kept on disk beyond a plain setting. If one is in doubt, it is not
small. The ledger has the line `path: small` (or `full`). Its steps are the table's without the design, and a plan of one `Files:` line.
A fix is small work whose requirement is that the fault is gone and a test holds it; as today, the owner's asking is
the yes. If it turns out not to be small, work stops, `path:` becomes `full` with a line saying why, and the architect designs it
in the worktree, on the copy that is live.

**Crash check** is a section of the template between Plan and Review, run once by the main session, after the last worker and
before the review; the reviewer checks what it says. Nibbles is started from the worktree's build with a scratch
`NIBBLES_HOME` and a scratch folder, through Passenger's `run`. The feature is used and left half way, that one process is killed by
its id (never by name), and Nibbles is started again. The section has four lines to fill: `Killed while:`, `Files and unsaved text:`,
`Settings:`, `Left behind:`. Otherwise it has one: `None: <why>`, for a feature that keeps, writes and starts nothing, or for a fix.

### The tests

- **Worker:** the tests of what it changed. **Reviewer:** `scripts/test.ps1` once, after `main` is in. **After mending:** only the tests of
  what was mended. **Documents alone:** `--filter "FullyQualifiedName~RulesTests&FullyQualifiedName!~Window"`.
- A test that fails in the whole run is run alone once and written in `tests/FLAKES.md`, as now.
- **Linux:** CI, and before a release in WSL too. For one feature only if it touches programs, paths, the terminal or ssh; the
  reviewer says which it was.

**`scripts/test.ps1`** (`-Configuration`, Debug by default):
1. Builds once, then lists the tests of both projects.
2. Deals whole classes: the unit tests are one part, and the classes of `Nibbles.Tests` go into three more, the largest first into the
   part with the fewest tests. It works from the listing, so a new class is dealt with no one adding it.
3. Runs the four at once. On Linux the `Window.Server*` classes, `RealServerTests` and `SudoServerTests` are a part of their own, run
   after the others have ended, because of the hang in `tests/FLAKES.md`.
4. Gives each part `artifacts/tests/<part>` for its log, results and pictures. `Rig.Shot` writes where `NIBBLES_SHOTS` says, else where
   it does today; at the end the pictures are gathered into today's `shots` folder, so the reviewer looks in one place.
   `Headless.cs` already gives each process its own `NIBBLES_HOME`.
5. Has the test runner end a part whose test is silent for 5 minutes and name that test (`--blame-hang`, no dump). A part over 20
   minutes is ended by the process the script started, with its children. It ends nothing else, and nothing by name.
6. Proves the run: every listed method has a result in exactly one part, and there are at least as many results as listed tests.
   They are compared by method because some theories list one row and run many.
7. Ends with one list: failed tests with their first line, parts that crashed or hung with the test that was running,
   tests that did not run. Then the counts, the skipped ones and the time. Any of these but a skip makes it fail.

Two switches do no run, for its tests: `-Deal <listing>` prints the parts, `-Check <folder>` judges results already there.
CI and Release keep `dotnet test Nibbles.slnx`: their machines have few processors, and a second way of running guards the script.

### R item → proof

Hook tests are in a new `HookRulesTests`: a scratch repository with a `main`, a worktree and the real scripts. "No" is the case refused,
"yes" the one let through.

| R | Proof |
|---|---|
| R1 | `HookRulesTests.The_main_folder_commits_on_main_and_one_ledger_at_a_time`. No: another branch there; two ledgers. Yes: one ledger and `docs/STATUS.md`; one ledger by path while another is staged |
| R2 | `HookRulesTests.Only_documents_are_committed_on_main`. No: a `.cs`, an agent's `.md`, `commit -a`, `git -C`. Yes: an `.md`; a merge with code, clean and after a conflict. `HookRulesTests.Code_is_not_edited_in_the_main_folder`. No: `src/a.cs` there. Yes: the same in a worktree; a document; an ignored file |
| R3 | `ProcessRulesTests.The_agents_work_in_the_folder_they_are_given`: no agent has `isolation:`, and each says which folder it works in. The review checks the cut |
| R4 | The same test, for the reviewer; the Review names its folder and commit |
| R5 | `HookRulesTests.A_worktree_goes_only_without_force`. No: remove with force, `branch -D`. Yes: both plain, and Git itself refusing an uncommitted file and an unmerged branch. The owner's yes is in the Audit |
| R6 | `HookRulesTests.A_session_is_held_for_its_own_feature_alone`. No: `cwd` in the worktree of a `review` ledger with an open item. Yes: the same from the main folder, from another worktree, for a subagent. `HookRulesTests.A_word_in_a_text_is_not_a_command`. No: `git -C x push`, `cd x && git push`, `bash` fed a push, `"$(git push)"`. Yes: the words in a here-document, in a message, in `git stash push` |
| R7 | `HookRulesTests.A_ledger_and_the_status_page_have_one_place`. No: `docs/STATUS.md` on a branch; on `main` a ledger being built. Yes: `docs/STATUS.md` on `main`; that ledger once merged, or set `waiting` |
| R8 | `ProcessRulesTests.Two_plans_that_change_one_file_say_why`. No: two open ledgers with one file in `Files:`. Yes: the same with `Shared: <file>: <why>`; other files |
| R9 | The Review's first line names the `main` commit it holds; the reviewer stops if `main` is not in. Looked at, not held |
| R10 | `HookRulesTests.A_third_feature_is_not_started`. No: a third set to `building`. Yes: the second; a third `refining`; five open going to four |
| R11, R12 | `ProcessRulesTests.A_ledger_says_its_path_and_a_changed_one_why`. No: no `path:`; `full` after `small` without a why. Yes: each written whole. The first small feature is run by it and noted in its Audit |
| R13, R14 | `ProcessRulesTests.A_feature_is_not_done_without_its_crash_check`. No: `done` with the section missing, empty or half filled. Yes: four lines filled; `None: <why>`; an older ledger |
| R15, R17 | `ProcessRulesTests.The_rules_say_the_new_way`; the first feature's Review says what was run |
| R16 | `TestPartsTests.Every_class_is_in_one_part` (a new class; Linux's own part) and `TestPartsTests.A_run_fails_for_a_failed_a_missing_and_a_doubled_test` (yes: all there once). Once by hand, with a throwaway test: a hang and a crash. One whole run with its time |
| R18 | `ProcessRulesTests.The_rules_say_the_new_way`: sentences of the old way are in none of the files. The reviewer reads them all against R1 to R17 |
| R19 | The tests above. `HookRulesTests.The_hook_can_run`: LF, and executable in Git's index (Linux skips it otherwise). `HookRulesTests.Commits_wait_until_the_hook_is_set`. No: a commit without the setting. Yes: with it |

The new ledger rules (R8, R11 to R14) hold for ledgers dated after 2026-12-29, by the file's name. The tests judge written examples, so both
cases are always tried.

### Files, in groups that share none

- **A, the hooks:** `.githooks/pre-commit`, `.gitattributes`, `.claude/settings.json`, `.claude/hooks/*.ps1`, `tests/Nibbles.Tests/HookRulesTests.cs`, and
  `tests/Nibbles.Tests/Scripts.cs` (finding and running `pwsh`, `git` and a script, taken from `ProcessRulesTests`, for all three test classes).
- **B, the test script:** `scripts/test.ps1`, `tests/Nibbles.Tests/Window/Rig.cs`, `tests/Nibbles.Tests/TestPartsTests.cs`.
- **C, the words:** `CLAUDE.md`, `docs/working-agreement.md`, `docs/features/README.md`, `docs/features/_template.md`, `docs/engineering-rules.md`,
  `.claude/agents/*.md`, `tests/Nibbles.Tests/ProcessRulesTests.cs` (its two hook tests go, as A has them).

A goes first, as B and C use `Scripts.cs`; then B and C at once. Files are changed with Edit and Write, which keep each file's line ends.

### How this lands

Today's guard refuses every commit by Claude while the main folder is on `main`, and that is not gone round.
1. The workers leave their changes uncommitted in this worktree. After A, and again after B and C, the session gives the owner the
   commands to commit them here, the first with `git update-index --chmod=+x .githooks/pre-commit`.
2. The owner's commands bring `main` in; the reviewer reviews here; the owner commits the Review.
3. The owner merges in the main folder, then runs `git config core.hooksPath .githooks`. Until then the new guard refuses commits, saying so.
4. In a new session, each hook is tried once for real, one case refused and one let through. That session closes this ledger on
   `main`, which is the new way's first commit.
5. The five features in `review` are closed or set `waiting`, one commit each. Only then is anything new built (Q2).

This ledger lived on its branch from the start, the old way; it is the last to do so.

### Open points for the owner

- D1 May commits be judged by Git's own hook, with that one setting? — recommendation: yes. Reading the command's text, as today,
  is what refused this ledger, and it cannot tell for certain where a commit lands or what it holds. — answer: yes (owner, 2026-12-29)
- D2 Does a fix count toward the two? R10 says features, and a ledger does not tell them apart. — recommendation: yes, all count; for an
  urgent fix the owner sets one of the two `waiting`. — answer: yes (owner, 2026-12-29)

## Plan

The design and its D1 and D2 approved by the owner, 2026-12-29. One worker a group, all in this worktree; the files of each group are
in the Design, and no file is in two. No worker commits, and none sets `core.hooksPath` outside a scratch repository: worktrees
share the main folder's Git settings.

1. **A, the hooks** (R1, R2, R5, R6, R7, R10, R19).
   1. Settle the three facts the Design lists from Claude Code's documents. What they do not say is written here as not known, the
      scripts are made to hold either way, and step 5 tries it for real.
   2. `Scripts.cs`, taken out of `ProcessRulesTests` (which A changes for that alone, before C has the file).
   3. `.githooks/pre-commit` and `.gitattributes`; `guard-git.ps1`; `guard-files.ps1`; `stop-ledger.ps1`, `prompt-ledger.ps1` and
      `Ledgers.ps1`; `settings.json`.
   4. `HookRulesTests`, with the refused and the allowed case of each rule. The old hook tests in `ProcessRulesTests` go in the same step.
2. **B, the test script** (R16), once A is checked: `scripts/test.ps1`, `Rig.cs`, `TestPartsTests`. One whole run, timed.
3. **C, the words** (R3, R4, R8, R9, R11 to R15, R17, R18), beside B: the documents, the template, the agents, `ProcessRulesTests`.
4. **Review** here, after the owner has committed the work and brought `main` in.
5. **Landing**, as the Design says: the owner merges and makes the setting; a new session tries each hook for real.
6. **The picture ledger's move**, which the Design missed: `docs/features/2026-12-29-background-picture-switch.md` was begun on a branch of its
   own. That branch holds documents only, so it is merged into `main` once this has landed, its line in `docs/STATUS.md` kept beside the others;
   the ledger gets `path: small`; its worktree and branch are taken away without force. It is then refined and approved on
   `main`, and gets a new worktree when it is built.
7. **The five in `review`** are closed or set `waiting` by the owner, before anything new is built.

### What A settled

Read on 2026-12-29 from https://code.claude.com/docs/en/hooks and /worktrees; no other session was started to try them.

- `cwd`: as the Design says. It is the worktree's root after entering one and the new folder after `cd`, while
  `$CLAUDE_PROJECT_DIR` stays where the session started.
- `agent_id` is in the input of a hook that fires in a subagent, and the end of a subagent is its own event, `SubagentStop`.
  That `Stop` of `settings.json` never runs for one is not said outright: `stop-ledger.ps1` lets `agent_id` go either way.
- `settings.json`: a desktop session in its own worktree reads the main folder's; some (SSH on a subfolder) the worktree's.
  Which one is read after EnterWorktree under `.claude/worktrees/` is **not known**. The scripts hold either way: they ask
  Git for the main folder. Until this is merged, a session that reads the main folder's has no `guard-files.ps1`.

### What B measured

2026-12-29, Windows, Debug, `scripts/test.ps1`, the whole run with build and listing. The earlier figure was 347 s (window
tests in four parts beside the unit tests, fewer tests then).

- Before, three window parts and the unit tests at once: **432 s**; parts of 403 or 404 tests took 177 to 419 s (another
  session was working on the machine).
- After, nine window parts from a queue: **351 s**, 2,174 passed, 60 skipped, none failed; unit 146 s, window parts 12 to
  255 s (no one else was working in the worktree).

The Design's "three more parts" became a queue of nine: parts of one count differ by more than twice in time, so the slowest
decided the run. No more than four run at once, the next starting as one ends: the unit tests first, then the parts with the
most window tests. No table of times is kept. One run of each, not on a machine equally busy.

Tried by hand with the script as it is, on a small tree of throwaway tests: a hung test (`unit hung; running ...`), a host
ended by `Environment.Exit` (`window1 crashed; running ...`) and a part over `-PartMinutes 1` (`unit was ended for taking
too long`, no process left). Each failed the run, listed what did not run, and no dump was written. The runner writes a
405 MB dump of a hung test in spite of "no dump" when it is given the built library, so the parts are run by their project.
Not tried: a whole run on Linux (`-Deal` and `-Check` only).

## Review

2026-12-29, in the worktree `.claude/worktrees/how-work-is-run`: staged on `main`'s f416a39, tree 2187efc, not committed yet.

**Verdict: pass with findings.** Two must be mended before the merge (1, 2); both are small.

**Tests.** `pwsh scripts/test.ps1`, once: 2,174 passed, none failed, 60 skipped, of 2,234 listed, 331 s. Nothing for
`tests/FLAKES.md`. Linux was needed (hooks, paths, programs): `HookRulesTests`, `ProcessRulesTests` and `TestPartsTests` in a
copy in WSL, 26 passed. The hook and the guard were also tried in scratch repositories, about 55 cases each.

**Must be mended before the merge**

1. `scripts/test.ps1:244-249`: **it can say "Passed" with a whole project not run.** `dotnet test <dll> --list-tests` ends with 0
   when it fails: tried on a copy of the unit tests with `Nibbles.Core.dll` gone, and with a host that could not start; both listed
   0 tests with exit code 0. The script stops only when *both* projects list nothing. The real results judged with the window
   project left out of the list: "Passed: 1013 passed, 0 failed", exit 0. R16 is unticked for this. Mend: fail when either project
   lists no test, and when a listing holds `Exception discovering tests` or anything on its error output (a project may list only
   some); with a case in `TestPartsTests`.
2. `docs/features/README.md:73-74`: **taking up a `waiting` feature leaves `main`'s copy `waiting`**, so R10 fails. Tried: b set `waiting`,
   two others begun, b taken up as written: three are being built and no hook says so. It also takes `waiting` into the worktree's copy.
   Mend: "set it `building` on `main` first, with its line in `docs/STATUS.md` (the hook counts it there), then bring `main` in".

**Should be mended**

3. `.claude/agents/reviewer.md:11-13`: the reviewer stops unless all of `main` is in. Any session's documents commit after `main` was
   brought in makes that fail (tried), and those are frequent; so two tasks still hold each other up (A1). Mend: stop only when
   `git diff --name-only HEAD...main` names something other than documents.
4. `docs/features/README.md:82-90`: two steps in the main folder are left to guess. (a) Git refuses the merge of A while another session's new
   ledger is staged (tried); say: add and commit in one command, and if a merge is refused for another's file, wait, never
   unstage it. (b) A merge with a conflict cannot be concluded by naming files ("cannot do a partial commit during a
   merge"); say: `git commit --no-edit`. This comes at once: `feature/background-picture-switch` conflicts with `main` in
   `docs/STATUS.md`. Concluded that way, the hook lets it through.
5. `docs/features/README.md:19,43-45`: nothing says to run the rule tests before the plan's commit, so two plans with one file are found
   only when some worktree next runs them, after building has begun. Mend: say it in step 5.
6. `.claude/hooks/guard-git.ps1`: **much simpler would do.** A trial of about 25 lines (take out here-documents, quoted texts and comments
   unless an interpreter is named, then eight patterns) gave the wanted answer on 99 of 104 of `HookRulesTests`' own examples. Lost:
   `git subtree push`, `core.hooksPath ""`, a quoted path to `bash.exe`; wrongly refused: two PowerShell texts. The reader
   has gaps of its own: `py -c` or `node -e` with a push, `Start-Process git -ArgumentList "push origin main"`. Recommended: the short one, and a
   `.githooks/pre-push` that refuses when `CLAUDECODE` is set (it is, in this session), which judges the push itself however it was written.
   To check first: that the owner's own terminal does not have it. The reader is tested and works, so this can be its own small piece of work.

**May wait**

7. The guard wrongly refuses `echo git push`, `grep -e git -e push`, and a commit message with those words when the same command also runs
   `pwsh` or `py`. Its answer says what to do. A 3,000-line script fed to `py` took it 5.8 s, of the hook's 30; others 0.6 to 1.3 s.
8. Known holes, tried: cherry-pick, revert and fast-forward bring code onto `main` unjudged. `README.md:85` forbids them and merges are
   `--no-ff`: enough for now. A main folder switched to a branch without `.githooks` commits anything; this ends as the old branches go,
   and an absolute path would not mend it. A merge being concluded takes any code added by hand.
9. `rm -rf <worktree> && git worktree prune` passes the guard; a sentence at `README.md:91` would do.
10. `.githooks/pre-commit`: `status: Building` is not counted (the rule test catches it later); renaming a ledger counts as two and is refused;
    line 23's `|| refuse` sees only `tr`'s result, never Git's.
11. `ProcessRulesTests.cs:149`: a `Files:` list that goes on to a second line is read only to the end of the first.
12. `scripts/test.ps1:310`: the `shots` folder is not emptied, so a picture no test makes any more looks like this run's. A part whose
    tests are all skipped still passes, with the skips listed.
13. `CLAUDE.md:100` names only `dotnet test Nibbles.slnx` for the whole suite; name the script beside it.

**The walk.** One full feature, a second at once, closing, a branch that is gone or was never there, and `waiting` all go through
the hooks as the README says, but for 2, 3 and 4. The five in `review` have nothing unmerged, so the hook lets each be closed.

**Each item**

- Holds: R1, R2 (but for 8), R6, R8 (see 5), R13, R14, and R7 (`HookRulesTests.A_ledger_and_the_status_page_have_one_place`).
- In part: R10 (2), R16 (1), R9 (3), R5 (the guard and Git's refusals hold; 4), R18 (nothing old found in the files it names; 2 to 5
  are what is missing or wrong), R19 (what is held has both cases; the listing in 1 has none).
- Written and held as far as words can be; shown only by the first real feature: R3, R4, R11, R12, R15, R17.

No private name, path or email was found in the diff.

**Not checked:** the hooks inside a real Claude Code session (landing, step 4), and which `settings.json` is read after EnterWorktree;
EnterWorktree and ExitWorktree themselves; a whole run on Linux; a build started in the worktree while the script runs; a hang or
crash in the script (the builder's word); two workers with `-p:ArtifactsPath`.

### After the review

2026-12-29, by the main session; the findings by their numbers.

- **1. Mended:** the script fails when either project lists no test, when the runner says it could not read one, and when it writes anything
  on its error output. Held by `TestPartsTests.A_run_fails_for_a_failed_a_missing_and_a_doubled_test`. Tried on a real build: both
  projects list (1,024 and 1,210 rows) with nothing on the error output, and a copy without `Nibbles.Core.dll`, which the runner ends
  with 0, is refused. The last whole run's results, judged again by the mended script, pass. The whole suite was not run again.
- **2, 4, 5. Mended** in `docs/features/README.md`: a `waiting` feature is set `building` on `main` before it is taken up; adding and committing are
  one command; what to do when a merge is refused or conflicts; `ProcessRulesTests` is run before the plan's commit.
- **3. Mended** in the reviewer's instructions: documents that `main` gained do not stop a review.
- **6. Left**, as small work of its own after the merge: a short guard and a `pre-push` hook, for the owner to approve.
- **13. Mended** in `CLAUDE.md`. **11:** the README says that a long list is several `Files:` lines.
- **7 to 10 and 12. Left:** none lets a fault through that the commit's hook or the review would not see, but for a forced
  deletion of a worktree's folder (9), which no instruction asks for.

## Audit

### The hooks, tried for real (landing, step 4)

2026-12-29, in a new Claude Code desktop session on Windows, after the merge (74125e4) and with `core.hooksPath` set.

| Hook | Refused | Let through |
|---|---|---|
| `guard-git.ps1` | `git push --dry-run` to a remote that does not exist: from Bash, from PowerShell, and from Bash after EnterWorktree | the same words in a here-document |
| `guard-files.ps1` | Write of a new file in `src/` of the main folder | the same in this feature's worktree, then deleted; this ledger on `main` |
| `.githooks/pre-commit` | a commit on `main` with a file in `src/`, from a scratch index; `HEAD` did not move | the commit of this entry, on `main` |
| `stop-ledger.ps1` | the end of a turn in this feature's worktree: it named this ledger and its eight open items | not tried on its own: the turn that ended next was the second stop, which always goes through |
| `prompt-ledger.ps1` | refuses nothing | the owner's message came with the open features, this one's live copy placed in its worktree |

EnterWorktree and ExitWorktree (keep) worked on a worktree that was there already, and the hooks went on working after both.

**Not checked:** which `settings.json` is read after EnterWorktree (the two are the same now, so it cannot be told); a subagent's
end; the mark "this session's" on a message sent from a worktree (seen since, below); each hook's other rules, which `HookRulesTests` holds.

**Found after it:** `prompt-ledger.ps1` calls a worktree's copy live after its branch is merged. The editor's one (`editor-ux`) was older
than `main`'s and lacked its last ask. It should read `main`'s copy once the branch has nothing unmerged, as the pre-commit hook does.

### The first fix run this way

2026-12-30: [Paste makes a deleted folder again](2026-12-29-paste-gone-folder.md), on the small path from its ledger on `main` to its merge (6f0fc01).

- **R3, R4, R5, R11:** one worktree cut after the plan's commit, one worker and one reviewer in it, no architect; merged on the owner's yes, then
  taken away without force. The mending of the review's findings was looked at by the same reviewer, a second time.
- **R15:** the worker ran the tests of what it changed, the reviewer the whole suite once, and after the mending only what it touched was run.
- **The hooks held it:** `Stop` made the answer name the open item while it was being built, and later found evidence written on an item's
  second line. The prompt said "this session's" in the worktree, which the trial above had not checked.
- **Learned:** an item's ask and evidence stand on its first line, which is all the hook and the rule test read; the template does not say
  so. Windows kept the emptied worktree folder a while after Git had let it go, held by some process.

Both faults, the hook's and the template's, are mended: [the message hook names the right copy](2026-12-30-live-ledger-copy.md), 2026-12-30.

Still open, and why this is not `done`: R9 (`main` had gained nothing, so there was nothing to bring in), R12 (nothing small has turned out
larger) and R17 (no run of CI or a release since).
