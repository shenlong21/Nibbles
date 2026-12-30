# The terminal opens the system's own shell

status: approved
path: full
branch: feature/system-shell

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-30) "The terminal in linux too by default opens the powershell, but it may not be present. We need to present the user
  with the default shell available in the OS in the terminal."
- A2 (2026-12-30) "Also when git bash was opened in the linux, it opened in the home dir not in the folder it was present."
- A3 (2026-12-30) "system's own shell: A system opens it own default shell in windows and powershell both. yes, setting offerrs other
  shell available to open as default. rest all approved."

## What was found

- `Settings.TerminalShell` is "PowerShell" at first on every system, and `ShellType` knows PowerShell and bash alone. On Linux without
  `pwsh` a new terminal says "PowerShell was not found on this computer." and nothing else. zsh and fish cannot be chosen at all.
- `TerminalSession.DefaultShell` already reads the person's own shell (`$SHELL`), as Passenger does, but no terminal of the panel asks it.
- The command "New Git Bash Terminal" is called that on Linux too, where the shell is the system's bash (`MainWindow.Actions.cs:465`).
- A2 did not happen again when tried: bash started by Nibbles' own terminal code in WSL (Ubuntu 24.04), as a login shell and with
  the command marks, stood in the folder it was given. The app itself was not run on Linux. What gives the home folder is a window with no
  folder open, which stands on home today ([its own ledger](2026-12-30-no-folder.md)); a `cd` in the person's own `.bashrc` or
  `.profile` would too.

## Requirement

Approved by the owner: 2026-12-30 (A3)

A3 is read as "in Windows and Linux both": each system opens its own default shell, which on Windows is PowerShell (R2), and
Settings offers the other shells found as the default (R3); on Windows those are Git Bash and the Command Prompt. The owner was told
of this reading.

- [ ] R1 On Linux a new terminal opens the person's own shell, the one the system has for them (`$SHELL`: bash, zsh, fish, ...); where that is not set or not there, bash, then sh (A1)
- [ ] R2 On Windows a new terminal opens what it does today: PowerShell 7, else Windows PowerShell (A1)
- [ ] R3 Settings, Terminal, Shell offers "System default" first, naming the shell it is, then each shell found on this computer; one that is not there is not offered (A1)
- [ ] R4 "System default" is what a new install has. A kept shell that is not on this computer gives way to it, and the choice is kept (A1, Q1)
- [ ] R5 The terminal's list of shells, the menu and the palette offer the same shells under their right names: "Git Bash" on Windows alone, "Bash" elsewhere (A1)
- [ ] R6 A script still runs in the shell of its kind (`.ps1` in PowerShell, `.sh` in bash), whatever the default is; one that is not there is said, naming it (A1)
- [ ] R7 A new terminal of every shell offered stands in the open folder, and one from "Open Terminal Here" in that file's folder; a test starts each in a real terminal, on Linux and Windows (A2)

## Questions

- Q1 A kept "PowerShell" on Linux where `pwsh` is installed may be the person's choice or only the old default: the file cannot tell.
  Which holds? — recommendation: it stays PowerShell, and System default is one click away; without `pwsh` it gives way (R4) — answer: as recommended (owner, 2026-12-30)
- Q2 Where was the folder that bash did not open in: open in Nibbles (its name in the title bar), or the folder Nibbles was started
  from, with none open? — recommendation: take it as none open, which the other ledger mends, and hold the rest by R7 — answer: as recommended (owner, 2026-12-30)

## Design

(architect; none on the small path)

## Plan

(main session: file-level steps, one group a worker, no file in two groups; every file changed is named on a `Files:`
line, with commas between)

Files:

## Crash check

(main session, before the review: the four lines, or instead of them `None: <why>`; see README.md)

Killed while:
Files and unsaved text:
Settings:
Left behind:

## Review

(reviewer: verdict, each R item checked, tests run, findings)

## Audit

(commits, what was checked, what was not)
