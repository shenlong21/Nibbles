# Server Explorer: changing files on the server

status: approved
branch: feature/server-explorer-changes

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-17) "we are going to complete the connections and server explorer ones,": the Server Explorer's "Next for
  it" list in `docs/STATUS.md`, in its recommended order. This ledger is its item 1, "Changing files on the server (Q5's
  'later'): new file and folder, rename, delete (asked first), upload and download (dragging between the Explorer and the
  page), and Copy Path. Nothing is overwritten without asking." The items after it (sudo saves, the terminal on the same
  login, the audit's leftovers, more ways to connect, links in an SSH terminal) each get a ledger of their own, in turn.
- A2 (2026-12-17) On Q1 to Q5: Q1 "Yes, after a count", Q2 "Replace/Skip/Cancel", Q3 "Move only", and of Q4 and Q5
  chose only "Copy as user@host:/path" (Permissions… was not chosen: later).

## Requirement

Approved by the owner: 2026-12-17 ("Approve")

How others do it: Passenger has no remote files (its ledger, `2026-12-16-server-explorer.md`). VS Code's Remote - SSH
Explorer has New File, New Folder, Rename (F2), Delete (asked, "permanently" where there is no bin), Download…, and
upload by dropping files from the system onto a folder; a clash asks Replace or Skip. WinSCP and FileZilla ask on a clash
with Overwrite, Skip, Rename and "for all". Nibbles' own Explorer has New File…, New Folder…, Cut, Copy, Paste, Copy
Path, Rename… (F2) and Delete, asked first (`ExplorerController`); it has no drag and drop yet. Copy Path is already on
the page (R2 of the Server Explorer).

- [ ] R1 (A1) New File… and New Folder… in the page's right-click menu and header make one in the folder shown, named
  through the same popup the Explorer asks with (`AskPopup`). A name that is there already is refused and says so; nothing
  is overwritten. A new file opens in the editor as a remote file.
- [ ] R2 (A1) Rename… (F2) renames a row on the server. A name taken is refused, never written over (SFTP's rename does
  not replace). An open remote file renamed keeps its tab, which follows the new name.
- [ ] R3 (A1) Delete (the Delete key, and the menu) asks first, naming what goes and saying it cannot be undone (a server
  has no Recycle Bin); a folder is deleted with what it holds as Q1 settles. An open remote file deleted keeps its tab and
  its text, marked as gone, as a local file deleted elsewhere is.
- [ ] R4 (A1) Upload: files and folders dragged from Nibbles' Explorer, or from the system's file manager, onto the page
  (or onto a folder row in it) are copied to that folder; Upload Files… in the menu does the same through the system's
  file picker. Each file is written beside its place and swapped in when whole (as a save is), so a transfer stopped
  half-way leaves nothing half-written.
- [ ] R5 (A1) Download: rows dragged from the page onto Nibbles' Explorer (or a folder in it) are copied there; Download…
  in the menu asks a folder through the system's picker. A local file is written through `AtomicFile`, so a stopped
  download leaves nothing half-written.
- [ ] R6 (A1) Nothing is overwritten without asking. A clash, on upload or download, asks as Q2 settles; a folder that is
  there already is merged into, each file in it asked about as any.
- [ ] R7 (A1) A transfer shows its progress (files and bytes) in the status bar while it runs, with a way to stop it,
  and says at the end what was copied, skipped and failed. The window is never held while it runs, and it runs on the
  page's one session (no second login, A4 of the Server Explorer).
- [ ] R8 (A1) Copy Path takes every chosen row (one path a line), and Copy as `user@host:/path` is offered beside it, for
  `scp` and `rsync`. (Q4)
- [ ] R9 (A1) The page lists again after each change, keeping the chosen row where it still is. A failure says the
  server's words, as a denied folder does, and leaves the rest of the page as it was.
- [ ] R10 (A1, A2) Move on one server: Cut and Paste within the page, and a row dragged onto a folder row, move it there
  by SFTP's rename (never replacing; a clash asks as R6). Copy and Paste within the server is not offered. (Q3)
- [ ] R11 (A1) Window tests for each change against the fake server, real-server tests in WSL for the writes (rename,
  delete of a folder, an upload and a download swapped in whole), rule tests where a fault could come again, and pictures
  of the page's menu and a clash in light and Passenger dark, looked at beside the reference.

## Questions

- Q1 Deleting a folder that holds things — recommendation: allowed, after a question that says how many files and
  folders it holds ("Delete `logs` and the 214 files in it? This cannot be undone."), counted first; nothing is deleted
  until the count is done and the answer given. A link to a folder is deleted as a link; what it points to is never
  touched. — answer: as recommended (owner, 2026-12-17)
- Q2 What a clash asks — recommendation: Replace, Skip, Cancel, with "Do this for the rest" ticked off by default, as
  WinSCP does; a replaced file goes by the same safe swap as a save. No "Keep both". — answer: as recommended (owner, 2026-12-17)
- Q3 Moving files on the server — recommendation: Cut and Paste within the page (and dragging a row onto a folder row)
  move by SFTP's rename, on the same server; Copy and Paste within one server is not offered, since SFTP cannot copy on
  the server and it would download and upload each file. — answer: as recommended (owner, 2026-12-17)
- Q4 Copy as `user@host:/path` — recommendation: yes, beside Copy Path, for `scp` and `rsync`. — answer: yes (owner, 2026-12-17)
- Q5 Changing permissions (chmod), which the first ledger's Q5 also named — recommendation: a Permissions… form of tick
  boxes (read, write, run for owner, group and others) with the number beside it, for one row or many; not recursive.
  It is small and network admins use it. Or leave it for later. — answer: not chosen, so later (owner, 2026-12-17)

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
