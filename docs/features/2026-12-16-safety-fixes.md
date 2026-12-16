# Safety fixes before the launch

status: done
branch: fix/safety-first

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-16) "Start safety fixes": the foundations audit's first group, what loses work or hangs, fixed before Nibbles
  is shown to more people. The crash log was done in 0.1.2; the terminal links wait on their own feature's answers.

## Requirement

Approved by the owner: a fix (`docs/features/README.md`, "A fix"), asked in so many words on 2026-12-16.

How Passenger does it (`Core/AtomicFile.cs`, `Core/UnixFileMetadata.cs`): a save follows a symbolic link to the file at its
end, gives the new file the old one's mode (and owner and ACL) before a byte is in, and writes in place where another hard
link names the file. Nibbles keeps the mode only; the owner, group and ACLs are left for later, with the reason, in
`docs/passenger-decisions.md` ("Saving a file").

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

Reviewer, 2026-12-16, commits `266cd7c..99b608f`. **Verdict: pass with findings.** No item unticked: each named test
exists, asserts what its item says, and passes.

Asks: A1 names the audit's first group (1.1, 1.2, 2.2; 1.3 done in 0.1.2, the terminal links left to their own feature).
1.1's "should be" (resolve the link, copy the mode, write in place where there are hard links, refuse read-only,
owner-only history, tests on Linux in CI) maps to R1 to R5, and CI already runs `ubuntu-latest`. 1.2 maps to R6, 2.2 to R7.
Nothing in the ask is left without an item. The one gap is the Requirement's own sentence on Passenger (it keeps "owner and
ACL"), which no item covers and no line here gives up (finding 2).

Tests run here (Windows, `-c Release`): the four touched unit classes, 61 passed; ProcessRules, DesignRules, KeyRules and
Layering tests, 48 passed. Both builds were clean (warnings are errors). The main session's runs were not repeated: the
whole suite on Windows (528 unit, 650 window and rule, 16 skipped) and the four classes on Linux in WSL (61).

Findings, most serious first:

1. `src/Nibbles.Core/Files/AtomicFile.cs:88` (`WriteInPlace`): a hard-linked file is not retried when it is held. On Windows
   (this fix writes in place there too; Passenger does it only off Windows) a program that holds the file without sharing
   writes makes the save fail at once with `IOException`, where `SwapIn` waits about half a second. And `ownerOnly` does not
   reach it: the in-place path never sets the mode, so a secret file that has a second hard link keeps its old, perhaps
   world-readable, mode. Passenger's `InPlace` sets the mode on the open handle first. Neither case has a test.
2. Not covered and not written down: the owner and group of a replaced file (a group-writable file someone else owns ends
   up owned by whoever saved it, with that user's group, so the group can lose access), POSIX ACLs and extended attributes
   (SELinux labels included), and Windows ACLs. Passenger keeps all of these (`UnixFileMetadata.Give`,
   `WindowsFileAccess.Give`). Writing in place on Windows and keeping the retry loop instead of Passenger's POSIX rename are
   also choices Passenger did not make. CLAUDE.md wants each of these in `docs/passenger-decisions.md` with its reason;
   none is there.
3. A near copy: `external/passenger/Passenger.Core` already holds `AtomicFile.cs`, `FileLinks.cs`, `UnixFileMetadata.cs` and
   `WindowsFileAccess.cs`, and they are built with Nibbles. `LayeringTests` keeps Core off `Passenger`, so the new
   `Nibbles.Core.Files.FileLinks` is defensible, but it is a second, smaller copy of a type that is already in the build.
   That choice is the owner's to make, and it belongs in the same decisions entry.
4. `src/Nibbles.Core/Files/FileLinks.cs:70`: only `EntryPointNotFoundException` is caught. If `libc` cannot be loaded (a
   `DllNotFoundException`, as on musl or any C library the runtime does not map `libc` to), every save on Linux throws an
   exception the editor does not catch. The machines tested (WSL with `libc6-dev`, GitHub's Ubuntu) cannot show this.
   Passenger's copy carries the same risk.
5. Mode bits above 0777: `File.GetUnixFileMode` returns setuid, setgid and sticky, and line 48 sets them before the bytes go
   in. Linux clears setuid (and setgid on a group-executable file) on the first `write` by a process without `CAP_FSETID`,
   so a save by the file's owner drops them. This is rare in an editor, but no test covers it and the doc comment promises
   the old permissions.
6. R5 covers new copies only. Folders and blobs Local History made before this fix keep `0755`/`0644`; nothing tightens
   them. New blobs written into an old folder are `0600`.
7. `src/Nibbles.Core/Lsp/LspConnection.cs:107`: the catch-all fits the rule. The reader is the boundary the rule names, and
   what it catches goes on through `Failure` to `LspHub.OnEnded` and `UnawaitedWork.Observe`, which reaches the crash log
   with its stack. But it also catches a fault in `Handle` (line 100), and `Handle` runs `Notified` subscribers
   synchronously, so a bug in Nibbles' own diagnostics handler now ends the server and blames it. The comment and the doc
   say only "a message that could not be read". The process kill in `LspSession.OnClosed` and the report in `LspHub` are
   not tested (R7 says so).
8. `LspSession.OnClosed` (`LspSession.cs:63`): killing the process there is safe. It runs only when `Failure` is set.
   `Kill` checks `HasExited` and catches `InvalidOperationException` (a disposed `Process`, if `Dispose` races it) and
   `Win32Exception`. A later `Dispose` kills again harmlessly. Writes after the kill fail with `IOException`, which
   `SendAsync` catches. Left as before: `LspHub.Remove` forgets a session that ended without disposing it, so its `Process`
   handle stays open until it is collected.
9. `AtomicFile.cs:107`: the comment "Replace keeps the file's own: ... its permissions" is still there. The audit named
   this as the cause of the fault, and it remains false on Linux and macOS.
10. `FileLinks.End` (`FileLinks.cs:24`) resolves a relative link target as text against the link's folder. Where that
    folder is itself reached through a symbolic link and the target holds `..`, it can differ from what the kernel
    resolves. This is an edge case, with no test.

Checked and correct: `ownerOnly` over an existing single-link file gives exactly `0600` whatever the umask. The temporary
file is never more open than `0600` before `fchmod` (`made & OwnerOnly`). A link to a file not yet made is followed to its
target, and the target is created. A link that loops throws `IOException`, which the editor's save catches. A file held by
another program on Windows is still waited for: the probe's sharing violation is swallowed and `SwapIn` retries. A read-only
file throws `UnauthorizedAccessException`, which `EditorTab.Save` and `Git` catch. The offsets are right:
`BY_HANDLE_FILE_INFORMATION.nNumberOfLinks` at 40, `statx`'s `stx_nlink` at 16. A byte order mark is still skipped by
`DecodeAs`. The diff has no literal values, no layering change and no private names or paths.

Not checked: macOS (hard links count as 1 there, so they are broken by a save; macOS is not yet supported); Alpine or musl;
a Linux machine without `libc6-dev`; symbolic links on Windows (the test returns early and counts as a pass, not a skip);
network shares and FAT (no hard links, `File.Replace` semantics); the LSP process kill and crash-log report at run time.

## Audit

Commits on `fix/safety-first`: `b0681c5` (the fixes and their tests), `99b608f` (the ledger), `e74adb2` (the review's
findings), and the close.

What was done with the review's findings:

- F1 (in place: no attempts, no mode): fixed. Both the swap and a write in place go through the same attempts, and a write
  in place sets the mode before and after the bytes — `AtomicFileTests.A_file_another_program_holds_for_a_moment_is_still_written(hardLinked: true)`,
  `A_secret_another_hard_link_names_is_made_its_owners_alone_and_setuid_stays`.
- F2 (owner, group, ACLs; choices apart from Passenger's): written in `docs/passenger-decisions.md`, "Saving a file".
- F3 (a second `FileLinks`): written there too (item 2).
- F4 (no glibc): `DllNotFoundException` is caught as a missing `statx` is. Not run on musl.
- F5 (setuid and setgid): the mode is set again after the bytes — the test above (Linux).
- F6 (copies made before this fix keep their old mode): not changed. New copies are owner-only; old ones go as Local
  History's age limit takes them.
- F7 (a listener's fault ends the server too): the comment says so; left as it is, as the crash log's stack names the listener.
- F8 (`LspHub` drops an ended session without disposing its process object): older than this fix, left.
- F9 (the false comment on `File.Replace`): gone.
- F10 (a relative link resolved as text through a folder that is itself a link, with `..`): left; not tried.

Checked: the whole suite on Windows before the review (528 unit, 650 window and rule tests, 16 skipped as before) and
after it (530 unit, 650 window and rule tests; the one rule failure, a second fixed sleep in a test, removed and its rule test run again); the four touched test classes on Linux (WSL, 63 passed); the 11 new save and text tests fail against
the old code on Linux.

Not checked: macOS; musl or Alpine; symbolic links on Windows (the test returns early without Developer Mode); network
shares and FAT; the language server's end and its crash-log entry in the running app, against a real server.
