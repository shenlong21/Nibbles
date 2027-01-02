# A program's output is cut short on a busy machine, and taken as whole

status: done
path: full
branch: fix/program-output-cut

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2027-01-02) "lets make a release", then the log of the Windows run, with no words of their own: `StagedTextTests.TheStagedLinesAreFoundFromTheDiff` failed with "Git names a repository elsewhere than the one found in ..., so Nibbles does not work on it."

## Requirement

Approved by the owner: 2027-01-02 ("Approve R1 and R2")

It is not small: it is in how programs are started (`README.md`, The small path).

- [x] R1 What a program wrote before it ended is read whole, however busy Nibbles' own threads are (A1) — evidence: ProgramsTests.Output_not_read_yet_when_the_program_ended_is_waited_for
  Held by a test that fails without the mending: seen, and `What_fills_a_read_to_the_brim_is_given_though_the_output_is_held` too (its row of
  4096). The probe of "What was found", 100 pieces of 1 s: 0 of 448 cut, where it was 13 of 687
- [x] R2 A program that has ended is still given after about 2 seconds where something it left behind holds its output open, as now (A1) — evidence: ProgramsTests.A_program_that_ended_is_given_though_what_it_left_holds_its_output
  Such as a browser that Git's sign-in opened

## What was found

- `ChildProcesses.RunAsync` waits 2 seconds for the output once the program has ended, then goes on with what it has. It cannot tell
  output held open by something left behind from output Nibbles has not got round to reading, and says nothing of either.
- Made to happen on Windows, with real Git in a good repository, six loops for 45 s, the pool's threads kept busy: with 100 pieces of
  work of 1 s waiting, 13 of 687 runs ended with 0 and gave no text. With 20 of 0.3 s, 0 of 1425; with none, 0 of 1865.
- No text makes `Git.OpenAsync` say the words of A1. That it was this in CI's run is not seen, but the words are the same, and the run
  was at its busiest, 7 s after its start.
- Released since 0.1.5 (`84a4ee1`). All that reads a program to its end goes through it: Git's commands, a clone and the looking for
  language servers. With Git's answer gone, a list of changes could be shown empty.

## Questions

None.

## Design

R1 and R2 can both be met. Nothing is seen in the window, so no switch, `AppAction` or picture. All of it is in Core's `Programs/`.

**How it works**

- **New: `ProgramOutput` (internal, `Programs/ProgramOutput.cs`), one for each of the two streams.** It reads on a thread of its own
  (`TaskCreationOptions.LongRunning`, `TaskScheduler.Default`, as `PathLook` does), with a plain `Read`, so the pool cannot hold it
  back. The same on Linux: its async read also needs the pool to go on once the text has come.
- It wraps the process' raw stream, under a `StreamReader` of its own with the encoding of `start` (a byte order mark is treated as
  now). The wrapper notes, around each raw read: whether it is waiting in it, how many have ended, and whether one **begun after the
  program's end** gave less than it asked for, which shows that the pipe was emptied.
- The wrapper's reader has room for 8192 bytes and is given at most 8191. A `StreamReader` given exactly all it asked for may read
  again before it hands over what it has: held open, that text is lost, today too.
- **When the wait ends.** At once when both streams have ended, as now. Else a look every 200 ms, and the result is given when at least
  ten looks have passed since the program's end and each unfinished stream either (a) has waited in one read through ten looks in a
  row with nothing coming, or (b) was emptied since the end. Looks are counted, not time, so a late look or a computer that slept only
  makes the wait longer. A reader not begun, or busy with what it read, meets neither, so it is waited for.
- (b) is there for R2: something left behind that goes on writing (a browser's warnings) never lets (a) come true.

**What stays, and what changes round it**

- **Ended by the limit or a cancel:** the flat 2 s stay. The text is thrown away there, so it need not be whole.
- **`gate` and `over` stay as they are:** after the result nothing is added and `said` is not called. `said` is now called on the
  reader's thread, not the pool's; its doc comment says so. The one caller, `GitClone`, gives a `Progress`, which passes it on.
- **A reader still held at the end** stays in its read until what was left behind writes or ends; it then sees `over` and stops. That is
  one idle background thread and one handle a stream. On Windows it is a pool thread today, so this is better; on Linux the thread is
  new. It does not keep Nibbles from closing. `Process.Dispose` does not close a stream that was asked for, so it neither blocks on the
  reader nor breaks it, and the exit code is read before it. The reader closes its stream at the stream's end, but not when it stops for
  `over`: closing would break the pipe of what was left behind at once.
- **Writing the input is no longer waited for** once the program has ended: nobody is left to need it, and something left behind could
  hold it. A fault it has by then is still thrown, as now. Its stream is taken before the `Task.Run`, as a disposed process has none.
- **Callers are not told of a cut.** `ChildResult` stays. What is still cut was written after the program's own end by something else,
  so there is nothing for a caller to do, and a warning would show at every sign-in that opens a browser.

**Passenger** (`Passenger.Core/ChildProcesses.cs`) reads on the pool and gives 2 s after the end, then ends what holds the output. Nibbles
differs in both; the worker adds it to "Programs started" in `docs/passenger-decisions.md`.

**R item → proof** (all in `tests/Nibbles.UnitTests/ProgramsTests.cs`)

- **R1** `Output_not_read_yet_when_the_program_ended_is_waited_for`: `echo`, with an encoding of the test's own for both streams, whose
  decoder notes its thread and holds until told. Once held, `run.WaitAsync(4 s)` must time out; then it is let go, and both texts are
  whole, read on no pool thread. Today the result comes empty after 2 s, and the thread is the pool's, so it fails on any machine.
  No sleep, and the test process' pool is not starved.
- **R1 with R2** `What_fills_a_read_to_the_brim_is_given_though_the_output_is_held`: `spawn … leave` writes 4096 bytes of "é". Today
  they are lost in the `StreamReader`.
- **R2** the present `A_program_that_ended_is_given_though_what_it_left_holds_its_output` stays, and gets a second row where what is left
  goes on writing lines to the errors. That row passes today; it guards the new rule.
- By hand, once, for the audit: the probe of "What was found" (100 pieces of 1 s) before and after, and the class on Linux (WSL).
- No rule test: programs are read to their end in this one place, which `ProgramRulesTests` already holds.

**Files:** `src/Nibbles.Core/Programs/ProgramOutput.cs` (new), `src/Nibbles.Core/Programs/ChildProcesses.cs`,
`tests/Nibbles.UnitTests/ProgramsTests.cs`, `tests/Nibbles.FakeProgram/Program.cs` (`spawn` takes what to write, and a child that goes on
writing), `docs/passenger-decisions.md`. `ProcessFamily.cs` and the callers are not touched.

**Risks**

- (a) trusts the system to wake a waiting thread within 2 s of text coming. That is the computer's business, not that of Nibbles' own
  threads (R1). Asking the pipe itself is no way out: on Windows the question can wait behind the read under way.
- Something left behind that writes so fast that no read ever comes back short would put the result off. Not expected of a real program.
- With the pool starved the result still comes late, as the wait itself goes on there; late, but whole.
- Each run now takes two short-lived threads.

Open points: none for the owner.

## Plan

One group, by the main session, in `.claude/worktrees/program-output-cut`.

1. `ProgramsTests` and the FakeProgram: the tests of the design, seen to fail on the code as it is where the design says so.
2. `ProgramOutput`, and `ChildProcesses.RunAsync` built on it.
3. `docs/passenger-decisions.md`, `CHANGELOG.md` and the row in `tests/FLAKES.md`.
4. The probe of "What was found" again, the whole suite on Windows and on Linux (WSL).

Files: src/Nibbles.Core/Programs/ProgramOutput.cs, src/Nibbles.Core/Programs/ChildProcesses.cs, tests/Nibbles.UnitTests/ProgramsTests.cs, tests/Nibbles.FakeProgram/Program.cs, docs/passenger-decisions.md, CHANGELOG.md, tests/FLAKES.md

## Crash check

None: a fix; nothing more is kept, written or started.

## Review

Folder `.claude/worktrees/program-output-cut`, at `4bf5662`, holding `main` at `bb87d08`.

**Verdict: pass with findings.** No way was found for the program's own text to be lost, other than the risk the design names (a
waiting thread not woken for 2 s). A1 is covered by R1 and R2, and the evidence of both shows what they say. R2 is still unticked;
its evidence holds.

1. **The guard of one byte less is held by no test** (`ProgramOutput.cs:103`, `ProgramsTests.cs`,
   `What_fills_a_read_to_the_brim_is_given_though_the_output_is_held`). With `Room - 1` taken out, all its rows still pass: 8192 bytes of
   "é" are 4096 characters, exactly the reader's array, so it does not read again. 2730 of "漢" and "ab" (8192 bytes, 2732 characters)
   loses its text without the guard and passes with it. Such a row is wanted; the present 8191 and 8192 also pass on the old code.
2. **The wait after the program's end has no upper bound, and neither the limit nor a cancel is heard in it**
   (`ChildProcesses.cs:124`). Before, it was 2 s at most. If what was left behind fills every read, or `said` stands still, the
   result does not come and Stop does nothing. Unlikely: with a child writing 64 KB pieces without a pause the result came in 4 to 5 s,
   five times of five. The design names the first case, but not that a cancel does not help.

**Tests.** The main session runs the whole suite, on Windows and on Linux (WSL), and gives its counts; not run here. Linux is needed, as
this is how programs are read. Run here, on Windows, in a copy outside the worktree: `ProgramsTests` with two probes added, 22 of 22.
On the old `ChildProcesses.cs`, `Output_not_read_yet...` and the row of 4096 fail, for the right reason. With rule (b) taken out, the
"chatter" row times out, so it does guard it. On a machine so slow that the program takes over 4 s to start, `Output_not_read_yet...`
still passes, and only its check of the thread then tells the old code from the new.

**Read and found in order:** the order of `Emptied` against the hand-over to `Take`, the fields the two threads share, a fault in `said`
(still thrown), a reader left behind after the process is disposed, the input no longer waited for, the end by limit or cancel, and the
three callers. Crash check: right, nothing more is kept, written or started.

**Not checked:** Linux, other than by reading; the probe of 100 pieces of 1 s (0 of 448) was not repeated.

**Mended after the review** (main session): both findings. 1: the row of 漢 is in, in place of those of 8191 and 8192, and fails without the
guard. 2: after a limit or a cancel the reading gets 4 s more, and the run is then said to have been ended, never given with what was read by
then (`A_cancel_is_heard_while_the_output_of_a_program_that_ended_is_still_read`, which fails without it). A `said` that never returns
would still hold it; the one there is posts and returns. R2 is ticked.

**Met on the way, in tests alone** (`tests/FLAKES.md`, 2027-01-02): the tests that name a home folder of their own ran beside a clone that
took it, and a click was lost as a diff made its buttons anew. The second is a small fault of Nibbles too, not mended here.

## Audit

Merged on 2027-01-02, at the owner's yes: `cbb7891`. Commits: 2455953 (R1, R2), 315845e (the review's findings), 6e6fd9e, c72e39d and 747c0c9
(tests alone).

Checked at bdf6554: the whole suite on Windows, 2540 passed, 0 failed, 64 skipped; on Linux (WSL), on four cores with `CI` set as GitHub runs
it, 2589 passed, 0 failed, 15 skipped. The probe of "What was found" after the mending: 0 of 448 cut. Each new test was seen to fail
without its fix, but for the row of what goes on writing, which guards the new rule (the reviewer saw it fail without that rule).

Not checked: GitHub's own run, which comes with the owner's push; a real sign-in that opens a browser; the running app, by hand. The
mends after the review were not read by a reviewer.
