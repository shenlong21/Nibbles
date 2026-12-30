# Tests that fail now and then, and a first line left half coloured

status: done
path: small
branch: fix/flaky-tests

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-30) "check for the flaky test cases and check if we can fix them"
- A2 (2026-12-30) "Fix them all", with "One ledger and worktree: the highlighter, the test changes, then FLAKES.md", in answer to a report of
  the causes below
- A3 (2026-12-30) "Merge it all", with "Merges into local main, removes the worktree and branch, closes the ledger. No push", in answer to whether
  to merge with the untitled text fix (R10) included as small work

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
- [x] R10 Untitled text goes with its window to a first folder though another program holds its file for a moment, and a test it stays behind in says why (A2) — evidence: ScratchTests.A_file_held_for_a_moment_is_moved_once_it_is_let_go, which fails without the fix; that this is what failed `NoFolderTests` twice is likely, not seen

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
- **`NoFolderTests`, twice** (found while reviewing): untitled text stayed behind as its window took a folder. The file is renamed right after it is
  saved, and only the save tried again when Windows refused. Not made to happen: 60 of 60 passed in four processes, and none of 535 such
  moves in a script was refused.

## Plan

One group, in `.claude/worktrees/flaky-tests`:

1. `GrammarHighlighter` reads a line that took its limit once more, after the window's other work, and not again for a line slow twice. Tests give
   it a grammar that stalls.
2. `Headless.Run` starts again when the platform's setting up failed before the test's own code ran; a wait is 60 s, not 20.
3. The hover, crumbs, masking and lifeline tests, and `Rig.Reopen`.
4. The probes again under load, on Windows and Linux; then `tests/FLAKES.md` and `CHANGELOG.md`.

Files: src/Nibbles.Editor/Colouring/GrammarHighlighter.cs, src/Nibbles.Editor/Nibbles.Editor.csproj, CHANGELOG.md, tests/FLAKES.md
Files: tests/Nibbles.Tests/Window/ColouringTests.cs, tests/Nibbles.Tests/Window/Headless.cs, tests/Nibbles.Tests/Window/HeadlessTests.cs
Files: tests/Nibbles.Tests/Window/EditorTests.cs, tests/Nibbles.Tests/Window/PathCrumbsTests.cs, tests/Nibbles.Tests/Window/Rig.cs
Files: tests/Nibbles.Tests/Window/ServerSudoTests.cs, tests/Nibbles.Tests/Window/ServerFilesTests.cs, tests/Nibbles.Tests/Window/LeftFiles.cs
Files: src/Nibbles.Core/Files/AtomicFile.cs, src/Nibbles.Core/Files/Scratch.cs, tests/Nibbles.UnitTests/ScratchTests.cs
Files: src/Nibbles.App/Windows/WindowsController.cs, scripts/test.ps1, tests/Nibbles.Tests/TestPartsTests.cs
Files: tests/Nibbles.Tests/Window/NoFolderTests.cs, tests/Nibbles.Tests/Window/ShellTerminalTests.cs
Files: tests/Nibbles.UnitTests/KnownSecretsTests.cs, tests/Nibbles.UnitTests/LifelineTests.cs, tests/Nibbles.UnitTests/Fake.cs

## Crash check

R1 to R9 keep, write and start nothing. R10 moves a person's untitled text; what follows is from reading and a test, the app was not killed for it:

Killed while: not done by hand. A refused move waits at most about 450 ms to be tried again, with the text where it was.
Files and unsaved text: the text is saved before the move, and is in one place at every moment
(`ScratchTests.Killed_between_the_steps_the_text_is_where_it_was_and_only_there`).
Settings: none are touched.
Left behind: at most an empty untitled file at the new place, as before.

## Review

In `.claude/worktrees/flaky-tests` at 2bc8b6b, which holds `main` at 78edf63 (nothing of `main` is missing).

**Verdict: pass with findings.** Finding 1 is a slowdown a person feels and should be mended before the merge; 2 and 3 are checks made weaker.

Tests: `pwsh scripts/test.ps1 -Configuration Release` on Windows, once: 2328 passed, 0 failed, 64 skipped, of 2392. "Measured" below means in a
copy outside the repository, with the code changed on purpose.

Findings, most serious first:

1. **Typing in a long line holds the window twice as long** (`GrammarHighlighter.cs:180`). A line that is truly slow takes its limit at every
   edit, and is now read twice at every edit, before the editor draws. Measured, one edit at the line's start, before and now: JavaScript of
   5,000 characters 100 and 200 ms; of 100,000, 135 and 265 ms; of 500,000, about 700 to 1,100 and 1,350 ms; JSON of 20,000, 100 and 200 ms.
   Such a line is an ordinary minified one (only over 1,000,000 characters is a line cut up). The second reading is also outside the 25 ms
   slice. It could be read again later, from the queue, and not again for a line that was slow twice. No test holds the cost.
2. **`Rig.Reopen` hides a window that does not save** (`Rig.cs:86-98`). It saves the session itself at the first look, whether or not a save
   was refused. Measured with the owner's save to disk taken out (`WindowsController.cs:307`): the four tests of bookmarks, recent files and
   tool windows over a restart all pass; with `main`'s `Rig` all four fail, "The window's session was not saved as it closed". Five of
   `WindowStateTests` still catch that fault. State never put in the session is still caught. It should save again only where the file
   was refused.
3. **The hover test no longer holds the time given to reach the card** (`EditorTests.cs:29-32`). With `Timing.HoverLeave` at 1 ms, where a
   hand would never reach the card, it passes; the old test failed. It does still hold that the card stays once the pointer is on it
   (with that taken out it fails). A held clock, or a check that the card is still there within the time, would hold both.
4. **R8 says more than was done.** `scripts/test.ps1` still runs the Linux server tests as a part of their own after the others, and its lines
   10-11 still give the hang as the reason. The four parts at once were a trial. Change the script, or the item's words.
5. Four waits that asked for more than the old 20 s now ask for less than the usual 60: `NoFolderTests.cs:208` and `397`,
   `ShellTerminalTests.cs:95` and `196` (30 s). `LifelineTests.cs:90` keeps 30 s too.
6. `ColouringTests.cs:190`: an unrelated edit took the space out of `KeywordsAlike : IEqualityComparer`.

What was asked about, and holds:

- **`Headless.Run`** cannot run a body twice nor hide its failure: `began` is set before the body, and only a failure before it is tried
  again. It tries again for any `InvalidOperationException` in the setting up, so one of the App's own that comes now and then would be hidden;
  one that always comes is thrown at the fifth try.
- **60 s** clashes with nothing: no test relies on an earlier failure, and a wait in vain ends its test well inside the 5 minutes. A part
  where some twenty tests wait in vain would reach its 20 minutes and be ended.
- **`LeftFiles`** finds what the old loops found, by reading; measured on Windows, a mark in each of the three places is found. Its times come from
  the folder's listing, but a file still open for writing could not be read before either. On Linux only files of no length are newly passed over.

Items: every ask has its items, and R1 to R9 stay ticked, R8 with finding 4. R1's test fails without the fix (measured). R2, R5 and R7: their
tests were read and pass. R6 by reading. R9: the rows agree with the code, but for finding 4. Crash check: right, nothing is kept or started.

Linux was needed for `LeftFiles` and the pipes, and was run by the main session (its log was not seen). The unit tests were not run there: it
matters little, as only limits, messages and the clearing up changed, but `LifelineTests` and `KnownSecretsTests` run on Linux and should be
run there once before the release.

Not checked: the figures under Design and in `tests/FLAKES.md` (306 to 649 ms, 1 of 60, 100 and 150 ms a step), that masking without its bound
takes minutes, and the suite under heavier load.

Mended after it, by the main session:

1. The second reading is made from the queue, after the window's other work, and a line slow twice is read once a key as before the fix:
   `ColouringTests.TypingInASlowLineReadsItOnceAKey`, and `LinesCutShortAmongEditsEndAsAFreshReading` for edits that come between.
2. `Rig.Reopen` saves again only where the disk refused the window's save (`WindowsController.SaveRefused`). With the window's save taken out
   `BookmarkTests.Kept_per_folder_and_back_on_carried_lines` fails: "the window's session to be saved as it closed (nothing refused it)".
3. The hover test measures how long the card stays once left. With `Timing.HoverLeave` at 1 ms it fails: "The card went before a hand could have
   reached it."
4. `scripts/test.ps1` has no part of its own for the server tests on Linux any more; its `-Linux` went with it.
5. The five waits take the usual 60 s. 6. The space is back.

### Second look

At eb1b523, the mending alone (`git diff 2bc8b6b..eb1b523`). **Verdict: pass.** Findings 1 to 5 are mended; 6 is not quite.

- **Finding 1, the time an edit takes.** Windows, the machine quiet, `main`'s highlighter and the new one in turn in one process, the middle one
  of 7 edits, two rounds each. JavaScript of 5,000 characters: `main` 103 and 106 ms, new 102 and 106. Of 100,000: 266 and 302, new 273 and 326.
  Of 500,000: 1,421 and 1,686, new 1,278 and 1,311. It is back to one reading a key, and nothing is read after the key.
- **Finding 1, lines missed or not told of.** An editor that keeps the colours it was given and asks again only for what it is told of was run beside
  the highlighter: 13,811 steps of one to three edits each at random places, with none, one or two readings cut short in a step, drawing
  and single turns of the queue between the edits. No line's colours ended wrong, the editor missed no change, and the queue always came to rest.
  Left out: 72 steps where one line was cut short twice, which is left as it is on purpose, and lines past the last one the editor had asked for.
- **Finding 2.** With the window's save taken out, `RecentFilesTests.Kept_per_folder_across_a_restart` fails as it should.
- **Finding 3.** With `Timing.HoverLeave` at 1 ms the hover test fails as it should; a slow machine only lengthens what it measures.
- **Finding 4.** Nothing else names `-Linux` or the part, and CI does not use the script. Each class with a real server starts its own on a free port.
- **Finding 6 is left:** `ColouringTests.cs:249` now reads `KeywordsAlike :IEqualityComparer`; `main` has a space on both sides of the colon.

Seen beside it, not of this fix: `wanted`, the last line the editor asked for, does not move when an edit adds lines above it. The last line or
two could then keep old colours in that model until asked for again, with no reading cut short too (24 of 3,574 steps). `main` has the same
code. Whether the real editor shows it was not looked at.

Tests: `ColouringTests`, `EditorTests`, `HeadlessTests`, `TestPartsTests`, `BookmarkTests` and `RecentFilesTests` in the worktree's build, 68 passed,
0 failed. The whole suite on Linux at eb1b523 is the main session's: 2379 passed, 0 failed, 15 skipped; its log was not seen. The whole suite on
Windows at eb1b523 is still to be run.

### Third look

At 38b38b2, R10 alone (`git diff aadee5a..38b38b2`), by reading; nothing was built or run. **Verdict: pass with findings.**

- The retry is right for its one caller, `Scratch.MoveTo`: a place that cannot be written fails at once, the text is in one place through every
  attempt, and the test holds it without a clock (on Windows; elsewhere such a rename is not refused). A file refused for good holds the window
  about 450 ms, and several untitled tabs add up, as saves do.
- **1.** `EditorTab.cs:478-484`: the read after the move, and the move back if it is refused, are still tried once. If both are refused, the text is
  at the folder's place while the tab looks for it at the old one. It was so before.
- **2.** `tests/FLAKES.md`: for `A_second_folder_asked_for_at_once_is_a_switch_like_any_other` the assertion showed only what the first folder's
  place held, not that the text stayed behind. Typing that never reached the editor could leave that place empty too: `Write` does not check it.
- **3.** The change touches how a person's text is kept on disk, which `README.md` does not count as small, and the Crash check's "it keeps, writes
  and starts nothing" no longer fits.
- **4.** `AtomicFile.cs:78`: a file that is not there is waited for about 450 ms, where `ReadText` says so at once. **5.** `AtomicFile.cs:75`: the
  overload with two arguments has no caller.
- Another likely cause of the first failure: the save before the move reads the file once (`TextFile.cs:102`), and a refusal there leaves the text
  behind too. The window's words, now in the test's message, tell them apart.

Mended after it, by the main session: 1, the move back tries again too, which gives 5 its caller; 2, the row's words, and `Write` waits for what it
types; 3, the Crash check. That R10 goes in on the small path is for the owner to accept. 4 is left: it only delays the message.

## Audit

- Commits: d8674d1, 69ef472 and 2bc8b6b (built), eb1b523 (the review's findings mended), aadee5a, 071187d and 38b38b2 (R10), c0cc8e5 (the third
  look's findings mended); merged as 7416c71 on 2026-12-30, on the owner's yes (A3). `main` had gained nothing since the worktree was cut. Not
  pushed.
- R10 went in on the small path, though it touches how a person's text is kept: the owner was told so and accepted it (A3).
- Checked: as the three looks say. The whole suite at c0cc8e5, the merged code, on Windows: 2331 passed, 0 failed, 64 skipped. On Linux at eb1b523,
  before R10: 2379 passed, 0 failed, 15 skipped.
- Not checked: Linux since eb1b523, to be run before the release; the running app by hand; the third look's mending, by the reviewer.
- Not known: why `LifelineTests` failed its once, and whether R10 is what failed `NoFolderTests`; both say more if they fail again. Whether the
  editor shows the old colours the second look saw below an edit that adds lines (`wanted`).
