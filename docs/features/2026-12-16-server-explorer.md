# Server Explorer

status: done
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
- A6 (2026-12-16) On D1–D3: "yes, accept all." On saving: "For the files save, use the safer save na, create a new file
  and then swap it, ?"
- A7 (2026-12-16) On D4 (links): "if swap is dangerous, we can keep the inplace ones too. Just that copying should not
  currupt the file. For SSH.NET let go with it as it is widely used".
- A8 (2026-12-16) On Q14 (the backup's place) and R17: "keep that on the place besides the file. and approve r17".

## Requirement

Approved by the owner: 2026-12-16 ("Yes, approve")

How Passenger does it (`103ea8e`): it has no SSH, SFTP or remote files; there is nothing to follow. VS Code's Remote - SSH
and WinSCP are the nearest; neither is copied. A different choice from Passenger is not needed, so nothing goes in
`passenger-decisions.md`.

This is new scope: once approved, `REQUIREMENTS.md`'s Connections section gains a line for it.

### The page

- [x] R1 (A1) — evidence: ServerFilesTests.A_connections_menu_has_Explore_Files_that_asks_for_its_page, Explore_files_opens_a_page_titled_with_the_connection_listing_home, Exploring_again_brings_its_page_to_the_front. A connection's right-click menu in the Connections window has "Explore Files", which opens a page in the editor
  area titled with the connection's name; the page lists the folder it starts in (Q6). Opening it again for the same
  connection brings its page to the front (Q7). (A1)
- [x] R2 (A1, A7) — evidence: ServerFilesTests.Rows_read_as_ls_la_folders_first_hidden_shown_links_with_targets, A_row_shows_the_owner_and_group_names_size_and_date_of_the_file (names from the server's passwd and group, a number where none); RemoteListingTests; UserNamesTests; RealServerTests.A_listing_and_stat_tell_files_folders_and_links_as_the_server_has_them; shot server-page-dark (main session: user and root names, sizes, today's time, www -> folder). The page lists each entry as `ls -la` shows it: permissions, owner, group, size, modified, name, with hidden
  files, folders first and then by name; a link shows `name -> folder` or `name -> file` (SSH.NET cannot read its
  target; amended by D4, owner, 2026-12-16); `..` is not a row (going up is R4). (A1, A7)
- [x] R3 (A1) — evidence: ServerFilesTests.A_crumb_lists_its_folder, Ctrl_L_and_the_empty_end_take_a_typed_path, A_click_on_the_crumbs_empty_end_takes_a_typed_path_and_Escape_gives_the_crumbs_back, A_typed_home_or_relative_path_is_read_from_the_folder_shown; PathCrumbsTests; RemotePathTests. The path is a breadcrumb over the list (`PathCrumbs`): a click on a part lists that folder; a click on the
  breadcrumb's empty end (or Ctrl+L) lets a path be typed, and Enter lists it. (A1)
- [x] R4 (A1) — evidence: ServerFilesTests.Enter_and_double_click_list_a_folder_and_a_link_to_one, Backspace_and_Alt_Up_go_up, F5_and_the_refresh_button_list_again, F5_still_runs_a_script, Back_and_Forward_move_through_the_folders_seen, After_a_denied_folder_the_keys_still_go_up_and_type_a_path_with_no_click; TrailTests. Double-click or Enter on a folder (or a link to one) lists it; Backspace or Alt+Up lists the folder above; a
  refresh button and F5 list the folder again. Back and Forward (the window's own) move through the folders seen. (A1)
- [x] R5 (A1) — evidence: ServerFilesTests.A_denied_folder_says_the_servers_words_and_keeps_the_path, A_missing_path_says_so. A folder that cannot be read, or a path that does not exist, shows an `EmptyState` saying so in the server's
  words ("Permission denied"); the breadcrumb keeps the path asked for. (A1)

### Files in Nibbles' editor

- [x] R6 (A1, A2) — evidence: ServerFilesTests.A_file_opens_coloured_with_its_remote_title_and_tip, A_file_over_the_limit_is_refused_before_it_is_read, A_file_that_is_not_text_is_refused; RemoteTabTests.The_title_tip_colours_and_kind_come_from_the_remote_name. Double-click or Enter on a file opens it in Nibbles' editor, coloured by `Languages.Of` its name; the tab says
  it is remote (`nginx.conf — user@host`) and its tip gives the full remote path. A file too big or not text is refused
  as a local one is, saying why (Q8). (A1, A2)
- [x] R7 (A2) — evidence: ServerFilesTests.Ctrl_S_writes_through_the_same_session, Typing_never_writes_by_itself, A_file_changed_on_the_server_asks_before_overwriting, A_refused_write_says_so_and_keeps_the_edits, Closing_a_changed_remote_tab_asks; RemoteTabTests.Typing_never_writes_by_itself. Saving (Ctrl+S) writes the file back to the server through the same session; it is not autosaved (Q9). A file
  changed on the server since it was opened asks before it is overwritten; a file the user may not write says so plainly
  and keeps the edits in the tab. (A2)
- [x] R8 (A2, A4) — evidence: ServerFilesTests.Nothing_remote_is_written_to_disk, Remote_tabs_and_pages_are_not_restored. A remote file's contents are never written to a local disk (no session restore, no Local History, no temp copy),
  and remote pages and files are not reopened at the next start (Q10). (A2, A4)

### One login a server

- [x] R9 (A4) — evidence: ServerFilesTests.One_login_for_a_page_ten_listings_two_files_and_a_save; RemoteSessionsTests.One_link_a_connection_however_many_hold_it; RealServerTests.One_login_for_a_page_ten_listings_two_files_and_a_save (WSL, real sshd: one Accepted publickey). The page and every remote file of one connection share one SSH session: listing folders, opening and saving
  files makes no new login. A test against a test server counts exactly one authentication over a page, ten listings, two
  opened files and a save. (A4)
- [x] R10 (A4) — evidence: ServerFilesTests.Closing_the_last_page_and_file_closes_the_session; RemoteSessionsTests.Release_at_nought_disposes, Keep_alive_is_thirty_seconds. The session closes when its last page and remote file are closed; it is kept alive while open (a keep-alive
  every 30 s, Q11) so an idle page is not dropped and logged into again. (A4)
- [x] R11 (A4) — evidence: ServerFilesTests.A_refused_login_is_tried_once_and_says_why, A_dropped_session_is_not_reconnected_by_itself, Reconnect_is_one_login; RemoteSessionsTests.Failed_and_dropped_never_connect_again_by_themselves; RealServerTests.A_wrong_passphrase_is_refused_and_says_why. A login that fails (wrong password, key refused, host refused) is never tried again by itself: it stops and says
  why. A session that drops is not reconnected by itself; the page and the status bar offer Reconnect, which is one login.
  (A4)
- [x] R12 (A4) — evidence: ServerFilesTests.An_unknown_key_is_asked_once_and_added, A_changed_key_is_refused_without_asking, The_saved_secret_is_given_once_and_never_written; KnownHostsTests; SshTests.IsPasswordPrompt_is_true_only_for_the_password_itself; RealServerTests.An_unknown_key_is_asked_once_and_remembered_and_a_changed_one_is_refused. The saved password or passphrase is used as the terminal uses it, never written to disk, a command line or a
  log; the server's host key is checked against the user's `known_hosts` as `ssh` checks it, and an unknown key is asked
  about once (Q2). (A4)

### The status bar

- [x] R13 (A3) — evidence: ServerFilesTests.The_status_bar_says_connecting_connected_and_disconnected; shot server-page-disconnected-dark (main session: Disconnected from user@example.test — click to reconnect, at the right of the status bar). While a remote page or file is in front, the status bar shows its session: "Connecting to user@host…" (with
  `WorkingRing`), "Connected to user@host", "Disconnected from user@host — click to reconnect"; a click on the last
  reconnects (R11). (A3)

### Proof

- [x] R14 (A1, A2, A3) — evidence: ServerFilesTests (every test above, against FakeServer); shots server-page, server-page-denied, server-page-disconnected, remote-file in light and dark, looked at by the fix worker and by the main session (server-page-dark, remote-file-light) beside reference/passenger-look.png: the crumbs row under the tab bar as Passenger's, rows at the Explorer's height with its chosen wash and bar, the file's tab and the status bar's items as a local file's, no empty band. A window test for the page, the remote file and the status bar against a test server, and pictures of the page
  (a listing, a refused folder, disconnected) looked at beside the Explorer and the reference. (A1, A2, A3)
- [x] R16 (A6, A7) — evidence: SafeSaveTests (every case the Design names); ServerFilesTests.Saving_says_when_and_why_it_was_written_in_place, A_temporary_file_left_by_a_drop_is_removed_after_Reconnect; RealServerTests.A_save_swaps_a_new_inode_keeps_the_mode_and_leaves_the_text_whole, A_link_is_written_in_place_and_still_points_where_it_did, A_folder_made_read_only_writes_in_place_and_leaves_no_nibbles_file, A_second_hard_link_is_split_by_the_swap. A save writes a new file beside the real one (`.name.nibbles-<random>.tmp`, in the same folder), gives it the
  original's mode, checks its size, and swaps it over the original in one step (OpenSSH's `posix-rename`), so a drop
  mid-save never leaves the file cut short. A link is written in place, which follows it and keeps it a link (amended
  by D4, owner, 2026-12-16: SSH.NET cannot read a link's target). Where the swap would change
  the file (it is owned by another user), or cannot be done (the folder may not be written, the server has no
  `posix-rename`), the file is written in place as R7 says (Q13). A temporary file is removed when the save fails. (A6;
  approved by the owner, 2026-12-16: "Yes, approve R16")
- [x] R17 (A7, A8) — evidence: TextFileTests.Read_then_Encode_gives_back_the_same_bytes; RemoteTabTests.A_remote_save_changes_only_the_edited_line, A_remote_file_of_one_long_line_opens_in_pieces_read_only; SafeSaveTests (the R17 cases); ServerFilesTests.A_failed_save_offers_Restore_after_Reconnect, A_read_back_that_differs_keeps_the_tab_dirty_and_says_so, No_backup_is_said_where_the_folder_is_not_writable; RemotePathRulesTests.Nothing_in_the_remote_library_empties_a_file_or_writes_it_whole; RealServerTests (mark and CRLF round trip swapped and in place, link in a read-only folder, shortened file). No save corrupts the file, swapped or in place. The bytes written keep the file's encoding, byte order mark
  and line endings as read, so an unchanged line is written back byte for byte. After every save the file is read back
  through the same session and compared with what was meant; a difference says so plainly and keeps the edits. Before a
  save in place, the original is copied to a backup (Q14), removed only once the read-back matches; a save that fails or
  drops names the backup, and after Reconnect the page offers to restore it. An in-place write never empties the file
  first: it writes over it, then sets its length. (A7, A8; approved by the owner, 2026-12-16: "approve r17")
- [x] R15 (A5) — evidence: ServerFilesTests.The_path_bar_folds_away_for_a_page_and_shows_a_remote_files_path_with_nothing_in_the_status_bar; DesignRulesTests, KeyRulesTests, MenuRulesTests, LayeringTests, RemotePathRulesTests; the page is a PanelView of PathCrumbs, ToolButtons, rows of ListRow.Content and EmptyState; the shared parts were made in Nibbles.Ui first (group B). The page, its rows, its bar and its states are made only of the window's existing parts and tokens (`docs/look.md`:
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
- Q13 (R16) When the swap cannot keep the file as it was (another user owns it; the folder may not be written; no
  `posix-rename`) — recommendation: write in place, as before, and say so in the save's message ("Saved in place: /etc
  may not be written"), rather than refusing the save or asking each time. Hard links cannot be seen over SFTP: a file
  with a second hard link is split from it by the swap. — answer: as recommended (owner, 2026-12-16)
- Q14 (R17) Where the backup of a save in place goes — recommendation: beside the file (`.name.nibbles-<random>.bak`,
  the original's mode) where the folder can be written; otherwise in the user's own home on the server
  (`~/.cache/nibbles/backups/`, the folder 0700 and the file 0600, so only the user can read a copy of a file from
  `/etc`). Not only in memory: a backup in memory is lost if the window closes before Reconnect. — answer: beside the
  file only, never in the home folder (owner, 2026-12-16, A8). Read from that: where the folder may not be written, no
  backup can be made, so the save goes on in place (never emptied first, read back after) and its message says "no
  backup: /etc may not be written".

## Design

**Read this first: what cannot be met as written, or is taken another way**
- R6 / Q8 "a file too big ... refused as a local one is": a local file has no size limit. `TextFile.Load` reads any size and
  `LargeText` shows a huge one formatted or in pieces; only "not text" (a NUL byte) is refused. So there is no limit to match.
  Reading a 2 GB log over SFTP into memory must not happen, so the design gives remote files a limit of their own, checked
  from the SFTP size before anything is read (D1). "Not text" can only be known from the bytes: they are read into memory
  (never to disk) and refused with a local file's words ("This is not a text file.").
- R2 "owner, group" as names: SFTP (version 3, all OpenSSH offers) gives only the numbers, and SSH.NET drops the server's
  own `ls -l` line (`SftpNameResponse` skips the longname). The page reads the server's `/etc/passwd` and `/etc/group`
  once a session through the same SFTP channel (no shell, no new login) and shows names where they are found, else the
  number, as `ls -n` would. A user from a directory service (LDAP, AD) shows as a number. SFTP has no link count either;
  R2 does not ask for it.
- R14 "a window test ... against a test server": the window tests run headless on Windows and Linux, where a real SSH server
  cannot be counted on. They run against an in-memory test server at the seam the design puts over SSH.NET (below), which
  counts every login. R9's count is also proven against a real OpenSSH `sshd` where one can be started (D2).
- R13 names three states; a failed login is a fourth. The design shows it as "Disconnected from user@host — click to
  reconnect" with the reason in the tip and on the page (D3).
- R4's F5 is already Run Script's key. Both keep it: a key two commands share goes to the one that can run now (a small
  change to the window's key hearing, below). Alt+Up, Backspace and Ctrl+L are the editor's keys, so the page hears them
  itself; they are not window keys (`EditorKeyTests` would fail them, rightly).
- R2's `name -> target` and R16's "a link is saved at its target" cannot be met with SSH.NET as it is. Its public API has no
  readlink and no realpath. `ISftpClient` has neither; `SftpSession.GetCanonicalPath` and `RequestRealPath` are internal.
  So a link's target path cannot be read. What can be had: `Get` (lstat) says it is a link, and `GetAttributes` (stat,
  following it) says whether it leads to a folder and gives its target's mode and owner. `ChangeDirectory` canonicalises a
  folder, after which `WorkingDirectory` is its real path. The design below therefore shows a link as `name ->` with what
  it leads to ("folder" or "file") in place of the path. It saves a link in place, which follows the link and keeps it,
  rather than at its target (D4).
- R17 "an unchanged line is written back byte for byte" rules out two things a local save does:
  - The settings' tidying on save: trim trailing whitespace and add a final newline. It touches lines the person never
    edited, so a remote save does neither, and the earlier `Encoded()` that tidied is withdrawn (D5).
  - `LargeText`'s formatted mode, which shows a one-line file laid out in lines and saves it so ("Editing and saving keep
    this layout"). A remote file of such a line opens in pieces, read only, as a local one does past that size; it is
    never written back.
- No ask is missing from the Requirement. Passenger has no SSH or remote files, so nothing goes in `passenger-decisions.md`.

**How it works, as seen.** In Connections, a right click on a server shows "Explore Files" over Edit and Delete. It opens a
tab in the editor area with the server icon, titled with the connection's name. While it logs in, the page says
"Connecting to user@host…" beside a turning ring, and so does the status bar. Then the page lists the home folder: a bar
along the top holds the breadcrumb (`/` › `home` › `user`) and a refresh button. Under it, one row per entry in the code
font: `drwxr-xr-x  root  root   4096 Dec 16 10:20`, then the icon and the name (a link: `name -> folder` or `-> file`,
D4). Hidden files are
listed, folders come first, then the rest by name. A double click or Enter on a folder lists it, and a click on a crumb
lists that folder. A click on the breadcrumb's empty end, or Ctrl+L, turns it into a field holding the path: Enter lists
what was typed (`~` is the home folder), Escape puts the crumbs back. Backspace or Alt+Up goes up, F5 lists again, and Alt+Left
and Alt+Right (and the title bar's arrows) go back and forward through the folders seen. A folder that cannot be read says
the server's words in the middle ("Permission denied"), with the path asked for still in the crumbs. A row's menu has
Open and Copy Path. A double click or Enter on a file opens it in an editor tab, `nginx.conf — user@host`, coloured by its
name, its tip `sftp://user@host/etc/nginx/nginx.conf`. Ctrl+S writes a new file beside it and swaps it over the old one
(R16). Where that would change the file or cannot be done, it writes in place, and the status bar says so and why. Nothing is autosaved, and a changed tab marks
itself as a local one does. If the file changed on the server since it was opened, Save asks first; a refusal from the
server shows over the editor in plain words and the edits stay. A dropped session says "Disconnected from user@host — click
to reconnect" in the status bar, with a Reconnect link on the page. A click is one login. Nothing remote comes back after a
restart.

**Projects and packages**
- `SSH.NET` (MIT, 2026.0.1, net8.0 target, about 420 M downloads) with its `BouncyCastle.Cryptography` (MIT) and
  `Microsoft.Extensions.Logging.Abstractions` (MIT): versions in `Directory.Packages.props`, all three in
  `THIRD_PARTY_NOTICES.md`.
- A new library **`src/Nibbles.Remote`**: only it takes SSH.NET. It stands on Core and nothing else of ours; the App stands on
  it. Core keeps the logic and the seam (testable with no network, in `tests/Nibbles.UnitTests`, which stands on Core alone),
  and the adapter is the one place SSH.NET's types live. `LayeringTests` gains its row: `Nibbles.Remote` forbids `Avalonia`,
  `Passenger`, `Nibbles.Ui`, `Nibbles.Editor`, `Nibbles.Terminal`, `Nibbles.App`. Core, Ui and Editor forbid `Renci.SshNet`
  and `Nibbles.Remote`. `docs/architecture.md`'s Projects table gains the row.

**Shared parts, made or extended first**
- Core `Remote/RemotePath`: a POSIX path, in its own code: `Combine`, `Parent`, `Name`, `Parts` (for the crumbs), `Expand(typed,
  home, here)` (`~`, relative). A remote path never goes through `Path`, `Paths`, `File` or `Directory`; a rule test holds
  it (R → proof).
- Core `Remote/RemoteEntry` (name, full path, kind: file, folder, link; mode, uid, gid, size, modified; for a link,
  whether it leads to a folder or a file, from stat, since its target's path cannot be read, D4) and `Remote/RemoteListing`: `Sorted(entries)` (folders and links to folders
  first, then by name, case ignored for display and then ordinal), `Lines(entries, names, now)`: each row's
  `ls -la`-style text, padded per listing so the columns line up in the code font, as `ls` pads. This means
  permissions from the mode with the type letter and setuid/sticky, names from `UserNames`, size in bytes, and modified as
  `ls` writes it (`Dec 16 10:20` within six months, `Dec 16  2025` before). `Remote/UserNames`: reads passwd and group text.
- Core `Remote/KnownHosts`: reads `~/.ssh/known_hosts` (and `known_hosts2`), and the system's (`/etc/ssh/ssh_known_hosts`,
  Windows' `%ProgramData%\ssh\ssh_known_hosts`) read only, as OpenSSH does. It reads plain names, `[host]:port`, hashed
  `|1|salt|hash` (HMAC-SHA1), `*` `?` and `!` patterns, `@revoked`, and skips `@cert-authority`. `Check(host, port, type,
  key)` gives Known, Unknown, Changed (with the file and line) or Revoked. `Add` appends one plain line to the user's file
  through `AtomicFile`, keeping every line already there, and makes `~/.ssh` if it is missing. `TypesFor(host, port)`: the
  key types already known, which the link prefers, as `ssh` does, so a known server is checked against the key on file.
- Core `Remote/IRemoteLink` (the seam: one SSH session with its SFTP channel):
  - `ConnectAsync(RemoteLogin)` (one authentication) and `Home`.
  - `ListAsync`, `StatAsync(path, follow)`: lstat, or stat through a link; gives kind, mode with its special bits, uid,
    gid, size and modified.
  - `ReadAsync(path, most)`, also used for every read-back (R17).
  - `WriteOverAsync(path, bytes)` (R17, in place, and never emptied first): open the existing file for writing without
    truncating it, write from offset 0, then set its length to the bytes' length. It replaces the earlier `WriteAsync`,
    which truncated.
  - `CanonicalFolderAsync`: a folder's real path, through `ChangeDirectory`.
  - For R16:
    - `CreateNewAsync(path)`: exclusive create of an empty file; `Denied` where the folder may not be written, `Exists`
      on a clash.
    - `WriteNewAsync(path, bytes)`: writes the empty file just made.
    - `SetModeAsync(path, mode)`: the whole mode, setuid, setgid and sticky included. `Unsupported` where the library
      cannot set a bit.
    - `SetGroupAsync(path, gid)`.
    - `HasPosixRename`: probed once a session and kept.
    - `SwapAsync(from, to)`: `posix-rename@openssh.com`.
    - `DeleteAsync(path)`.
  - The `Dropped` event and `Dispose`.
  The factory `IRemoteLinks.Make(connection)` is unchanged. `RemoteLogin` carries the connection, the secret (or how to ask
  for one), and how to ask about an unknown key. Every failure comes back as one `RemoteFailure` exception with a kind
  (Refused, HostUnknownDeclined, HostChanged, Unreachable, NoSftp, Dropped, Denied, NotFound, Exists, Unsupported,
  TooLarge) and the server's own words.
- Core `Remote/SafeSave` (R16, Q13): the save's steps over an `IRemoteLink`, with no window. It gives `Swapped` or
  `InPlace(reason, detail)`. On `path` with the bytes:
  1. `StatAsync(path, follow: false)`. A link is saved in place (reason Link, D4): SSH.NET cannot read its target, and
     writing through it keeps it.
  2. `HasPosixRename` false: in place (reason NoSwap).
  3. `CreateNewAsync` of `.name.nibbles-<random>.tmp` beside the file (12 random hex digits from
     `RandomNumberGenerator`; `Exists` takes a new name once). `Denied`: in place (reason Folder, the folder named).
  4. `StatAsync` of the temporary file. Its uid is our own uid: SFTP never says who we are, but a file we have just
     made is ours. The original's uid differs: delete it, in place (reason Owner, the owner's name from `UserNames`).
     Its gid differs: `SetGroupAsync` to the original's. Refused (we are not in that group): delete it, in place
     (reason Group).
  5. `SetModeAsync` to the original's mode before a byte is written, so a file kept private is never readable by others
     even for a moment. `Unsupported` or refused: delete it, in place (reason Mode).
  6. `WriteNewAsync`, then `StatAsync`: the size must be the bytes' length, else delete it and fail ("the server kept
     n of m bytes"). Then the temporary file is read back (R17). If it differs, delete it and fail with Mismatch; the
     original is untouched, so a bad copy is never swapped in.
  7. `SwapAsync(temp, path)`: one step. Refused by the server: delete it, in place (reason Swap, the server's words).
  8. Read `path` back (R17). If it differs, it fails with Mismatch: "nginx.conf on the server does not hold what was saved
     (it differs from byte n)". The tab stays dirty. A difference here can only be another writer, since the copy
     matched before the swap.
  - Any other failure deletes the temporary file and passes the failure on. A drop cannot delete it: the outcome names it,
    and the controller deletes it after the next Reconnect if it is still there.
  - Each in-place reason is checked before the original is touched.
  - **In place** (R17, Q14). For a link, `path` is the link and every read and write goes through it (SFTP's open follows
    a link):
    1. A backup beside the file: `.name.nibbles-<random>.bak` in the folder that holds `path` (for a link, beside the
       link, as Q14 says "beside the file").
       - It is made by `CreateNewAsync`, exclusive; `Exists` takes a new name once.
       - `SetModeAsync` gives it the original's mode, read by `StatAsync(path, follow: true)` (a link's target's mode)
         before a byte goes in.
       - It holds the file's text as it is now: `ReadAsync(path)`, which for a link is the target's text, never the link.
         That read is after the change check, so it is what the save is about to replace.
       - `WriteNewAsync`, then the backup is read back and compared. A backup that differs is deleted, and the save
         stops, saying so, before the file is touched.
       - Where `CreateNewAsync` is denied (the folder may not be written), there is no backup and the save goes on. The
         outcome carries NoBackup, and the message says "no backup: /etc may not be written".
    2. `WriteOverAsync(path, bytes)`: never emptied first.
    3. Read `path` back. It matches: delete the backup, done. It differs: keep the backup and fail with Mismatch, naming
       the backup.
    - A failure or drop after step 1 keeps the backup and names it in the outcome (`Backup(folder, name)`); the
      controller keeps it until it is restored or let go.
  - **Restore(path, backup)**: reads the backup and writes it back by `WriteOverAsync`, never emptied first and with no
    second backup (the backup is the safe copy). Then `path` is read back and compared with the backup's bytes. The
    backup is deleted only on a match; otherwise it stays and is named.
  - **Compared how:** byte for byte, the whole file. Both sides are in memory and at most `RemoteLimits.LargestFile`
    (10 MB, D1). A hash would add nothing, and it would hide where they differ, which the message gives as the first
    byte that differs.
- Core `Remote/RemoteSessions` (one per window) and `RemoteSession`: `Acquire(connection)` gives the connection's one
  session, counting holders (the page, each remote file), and `Release` closes it at nought (R10). `State` (Connecting,
  Connected, Disconnected with why) and `Changed`. The first `Acquire` and `ReconnectAsync` alone log in (R11): nothing
  retries, and an operation on a dropped session throws Dropped at once. Operations run one at a time (a `SemaphoreSlim`),
  and SFTP requests are not interleaved. The keep-alive is `RemoteTiming.KeepAlive` (30 s), given to the link.
- Core `Remote/RemoteLimits.LargestFile` (D1) and `Ssh.IsPasswordPrompt(prompt)` beside `Ssh.Classify`: which
  keyboard-interactive prompt the saved password answers.
- Core `Text/TextFile`: `Read(bytes, named)` and `Encode(text, encoding)` made public from `Load`/`Save`'s own code, so a
  remote file is decoded and encoded exactly as a local one (encoding marks, NUL refusal, Windows-1252 fallback). Why an
  unchanged line comes back byte for byte (R17):
  - `Read` keeps the encoding it found, the byte order mark included: `UTF8Encoding(true)` and `UnicodeEncoding` with a
    mark, or none. `Encode` writes `Encoding.GetPreamble()`, so the mark is there exactly when it was read with one.
  - The text keeps its line breaks as they were, since nothing converts them on reading. `EditorTab` puts the text in
    with `Document.Rewrite`, and the document's `LineEnding` is only the one new lines take, so CRLF, LF, CR and mixed
    endings all stay. Only Convert Line Endings, the person's own choice, changes them.
  - Every decoder and encoder throws on a character it cannot take (`ExceptionFallback`). A text that cannot be written
    in its own encoding is refused before anything is sent, never written with `?`.
  - Windows-1252 maps every byte to one character and back; the worker checks its five unassigned bytes in the test.
  Test: `TextFileTests.Read_then_Encode_gives_back_the_same_bytes`, a `[Theory]` over UTF-8 with and without a mark,
  UTF-16 LE and BE, UTF-32 LE, Windows-1252 with all 256 bytes, LF, CRLF, CR, mixed endings, no final newline, and a
  UTF-8 file with a bad sequence (read as 1252).
- Core `State/Trail<T>`: back and forward through what was seen (`Visit`, `Back`, `Forward`, `CanGoBack`, `CanGoForward`),
  generic as `MostRecent<T>` is; the page's folders are one.
- `Nibbles.Remote`: `SshNetLinks : IRemoteLinks` and `SshNetLink : IRemoteLink` over SSH.NET's `SftpClient`, with
  `KeepAliveInterval`, `HostKeyReceived` checked by `KnownHosts` (an unknown key is asked through `RemoteLogin`, waited for
  on SSH.NET's thread, never the UI's; the connect is started on the thread pool), `ErrorOccurred` raising `Dropped`, and
  the auth methods by connection: a key file (`PrivateKeyFile`, its passphrase saved or asked before connecting), or the
  password method then keyboard-interactive. The saved secret goes to one prompt, once: a second password prompt in the
  same login is not answered, so a wrong password is sent once, as the terminal's `AskPass` does. Other prompts (a code)
  are asked of the person. SSH.NET's logging is never set up. `NoSftp` comes from the subsystem refusal (Q12).
  - R16 through SSH.NET's own API, as read in its source:
    - `SwapAsync` is `RenameFile(from, to, isPosix: true)`, run on the thread pool, since `RenameFileAsync` has no posix
      option.
    - `RequestPosixRename` throws `NotSupportedException` before sending anything when the server did not offer
      `posix-rename@openssh.com`. The extension list is private.
    - So `HasPosixRename` is probed once a session: a posix rename of a name that does not exist. `NotSupportedException`
      means false; "No such file" means true.
    - `CreateNewAsync` is `OpenAsync(path, FileMode.CreateNew, FileAccess.Write)`.
    - `SetModeAsync` and `SetGroupAsync` are `SetAttributes` with the attributes read from the file, changed.
      `SftpFileAttributes.GetBytes` sends only the fields changed since it was read (`IsSizeChanged`,
      `IsPermissionsChanged`, and so on), so a mode change sends no owner. `SetPermissions(short)` takes four digits,
      and `IsUIDBitSet`, `IsGroupIDBitSet` and `IsStickyBitSet` have setters, so setuid, setgid and sticky are copied
      too. `Unsupported` then stays only for a server that refuses one.
    - `WriteOverAsync` is `OpenAsync(path, FileMode.Open, FileAccess.Write)`, which in SSH.NET's flag mapping adds no
      truncate (`FileMode.Open: break`). Then a write from position 0, then `SftpFileStream.SetLength(bytes.Length)`. That
      is an FSTAT, then an FSETSTAT carrying only the size, since only `Size` changed, so no chown is sent that a file of
      another owner would refuse. It is not `Create` or `Truncate`, which do truncate, nor `WriteAllBytes`.
      `RemotePathRulesTests` also fails `FileMode.Create`, `FileMode.Truncate`, `WriteAllBytes`, `WriteAllText` and
      `UploadFile` anywhere in `src/Nibbles.Remote/`.
    - `DeleteAsync` is `DeleteFileAsync`.
    - `CanonicalFolderAsync` is `ChangeDirectoryAsync`, then `WorkingDirectory`. Every other call takes an absolute path,
      under the session's one-at-a-time lock, so the moved working folder changes nothing else.
- Ui `StatusItem.Working` (a `WorkingRing` before the words while true) and `EmptyState.Working(text)` (the same in a
  panel). Any feature that waits on something can use them.
- Ui `ListRow.Content(..., before: string?)`: a lead text in the `code` and `muted` classes before the icon, for a row whose
  facts come first (here the `ls` columns).
- Ui `PathCrumbs.Typing(current, go)`: a click on its empty end, or `BeginTyping()`, puts a `SearchBox` in its place holding
  `current()`. Enter runs `go(text)`, and Escape or leaving the field gives the crumbs back. Any breadcrumb can take a typed
  path.
- Ui `ListActs.Up`: Backspace (where the list has no `Remove`) and Alt+Up, no other modifier: the level above. `ListKeys`
  names its keys as it names `EditKeys`.
- Editor `EditorTab.OpenRemote(name, key, title, text, encoding, fontSize)`: an editor tab with no file on disk. `IsRemote`
  is true. `Path` is the `sftp://` key (never a local path), and `Title` is `nginx.conf — user@host` (with ` ⚠` while
  refused). Colours, icon and Markdown come from the name. There is no autosave and no save on losing focus; `Save`,
  `CheckDisk`, `Reload` and `Overwrite` do nothing, and `Written` is never raised (Local History hears it). There is no
  `.editorconfig` lookup, no Run gutter, and a Markdown preview has no folder (its pictures beside it are not loaded).
  `Encoded()` gives `TextFile.Encode` of the text as it stands, untidied (R17, D5). A line too long opens in pieces, read
  only, never formatted (R17). `MarkSaved()`,
  `Refuse(why)` and `Replace(text, encoding)` (read again from the server) complete it. A local `EditorTab` is
  unchanged.
- App `Shell/MainWindow.Actions.cs` `HearAction`: of the commands a key matches, the first that can run takes it; where none
  can, the first does, as today. F5 is then Run Script in a script and Refresh on a page.

**The feature**
- `src/Nibbles.App/ServerFiles/` (`Nibbles.App.ServerFiles`):
  - `ServerFilesController(IServerFilesHost)` owns the window's `RemoteSessions` (made from `IRemoteLinks`; the App gives
    `SshNetLinks`, a test its fake), the open pages (one per connection, Q7) and remote tabs. Its parts:
    - `Explore(connection)`: brings the connection's page to the front, or makes it and acquires the session.
    - `Open(entry)`: `StatAsync`, then refuse over the limit before any read; otherwise `ReadAsync`, `TextFile.Read`
      (refusing NUL), `EditorTab.OpenRemote` and the stamp (modified, size) kept. A file already open is brought forward.
    - `SaveAsync(tab)`: `StatAsync`. If the stamp differs, it asks Overwrite, Reload from Server or Cancel.
      - Then `SafeSave` with `Encoded()`, then `MarkSaved`, and the new stamp is read.
      - The status bar says "Saved nginx.conf". After an in-place write it says why, in Q13's words:
        - "Saved in place: /etc may not be written"
        - "Saved in place: nginx.conf is owned by root"
        - "Saved in place: nginx.conf belongs to the group www-data"
        - "Saved in place: its mode could not be copied"
        - "Saved in place: nginx.conf is a link"
        - "Saved in place: the server cannot swap files"
        - "Saved in place: the swap was refused (<server's words>)"
      - Denied on the in-place write gives
        `Refuse("You may not write nginx.conf on user@host (Permission denied). Your edits are kept.")`.
      - A drop says reconnect to save, and names a temporary file left behind ("…; .nginx.conf.nibbles-3f9a.tmp may be
        left in /etc and is removed after Reconnect"). In either case the tab stays dirty.
      - R17's words:
        - Where there was no backup, the in-place message adds it: "Saved in place, no backup: /etc may not be written".
        - A read-back that differs gives `Refuse("nginx.conf on the server does not hold what was saved (it differs from
          byte 1,204). Your edits are kept; the file before the save is in /etc/.nginx.conf.nibbles-3f9a.bak.")`.
        - A failed or dropped save in place names the backup the same way.
      - The controller keeps each backup left behind, per session, with its file, until it is restored or let go.
      - After Reconnect, the page shows a `Banner` over its list: "A save of nginx.conf did not finish. The file before
        it is in /etc/.nginx.conf.nibbles-3f9a.bak." It offers Restore (`SafeSave.Restore`, then a reload of the open
        tab if it is unchanged), Keep the Backup (the banner goes and the file stays on the server) and Delete Backup.
        The tab's own banner (`ShowProblem`) offers Restore too.
      - The backups and temporary files left behind are kept in memory only (R8). If the window closes first, they stay
        on the server, as the message said.
    - `CloseAsync(tab)`: a changed remote tab asks Save, Don't Save or Cancel (Q9).
    - `Release` on every close. `Reconnect()`. `Back`, `Forward`, `CanGoBack`, `CanGoForward` for the page in front.
    - `Status(tab)`: the words, tip and ring for the status bar.
    Login: the saved secret from `Secrets.RevealAsync` (read again at each login, held only for it), else asked once
    (`Dialogs.AskSecretAsync`). An unknown key asks once, with ssh's words and the SHA256 fingerprint ("Trust and connect",
    as Connect asks), and on yes `KnownHosts.Add`. A changed key is refused with ssh's own warning and the file and line.
    Nothing is asked then.
  - `ServerPage : ITab`: glyph `IconKeys.Server`. `Path` is the folder's `sftp://` key (the tab's tip). Its `View` is a
    `PanelView`: `AddBar` of a `ToolbarRow` (`PathCrumbs` with `Typing`, `ToolButtons.Of(IconKeys.Rerun, …)`), then a
    `rows` list of `ListRow.Content` rows (`before` = the `ls` text, icon `FileLook.Folder` or `FileLook.File(name)`,
    name, a link's `-> folder` or `-> file` as the detail, D4) and an `EmptyState` over it. The empty state shows connecting (`Working`),
    refused or missing folder (the server's words), disconnected (Reconnect link), no SFTP ("This server does not offer
    SFTP", link "Log in in a terminal" to Connections' Connect) and an empty folder. `ListKeys.Act` with `Open` and `Up`.
    The view hears Ctrl+L and Alt+Up by `KeyWords` from `Shortcuts`, on the tunnel. The row menu is `ListMenus`: Open,
    Copy Path (the POSIX path, through the window's `CopyText`, so Paste from History has it). The folders seen are a
    `Trail<string>`.
  - `ServerFilesWords.cs`: every word: the menu item, page states, status words, dialogs, refusals, the limit's words.
  - `IServerFilesHost` (`Shell/MainWindow.ServerFiles.cs`): `Owner`, `FontSize`, `Show(ITab)`, `Configure(EditorTab)` (the
    editor's own hooks only), `CopyText`, `Connect(connection)` (Connections' login in a terminal), `Say`, `ShowStatus()`.
- Connections: `ConnectionsPanel`'s menu gains "Explore Files" first (`ListMenus.Item`, `ExploreRequested`).
  `ConnectionsController` takes `ServerFilesController` (as it takes Terminals) and passes the connection on.
- `Ui/Shortcuts.cs`: `RefreshFolder = "F5"`, `FolderUp = "Alt+Up"`, `TypePath = "Ctrl+L"` (Backspace is `ListKeys`').
  `MainWindow.Actions.cs`: `RefreshFolder` (`Can`: a page in front), `FolderUp` and `TypePath` (`Heard = false`: the page
  hears them), `Reconnect` (`Can`: the remote session in front is disconnected), each with `Why`. All are `PaletteOnly`:
  the page has its own buttons and keys. `Back` and `Forward` go to the page's trail while a page is in front, else the
  places, as do the mouse's side buttons. `EditorKeyTests` gains an `OnPages` list (heard only on a page, where no
  editor is) for `FolderUp` and `TypePath`.
- `MainWindow.Status.cs`: `serverStatus = StatusBar.Add(…, click: Reconnect)`. It is shown while a page or remote file is
  in front (`Working` while connecting) and its click only reconnects when disconnected.

**Remote files in the window.** A remote tab is an `EditorTab`, so it keeps the editor's keys, menu, find and replace, Go to
Line, the caret, line ending, encoding (Reopen as reads again from the server; Save as changes the next save), indentation
and language items, Structure and Paste from History. The window's local-file work skips it by `IsRemote`, in one place
each:
- `ITabsHost.Opened` is not called for it, so it gets no Local History, change marks, problems, bookmarks or language server.
- `navigation.Watch` and `Shown` skip it, so it never enters the place history.
- Recent files, closed tabs (Reopen Closed), session (`RememberSession`), the path bar (shows nothing), Explorer's follow
  and `CheckDisk` on activation all skip it.
- Run Script: `Shells.ForScript` is never asked.
- `SaveActive`, Save All, `TabsController.Close`, Close All and Others, and `CanLeave` go to the controller for remote tabs.
  Leaving the folder or the window with a changed remote tab asks, as an untitled file does.
- `ShowProblem` shows a remote refusal with the controller's actions (Save Again, Reload from Server), not Reload from
  Disk.
- The tab menu's Copy Path copies the remote path. Show in File Manager and Open Terminal Here are greyed, saying why.
`ServerPage` closes through `TabsController.Close` (released through the host). Pages and remote tabs belong to the window
and close with its folder.

**R item → proof** (window tests in `tests/Nibbles.Tests/Window/ServerFilesTests.cs` against the in-memory server
`FakeServer`, one class compiled into both test projects as a linked source file, counting logins, listings, reads and
writes; unit tests in `tests/Nibbles.UnitTests/` as named)
- R1: `Explore_files_opens_a_page_titled_with_the_connection_listing_home`; `Exploring_again_brings_its_page_to_the_front`
  (one page, one login).
- R2: `Rows_read_as_ls_la_folders_first_hidden_shown_links_with_targets` (the row's texts and order; `..` absent). Unit
  `RemoteListingTests` (sort, permissions with setuid/sticky/type letters, padding, the two date forms), `UserNamesTests`
  (names, a number where none).
- R3: `A_crumb_lists_its_folder`; `Ctrl_L_and_the_empty_end_take_a_typed_path` (`~`, relative, Escape). Unit
  `RemotePathTests`.
- R4: `Enter_and_double_click_list_a_folder_and_a_link_to_one`; `Backspace_and_Alt_Up_go_up`;
  `F5_and_the_refresh_button_list_again` (a listing counted); `F5_still_runs_a_script` (the shared key);
  `Back_and_Forward_move_through_the_folders_seen` (keys and the title bar's buttons). Unit `TrailTests`.
- R5: `A_denied_folder_says_the_servers_words_and_keeps_the_path`; `A_missing_path_says_so`. Shot `server-page-denied`.
- R6: `A_file_opens_coloured_with_its_remote_title_and_tip`; `A_file_over_the_limit_is_refused_before_it_is_read` (no read
  counted); `A_file_that_is_not_text_is_refused`.
- R7: `Ctrl_S_writes_through_the_same_session`; `Typing_never_writes_by_itself` (past `Timing.Autosave` and a lost focus, no
  write); `A_file_changed_on_the_server_asks_before_overwriting` (Cancel keeps it; Overwrite writes);
  `A_refused_write_says_so_and_keeps_the_edits`; `Closing_a_changed_remote_tab_asks`. Unit `TextFileTests` (Read and Encode
  as Load and Save).
- R8: `Nothing_remote_is_written_to_disk` (a marker text opened, edited and saved; then no file under `NIBBLES_HOME`, the
  test's folder or the temp folder changed since the start holds it); `Remote_tabs_and_pages_are_not_restored` (a new
  window from the saved session makes no login, and `session.json`, Local History and Recent Files hold no `sftp://`).
- R9: `One_login_for_a_page_ten_listings_two_files_and_a_save` (`FakeServer` counts one). Unit
  `RemoteSessionsTests.One_link_a_connection_however_many_hold_it`. Against a real server: `RealServerTests` in
  `tests/Nibbles.Tests` (D2). It starts OpenSSH's `sshd` as the user on a free port with a throwaway host key and an
  authorised key with a passphrase, runs the same steps through `SshNetLink`, and counts `Accepted publickey` in sshd's
  verbose log: exactly one. It is skipped, saying so, where `sshd` is not found.
- R10: `Closing_the_last_page_and_file_closes_the_session` (the page closed with a file open keeps it). Unit
  `Release_at_nought_disposes`, `Keep_alive_is_thirty_seconds` (given to the link).
- R11: `A_refused_login_is_tried_once_and_says_why` (refresh after it makes no login, Try Again makes one);
  `A_dropped_session_is_not_reconnected_by_itself` (listing and saving after it say so, no login); `Reconnect_is_one_login`
  (the page link, the status bar and the palette). Unit `Failed_and_dropped_never_connect_again_by_themselves`.
- R12: Unit `KnownHostsTests` (plain, hashed, `[host]:port`, patterns and negation, revoked, cert-authority skipped, changed
  with its line, `Add` keeps the file and appends one line), `SshTests.IsPasswordPrompt`. Window:
  `An_unknown_key_is_asked_once_and_added` (Reconnect then asks nothing); `A_changed_key_is_refused_without_asking`;
  `The_saved_secret_is_given_once_and_never_written` (the fake sees it once; no file holds it).
- R13: `The_status_bar_says_connecting_connected_and_disconnected` (the ring shown while connecting; the click reconnects;
  hidden with a local file in front).
- R14: the tests above; `Rig.Shot` of `server-page`, `server-page-denied`, `server-page-disconnected` and `remote-file`, in
  light and Passenger dark, looked at beside the Explorer's rows and `reference/passenger-look.png`. What was compared goes
  in the evidence.
- R16: Unit `SafeSaveTests` against the fake, which keeps a tree of files with inode numbers, owners, groups, modes and
  links, our own uid, and switches for each case:
  - `Swaps_a_new_file_with_the_mode_over_the_original`: new inode, mode 0640 and setgid kept, the same text, the order
    create, mode, write, size, swap.
  - `The_temporary_file_is_named_beside_and_hidden`: `.name.nibbles-<12 hex>.tmp`.
  - `A_link_is_written_in_place_and_stays_a_link`.
  - `Another_owner_writes_in_place_and_leaves_no_temporary_file`.
  - `Another_group_is_set_or_writes_in_place`.
  - `A_folder_not_writable_writes_in_place`.
  - `No_posix_rename_writes_in_place_and_makes_no_temporary_file`.
  - `A_mode_that_cannot_be_copied_writes_in_place`.
  - `A_short_write_fails_and_deletes_the_temporary_file`.
  - `A_refused_swap_deletes_it_and_writes_in_place`.
  - `A_drop_mid_save_leaves_the_original_whole_and_names_the_temporary_file`.
  - `The_probe_is_made_once_a_session`.
  Window (`ServerFilesTests`): `Saving_says_when_and_why_it_was_written_in_place` (each Q13 message in the status bar);
  `A_temporary_file_left_by_a_drop_is_removed_after_Reconnect`. Against a real server (`RealServerTests`, D2): a save
  swaps (a new inode, the mode 0640 kept, the text whole); a link is written in place and still points where it did; a
  folder made read-only (0555) writes in place and leaves no `.nibbles-` file; and
  `A_second_hard_link_is_split_by_the_swap` records Q13's accepted cost. Another owner, no `posix-rename` and a drop
  mid-save are proven on the fake only. A user-run `sshd` cannot make a file of another user, and OpenSSH always offers
  the extension.
- R17:
  - Unit `TextFileTests.Read_then_Encode_gives_back_the_same_bytes` (above).
  - Editor test (group C) `A_remote_save_changes_only_the_edited_line`: a CRLF file with a mark and trailing spaces, one
    line edited, with Trim on Save on; `Encoded()` differs from what was read in that line alone. With it,
    `A_remote_file_of_one_long_line_opens_in_pieces_read_only`.
  - Unit `SafeSaveTests`, against `FakeServer`'s new switches: `ReadBackDiffers(path)` (one read returns other bytes),
    `DropMidWrite(afterBytes)` (the link drops partway through a write), and a length history of every file (each
    length it had, in order):
    - `Every_save_is_read_back_swapped_or_in_place`.
    - `A_copy_that_reads_back_wrong_is_never_swapped_in`.
    - `A_file_that_reads_back_wrong_after_the_swap_says_so`.
    - `In_place_makes_the_backup_first_exclusively_with_the_mode`.
    - `The_backup_is_removed_only_after_the_read_back_matches`.
    - `A_read_back_that_differs_keeps_the_backup_and_names_it`.
    - `In_place_never_empties_the_file`: the length history never goes under the shorter of the old and new lengths
      before the end, and no open asks to truncate.
    - `A_drop_mid_write_keeps_the_backup_and_names_it`.
    - `No_backup_where_the_folder_is_not_writable_and_it_says_so`.
    - `A_links_backup_is_beside_the_link_and_holds_its_targets_text`.
    - `Restore_writes_the_backup_back_reads_it_back_then_deletes_it`.
    - `A_restore_that_reads_back_wrong_keeps_the_backup`.
  - Window (`ServerFilesTests`): `A_failed_save_offers_Restore_after_Reconnect` (the page's banner and the tab's; Restore
    puts the old text back on the fake and the tab reloads); `A_read_back_that_differs_keeps_the_tab_dirty_and_says_so`;
    `No_backup_is_said_where_the_folder_is_not_writable`.
  - Rule: `RemotePathRulesTests` fails a truncating open or a whole-file write in `src/Nibbles.Remote/`.
  - Against a real server (`RealServerTests`, D2):
    - A UTF-8 file with a mark and CRLF endings, one line edited, is the same bytes but that line after a swapped save
      and after an in-place one.
    - In place, through a link and in a folder made read-only, the bytes are right, the link stays a link, and no
      `.nibbles-` file is left.
    - `SetLength` shortens a file that got shorter, and only the size is sent: the file's owner and times are untouched
      but for the write's.
- R15: built from the parts named above, the new ones in `Nibbles.Ui` first. Rule tests: `DesignRulesTests`, `KeyRulesTests`
  (any new class in `StyleClasses` and styled), `MenuRulesTests` (the four actions `PaletteOnly`), `ClipboardRulesTests`
  (Copy Path through `CopyText`), `EditorKeyTests` (`OnPages`), `LayeringTests` (the new row). New rule test
  `RemotePathRulesTests`: no `Path.`, `Paths.`, `File.` or `Directory.` in `src/Nibbles.App/ServerFiles/`, Core's
  `Remote/Remote*.cs` and `src/Nibbles.Remote/`. `KnownHosts.cs`, which reads local files, is the one exception named,
  and the rule fails an exception that is no longer needed.

**Risks**
- A listing shows each time in the viewer's local time, as WinSCP does: SFTP gives the modified time as a count of seconds
  and no server time zone. `ls` on the server would show the server's local time, so the two can differ by the zone's offset
  (the six-month rule for the time of day or the year is the same, judged on the viewer's clock).
- The window's many `Active`/`EditorTab` uses treat an editor as a local file. Each one the design names skips a remote
  tab; one missed would do local work on an `sftp://` key (on Linux such a string is a valid relative path).
  `Nothing_remote_is_written_to_disk` and the restore test catch the writes; a missed read shows only as a fault.
- The swap (R16) keeps the text, the mode, the owner and the group, and nothing more. These are lost or split:
  - A second hard link is split from the file: SFTP v3 shows no link count, so it cannot be seen first (Q13 accepts it).
  - ACLs, extended attributes and an SELinux label are lost: none can be seen over SFTP.
  - A program holding the old file open keeps reading the old text.
- A drop between making the temporary file and the swap leaves `.name.nibbles-<random>.tmp` beside the file. The original
  stays whole. The temporary file is removed after the next Reconnect in this window. If the window closes first, it
  stays on the server, named in the message.
- Writing in place (the Q13 cases and every link, D4) is not atomic. A drop mid-write leaves the new text's start over the
  old text's end, never an empty file. The backup holds the file as it was and is offered to restore, and the edits stay
  in the tab, so Ctrl+S after Reconnect writes them whole.
- Where the folder may not be written there is no backup (Q14). A drop mid-write there leaves the file mixed with nothing
  to restore from, beyond the edits still in the tab. The message says "no backup" before that risk is taken, not after.
- A backup is ours, in our group, with the original's mode. A copy of `/etc/x` (0640 `root:www-data`) is then readable by
  our own group in place of www-data. It lives only until the read-back matches, unless a save fails.
- The read-back proves what the server gives back through the same session, not what reached its disk (an NFS mount or a
  server's cache could differ). A writer between our write and our read-back shows as a mismatch, which is said, not
  hidden.
- A backup or temporary file left on the server when the window closes before Reconnect stays there; its name was in the
  message. Nothing on the next start remembers it (R8).
- D5 (no tidying on a remote save) means Trim on Save does nothing for remote files.
- Our uid is known only from the temporary file, so "another owner" is learnt by making it, then deleting it. Where the
  folder cannot be written, the reason given is Folder even if the owner differs too.
- SSH.NET can set setuid, setgid and sticky (read in its source). A server that refuses one leads to an in-place save
  (reason Mode), and the save stays safe.
- The change check is modified time (whole seconds in SFTP v3) and size: a change in the same second at the same size is
  not seen.
- Asking about an unknown key blocks SSH.NET's thread on the person's answer. It must never be the UI thread; a deadlock
  shows only if a later SSH.NET raises the event on the caller's thread.
- Password and keyboard-interactive logins cannot be proven against a real `sshd` run as a user (it needs root to check a
  password). They are proven only at the seam, and "a wrong password is sent once" across the two methods only by the
  adapter's own code and review.
- Keys SSH.NET cannot read (FIDO `sk-` keys) are refused with its words, while the terminal can still use them; ssh-agent
  and `~/.ssh/config` are not used (Q4).
- The page's `PanelView` stands in the editor area, not a dock. Tests that find "the" `PanelView` may need the type they
  mean, and the page's ground may differ from a side window's. The pictures tell.
- Two windows on one server are two logins (one session per window), as is the terminal (Q3).
- Editing a connection while its page is open takes effect at the next login; deleting it leaves the page until closed.

**A plan-ready breakdown** (no file in two groups)
- A, Core and `Nibbles.Remote` (now): the Core types above, `TextFile` `Read` and `Encode`, `State/Trail.cs`, the new project
  and `Nibbles.slnx`, `Directory.Packages.props`, `THIRD_PARTY_NOTICES.md`, `LayeringTests`, `FakeServer` (with the files,
  inodes, owners and switches R16 and R17 need: `ReadBackDiffers`, `DropMidWrite`, the length history), the unit tests,
  `TextFileTests`' round trip, `SafeSaveTests` and `RealServerTests` (R16's and R17's real cases included).
  `Remote/SafeSave.cs`, with the backup, the read-back and `Restore`, is A's. The controller in D only calls it, words
  its outcome and offers Restore. The `RemotePathRulesTests` truncation rule is D's, with the rest of that test.
- B, Ui (now, alongside A): `StatusItem`, `EmptyState`, `ListRow`, `PathCrumbs`, `ListKeys`, any style class and its style,
  and their tests in `tests/Nibbles.Tests`.
- C, Editor (now, alongside A and B): `EditorTab*.cs` and `CodeEditors` (colours by name), and the tests that a remote tab
  never writes by itself, that `Encoded` changes only the edited line, and that a remote file of one long line opens in
  pieces. `TextFile.Encode` is A's, so C's `Encoded` calls a stand-in of the same shape until A lands, or C starts after
  A's `TextFile` change, which is the one file between them. It takes text and encoding, so it needs nothing of A.
- D, the App (after A, B and C):
  - New: `ServerFiles/`, `Shell/MainWindow.ServerFiles.cs`, `ServerFilesTests`, `RemotePathRulesTests`.
  - Changed: `Connections/*`, `Shell/MainWindow.*.cs` and `TabsController`, `Ui/Shortcuts.cs`, `EditorKeyTests`, the App's
    project reference, `docs/architecture.md`, `docs/look.md`, and `REQUIREMENTS.md`'s Connections line.
  - The shots. Large; if split, the page and controller go first and the window's remote-tab skips second.

**Open points**
- D1 A limit for remote files (R6 cannot be met as written: a local file has none). Recommendation: 10 MB
  (`RemoteLimits.LargestFile`), checked from the SFTP size before reading. Words: "nginx.log is 48 MB; files over 10 MB
  are not opened from a server. The terminal can page through it." Find in Files passes over files above 5 MB on the same
  reasoning. — answer: as recommended (owner, 2026-12-16)
- D2 The real-server test. Recommendation: start OpenSSH's own `sshd` as the user on a free port (no root, a throwaway key,
  the test's own config with `internal-sftp`). It runs on Ubuntu CI and in WSL once `openssh-server` is installed there
  (a download, which needs the owner's OK). It is skipped, saying so, on Windows (Windows' OpenSSH server is not
  installed by default). The window tests stay on the in-memory server everywhere. Not a container: Docker is not on the
  Windows CI runner or, as far as is known, the owner's machine. — answer: as recommended, `openssh-server` may be
  installed in WSL (owner, 2026-12-16)
- D3 A failed login in the status bar (R13 names three states). Recommendation: "Disconnected from user@host — click to
  reconnect", the reason in its tip and on the page with Try Again, rather than a fourth wording. — answer: as
  recommended (owner, 2026-12-16)
- D4 Links: SSH.NET cannot read a link's target. Its public `SftpClient` has no readlink or realpath (both internal). So
  R2's `name -> target` and R16's "saved at its target" cannot be met as written.
  - (a) Keep SSH.NET. A link row shows `name -> folder` or `-> file`, from stat. A link is saved in place, which follows
    it and keeps it, saying "Saved in place: nginx.conf is a link". R2 and R16 are amended to say so.
  - (b) Change to `Tmds.Ssh` (MIT, by the author of the `Tmds.DBus` Nibbles already ships). It has `GetLinkTargetAsync`
    and `GetRealPathAsync`, and runs a command on the same connection. It reverses Q1, is far less used than SSH.NET,
    and has no posix-rename option shown in its API, so R16's swap would need checking again.
  - Recommendation: (a), because the save stays safe either way and the library the owner chose stays. (b) is the way
    if seeing targets matters more.
  - Answer: (a), SSH.NET kept; R2 and R16 amended (owner, 2026-12-16, A7). The owner added R17: no save may corrupt the
    file. It is designed above.
- D5 Tidying on save for remote files (R17). Trim trailing whitespace and the final newline, from the settings, change
  lines that were never edited, which R17 forbids. Recommendation: a remote save does neither. The bytes written are the
  text as it stands, and an `.editorconfig` is not read anyway. The settings' tip says they apply to local files only.
  — answer: "Yes, skip tidying" (owner, 2026-12-16)

## Plan

Four groups, one `worker` each, from the Design's breakdown. A, B and C run at once, each in its own worktree off
`feature/server-explorer`; the main session merges each into the branch when its tests pass. D starts on the branch once
A, B and C are in. No file is in two groups. Each worker reads `CLAUDE.md`, `docs/engineering-rules.md`, `docs/lessons.md`
and this ledger's Design, runs the tests it touches while working and `dotnet test Nibbles.slnx` before its last commit,
and ticks only the R items it proves, with evidence.

**0. Before the build (main session)**
- `openssh-server` installed in WSL (Ubuntu-24.04) for `RealServerTests` (D2, the owner's OK of 2026-12-16). If `sudo`
  asks a password there, the owner runs it: `wsl -d Ubuntu-24.04 -- sudo apt-get install -y openssh-server`.

**A. Core and `Nibbles.Remote`** (R2's and R3's logic, R9–R12, R16, R17's save; the round trip of R17)
1. (`TextFile` moved to C, so that C need not wait: `SafeSave` works on bytes and needs none of it. A's real-server
   round trip builds its BOM and CRLF bytes itself.)
2. `src/Nibbles.Core/State/Trail.cs`; `tests/Nibbles.UnitTests/TrailTests.cs`.
3. `src/Nibbles.Core/Remote/`: `RemotePath.cs`, `RemoteEntry.cs`, `RemoteListing.cs`, `UserNames.cs`, `KnownHosts.cs`,
   `IRemoteLink.cs` (with `IRemoteLinks`, `RemoteLogin`, `RemoteFailure` and its kinds), `RemoteSessions.cs` (with
   `RemoteSession`), `RemoteLimits.cs` (with `RemoteTiming`), `SafeSave.cs` (swap, in place with backup, read-back,
   `Restore`); `Ssh.cs` gains `IsPasswordPrompt`.
4. `tests/Shared/FakeServer.cs` (an `IRemoteLinks`/`IRemoteLink` in memory: files, inodes, owners, groups, modes, links,
   our uid, login and operation counts, a length history, the switches the Design names), linked into
   `tests/Nibbles.UnitTests/Nibbles.UnitTests.csproj` and `tests/Nibbles.Tests/Nibbles.Tests.csproj`.
5. Unit tests in `tests/Nibbles.UnitTests/`: `RemotePathTests`, `RemoteListingTests`, `UserNamesTests`, `KnownHostsTests`,
   `RemoteSessionsTests`, `SafeSaveTests`, `SshTests` (new, `IsPasswordPrompt`).
6. `src/Nibbles.Remote/Nibbles.Remote.csproj`, `SshNetLinks.cs`, `SshNetLink.cs`; `Nibbles.slnx`; `Directory.Packages.props`
   (`SSH.NET` and what it brings); `THIRD_PARTY_NOTICES.md`; `tests/Nibbles.Tests/LayeringTests.cs` (the new row and the
   `Renci.SshNet` bans); `tests/Nibbles.Tests/RealServerTests.cs` (sshd as the user, D2; R9's count, R16's and R17's
   real cases; skipped, saying so, where `sshd` is not found); `.github/workflows/ci.yml` (Ubuntu: install
   `openssh-server` before the tests).

**B. Ui's shared parts** (R13's ring, R3's typed path, R4's up key, R2's lead text; for R15)
- `src/Nibbles.Ui/Controls/StatusItem.cs` (`Working`), `EmptyState.cs` (`Working(text)`), `ListRow.cs` (`before`),
  `PathCrumbs.cs` (`Typing`, `BeginTyping`), `ListKeys.cs` (`ListActs.Up`), and any new style class in `src/Nibbles.Ui/Keys/StyleClasses.cs`
  with its style in `src/Nibbles.Ui/Styles.axaml`.
- Tests: `tests/Nibbles.Tests/Window/StatusBarTests.cs`, `WorkingRingTests.cs`, `RowTests.cs`, `PopupKeysTests.cs` (the up
  key), new `PathCrumbsTests.cs`.

**C. The editor's remote tab** (R6's tab, R7's no autosave, R17's untidied `Encoded` and one long line; D5)
- `src/Nibbles.Core/Text/TextFile.cs`: `Read(bytes, named)` and `Encode(text, encoding)` made public from `Load`/`Save`;
  `tests/Nibbles.UnitTests/TextFileTests.cs`: `Read_then_Encode_gives_back_the_same_bytes` (R17); and
  `src/Nibbles.Core/Text/LargeText.cs` if the one long line needs it.
- `src/Nibbles.Editor/EditorTab.cs`, `EditorTab.Saving.cs`, `EditorTab.Language.cs`, `EditorTab.Commands.cs`,
  `EditorTab.Structure.cs` (`OpenRemote`, `IsRemote`, `Encoded`, `MarkSaved`, `Refuse`, `Replace`, and what a remote tab
  does not do), `CodeEditors.cs` (colours by name).
- Tests: new `tests/Nibbles.Tests/Window/RemoteTabTests.cs`: `Typing_never_writes_by_itself`,
  `A_remote_save_changes_only_the_edited_line`, `A_remote_file_of_one_long_line_opens_in_pieces_read_only`, and the
  title, tip and colours.

**D. The App feature and the window** (R1–R17 in the window; after A, B and C)
1. `src/Nibbles.App/Nibbles.App.csproj` (references `Nibbles.Remote`); `src/Nibbles.App/ServerFiles/`
   (`ServerFilesController.cs`, `IServerFilesHost.cs`, `ServerPage.cs`, `ServerFilesWords.cs`);
   `src/Nibbles.App/Shell/MainWindow.ServerFiles.cs`.
2. `src/Nibbles.App/Connections/ConnectionsPanel.cs`, `ConnectionsController.cs` (Explore Files).
3. `src/Nibbles.App/Shell/`: `MainWindow.Actions.cs` (the four actions, `HearAction`'s shared key, Back and Forward on a
   page), `MainWindow.Status.cs` (`serverStatus`), `MainWindow.Tabs.cs`, `TabsController.cs`, `ITabsHost.cs`,
   `MainWindow.Session.cs`, `MainWindow.Navigation.cs`, `MainWindow.RecentFiles.cs`, `MainWindow.PathBar.cs`,
   `MainWindow.Explorer.cs`, `MainWindow.Problems.cs`, `MainWindow.Commands.cs`, `MainWindow.ContextMenus.cs`,
   `MainWindow.History.cs`, `MainWindow.LanguageServers.cs`, `MainWindow.Connections.cs`, `MainWindow.axaml.cs`, as the
   Design's "Remote files in the window" names (each local-only use skips a remote tab); `src/Nibbles.App/Ui/Shortcuts.cs`.
4. `src/Nibbles.App/Preferences/SettingsWords.cs` (D5: Trim on Save and the final newline apply to local files only).
5. Tests: new `tests/Nibbles.Tests/Window/ServerFilesTests.cs` (every window test the Design's proof names) and
   `tests/Nibbles.Tests/RemotePathRulesTests.cs`; `EditorKeyTests.cs` (`OnPages`); `MenuRulesTests.cs` and
   `ClipboardRulesTests.cs` where they need the new actions; the shots `server-page`, `server-page-denied`,
   `server-page-disconnected`, `remote-file`, in light and Passenger dark.
6. Docs: `docs/architecture.md` (the project row, `ServerFiles/`), `docs/look.md` (the page), `REQUIREMENTS.md`
   (Connections gains the explorer).

**Close (main session):** the `reviewer` over the branch; then the Audit, `docs/STATUS.md`, and the merge commands for the
owner.

## Review

Reviewer, 2026-12-16, over `103ea8e..7f70867`.

**Verdict: pass with findings.** Nothing found breaks a ticked item's owner ask, but R4 has a fault (F1), and R2, R3, R14
and R15 cannot be ticked yet. No ticked item is unticked.

**Gates.**
- `dotnet build Nibbles.slnx -c Release`: 0 warnings, 0 errors.
- `dotnet test Nibbles.slnx -c Release`:
  - UnitTests: 515 passed.
  - Nibbles.Tests: 627 passed, 15 skipped. The skipped ones are the RealServerTests, which have no sshd on Windows.
- `RealServerTests` in WSL Ubuntu-24.04 (a fresh clone of the branch, `~/.dotnet10/dotnet`, `/usr/sbin/sshd`): 15 passed,
  0 skipped.

**Asks against items.** Every ask is covered:
- A1: R1–R6.
- A2: R6–R8.
- A3: R13.
- A4: R9–R12.
- A5: R15.
- A6: R16.
- A7: R2's and R16's D4 amendment, and R17.
- A8: R17 and Q14 (beside the file only).

Q1–Q14 and D1–D5 are carried into the code as answered. One exception: R12's "held only for it" is weaker in the code
(F10).

**The ticked items.** Their tests were read; each asserts what its item says, with these gaps:
- R17's window wiring of Restore is not exercised (F9).
- R11's "listing and saving after a drop" is not exercised (F9).
- R12's Reconnect check is loose (F9).
- R8's scan leaves out the temp folder (F9).

**What the open items still need.**
- R2: a test that shows names from `/etc/passwd` and `/etc/group`, and asserts the owner, group, size and date columns of a
  row (F4). The current row test checks only the permission strings and `-> folder`.
- R3: a page test of a click on the crumbs' empty end, and of `~`, a relative path and Escape (F6). Today only a crumb
  click and Ctrl+L with an absolute path are tested on the page; the empty end is tested only on a bare `PathCrumbs`.
- R4: F1 fixed, with a test. That test presses Backspace or Alt+Up after a refused folder, with no click.
- R14: the shots exist in light and dark, but F2 and F3 show in them. They need fixing, then a comparison beside the
  Explorer and the reference, written as the evidence.
- R15: F2, F7's literals, then the evidence.

**Findings** (most serious first)

- **F1 (medium, R4).** After a folder that cannot be read or a missing path, nothing has keyboard focus.
  - `ServerPage.ShowNote` (`src/Nibbles.App/ServerFiles/ServerPage.cs:127`) clears the list, which held the focus, and
    focuses nothing. `ShowFolder` (line 100) does refocus.
  - The page's keys are heard on the view (`OnKey`, tunnel) and by `ListKeys` on the list. So Backspace, Alt+Up and Ctrl+L
    do nothing until a click; F5 still works, being the window's. This is worker D's report, and it is confirmed.
  - The shots test goes up by `FolderUp.Run()` (`ServerFilesTests.cs:768`), not by the key, so no test sees it.
- **F2 (medium, R15/A5, `docs/look.md` "Breadcrumbs").** The band between the tab bar and the page's crumbs is the window's
  own path bar, left empty.
  - The path bar is `MainWindow.axaml:87–91`, a fixed `Size.Breadcrumb` row filled by
    `pathBar.Show(ShownPath)` (`MainWindow.axaml.cs:255`). `ShownPath` is null for a page and for a remote file.
  - So a page shows two breadcrumb rows, one of them empty, and a remote file shows an empty row where a local file
    shows its path.
  - The Explorer and a local file have one. The page's crumbs (and a remote file's path) belong in the window's path bar,
    or the bar folds away while it has nothing.
- **F3 (low–medium, Design "the path bar shows nothing").** The status bar's left text shows the `sftp://` key for a page
  or a remote file (`Where`, `MainWindow.axaml.cs:173`).
  - It is set only on a tab switch (`ShowDocument`). After a navigation it is stale: `server-page-denied-dark.png` says
    `/home/user` while the crumbs say `/home/user/locked`. This is worker D's report, and it is confirmed.
  - Either show nothing, as the Design says, or refresh it on the page's `Path` change.
- **F4 (low, R2 evidence).** Owner and group show as numbers only because `FakeServer` has no `/etc/passwd` or
  `/etc/group`. The wiring is there:
  - `ListAsync` calls `NamesAsync`, which is `RemoteSession.NamesAsync`.
  - That reads both files through the session (`RemoteSessions.cs:284`).
  - A file that is missing or refused gives numbers, as `ls -n` would.

  No window test and no real-server test shows a name, so R2's names are unproven. It is not a code fault.
- **F5 (low).** The year in `Dec 16  2026` is the fake's fixed timestamp, not a fault in the six-month rule.
  - Every fake node is modified `2026-12-16 10:20 UTC` (`FakeServer.cs:360`), and that is in the future until 10:20 UTC.
  - Beyond the one-hour skew, `RemoteListing.Modified` writes the year, as `ls` does for a future time. A shot taken at
    09:35 UTC shows `Dec 16 10:20`.
  - Two side points:
    - The shots change with the time of day they are taken.
    - The time is written in UTC (`SshNetLink.cs:256` gives an offset of zero, and `Modified` formats `modified.Hour`),
      where `ls` shows the server's local time. SFTP cannot tell the server's zone; showing the viewer's local time
      would be nearer `ls` than UTC is.
- **F6 (low, R3).** The empty-end click and the typed path's `~`, relative path and Escape are not tested on the page.
  The Design named them in `Ctrl_L_and_the_empty_end_take_a_typed_path`.
  - The mechanism holds: `ToolbarRow` arranges the crumbs over the whole room left of the refresh button, and
    `PathCrumbs` takes a press on its transparent ground.
  - It is not proven in the page.
- **F7 (low, words' home).** Unused members in `src/Nibbles.App/ServerFiles/ServerFilesWords.cs`: `OpenPage` (:31),
  `NotText` (:43), `PageTip` (:71) and `SecretTitle` (:149). `Megabytes` (:82) is used only inside `TooLarge`, and could
  be private.
  - Link details `"-> folder"` and `"-> file"` are written in place in `ServerPage.cs:154`, not in `ServerFilesWords`.
- **F8 (low, rule).** `HearAction` (`MainWindow.Actions.cs:30`) gives any shared key to the first matching command that
  can run. It does not read `SharesKeys`.
  - Only `MenuRulesTests.No_two_commands_share_keys_or_a_name` keeps that to the F5 pair. That rule groups by the exact
    `Keys` string, so `AlsoKeys` and two spellings of one gesture are not compared.
  - No command was found today that could take another's key: the only heard pair is Run Script and Refresh Folder.
    Their `Can`s do not overlap: a page in front, or a local script in front.
  - With neither able to run, Run Script takes the key and says why, as before.
  - Either `HearAction` should fall through only among `SharesKeys` commands, or the rule should compare parsed gestures,
    `AlsoKeys` included.
- **F9 (low, evidence of ticked items).**
  - `A_failed_save_offers_Restore_after_Reconnect` (`ServerFilesTests.cs:823`) never presses Restore. It does not check
    the page's banner, that the server's text is put back, or that the tab reloads; it checks only that `Choices`
    contains Restore. Restore itself is proven in `SafeSaveTests`.
  - `A_dropped_session_is_not_reconnected_by_itself` (:638) does not list or save after the drop.
  - `An_unknown_key_is_asked_once_and_added` (:670) does not wait for the Reconnect to finish. Its
    `Assert.Contains(page.Folder, "/home/user")` has its arguments reversed.
  - `Nothing_remote_is_written_to_disk` (:522) leaves out the temp folder the Design names.
  - `Remote_tabs_and_pages_are_not_restored` (:557) does not count logins after the reopen.
- **F10 (low, R12 "held only for it").** `SshNetLink` keeps the `RemoteLogin`, with the secret, for the link's life
  (`SshNetLink.cs:21`, `:33`), and SSH.NET's password method keeps it too.
  - It is in memory only: nothing is written to disk or a log (SSH.NET's logging is never set up).
  - The Design says the secret is held only for the login. Keep only the host-key check after the connect.

**Rules, otherwise checked and holding.**
- Layering: `Nibbles.Remote` stands on Core only. Core, Ui and Editor take no `Renci.SshNet`.
- Paths and files: no `Path`, `File` or `Directory` in remote code (`RemotePathRulesTests`). Colours come from
  `Languages.Of` by name.
- No literal sizes or colours in the diff's code. Keys come from `Shortcuts`, icons from `IconKeys`, and the only class,
  `Rows`, from `StyleClasses`.
- Commands: one `AppAction` each (`RefreshFolder`, `FolderUp`, `TypePath`, `Reconnect`).
- Shape: the feature's folder, its controller, and the `IServerFilesHost` interface.
- No `async void` added. The blocking `GetResult()` calls in `SshNetLink` run on the thread pool, as designed.
- Nothing private in the diff.

**Not checked.**
- The app run by hand against a real server through the window: only the fake and the adapter's own real-server tests
  were run.
- Password and keyboard-interactive logins against a real server.
- Linux window tests.
- The shots beside `reference/passenger-look.png`.

## Audit

**Commits** (`feature/server-explorer`, from `main` at `103ea8e`):
- The ledger, the asks, the answers and the design: `fd3d7de` to `06649db`, and `deb662e` (the git guard hook also watches
  PowerShell).
- The build:
  - group A: Core and `Nibbles.Remote`, `69843f3`, `affed88` and three wip follow-ups;
  - group B: Ui's shared parts, `cecf70c`;
  - group C: the editor's remote tab, `ea47ac5`, and `e2f1847` (its window tests close in a `finally`, the lesson written);
  - group D: the App, `922a610`;
  - merged in `a231f9e`, `46ebc66`, `ff43a61` and `040d6fe`.
- The review: `3153da1`. Its findings F1 to F10 fixed in `17a20de`.

**Checked**
- `dotnet test Nibbles.slnx -c Release` on `17a20de`, Windows: 515 unit tests and 635 window and rule tests passed. The
  16 `RealServerTests` skipped on Windows, as meant.
- The 16 `RealServerTests` against OpenSSH's own `sshd` in WSL Ubuntu-24.04: all passed. Run by the fix worker on
  `17a20de`; the reviewer ran the 15 before it on a fresh clone.
- What they prove against the real server:
  - exactly one login for a page, ten listings, two files and a save;
  - the swap keeps mode 2640;
  - a link stays a link;
  - a read-only folder writes in place and leaves no stray file;
  - a file with a mark and CRLF comes back byte for byte but the edited line;
  - an unknown key is asked once, and a changed key is refused;
  - the link holds no secret once connected.
- The shots, light and dark, looked at by the fix worker. The main session looked at `server-page-dark` and
  `remote-file-light` beside `reference/passenger-look.png`, and at the first build's `server-page-light`,
  `server-page-disconnected-dark` and `remote-file-dark`, which found F2 to F5.
- The review: every ask covered; layering, `Paths`, `Languages`, tokens, key homes, one `AppAction` a command and no
  `async void` all held.
- Checked by the owner (2026-12-16), by hand, against a real server with a password login: "All worked". This covers the
  password login and the wrapper that forgets the password after it (F10), which no test could reach.

**Not checked**
- Keyboard-interactive logins (a server asking more than the password) against a real server.
- The window tests on Linux: the unit and real-server tests ran there, the window tests did not.
- Another owner, a server without `posix-rename`, and a drop mid-save are proven on the fake only.
- Hard links split by the swap, lost ACLs and extended attributes, and backups left when the window closes before
  Reconnect: accepted risks, written under Risks.

**Left, small, for later**
- Escape in the typed path leaves the page without keyboard focus until a click.
- The crumbs in a remote file's path bar do nothing when clicked; a local file's offer what is beside them.
- Times show in the viewer's local time, where `ls` on the server shows the server's.
