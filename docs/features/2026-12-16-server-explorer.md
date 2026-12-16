# Server Explorer

status: approved
branch: feature/server-explorer

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-16) "In the connections we have, can we make something like explorer for the files of the server. So there
  will be a option on right click on the connection to explore the server, that will create a new page in the editor and
  list all the files there at the path, like the output of the ls -la. The breadcrum will be having the path and the user
  can click on the files to open in nano and edit or double click on a folder to enter in it and again list the files. I
  just want then to be able to explore the files better"
- A2 (2026-12-16) On where a file opens (Nibbles' editor, or nano in a terminal): "Nibbles editor".
- A3 (2026-12-16) "for the connecting status, we can show that in the status bar."
- A4 (2026-12-16) "every listing will need a new ssh command, that will also trigger alerts for multiple logins using the
  system. So we need to think of it too first."
- A5 (2026-12-16) "we now have a good UI and UX and we are going to follow that same while developing further": the page
  and the remote file are built from the window's existing parts and look, nothing of their own.

## Requirement

Approved by the owner: 2026-12-16 ("Yes, approve")

How Passenger does it (`103ea8e`): it has no SSH, SFTP or remote files; there is nothing to follow. VS Code's Remote - SSH
and WinSCP are the nearest; neither is copied. A different choice from Passenger is not needed, so nothing goes in
`passenger-decisions.md`.

This is new scope: once approved, `REQUIREMENTS.md`'s Connections section gains a line for it.

### The page

- [ ] R1 A connection's right-click menu in the Connections window has "Explore Files", which opens a page in the editor
  area titled with the connection's name; the page lists the folder it starts in (Q6). Opening it again for the same
  connection brings its page to the front (Q7). (A1)
- [ ] R2 The page lists each entry as `ls -la` shows it: permissions, owner, group, size, modified, name, with hidden
  files, folders first and then by name; a link shows `name -> target`; `..` is not a row (going up is R4). (A1)
- [ ] R3 The path is a breadcrumb over the list (`PathCrumbs`): a click on a part lists that folder; a click on the
  breadcrumb's empty end (or Ctrl+L) lets a path be typed, and Enter lists it. (A1)
- [ ] R4 Double-click or Enter on a folder (or a link to one) lists it; Backspace or Alt+Up lists the folder above; a
  refresh button and F5 list the folder again. Back and Forward (the window's own) move through the folders seen. (A1)
- [ ] R5 A folder that cannot be read, or a path that does not exist, shows an `EmptyState` saying so in the server's
  words ("Permission denied"); the breadcrumb keeps the path asked for. (A1)

### Files in Nibbles' editor

- [ ] R6 Double-click or Enter on a file opens it in Nibbles' editor, coloured by `Languages.Of` its name; the tab says
  it is remote (`nginx.conf — user@host`) and its tip gives the full remote path. A file too big or not text is refused
  as a local one is, saying why (Q8). (A1, A2)
- [ ] R7 Saving (Ctrl+S) writes the file back to the server through the same session; it is not autosaved (Q9). A file
  changed on the server since it was opened asks before it is overwritten; a file the user may not write says so plainly
  and keeps the edits in the tab. (A2)
- [ ] R8 A remote file's contents are never written to a local disk (no session restore, no Local History, no temp copy),
  and remote pages and files are not reopened at the next start (Q10). (A2, A4)

### One login a server

- [ ] R9 The page and every remote file of one connection share one SSH session: listing folders, opening and saving
  files makes no new login. A test against a test server counts exactly one authentication over a page, ten listings, two
  opened files and a save. (A4)
- [ ] R10 The session closes when its last page and remote file are closed; it is kept alive while open (a keep-alive
  every 30 s, Q11) so an idle page is not dropped and logged into again. (A4)
- [ ] R11 A login that fails (wrong password, key refused, host refused) is never tried again by itself: it stops and says
  why. A session that drops is not reconnected by itself; the page and the status bar offer Reconnect, which is one login.
  (A4)
- [ ] R12 The saved password or passphrase is used as the terminal uses it, never written to disk, a command line or a
  log; the server's host key is checked against the user's `known_hosts` as `ssh` checks it, and an unknown key is asked
  about once (Q2). (A4)

### The status bar

- [ ] R13 While a remote page or file is in front, the status bar shows its session: "Connecting to user@host…" (with
  `WorkingRing`), "Connected to user@host", "Disconnected from user@host — click to reconnect"; a click on the last
  reconnects (R11). (A3)

### Proof

- [ ] R14 A window test for the page, the remote file and the status bar against a test server, and pictures of the page
  (a listing, a refused folder, disconnected) looked at beside the Explorer and the reference. (A1, A2, A3)
- [ ] R15 The page, its rows, its bar and its states are made only of the window's existing parts and tokens (`docs/look.md`:
  `PathCrumbs`, `rows` with `ListRow.Content`, `ToolButtons`, `EmptyState`, `WorkingRing`, `StatusBar.Add`, `Tips`), and
  the editor's tab, menus and keys as a local file's; a part that is missing is made in `src/Nibbles.Ui` first, for any
  view to use. (A5)

## Questions

- Q1 How the server is reached — recommendation: SSH.NET (`SSH.NET` on NuGet, MIT, widely used) for one SSH session with an
  SFTP channel; not `ssh ... ls -la` per listing (a login each, and `ls`'s text differs between systems), and not a
  scripted `sftp.exe` (its prompts must be read as text). The terminal keeps Windows' `ssh` (Q3). — answer: "Yes use the
  SSH.NET" (owner, 2026-12-16)
- Q2 An unknown or changed host key — recommendation: read the user's `~/.ssh/known_hosts` as `ssh` does; an unknown
  server is asked about once (its fingerprint shown), and on yes its key is added to `known_hosts`, so the terminal and the
  explorer trust the same servers; a changed key is refused, as `ssh` refuses it. — answer: as recommended (owner,
  2026-12-16)
- Q3 The terminal on the same server is still a second login — recommendation: accept that now; moving the terminal onto
  the shared session (exactly one login a server) is a feature of its own, later. — answer: as recommended (owner,
  2026-12-16)
- Q4 Jump hosts, agents (Pageant, ssh-agent) and `~/.ssh/config` — recommendation: none, as Connections today (a saved
  password or key file only). — answer: as recommended (owner, 2026-12-16)
- Q5 Changing the server (upload, download, new file or folder, rename, delete, chmod, sudo) — recommendation: later, each
  with its own care; this feature reads folders and edits files the user may already write. Copy Path of a row comes now.
  — answer: as recommended (owner, 2026-12-16)
- Q6 The folder a page starts in — recommendation: the user's home folder on the server (the SFTP session's own start). —
  answer: as recommended (owner, 2026-12-16)
- Q7 More than one page a connection — recommendation: one page a connection; it moves to the folder asked for. — answer: as recommended (owner, 2026-12-16)
- Q8 Files too big or not text — recommendation: the same limits as a local file, checked from the size before anything is
  read; nothing is opened that a local file would refuse. — answer: as recommended (owner, 2026-12-16)
- Q9 Autosave — recommendation: off for remote files (each save is a write on the server a watcher may see); Ctrl+S saves,
  and closing a changed tab asks. — answer: as recommended (owner, 2026-12-16)
- Q10 Restoring after a restart — recommendation: remote pages and files are not reopened, since that would log in at
  start without the user asking. — answer: as recommended (owner, 2026-12-16)
- Q11 Keep-alive and idle — recommendation: a keep-alive every 30 s while a page or file is open; no idle timeout of our
  own. — answer: as recommended (owner, 2026-12-16)
- Q12 Devices with neither SFTP nor a shell (routers, switches) — recommendation: the page says "This server does not offer
  SFTP" and the terminal is the way in; nothing is guessed from `ls`. — answer: as recommended (owner, 2026-12-16)

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
