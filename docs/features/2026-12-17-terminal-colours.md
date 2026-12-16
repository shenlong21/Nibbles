# The terminal's colours lost in a test run

status: done
branch: fix/terminal-colours

## Asks

- A1 (2026-12-17) From the README rework's audit ("A fault found"): the terminal sometimes shows a script's coloured output
  in the default colour (`Get-DiskReport.ps1`'s `Write-Host -ForegroundColor` lines, every time in the picture run, about one
  window-test run in ten). Find why and fix it; a test fails before the fix and passes after; the README pictures show colour
  when made again by `scripts/pictures.ps1`.
- A2 (2026-12-17) From the session that opened this one: "Please fix the Server Explorer break on your branch, then remake the
  GIF." The demo's `.bashrc` back in the fake server's home, `/home/admin` kept in `/etc/passwd`, no other test's use of
  `FakeServer` changed.
- A3 (2026-12-17) The owner, on Q1: "Keep passing it". Nibbles keeps handing a person's own `NO_COLOR` on to the shells it
  starts; only the tests take it away.

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 The cause is named. (A1) — evidence: Design, "The cause"
- [x] R2 It no longer happens, and a test holds it. (A1) — evidence: `TerminalCommandTests.A_script_run_keeps_its_colours`
  and `A_coloured_line_from_the_shell_is_coloured_on_the_screen`, run with `NO_COLOR=1`: both failed before the change to
  `Headless.cs`, both pass after
- [x] R3 The README pictures show colour when made again by `scripts/pictures.ps1`. (A1) — evidence: the run from a shell with
  `NO_COLOR=1`, `docs/images/hero.png` and the film's last frames (Audit)
- [x] R4 The server explorer's picture and the GIF are made again, with colour. (A2) — evidence:
  `ReadmePictures.The_server_explorer` passes; `./scripts/pictures.ps1` made all seven pictures and
  `nibbles.gif` (229 KB); the GIF's last frame shows the report's cyan, yellow and green (Audit)

## Questions

- Q1 Should the app itself take `NO_COLOR` out of the environment it gives a shell? — recommendation: no. A terminal hands its
  environment on (VS Code's does; Windows Terminal builds its own from the user's settings, where a `NO_COLOR` the person set
  stays). A person who sets `NO_COLOR` asks for no colour, and Nibbles should not overrule them. The fault was the test runner's,
  so the fix is in the tests. — answer: "Keep passing it" (the owner, 2026-12-17, A3): the app is not changed.

## Design

**The cause.** Not a race. The shell an agent runs commands in here (its PowerShell tool) sets `NO_COLOR=1` for its own captured
output; the agent's Bash does not. Whatever is started from it inherits the variable: `dotnet test`, the headless app, the
terminal's pseudo-console, and `pwsh` in it. PowerShell honours `NO_COLOR` (no-color.org) and writes `Write-Host
-ForegroundColor` with no escape codes at all, so every cell keeps `CellStyle.Default`. The picture run was always made through
`pictures.ps1` from that PowerShell, so it lost the colours every time; the window test lost them in the one run started from
there.

How it was found: the pseudo-console's bytes were written to a file during the picture run, started from Bash. Each run had the
SGR codes (`ESC[0;96m`, `ESC[0;93m`, `ESC[0;92m`), and the hero picture was coloured, so neither the start, the first size nor
the screen's reading was at fault. The committed picture (made from PowerShell) had none. A probe outside Nibbles (Porta.Pty
and `pwsh -File` alone) wrote the colours, and wrote none with `NO_COLOR=1`. `__SuppressAnsiEscapeSequences`, the other
variable a parent PowerShell sets, changes nothing here.

**The fix.** `tests/Nibbles.Tests/Window/Headless.cs`: its module initializer, which already gives the run a data folder of its
own, takes `NO_COLOR` out of the test process's environment, so the shells the window tests and the pictures start print colour
wherever the suite is run from. The app is not changed (Q1).

## Plan

One file, `tests/Nibbles.Tests/Window/Headless.cs`; a lesson in `docs/lessons.md`.

## Review

Verdict: **pass with findings** (reviewer, 2026-12-17, `git diff b20fc53..HEAD`).

Asks to items: A1 is covered by R1 to R3, A2 by R4; no ask is left without an item. A2's limits hold: `/etc/passwd` still
says `/home/admin` (`Demo.cs:138`), and `tests/Shared/FakeServer.cs` is not in the diff, so no other test's use of it changed.

- R1 holds: Design names the cause (the runner's `NO_COLOR` inherited down to `pwsh`), with how it was found.
- R2 holds, seen red and green here: from Bash with `NO_COLOR=1`, `TerminalCommandTests.A_script_run_keeps_its_colours` and
  `A_coloured_line_from_the_shell_is_coloured_on_the_screen` both failed (`Assert.NotEqual() Failure: Values are equal`) with
  the `Headless.cs` line taken out locally, and both passed with it back (put back; the tree is clean). Both assert the
  line's first cell is not `CellStyle.Default`. See finding 1 on what holds it in an ordinary run.
- R3 holds: `docs/images/hero.png`, `social.png` and `themes.png` (all four themes) looked at; the report's yellow "Low on
  space" lines and green "Done" line are coloured.
- R4 holds as far as looked: `server-explorer.png` lists `/etc/nginx` and says "Connected to admin@web01.example.test".
  `nibbles.gif`'s frames were not opened here (no tool on this machine to split it); its last frame rests on the Audit.

Gates (Windows, `-c Release`, from Bash): build 0 warnings, 0 errors; `Nibbles.UnitTests` 530 passed; rule tests
(`FullyQualifiedName~Rules`) 73 passed; `TerminalCommandTests` 5 passed with `NO_COLOR=1`; `TerminalLaunchTests` 2 passed.
The whole window suite was not run again here (the main session's two runs: 646 passed, 24 skipped).

Findings, most serious first:
1. `tests/Nibbles.Tests/Window/Headless.cs:27`: the guard is held only when the suite is started with `NO_COLOR` set. In an
   ordinary run (CI, Bash, the owner's shell) the two colour tests pass with or without the line, so taking it out would
   not fail anything until someone runs from an agent's PowerShell again. Low: the only way to hold it in every run would
   be a test that sets `NO_COLOR` itself before the shell starts, which the app's design (Q1) answers on purpose by
   passing it on; worth a sentence in the Audit's "Not checked" so it is not read as held everywhere.
2. Q1 is open (the owner not yet asked). The fix rests on its recommendation (the app keeps passing a person's
   `NO_COLOR` on); it should be put to the owner before this is merged, per `docs/working-agreement.md` "Asking and
   deciding".
3. `tests/Nibbles.Tests/Window/Demo.cs:138` and `:166`: the demo's `/etc/passwd` names `/home/admin` as admin's home while
   the server's home (the page's first folder) is `/home/user`. Kept so by A2's own words; no picture shows it. Noted only.

Rules read against the diff (`CLAUDE.md`, `docs/engineering-rules.md`, `docs/working-agreement.md`): no literal in place of
a token or key (the change is test-only; `NO_COLOR` is a named constant), nothing for `src/Nibbles.Ui` or Core, no app code
changed, no layering touched. Only `Nibbles.Tests` starts shells (`Nibbles.UnitTests` does not), so its module initializer
covers every place the fault could come again; no rule test is missing for it. No private names, paths or emails in the
diff or in the four pictures looked at (only `*.example.test` hosts and `C:\ops-scripts`).

Not checked: the GIF's frames; Linux; the whole window suite again; `pictures.ps1` run again.

## Audit

**Checked.**
- Before the change, `TerminalCommandTests.A_script_run_keeps_its_colours` and `A_coloured_line_from_the_shell_is_coloured_on_the_screen`
  run with `NO_COLOR=1` both failed (`Assert.NotEqual() Failure: Values are equal`); after it, both pass with `NO_COLOR=1`.
- The pseudo-console's bytes during the picture run, from Bash (a temporary dump, taken out again): the SGR codes in every run.
- A probe outside Nibbles (Porta.Pty, `pwsh -NoLogo -NoExit -File`): colours without `NO_COLOR`, none with it, the same with
  `__SuppressAnsiEscapeSequences=1` as without.
- `./scripts/pictures.ps1` run from the agent's PowerShell, where `NO_COLOR=1`: `hero.png`, `social.png` and `themes.png`
  made again, each with the report's cyan, yellow and green; the film's last frame too. Looked at by eye.
- The whole suite on Windows, `-c Release`, from Bash: 530 unit tests passed; 646 window and rule tests passed, 24 skipped
  (as before: 16, and the 8 pictures, which run only through `pictures.ps1`).

- The server explorer (A2): `ReadmePictures.The_server_explorer` failed before this change too ("Waited 20 s for the page
  to list the home folder"). The README rework's last commit had moved the demo server's `.bashrc` to `/home/admin`, but
  `FakeServer.Home` is `/home/user` and cannot be set, so the home folder the page lists first was empty. `Demo.Server()` now
  puts `.bashrc` in `server.Home`; `/etc/passwd` still says `/home/admin`. The test passes. `./scripts/pictures.ps1`, from the
  agent's PowerShell (`NO_COLOR=1`), made all seven pictures and `nibbles.gif` (229 KB). Looked at by eye:
  `server-explorer.png` (`/etc/nginx` listed, "Connected to admin@web01.example.test"); the GIF at 4 s (the problem's card)
  and its last frame (the report in cyan, yellow and green).
- The whole suite again after A2, Windows, `-c Release`: the same, 530 passed; 646 passed, 24 skipped.
- The review (above): passed with three findings. Finding 1 is in "Not checked" below; finding 2 is answered by the owner
  (Q1, A3: the app keeps passing `NO_COLOR` on); finding 3 is A2 as asked, shown in no picture.
- Commits: `e1b366e` (the cause and the fix, the hero, social and themes pictures), `9b7480a` (the server explorer, all
  pictures and the GIF made again), `89a4bbd` (the review), and the commit that closes this ledger.
- The ledger rule tests after closing, `ProcessRulesTests` in Release: 9 passed.

**Not checked.**
- Linux: the change is the same there, and the colour tests' `printf` there ignores `NO_COLOR` anyway.
- R2 is held only in a run started with `NO_COLOR` set (an agent's PowerShell): in an ordinary run (CI, Bash, the owner's
  shell) the colour tests pass with or without the line in `Headless.cs` (the Review's finding 1).
