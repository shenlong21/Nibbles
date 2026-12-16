# Safety fixes before the launch

status: review
branch: fix/safety-first

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-16) "Start safety fixes": the foundations audit's first group, what loses work or hangs, fixed before Nibbles
  is shown to more people. The crash log was done in 0.1.2; the terminal links wait on their own feature's answers.

## Requirement

Approved by the owner: a fix (`docs/features/README.md`, "A fix"), asked in so many words on 2026-12-16.

How Passenger does it (`Core/AtomicFile.cs`, `Core/UnixFileMetadata.cs`): a save follows a symbolic link to the file at its
end, gives the new file the old one's mode (and owner and ACL) before a byte is in, and writes in place where another hard
link names the file.

### Saving keeps the file what it was

- [x] R1 (A1) Off Windows a save keeps the file's permissions: a script stays runnable, a `600` file stays `600`. — evidence: AtomicFileTests.A_save_keeps_the_files_permissions (755, 600, 640; Linux, WSL)
- [x] R2 (A1) A save through a symbolic link writes the file it points to; the link stays a link. — evidence: AtomicFileTests.A_save_through_a_symbolic_link_writes_the_file_it_names_and_the_link_stays (Linux, WSL; Windows makes no link without Developer Mode, so it returns early there)
- [x] R3 (A1) A file that another hard link also names is written in place, so every name keeps seeing the same file (Linux and Windows). — evidence: AtomicFileTests.A_save_of_a_file_another_hard_link_names_is_seen_under_both_names (Windows and Linux)
- [x] R4 (A1) A read-only file is refused at once, with nothing written and no half-second wait. — evidence: AtomicFileTests.A_read_only_file_is_refused_at_once_and_left_as_it_was (Windows and Linux); AtomicFileTests.A_file_another_program_holds_for_a_moment_is_still_written still passes
- [x] R5 (A1) Local History's copies are readable by their owner alone, off Windows. — evidence: FileHistoryTests.Kept_copies_are_their_owners_alone (Linux, WSL)

### Opening a file never crashes

- [x] R6 (A1) A file with a byte order mark followed by bytes that are not that encoding is "not text" (`InvalidDataException`), as any other unreadable file is, for opening, reloading and the diff. — evidence: TextFileTests.AByteOrderMarkFollowedByWhatIsNotThatEncodingIsNotTextAndNeverCrashes (UTF-8, UTF-16 LE and BE, UTF-32); every caller of `TextFile.Load` already catches `InvalidDataException` (read: TabsController, EditorTab.Reload, DiffTab, Search)

### A language server's bad message

- [x] R7 (A1) A message from a language server that cannot be read (not JSON, or a field of the wrong kind) ends the connection as a server that ended does: waiting requests fail at once and the server is reported as ended. — evidence: LspTests.A_message_that_cannot_be_read_ends_the_server_and_its_waiting_requests_at_once (not JSON; an id that is a string); `LspSession` ends a process still running and `LspHub` reports the error through `UnawaitedWork` (read, not run)

## Questions

None.

## Design

The main session, for a fix. `AtomicFile.Write` stays the one writer:

- The path is resolved to the end of its links first (`FileSystemInfo.ResolveLinkTarget(true)`).
- Off Windows the temporary file takes the old file's mode (`File.GetUnixFileMode`, set on the handle before the bytes);
  `ownerOnly` still wins with `0600`.
- The link count comes from `statx` (one layout on every Linux architecture) and `GetFileInformationByHandle` on Windows,
  in a small `FileLinks` beside `AtomicFile`. More than one: the bytes are written into the file itself after the temporary
  copy is whole.
- A file that cannot be opened for writing (read-only, not ours) throws `UnauthorizedAccessException` before anything is
  written; a file held a moment by another program is still waited for.
- `TextFile.Decode` turns a `DecoderFallbackException` after a byte order mark into `InvalidDataException`.
- `LspConnection.ReadLoop` is a boundary: any failure ends it as an ended stream does, and is written to the crash log.

## Plan

One group, the main session: `src/Nibbles.Core/Files/AtomicFile.cs`, `src/Nibbles.Core/Files/FileLinks.cs`,
`src/Nibbles.Core/History/FileHistory.cs`, `src/Nibbles.Core/Text/TextFile.cs`, `src/Nibbles.Core/Lsp/LspConnection.cs`, and
their unit tests.

## Review

(reviewer)

## Audit

(commits, what was checked, what was not)
