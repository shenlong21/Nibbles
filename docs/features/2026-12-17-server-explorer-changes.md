# Server Explorer: changing files on the server

status: done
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
- A3 (2026-12-17) On the Design's O1 to O5, each as recommended: O1 "The Explorer's dialog", O2 "Fail and say why", O3
  "Up to 10 MB", O4 and O5 both chosen ("Upload Folder… menu item", "Links: follow files, skip folders"). R1's words
  amended to match O1.
- A4 (2026-12-18) On the review's F6 (where Paste puts files on the server page): "Like the Explorer": into the chosen folder row when one is chosen, else the folder shown.
- A5 (2026-12-18) Checking by hand, of A4: "pasting on a page when a folder is selected moves the file into the folder, this
  is not intuitive, change that to pasting in the open folder even if any folder is selected." A4 is set aside: Paste goes
  into the folder shown, whatever row is chosen; moving into a subfolder is by dragging onto its row.

## Requirement

Approved by the owner: 2026-12-17 ("Approve")

How others do it: Passenger has no remote files (its ledger, `2026-12-16-server-explorer.md`). VS Code's Remote - SSH
Explorer has New File, New Folder, Rename (F2), Delete (asked, "permanently" where there is no bin), Download…, and
upload by dropping files from the system onto a folder; a clash asks Replace or Skip. WinSCP and FileZilla ask on a clash
with Overwrite, Skip, Rename and "for all". Nibbles' own Explorer has New File…, New Folder…, Cut, Copy, Paste, Copy
Path, Rename… (F2) and Delete, asked first (`ExplorerController`); it has no drag and drop yet. Copy Path is already on
the page (R2 of the Server Explorer).

- [x] R1 (A1) — evidence: ServerChangesTests.New_file_and_folder_from_the_menu_and_the_bar_are_made_in_the_folder_shown_and_the_file_opens_remote, A_taken_or_invalid_name_is_refused_and_nothing_is_overwritten. New File… and New Folder… in the page's right-click menu and header make one in the folder shown, named
  through the same dialog the Explorer asks with (`Dialogs.AskAsync`; amended by A3, O1). A name that is there already is refused and says so; nothing
  is overwritten. A new file opens in the editor as a remote file.
- [x] R2 (A1) — evidence: ServerChangesTests.F2_renames_on_the_server_and_a_taken_name_is_refused, A_renamed_open_file_keeps_its_tab_and_edits_and_saves_to_the_new_name, A_renamed_folder_takes_its_open_files_with_it, A_file_being_saved_refuses_a_rename; RemoteTabTests.Renaming_a_remote_tab_changes_title_tip_and_colours; RealServerTests.Rename_refuses_a_taken_name. Rename… (F2) renames a row on the server. A name taken is refused, never written over (SFTP's rename does
  not replace). An open remote file renamed keeps its tab, which follows the new name.
- [x] R3 (A1) — evidence: ServerChangesTests.Delete_asks_naming_what_goes_and_that_it_cannot_be_undone, A_folder_is_counted_first_and_nothing_is_deleted_before_the_answer, A_link_to_a_folder_is_deleted_as_a_link_and_its_target_stays, A_deleted_open_file_keeps_its_tab_and_text_marked_gone, Backspace_still_goes_up_and_Delete_deletes; RemoteTreeTests; RealServerTests.A_folder_and_what_it_holds_is_deleted_and_a_links_target_is_kept. Delete (the Delete key, and the menu) asks first, naming what goes and saying it cannot be undone (a server
  has no Recycle Bin); a folder is deleted with what it holds as Q1 settles. An open remote file deleted keeps its tab and
  its text, marked as gone, as a local file deleted elsewhere is.
- [x] R4 (A1) — evidence: ServerTransferTests.Explorer_rows_dropped_on_the_page_upload_into_the_folder_shown, Files_dropped_on_a_folder_row_go_into_it, System_files_dropped_on_the_page_upload, Upload_Files_and_Upload_Folder_use_the_picker_from_the_menu_and_the_bar, A_stopped_upload_leaves_no_half_file; TransferTests; DragAndDropTests. Upload: files and folders dragged from Nibbles' Explorer, or from the system's file manager, onto the page
  (or onto a folder row in it) are copied to that folder; Upload Files… in the menu does the same through the system's
  file picker. Each file is written beside its place and swapped in when whole (as a save is), so a transfer stopped
  half-way leaves nothing half-written.
- [x] R5 (A1) — evidence: ServerTransferTests.Page_rows_dropped_on_the_Explorer_download_there, Download_asks_a_folder, A_stopped_download_leaves_no_half_file; AtomicFileTests.WriteAsync_cancelled_leaves_the_target_and_no_file_beside_it; ExplorerMenuTests.Cut_and_Copy_are_the_lists_keys_and_the_menu_offers_Paste_once_a_file_is_held. Download: rows dragged from the page onto Nibbles' Explorer (or a folder in it) are copied there; Download…
  in the menu asks a folder through the system's picker. A local file is written through `AtomicFile`, so a stopped
  download leaves nothing half-written.
- [x] R6 (A1) — evidence: ServerTransferTests.A_clash_asks_Replace_Skip_Cancel_and_for_the_rest_both_ways, A_folder_there_already_is_merged_and_each_file_asked, Replace_on_upload_keeps_the_files_mode_by_the_swap, A_replace_that_cannot_swap_fails_saying_why_and_leaves_the_file, The_clash_dialog_asks_Replace_Skip_Cancel_with_the_rest_box_unticked (pictures server-clash-light, server-clash-dark); TransferTests. Nothing is overwritten without asking. A clash, on upload or download, asks as Q2 settles; a folder that is
  there already is merged into, each file in it asked about as any.
- [x] R7 (A1) — evidence: ServerTransferTests.A_transfer_shows_files_and_bytes_in_the_status_bar_and_a_click_stops_it (picture server-transfer-status), The_page_lists_and_a_file_saves_while_a_transfer_runs, A_transfer_makes_no_new_login, The_end_says_copied_skipped_failed_and_the_banner_names_the_failure; MenuRulesTests.Stop_Server_Transfer_is_palette_only_and_offered_only_while_a_transfer_runs. A transfer shows its progress (files and bytes) in the status bar while it runs, with a way to stop it,
  and says at the end what was copied, skipped and failed. The window is never held while it runs, and it runs on the
  page's one session (no second login, A4 of the Server Explorer).
- [x] R8 (A1) — evidence: ServerChangesTests.Copy_Path_takes_every_chosen_row_one_a_line, Copy_as_user_at_host_path, ClipboardRulesTests.The_server_pages_Copy_Path_and_Copy_as_scp_go_through_the_hosts_CopyText. Copy Path takes every chosen row (one path a line), and Copy as `user@host:/path` is offered beside it, for
  `scp` and `rsync`. (Q4)
- [x] R9 (A1) — evidence: ServerChangesTests.After_each_change_the_page_lists_again_keeping_the_chosen_rows, A_refused_change_says_the_servers_words_and_leaves_the_page. The page lists again after each change, keeping the chosen row where it still is. A failure says the
  server's words, as a denied folder does, and leaves the rest of the page as it was.
- [x] R10 (A1, A2) — evidence: ServerChangesTests.Cut_and_Paste_moves_by_rename_on_one_server, A_row_dragged_onto_a_folder_row_moves_there, A_move_clash_asks, Do_this_for_the_rest_holds_for_the_rows_after_it, Copy_within_the_server_and_another_servers_paste_are_not_offered, A_folder_cannot_go_into_itself; RemoteTreeTests.Move_*. Move on one server: Cut and Paste within the page, and a row dragged onto a folder row, move it there
  by SFTP's rename (never replacing; a clash asks as R6). Copy and Paste within the server is not offered. (Q3)
- [x] R11 (A1) — evidence: ServerChangesTests (22), ServerTransferTests (17), RemoteTabTests, DragAndDropTests; RealServerTests in WSL Ubuntu-24.04 against OpenSSH's sshd (Rename_refuses_a_taken_name, A_folder_and_what_it_holds_is_deleted_and_a_links_target_is_kept, An_upload_is_swapped_in_whole_and_a_stopped_one_leaves_nothing, A_replaced_upload_keeps_the_mode, A_download_is_written_whole: 21 of 21, twice, group A); rules RemotePathRulesTests, TransferRulesTests, ClipboardRulesTests, MenuRulesTests, PopupKeysTests.Backspace_goes_up_before_it_removes; shots server-page-menu light and dark, server-clash light and dark, server-transfer-status dark, looked at by the main session (2026-12-18). Window tests for each change against the fake server, real-server tests in WSL for the writes (rename,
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

**Read this first: what is taken another way, or found missing**
- R1 names `AskPopup` as "the same popup the Explorer asks with". The Explorer does not use `AskPopup`: it asks a name with
  `Dialogs.AskAsync`, a dialog (`MainWindow.Explorer.cs`, `IExplorerHost.AskNameAsync`). This design keeps the owner's
  words, "the same ... the Explorer asks with", so it uses the Explorer's dialog through the same test hook (`NameAsker`).
  For the owner, O1.
- R3 and R4 of the first ledger made Backspace go up a folder on the page. `ListKeys` gives Backspace to `Remove` before
  `Up` (`Key.Back => acts.Remove ?? acts.Up`). So adding Delete to the page as `ListActs.Remove` would make Backspace delete.
  The design turns that order round in the shared part (B): Backspace goes `Up` where a list has it, otherwise `Remove`.
  Only the page has `Up` today, so no other list changes. A rule test holds it.
- R2 "SFTP's rename does not replace". That holds by the SFTP v3 draft ("an error if there already exists a file with the
  name specified by newpath"), and OpenSSH keeps to it. But the server answers a taken name with a bare `SSH_FX_FAILURE`,
  which says nothing. So `RenameAsync` looks at the new name first (lstat) and gives `Exists` there. If a race gets past
  that check, the server's refusal still stands.
- R4 and R5 need drag and drop, which Nibbles does not have yet. Avalonia 12's API is `DragDrop.DoDragDropAsync(PointerPressedEventArgs,
  IDataTransfer, DragDropEffects)`, `DataTransferItem.Create`/`CreateFile`, `DataFormat.File` (`IStorageItem`, read back
  with `TryGetLocalPath()`), `DataFormat.CreateInProcessFormat<T>(id)` (never handed to the system), and the
  `DragOver`/`DragLeave`/`Drop` events under `DragDrop.AllowDrop`. Headless has no system drag, so the window tests raise
  the drop events on the target, with the shared part's payload or `DataFormat.File` items. A drag started by hand is
  checked only by the owner (Risks).
- The local writer `AtomicFile.Write` takes the whole file as a span, and a download can be gigabytes. `AtomicFile` gains a
  streaming `WriteAsync` with the same steps: beside the file, then swapped in. There is still one whole-file writer.
- Passenger has no remote files, and its Explorer has no file drag and drop (its README and features list none). There is
  nothing to follow, so nothing goes in `passenger-decisions.md`.
- No ask is missing from the Requirement.

**How it works, as seen**
- The page's bar gains three icon buttons before Refresh: New File, New Folder and Upload Files.
- The list now takes several rows (Ctrl and Shift click, as the Explorer's tree does).
- The right-click menu, in the Explorer's order:
  - Open
  - New File…, New Folder…, Upload Files…, Download…
  - Cut, Paste
  - Copy Path, Copy as `user@host:/path`
  - Rename… (F2), Delete (Delete)

  A greyed item says why in its tip.
- New File and New Folder ask a name in the Explorer's dialog. A taken or invalid name is refused in the status bar, and
  nothing is made. A new file opens as a remote tab.
- F2 renames. An open file's tab follows its new name, keeping its edits, and so does each tab under a renamed folder.
- Delete asks first, naming what goes: "Delete nginx.conf? A server has no Recycle Bin: this cannot be undone."
  - For a folder, the count comes first, shown in the status bar with the ring and a Stop: "Delete logs and the 214
    files and 12 folders in it? This cannot be undone."
  - With several rows chosen, they are listed under the question (`ConfirmAsync`'s `affected`).
  - An open file that is deleted keeps its tab and its text, with "nginx.conf was deleted from the server." over it and
    ⚠ in its title, as a local file deleted elsewhere shows.
- **Upload.** Rows of the Explorer, or files from the system's file manager, dragged onto the page go to the folder shown.
  Dropped on a folder row, they go into that folder. The row under the pointer shows the drop mark. Upload Files… opens the
  system's file picker.
- **Download.** Rows dragged from the page onto the Explorer go to the folder under the pointer: a file's row means its
  folder, and empty room means the open folder. Download… asks a folder through the system's folder picker.
- While a transfer runs, the status bar says "Uploading 3 of 12 files · 4.2 of 18.0 MB — user@host" with the ring. A
  click on it, or the palette's Stop Server Transfer, stops it.
- Nothing waits on the transfer: the page lists, files open and save, and the transfer goes on between its pieces.
- A clash asks "nginx.conf is in /etc already (2.1 KB, Dec 16 10:20). Replace it with the one from this computer (3.4 KB,
  Dec 17 09:12)?". The answers are **Replace**, **Skip** and **Cancel**, with "Do this for the rest" unticked. A folder that
  is there already is merged into.
- At the end the status bar says "Uploaded 11 files to /var/www on user@host: 1 skipped, 1 failed." Where any failed, the
  page's banner names the first with the server's words, and offers Show All (a `Dialogs.TellAsync` list) and Dismiss.
- **Move.** Cut and Paste within the page, or a row dragged onto a folder row of the same page, moves by rename. Copy
  within the server is not offered. Paste and a drop on another server's page are greyed, saying why.
- After every change the page lists again and keeps the chosen rows (by name) where they still are. A failure says the
  server's words in the status bar and changes nothing on the page.

**Shared parts, made or extended first**
- Ui `Controls/DragAndDrop.cs` (new; general, for any list or tree):
  - `DragAndDrop.Source(Control list, Func<PointerPressedEventArgs, DragItems?> take)`:
    - It keeps the press and, once the pointer has moved past the threshold, calls `DoDragDropAsync`, so a click is still
      a click (`OpensOnOneClick` in the Explorer).
    - `DragItems` (Ui) carries `LocalPaths` (sent as `DataFormat.File` items too, so other programs can take them later)
      and an in-process `Own` object of the feature's, under one `DataFormat.CreateInProcessFormat<DragItems>` that Ui
      owns.
  - `DragAndDrop.Target(Control list, Func<DropPlace, DragItems, DragDropEffects> over, Action<DropPlace, DragItems>
    dropped)`:
    - It sets `AllowDrop` and reads the in-process format, or `TryGetFiles()` → `TryGetLocalPath()` for a system drop.
    - It finds the row under the pointer (`DropPlace`: the row's item or null), puts the class `StyleClasses.DropTarget` on
      that row while it is over it, and clears it on leave or drop.
  - The threshold now in `Draggable` (`const 6`) becomes the token `Sizes.DragStart` (and `Size.DragStart` in
    `Tokens.axaml`), which both parts read.
  - The style for `dropTarget` goes in `Styles.axaml`, made from the rows' own hover wash and the `ChosenMark` line, with
    no new brush. If one is needed it is made in `ThemeBuilder`.
- Ui `ListKeys`:
  - Backspace goes `Up` before `Remove` (above).
  - New `ListActs.Cut`, `Copy` and `Paste` (Ctrl, or Cmd on macOS, with X, C and V), so the Explorer's own `Clipboard`
    method moves into the shared part and the page uses the same. `ListKeys` names their keys as it names `EditKeys`.
- Ui `Dialogs.ForTheRest()`: a tick box, "Do this for the rest", unticked, beside `NeverAgain()`. The clash question is the
  existing `Dialogs.ChooseAsync(owner, title, message, [Replace, Skip], never: ForTheRest())`, Cancel being its own. Any
  later clash (the Explorer's Paste) can ask the same.
- Ui `IconKeys` and `Icons.axaml`: `NewFile`, `NewFolder` and `Upload` (codicon shapes, as the other icons are).
- Core `Files/AtomicFile.WriteAsync(string path, Func<Stream, CancellationToken, Task> fill, bool replace, CancellationToken
  cancel)`: the same steps as `Write`, streamed into the file beside the target.
  - With `replace` false it never takes the place of a file that is there. The move (`File.Move` without overwrite) refuses,
    which comes back as `IOException`, and the caller reads that as a clash.
  - A cancel or failure deletes the file beside the target, and the target is untouched.
- Core `Remote/RemotePath` gains:
  - `CheckName(name)`: null, or why a name is refused: empty, `.`, `..`, a `/`, a NUL.
  - `Within(path, folder)` and `Rebase(path, from, to)`.
  - `ScpForm(address, path)`, which gives `user@host:/path`.
- Core `Remote/RemoteTree.cs` (new; works on a `RemoteSession`, each step one `RunAsync`):
  - `CountAsync(folder, cancel)` counts files and folders. A link is one entry and is never followed.
  - `DeleteAsync(paths, IProgress, cancel)` works from the deepest entry up. A file or a link is removed with `DeleteAsync`
    (unlink, so what a link points to is never touched, as Q1 says). A folder is removed with `DeleteFolderAsync` once
    it is empty.
  - `MoveAsync(from, toFolder, ask, cancel)`:
    - Where the name is free, it is one `RenameAsync`.
    - Where a folder of that name is there, it is merged into: each child moved, a clash asked, and the emptied source
      folder removed.
    - A file answered Replace goes by `SwapAsync` (posix-rename, one step).
    - A folder cannot go into itself.
- Core `Remote/SafeSave` is split, with its steps and tests unchanged:
  - `PrepareSwapAsync(link, path, names)` makes the temporary file beside the target, then matches its owner, group and
    mode (steps 1–5). It gives the temporary path or the in-place reason.
  - `FinishSwapAsync(link, temp, path, length, readBack)` checks the size, reads back where asked, swaps, and cleans up.
  - `SaveAsync` calls the two. An upload that replaces a file calls them with its pieces written in between.
  - The temporary file's name (`.name.nibbles-<12 hex>.tmp`) is made in one place for both.
- Core `Transfers/` (new folder and namespace; not a type's name):
  - `ITransferSide`: `ListAsync`, `LookAsync` (missing, file or folder, with size and time), `MakeFolderAsync`,
    `OpenReadAsync`, `WriteAsync(path, source, replace, progress, cancel)`.
  - `LocalSide`: File and Directory through `Paths`, writes through `AtomicFile.WriteAsync`. A name this computer cannot
    hold (Windows' `<>:"|?*`, a trailing dot or space, `CON`) fails that file, saying so.
  - `RemoteSide`: over a `RemoteSession`. It is written only with `RemotePath`, so `RemotePathRulesTests` covers it.
  - `Transfer.RunAsync(from, to, sources, targetFolder, ask, IProgress<TransferProgress>, cancel)` → `TransferReport`
    (copied, skipped, failed with words, stopped). It plans first: it walks the sources (links to folders are not
    followed and count as skipped, said; a link to a file copies what it points to) and totals the files and bytes. Then
    it copies.
  - `Clash` (what is there and what comes, each with size and time) and `ClashAnswer` (Replace, Skip, Cancel; ForRest).
  - A file meeting a folder of its name, or a folder meeting a file, is never replaced: it fails with words.
  - The upload of one file:
    - With no clash: `CreateNewAsync` of the temporary file beside the target, the pieces written, the size checked, then
      `RenameAsync(temp, path)`. That rename never replaces, so a file that appeared meanwhile becomes a clash, and is
      asked about.
    - With Replace: `SafeSave.PrepareSwapAsync`, the pieces written, then `FinishSwapAsync`. A file whose swap cannot keep
      it as it was (O2) fails, saying why. It is never written in place.
    - A read-back as O3 settles.
- Core `Remote/RemoteLimits.TransferPiece` (256 KiB), the size of one piece of a transfer.

**The seam (`IRemoteLink`) additions, and SSH.NET under them**
- `RenameAsync(from, to)`: never replaces. SSH.NET's `RenameFileAsync` (SSH_FXP_RENAME, not posix), after an lstat of
  `to`. It fails with `Exists` (the name is taken), `NotFound` (the source is gone), `Denied` or `Failed` (the server's
  words).
- `CreateFolderAsync(path)`: `CreateDirectoryAsync`. It fails with `Exists`, `Denied` or `NotFound` (no parent).
- `DeleteFolderAsync(path)`, for an empty folder: `DeleteDirectoryAsync`. It fails with `Denied`, `NotFound` or `Failed`
  (not empty: something appeared).
- `OpenAsync(path, RemoteOpen.Read | RemoteOpen.WriteMade)` → `IRemoteFile : IAsyncDisposable` with `ReadAsync(Memory)`,
  `WriteAsync(ReadOnlyMemory)` and `Length`.
  - `WriteMade` opens a file just made by `CreateNewAsync`, with `FileMode.Open, FileAccess.Write`, never truncating
    (`RemotePathRulesTests` already fails `Create`, `Truncate` and `UploadFile`).
  - A handle used after its link dropped fails with `Dropped`.
- `RemoteFailureKind` gains nothing. Cancelling is `OperationCanceledException`, never a failure.

**Threading and cancellation**
- The controller runs on the UI thread. Each transfer, count or delete is a **job** running on the thread pool
  (`Task.Run`), observed through `UnawaitedWork`.
- Every server step is one `RemoteSession.RunAsync`. A transfer opens a handle and writes or reads **one piece per
  `RunAsync`**, so a listing, an open or a save waits at most one piece. That keeps R7's "never held" while keeping the
  session's one-at-a-time rule, and it is one session, so no new login.
- A job takes a hold of its own on the session (`Acquire`/`Release`), so closing the page does not cut it. Closing the
  window with a job running asks: Stop and Close, or Cancel.
- Jobs on one session queue in order. The status item counts the queued ones too ("+1 waiting").
- Progress comes through an `IProgress<TransferProgress>` made on the UI thread. The status item is redrawn at most every
  `Timing.ProgressShown` (a new Ui timing step), timed with `Stopwatch`.
- The clash question is asked on the UI thread (`Dispatcher.UIThread.InvokeAsync`), and the job waits for it. The question
  is a modal dialog, the person's own pause.
- Stop cancels the job's one `CancellationTokenSource`, checked between pieces and passed into each `RunAsync` and each
  local read.
  - Upload: the temporary file on the server is deleted (a last `RunAsync` with no token).
  - Download: `AtomicFile.WriteAsync` deletes its own file beside the target.
  - The target is never touched.
  - What was copied stays, and the report says "Stopped after 4 of 12 files."
- A drop ends the job with "Disconnected". A temporary file left on the server becomes a `Leftover`, the existing kind, and
  is removed after the next Reconnect.
- A delete stopped half-way leaves what was not reached, and says how many were deleted.

**How an open tab follows a change**
- **Rename or move.** Each remote file whose path is the moved one or `Within` it:
  - its `FileState.Path` (made settable) is rebased;
  - `EditorTab.RenameRemote(name, key, title)` changes the name, the `sftp://` key and the title, raises `Path`, `Title`,
    `Glyph` and `Tint`, and colours it again by the new name;
  - its text, its edits and the change check stay;
  - a `Leftover` of that file is rebased too.

  A file that is saving refuses the rename or move, saying "nginx.conf is being saved", so a save never writes to a path
  that has gone.
- **Delete.** Each remote file at or under a deleted path gets `Refuse(ServerFilesWords.Gone(name, address))` and is
  marked gone. Its banner then offers only Close (`Choices`), and Ctrl+S says it was deleted from the server.
- An upload that replaces an open file changes the server's stamp, so the next save asks Overwrite or Reload, as now.
- A download that replaces a local file open in an editor is handled by that editor's `CheckDisk`, as now.

**The feature (App)**
- `ServerFiles/`:
  - `ServerFilesController.cs` keeps the session, pages and saves. Two new partial files keep the groups apart:
    - `ServerFilesController.Changes.cs`: New File and New Folder, Rename, Delete with the count, Cut, Paste, Move, the
      two Copy Paths, and the follow of tabs above.
    - `ServerFilesController.Transfers.cs`: `Upload(connection, paths, folder)`, `Download(drag, localFolder)`, the job
      queue, Stop, the report and the banner.
  - Test hooks beside the existing ones:
    - `ClashAnswer`: a function giving an answer and "for the rest";
    - `FilesPicked` and `FolderPicked`;
    - the names asked through the window's `NameAsker` and `DeleteAnswer`.
- `ServerPage.cs`:
  - The bar's buttons, `SelectionMode.Multiple`, and the menu above.
  - `ListActs` with `Edit`, `Remove`, `Cut` and `Paste`.
  - `DragAndDrop.Source`: the chosen rows, `Own = ServerDrag(connectionId, entries)`.
  - `DragAndDrop.Target`:
    - local paths upload;
    - this connection's `ServerDrag` onto a folder row moves;
    - anything else is `None`.
  - `ShowFolder(path, entries, lines, keep)` chooses rows by name.
  - Events: `NewRequested(folder?)`, `RenameRequested`, `DeleteRequested(entries)`, `CutRequested`, `PasteRequested`,
    `UploadRequested`, `DownloadRequested`, `DroppedFiles`, `DroppedRows`, `CopyPathRequested(entries, scp)`.
- `ServerFilesWords.cs`: every new word (menu, tips, questions, clash, progress, report, gone, refusals).
- `IServerFilesHost` gains:
  - `AskNameAsync`, `ConfirmDeleteAsync(text, affected)` and `ChooseAsync(…, never)`;
  - `PickFilesAsync` and `PickFolderAsync` (`StorageProvider` and `TryGetLocalPath`);
  - `ShowJob(JobStatus?)`;
  - `ExplorerFolder`.
- `Explorer/`:
  - `ExplorerController` takes `ListActs.Cut/Copy/Paste` in place of its own `Clipboard` method.
  - `DragAndDrop.Source` on the tree: the chosen rows' paths.
  - `DragAndDrop.Target`, which takes only a drag whose `Own` the host accepts. Its folder is the folder row's, a file
    row's folder, or the open folder.
  - `IExplorerHost` gains `CanTake(DragItems)` and `Take(DragItems, folder)`; the window passes a `ServerDrag` to
    `serverFiles.Download`. The Explorer never sees a server type.
- `Shell/`:
  - `MainWindow.Status.cs`: `jobStatus = StatusBar.Add(…, click: StopJob, name: "serverJob")`. It is `Working` while a job
    runs and hidden otherwise, whichever tab is in front.
  - `MainWindow.Actions.cs`: `StopServerTransfer` (`PaletteOnly`; `Can` while a job runs, its `Why` otherwise).
  - `MainWindow.ServerFiles.cs` and `MainWindow.Explorer.cs`: the new host members.
  - `MainWindow.axaml.cs`: the closing question while a job runs.

**R item → proof** (window tests against `FakeServer`, in two new files, so that they are apart from `ServerFilesTests`:
`ServerChangesTests.cs` (R1–R3, R8–R10) and `ServerTransferTests.cs` (R4–R7). Unit tests in `tests/Nibbles.UnitTests`.)
- R1:
  - `New_file_and_folder_from_the_menu_and_the_bar_are_made_in_the_folder_shown_and_the_file_opens_remote`.
  - `A_taken_or_invalid_name_is_refused_and_nothing_is_overwritten` (the fake's bytes are unchanged, and no write is
    counted).
  - Unit: `RemotePathTests.CheckName`.
- R2:
  - `F2_renames_on_the_server_and_a_taken_name_is_refused`.
  - `A_renamed_open_file_keeps_its_tab_and_edits_and_saves_to_the_new_name`.
  - `A_renamed_folder_takes_its_open_files_with_it`.
  - Editor: `RemoteTabTests.Renaming_a_remote_tab_changes_title_tip_and_colours`.
- R3:
  - `Delete_asks_naming_what_goes_and_that_it_cannot_be_undone`.
  - `A_folder_is_counted_first_and_nothing_is_deleted_before_the_answer` (no delete counted until the answer).
  - `A_link_to_a_folder_is_deleted_as_a_link_and_its_target_stays`.
  - `A_deleted_open_file_keeps_its_tab_and_text_marked_gone`.
  - `Backspace_still_goes_up_and_Delete_deletes`.
  - Unit: `RemoteTreeTests` (the count, deepest first, links unlinked, a stop half-way).
  - Rule: `PopupKeysTests.Backspace_goes_up_before_it_removes`.
- R4:
  - `Explorer_rows_dropped_on_the_page_upload_into_the_folder_shown`.
  - `Files_dropped_on_a_folder_row_go_into_it` (a drop mark on the row).
  - `System_files_dropped_on_the_page_upload` (`DataFormat.File` items).
  - `Upload_Files_uses_the_picker`.
  - `A_stopped_upload_leaves_no_half_file` (the fake's `HoldPiece` gate, then Stop: no target and no `.nibbles-` file).
  - Unit: `TransferTests`, `SafeSaveTests` (Prepare and Finish), `DragAndDropTests` (Ui: payload round trip, the drop row
    found, the class cleared).
- R5:
  - `Page_rows_dropped_on_the_Explorer_download_there`.
  - `Download_asks_a_folder`.
  - `A_stopped_download_leaves_no_half_file`.
  - Unit: `AtomicFileTests.WriteAsync_cancelled_leaves_the_target_and_no_file_beside_it` and
    `New_only_refuses_a_file_that_appeared`.
- R6:
  - `A_clash_asks_Replace_Skip_Cancel_and_for_the_rest_both_ways`.
  - `A_folder_there_already_is_merged_and_each_file_asked`.
  - `Replace_on_upload_keeps_the_files_mode_by_the_swap`.
  - Unit: `TransferTests` (each answer, the rest, a file meeting a folder).
  - Shot: `server-clash` in light and Passenger dark (as `DialogTests` shoots a dialog).
- R7:
  - `A_transfer_shows_files_and_bytes_in_the_status_bar_and_a_click_stops_it`.
  - `The_page_lists_and_a_file_saves_while_a_transfer_runs` (the transfer held at a piece).
  - `A_transfer_makes_no_new_login` (logins = 1).
  - `The_end_says_copied_skipped_failed_and_the_banner_names_the_failure`.
  - Shot: `server-transfer-status` (dark).
- R8:
  - `Copy_Path_takes_every_chosen_row_one_a_line`.
  - `Copy_as_user_at_host_path`.
  - Rule: `ClipboardRulesTests` (both go through `CopyText`).
- R9:
  - `After_each_change_the_page_lists_again_keeping_the_chosen_rows`.
  - `A_refused_change_says_the_servers_words_and_leaves_the_page`.
- R10:
  - `Cut_and_Paste_moves_by_rename_on_one_server`.
  - `A_row_dragged_onto_a_folder_row_moves_there`.
  - `A_move_clash_asks`.
  - `Copy_within_the_server_and_another_servers_paste_are_not_offered`.
  - `A_folder_cannot_go_into_itself`.
  - Unit: `RemoteTreeTests.Move_*`.
- R11:
  - The tests above.
  - `RealServerTests` (WSL, real sshd):
    - `Rename_refuses_a_taken_name`.
    - `A_folder_and_what_it_holds_is_deleted_and_a_links_target_is_kept`.
    - `An_upload_is_swapped_in_whole_and_a_stopped_one_leaves_nothing`.
    - `A_replaced_upload_keeps_the_mode`.
    - `A_download_is_written_whole`.
  - Rules:
    - `RemotePathRulesTests` gains `Transfers/RemoteSide.cs` and `RemoteTree.cs`. New: `SwapAsync` is called only in
      `SafeSave.cs` and `RemoteTree.cs`; `DeleteAsync` and `DeleteFolderAsync` only in `SafeSave.cs`, `RemoteTree.cs` and
      `Transfers/RemoteSide.cs` (a new overwrite or delete path fails).
    - New `TransferRulesTests`: in `Core/Transfers/` no `File.Copy`, `File.Move`, `File.Replace`, `FileMode.Create` or
      writing `FileStream`; local bytes go through `AtomicFile` alone.
    - `KeyRulesTests` (`dropTarget`, the icons), `DesignRulesTests` (`Sizes.DragStart`), `MenuRulesTests` (the new
      action).
  - Shots: `server-page-menu` and `server-clash` in light and Passenger dark, looked at beside the Explorer's menu and
    `reference/passenger-look.png`.

**Risks**
- An OS drag can only be checked by hand: headless has none. The owner checks dragging between the Explorer and the page,
  and from the system's file manager. Avalonia's drops from a Linux file manager (XDND) have been less sure than on Windows.
- Dragging from the page out to the system's file manager is not offered: R5 names Nibbles' Explorer. It is an
  in-process format.
- Each piece is a `RunAsync` round trip. That is slower than SSH.NET's pipelined `DownloadFile`, the price of keeping the
  page alive on one session. The piece size is one constant to tune.
- The race between the lstat and the rename (R2) is covered only by the server's own refusal. A non-OpenSSH server that
  breaks the draft and replaces on rename would let a race replace a file.
- `user@host:/path` drops a port other than 22, which scp takes as `-P`, and is not quoted for spaces. It is copied as it
  is.
- Case: a download to Windows of `A.txt` and `a.txt` clashes on the second, and it is asked about.
- A replaced upload, like a save, loses hard links, ACLs and extended attributes (Q13 of the first ledger).

**Plan-ready groups** (no file in two groups)
- **A. Core and `Nibbles.Remote`** (now):
  - `Core/Remote/IRemoteLink.cs`, `RemotePath.cs`, `RemoteTree.cs` (new), `SafeSave.cs`, `RemoteLimits.cs`.
  - `Core/Transfers/*` (new), `Core/Files/AtomicFile.cs`.
  - `src/Nibbles.Remote/SshNetLink.cs`.
  - `tests/Shared/FakeServer.cs`: folders, non-replacing rename, handles and pieces, `HoldPiece`, `DropAfterPieces`, and
    counts.
  - Unit tests: `RemotePathTests`, `RemoteTreeTests`, `TransferTests`, `AtomicFileTests`, `SafeSaveTests`.
  - `tests/Nibbles.Tests/RealServerTests.cs`, `RemotePathRulesTests.cs`, new `TransferRulesTests.cs`.
- **B. Ui** (now, beside A):
  - `Controls/DragAndDrop.cs` (new), `Draggable.cs`, `ListKeys.cs`, `Dialogs.cs`.
  - `Design/Sizes.cs`, `Design/Timing.cs`, `Design/Tokens.axaml`.
  - `Keys/StyleClasses.cs`, `Keys/IconKeys.cs`, `Icons.axaml`, `Styles.axaml`.
  - Tests: `PopupKeysTests.cs`, new `DragAndDropTests.cs`.
- **C. Editor** (now): `src/Nibbles.Editor/EditorTab.cs` (`RenameRemote`), and `CodeEditors.cs` if colouring again needs
  it; `RemoteTabTests.cs`.
- **D1. The page's changes** (after A, B and C), R1–R3 and R8–R10:
  - `ServerFiles/ServerFilesController.cs`, `ServerFilesController.Changes.cs` (new), `ServerPage.cs`,
    `ServerFilesWords.cs`, `IServerFilesHost.cs`.
  - `Shell/MainWindow.ServerFiles.cs`.
  - `ServerChangesTests.cs`, `ClipboardRulesTests.cs`.
  - The `server-page-menu` shots.
- **D2. Transfers** (after D1, since it touches the same page files), R4–R7:
  - `ServerFilesController.Transfers.cs` (new), and the same four `ServerFiles` files and `MainWindow.ServerFiles.cs`,
    taken on from D1.
  - `Explorer/ExplorerController.cs`, `IExplorerHost.cs`, `ExplorerView.axaml(.cs)`.
  - `Shell/MainWindow.Explorer.cs`, `MainWindow.Status.cs`, `MainWindow.Actions.cs`, `MainWindow.axaml.cs`.
  - `ServerTransferTests.cs`, `ExplorerMenuTests.cs` (Cut, Copy and Paste through `ListActs`), `MenuRulesTests.cs`.
  - The `server-clash` and `server-transfer-status` shots.
  - Docs: `docs/look.md` (the page's bar, menu and drop mark; the job's status item), `docs/architecture.md`
    (`Transfers/` in Core's table; `DragAndDrop` in Ui; the ServerFiles row).

**For the owner**
- O1 (R1) The name is asked "the same as the Explorer", which is a dialog (`Dialogs.AskAsync`), not `AskPopup`.
  Recommendation: use the Explorer's dialog, and amend R1's "(`AskPopup`)". Or move both the Explorer and the page to an
  `AskPopup`, which is a change to the Explorer too. — answer: as recommended (owner, 2026-12-17)
- O2 (R4, R6) Replacing a file by upload where the safe swap cannot keep the file as it was: a link, another owner or
  group, a mode that cannot be copied, or no posix-rename. Recommendation: that file fails, saying why ("nginx.conf is
  owned by root: it is not replaced"), and is never written in place, since R4 forbids a half-written file. The other
  way: write in place with a backup, as a save does, only for files up to 10 MB. — answer: as recommended (owner,
  2026-12-17)
- O3 (R4) A save reads every byte back (R17). Recommendation for uploads: read back and compare files up to
  `RemoteLimits.LargestFile` (10 MB), and check only the size above that. Reading back a large upload doubles its traffic. — answer: as
  recommended (owner, 2026-12-17)
- O4 (R4) Upload Files… cannot pick folders: the system picker takes files or a folder, not both. Recommendation: add
  Upload Folder… beside it. Without it, a folder can be uploaded only by dragging. — answer: as recommended (owner, 2026-12-17)
- O5 Links in a folder being transferred. Recommendation: a link to a file copies what it points to, and a link to a
  folder is not followed (skipped and said), so a loop or a huge tree is never walked by surprise. — answer: as recommended (owner,
  2026-12-17)

## Plan

Each group is one `worker`, on its own branch off `feature/server-explorer-changes`, merged back by the main session
before the next wave. The files are the Design's "Plan-ready groups"; no file is in two groups. Every worker reads this
ledger's Design, `CLAUDE.md`, `docs/engineering-rules.md` and `docs/lessons.md`, runs its own tests while working, and
`dotnet test Nibbles.slnx -c Release` before it hands back.

**Wave 1, at once:**
1. **A. Core and `Nibbles.Remote`.**
   - The seam: `RenameAsync` (never replaces, `Exists` from a look first), `CreateFolderAsync`, `DeleteFolderAsync`,
     `OpenAsync` → `IRemoteFile` (pieces of 256 KiB, cancel between pieces).
   - `RemotePath` additions; `RemoteTree` (count, delete with links kept as links, move).
   - `SafeSave` split into prepare and finish; `AtomicFile.WriteAsync` (streamed, beside then swap).
   - `Core/Transfers/` (the job, the local and remote sides, the clash answers, the summary). O2: a replace that cannot
     swap fails and says why. O3: read back up to `RemoteLimits.LargestFile`, size only above. O5: file links followed,
     folder links skipped and said.
   - `SshNetLink.cs`; `FakeServer` additions; the unit tests; `RealServerTests` (WSL); `RemotePathRulesTests`, the new
     `TransferRulesTests`.
2. **B. Ui.**
   - `DragAndDrop` (Source, Target, DragItems, the `dropTarget` style), `Draggable`'s start distance as `Sizes.DragStart`.
   - `ListKeys`: Cut, Copy, Paste acts, and Backspace takes `Up` before `Remove`, held by a rule test.
   - `Dialogs.ForTheRest()`; the three icons; the tokens, keys and styles; `PopupKeysTests`, `DragAndDropTests`.
3. **C. Editor.** `EditorTab.RenameRemote` (and `CodeEditors` if colouring again needs it); `RemoteTabTests`.

**Wave 2, after wave 1 is merged:**
4. **D1. The page's changes** (R1–R3, R8–R10): `ServerFilesController.cs`, `ServerFilesController.Changes.cs`,
   `ServerPage.cs`, `ServerFilesWords.cs`, `IServerFilesHost.cs`, `Shell/MainWindow.ServerFiles.cs`;
   `ServerChangesTests`, `ClipboardRulesTests`; the `server-page-menu` shots.

**Wave 3, after D1 is merged:**
5. **D2. Transfers** (R4–R7, with Upload Folder… beside Upload Files…, O4): `ServerFilesController.Transfers.cs` and the
   page files from D1; the Explorer's controller, host and view; `MainWindow.Explorer.cs`, `.Status.cs`, `.Actions.cs`,
   `.axaml.cs`; `ServerTransferTests`, `ExplorerMenuTests`, `MenuRulesTests`; the `server-clash` and
   `server-transfer-status` shots; `docs/look.md` and `docs/architecture.md`.

**Then:** the `reviewer` on the whole branch; the main session fixes or has the findings fixed; the owner checks dragging
by hand (Explorer ↔ page, and from the system's file manager), which no headless test reaches.

## Review

Reviewer, 2026-12-18, on `52b4f24..3b3281f`.

**Verdict: pass with findings.** Every ask is covered by an item, and every item's evidence exists and shows what it says.
F1 and F2 are faults to fix before the merge: a transfer that meets an unreadable folder while it plans ends as a crash
report with no summary, and then jams every later transfer to that server.

**Gates.** `dotnet test Nibbles.slnx -c Release --blame-hang --blame-hang-timeout 4m` (the build is part of it, warnings as
errors): Nibbles.UnitTests 601 passed; Nibbles.Tests 701 passed and 29 skipped (the RealServerTests and README pictures
skipped on Windows), 0 failed. Nothing hung and nothing crashed the host. `RealServerTests` in WSL Ubuntu-24.04, on a fresh
clone of the branch at `3b3281f` (`~/.dotnet10/dotnet test tests/Nibbles.Tests -c Release`) against OpenSSH's `sshd`:
21 of 21 passed, the five new ones included.

**Asks against items.** A1's list (new file and folder, rename, delete asked first, upload and download by dragging both
ways, Copy Path, nothing overwritten unasked) is R1 to R10. A2: Q1 is R3, Q2 is R6, Q3 is R10, Q4 is R8, and Q5 is left for
later (no item, as the owner chose). A3: O1 is R1's amended words, O2 is R6
(`A_replace_that_cannot_swap_fails_saying_why_and_leaves_the_file`), O3 is in `RemoteSide.Checked` and two
`TransferTests`, O4 is R4 (`Upload_Files_and_Upload_Folder_use_the_picker_from_the_menu_and_the_bar`), and O5 is
`TransferTests.A_link_to_a_file_copies_what_it_points_to_and_a_link_to_a_folder_is_skipped_and_said`. No ask lacks an item.

**Each item.**
- R1 holds. The menu and the bar make a file or folder in the folder shown, through `IExplorerHost.AskNameAsync`
  (`Dialogs.AskAsync`). A taken name gives `Exists` and an invalid one gives `RemotePath.CheckName`, and the test checks
  that the bytes and the count of writes do not change. The new file opens remote.
- R2 holds. F2 renames. A taken name is refused, on the fake and on a real sshd. Open tabs follow the rename, a renamed
  folder's tabs too, and a file being saved refuses it.
- R3 holds. The Delete key and the menu ask first, with the words "A server has no Recycle Bin: this cannot be undone". A
  folder is counted before the question, and the test counts no delete until the answer. A link is deleted as a link, on
  a real sshd too, and an open file is marked gone. The Design's ring and Stop for the count are missing (F5).
- R4 holds headless. It is shown for Explorer rows, system files, a drop on a folder row, both pickers, and a stopped
  upload leaving neither a target nor a `.nibbles-` file. A real drag by hand is not proven (see Not checked). The mark a
  local drop shows is wrong over a file row (F3).
- R5 holds. Page rows dropped on the Explorer download there, Download… asks a folder, and a stopped download leaves
  nothing. `AtomicFile.WriteAsync` has its unit test.
- R6 holds. The clash asks Replace, Skip or Cancel, with "Do this for the rest" unticked (pictures `server-clash-light`
  and `server-clash-dark`, looked at). It asks both ways, a folder is merged and each file in it asked about, a replace
  keeps the mode, and a swap that cannot be done fails with words and leaves the file.
- R7 holds for a transfer whose plan reads every folder. The status item shows files and bytes, and a click stops it
  (picture `server-transfer-status`, looked at: "Uploading 0 of 1 file · 256.0 of 585.9 KB — user@example.test" with the
  ring). Stop Server Transfer is palette-only. There is one login, the page lists and a file saves while a transfer runs,
  and the end words and the banner are right. Where a folder cannot be read while planning, the end words are never said
  (F1). The closing question has no test (F4).
- R8 holds. Copy Path gives every chosen row, one a line, and Copy as `user@host:/path` is beside it. Both go through
  `host.CopyText`, which a rule test holds.
- R9 holds. The page lists again keeping the chosen rows, and a refusal says the server's words and leaves the page.
- R10 holds. Cut and Paste move by rename, a row dragged onto a folder row moves there, a clash asks, "for the rest" holds,
  Copy on one server and another server's Paste are not offered, and a folder does not go into itself. Paste goes into
  the folder shown, not a chosen folder row (F6).
- R11 holds. The tests above, RealServerTests 21 of 21 again here, and the rule tests below. The pictures
  `server-page-menu-dark` (the menu in the Explorer's order, the bar's four buttons, Paste offered after a Cut) and
  `server-clash-light` were looked at, and are in line with the Explorer's menu and the dialogs.

**Rule tests run** (in the suite): `RemotePathRulesTests` (the transfer sides and tree covered; swap and delete called only
in `SafeSave`, `RemoteTree`, `RemoteSide` and the link), `TransferRulesTests` (no local write in `Transfers/` but through
`AtomicFile`), `ClipboardRulesTests.The_server_pages_Copy_Path_and_Copy_as_scp_go_through_the_hosts_CopyText`,
`MenuRulesTests.Stop_Server_Transfer_is_palette_only_and_offered_only_while_a_transfer_runs`,
`PopupKeysTests.Backspace_goes_up_before_it_removes`, `KeyRulesTests`, `DesignRulesTests` and `LayeringTests`, all passed.

**The workers' own points.**
- 1 (the mark over a file row) is F3.
- 2 (where Paste goes) is F6. No argument for it is in the wave 2 commits (`75f884b` and `8b0f7c5` carry a title only)
  or in this ledger.
- 3 (the closing question has no test) is F4.
- 4 (sticky lines after a rename) is F7.
- 5 (the count and the delete have no Stop) is F5.
- 6: `ServerChangesTests.Setup` made `internal` for `ServerTransferTests` is fine (one fixture, no copy), so it is no
  finding.
- 7: `ServerFilesWords.cs` and `ServerTransferTests.cs` were checked for mangling. The line endings are consistent (LF in
  Git, CRLF checked out, as every file). The backslashes are right (`'\\'` in `Named`; `"\n"` in the test texts), and
  both compile. The only marks of the script are two doubled blank lines (`ServerFilesWords.cs:214`, `:289`) and a blank
  line before the class's closing brace. These are cosmetic.
- 8: `Headless.Run`'s `RunJobs` in a `finally`, and `GrammarHighlighter.Detach`, are sound, with the reason written in
  `docs/lessons.md`. `RunJobs` runs only what is queued when the test ends, not a timer due later.
- 9: real drags by hand are not checked here (see Not checked).

**Findings** (most serious first)
- F1 (high): a folder that cannot be read while a transfer plans ends the whole transfer as an unhandled fault.
  `Transfer.RunAsync` plans outside any per-file catch (`src/Nibbles.Core/Transfers/Transfer.cs:67`, `:135`), and catches
  only `OperationCanceledException` and a drop (`:83`).
  - A download of a server folder that holds one unreadable subfolder (common under `/etc` or `/var/log`) throws
    `RemoteFailure(Denied)` from `RemoteSide.ListAsync`. An upload of a local folder with an unreadable subfolder (on
    Windows, a profile's junctions) throws `UnauthorizedAccessException` from `LocalSide.ListAsync`.
  - Either one escapes to `UnawaitedWork` and is recorded as a crash. `EndedAsync` never runs, so nothing says what was
    copied, skipped or failed (R7), and nothing was copied.
  - `TransferTests.A_denied_folder_fails_the_file_...` covers a denied target only, not a denied source folder while
    planning.
  - Fix: a folder that cannot be listed fails by itself, with words, and the rest goes on, as a file's failure does. Add
    a unit test for each side.
- F2 (medium-high): a job that faults jams every later job to that server.
  - `RunJobAsync` awaits the job before it outside its `try` (`src/Nibbles.App/ServerFiles/ServerFilesController.Transfers.cs:133`).
    When that job faulted (F1, or any fault not expected), the next job throws there.
  - That next job is never taken out of `jobs` and its `Hold` is never released. The status item keeps saying
    "Uploading…", and closing asks about a transfer that is not running. Every job queued after it waits on it.
  - Fix: run `await before` so that its fault does not pass (a `try` with nothing to catch, or `ContinueWith`), inside the
    `try`/`finally`. Add a test with a job that faults followed by one that runs.
- F3 (medium): the drop mark lies on a file row. `DragAndDrop.Target` marks `place.Row` whenever `over` allows the drag
  (`src/Nibbles.Ui/Controls/DragAndDrop.cs:97`).
  - The page allows local files anywhere (`src/Nibbles.App/ServerFiles/ServerPage.cs:319`) but sends them to the folder
    shown unless the row is a folder (`:332`). Files dragged over `notes.txt` mark `notes.txt`, and go to the folder
    shown.
  - The Design's "Dropped on a folder row, they go into that folder" and `docs/look.md` ("marks the row under the pointer
    ... and goes into that folder row") both mean that the mark names where the files go.
  - Fix in the shared part: let `over` say which row, if any, takes the drop (or return the place to mark), and mark none
    over a file row. Add a `DragAndDropTests` case and a page test that no file row is marked.
- F4 (medium): Stop and Close is untested, and does not wait for the clean-up it promises.
  - `MainWindow.axaml.cs:498` asks. `server.StopAll(); Close();` (`:504`) then closes at once, while each job's
    `AbandonAsync` still has to delete its temporary file on the server through the session. The process can end first,
    which leaves a `.name.nibbles-….tmp` on the server that no `Leftover` names.
  - `Transferring` is false once a job is cancelled, so a second close does not wait either.
  - No test asks the question, chooses Stop and Close, or chooses Cancel.
  - Fix: wait (with a bound) for the stopped jobs to end before closing, and test both answers.
- F5 (low-medium): counting and deleting a folder have no Stop and no status item, unlike the Design.
  - The Design says "the count comes first, shown in the status bar with the ring and a Stop". `DeleteAsync` counts and
    deletes as awaited steps (`ServerFilesController.Changes.cs:183`, `:202`) with only "Counting what is in …" said, and
    no token.
  - A large tree (a `node_modules`) cannot be stopped, before the question or after it.
  - R3 and Q1 do not ask for a Stop, so this is a departure from the Design and not from an ask. Make it a job with
    Stop, or write the departure in the Design.
- F6 (low): Paste on the page goes into the folder shown (`ServerFilesController.Changes.cs:261`), even with a folder row
  chosen. The Explorer's Paste goes into the chosen folder (`ExplorerController.TargetFolder()`), and the working agreement
  says that a new feature behaves as the existing parts do. The difference is argued nowhere in this ledger or the
  commits. The owner's call: follow the Explorer, or write the reason in the Design.
- F7 (low): the sticky lines rebuilt after a rename to another language (`src/Nibbles.Editor/EditorTab.Structure.cs:77`)
  have no test. `RemoteTabTests.Renaming_a_remote_tab_changes_title_tip_and_colours` does not look at them. It is also a
  long-lived lambda handler, where the engineering rules ask for a named method.
- F8 (low): the tests wait by a guessed time. `ServerChangesTests.Setup.Settle()` is `Headless.Pass(150 ms)`, used 18
  times, several of them before a positive check (`Said(set)` containing a refusal, `Copies.First()`, `Questions`,
  `ChosenNames`; for example `ServerChangesTests.cs:204`, `:438`, `:476`). The rule is "Wait for what you check
  (`Headless.Until`)", and these can fail on a slow machine. A wait before a check that nothing happened is fine.
- F9 (low): a drag carries no `DataFormat.File` items. `DragAndDrop.Begin` adds only the in-process format
  (`DragAndDrop.cs:145`), although the Design says that `LocalPaths` are "sent as `DataFormat.File` items too". This is
  harmless today (nothing outside takes them), but the code and the Design disagree.
- F10 (low): Delete does not check `BeingSaved`, as Rename and Move do. Rename checks `BeingSaved` before it queues its
  step, so a save begun between the check and the step writes to the old path. Both are narrow, and neither has a test.

**Fixes** (wip/sec-fix; F9 was not asked)
- F1, `b7d386e` and `f091182`: `Transfer.PlanAsync` catches a folder it cannot list and notes it as failed in the side's own
  words; the rest is planned and copied. `TransferTests.A_server_folder_that_cannot_be_read_while_planning_fails_by_itself_and_the_rest_comes_down`,
  `TransferTests.A_local_folder_that_cannot_be_read_while_planning_fails_by_itself_and_the_rest_goes_up`,
  `ServerTransferTests.A_server_folder_that_cannot_be_read_while_planning_still_ends_with_the_summary`.
- F2, `f091182`: `RunJobAsync` waits for the job before with `Ended()` inside its `try`/`finally`.
  `ServerTransferTests.A_job_that_faults_does_not_jam_the_one_behind_it` (failed with the old line).
- F3, `ada4e74`: `DragAndDrop.Target`'s `over` answers a `DropTake` (effects, and whether the row is marked; a bare effect
  marks the row); the page and the Explorer mark a folder row only. `DragAndDropTests.A_target_that_takes_the_drop_as_a_whole_marks_no_row_and_still_gets_the_drop`,
  `ServerTransferTests.Files_dragged_over_a_file_row_mark_no_row_and_go_to_the_folder_shown`,
  `ServerTransferTests.Page_rows_dropped_on_the_Explorer_download_there` (a file row of the Explorer is not marked).
  `docs/look.md` says it.
- F4, `12662fc`: `StopAllAndWaitAsync(Timing.CleanUp)` stops every job and waits, bounded, for them to end; Stop and Close
  uses it before `Close()`. `ServerTransferTests.Stop_and_Close_waits_for_the_stopped_transfer_to_take_its_temporary_file_away`
  (the dialog itself is not driven: the window is not closed in a test).
- F5, `12662fc`: a count and a delete are an `Activity` shown by the status item (ring, words, click to stop; also Stop Server
  Transfer). `ServerTransferTests.Counting_a_folder_shows_the_status_item_and_a_click_stops_it_deleting_nothing`,
  `ServerTransferTests.Stopping_a_delete_says_how_much_was_deleted_and_the_page_lists_again`.
- F6 (A4), `2b518d1`: Paste went into the chosen folder row, else the folder shown, as the Explorer's. Set aside by the
  owner on checking it by hand (A5): Paste goes into the folder shown, whatever row is chosen, as the page first did.
  `ServerChangesTests.Paste_goes_into_the_open_folder_even_with_a_folder_row_chosen`.
- F7, `6d682e6`: `EditorTab.OnStructureNameChanged` is a named method. `RemoteTabTests.Renaming_a_remote_tab_changes_title_tip_and_colours`
  now reads the sticky lines' `Language` before and after.
- F8, `e183c63`: `ServerChangesTests` waits with `Headless.Until` on what it checks; `Settle` stays only before a check that
  nothing happened (five places, each says so).
- F10, `ae1df38`: Delete refuses a file being saved (before the count, and again after the question); Rename asks again
  when its step runs on the session. `ServerChangesTests.A_file_being_saved_refuses_a_delete`,
  `ServerChangesTests.A_save_that_begins_while_a_rename_waits_its_turn_refuses_the_rename_when_it_runs` (failed with the check off).

**Checked and found clean.**
- No value is written in place: the icons, the `dropTarget` class, `Sizes.DragStart` with its token, `Timing.ProgressShown`
  and the words in `ServerFilesWords`.
- The shared parts were made first (`DragAndDrop`, `ListActs.Cut/Copy/Paste`, `Dialogs.ForTheRest`).
- The feature's shape holds: partial controller files, the host interfaces, one `AppAction`, and layering
  (`LayeringTests`).
- No private name, path or email is in the diff.
- `Core/Remote` and `Core/Transfers` refer to each other (`RemoteTree` uses `ClashPolicy` and `SideEntry`). This is no
  rule's concern, and is noted only.

**Not checked.**
- Real drags by hand: Explorer to page, the system's file manager to page, page to Explorer, and XDND drops on Linux.
  Headless has no system drag, so the owner checks these by hand.
- The ring and the mark in a live window, and the clash and Stop on a real server through the window (the real-server
  tests drive the link and Core, not the page).
- A transfer of gigabytes, or of thousands of files, for speed.
- macOS.

## Audit

**Commits** (`feature/server-explorer-changes`, from `main` at `52b4f24`):
- The ledger, the asks, the answers, the design and the plan: `8f9c014` to `280b92d`.
- Wave 1, merged in `94fec37`, `9177cac` and `1bde5b6`:
  - group C, the editor: `106d72a`, and the main session's `4cdf244` (window tests run what they left queued; a replaced
    highlighter lets go of its document), with the lesson `f98ec9a`;
  - group B, Ui: `658607d`;
  - group A, Core and `Nibbles.Remote`: `5c08397` to `4b98f71`.
- Wave 2, D1, the page's changes: `75f884b`, `8b0f7c5`, `a88a177`, merged in `7b065be` and `7f33d8b`; the menu test made
  as `ContextMenuTests`' in `3f24f83`; the evidence moved in `431a118`.
- Wave 3, D2, transfers: `0c9c793`, `4a7b24d`, merged in `a3ff973`; R11 ticked in `3b3281f`.
- The review `6fcf2dd`; its findings fixed in `b7d386e` to `2b518d1`, merged in `3d67d14`; Paste into the folder shown
  (A5) in `ed0f795`.

**Checked**
- `dotnet test Nibbles.slnx -c Release --blame-hang` on `ed0f795`, Windows: 603 unit tests and 711 window and rule tests
  passed, 29 skipped (the real-server tests and the README pictures, as meant). No hang and no crash of the test host.
- The 21 `RealServerTests` against OpenSSH's `sshd` in WSL Ubuntu-24.04: all passed, twice by group A on `wip/sec-a` and once
  by the reviewer on a fresh clone of `3b3281f`. Later commits did not change Core's remote code.
- Pictures looked at by the main session: `server-page-menu` light and dark, `server-clash` dark, `server-transfer-status`
  dark; the reviewer looked at `server-clash-light` and `drop-target-marked` too. All in line with the Explorer's menu and
  the dialogs.
- Checked by the owner by hand (2026-12-18): "all worked": the drags between the Explorer and the page both ways and from
  the system's file manager, the clash question, the progress and Stop, Stop and Close, and Paste into the folder shown.
- Found on the way and fixed for every test: work a window test left queued crashed the test host in Avalonia's reset
  (a Windows dialog on the owner's screen); `Headless.Run` now runs it before the test ends (`docs/lessons.md`).

**Not checked**
- Drops from a Linux file manager (XDND), and macOS.
- Speed with gigabytes or thousands of files; the piece size (`RemoteLimits.TransferPiece`) is one constant to tune.
- The 5-second bound of Stop and Close's wait has no test; the dialog itself is checked by hand only.
- A save that begins after a rename's step has begun is not refused (a narrow gap, F10).
- `SourceControlTests.A_stash_opens_to_its_files_and_pops` timed out once in a full run on `3d67d14` and passed alone, in
  its class and in the next two full runs: taken as a slow machine, not this branch, which changes nothing it uses.

**Left, for later**
- F9: a drag from the page out to the system's file manager (no item asks it).
- Permissions… (chmod), Q5: not chosen now.
- Cut rows are not dimmed.
