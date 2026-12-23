# Server Explorer: saving files that need sudo

status: done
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
- A5 (2026-12-19) On why sudoers files were kept out (Q4), and the offer to check them as `visudo` does: "can be used
  with visudo, also notify user if they try with sudo for sudoers file that editing sudoers file is allowed only with
  visudo." Q4 amended for sudoers; R9 added.
- A6 (2026-12-19) "Approve all" (R9 as written, and the Design's O1, O2 and O3 as recommended).
- A7 (2026-12-22) "Narrow them" (after the third re-review: every high finding since F3 was a way through a link or the
  sudo Restore of a backup). A sudo save through a link is refused, with words that say to open the file it leads to; a
  sudo save makes no backup and there is no Restore with sudo. Sudoers files, NOPASSWD, the password and plain-file saves
  are as before. This amends A4 (the in-place write through a link) and R9's "a link that leads to one", which is now
  refused like any link.
- A8 (2026-12-22) "Refuse without -T" (G3: where `mv` has no `-T`, a folder link planted between the check and the move
  takes root's new file into that folder as `new`). A server whose `mv` has no `-T` is not saved to with sudo, and is told
  why.
- A9 (2026-12-23) "The check by hand passed, set it to done. the sudoers files will not be opened by the normal user, so
  it is always a permission denied case." (A sudoers file is root's, 0440: a normal login cannot read it, so it is never
  opened, and its sudo save is never offered. Opening a file only root can read is not part of this ledger.)

## Requirement

Approved by the owner: 2026-12-19 ("Approve as recommended", A4)

How others do it: Passenger has no remote files. VS Code's Remote - SSH refuses the save ("Insufficient permissions",
offering Retry as Sudo only on a local file). WinSCP has no sudo of its own: its documented way is to start the SFTP
server under `sudo`. Vim's `:w !sudo tee %` and VS Code's local sudo save both write the text through `sudo` and keep the
file. Nobody follows Passenger here, so nothing goes in `passenger-decisions.md`.

A fact that shapes it: SSH.NET's SFTP login cannot run a command. `sudo` is a command, so it needs a command channel. On
SSH.NET that is a second login to the server (Q5), until item 3 (one login per server) puts everything on one.

- [x] R1 (A1) A save that the server refuses for permission (the file or its folder may not be written by this login) — evidence: ServerSudoTests.A_refused_save_offers_Save_with_sudo_and_nothing_runs_until_it_is_clicked, picture server-sudo-offer (more below)
  offers "Save with sudo…" beside the refusal. Nothing is written with sudo unless the user asks for it (Q1).
  — evidence: `ServerSudoTests.A_refused_save_offers_Save_with_sudo_and_nothing_runs_until_it_is_clicked`, `Only_a_refused_write_offers_sudo`, `The_palette_entry_runs_where_the_offer_stands_and_says_why_where_it_does_not`; unit `SafeSaveTests.A_refused_write_is_marked_WriteRefused`; picture `server-sudo-offer-light` and `-dark` looked at: the banner as the first ledger's, the button first.
- [x] R2 (A1) Once a tab has saved with sudo, its later saves use sudo without asking again while the tab is open. Its — evidence: ServerSudoTests.After_a_sudo_save_Ctrl_S_uses_sudo_without_asking_and_the_path_bar_says_so, A_reopened_tab_saves_normally_first; WordChipTests.A_word_chips_words_stand_out_from_the_panel_in_each_appearance; pictures server-sudo-saved-light and -dark (more below)
  path bar or tab says so ("Saved with sudo").
  - Group C: `ServerSudoTests.After_a_sudo_save_Ctrl_S_uses_sudo_without_asking_and_the_path_bar_says_so` and `A_reopened_tab_saves_normally_first` pass, and the dark picture `server-sudo-saved-dark` shows the chip. **Open:** in the light theme the chip's words cannot be read: `Border.wordChip TextBlock` in `Nibbles.Ui/Styles.axaml` takes `AccentTextBrush`, the colour for text on the accent, which is white in light (picture `server-sudo-saved-light`). A Ui fix (group B's file, not group C's), likely `AccentBrush`; tick this once it is made and the picture looked at again.
  - Main session (2026-12-19): fixed. The chip's words take `AccentBrush`, as a link's words do; `WordChipTests.A_word_chips_words_stand_out_from_the_panel_in_each_appearance` holds it in light and dark. `server-sudo-saved-light` looked at again: "Saved with sudo" reads in the accent on the light path bar. Also fixed from group C's finding: `Banner` keeps `Gaps.Wide` between its wrapped words and its first action (`BannerTests.Wrapped_words_keep_a_gap_before_the_first_action`, which failed without it: words and button both at 280).
- [x] R3 (A1) The sudo password is asked once per server while the window is open, in a password dialog that names the — evidence: ServerSudoTests.The_password_is_asked_once_for_two_files_of_one_server_naming_server_and_user, picture server-sudo-password (more below)
  server and the user. It is kept in memory only: never written to disk, a command line, a log or the crash log. Where
  sudo needs no password (NOPASSWD), nothing is asked (Q2).
  - Group A: the holder: `SudoPasswordTests`, `RemoteSessionsTests.Close_wipes_the_sudo_password_a_drop_keeps_it`, `SudoSaveTests.The_password_is_asked_once_for_two_saves_of_one_state`, `A_NOPASSWD_login_is_asked_nothing_and_given_no_input`. The dialog and the window tests are group C.
  - Group C — evidence: `ServerSudoTests.The_password_is_asked_once_for_two_files_of_one_server_naming_server_and_user`, `A_NOPASSWD_login_is_asked_nothing`, `The_saved_login_password_is_never_given_to_sudo`, `The_password_is_in_no_file_log_or_crash_log`, `Closing_the_session_wipes_it`, `The_login_for_sudo_asks_a_secret_that_is_not_saved_saying_it_is_for_that_login` (O3); picture `server-sudo-password-light` and `-dark` looked at: the first ledger's secret dialog, titled Save with sudo, the question naming the server and the user (it wraps before "user):" in the narrow dialog).
- [x] R4 (A1) A wrong password says so and asks again. Nothing is ever retried by itself. A login that may not use sudo — evidence: ServerSudoTests.A_wrong_password_says_so_and_asks_again_and_nothing_retries (more below)
  at all ("not in the sudoers file") says the server's words and keeps the edits.
  - Group A: `SudoSaveTests.A_wrong_password_asks_again_and_nothing_retries_by_itself`, `Cancel_keeps_the_file_and_the_edits_and_tries_nothing`, `A_login_that_may_not_use_sudo_gets_the_servers_words`, `No_sudo_and_requiretty_are_named`, `SudoCommandTests.Read_*`.
  - Group C — evidence: `ServerSudoTests.A_wrong_password_says_so_and_asks_again_and_nothing_retries` (the second question begins "The password was not accepted."; two tries for two passwords typed), `Not_in_sudoers_says_the_servers_words_and_keeps_the_edits`, `Requiretty_and_no_sudo_say_so`, `Cancel_keeps_the_edits_and_the_offer`.
- [x] R5 (A1) A sudo save never corrupts the file. The text goes first to a private copy (mode 600) that this login — evidence: SudoSaveTests.Swap_keeps_owner_group_mode_and_setuid_bytes_for_bytes_with_a_new_inode, ServerSudoTests.A_read_back_that_differs_keeps_the_tab_dirty_and_says_so_with_sudo (more below)
  owns, then one sudo command puts it in place (Q3). The file keeps its owner, group and mode, and its bytes keep the
  encoding, byte order mark and line endings as read (R17 of the first ledger). The file is read back and compared, as
  every save is, and a difference keeps the edits and says so. The private copy is removed whether the save worked or
  not.
  - Group A: `SudoSaveTests.Swap_keeps_owner_group_mode_and_setuid_bytes_for_bytes_with_a_new_inode`, `The_private_copy_is_ours_0600_before_a_byte_and_removed_after_success_and_every_failure`, `A_copy_that_differs_is_never_swapped_in`, `Read_back_over_SFTP_else_through_sudo_cat`, `A_read_back_that_differs_keeps_the_edits_and_an_in_place_backup`, `A_link_is_written_in_place_never_emptied_with_a_backup_removed_after_the_match`, `A_path_with_a_control_character_is_refused`; `SudoScriptTests` (the real script under sh: swap, in place, steps).
  - Group C — evidence: `ServerSudoTests.A_read_back_that_differs_keeps_the_tab_dirty_and_says_so_with_sudo`. The whole item is proven on the fake server and the script under sh; the real sudo is R8's open part.
  - A7 (2026-12-22): a plain file only; a link is refused (R10). The file is replaced by a new inode, so a hard link to it
    keeps the old one. No backup is made. Evidence now: `SudoSaveTests.A_read_back_that_differs_keeps_the_edits_and_leaves_no_backup`
    (for the removed `..._an_in_place_backup`), `A_read_back_as_root_opens_only_a_plain_file`, and `SudoScriptTests` (the swap
    and its steps under sh; the in-place write and `A_link_is_written_in_place_...` are removed).
- [x] R6 (A1) A drop in the middle of a sudo save leaves the file whole, either as it was or as it was meant to be, never — evidence: SudoSaveTests.A_drop_before_the_command_leaves_the_file_and_names_the_copy, ServerSudoTests.A_drop_mid_sudo_save_keeps_the_edits_and_Reconnect_saves_again (more below)
  cut short. The edits stay in the tab, and Reconnect lets the save be made again.
  - Group A (as built before A7; the in-place, backup and link tests it names were removed, see the A7 note below): `SudoSaveTests.A_drop_before_the_command_leaves_the_file_and_names_the_copy`, `A_drop_after_the_command_started_finishes_on_the_server`, `A_drop_in_place_names_the_backup_as_root_owned`, `RemoteSessionsTests.A_drop_of_either_login_is_the_sessions_drop_and_Reconnect_logs_in_sftp_alone`.
  - Group C — evidence: `ServerSudoTests.A_drop_mid_sudo_save_keeps_the_edits_and_Reconnect_saves_again` (one SFTP login and one command login after Reconnect; the copy swept), `A_left_root_backup_offers_Restore_through_sudo`.
  - A7 (2026-12-22): `A_drop_in_place_names_the_backup_as_root_owned` and `A_left_root_backup_offers_Restore_through_sudo` are
    removed with the in-place write and the sudo Restore; the rest of the evidence stands.
- [x] R7 (A1) The sudo password is never typed into a terminal and never sent anywhere but to `sudo`'s standard input on — evidence: SudoRulesTests, SudoSaveTests.The_password_goes_only_to_standard_input (more below)
  that server. No script is ever run with sudo (R8 of the scripts ledger still holds). A rule test holds both.
  - Group A: `SudoSaveTests.The_password_goes_only_to_standard_input` and `SshNetCommandsTests.Sudo_reading_a_password_from_standard_input_sees_the_end_of_it` (real sshd and sudo -S in WSL).
  - Group C — evidence: `SudoRulesTests` ((a) `A_sudo_call_is_written_only_in_SudoCommand`, (b) `The_command_login_is_made_and_used_only_by_the_session_and_the_sudo_save`, (c) `The_password_is_named_only_where_the_sudo_save_needs_it`, (d) `No_builder_of_a_sudo_line_takes_the_password`, (e) `The_passwords_bytes_are_read_only_by_the_sudo_save`), `RemoteRunRulesTests.Nothing_that_runs_a_script_uses_sudo` (unchanged) and `A_mode_is_set_only_by_the_safe_save_…` (amended for `SudoSave.cs`), `DesignRulesTests.BadgesAreMadeOnlyByTags` (with `WordChip`).
- [x] R8 (A1) evidence: WSL real sudo `SudoServerTests` 11 of 11 at the login-count fix (10 of 10 since A7 made two link tests one refusal), Windows `ServerSudoTests` and the whole suite passed, shots saved/password/sudoers looked at in light and dark. Window tests against the fake server, real-server tests in WSL (a file in a root-owned folder saved with
  sudo, its owner, group and mode read back, a wrong password, a NOPASSWD login, a login with no sudo), and pictures of
  the offer and the password dialog in light and Passenger dark, looked at beside the reference.
  - Group A: the fake and the real-server tests are in place (`SudoServerTests`, skipped saying so until the owner runs `sudo bash tests/RealServer/sudo-setup.sh`; CI runs it). Not run against real sudo yet. Window tests and pictures are group C.
  - Group C: the window tests (`ServerSudoTests`, 24) and the pictures `server-sudo-offer`, `-password`, `-saved`, `-sudoers` (`-sudoers-refused` too), light and Passenger dark, are made and looked at. **Open:** (1) the real-server run (the owner has not run `tests/RealServer/sudo-setup.sh`); (2) the light picture `server-sudo-saved-light`, whose chip text cannot be read (see R2).
- [x] R9 (A5, A7) A sudoers file (`/etc/sudoers`, anything in `/etc/sudoers.d/`, by its name or its real folder; a link is refused, R10 — evidence: SudoServerTests (WSL, real sudo, 2026-12-19, at c1721c7) A_good_sudoers_fragment_is_saved_root_0440_after_visudo, A_bad_one_is_refused_with_visudos_line_and_sudo_still_works; the window tests, rules (f) and (g) and the shot server-sudo-sudoers (more below)
  on the server) is saved with sudo only through `visudo`'s check: the copy is checked with `visudo -c -f` before it is
  put in place, and given root:root and mode 0440. A copy that fails the check is never put in place: the server's
  check message (with its line) is shown, the edits stay in the tab, and sudo keeps working. When the user chooses
  Save with sudo on such a file, they are told first that a sudoers file is saved only after `visudo` checks it. A
  real-server test saves a good sudoers file and has a bad one refused, with sudo still working after.
  - Group A (as built before A7; the in-place, backup and link tests it names were removed, see the A7 note below) (Core, script, fake, real): not ticked until group C and the real-server run. Done: `SudoSaveTests.A_sudoers_file_is_checked_before_the_swap_and_given_root_0440`, `A_bad_sudoers_file_is_never_moved_and_the_copy_removed`, `A_link_to_sudoers_is_resolved_and_swapped_at_its_target_after_the_check`, `No_visudo_refuses_and_changes_nothing`, `SudoCommandTests.Read_gives_CheckFailed_with_visudos_line_on_the_targets_name`, `IsSudoersName`, `SudoScriptTests.A_link_to_a_sudoers_file_takes_the_checked_branch_whatever_kind_is_asked` and `The_sudoers_case_comes_before_the_choice_and_the_check_before_the_move` (the real script under sh, in WSL). Written, not run (needs the setup): `SudoServerTests.A_good_sudoers_fragment_is_saved_root_0440_after_visudo`, `A_bad_one_is_refused_with_visudos_line_and_sudo_still_works`, `A_link_to_the_sudoers_fragment_is_checked`. Left for C: the notice, the window tests, rule (g), the shot.
  - Group C: done: `ServerSudoTests.A_sudoers_file_says_first_that_visudo_checks_it` (the refusal's banner text, the password's question, and the confirm "Check and Save" for a link with NOPASSWD, no answered and yes answered), `A_bad_sudoers_file_shows_visudos_line_and_keeps_the_edits` (visudo's line on the target's name, the edits kept, then the fixed file saved; and the no-visudo words), `SudoRulesTests.The_script_decides_sudoers_before_it_chooses_and_checks_before_it_moves` (f) and `No_member_of_the_sudo_save_takes_a_parameter_that_names_a_check` (g), pictures `server-sudo-sudoers-light` and `-dark` (the refusal) and `server-sudo-sudoers-refused-light` and `-dark` (visudo's line) looked at. **Open:** the real-server test (needs the owner's setup run); ticked then.
  - A7 (2026-12-22): "and a link that leads to one, found as root" no longer holds: a link is refused, whatever it leads to
    (R10). A sudoers file is found by its name or by the real path of the folder it was opened in, and the notice takes
    that too (K4). Built beyond the text: after the move, `visudo -c` checks the whole configuration, and where it was good
    before and is not now, the old file is put back (F6). Evidence now: `SudoSaveTests.A_sudoers_file_that_clashes_with_the_rest_is_put_back`,
    `SudoScriptTests.The_sudoers_case_comes_before_the_plain_swap_and_the_check_before_the_move` (renamed) and
    `The_whole_configuration_is_checked_after_the_move_and_the_old_file_put_back`, and `ServerSudoTests.A_sudoers_file_says_first_that_visudo_checks_it`,
    whose own question is now asked for a file named as sudoers with NOPASSWD. The link tests it named are removed.
  - A9 (2026-12-23): on a real server a sudoers file cannot be opened by a normal login (root's, 0440), so the open
    says "Could not open …: Permission denied" and this item is reached only where the file is readable without sudo,
    as in the tests. What R9 builds holds there; opening a file only root can read would make it reachable.
- [x] R10 (A7) evidence: SudoSaveTests.A_link_is_refused_before_anything_is_made_or_asked, SudoScriptTests.A_link_at_the_name_is_refused_and_never_followed and A_link_to_a_sudoers_file_is_refused_like_any_link, ServerSudoTests.A_link_is_not_saved_with_sudo_and_says_to_open_the_file_it_leads_to, SudoServerTests.A_link_is_refused_and_what_it_leads_to_is_untouched (WSL, real sudo). A link is never saved with
  sudo: Save with sudo on a link says it is a link and to open the file it leads to, before anything is asked or run. A
  sudo save makes no backup, and there is no Restore or Delete with sudo.
- [x] R11 (A7) evidence: SudoSaveTests.A_folder_turned_into_a_link_after_the_file_was_opened_writes_nothing and A_folder_turned_into_a_link_while_the_password_is_typed_writes_nothing, SudoScriptTests.A_folder_turned_into_a_link_after_it_was_looked_at_is_never_written_in, ServerSudoTests.A_folder_turned_into_a_link_after_the_tab_opened_is_not_written_even_on_Overwrite, A_file_is_read_in_the_folder_its_tab_will_write_to and A_moved_open_file_still_saves_with_sudo_in_its_new_folder. A sudo save
  writes only into the folder its file was opened in, found as the server sees it when the tab opens; the file is read
  there. A folder on the way turned into a link since then makes the save write nothing and say so, whatever the person
  answers about a change. A file Nibbles itself moved takes its folder with it. (What K1 and L1 of the reviews promise.)
- [x] R12 (A8) evidence: SudoScriptTests.An_mv_without_T_is_refused_before_anything_is_made (real sh in WSL, an mv that rejects -T), SudoSaveTests.A_server_whose_mv_has_no_T_is_refused_and_nothing_changes, ServerSudoTests.A_server_whose_mv_has_no_T_is_named_and_nothing_is_written; SudoServerTests 10 of 10 (WSL, real sudo, GNU mv). A server whose `mv` has
  no `-T` is not saved to with sudo: the script's probe in root's room finds it, removes what it made and stops (step
  83) before the copy is touched, and the words name the server and say nothing was written.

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
  - A7 (2026-12-22): the part for a link (written through in place, with a backup) is withdrawn: a link is refused.
- Q4 Files this login cannot read at all (`/etc/shadow`, `/etc/sudoers`) — recommendation: later. This item saves files
  that can already be opened; opening a file through sudo is a feature of its own. `/etc/sudoers` stays out for good: a
  bad save can lock the server out of sudo, and `visudo` is the safe way to change it. — answer: as recommended (owner, 2026-12-19); amended for sudoers (A5): a
  sudoers file can be saved with sudo through `visudo`'s check (R9). Opening files this login cannot read is still later.
- Q5 The second login — recommendation: on SSH.NET, the sudo command runs on a second login, opened only on the first
  sudo save and held with the page, so it is one extra login a server, not one a save. Item 3 (its own ledger) then
  moves the page, the terminal and sudo onto one login. — answer: as recommended (owner, 2026-12-19); item 3 is dropped
  (A3), so the second login stays.
- Q6 Order — recommendation: build this first, as `STATUS.md` has it, then item 3. — answer: item 3 is skipped (owner,
  2026-12-19, A3); this is built alone.

## Design

**Read this first: what cannot be met exactly as written, or is read one way**
- R3 "asked once per server while the window is open" against the brief's "cleared at session close": the session closes
  when the server's last page and file close, so reopening the page later would ask again. The design clears the password
  when the session closes (and on a wrong password), and keeps it across a drop and Reconnect, since the session object
  lives on. O1 asks the owner to choose.
- R5 "one sudo command puts it in place" holds for both kinds of save. The in-place kind (a link) needs a second sudo command
  to remove its root-owned backup once the read-back matches. A file this login cannot read back over SFTP needs one more
  (`cat` as root). The private copy is ours, so it is removed by SFTP with no sudo.
- R5 "the private copy is removed whether the save worked or not": a drop makes that impossible. As with R16's temporary
  file, the copy is named in the message and removed after Reconnect.
- R6 "never cut short" for a link written in place: the root script ignores HUP and PIPE and writes nothing to its output
  until it ends, so a drop after it starts does not stop it. The server finishes the save; a drop before it starts leaves
  the file as it was. A server that kills a closed login's processes (systemd-logind `KillUserProcesses=yes`) could stop
  an in-place write partway through. The backup, made first in the same script, is then named and offered for restore, as
  R17 does. A swap is always whole (`mv`).
- R7 "never sent anywhere but sudo's standard input": the password is typed into an Avalonia `TextBox`, whose string cannot
  be wiped. From there it is held as bytes and wiped on close. It is never put in a command line, a file, a log or an
  exception.
- R8: the existing `sshd` runs as the WSL user and can only log in as that user. Three sudo kinds of user and a root-owned
  folder need a one-time setup with root (O2).
- Q5's second login asks again for an SSH password or passphrase that is not saved, as Reconnect does, because the login
  secret is never held (F10 of the first ledger). O3.
- No ask is missing from the Requirement. Passenger has no remote files, so nothing goes in `passenger-decisions.md`.

**How it works, as seen.** Ctrl+S on `/etc/nginx/nginx.conf` makes the normal safe save. The server refuses it, and the
banner over the editor says, as today, "You may not write nginx.conf on user@host (Permission denied). Your edits are
kept." Its first button is now **Save with sudo…**, beside Save Again and Reload from Server. Nothing is written with sudo
until it is clicked (it is also the palette's "Save with Sudo"). A click opens the window's secret dialog
(`Dialogs.AskSecretAsync`, no new look). Its title is "Save with sudo" and it asks "Password for sudo on user@host (the
password of user):". A login with NOPASSWD sees no dialog. The status bar then says "Saved nginx.conf with sudo", and the
path bar ends in a small chip, "Saved with sudo", whose tip says later saves of this tab use sudo while it is open. Ctrl+S
from then on saves with sudo and asks nothing (the password is held for the server, O1). The answers:
- A wrong password: the same dialog again, its first line "The password was not accepted." Cancel keeps the edits and the
  offer.
- Not in sudoers: the server's own line ("user is not in the sudoers file.") in the banner, and the edits kept.
- `requiretty`: "sudo on user@host needs a terminal, so Nibbles cannot save with it. Your edits are kept."
- No `sudo` on the server: "user@host has no sudo."
- ~~`/etc/sudoers` and `/etc/sudoers.d/*`: refused for good (Q4)~~ Amended by A5 and R9: a sudoers file is saved through
  `visudo -c -f` on the copy before the swap; the design of that step is added below (R9 amendment).

**The order of a sudo save** (Core `Remote/SudoSave`, over the SFTP link and the command login):
1. Look at the target over SFTP: `StatAsync(follow: false)` for its kind, and `follow: true` for the uid, gid, mode and
   size it must keep. A path holding a control character (a newline) is refused, saying so, since no shell can be trusted
   to quote it. A sudoers file is not refused: it takes the checked swap of the R9 amendment below.
2. The private copy: `~/.nibbles-<12 hex>.tmp`, through `SafeSave.CreateTemporaryAsync`'s naming made general for a
   name with no file in front. It is an exclusive `CreateNewAsync` in `Home`, then `SetModeAsync(0600)` before a byte
   goes in, then `WriteNewAsync`, the size checked, read back and compared (SafeSave's helpers, made `internal` for it).
3. Probe once a session: `env LC_ALL=C sudo -n -- true`. Exit 0 means no password is needed; the answer is kept. "a
   password is required" means ask for the held password or the dialog. Any other answer is classified as below, and the
   save stops.
4. One root command, its script a constant and every path an argument:
   `env LC_ALL=C sudo {-n | -S -p ''} -- sh -c '<script>' nibbles-sudo <copy> <target> <beside> <uid:gid> <mode> <length>`.
   Each argument goes through `PosixShell.Quote` (moved out of `RemoteRun.Quote`, which calls it).
   - `env` makes it work under any login shell, csh and fish too.
   - `LC_ALL=C` keeps sudo's words readable.
   - `<beside>` is `.name.nibbles-<12 hex>.tmp`, or `.bak` for the in-place kind, chosen here.
   - With a password, the input is the password's bytes and one newline, then the end of input. So sudo makes exactly one
     try, never three. Without one, the input is empty.
   The script, one line (csh needs that):
   - `trap '' HUP PIPE; exec </dev/null >/dev/null; umask 077; set -C`: it finishes after a drop, reads no leftover
     password, and makes every file it creates new and exclusive, never through a link left in its way.
   - **Swap** (a plain file):
     1. `cat -- "$copy" > "$beside"`.
     2. `chown uid:gid`, then `chmod mode` on it. This order matters: chown clears setuid. Numbers from step 1, not
        `--reference`, which BusyBox and the BSDs lack.
     3. `cmp -s` the copy against it.
     4. `mv -f -- "$beside" "$target"`: one rename in the same folder, the same swap a normal save makes.
     5. On any failure, `rm -f "$beside"`.
   - **In place** (a link, Q3; writes through it as now):
     1. The backup beside the link: `cat` the target into `.bak`, with its owner and mode.
     2. `cmp -s`: a backup that differs stops the save before the file is touched.
     3. `dd if="$copy" of="$target" conv=notrunc`, then `dd if=/dev/null of="$target" bs=1 seek=$length`: written over,
        never emptied first, then cut to length (R17, all POSIX).
   - Each step that fails exits with a code of its own (`SudoStep`: copy, owner, mode, compare, swap, backup, write,
     length) and the failing command's own words on stderr. sudo's own refusals are exit 1 with `sudo:` lines. So the two
     are never confused.
5. Read back: over SFTP where the login can read the target, else `sudo … cat -- target` (its output capped at
   `RemoteLimits.LargestFile`). Compared byte for byte (`SafeSave.FirstDifference`). A difference keeps the edits, says
   so in the existing words, and keeps an in-place backup, named.
6. In place, on a match: `sudo … rm -f -- <bak>`.
7. Always (`finally`): the private copy is deleted over SFTP. A drop names it, and the existing Reconnect sweep removes
   it.

How sudo's answers are read: `SudoCommand.Read(exit, stderr)` gives a `SudoAnswer`. Exit 0 is Done. Otherwise the
`sudo:` lines are matched in the C locale:
- "a password is required": NeedsPassword.
- "incorrect password attempt" or "Sorry, try again": WrongPassword.
- "not in the sudoers file" or "may not run sudo" or "not allowed to execute": NotAllowed, with the server's line.
- "must have a tty": NeedsTty.
- Exit 127 or "sudo: not found": NoSudo.
- Our step codes: StepFailed (step, words).
- Anything else: Failed, with the last `sudo:` line, or the last line of stderr. sudo's lecture text is never shown.

**R9 amendment: sudoers files, saved only through `visudo`'s check**
- **Who decides it is sudoers.** The root script decides, every time. Its first step resolves the target:
  - `real=$(readlink -f -- "$target")`, or `realpath` where that fails. A target that cannot be resolved exits with the
    `Resolve` step and is not saved.
  - `case "$real" in /etc/sudoers|/etc/sudoers.d/*)` then takes the checked branch, before any branch is chosen. The App
    cannot steer around it: no builder has a parameter that skips the check.
  - The App knows a sudoers file earlier, but only to tell the person: `SudoCommand.IsSudoersName(path)` for
    `/etc/sudoers` and `/etc/sudoers.d/*`. For a target SFTP shows as a link, the first Save with sudo first runs
    `SudoCommand.Resolve`: one `sudo … readlink -f -- <target>`, whose output is the real path. That lets the notice come
    before anything is written. `Refuses(path)` is gone: nothing is refused for being sudoers.
- **The checked branch** (always a swap, at the real path, never in place, even through a link). `beside` is made in the
  real file's folder, under the name the App chose. A name with a dot is one sudo never reads from `sudoers.d`, so a
  half-made copy can never take effect.
  1. `command -v visudo >/dev/null || exit $NoVisudo`.
  2. `cat` the copy into `beside`, then `chown 0:0` and `chmod 0440` (R9), whatever the file had before.
  3. `cmp -s` the copy against it.
  4. `visudo -c -f "$beside" >/dev/null || { rm -f "$beside"; exit $Check; }`. Without `-q`, so visudo's message and its
     line reach stderr.
  5. `mv -f -- "$beside" "$real"`.
  Step 4 is always before step 5 in the one script line. On any failure `beside` is removed (the trap of the swap), and
  the target is never touched. sudo itself keeps working, since nothing it reads has changed.
- **Exit codes.** `SudoStep` gains `Resolve`, `Check` and `NoVisudo`. `SudoCommand.Read` gives two new answers:
  - `CheckFailed(words)`: visudo's stderr, the copy's path replaced by the target's, so the line reads
    `/etc/sudoers.d/web:3:12: syntax error`. The banner shows it, prefixed "visudo refused the file; it was not saved.
    Your edits are kept."
  - `NoVisudo`: "user@host has no visudo, so a sudoers file cannot be checked and is not saved. Your edits are kept."
  `Resolve` failing gives StepFailed with its words. The private copy is removed as in every case.
- **Telling first (R9).** The line is "A sudoers file is saved only after visudo checks it; a file that fails the check
  is not saved." It goes, with no new look:
  - in the refusal banner's text, where the name shows a sudoers file;
  - in the password dialog's question;
  - in a `Dialogs.ConfirmAsync`, with the action "Check and Save", shown once a tab where neither showed it before the
    write: a link resolved after the click, or a login with NOPASSWD.
  The read-back and the stamp follow as for any sudo save. Later saves of the tab are checked the same way, without the
  line.
- **Rule test.** `SudoRulesTests` gains (f): in `SudoCommand`'s constant script, the sudoers `case` comes before the
  choice of swap or in place, and inside it `visudo -c -f` comes before its `mv`. It gains (g): no `SudoCommand` or
  `SudoSave` member takes a parameter that names a check, visudo or sudoers, by reflection, so the check cannot be
  skipped by a caller.
- **Tests.**
  - Fake: `FakeServer`'s root steps follow the script's branches. A fake `visudo` refuses a text holding a marker line
    and answers `…:<line>:<col>: syntax error` in sudo 1.9's form. A switch, `NoVisudo`, takes it away.
  - Unit `SudoSaveTests`:
    - `A_sudoers_file_is_checked_before_the_swap_and_given_root_0440`.
    - `A_bad_sudoers_file_is_never_moved_and_the_copy_removed`.
    - `A_link_to_sudoers_is_resolved_and_swapped_at_its_target_after_the_check` (the link stays a link).
    - `No_visudo_refuses_and_changes_nothing`.
  - Unit `SudoCommandTests`: `Read_gives_CheckFailed_with_visudos_line_on_the_targets_name`, and `IsSudoersName`.
  - Window:
    - `A_sudoers_file_says_first_that_visudo_checks_it` (the banner, the dialog, and the confirm for a NOPASSWD link).
    - `A_bad_sudoers_file_shows_visudos_line_and_keeps_the_edits`.
  - Real, `SudoServerTests`, as `nibbles-nopw`:
    - `A_good_sudoers_fragment_is_saved_root_0440_after_visudo`.
    - `A_bad_one_is_refused_with_visudos_line_and_sudo_still_works` (after it, `sudo -n true` still exits 0).
    - `A_link_to_the_sudoers_fragment_is_checked`.
    A guard in the test class fails any test that names a path under `/etc` other than `/etc/sudoers.d/nibbles-test`.
    The real `/etc/sudoers` is never a target.
  - Shot: `server-sudo-sudoers`, the banner with the line, in light and Passenger dark.
- **WSL setup.** `sudo-setup.sh` and the helper's `reset` also lay out:
  - `/etc/sudoers.d/nibbles-test` (root:root 0440, one harmless line, `Defaults:nibbles-nosudo !lecture`);
  - `/srv/nibbles-sudo/sudoers-link -> /etc/sudoers.d/nibbles-test`.
  The test users' own rules go in a separate file, `/etc/sudoers.d/nibbles-users`, which no test writes. The setup never
  writes `/etc/sudoers`. If a fault ever let a bad fragment through, sudo in the distro would stop. The way back is
  `wsl -d Ubuntu-24.04 -u root rm /etc/sudoers.d/nibbles-test`, written in the script's header.
- **Risks of it.**
  - `visudo -c -f` checks the file alone, its syntax and its own includes. It cannot know whether the rules still give the
    person sudo: a valid file can still take their rights away.
  - Sudoers at other places (`/usr/local/etc/sudoers` on the BSDs, or an `@includedir` elsewhere) is not recognised. It is
    saved as any root file, with no check.
  - `readlink -f` and `realpath` are on every Linux and BSD served. A server with neither cannot save any file with sudo
    (the `Resolve` step), which is said.

**Shared parts, made or extended first**
- Core `Remote/PosixShell.Quote`: single quotes, a `'` written as `'\''`. Moved from `RemoteRun.Quote` with the
  `dotnet:csharp-refactoring` skill; the scripts call the new home.
- Core `IRemoteCommands` (in `IRemoteLink.cs`): one SSH login with a command channel. It has `ConnectAsync(RemoteLogin)`,
  `RunAsync(line, input, most) → RemoteCommandResult(Exit, Output, Errors)`, `Dropped` and `Dispose`. `IRemoteLinks`
  gains `MakeCommands(connection)`. It is general, but a rule test keeps its callers to the sudo save (below).
- Core `RemoteSession`:
  - `RunWithCommandsAsync((link, commands) => …)` runs under the same one-at-a-time lock. It logs in the command channel on
    its first use with the same `loginFor`: the saved secret read again, the same `RemoteLogin.AcceptHostAsync` against
    `known_hosts`, and the keep-alive. That is one login, never retried by itself. A refused command login fails that save
    and leaves the page connected; the next "Save with sudo…" is the person asking again.
  - A drop of either login is the session's drop, and both close. Reconnect logs in SFTP alone; the next sudo save opens
    the command login again.
  - `Close` disposes both, and wipes the password.
  - The session also holds `Sudo`: the probe's answer and the `SudoPassword`.
- Core `Remote/SudoPassword`: the typed text as UTF-8 bytes, `IDisposable`, wiped by `CryptographicOperations.ZeroMemory`.
  `ToString()` gives "(hidden)". Its bytes are reachable only through `internal Input()` (the bytes and a newline), which
  only `SudoSave` calls.
- Core `Remote/SudoCommand`: the constant script, the line builders (`Probe`, `Put(swap | inPlace, …)`, `Cat`, `Remove`),
  `SudoStep`, `Read`, `Resolve` and `IsSudoersName(path)` (R9 amendment). No builder takes the password.
- Core `Remote/SudoSave`: the order above. It returns `SaveOutcome` with a new `Sudo` flag. It throws `SaveFailure`, which
  gains `Sudo` (a root-owned backup or temporary file is left) and `SudoFailure(answer, words)` for the controller's words
  and its re-ask.
- Core `SafeSave`: a Denied from the in-place `WriteOverAsync` now throws `SaveFailure { WriteRefused: true }` (the backup
  is removed, as now). This is the one sign that offers sudo: a Denied from a stat or a read never does.
- `Nibbles.Remote`: `SshNetCommands : IRemoteCommands` over SSH.NET's `SshClient`:
  - It runs `CreateCommand(line)`, writes `input` through `CreateInputStream()` and closes it, reads stdout (capped) and
    stderr, and gives `ExitStatus`. The worker checks `CreateInputStream` in 2026.0.1's source; if it is not there, stop
    and report rather than put the password elsewhere.
  - SSH.NET's logging stays unset.
  - The login code now in `SshNetLink` (`Methods`, `OpenKey`, `Answers`, `Forgetting`, `CountedPassword`,
    `PreferKnownKeys`, `OnHostKey`, `TranslateConnect`) moves to an internal `SshNetLogin` used by both, on SSH.NET's
    shared `BaseClient`. One way to log in, one host-key check, the secret forgotten after the connect in both.
- Ui `Tags.Word(text)`: a word in a chip, for a tab's or a bar's state ("Saved with sudo", and later "Read only"). It has
  a new class `wordChip` (`StyleClasses.WordChip`) styled in `Styles.axaml` from the key chip's tokens and brushes, and
  its tip goes through `Tips.Set`.

**The feature (App)**
- `ServerFiles/ServerFilesController.Sudo.cs` (a partial, as `.Modes.cs`):
  - `SaveWithSudoAsync(tab)` asks the password through `SecretAnswer ?? Dialogs.AskSecretAsync`. The dialog is never
    filled from the connection's saved secret (Q2).
  - It runs `SudoSave` in `session.RunWithCommandsAsync`. A WrongPassword wipes the held password and asks again within the
    same save, so the private copy is made once.
  - On success: `FileState.Sudo = true`, `MarkSaved`, the stamp, `host.Say(Words.SavedWithSudo)`, `host.ShowStatus()` (for
    the chip).
  - `SaveFileAsync` goes straight to it while `FileState.Sudo` holds (R2). `SaveFailure { WriteRefused }` sets
    `FileState.SudoOffered`, and `Choices(tab)` then puts "Save with sudo…" first.
  - `Leftover` gains `Sudo`. A root-owned backup is restored and deleted through `SudoSave.RestoreAsync` and `RemoveAsync`
    (the same dd write, read-back and `rm`). A root-owned `.tmp` left by a drop is not tried over SFTP. It stays named, and
    the next sudo save of that file removes it in its script.
  - `SavesWithSudo(tab)` serves the path bar.
- `ServerFilesWords.cs`: every word above.
- `Shell/MainWindow.Actions.cs`: `SaveWithSudo` (`PaletteOnly`; `Can`: a remote tab in front whose save was refused for
  permission, or which saves with sudo; `Why`). The banner's button runs it.
- `Shell/MainWindow.axaml` and `.axaml.cs`: a `ContentControl x:Name="PathState" DockPanel.Dock="Right"` in `PathRow`,
  filled with `Tags.Word(ServerFilesWords.SavedWithSudo)` while `server.SavesWithSudo(Active)`, else empty.
- Docs: `docs/architecture.md` (`Nibbles.Remote`'s command login), `docs/look.md` (the path bar's state chip),
  `docs/STATUS.md`.

**Fake server and real server**
- `tests/Shared/FakeServer.cs` gains `Sudo` (`None`, `NotAllowed`, `NoPassword`, `Password(text)`, `NeedsTty`) and a fake
  `IRemoteCommands`:
  - It counts `CommandLogins`, and records each line and each input apart.
  - It accepts only lines whose script equals `SudoCommand`'s constant. It unquotes the arguments (a small single-quote
    reader in the fake) and does the step on its tree as root: owner, group and mode set, a new inode on swap, the length
    history in place.
  - It answers with real sudo 1.9 texts.
  - Switches: `DropBeforeCommand`, `DropAfterCommand` (the step done, the answer lost), `SudoReadBackDiffers`, and
    `RootOnly(path)` (SFTP reads denied, for the `cat` read-back).
- WSL (O2): `tests/RealServer/sudo-setup.sh`, run once with sudo by the owner. CI's Ubuntu job runs it itself. It makes:
  - the users `nibbles-nopw` (`NOPASSWD: ALL`), `nibbles-pw` (a random password written to the WSL user's
    `~/.config/nibbles-tests/sudo-password`, mode 600) and `nibbles-nosudo`, each authorising the fixture's test key;
  - `/srv/nibbles-sudo/`, owned by root, mode 0755;
  - a root helper, `/usr/local/sbin/nibbles-sudo-fixture`, with fixed verbs only: `reset`, which lays out
    `app.conf` (root:adm 0640, CRLF with a mark), `secret.conf` (root 0600) and `link.conf ->` a file in a second root
    folder, and `sshd <user> <port> <pubkey>`;
  - one sudoers line letting the WSL user run that helper, and nothing else.
  `SudoServerTests` starts one `sshd` as each user through the helper and is skipped, saying so, where the helper is
  missing.

**R item → proof** (window tests in new `tests/Nibbles.Tests/Window/ServerSudoTests.cs` against `FakeServer`; unit tests in
`tests/Nibbles.UnitTests/`; real ones in `tests/Nibbles.Tests/SudoServerTests.cs`)
- R1: `A_refused_save_offers_Save_with_sudo_and_nothing_runs_until_it_is_clicked` (no command login or line before the
  click). `Only_a_refused_write_offers_sudo` (a drop, a mismatch, a denied stat and a missing file offer none). Unit
  `SafeSaveTests.A_refused_write_is_marked_WriteRefused`. Shot `server-sudo-offer`.
- R2: `After_a_sudo_save_Ctrl_S_uses_sudo_without_asking_and_the_path_bar_says_so` (the chip and its tip; no normal save
  tried). `A_reopened_tab_saves_normally_first`. Shot `server-sudo-saved`.
- R3:
  - `The_password_is_asked_once_for_two_files_of_one_server_naming_server_and_user` (the dialog's title and question).
  - `A_NOPASSWD_login_is_asked_nothing`.
  - `The_saved_login_password_is_never_given_to_sudo` (the fake's sudo password is the login secret; with the dialog
    cancelled, no input ever holds it).
  - `The_password_is_in_no_file_log_or_crash_log`: a marker password, a fault forced after the save, then every file under
    `NIBBLES_HOME`, the test folder and temp, `crash.log` included, searched.
  - `Closing_the_session_wipes_it` (asked again after the last tab closes).
  - Unit `SudoPasswordTests` (wiped, `ToString`) and `RemoteSessionsTests.Close_wipes_the_sudo_password_a_drop_keeps_it`.
  - Shot `server-sudo-password`.
- R4:
  - `A_wrong_password_says_so_and_asks_again_and_nothing_retries` (attempts on the fake equal the passwords typed; each
    input is one line).
  - `Not_in_sudoers_says_the_servers_words_and_keeps_the_edits`.
  - `Requiretty_and_no_sudo_say_so`.
  - `Cancel_keeps_the_edits_and_the_offer`.
  - Unit `SudoCommandTests.Read_*` over real sudo texts, lecture included.
- R5:
  - Unit `SudoSaveTests`:
    - `Swap_keeps_owner_group_mode_and_setuid_bytes_for_bytes_with_a_new_inode`.
    - `The_private_copy_is_ours_0600_before_a_byte_and_removed_after_success_and_every_failure`.
    - `A_copy_that_differs_is_never_swapped_in`.
    - `Read_back_over_SFTP_else_through_sudo_cat`.
    - `A_read_back_that_differs_keeps_the_edits_and_an_in_place_backup`.
    - `A_link_is_written_in_place_never_emptied_with_a_backup_removed_after_the_match` (the length history).
    - `A_path_with_a_control_character_is_refused` (sudoers is the R9 amendment's).
  - `SudoCommandTests`: quoting of spaces, `'`, `$`, `` ` ``, `*` and a leading `-`; the script constant; `env LC_ALL=C`;
    `-n` against `-S -p ''`.
  - Window: `A_read_back_that_differs_keeps_the_tab_dirty_and_says_so_with_sudo`.
- R6: Unit `A_drop_before_the_command_leaves_the_file_and_names_the_copy` and `A_drop_after_the_command_started_finishes_on_the_server`.
  Window `A_drop_mid_sudo_save_keeps_the_edits_and_Reconnect_saves_again` (one SFTP login and one command login after
  Reconnect; the copy swept). `A_left_root_backup_offers_Restore_through_sudo`.
- R7:
  - Rule test new `tests/Nibbles.Tests/SudoRulesTests.cs`:
    - (a) a sudo call (`\bsudo\s+-`) appears in code only in `SudoCommand.cs`;
    - (b) `MakeCommands(`, `RunWithCommandsAsync(` and `IRemoteCommands.RunAsync` are called only in `RemoteSessions.cs`,
      `SudoSave.cs` and `ServerFilesController.Sudo.cs` (beyond the interface and the adapter);
    - (c) `SudoPassword` is named only in Core's `Remote/` sudo files, `RemoteSessions.cs` and
      `ServerFilesController.Sudo.cs`, never in `Nibbles.Terminal`, `ServerScripts/`, `Connections/` or a terminal type;
    - (d) no `SudoCommand` method takes a `SudoPassword`, by reflection;
    - (e) `Input()` is called only in `SudoSave.cs`.
  - `RemoteRunRulesTests`, amended narrowly: `Nothing_that_runs_a_script_uses_sudo` stays as it is (`RemoteRun.cs` and
    `ServerScripts/` hold no sudo). `A_mode_is_set_only_…` gains `SudoSave.cs`, for the private copy's 0600. Its summary
    names the sudo save.
  - Unit `SudoSaveTests.The_password_goes_only_to_standard_input`: the marker is never in a line or in the fake's
    `Operations`, only in the input of `-S` lines, as one line.
- R8:
  - The tests above.
  - `SudoServerTests` (WSL):
    - `A_root_owned_file_is_saved_with_sudo_keeping_owner_group_mode` (`nibbles-nopw`, `app.conf`: 0640 root:adm, a new
      inode, the bytes with their mark and CRLF).
    - `A_password_login_saves_with_the_password_on_standard_input` (`nibbles-pw`).
    - `A_wrong_password_is_refused_once` (WrongPassword).
    - `A_login_with_no_sudo_says_the_servers_words` (`nibbles-nosudo`).
    - `A_link_into_a_root_folder_is_written_in_place_and_stays_a_link`.
    - `A_root_only_file_is_read_back_through_sudo` (`secret.conf`, through `SudoSave` directly).
    - `A_sudo_save_is_one_more_login_and_a_second_is_none` (`Accepted publickey` counted).
  - Shots `server-sudo-offer`, `server-sudo-password`, `server-sudo-saved`, in light and Passenger dark, looked at beside
    the banner and dialogs of the first ledger and `reference/passenger-look.png`, the comparison written as evidence.
  - Rule tests: `DesignRulesTests`, `KeyRulesTests` (`wordChip`), `MenuRulesTests` (`SaveWithSudo` `PaletteOnly`),
    `LayeringTests`.
- R9: every test, the rule (f) and (g), the WSL fixture and the shot `server-sudo-sudoers`, all named in the R9
  amendment above.

**Risks**
- A home on NFS with `root_squash`: root cannot read the 0600 copy. The step fails with the server's words (`cat:
  Permission denied`), and the edits stay.
- `requiretty` (old RHEL defaults) is refused, not met with a pty: a pty would echo and mix the streams.
- Each wrong password is one failed try in the server's PAM, which counts toward `pam_faillock`. Only the person's own
  answers are sent.
- The probe and every command show in the server's auth log, and `ps` shows the line, which holds paths, never the
  password. The second login is one more login alert (A4 of the first ledger), as Q5 accepted.
- The swap loses ACLs, extended attributes and a hard link, as Q13 accepted. The new file takes the folder's default
  SELinux label.
- The password's bytes are wiped. The `TextBox`'s string and SSH.NET's send buffers stay until the GC reclaims them.
- `SshCommand.CreateInputStream` must close stdin for sudo to see the end of input. If it does not, `-S` hangs. The
  worker proves it against WSL first.

**Plan-ready groups** (no file in two)
- A, Core, Remote and tests (first):
  - Core: `PosixShell.cs` and `RemoteRun.cs`'s callers; `IRemoteLink.cs`; `RemoteSessions.cs`; `SafeSave.cs`;
    `SudoPassword.cs`; `SudoCommand.cs`; `SudoSave.cs`.
  - `Nibbles.Remote`: `SshNetLogin.cs`, `SshNetLink.cs`, `SshNetCommands.cs`, `SshNetLinks.cs`.
  - `tests/Shared/FakeServer.cs`; the unit tests; `SudoServerTests.cs`; `tests/RealServer/sudo-setup.sh` and the
    helper; `.github/workflows/ci.yml`.
- B, Ui (alongside A): `Tags.cs`, `StyleClasses.cs`, `Styles.axaml`, and a test in `tests/Nibbles.Tests/Window/` for the
  chip.
- C, App (after A and B):
  - `ServerFiles/ServerFilesController.cs`, `.Sudo.cs` and `ServerFilesWords.cs`.
  - `Shell/MainWindow.Actions.cs`, `MainWindow.axaml`, `MainWindow.axaml.cs` and `MainWindow.ServerFiles.cs`.
  - `ServerSudoTests.cs`, `SudoRulesTests.cs`, `RemoteRunRulesTests.cs` and `MenuRulesTests.cs` if needed.
  - The shots and the docs.

**Open points**
- O1 How long the sudo password is held (R3 against the session). Recommendation: until the server's session closes,
  that is its last page and file, or a wrong password, whichever is first. It is kept across a drop and Reconnect. Read
  so, R3's "while the window is open" becomes "while the server is open in the window". — answer: as recommended (owner, 2026-12-19, A6)
- O2 The WSL setup for R8. It makes three local test users (one NOPASSWD, one with a random password, one with no sudo),
  `/srv/nibbles-sudo`, a root helper with fixed verbs, and one sudoers line for the WSL user to run that helper.
  Recommendation: yes. The owner runs `sudo bash tests/RealServer/sudo-setup.sh` once in Ubuntu-24.04, and CI runs it
  itself. Without it, R8's real cases are skipped, saying so, and are proven on the fake only. — answer: as recommended (owner, 2026-12-19, A6)
- O3 The second login when the SSH password or passphrase is not saved. Recommendation: ask for it again, as Reconnect
  does, and keep the login secret unheld (F10). The dialog says it is for the sudo login. A saved secret, the usual
  case, asks nothing. — answer: as recommended (owner, 2026-12-19, A6)

## Plan

The Design's plan-ready groups, as they are. No file is in two groups.

- **Group A** (worker, first): Core, `Nibbles.Remote`, `tests/Shared/FakeServer.cs`, the unit tests, `SudoServerTests.cs`,
  `tests/RealServer/sudo-setup.sh` and its root helper, `.github/workflows/ci.yml`. First step: prove against WSL's sshd
  that SSH.NET 2026.0.1's command stdin closes so `sudo -S` sees the end of input; if not, stop and report. Proves R3
  (the holder), R4, R5, R6, R7 (the library's part) and R9's script, with unit and real-server tests.
- **Group B** (worker, alongside A, in its own worktree): `Tags.cs`, `StyleClasses.cs`, `Styles.axaml` and a window test
  of the chip. Merged into this branch before C.
- **Group C** (worker, after A and B): the App's `ServerFiles/` files, `Shell/MainWindow.*` named in the Design, the
  window tests `ServerSudoTests.cs`, `SudoRulesTests.cs`, the narrow `RemoteRunRulesTests.cs` change, `MenuRulesTests.cs`
  if needed, the shots and the docs. Proves R1, R2, R3 (the dialog), R7's rule test, R8's pictures and R9's notice.
- Then: the whole suite, the real-server tests in WSL once the owner has run the setup, the reviewer.

## Review

Reviewer, 2026-12-19, at c1721c7 (range 7fccc4d..HEAD).

**Verdict: fail.** F1 lets a crafted file name run commands on a server whose login shell is fish, and as root where sudo
needs no password. F2 and F3 are root races that someone who can write the target's folder can win. R1 to R7 hold as
written, and their evidence is real. R8 and R9 are left unticked, rightly, until the real-server run.

**Gates** (`-c Release`): build 0 warnings, 0 errors. `Nibbles.UnitTests` 737 passed, 6 skipped. `Nibbles.Tests` 830
passed, 50 skipped. 0 failed. The 6 unit skips are `SudoScriptTests`' root-script cases, which run only on Linux. I ran
them in WSL (`~/nibbles-linux` at c1721c7) with `SudoCommandTests` and `SudoSaveTests`: 61 passed, 0 skipped.

**Asks against items.** Each of A1 to A6 is covered. A5's two halves are in R9: the visudo check, and the notice that
appears in the banner, the password question and the "Check and Save" confirm. Q1 to Q6 and O1 to O3 are carried into the
items and the code. No ask lacks an item.

**Items.**
- R1 to R7: I opened the named tests and they assert what their items say. Two examples: `The_password_goes_only_to_standard_input`
  checks every line and every operation, and allows only one input line, on `-S`. `The_password_is_in_no_file_log_or_crash_log`
  forces a crash-log entry and then searches the data folder, the rig and temp.
- Pictures looked at:
  - `server-sudo-offer-light`: Save with sudo… comes first, with a gap before the buttons.
  - `server-sudo-password-dark`: the secret dialog, naming the server and the user.
  - `server-sudo-saved-light`: the chip reads in the accent, so the R2 fix holds.
  - `server-sudo-sudoers-refused-dark`: visudo's line is on the target's name, and the edits are kept.
- R8 and R9 stay open: `SudoServerTests` has not run, since the owner has not run the setup.

**Findings**, most serious first:
- **F1 (high, on servers whose login shell is fish).** A backslash in a path breaks the quoting of every sudo line.
  - Where: `PosixShell.Quote` (`src/Nibbles.Core/Remote/PosixShell.cs:7`), used by `SudoCommand.Put`, `Cat`, `Remove` and
    `Resolve` (`SudoCommand.cs:148-160`).
  - Why: SSH runs the line through the login shell. The Design supports fish (`env` is there for it). Inside fish's single
    quotes, `\'` and `\\` are escapes.
  - Example: a file named `a\';id>p;#` is quoted as `'…/a\'\'';id>p;#'`. Fish closes the quote early and runs `id>p` as the
    login user. An injected `sudo -n …` runs as root where sudo needs no password.
  - Exposure: anyone who can put a file in a folder the person cannot write, which is exactly the case where sudo is offered.
  - What is checked now: `SudoSave.PutAsync` (`SudoSave.cs:89`) refuses only control characters. `SudoCommandTests`' quoting
    cases have no backslash. `RemoteRun.CdLine` shares the quoting, but that path is the terminal's and existed before.
  - Fix: refuse `\` in any path a sudo line carries, or keep paths off the command line. Either way, add a rule or unit test
    with a backslash name.
- **F2 (medium).** In the root script, `chown`/`chmod` follow a link at `$beside` (`SudoCommand.cs:120-121, 129-130,
  135-136`).
  - The attack: `$beside` is a known name in the target's folder, and `ps` shows it. In a folder another user can write (no
    sticky bit), they can replace root's new file with a link between `cat >` and `chown`. Root then chowns or chmods any
    file, for example `/etc/shadow` to the target's owner and mode. `die` then removes only the link.
  - A second path: `set -C` does not stop `>` from opening, through a link, an existing file that is not a regular file (a
    device or a FIFO).
  - Already mitigated: sticky folders with Linux's `protected_symlinks`.
  - Fix: `chown -h`. Make `beside` inside the script and check it is a regular file that is not a link. Or refuse a folder
    others may write. A `SudoScriptTests` case should plant the link.
- **F3 (medium).** The in-place branch writes `"$target"`, not the `"$real"` it resolved (`SudoCommand.cs:134-139`, resolved
  at :114).
  - Whoever can write the link's folder can point the link at `/etc/sudoers.d/x` or `/etc/sudoers` after `readlink -f` and
    before `dd`. The bytes then go in unchecked, which bypasses R9's "nothing skips the check".
  - Fix: write through `"$real"` in that branch, and back up `"$real"`. This also narrows F2's race for links.
- **F4 (low).** Rule (b) only sees calls on variables named `commands` or `made`
  (`tests/Nibbles.Tests/SudoRulesTests.cs:37`, `\b(commands|made)\.RunAsync\(`). An `IRemoteCommands` held under any other
  name passes. Rule (a) also misses a `sudo` call written with no flag after it.
- **F5 (low).** A link to a sudoers file is swapped at its real path, but `SudoSave` still treats the save as in place
  (`SudoSave.cs:121-124`).
  - It reports `InPlaceReason.Link`.
  - On a read-back mismatch it names `beside` (a `.bak` in the link's folder) as a root backup. That backup was never made,
    so the Restore it offers would fail.
- **F6 (low).** `visudo -c -f` checks the fragment alone (`SudoCommand.cs:123`).
  - A fragment that is valid alone but clashes with the rest of the configuration is not caught. The Design's risk names lost
    rights, not this.
  - Fix: keep the old file, run `visudo -c` on the whole configuration after the `mv`, and put the old file back on failure.
- **F7 (low, the test setup).** `sudo-setup.sh` gives `nibbles-pw` a real password with sudo `ALL`.
  - That password is kept in the tester's home. Where the distro's own sshd allows passwords, that is a full-root login.
  - The setup's header should say so; the users are already in its undo list. The rest of the grant is narrow:
    - the tester gets NOPASSWD on the fixed-verb helper only;
    - the helper checks its user, port and key;
    - its sshd listens on 127.0.0.1 only;
    - `/etc/sudoers` is only read, and each fragment is checked with visudo before its move.

**Checked and fine:**
- The password: it is held only as bytes and wiped on close and on a wrong password. `Input()` is copied and zeroed after
  each command. It goes only to `-S` stdin, and the script's `exec </dev/null` stops leftover input from being read.
  `cat`/`rm`/`readlink` read no stdin.
- No retry happens by itself.
- The exit codes 71 to 81 are distinct from sudo's.
- The sudoers branch: the `case` comes before the choice, visudo before `mv`, the dot name, and root 0440.
- The narrowed `RemoteRunRulesTests`: only `SudoSave.cs` was added to the mode rule. `Nothing_that_runs_a_script_uses_sudo`
  is unchanged. Helpers were widened to `internal` for `SudoRulesTests`.
- Layering, tokens and keys: `Tags.Word` and `wordChip` are in Ui, `Gaps.Wide` in `Banner`, and the words are in
  `ServerFilesWords`. There is one `AppAction`, and the feature's code is in `ServerFiles/` behind its host.
- No private names in the diff.

**Not checked:**
- The real sudo, sshd and visudo runs (`SudoServerTests`; the owner's setup has not run). I did not run the setup.
- F1 against a real fish shell, and F2/F3 as live exploits. All three are reasoned from shell semantics, not reproduced.
- The other `ServerSudoTests` asserts, beyond those named above.
- The `-light`/`-dark` pairs I did not open: `server-sudo-offer-dark`, `server-sudo-password-light`, `server-sudo-saved-dark`
  and both `server-sudo-sudoers` pictures.
- Linux CI.

**Fixes** (main session, 2026-12-22, `1fc336e`). Each finding has a test that fails without its fix.
- F1: `PosixShell.Quote` puts a `'` and a `\` outside the quotes, each after a backslash, so a word is one word to sh, csh
  and fish. This also covers the terminal's `cd` and `./name` lines (`RemoteRun`), which share it. Tests:
  `PosixShellTests.A_quoted_word_is_one_word_to_sh_and_to_fish` (reads the line as sh and as fish read it; WSL has no fish to
  run), `SudoCommandTests.Every_path_is_quoted_as_one_word` (the review's name), and
  `SudoSaveTests.A_name_with_a_backslash_and_a_quote_is_saved_as_that_name`.
- F2: the root script makes every new file in a folder of root's own. That folder is made 0700 in the target's folder,
  entered, and checked to be that very folder, owned by root and empty. `chown` and `chmod` touch only a file in it. A file
  leaves it only by a rename onto its name, which follows no link (`mv -T` where there is one; a folder at the name stops
  it). Tests: `SudoScriptTests.A_link_or_a_folder_planted_where_the_script_works_stops_it_and_is_not_followed` (a link
  planted at the folder's name: nothing is made where it points and its mode is unchanged),
  `A_swap_through_a_linked_folder_or_beside_nothing_else_named_new_works`.
- F3: the target is named once, to find where it is. A file written in place is written through a hard link to it held in
  that folder, made with `ln -P` so a link is not followed, and checked to be a regular file, so its name cannot be turned
  elsewhere after the check. Its backup is made from the same open file, beside the link. Tests:
  `SudoScriptTests.The_target_is_named_once_to_find_where_it_is_and_written_only_through_the_held_file`,
  `A_link_in_another_folder_has_its_backup_beside_the_link_and_nothing_left_beside_the_file`, and the earlier in-place tests.
- F4: rule (b) finds a command login under any name (declared, made by `MakeCommands`, or a lambda's parameter), and lists
  the files that name `IRemoteCommands`. Rule (a) also catches `sudo` as a command with no flag, after `env`, after a
  separator, or as a program's name. Tests: `SudoRulesTests.The_rule_sees_a_command_login_under_any_name`,
  `The_rule_knows_a_call_from_words`.
- F5: where a link leads to a sudoers file (resolved as root before the command), the save is a swap with no backup: no
  `InPlaceReason.Link`, and no Restore of a backup never made. Test:
  `SudoSaveTests.A_link_to_sudoers_is_resolved_and_swapped_at_its_target_after_the_check`.
- F6: after the move, `visudo -c` checks the whole configuration. Where it was good before and is not now, the old file
  (kept as a hard link) is put back and visudo's words are shown. Tests:
  `SudoSaveTests.A_sudoers_file_that_clashes_with_the_rest_is_put_back` (fake server),
  `SudoScriptTests.The_whole_configuration_is_checked_after_the_move_and_the_old_file_put_back`.
- F7: `sudo-setup.sh`'s header says that `nibbles-pw` has a real password with full sudo, that the tester is root through the
  helper, and how to check that the distro's own sshd takes no passwords.
- Runs: Windows `Nibbles.UnitTests` 747 passed, 9 skipped (Linux-only). WSL, real `sh`: the 84 `Sudo*` and `PosixShell`
  unit tests passed. WSL, real sudo (`SudoServerTests`): 10 passed. The eleventh,
  `A_sudo_save_is_one_more_login_and_a_second_is_none`, needs the helper's `accepted` verb, which is installed only when the
  owner runs the setup again. Windows `ServerSudo`, `SudoRules`, `RemoteRun` and `ServerScripts`: 81 passed.

**Re-review** (reviewer, 2026-12-22, range `9138b54..637d3c3`).

**Verdict: fail.** The fixes close F1, F2 (as written), F4, F5, F6 and F7, and the old in-place race of F3. But the new swap
branch moves the file onto the name the target *resolves to when the script runs*, where the old one renamed onto the
target's own name (which replaces a link and follows nothing). G1 below is a root write, with the target's owner and mode, to
any path that someone who can write the target's folder chooses. I reproduced it.

**Gates** (`-c Release`): build 0 warnings, 0 errors. `Nibbles.UnitTests` 747 passed, 9 skipped. `Nibbles.Tests` 841
passed, 50 skipped. 0 failed. WSL (`~/nibbles-linux` at 637d3c3, real
`sh`): the `Sudo*` and `PosixShell` unit tests, 84 passed, 0 skipped.

**Each earlier finding:**
- F1: closed. `'`→`'\''` and `\`→`'\\'` (outside the quotes) give one word in sh, csh and fish. The tests read the review's
  name, and the save test saves it.
- F2: closed as written. `chown`/`chmod` touch only `new` in a 0700 room that root made, entered with `cd -P` and checked
  by `pwd -P`, `-O` and `ls -ldn`. A room planted by another user, or a link there, makes `mkdir` fail, so the script exits
  with nothing written (my run: exit 71). `die`'s `cd ..` after the room was renamed is harmless. `..` stays the folder,
  since a 0700 room cannot be moved to another parent by others. `rmdir` follows no link and removes only an empty folder.
- F3: the read-then-write race is closed. `held` is a hard link inside the room and is checked `! -h` and `-f`, and `dd`
  writes through it. The backup reads the same open file (`<held 3<held`). `$name.b` is a room of its own, so it does not
  collide when the link sits in the same folder. But see G1 and G2.
- F4: closed. Rule (a) has small false negatives that do not matter (an interpolated `$"sudo {x}"`, `"sudo\t"`), and rule
  (b) misses an alias (`var x = commands;`). Neither is worth a finding.
- F5: holds in `SudoSave.cs:107-110`. A link resolved (as root) to a sudoers file is sent as a swap: no backup is named, no
  `InPlaceReason.Link` is reported, and no Restore is offered. If the link is re-pointed between this resolve and the
  script, the script decides by itself. That is safe for sudoers, but see G1.
- F6: holds. `visudo -c` checks the whole configuration after the move, and only when it was good before. On a failure,
  `put old` puts the old file back and the script exits 80. The fake server answers a clash with Check and leaves the old
  node in place (`FakeServer.cs:840-846`).
- F7: closed (`sudo-setup.sh:24-26`).

**New findings**, most serious first:
- **G1 (high, a regression from `1fc336e`).** The script trusts what `$target` resolves to when it runs, not what the app
  looked at.
  - Where: `SudoCommand.cs`'s Script, `real=$(where "$target"); folder=${real%/*}; base=${real##*/}`. Both branches then
    act there: the swap branch with `enter "$folder"` … `put new "$base"`, and the in-place branch with `ln -P "../$base" held`.
  - The swap attack: a plain file is stat'd (`SudoSave.cs:88`, which gives the owner and mode). The person then types the
    password, so the window is human-length. Meanwhile someone who can write the folder replaces the file with a link to
    `/etc/passwd`. Root resolves the link and moves a new file onto `/etc/passwd`, given `$owner` and `$mode` (`chown` in
    the room, then the rename).
  - Why it is high: where the person is sudo-editing another user's file in that user's own folder (`/home/bob/app.conf`),
    `$owner` is bob, and bob then owns `/etc/passwd`. The old script renamed onto `"$target"`, which replaced the link and
    so was safe.
  - The in-place attack: re-point the link after the stat. Root writes the person's text into the new destination. It also
    publishes that file's old bytes as the "backup" in the link's folder, under the stat'd owner and mode.
  - Reproduced in WSL as an ordinary user, with the extracted Script and an owned temp tree:
    - swap: a link planted at `shared/f` → `secret/victim` (0600). `victim` was replaced, now mode 644.
    - in place: `f` re-pointed to `secret/v2` (0600). `v2` was overwritten, and `shared/.f.bak` held its secret, 0644.
  - Fix:
    - Swap: rename onto `$target`'s own name in its own folder. Resolve only to decide the sudoers case, and refuse if the
      name is a link where the app saw a file (`[ -h "$target" ]`).
    - In place: pass the real path the app resolved (and saw the owner and mode of), and refuse if `where "$target"`
      differs. Also check `held`'s `uid:gid` against what was stat'd.
    - Plant a link at the target between stat and script in a `SudoScriptTests` case.
- **G2 (low, not Linux).** `ln -P … || ln …` falls back to plain `ln` on any failure of the first, not only when `-P` is
  unknown.
  - An attacker can make the first fail (remove the name for a moment) and then plant a link.
  - POSIX leaves it to the system whether plain `ln` follows a link (FreeBSD's does). Where it does, `held` is a hard link
    to the link's destination, passes `! -h`/`-f`, and F3 is back.
  - On Linux, `link(2)` follows no link, so GNU and BusyBox are safe.
  - Fix: fall back only where `-P` is not known, probed the way `mv -T` is.
- **G3 (low, not GNU).** Where `mv` has no `-T`, `put`'s `[ -d "../$2" ]` check is racy.
  - A folder, or a link to one, planted at the name after the check gets root's file moved *into* it as `new`, with the
    target's owner and mode. It can also replace an existing `new` there.
  - Fix: where there is no `-T`, refuse to save.
- **G4 (low, availability).** A room that is left behind blocks every later save of that file. It can be a crash, a
  `SIGKILL`, a failed check in `enter` after `mkdir`, or `put old … || exit 75` in the sudoers branch.
  - `mkdir` fails with "File exists" (exit 71/76). The room is root's, so the person cannot remove it.
  - Anyone who can write the folder can do the same on purpose. The name is predictable (`ps`).
  - Fix: random room names, or the words saying what to remove.
- **G5 (low).** A write in place now needs a hard link in the file's folder. That fails where `dd` through the link worked
  before: a filesystem with no hard links (vfat/exfat, some FUSE), and a bind-mounted file (`EXDEV`). The person sees
  "Backup" failed with no reason. This affects links only.

**Not checked:**
- csh/tcsh and fish, run for real: WSL has neither. Also `!` in a path under a csh login.
- FreeBSD and BusyBox `ln`/`mv` (G2 and G3 are reasoned, not run).
- `SudoServerTests` (real sudo). The main session reports 10 of 11.
- The pictures: no UI changed in this range.

**Fixes after the re-review** (main session, 2026-12-22, `daf9728`, `HEAD`).
- G1: the script acts only on what the program looked at. For a file the program saw as plain, the swap refuses a link at
  its name and renames onto the name itself, in the folder it resolves; a rename follows no link. For a link, the program
  has root resolve it first and passes that path as an eighth argument. The script writes nothing unless the link still
  leads there, and only through the held file, whose owner and group must be the ones the program saw. A Restore is
  written through that way too. A mismatch is the Resolve step, worded "changed while it was being saved … nothing was
  written". Tests: `SudoScriptTests.A_file_turned_into_a_link_after_it_was_looked_at_is_never_followed` (the reviewer's
  case: a link to a 0600 file planted after the look, for both kinds; that file is untouched and no backup is made),
  `A_held_file_whose_owner_is_not_the_one_looked_at_is_not_written`,
  `The_target_is_checked_against_what_was_looked_at_and_written_only_through_the_held_file`, and
  `SudoSaveTests.A_link_is_written_only_where_root_found_it_leads_and_a_plain_file_at_its_own_name`. A swap whose folder is
  not there now stops at Resolve too.
- G2: `ln -P` is probed once in the room, as `mv -T` is. The script then uses it, or plain `ln` where there is no `-P`;
  it no longer falls back after any failure.
- G5: a hard link that is refused (a vfat or FUSE file system, a file bind-mounted into place) is a step of its own,
  `SudoStep.Hold` (exit 82). Its words say the file system does not allow the hard link Nibbles holds the file by. Not
  run: WSL has no such file system at hand.
- G4: not changed. The room's name is the backup's name, which `SafeSave.TemporaryName` makes from random bytes, new for
  each save. So a room left behind is clutter beside the file, never a block on the next save, and no one can guess it in
  advance.
- G3: not changed, recorded. Where `mv` has no `-T` (not GNU, not BusyBox 1.36 or later), a folder planted between `put`'s
  check and the move takes root's new file inside it, with the person's text and the target's owner and mode. It writes
  over nothing. The owner may decide whether that is worth refusing a sudo save where `mv -T` is missing.
- Runs: Windows `Nibbles.UnitTests` 748 passed, 11 skipped (Linux only). WSL, real `sh`: the 87 `Sudo*` and `PosixShell`
  unit tests passed. WSL, real sudo: 10 of 11; the eleventh waits for the owner to run the setup again (R8). Windows
  `ServerSudo`, `SudoRules`, `KeyRules` and `DesignRules`: 80 passed.

**Second re-review** (reviewer, 2026-12-22, range `0c7f32b..8cfbe0b`).

**Verdict: fail.** The fixes close G1 as I wrote it: a link at the file's own name, and a link re-pointed after root
resolved it. G2 and G5 are closed. But G1 is still open by two other ways in. In the swap, a folder *above* the file can be
turned into a link (H1). In the write through a link, the destination is still taken after the password is typed, and
nothing compares it with the file the tab opened (H2). Both give a root write, with the owner and mode the program saw, to a
file that someone who can write a folder on the path picks. I reproduced H1 and the script half of H2 in WSL.

**Gates** (`-c Release`): build 0 errors (warnings are errors). `Nibbles.UnitTests` 748 passed, 11 skipped.
`Nibbles.Tests` 841 passed, 50 skipped. 0 failed. WSL (`~/nibbles-linux` at `8cfbe0b`, real `sh`): the `Sudo*` and
`PosixShell` unit tests, 87 passed.

**The re-review's findings:**
- G1, the file's own name: closed. In the swap, `[ -h "$target" ]` refuses a link there. A link planted after that check is
  replaced by `rename(2)` (`mv -fT new ../$base`), which follows no link in the last name. That is harmless: whoever can
  write the folder could remove the name anyway, and the new file carries the person's text and the owner the program saw.
  `SudoScriptTests.A_file_turned_into_a_link_after_it_was_looked_at_is_never_followed` shows it.
- G1, a re-point after root resolved the link: closed. `[ "$real" = "$expect" ]` runs, then `enter` pins the folder (its
  `pwd -P` must equal the folder). After that, `held` is a hard link made through the pinned `..`, checked `! -h` and `-f`,
  and its `uid:gid` must equal `$owner`.
  - What is left between `where` and `ln` is a hard link to some other file planted at `$base`. With
    `fs.protected_hardlinks=1` (the default on Debian, Ubuntu and Fedora), the attacker can only link files he owns. Those
    fail the `uid:gid` check unless the file was his anyway. On a system without that protection the attacker could link any
    file with the same owner. I count that within G2's "not Linux" note, not as a new finding.
  - But see H2: `expect` and `$owner` are taken too late.
- G2: closed. `ln -P` is probed in root's 0700 room, where no one else can disturb it. On failure the script no longer
  falls back to plain `ln`.
- G3: fine to leave to the owner. The note's "it writes over nothing" is wrong, though. Where the planted thing is a *link*
  to a folder (as G3 said), root's file goes into that folder as `new`, with the target's owner and mode. That replaces any
  `new` already there. So it is H1 again, with a fixed name, but only where `mv` has no `-T`. It stays low.
- G4: I accept the reason. The room is `.<name>.nibbles-<random hex>.tmp.d`, new each save. The name shows in `ps` only
  once the command runs, a moment before `mkdir`. Winning that race only makes the save fail with nothing written. A room
  left behind is clutter beside the file and blocks nothing.
- G5: closed for words and step: `SudoStep.Hold` (82) and its words. Not run on such a file system. See H4.
- F5: still holds. `through` is true for a link and for a Restore, and `leads` is root's resolve. A link to a sudoers file
  is sent as `inplace` with `expect`, so a re-point stops at Resolve. The script's `case "$real"` then takes the checked
  swap at the resolved folder (`inPlace` is false, so no backup is named).
- `ServerFilesWords.cs:240-243`: the Resolve and Hold words read right and promise only what is true ("nothing was written"
  holds, since every Resolve exit comes before any write). `FakeServer.cs:780-785` models the new check: `follow: false`
  and a refusal of a link for swap, `Path == expect` for in place.

**New findings**, most serious first:
- **H1 (high, open since the first script).** The swap trusts the file's folder as it resolves when the script runs.
  - Where: `SudoCommand.cs:139`, `up=${target%/*}; folder=$(where "${up:-/}")`. `[ -h "$target" ]` tests only the last
    name. `enter` then checks `pwd -P` against that same fresh `folder`, so it checks nothing about what the program saw.
  - The attack: a plain file at depth two or more in a tree someone else owns (`/home/bob/site/app.conf`). The program
    stats it over SFTP (`SudoSave.cs:88`). The first sudo save of a plain file asks the password inside the Put, so the
    window is human-length. Meanwhile bob renames `site` and puts a link `site -> /etc/apt/apt.conf.d` in its place. Root
    then makes `/etc/apt/apt.conf.d/app.conf`, owned by bob (the `$owner` the program saw), with the person's text. Bob
    rewrites it, and his `APT::Update::Pre-Invoke` runs as root. Any directory that reads any file name will do
    (`/etc/apt/apt.conf.d`, `/etc/modprobe.d` and `/etc/ld.so.conf.d` for `*.conf`), and so does an existing file of that
    name (it is replaced). A sudoers folder still gets the checked swap.
  - Reproduced in WSL as an ordinary user, with the extracted Script: `home/bob/sub/f` was looked at, then
    `sub -> etc`. Exit 0, and `etc/f` (0600, "SECRET") became the person's text, mode 644.
  - Fix: pass the folder the program saw and have `enter` compare `pwd -P` with *it*. The cleanest source is SFTP
    `realpath` of the parent, taken with the stat, as the user, so no password prompt lies between them. In place, `enter`
    already compares with the folder of `expect`. Test: a `SudoScriptTests` case that turns a folder above the target into a
    link after the look, for swap and for a sudoers name.
- **H2 (high, G1's in-place half not closed).** The destination of a link is taken after the person types the password,
  and nothing compares it with the file the tab opened.
  - Where: `ServerFilesController.cs:551-552` compares mtime and size (through the link) *before* the password is asked.
    On a tab's first sudo save of a link, `ServerFilesController.Sudo.cs:57-60` asks the password inside
    `SudoSave.ResolveAsync`. Only then does `SudoSave.SaveAsync` stat (`SudoSave.cs:88-89`, giving `$owner` and `$mode`) and
    resolve again (`:111`, giving `expect`). So `expect` and `$owner` both describe the link as it is *after* the prompt.
    The script's `real = expect` and `uid:gid` checks then pass for whatever the link was turned to during the prompt.
  - The attack: `/srv/shared/app.conf -> /etc/app/app.conf` (root:root), with the link's folder writable by others. While
    the person types the password, it is re-pointed to `/etc/passwd`. Root writes the person's text into `/etc/passwd`, and
    the read-back through the link then says it worked.
    - Where the password the session held is refused and asked again inside `SudoSave`'s own Resolve
      (`Runner.RunAsync`), the stat comes *before* the prompt. Then the backup of the new destination is also published in
      the link's folder with the old file's mode: a 0600 root:root key copied out as 0644.
  - Reproduced, script half: a link re-pointed from `data/conf` to `data/key` (0600), with `expect = data/key` and the same
    owner. Exit 0: `key` was overwritten, and `shared/.l.nibbles-cd.bak` held "SECRET2".
  - Fix: what the save is checked against must be what the tab opened, not what is there after the prompt. For example,
    pass the tab's `Modified` and `Size` into `SudoSave` and refuse if `target` (`:89`) differs, after `leads` is resolved.
    Or ask the password (probe and `ResolveAsync`) before the controller's changed-check. Also have the controller's own
    resolve passed as the `leads` that `SaveAsync` must find again.
  - Test: a `SudoSaveTests` case whose password prompt re-points the link to another root file. Nothing is written, and the
    step is Resolve.
- **H3 (low).** The backup's folder is resolved when the script runs and checked against nothing.
  - Where: `SudoCommand.cs:165`, `spot=$(where "${beside%/*}")`.
  - Whoever can write the folder above the link's folder can turn it into a link elsewhere, with a link of the same name
    there leading to `expect`. The backup then lands in that folder as `.<name>.nibbles-<hex>.bak`, with the old bytes and
    the destination's owner and mode. Reproduced (`other/.l.nibbles-ef.bak`).
  - It reveals nothing (the mode is the file's own) and replaces nothing (a fresh random name). Fixed with H1, if the
    link's folder is passed and compared in the same way.
- **H4 (low, words).** Every failure of `ln … held` is reported as Hold: "its file system does not allow the hard link"
  (`SudoCommand.cs:167`, `ServerFilesWords.cs:242-243`). That includes the name being removed between `where` and `ln`
  (that is Resolve) and a file at its link limit. The person is told the wrong cause. Nothing is written in any of those
  cases.

**Not checked:**
- H2 end to end through the App, or with real sudo. It is reasoned from the order of calls in the code I named. Only the
  script half was run.
- csh/tcsh and fish for real. FreeBSD and BusyBox `ln`/`mv`.
- The Hold step on vfat, FUSE or a bind mount.
- `SudoServerTests` (real sudo): the main session reports 10 of 11.
- The pictures: no UI changed in this range.

**Fixes after the second re-review** (main session, 2026-12-22, `17571be`).
- H1, H3: before anything else, `SudoSave` asks SFTP for the real path of the folder the name is in (`CanonicalFolderAsync`)
  and passes it to the script as a ninth argument, `place`. The script writes nothing unless that folder is still where it
  was: the folder a plain file is renamed in, and the folder a link's backup is made in. A mismatch exits at Resolve.
  Tests: `SudoScriptTests.A_folder_turned_into_a_link_after_it_was_looked_at_is_never_written_in` (the reviewer's case, for
  both kinds) and `SudoSaveTests.A_folder_turned_into_a_link_while_the_password_is_typed_writes_nothing`.
- H2: `SudoSave.SaveAsync` takes the time and length of the file as the person last saw it: what the tab opened, or what
  they chose to write over. Once the password is given and where the name leads is known, the file is looked at again over
  SFTP, and nothing is written unless it matches. The script then still checks `real = expect`. The controller passes the
  stat it has just compared (or the one the person chose to write over). Test:
  `SudoSaveTests.A_link_turned_elsewhere_while_the_password_is_typed_writes_nothing` (the prompt re-points the link to
  another root file, which keeps its text). A Restore has no tab to compare with, so it keeps only the script's checks.
- H4: the Hold step's words now name every cause: the file was moved or removed, or its file system does not allow the
  hard link. They also say that nothing was written.
- G3's note was wrong. A folder link planted where `mv` has no `-T` does take root's file as `new`, and replaces a `new`
  already there. That is still only where `mv` lacks `-T`; it stays the owner's call.
- Runs: Windows `Nibbles.UnitTests` 750 passed, 12 skipped. WSL, real `sh`: the 90 `Sudo*` and `PosixShell` unit tests
  passed. WSL, real sudo: 10 of 11 (R8 waits for the setup).

**Third re-review** (reviewer, 2026-12-22, range `6412398..558afa5`).

**Verdict: fail.** H1, H3 and H4 are closed as written. H2 is closed only for the case in its test: a link re-pointed while
the password is typed, to a root file whose time or length differs. The check it adds ties the save to the tab by time and
length, nothing else. Two ways still let someone who can write the name's folder pick the file root writes. One is behind a
routine Overwrite click (J1). The other is Restore, which is tied to nothing (J2).

**Gates** (`-c Release`): build 0 errors. `Nibbles.UnitTests` 750 passed, 12 skipped; `Nibbles.Tests` 841 passed, 50 skipped; 0 failed. The main session reports WSL real `sh` `Sudo*|PosixShell`
90 passed, and WSL real sudo `SudoServerTests` 11 of 11. I did not run those again.

**The second re-review's findings:**
- H1: closed. `place` is SFTP `realpath` of the name's folder, taken as the user at the start of `PutAsync`
  (`SudoSave.cs:91`). For a plain file that is before `ProbeAsync`, so before any password prompt. The swap compares root's
  `readlink -f` of the folder with it (`SudoCommand.cs:142`), and `enter` then pins that folder by `pwd -P`. A swap's
  prompt inside the Put (after the re-stat) leaves nothing open:
  - the name made a link is refused by `-h`;
  - a folder above it made a link fails `place`;
  - another plain file or a hard link put at the name is replaced by `rename(2)`, and nothing is written through it.
  - Root's folder `/`: `${folder:-/}` against `/`, fine.
  - But `place` is taken when the save starts, not when the tab opened. Between the two it is tied to the tab only by J1's
    time and length.
- H3: closed. The backup's folder `spot` must equal `place` (`SudoCommand.cs:169`).
- H2: the case reported is closed. The re-stat follows the link after `leads` is resolved (`SudoSave.cs:117`) and must match
  `seen`. A link turned to a root file with another time or length stops at Resolve.
  - The window from the re-stat to the script is covered. A re-point after it fails `real = expect`. A file swapped in at
    the destination's name fails `held`'s `uid:gid` (or the `protected_hardlinks` note).
  - A re-point to F2 and back between `leads` and the re-stat would give F2's mode. It needs F2 to match `seen`, so I leave
    it.
  - J1 is what is left open.
- H4: closed. The words name every cause and say that nothing was written (`ServerFilesWords.cs:243`). A Hold exit also
  comes from `enter` failing to make the room (a read-only file system). The new words still fit that.
- `FakeServer.RootScript` (`FakeServer.cs:794-797`): its `place` matches the script, the backup's folder for a link and the
  target's folder for a swap. `TurnIntoLink` removes the subtree and links the name: what a folder's writer can do. See J4.
- `SudoServerTests` login count (`SudoServerTests.cs:343-351`): sound. xUnit runs a class's tests one at a time, so `before`
  is this test's own baseline. `before + 1` after both saves shows the command login was made once and reused.
- Restore has no `seen`: I do not accept that. See J2.

**New findings**, most serious first:
- **J1 (high). The "changed since opened, Overwrite?" path, and a file whose owner forges its time, still give H2's root
  write.**
  - Where: `ServerFilesController.cs:551-567`. `now` is stat'd through the link. Where it differs from the tab's
    stamp, `Changed` asks "Overwrite it with your version, or load the server's?" (`ServerFilesWords.cs:173`). Overwrite
    passes `now` as `seen`, so `SudoSave.cs:118` compares the destination with itself.
  - The attack: the person opens `/srv/shared/app.conf`, a plain file or a link, in a folder others can write. Before the
    save, someone turns the name into a link to `/etc/shadow` (or any root file). The save finds a change and asks. On
    Overwrite, `named` is a link, so `through` is set. `leads` is `/etc/shadow`, the re-stat matches `now`, and `$owner` is
    `root:shadow`. The script writes the tab's text into `/etc/shadow` as root. The words never say where the name now leads.
  - With no click: SFTP v3 times are whole seconds. If the opened file is the attacker's own (an admin sudo-saving a user's
    file), he sets its length and time to those of the file he aims at beforehand (`touch -r`). He then swaps in the link,
    or turns the folder into a link where the names match. `seen` matches, and root writes the attacker's own text (plus
    the edit) there. A sudoers file passes visudo if the text is valid sudoers.
  - The fix I gave in H2 (time and length) was not enough. That is my error.
  - Fix: keep from the open what identifies the file, and refuse a sudo save when any of it changed, after Overwrite too:
    - the kind of name (plain or link);
    - where it led (SFTP `realpath`, as the user);
    - the owner `uid:gid`;
    - `place`.
    Or say plainly where the name now leads before writing. The owner alone stops the forged-time case: the attacker cannot
    make a root-owned file.
  - Test: a `SudoSaveTests` case with `seen` taken from a link to another root file of the same length and time, and an
    App case where the name becomes a link and Overwrite is chosen. Nothing is written in either.
- **J2 (high). Restore writes whatever the backup's name holds to wherever the link leads at Restore time, as root.**
  - Where: `SudoSave.cs:51-57`. `run.CatAsync(backup)` is `sudo cat -- <backup>` (`SudoCommand.Cat`), which follows a link
    and reads any file. `PutAsync(..., forceInPlace: true, seen: null)` then resolves the link again (`leads`) and
    writes there.
  - The backup sits in the link's folder (`spot = place`). That is the folder the attacker can write in H2's setting.
    Without a sticky bit he can rename root's backup away and put his own file, or a link, at its name. He can re-point the
    link at any time before the click.
  - He can also cause the offer. Re-point the link just after the script ends. `ReadBackAsync` reads through the link over
    SFTP (`SudoSave.cs:157`), finds his file, and throws `Mismatch` with the backup. `ServerFilesController.cs:589` records
    it, and the banner offers Restore.
  - Result: one Restore click writes the attacker's bytes into a root file he picks (a sudoers name gets the visudo-checked
    swap, which valid sudoers text passes). Or it copies a root-only file (the backup's name a link to `/etc/shadow`) into a
    world-readable one.
  - Fix: tie Restore to the failed save. Have the `Leftover` carry the `expect`, `place` and `uid:gid` of that save, and
    refuse when they differ. Read the backup only as a regular file, not a link, owned by root, held and checked as `held`
    is (in the script, not by `cat` through the name).
  - Test: a `SudoSaveTests` Restore where the backup's name is replaced by another file and the link re-pointed. Nothing
    is written.
- **J3 (low, test).** `SudoSaveTests.A_folder_turned_into_a_link_while_the_password_is_typed_writes_nothing` stops on the
  `seen` length check, not on `place`. `OldText` is 33 bytes and `"root's\n"` is 7, so the Resolve comes from
  `SudoSave.cs:118` and the script's `place` check is never reached. The script test does cover `place` on real `sh`. To
  show what its name says, pass `seen: null` or give the two files the same length and time.
- **J4 (low, docs).** `FakeServer.cs:249-262`. `TurnIntoLink` was put between `AddLink`'s summary and `AddLink`. It now has
  two `<summary>` tags (the first, "A link to the path…", belongs to `AddLink`), and `AddLink` has none.

**Not checked:**
- J1 and J2 end to end, in the App or with real sudo. Both are reasoned from the order of calls at the lines named. No demo
  was run this time.
- Whether `SshNetLink.CanonicalFolderAsync` (`SshNetLink.cs:105`) returns the same canonical string as root's `readlink -f`
  on every server. On OpenSSH both are `realpath(3)`. Elsewhere a mismatch would only refuse the save.
- csh/tcsh and fish, FreeBSD and BusyBox `ln`/`mv`, and vfat/FUSE for Hold: as before.
- The pictures: no UI changed in this range.

**Fixes after the third re-review: the narrowing** (main session, 2026-12-22, `04ca805`, the owner's A7).
- J1, J2: gone with what they were in. `SudoSave.SaveAsync` refuses a link with `SudoAnswer.IsLink` before it makes a copy,
  asks a password or runs a line. Its words: "is a link, which Nibbles does not save with sudo: open the file it leads to
  and save that". The root script keeps only the swap at the file's own name: a link at the name is refused (`-h`), and the
  folder must be the one the program found (`place`). It also keeps the checked swap of a sudoers file. The in-place write,
  its held file and backup, `expect`, the `seen` check, `SudoCommand.Remove` and `Resolve`, `SudoSave.RestoreAsync`,
  `RemoveAsync` and `ResolveAsync`, `SaveFailure.Sudo` and the App's Restore and Delete with sudo are removed.
  `SudoStep.Backup`, `Write`, `Length` and `Hold` went with them. The sudoers notice still rides on the password's
  question where one is asked, else it is its own question first (`SudoSave.ProbeAsync` tells which).
- Tests: `SudoSaveTests.A_link_is_refused_before_anything_is_made_or_asked` (a link, and a link to a sudoers file: nothing
  asked, no line run, nothing left), `SudoScriptTests.A_link_at_the_name_is_refused_and_never_followed`,
  `A_link_to_a_sudoers_file_is_refused_like_any_link`,
  `Only_a_plain_file_is_put_and_only_the_new_file_is_given_an_owner_and_a_mode`,
  `ServerSudoTests.A_link_is_not_saved_with_sudo_and_says_to_open_the_file_it_leads_to`, and
  `SudoServerTests.A_link_is_refused_and_what_it_leads_to_is_untouched` (real sudo). The tests of what was removed are
  removed. `A_sudoers_file_says_first_that_visudo_checks_it` now asks its own question for a sudoers file by name with
  NOPASSWD.
- J3: with the `seen` check gone, only the folder check can stop
  `SudoSaveTests.A_folder_turned_into_a_link_while_the_password_is_typed_writes_nothing`. J4: `TurnIntoLink` has its own
  summary, and `AddLink` has its own back.
- G3 is unchanged, and still the owner's call: where `mv` has no `-T`, a folder link planted between `put`'s check and the
  rename takes the new file as `new`.
- Runs at `04ca805`: WSL, real `sh`: the 80 `Sudo*` and `PosixShell` unit tests passed. WSL, real sudo: `SudoServerTests`
  10 of 10 (two link tests became one refusal test).

**Fourth review** (reviewer, 2026-12-22, range `dfe3d3c..9952bd9`, the narrowing; the whole sudo save read as it now stands).

**Verdict: fail.** The narrowing closes J2 and the link-at-the-name half of J1. Nothing of the in-place write, the backup or
Restore with sudo is left in the code. But J1's other half is still open: a folder above the name turned into a link
*before* the save starts (K1). `place` is taken when the save starts, so it agrees with the folder the attacker made, and
nothing ties it to the file the tab opened.

**Gates** (`-c Release`): build 0 warnings, 0 errors. `Nibbles.UnitTests` 744 passed, 8 skipped; `Nibbles.Tests` 841
passed, 49 skipped; 0 failed. The main session reports WSL real `sh` (`Sudo*|PosixShell`, 80) and WSL real sudo
(`SudoServerTests` 10 of 10) at `04ca805`. HEAD changes only the ledger, so I did not run them again.

**What holds** (read in `SudoCommand.Script`, `SudoSave`, the controller and the fake):
- `SaveAsync` refuses a link (`lstat`) before it makes the copy, asks for a password or runs a line (`SudoSave.cs:50-54`).
- The script refuses a link at the name (`-h`) and checks that root's `readlink -f` of the folder equals `place`. It makes
  the room under a new name with `mkdir -m 0700`, then checks it by `pwd -P`, `-O` and mode, and leaves it only by
  `rename(2)`. A link planted at the name after `-h` is replaced, never followed. A plain file or hard link put at the
  name is replaced; the file it shared an inode with is not touched. A room renamed inside a folder others can write
  keeps `..` as the folder's inode.
- The sudoers `case` runs on `$folder/$base` before the plain swap. visudo checks the file alone, then the whole
  configuration, and the old file is put back when the whole check fails.
- `FakeServer.RootScript` matches the script: `-h`, `place`, the swap at `folder/name`, and the checked swap.
- Restore and Delete are plain SFTP only; `Leftover` has no `Sudo` flag.
- The rule tests hold what they should: (a)-(e) as before; (f) now finds `*) enter` as the plain branch; (g) unchanged.
  `SudoScriptTests.Only_a_plain_file_is_put_...` holds that `-h` and `place` come before anything is made, and that
  `$target` is not named after the check.
- Nothing dead remains in Core: `SudoStep` and `SudoAnswer` have no unused value, and the fake has no unused member.
  `docs/architecture.md` and `docs/STATUS.md` do not describe the removed parts.

**Findings**, most serious first:
- **K1 (high). A folder above the name, turned into a link between the open and the save, still lets root write any root
  file of the same name. This is J1's folder case, which the narrowing did not close.**
  - Where: `SudoSave.cs:49` takes `place` with `CanonicalFolderAsync` when the save starts. `SudoSave.cs:50` stats the
    name through the folders as they are then. The only tie to what the tab opened is the controller's time-and-length
    check, which follows the folders too (`ServerFilesController.cs:551`). A difference only asks "Overwrite?" (`:552-564`).
  - The attack: Eve owns `/home/eve`. She makes `/home/eve/x/README` with valid sudoers text, its length and time set to
    those of `/etc/sudoers.d/README` (`stat` needs no read; padding and `touch -r` are hers to do). An admin opens
    `/home/eve/x/README` and edits it. The save is refused, and he chooses Save with sudo. Before the save, Eve moves
    `x` away and puts a link `x -> /etc/sudoers.d`. The controller's stat matches, so nothing is asked.
    `IsSudoersName("/home/eve/x/README")` is false, so no notice either. `place` is `/etc/sudoers.d`, the name is not a
    link, the script's `folder` equals `place`, and `real` is `/etc/sudoers.d/README`. visudo passes valid text, and
    root puts Eve's line in sudoers. With any other root file of a known name (`/etc/crontab`, a unit file), the same
    steps put her text there with that file's owner and mode. If she does not forge the time, the admin's Overwrite
    click does the same.
  - `A_folder_turned_into_a_link_while_the_password_is_typed_writes_nothing` covers only a turn *after* `place` is taken.
  - Fix: keep the canonical folder from the open (and after each save's stamp) in `FileState`, and pass it to
    `SudoSave` as `place`. Refuse when `CanonicalFolderAsync` now differs, whatever Overwrite says. Keeping the `uid:gid`
    from the open as well would also stop a root-owned file being put in the place of one the user owned.
  - Tests: a `SudoSaveTests` case with `TurnIntoLink` *before* `SaveAsync` and the same text in both files: nothing is
    written. An App case where the folder becomes a link and Overwrite is chosen: nothing is written.
- **K2 (medium, ledger). A7 has no R item.** No R item names A7, which asks that a link is refused with words that say to
  open the file it leads to, and that there is no backup or Restore with sudo. A7 also changes R5 and R9, whose words
  still say otherwise (below). It needs an R item of its own, or R5 and R9 amended and tagged A7. Its evidence is
  already there: `SudoSaveTests.A_link_is_refused_before_anything_is_made_or_asked`, `SudoScriptTests.A_link_at_the_name_is_refused_and_never_followed`,
  `A_link_to_a_sudoers_file_is_refused_like_any_link`, `ServerSudoTests.A_link_is_not_saved_with_sudo_and_says_to_open_the_file_it_leads_to`,
  `SudoServerTests.A_link_is_refused_and_what_it_leads_to_is_untouched`.
- **K3 (low). The read-back through sudo follows a link planted after the swap.** Where: `SudoSave.cs:106-115`,
  `SudoCommand.Cat` (`SudoCommand.cs:163`). Someone who can write the folder can put a link at the name to a root-only
  path just after the rename. The SFTP read follows it and is denied, and `sudo cat` then opens that path as root.
  Nothing is written, and only "differs from byte N" reaches a person who has sudo already. That much does not matter.
  But root opens a path the folder's writer picks: a FIFO (or a link to one) leaves the save hanging with no timeout
  (`cancel` is the default), and opening some devices does things. Fix: read back only a plain file that is not a link
  (`[ -f "$1" ] && [ ! -h "$1" ] && exec cat -- "$1"`, built in `SudoCommand`). Otherwise say the file could not be read
  back, which keeps the edits.
- **K4 (low). A sudoers file is told of by its name alone.** Where: `ServerFilesController.Sudo.cs:44`. A file in
  `/etc/sudoers.d` opened through a linked folder gets the checked swap, but not R9's "told first". K1 relies on the same
  gap. Fix: decide from the canonical folder (`IsSudoersName(place + name)`), which K1's fix keeps anyway.
- **K5 (low). A sudoers-named link is asked about, and a line run, before it is refused.** Where:
  `ServerFilesController.Sudo.cs:49-56` runs `SudoSave.ProbeAsync` (`sudo -n true`). With NOPASSWD or a held password,
  it asks "Check and Save" before `SaveAsync` refuses the link. The ledger's "before it ... asks a password or runs a
  line" holds for `SudoSave`, not for the App. No window test opens a link by a sudoers name. Fix: check the link (or
  `place`) before the notice, or do the notice after `SaveAsync`'s link check.
- **K6 (low, words).** "No" to the sudoers question, where no password is asked, says "was not saved: no sudo password
  was given" (`ServerFilesController.Sudo.cs:55` gives `Cancelled`, and `ServerFilesWords.cs:227` gives those words).
  No password was asked. `ServerSudoTests.cs:603` pins the wrong words.
- **K7 (low, dead).**
  - `ServerFilesWords.SavedWithSudo`'s `left` (`:224-225`) is always null now: `SudoSave` returns no `Left`.
  - `SudoRefused`'s `failed.Backup` (`:244`) is always null.
  - `Runner.CatAsync`'s default `most` (`SudoSave.cs:189`) is never used.
  - The sample `SudoRulesTests.cs:64` names the removed `SudoSave.RemoveAsync`. It passes, but it names a call that no
    longer exists.
  - Q3's answer still says "A link is written through in place, as now" with no note that A7 amends it.

**R1-R9 after A7** (not edited, as asked):
- R1-R4, R7: still match.
- R5: the words should say that only a plain file is saved, that a link is refused (A7), and that the file is replaced
  at its own name with a new inode, so a hard link to it is no longer the same file.
  - Evidence names removed tests: `A_read_back_that_differs_keeps_the_edits_and_an_in_place_backup` (now
    `..._leaves_no_backup`) and `A_link_is_written_in_place_never_emptied_with_a_backup_removed_after_the_match`.
  - Evidence also cites "`SudoScriptTests` (swap, in place, steps)"; the script has no in-place write now.
- R6: the words hold. Evidence names removed tests: `SudoSaveTests.A_drop_in_place_names_the_backup_as_root_owned` and
  `ServerSudoTests.A_left_root_backup_offers_Restore_through_sudo`.
- R8: the WSL count "11 of 11" is now 10 of 10, at `04ca805`.
- R9: "and a link that leads to one, found as root" should become "a link, to one or to any file, is refused (A7)".
  - Evidence names removed tests: `SudoServerTests.A_link_to_the_sudoers_fragment_is_checked`,
    `SudoSaveTests.A_link_to_sudoers_is_resolved_and_swapped_at_its_target_after_the_check` and
    `SudoScriptTests.A_link_to_a_sudoers_file_takes_the_checked_branch_whatever_kind_is_asked`.
  - Evidence names a renamed test: `The_sudoers_case_comes_before_the_choice_...` is now `..._before_the_plain_swap_...`.
  - Evidence cites the "Check and Save for a link with NOPASSWD" case, which is now a sudoers file by its name.
  - The whole-configuration check and put-back (F6) is built but not in R9's words.

**Not checked:**
- K1, K3 and K5 end to end, in the App or with real sudo. Each is reasoned from the order of calls at the lines named.
- G3 (no `mv -T`), as before, is the owner's call.
- The private copy in a home folder that others can write: root's `cat` and `cmp` of `$copy` follow a link there. That
  is the user's own folder; I did not weigh it further.
- csh/tcsh and fish, FreeBSD and BusyBox, and vfat/FUSE, as before.
- Pictures: the only UI change is the link-refusal words in the banner, and no new picture was taken. I looked at none.

**Fixes after the fourth review** (main session, 2026-12-22, uncommitted while the git guard reads the main folder's branch).
- K1: the tab keeps the real path of the folder its file was opened in (`FileState.Place`, from `CanonicalFolderAsync` at
  open). `SudoSave.SaveAsync` takes it as `place`, refuses before anything else where the folder is elsewhere now, and the
  script checks it again when it runs. An Overwrite after a change does not get past it. Tests:
  `SudoSaveTests.A_folder_turned_into_a_link_after_the_file_was_opened_writes_nothing` (the reviewer's case, valid sudoers
  text) and `ServerSudoTests.A_folder_turned_into_a_link_after_the_tab_opened_is_not_written_even_on_Overwrite`. The fake
  server now follows a link to a folder in the middle of a path, as a server does, which this window test needed.
- K2: R10 added for A7; R5, R6, R8 and R9 carry an A7 note naming what changed and their evidence now; Q3 is marked.
- K3: the read-back as root is `SudoCommand.ReadScript`: a plain file that is not a link, else exit 79, which the save
  reports as "could not be read back: it is no longer a plain file". Test: `SudoSaveTests.A_read_back_as_root_opens_only_a_plain_file`.
- K4: the sudoers notice is decided by the name or by the real folder path the tab keeps.
- K5: the App refuses a link before the probe or any question.
- K6: No to the sudoers question is `SudoAnswer.Declined`, worded "you chose not to have visudo check it".
- K7: `SavedWithSudo` lost its unused parameter, `SudoRefused` no longer reads `Backup`, `CatAsync` has no default, and
  the rule test's sample names `SudoSave.ProbeAsync`.
- Runs: Windows `Nibbles.UnitTests` 746 passed, 8 skipped. Server window and rule tests 97 passed. WSL (the uncommitted
  worktree copied in): the 82 `Sudo*` and `PosixShell` unit tests passed under real `sh`; `SudoServerTests` 10 of 10.

**Fifth review** (reviewer, 2026-12-22, range `9952bd9..3e8e928`, the K fixes).

**Verdict: fail.** K2 to K7 are closed. K1's case as written (the folder turned into a link *after* the open) is closed,
and no path into a sudo save gets past the check. But `Place` is taken in its own call after the read, so nothing ties it
to the text the tab shows. A folder that flips during the open still puts Eve's text in the tab with `Place` pointing at
the root folder (L1). K1 is narrowed to a race at the open, not closed.

**Gates** (`-c Release`): build 0 errors (warnings are errors). `Nibbles.UnitTests` 746 passed, 8 skipped;
`Nibbles.Tests` 842 passed, 49 skipped; 0 failed. WSL: I did not run the suites again (the main session reports real `sh`
82 and real sudo 10 of 10 at this content). By hand under real `sh` in WSL, `SudoCommand.ReadScript` gives 0 for a plain
file and 79 for a link, a FIFO, a folder and a missing name, with no hang.

**What holds:**
- K1: `SudoSave.SaveAsync` compares the current canonical folder with `place` before it stats, makes or asks anything
  (`SudoSave.cs:50-53`). The script checks `place` again (`SudoCommand.cs:127`), and the value passed to `Put` is the
  parameter, not a fresh one.
  - Every way into a sudo save goes through `PutWithSudoAsync` → `SaveAsync` with `file.Place`: the offer, the palette
    entry, Save Again, and the later Ctrl+S of a tab that saved with sudo.
  - `FileState` is built in one place only (`ServerFilesController.cs:470`).
  - Reload re-reads and re-stamps but keeps `Place`, so a Reload after the folder moved still fails closed.
  - Overwrite does not get past it; the window test proves that.
- K3: the read-back as root is `sh -c ReadScript nibbles-sudo <path>`, with no single quote, `!`, backslash or line
  break (rule test). Exit 79 maps to `StepFailed`/`Resolve` and becomes the "no longer a plain file" `SaveFailure`. The
  edits are kept and the tab stays dirty. The real-sudo `Secret` test runs its plain-file branch.
- K4: the notice is taken from the name or from `Place` + name.
- K5: the `lstat` of the name comes before the probe and the question.
- K6: `Declined` has its own words, and the test pins them.
- K7: done, and Q3 is marked.
- The fake's `Walk`: a link to a folder in mid-path is now followed for stat, read, canonical, list, write and the root
  script, as a server does. Before, a path through a linked folder was simply not found. The only tests that use folder
  links (`TurnIntoLink`, and `AddLink` to a folder in the `Server*` window, `RemoteTree`, `SafeSave` and `Transfer`
  tests) still pass with the meaning they had: nothing read through a linked folder used to be expected to fail.

**Findings**, most serious first:
- **L1 (high: same outcome as K1, now behind a race the attacker can run in a loop). `Place` is not tied to what the tab
  read.**
  - Where: `ServerFilesController.cs:459-467`. It stats and reads `entry.FullPath` (following the folders as they are
    then), and only then makes a separate `CanonicalFolderAsync` call.
  - The attack, as in K1: Eve flips `/home/eve/x` between her folder and a link to `/etc` (rename in a loop) while the
    admin opens `/home/eve/x/crontab`. If the read sees her folder and the canonical call sees the link, the tab holds
    her text and `Place` is `/etc`. She leaves the link in place.
  - At the save, the canonical folder is `/etc`, which equals `Place`. The name is a plain file, the script's folder
    equals `place`, and root swaps her text over `/etc/crontab` with its owner and mode. With a forged time and length,
    nothing is asked; without them, Overwrite is.
  - For `/etc/sudoers.d` the K4 notice would show, but for any other root folder nothing warns.
  - Taking the canonical folder first does not close it either: link, then her folder for the read, then link again
    gives the same result.
  - Fix: take `Place` first, then stat and read the file at `RemotePath.Combine(Place, name)`, so the text shown is the
    file at the place the sudo save will write to. A later flip then fails closed: the save sees a folder that is not
    `Place`, or writes into Eve's own folder.
  - Test: a `SudoSaveTests` or window case where the fake turns the folder into a link between the open's read and its
    canonical call (a hook on `canonical`). After the save, nothing is written to the root file.
- **L2 (low). A rename or move made by Nibbles leaves `Place` stale.** `Follow` (`ServerFilesController.Changes.cs:171-186`)
  updates `file.Path` and the tab, not `Place`.
  - After the file or a folder above it is renamed or moved in the Server Explorer, every sudo save of that tab is
    refused. It fails closed, so it is not a hole. But the tab cannot be reopened to get a fresh `Place` (the same key
    shows the open tab), so the only way out is to close it.
  - Fix: take `Place` again after Nibbles' own rename or move (as L1's fix takes it), or say plainly that the file
    moved and must be reopened.
  - No test covers it.
- **L3 (low, words).** The K1 refusal uses the `Resolve` words "changed on … while it was being saved (it became a link, or
  its folder moved)" (`ServerFilesWords.cs:243-244`). Here the folder changed since the file was opened, not during the
  save. `ServerSudoTests.A_folder_turned_into_a_link_after_the_tab_opened_…` pins "while it was being saved".
- **L4 (low, tests).**
  - (a) `SudoSaveTests.A_read_back_as_root_opens_only_a_plain_file`'s last assert,
    `DoesNotContain(line.Contains("cat -- '/etc"))`, cannot fail now: the path comes after `nibbles-sudo`, not after
    `cat --`. The test still holds through the "no longer a plain file" message.
  - (b) `ReadScript`'s refusals (a link, a FIFO) are tested only on the fake. No `SudoScriptTests` case runs it under
    `sh`, as the save script has; I checked it by hand (above).
  - (c) The fake now follows folder links on its read side only. Create, rename, delete, mkdir and the
    unwritable/denied sets still use the raw path (`FakeServer.cs:1202-1206, 1271-1359`). A node made through a linked
    folder is stored under the link's path, and `Walk` can no longer find it. No test does this today; the first save
    through a linked folder on the fake would see "not found" where a server succeeds.
- **L5 (low, ledger).**
  - R9's first evidence line still names the removed `SudoServerTests.A_link_to_the_sudoers_fragment_is_checked`, and
    R6's group A line names `A_drop_in_place_names_the_backup_as_root_owned`. Their A7 notes say both were removed, so
    nothing is claimed falsely, but the evidence line should drop them.
  - What K1 now promises (a sudo save writes only into the folder the file was opened in) is in no R item's words:
    R5 or R10 should say it.

**R1-R10 against what is built:**
- R1-R4, R7, R8 and R10 match.
- R5 and R9 match through their A7 notes (L5).
- R6's words hold.
- I untick none: L1 is a gap in K1's fix, not in any item's evidence as written.

**Not checked:**
- L1 end to end (in the App, or with real sudo and a real flip loop). It is reasoned from the order of calls at the lines
  named.
- `SshNetLink.CanonicalFolderAsync` is `ChangeDirectoryAsync`, which may open the folder as a directory. Every open now
  makes that call, so a file in a folder this login can search but not list might no longer open. Opens come only from a
  listed folder, so I did not test it.
- `ReadScript`'s own check-then-`cat` window (a link put between `[ -f ]` and `cat`) is left as a residual: it is far
  narrower than K3 was, and its only effect is on what is compared.
- G3 (no `mv -T`) is still the owner's call. csh/fish, BusyBox/FreeBSD and vfat/FUSE are as before.
- No pictures: nothing visible changed except words.

**Fixes after the fifth review** (main session, 2026-12-22).
- L1: the open finds the file's real folder first and stats and reads the file there (`RemotePath.Combine(place, name)`),
  so the text in the tab is that folder's, whatever is swapped meanwhile. Test:
  `ServerSudoTests.A_file_is_read_in_the_folder_its_tab_will_write_to` (the folder is asked before the file is read, and
  the file is read at its real path).
- L2: `Follow` moves `Place` with a file whose folder Nibbles renamed or moved: rebased where the real folder is under what
  moved, else the folder as written, which a sudo save refuses where it is not the real one. Test:
  `ServerSudoTests.A_moved_open_file_still_saves_with_sudo_in_its_new_folder` (the folder renamed in the window, then a sudo save).
- L3: the refusal says the file "is not where it was opened".
- L4: the dead assertion now checks that the read-back line was sent. `SudoScriptTests.The_read_back_reads_a_plain_file_and_stops_at_a_link_a_fifo_a_folder_or_nothing`
  runs `ReadScript` under real `sh`. The fake's create, rename, delete and mkdir still take the path as written; no test
  makes a file through a linked folder. Recorded, not changed.
- L5: R9's first line no longer names the removed link test, and says a link is refused. R11 says what K1 and L1 promise.
  R6's first line named only tests that still exist.

**Sixth review** (reviewer, 2026-12-22, range `3e8e928..92e1019`, the L fixes; `250d485` checked only for the sudo files).

**Verdict: pass with findings.** L1 is closed: the tab's text is now bound to `Place`, and no path I could find gets a
sudo save to write somewhere other than where the file's path really leads at the save. L2 is safe, but it is narrower
than R11's last sentence says (M2). The merge touched no sudo file, but it brings a ledger that fails a rule test, so the
whole suite is not green at `92e1019` (M1).

**Gates** (`-c Release`):
- Build: 0 errors (warnings are errors).
- `Nibbles.UnitTests`: 746 passed, 9 skipped, 0 failed.
- `Nibbles.Tests`: 847 passed, 49 skipped, **1 failed**:
  `ProcessRulesTests.Every_ledger_has_a_status_asks_and_items_that_name_their_ask_and_their_evidence`. It failed again on
  a second run.
- WSL: not run again. The main session reports real `sh` 83 and real sudo 10 of 10 at this content.

**What holds:**
- L1 (`ServerFilesController.cs:458-472`): the open now takes `place` first, then stats and reads `Combine(place, name)`.
  - `place` is canonical when it is taken, so the stat and the read no longer go through the path as written. A flip of
    a folder in `entry.FullPath` after that point cannot change which file is read.
  - The attack in the fifth review (link → her folder → link) now reads the root file. The tab holds root's text, so
    the save writes back what the admin saw and edited.
  - What is left needs Eve to own a part of the canonical `place` (her own `/home/eve/x`) and to flip it between the
    canonical call and the read. Then the tab can hold another file's text, read *by the login*, so nothing only root
    can read gets in. A sudo save goes ahead only where `CanonicalFolderAsync(Parent(path)) == place`
    (`SudoSave.cs:50`) and where the script's `pwd -P` equals `place` (`SudoCommand.cs:118,127`). So it writes into her
    own folder, over her plain file, with her file's owner and mode. A plain save writes there too. This is not a way
    up.
  - The name itself a link at the open: the stat (`follow: true`) and the read follow it, so the tab shows the target's
    text. A sudo save is then refused by the `lstat` (`IsLink`, R10, with words that say to open the target). Plain
    saves write through it over SFTP, as before. That is right.
  - `FileState.Path` is still `entry.FullPath`. So the tab key, Reload, the plain save and change detection use the path
    as written, as before. Only the first stamp (time, length) comes from `real`, which is the same file unless a race
    is running. In a race the next look sees a change and asks, which fails safe.
  - `CanonicalFolderAsync` ran on every open before this change too, so no open that worked before fails now.
- L2 (`ServerFilesController.Changes.cs:176-181`): every sudo save still checks that `Place` equals the canonical parent
  of `file.Path` *at the save*, and the script checks it again. So a `Place` that is wrong can only make the save refuse.
  It can never send the write anywhere other than the folder `file.Path` leads to.
  - The rebase branch runs only for a rename (see M2). `from` is then a prefix of the canonical `Place`, so it is a real
    folder above it, and rebasing is exact.
  - The other branch writes the folder as written. The save can then pass only where that path has no link on it at all
    at the save, which pins it as hard as a canonical value would.
  - A rename of the file alone keeps its parent, so `Place` is kept: correct.
  - Taking `Place` again after the move, as the fifth review offered, would have been wrong. The text in the tab is from
    the old place, and a fresh canonical call can be raced to `/etc` (L1 again). The choice made is the safe one.
- L3: the words and the pinned test match.
- L4: the `SudoSaveTests` assertion now checks that the `Cat` line was sent, and it can fail.
  `SudoScriptTests.The_read_back_reads_a_plain_file_and_stops_at_a_link_a_fifo_a_folder_or_nothing` runs the real
  `ReadScript` under `sh` (a `RootScriptFact`, skipped on Windows). Leaving (c) recorded and not fixed is fine: no test
  makes a file through a linked folder.
- The merge `250d485`: `git diff 3e8e928 250d485` touches no file in Core, `ServerFiles`, the unit tests,
  `ServerSudoTests` or the rule tests.
- R1-R11 match what is built. R11's evidence tests all exist. I untick none.

**Findings**, most serious first:
- **M1 (medium, gate).** The whole suite fails one rule test at `92e1019`:
  `docs/features/2026-12-22-source-control-tabs.md:18`. That ledger's R2 wraps `— evidence:` onto line 19, and
  `ProcessRulesTests` (`tests/Nibbles.Tests/ProcessRulesTests.cs:77`) wants it on the item's line.
  - It came in with the merge of `fix/source-control-tabs` (`22e1933`, which is also on `main`), not with the sudo work.
  - The branch still cannot be merged or released on a red suite.
  - The main session's count (844 passed, 0 failed) does not match this run (847 passed, 1 failed). The suite was likely
    run before the merge.
  - Fix: put `— evidence:` on R2's first line, on the fix branch or on `main`.
- **M2 (low, fails closed).** "A file Nibbles itself moved takes its folder with it" (R11) holds only for a rename of a
  real folder above the file. There are two other cases:
  - A move: `FollowMovedAsync` (`ServerFilesController.Changes.cs:430`) calls `Follow` with `from` set to the file's own
    path, so the rebase branch never runs for a move. `Place` becomes the destination as written, and a destination
    reached through a folder link is then refused.
  - A rename of a folder *link* above the file (the file opened as `/var/www/site/f`, `/var/www` → `/srv/www`, and
    `/var/www` renamed): the real folder did not move. Before `92e1019`, `Place` stayed `/srv/www/site` and the sudo save
    worked. Now `Place` is `/var/www2/site`, the save is refused with "is not where it was opened", and the only way out
    is to close the tab.
  - Neither case is a hole.
  - Fix: in the as-written branch, keep the old `Place` where the canonical folder of the new parent equals it. Keeping
    the folder the text came from is always safe.
  - Or narrow R11's words to a rename.
- **M3 (low, tests).**
  - `ServerSudoTests.A_file_is_read_in_the_folder_its_tab_will_write_to` opens a file in a real folder, so `real` equals
    `entry.FullPath`. It holds the order (canonical before read; it fails at `3e8e928`), not that the read goes to
    `Combine(place, name)`. A case that opens through a folder link and expects `read /srv/...` would hold that.
  - `A_moved_open_file_still_saves_with_sudo_in_its_new_folder` covers the rebase branch only. Nothing covers the other
    branch (a move, a renamed link).
- **M4 (low, ledger).** L5's "R6's first line named only tests that still exist" is true. But R6's and R9's group A lines
  (`:68`, and R9's) still name removed tests. Their A7 notes cover this, so nothing is claimed falsely.

**Not checked:**
- A real flip loop against the open (in the App or with real sudo). L1 and L2 are reasoned from the order of the calls
  and the save's two checks, named above.
- WSL suites, not run again.
- The hard-link case (Eve hard-links a root-owned file into her folder where `protected_hardlinks` is 0). It is as the
  earlier reviews left it.
- No pictures: nothing drawn changed.

**Fixes after the sixth review** (main session, 2026-12-22).
- M1: the failing ledger rule is `docs/features/2026-12-22-source-control-tabs.md` (R2's evidence on its second line),
  which came with the merge of `fix/source-control-tabs` and is on `main` too. The owner has edits to that ledger in the
  main folder, so it is not changed here; it is fixed where that ledger's own work is.
- M2: `Follow` sets the folder as written only when the file itself moved; a real folder above it renamed rebases the
  real folder; anything else renamed, such as a link to its folder, leaves the real folder where it was, and the save
  checks that it still is. Test: `ServerSudoTests.A_file_opened_through_a_linked_folder_is_read_there_and_saves_after_the_link_is_renamed`.
- M3: the same test opens a file through a folder that is a link and finds it read at the real path, never at the link.
- M4: R6's and R9's group A lines say they are as built before A7 and that the tests they name for in-place, backup and
  links were removed.

**G3 decided** (the owner, A8, 2026-12-22): refused. The script no longer falls back to a plain `mv` where `-T` is
missing; `put` always moves with `mv -fT`. A sudoers file on such a server is refused the same way, after the visudo
check for whether visudo is there at all. Runs: Windows `Nibbles.UnitTests` 747 passed, 10 skipped (the two sh-only
tests); `ServerSudoTests` and `SudoRulesTests` 47 passed; WSL real `sh` 85 passed, real sudo `SudoServerTests` 10 of 10.

**Seventh review** (reviewer, 2026-12-22, range `92e1019..621aa97`: `2a4aadb` M2-M4, `621aa97` A8).

**Verdict: pass with findings.** A8 is built as asked. No path in the script moves without `-T` any more. A refusal at
the probe removes `new`, `old` and the room, and never touches the target. No branch of the new `Follow` can send a sudo
save anywhere other than the real folder that `file.Path` leads to at the save, because the save's two checks are
unchanged. But the new first branch now refuses a case that worked before (N1). Nothing found is a hole.

**Gates** (`-c Release`, in the worktree):
- Build: 0 warnings, 0 errors.
- `Nibbles.UnitTests`: 747 passed, 10 skipped, 0 failed.
- `Nibbles.Tests`: 849 passed, 49 skipped, **1 failed**:
  `ProcessRulesTests.Every_ledger_has_a_status_asks_and_items_that_name_their_ask_and_their_evidence`, which names
  `2026-12-22-source-control-tabs.md: R2`. This is M1, from the merged branch, not sudo work. The suite stays red on this
  branch until that ledger is fixed.
- WSL: not run again by me. The main session reports real `sh` 85 passed and real sudo 10 of 10 at this content.

**What holds:**
- `621aa97`, the script (`SudoCommand.cs:131-132`):
  - `put` is the only move, and it is always `mv -fT`. `put old` (the sudoers put-back) goes through it too. No `$over`
    is left.
  - The probe runs inside `enter`, so it runs after the room is made, entered and checked, and before `cat` writes the
    copy. `die 83` removes `new` and `old`, then `cd ..` (to `$folder`, since `PWD` is the physical room) and
    `rmdir` the empty room. The target is never named before that point.
  - For a sudoers file, `command -v visudo || exit 81` comes before `enter`. So with neither tool, the answer is 81. The
    fake mirrors that order (`FakeServer.cs:837-845`).
  - The probe means what it says. `old` was just removed, so `mv -fT -- new old` is a plain rename in the room. GNU and
    BusyBox 1.36 or later take it. Older BusyBox and the BSDs reject the option, so it fails.
  - `SudoCommandTests.The_script_is_one_line_with_nothing_a_login_shell_would_read` passes (no line break, `'`, `\`, `!`
    or backtick). `The_exit_codes_of_the_script_are_the_steps` finds `die 83`.
  - `SudoScriptTests.An_mv_without_T_is_refused_before_anything_is_made` puts an `mv` that rejects any `-...T...` option
    first on `PATH`. It asserts exit 83, the target's old text, and no leftovers.
  - `SudoSaveTests.A_server_whose_mv_has_no_T_is_refused_and_nothing_changes` asserts the answer, the step, the file not
    written, and the home copy removed.
  - `ServerSudoTests.A_server_whose_mv_has_no_T_is_named_and_nothing_is_written` asserts the exact words, a dirty tab,
    and the old text on the server.
- `2a4aadb`, `Follow` (`ServerFilesController.Changes.cs:176-186`). Every sudo save still checks
  `CanonicalFolderAsync(Parent(Path)) == Place` (`SudoSave.cs`), and the script checks `pwd -P` against `place` again.
  So a stale `Place` can only refuse.
  - The rebase branch: a prefix of the canonical `Place` is itself a real folder, so rebasing is exact.
  - The keep branch (a link to the folder renamed): the real folder did not move. The save passes only while the link
    still leads there.
  - The as-written branch: the save passes only where that path has no link on it at the save.
  - `A_file_opened_through_a_linked_folder_is_read_there_and_saves_after_the_link_is_renamed` holds M3: it reads
    `/srv/real/nginx.conf` and never `/etc/nginx/nginx.conf`. It also holds the keep branch: before `2a4aadb`, `Place`
    would have become `/etc/nginx-link`, and the save would have been refused (reasoned, not run at `92e1019`).
- R1-R12 have their evidence. Every test R11 and R12 name exists and asserts what the item says. R12's "removes what it
  made and stops before the copy is touched" matches the script. I untick none.

**Findings**, most serious first:
- **N1 (low, fails closed, a regression).** A file renamed inside a folder reached through a link can no longer be saved
  with sudo. `ServerFilesController.Changes.cs:179-182`: `file.Path == from` is true for a rename of the file itself
  (`Follow` at `:152`), not only for a move.
  - Example: `/etc/nginx` → `/srv/real`, the tab opened as `/etc/nginx/nginx.conf` with `Place = /srv/real`, then
    `nginx.conf` renamed in the explorer. `Place` becomes `/etc/nginx`, and the next sudo save says "is not where it was
    opened". The only way out is to close the tab.
  - Before `2a4aadb`, the parents were equal, so `Place` was kept and the save worked. The sixth review called that
    "correct".
  - A move into a folder reached through a link is still refused, as M2 said. M2's suggested fix was not taken.
  - R11's "A file Nibbles itself moved takes its folder with it" is only true where the new folder is reached with no
    link.
  - Fix: set the as-written parent only when it differs from the old as-written parent (a real move), and keep `Place`
    for a rename in the same folder. Add a window test that renames a file opened through a linked folder, then saves
    with sudo.
- **N2 (low, words).** The refusal blames `mv` for any failure of the room's probe.
  - `: > new` and `ln` come before it, all silenced, with no `|| die` of their own. Where the server cannot make a file
    in the room (inodes used up, the disk full for an inode, a security module denying a create or rename), `mv` has
    nothing to move. The save then says "its mv has no -T", where before it would have stopped at step 71 with `cat`'s
    own words.
  - The words "cannot replace a file in one step" are also not what is missing. A plain `mv` replaces a file in one
    step. What it cannot do is refuse to move *into* a folder found at the name.
  - Nothing unsafe comes of either: the save writes nothing. Suggest `: > new || die 71` before the probe, and words
    such as "its mv has no -T, which Nibbles needs to replace a file safely".
  - Renaming a file over another file is not what the probe does (`old` is gone first), so a filesystem where that
    fails is not mislabelled. It fails later, at `put` (75).
- **N3 (low, tests).** No test covers a sudoers file on a server with no `-T`.
  - The order (81 before 83 where `visudo` is also missing, else 83 before the check) is in the script and the fake, but
    nothing asserts it.
  - `SudoCommandTests` has no `Read(83)` case. `SudoSaveTests` reaches it through the fake.
  - A unit case with `NoMoveOver` on `/etc/sudoers.d/x` (with and without `NoVisudo`) and a `Read` assert would hold it.
- **M1 still open (gate).** The whole suite is red here on `2026-12-22-source-control-tabs.md` R2, as in the sixth
  review. It is not sudo work. It is fixed on `main` in the owner's uncommitted edit. The branch cannot be merged red.

**Not checked:**
- WSL suites, not run again (the main session reports 85 and 10 of 10).
- A real BusyBox or BSD `mv` (only the `PATH` wrapper).
- A real inode-exhausted filesystem, for N2: reasoned from the script.
- N1, not run: reasoned from the code before and after `2a4aadb`.
- No pictures: nothing drawn changed.

**Fixes after the seventh review** (main session, 2026-12-23).
- N1: `Follow` takes the folder as written only when the file moved to another folder; a file renamed in its folder keeps
  its real folder. Test: `ServerSudoTests.A_file_opened_through_a_linked_folder_saves_with_sudo_after_it_is_renamed`. The
  fake's rename now follows a link to a folder on the way to either name, as a server does (the last name is not).
- N2: the probe's first file in the room stops with the step it was given (`: > new || die "$2"`, 71), so a room where
  nothing can be made is not taken for an `mv` without `-T`. The words now say "mv on {address} has no -T, which Nibbles
  needs to put a file in place with sudo safely, so nothing was written."
- N3: `SudoSaveTests.A_sudoers_file_on_a_server_with_neither_visudo_nor_mv_T_names_visudo`, and `SudoCommandTests` reads 83.
- M1 is still the source-control-tabs ledger, not this work.

## Audit

Main session, 2026-12-23, at 593fd66 (`main` merged in as cecb19d).

**Commits.** From 9848f86 (the ledgers) to d993fd2: the build in groups A to C (11b1806 to c1721c7), the seven reviews
and their fixes (F, G, H, J, K, L, M, N), the owner's narrowing A7 (04ca805) and A8 (621aa97). 593fd66 commits the owner's
own edits to two other ledgers, at their ask.

**What was checked.**
- Windows, `dotnet test Nibbles.slnx -c Release` at 593fd66: `Nibbles.UnitTests` 749 passed, 10 skipped (the sh-only
  script tests); `Nibbles.Tests` 880 passed, 49 skipped; none failed.
- WSL Ubuntu 24.04, the committed branch checked out whole: the `Sudo*` and `PosixShell` unit tests under real `sh`, 86
  passed; `SudoServerTests` against a real sshd and real sudo (the owner's one-time setup), 10 of 10: a NOPASSWD login, a
  password login, a wrong password, a login with no sudo, owner, group and mode kept, a good sudoers fragment saved root
  0440 after visudo and a bad one refused with sudo still working, a link refused.
- R1 to R12 ticked, each with its evidence on its first line; the seventh review found R1 to R12 match what is built.
- Pictures `server-sudo-offer`, `-password`, `-saved`, `-sudoers`, `-sudoers-refused`, light and Passenger dark, looked
  at beside the reference (group C); nothing drawn changed since but words.

**What was not checked.**
- The owner's own server, by hand: Save with sudo on a real `/etc` file, a sudoers file through visudo, the password
  asked once. This is what is left before `done`.
- A real BusyBox or BSD `mv` (A8 is tested with an `mv` that rejects `-T`, under real `sh`); csh and fish as login shells
  (the script's one-word rule is held by a test, fish is not installed); a filesystem with no inodes left (N2); vfat or
  FUSE folders.
- A real race loop against the open (L1) and the save (K1); both are held by the order of calls and by tests that turn a
  folder into a link at the moment between.

**The owner's check by hand** (2026-12-23): passed, on the owner's own server. The owner noted (A9) that a sudoers file
cannot be opened by a normal login, so its sudo save is not reached on a real server; opening a file only root can read
is left out of this ledger.
