# Server Explorer: the leftovers

status: done
branch: feature/server-explorer-leftovers

The Server Explorer's item 4 in `docs/STATUS.md`: what the audit of `2026-12-16-server-explorer.md` left, "small, for later".

## Asks

- A1 (2026-12-17) "we are going to complete the connections and server explorer ones", of which this is the fourth in the
  order kept in `docs/STATUS.md`: focus after Escape in the typed path; the crumbs of a remote file's path bar opening what
  is beside them; times in the server's zone rather than the viewer's.
- A2 (2026-12-25) "Start item 4. Write the leftovers' ledger and fix the paperwork on that branch; no code yet"
- A3 (2026-12-26) Asked to approve the requirement and the three recommendations: "no chnage needed, existing functionality
  works fine"

## What happens today

Read in the code on 2026-12-25, not tried in the running app.

- **Escape.** `PathCrumbs.EndTyping` takes the typed path's field away and gives the keys to nothing. The page is not told,
  so its keys (the arrows, Enter, Backspace, F5) are dead until a click. The test there is
  (`A_click_on_the_crumbs_empty_end_takes_a_typed_path_and_Escape_gives_the_crumbs_back`) looks at the crumbs, not at the keys.
- **Crumbs.** `PathBarController.ShowRemote` gives each part of a remote file's path an action that does nothing, though it
  looks like a button. A local file's part opens a menu of what is beside it: folders as submenus, files to open. The page's
  own crumbs list the folder clicked, and stay as they are.
- **Times.** SFTP gives a time as seconds, with no zone. `SshNetLink` turns it into this computer's local time, for the list;
  the question a clash asks does the same (`ServerFilesWords.Detail`). So a server in another zone shows hours that differ
  from its own `ls -l`, and nothing says so.

## Requirement

Not approved: the owner let all of it go on 2026-12-26 (A3). Nothing was built.

Focus
- [x] ~~R1~~ (A1) — dropped: owner, 2026-12-26. Escape in the page's typed path gives the crumbs back and puts the keys on the list, on the row that was chosen; in an
  empty folder or one that could not be listed, on the page itself. The arrows, Enter, Backspace and Ctrl+L then work with no
  click.
- [x] ~~R2~~ (A1) — dropped: owner, 2026-12-26. Leaving the typed path by a click elsewhere leaves the keys where the click put them.

Crumbs of a remote file (as Q1 is answered)
- [x] ~~R3~~ (A1) — dropped: owner, 2026-12-26. A click on a part of a remote file's path opens a menu of what is beside it on the server, as a local file's does:
  folders first, each a submenu listed only when it is opened, then files, in the page's order.
- [x] ~~R4~~ (A1) — dropped: owner, 2026-12-26. A file chosen there opens as it does from the page, with the same refusals (not text, too large, permission); one
  already open comes to the front.
- [x] ~~R5~~ (A1) — dropped: owner, 2026-12-26. The window never waits on the server: the menu says it is listing until the answer comes, and an answer that comes
  after the menu was closed opens nothing.
- [x] ~~R6~~ (A1) — dropped: owner, 2026-12-26. A folder that may not be listed, or a dropped session, says so in the menu in the server's words. Nothing reconnects
  or asks for a password by itself, and it all goes over the login the file already has.
- [x] ~~R7~~ (A1) — dropped: owner, 2026-12-26. Escape in the menu closes it and gives the keys back to the editor.

Times (as Q2 is answered)
- [x] ~~R8~~ (A1) — dropped: owner, 2026-12-26. The page's times are in the server's zone, summer time included, each as `ls -l` there shows it.
- [x] ~~R9~~ (A1) — dropped: owner, 2026-12-26. The zone is found over the login the page already has, once a session: no command is run and no second login is made.
- [x] ~~R10~~ (A1) — dropped: owner, 2026-12-26. Where the zone cannot be found, the times stay in this computer's zone, as today, and the page works as before.
- [x] ~~R11~~ (A1) — dropped: owner, 2026-12-26. The page says which zone its times are in, in a tip.
- [x] ~~R12~~ (A1) — dropped: owner, 2026-12-26. The question a clash asks gives both times in the zone the page uses, so that the two can be compared.

All
- [x] ~~R13~~ (A1) — dropped: owner, 2026-12-26. The checks a save makes for a file changed on the server compare the same moments as before, whatever zone is
  shown.

## Questions

- Q1 What does a click on a part of a remote file's path do? (a) A menu of what is beside it, as a local file's path bar has;
  (b) it opens the server's page at that folder, which is less to build but takes you away from the file. —
  recommendation: (a), so that the two path bars work alike — answer:
- Q2 Whose zone are the times in? (a) The server's, read over SFTP from where `/etc/localtime` leads (or `/etc/timezone`), and
  this computer's where neither can be read; (b) this computer's, as today and as WinSCP does, with only a tip saying so. —
  recommendation: (a), since the list is laid out as `ls -la` and is read beside the server's logs and terminal. A login
  that sets its own `TZ` would still see other hours in its `ls` — answer:
- Q3 Does any of this get a switch in Settings (`docs/feature-switches.md`)? — recommendation: no; these finish parts that
  are there, and add no feature to turn off — answer:

## Not in this

- Opening a file only root can read (`docs/STATUS.md`, Later).
- More ways to connect, and links in an SSH terminal: items 5 and 6, each a ledger of its own.

## Design

(architect, once the requirement is approved. To be settled there: whether `CanonicalFolderAsync` gives a file's real path
too, as R9 needs for `/etc/localtime`; servers where it is a copy and not a link; and that the zone names are known on Windows.)

## Plan

(main session)

## Review

(reviewer)

## Audit

Dropped before the design; no code was written. What happens today, above, stays as it is by the owner's choice.
