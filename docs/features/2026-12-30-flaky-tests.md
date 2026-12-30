# Tests that fail now and then, and a first line left half coloured

status: review
path: small
branch: fix/flaky-tests

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-30) "check for the flaky test cases and check if we can fix them"
- A2 (2026-12-30) "Fix them all", with "One ledger and worktree: the highlighter, the test changes, then FLAKES.md", in answer to a report of
  the causes below

## Requirement

A fix: the owner's asking is the yes (`README.md`, The small path).

- [x] R1 A line whose reading was cut short by the clock is read again, so a slow moment or a cold start leaves no line half coloured (A2) — evidence: ColouringTests.ALineCutShortAtASlowMomentIsReadAgain, which fails without the fix
- [x] R2 A window test starts though another thread took Avalonia's UI thread between two tests (A2) — evidence: HeadlessTests.A_test_starts_though_another_thread_became_the_UI_thread_as_it_was_set_up, which fails without the fix, and A_test_that_fails_by_itself_is_not_run_again
- [x] R3 The hover card's test does not depend on how fast the pointer's steps are run (A2) — evidence: EditorTests.TheCardStaysWhileThePointerGoesToItAndGoesWhenItLeaves crosses to the card without waiting; what it lost by was measured (Design)
- [x] R4 The waits for Git and for a language server allow for a loaded machine, and so does the masking test's limit (A2) — evidence: `Headless.Until` and `Fake.Until` wait 60 s, the masking test's limit is 60 s; under load, below
- [x] R5 A session file held by another program for a moment does not fail a test that opens the window again; one held on says why (A2) — evidence: HeadlessTests.A_session_file_held_as_the_window_closes_is_saved_once_it_is_let_go, which fails without the fix with the words of the row
- [x] R6 `LifelineTests` says what was there when it fails, and leaves nothing running (A2) — evidence: LifelineTests: its messages and `Dispose`, by reading; why it failed once is still not known
- [x] R7 The crumbs' test clicks only once the crumb can be clicked (A2) — evidence: PathCrumbsTests.A_click_on_the_empty_end_puts_a_field_with_the_current_path_in_the_crumbs_place
- [x] R8 The Linux server tests that hung are run in parts at once again, and what was seen is written down (A2) — evidence: the four parts twice on Linux at 69ef472, 1502 passed, none hung; before the fix 1 of 2 hung; HeadlessTests.Files_left_are_searched_past_a_pipe_no_one_writes_to
- [x] R9 `tests/FLAKES.md` says of each open row what was found and what was mended (A2) — evidence: tests/FLAKES.md

## Questions

None.

## Design

None: the small path. What was found on 2026-12-30, in a copy outside the repository with probes in it:

- **Colouring, a fault of Nibbles.** `GrammarHighlighter` gives TextMate 100 ms by the clock for a line and keeps what came of it as read. With
  the limit at 1 ms the test fails as it did in its rows, colours missing. The first line read after a start took 306 to 649 ms in five runs.
- **"A different thread owns it".** Avalonia's headless session clears its UI thread between tests, and the first thread to ask for
  `Dispatcher.UIThread` becomes it (12.2.0, `Dispatcher.ThreadStorage.cs`). The folder watcher asks from a thread of its own. With a thread that did
  so on purpose, 1 of 60 empty tests failed with that message, before its own code; without, 0 of 60.
- **The hover card** goes 300 ms after the pointer leaves the word. The test crosses to the card in steps, each waited for: kept at
  100 ms a step, gone at 150 ms.
- **The Linux server tests that hung** (found while building, 1 run of 2): `ServerSudoTests.The_password_is_in_no_file_log_or_crash_log` reads
  every new file of the temp folder. There each .NET process on Linux keeps its debugger's named pipes, and reading a pipe no one writes to
  waits for ever. One is new enough only where another .NET process has just started, as parts run at once do.
- **The others** were not made to fail, with four test processes at once: the two of Git 3 times each, the server's 3, `BookmarkTests` 5,
  `PathCrumbsTests` 5, `KnownSecretsTests` and `LifelineTests` 11. What is done for them follows from their messages and from reading.

## Plan

One group, in `.claude/worktrees/flaky-tests`:

1. `GrammarHighlighter` reads a line that took its limit once more. A test gives it a grammar that stalls once.
2. `Headless.Run` starts again when the platform's setting up failed before the test's own code ran; a wait is 60 s, not 20.
3. The hover, crumbs, masking and lifeline tests, and `Rig.Reopen`.
4. The probes again under load, on Windows and Linux; then `tests/FLAKES.md` and `CHANGELOG.md`.

Files: src/Nibbles.Editor/Colouring/GrammarHighlighter.cs, src/Nibbles.Editor/Nibbles.Editor.csproj, CHANGELOG.md, tests/FLAKES.md
Files: tests/Nibbles.Tests/Window/ColouringTests.cs, tests/Nibbles.Tests/Window/Headless.cs, tests/Nibbles.Tests/Window/HeadlessTests.cs
Files: tests/Nibbles.Tests/Window/EditorTests.cs, tests/Nibbles.Tests/Window/PathCrumbsTests.cs, tests/Nibbles.Tests/Window/Rig.cs
Files: tests/Nibbles.Tests/Window/ServerSudoTests.cs, tests/Nibbles.Tests/Window/ServerFilesTests.cs, tests/Nibbles.Tests/Window/LeftFiles.cs
Files: tests/Nibbles.UnitTests/KnownSecretsTests.cs, tests/Nibbles.UnitTests/LifelineTests.cs, tests/Nibbles.UnitTests/Fake.cs

## Crash check

None: a fix; it keeps, writes and starts nothing.

## Review

## Audit
