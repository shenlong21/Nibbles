# Server Explorer: one login per server

status: done
branch: feature/server-one-login

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-16) "every listing will need a new ssh command, that will also trigger alerts for multiple logins using the
  system. So we need to think of it too first." (A4 of the first Server Explorer ledger. Its Q3 left the terminal on a
  second login "for later".)
- A2 (2026-12-17) "we are going to complete the connections and server explorer ones," (item 3 of the "Next for it" list
  in `docs/STATUS.md`: a Connections terminal and the page share one SSH session, so a server is exactly one login).
- A3 (2026-12-18) "lets go for the next ones".
- A4 (2026-12-19) "we can skip the server one login" (after the finding below: SSH.NET cannot share a login).

## Requirement

Approved by the owner: not built. Dropped by the owner, 2026-12-19 (A4): a server stays two logins (the page's SFTP, and
each terminal through `ssh`), and a sudo save adds its own (the sudo saves ledger, Q5). The finding below is kept for when
it comes up again.

How it stands now: the page and its files are one SSH.NET login (SFTP). The page's Terminal, and each Connections
terminal, is another login through Windows' `ssh`. A sudo save (its own ledger) would add one more.

What was found (2026-12-18): **SSH.NET cannot share one login between SFTP and a shell or command.** `SftpClient` and
`SshClient` each make their own login, and the type that would let them share one (`ISession`, `IServiceFactory`) is
internal to SSH.NET 2026.0.1. Getting around that would mean reaching into its internals, which can break with any update.
**Tmds.Ssh** (MIT, 0.90.1 of 2026-12-02, about 58 thousand downloads, actively released) can do it: one `SshClient` opens
an SFTP client (`OpenSftpClientAsync`), runs commands (`ExecuteAsync`) and opens a shell with a terminal
(`AllocateTerminal`, `SetTerminalSize`). It also reads `~/.ssh/config`, ssh-agent and jump hosts (item 5). It lacks
keyboard-interactive logins (one-time codes) and Pageant, reads only OpenSSH keys (no PuTTY `.ppk`), and is still 0.x.
Running two channels at once on one client is not stated in its docs and must be proved.

- [x] ~~R1 (A1, A2) A server is one login while the window is open: the page, its files, its Terminal, every Connections
  terminal to that connection, and sudo saves all share it. A real-server test counts exactly one authentication over a
  page, a listing, an opened and saved file, two terminals and a sudo save.~~ — dropped: owner, 2026-12-19 (A4)
- [x] ~~R2 (A2) A terminal on the shared login behaves as a terminal through `ssh` does now: colours, resizing, Ctrl+C,
  full-screen programs (`nano`, `top`, `htop`), the exit code and the server's own prompt. A test or a by-hand check
  holds each.~~ — dropped: owner, 2026-12-19 (A4)
- [x] ~~R3 (A1) Closing the page does not log a terminal out, and closing a terminal does not drop the page. The login
  closes when the last page, file and terminal of that server close.~~ — dropped: owner, 2026-12-19 (A4)
- [x] ~~R4 (A1) A drop ends every part of that server at once and says so in each (the page, the files, the terminals). One
  Reconnect is one login, and nothing reconnects by itself (R11 of the first ledger still holds).~~ — dropped: owner,
  2026-12-19 (A4)
- [x] ~~R5 (A2) The host key check, the saved secret and the "asked once" unknown key work as they do now (R12 of the first
  ledger), and a login the new way refuses (a one-time code, a PuTTY key) says why plainly and offers the old way (Q2).~~
  — dropped: owner, 2026-12-19 (A4)
- [x] ~~R6 (A2) Window tests, real-server tests in WSL (R1's count, R2's behaviours, R4's drop) and the scripts and changes
  ledgers' tests all still passing on the new login.~~ — dropped: owner, 2026-12-19 (A4)

## Questions

- Q1 How one login is made — recommendation: first a small proof (a day's work, no feature code) against WSL's sshd:
  Tmds.Ssh with one authentication running SFTP, a terminal shell and a command at once, with resize, Ctrl+C and a drop.
  If it holds, move `Nibbles.Remote` from SSH.NET to Tmds.Ssh behind the existing `IRemoteLink`, so nothing above it
  changes. If it does not hold, keep SSH.NET and two logins a server (SFTP, and one shell login shared by the terminals
  and sudo), and say so. Not reaching into SSH.NET's internals. — answer:
- Q2 Logins Tmds.Ssh cannot make (a one-time code, Pageant, a PuTTY `.ppk` key) — recommendation: such a connection keeps
  today's way (the terminal through `ssh`, the page through SSH.NET, two logins) and its settings say why. Nothing that
  works today stops working. — answer:
- Q3 Connections terminals — recommendation: a Connections terminal moves onto the shared login too (as A2 asks), but
  stays a separate tab that nothing types into (A6 of the scripts ledger still holds). — answer:
- Q4 Order — recommendation: after the sudo saves ledger, as `STATUS.md` has it. Its sudo command moves onto the one login
  here. — answer:

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

Nothing was built. Dropped by the owner at refinement (2026-12-19, A4). Kept in this ledger: the finding that SSH.NET
cannot share a login, and Tmds.Ssh as the way if one login is asked for again.
