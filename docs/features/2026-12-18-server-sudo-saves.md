# Server Explorer: saving files that need sudo

status: approved
branch: feature/server-sudo-saves

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-17) "we are going to complete the connections and server explorer ones," (the Server Explorer's "Next for
  it" list in `docs/STATUS.md`, whose item 2 is this: saving files that need sudo, most of `/etc`).
- A2 (2026-12-18) "lets go for the next ones" (items 2 and 3 of that list; item 3 has its own ledger,
  `2026-12-18-server-one-login.md`).
- A3 (2026-12-19) "we can skip the server one login, what all time will it take to complete sudo saves?" (item 3 dropped,
  so the sudo command keeps its own login, Q5; Q6 is answered by it.)
- A4 (2026-12-19) "Approve as recommended" (the Requirement, and Q1 to Q5 as recommended).

## Requirement

Approved by the owner: 2026-12-19 ("Approve as recommended", A4)

How others do it: Passenger has no remote files. VS Code's Remote - SSH refuses the save ("Insufficient permissions",
offering Retry as Sudo only on a local file). WinSCP has no sudo of its own: its documented way is to start the SFTP
server under `sudo`. Vim's `:w !sudo tee %` and VS Code's local sudo save both write the text through `sudo` and keep the
file. Nobody follows Passenger here, so nothing goes in `passenger-decisions.md`.

A fact that shapes it: SSH.NET's SFTP login cannot run a command. `sudo` is a command, so it needs a command channel. On
SSH.NET that is a second login to the server (Q5), until item 3 (one login per server) puts everything on one.

- [ ] R1 (A1) A save that the server refuses for permission (the file or its folder may not be written by this login)
  offers "Save with sudo…" beside the refusal. Nothing is written with sudo unless the user asks for it (Q1).
- [ ] R2 (A1) Once a tab has saved with sudo, its later saves use sudo without asking again while the tab is open. Its
  path bar or tab says so ("Saved with sudo").
- [ ] R3 (A1) The sudo password is asked once per server while the window is open, in a password dialog that names the
  server and the user. It is kept in memory only: never written to disk, a command line, a log or the crash log. Where
  sudo needs no password (NOPASSWD), nothing is asked (Q2).
- [ ] R4 (A1) A wrong password says so and asks again. Nothing is ever retried by itself. A login that may not use sudo
  at all ("not in the sudoers file") says the server's words and keeps the edits.
- [ ] R5 (A1) A sudo save never corrupts the file. The text goes first to a private copy (mode 600) that this login
  owns, then one sudo command puts it in place (Q3). The file keeps its owner, group and mode, and its bytes keep the
  encoding, byte order mark and line endings as read (R17 of the first ledger). The file is read back and compared, as
  every save is, and a difference keeps the edits and says so. The private copy is removed whether the save worked or
  not.
- [ ] R6 (A1) A drop in the middle of a sudo save leaves the file whole, either as it was or as it was meant to be, never
  cut short. The edits stay in the tab, and Reconnect lets the save be made again.
- [ ] R7 (A1) The sudo password is never typed into a terminal and never sent anywhere but to `sudo`'s standard input on
  that server. No script is ever run with sudo (R8 of the scripts ledger still holds). A rule test holds both.
- [ ] R8 (A1) Window tests against the fake server, real-server tests in WSL (a file in a root-owned folder saved with
  sudo, its owner, group and mode read back, a wrong password, a NOPASSWD login, a login with no sudo), and pictures of
  the offer and the password dialog in light and Passenger dark, looked at beside the reference.

## Questions

- Q1 When sudo is offered — recommendation: only after a save is refused for permission (R1), not on every file in
  `/etc` up front, and not as a setting. — answer: as recommended (owner, 2026-12-19)
- Q2 The sudo password — recommendation: first try sudo without a password (`sudo -n`), so NOPASSWD logins are never
  asked. Otherwise ask once per server while the window is open, kept in memory only. It is never filled in from the
  connection's saved login password, even where the two are the same: a password goes only where the user typed it.
  — answer: as recommended (owner, 2026-12-19)
- Q3 How the file is put in place — recommendation: the text is written by SFTP to a private copy in the user's home
  (`~/.nibbles-<random>.tmp`, mode 600). Then sudo copies it beside the target, gives the copy the target's owner, group
  and mode, and swaps it over the target in one step (`mv`). That is the same swap a normal save makes, done as root. A
  link is written through in place, as now. — answer: as recommended (owner, 2026-12-19)
- Q4 Files this login cannot read at all (`/etc/shadow`, `/etc/sudoers`) — recommendation: later. This item saves files
  that can already be opened; opening a file through sudo is a feature of its own. `/etc/sudoers` stays out for good: a
  bad save can lock the server out of sudo, and `visudo` is the safe way to change it. — answer: as recommended (owner, 2026-12-19)
- Q5 The second login — recommendation: on SSH.NET, the sudo command runs on a second login, opened only on the first
  sudo save and held with the page, so it is one extra login a server, not one a save. Item 3 (its own ledger) then
  moves the page, the terminal and sudo onto one login. — answer: as recommended (owner, 2026-12-19); item 3 is dropped
  (A3), so the second login stays.
- Q6 Order — recommendation: build this first, as `STATUS.md` has it, then item 3. — answer: item 3 is skipped (owner,
  2026-12-19, A3); this is built alone.

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
