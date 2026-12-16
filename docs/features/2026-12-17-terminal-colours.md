# The terminal's colours lost in a test run

status: review
branch: fix/terminal-colours

## Asks

- A1 (2026-12-17) From the README rework's audit ("A fault found"): the terminal sometimes shows a script's coloured output
  in the default colour (`Get-DiskReport.ps1`'s `Write-Host -ForegroundColor` lines, every time in the picture run, about one
  window-test run in ten). Find why and fix it; a test fails before the fix and passes after; the README pictures show colour
  when made again by `scripts/pictures.ps1`.

## Requirement

A fix: no refinement (`docs/features/README.md`, "A fix").

- [x] R1 The cause is named. (A1) — evidence: Design, "The cause"
- [x] R2 It no longer happens, and a test holds it. (A1) — evidence: `TerminalCommandTests.A_script_run_keeps_its_colours`
  and `A_coloured_line_from_the_shell_is_coloured_on_the_screen`, run with `NO_COLOR=1`: both failed before the change to
  `Headless.cs`, both pass after
- [x] R3 The README pictures show colour when made again by `scripts/pictures.ps1`. (A1) — evidence: the run from a shell with
  `NO_COLOR=1`, `docs/images/hero.png` and the film's last frames (Audit)

## Questions

- Q1 Should the app itself take `NO_COLOR` out of the environment it gives a shell? — recommendation: no. A terminal hands its
  environment on (VS Code's does; Windows Terminal builds its own from the user's settings, where a `NO_COLOR` the person set
  stays). A person who sets `NO_COLOR` asks for no colour, and Nibbles should not overrule them. The fault was the test runner's,
  so the fix is in the tests. — answer: (the owner's, not yet asked)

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

(reviewer)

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

**Not checked.**
- The GIF: `pictures.ps1` stops before ffmpeg, because `ReadmePictures.The_server_explorer` fails on its own: the README
  rework's last commit moved the demo server's files to `/home/admin`, but `FakeServer.Home` is `/home/user`, so the page waits
  for a home folder with nothing in it. It failed the same way before this change. It needs a fix of its own; `nibbles.gif`
  still has no colour until then.
- Linux: the change is the same there, and the colour tests' `printf` there ignores `NO_COLOR` anyway.
- Q1, the owner's call on whether the app should drop `NO_COLOR`.
