# Programs, downloads and the crash log

status: refining
branch: fix/programs-and-secrets

## Asks

- A1 (2026-12-28) "what are all the bugs that are in the backlog or in the audit? we are going to address them first."
- A2 (2026-12-28) "Start with security", the first group of the list given in answer: how Nibbles starts and ends programs, what it
  downloads, and what `crash.log` keeps.
- A3 (2026-12-28) "I write group 1's ledger for your approval, leaving folder trust for last"

This ledger says what is to hold. What is behind each item is in the local audit (`reference/`), as the working agreement asks.
Trusting a folder is not in it: it gets a ledger of its own, last.

## Requirement

Approved by the owner: not yet

**Starting programs**

- [ ] R1 (A2) Every program Nibbles starts is started by its full path, found one way. The folder that is open, and the one Nibbles
  runs in, are never looked in for it.
- [ ] R2 (A2) The same holds for what a batch file goes on to start: npm, and a language server the person installed themselves.
- [ ] R3 (A2) A rule test fails where a program is started, or looked for on the PATH, anywhere but in that one place.

**Ending programs**

- [ ] R4 (A2) No Git command, language server or install that Nibbles started runs on after Nibbles has ended, however it ended: closed,
  crashed or killed. What a person starts in a terminal, and the file manager and browser, are not touched by this.
- [ ] R5 (A2) A Git command that only looks (status, diff, log) is ended once it passes a limit, and the window says so and can try again (Q1).
- [ ] R6 (A2) A fetch, pull, push or commit that is taking long can be stopped by the person, and is never ended by a clock (Q2).

**The crash log**

- [ ] R7 (A2) `crash.log` never holds a password or passphrase given to Nibbles, or the user and password written in an address. The error's
  kind, where it happened and the rest of its words stay, so that a report is still of use (Q3).

**Downloads**

- [ ] R8 (A2) PowerShell Editor Services is installed at a version Nibbles names, and is unpacked only if its SHA-256 is the one Nibbles holds. If
  it is not, nothing is installed and the person is told.
- [ ] R9 (A2) The Bash, YAML and JSON servers are installed at versions Nibbles names, with everything they depend on, each checked by npm
  against a lock file that ships with Nibbles.
- [ ] R10 (A2) What installing says before the person agrees names the version. Servers already installed go on working (Q4).

**All of it**

- [ ] R11 (A2) Each item has a test that fails without it, and the whole suite passes on Windows and on Linux.

## Questions

- Q1 The limit for a Git command that only looks? — recommendation: 60 seconds. Long enough for a very large repository, and short enough
  that a folder on a dead network drive does not leave Source Control waiting for ever. — answer:
- Q2 A limit for fetch, pull, push and commit too? — recommendation: no, a Stop button. They can rightly take minutes (a slow line, a
  commit's own hooks), and one ended half way can leave a lock file behind; the person should be the one to decide. — answer:
- Q3 Mask secrets in `crash.log`, or leave every error's words out? — recommendation: mask. The words are often what tells the cause. What it
  cannot promise: a secret Nibbles was never given, in a form it does not know, could still be written. — answer:
- Q4 Servers already installed, at whatever version they were? — recommendation: leave them as they are; only a new install takes the named
  version. Nothing is downloaded that the person did not ask for. — answer:

## Design

Passenger starts every program through one class (`ChildProcesses`) and ties each to the IDE's life (`Lifeline`).
`docs/passenger-decisions.md`, row 6, already says to take a smaller form of it. The architect starts from there.

## Plan

## Review

## Audit
