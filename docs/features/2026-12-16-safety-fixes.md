# Safety fixes before the launch

status: building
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

- [ ] R1 Off Windows a save keeps the file's permissions: a script stays runnable, a `600` file stays `600`. (A1)
- [ ] R2 A save through a symbolic link writes the file it points to; the link stays a link. (A1)
- [ ] R3 A file that another hard link also names is written in place, so every name keeps seeing the same file (Linux and
  Windows). (A1)
- [ ] R4 A read-only file is refused at once, with nothing written and no half-second wait. (A1)
- [ ] R5 Local History's copies are readable by their owner alone, off Windows. (A1)

### Opening a file never crashes

- [ ] R6 A file with a byte order mark followed by bytes that are not that encoding is "not text" (`InvalidDataException`),
  as any other unreadable file is, for opening, reloading and the diff. (A1)

### A language server's bad message

- [ ] R7 A message from a language server that cannot be read (not JSON, or a field of the wrong kind) ends the connection
  as a server that ended does: waiting requests fail at once and the server is reported as ended. (A1)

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
