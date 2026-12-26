# Terminal Links

status: waiting
branch: feature/terminal-links

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-16) "merged, lets go next in the line": the short list's item 6 (`passenger-features.md`), "Terminal links",
  whose row reads "Links in the terminal: a file at a line opens in the editor, a folder in the file manager, an address
  in the browser". The audit of 2026-12-08 has it too: "Clicking a link in the terminal does nothing".
- A2 (2026-12-17) Asked Q1 to Q4, the owner answered Q2 and Q3 as recommended, and of Q1: "we are going to complete the
  connections and server explorer ones,". Q1 and Q4 wait; this feature waits behind the Server Explorer's next items.
- A3 (2026-12-26) "put the 3 and 4 in the backlog too.", the third being this feature: it waits until the owner says so.

## Requirement

Approved by the owner: not yet

How Passenger does it (`c0791cbc3`, `MainWindow.Links.cs`, `ToolWindows/ConsoleLinks.cs`, `Terminal/TerminalView.cs`):
- Web addresses and stack frames are drawn as links and open on a click; a click that drags selects instead.
- File paths are drawn as plain text, underlined faintly under the pointer, and as links while Ctrl is held. Ctrl+click
  opens either kind.
- A relative path is looked for under the folder the shell said it is in (OSC 7), then the open folder. The disk is asked
  off the window's thread, never while a line is drawn.
- A program's own link (OSC 8) opens a web address in the browser, and a file address on this machine as its file or
  folder. An address naming another host, a share or a device is never a link.
- Lines longer than 4096 characters have no links.

What Nibbles has: the terminal keeps the address a program linked each cell to (`Cells.LinkOf`, OSC 8) and the shell's
folder (OSC 7), but it draws no link and nothing hears a click.

- [ ] R1 (A1) A web address (`http`, `https`) in the terminal's text is drawn as a link and opens in the browser by the
  gesture Q1 settles; a drag that starts on it selects as before.
- [ ] R2 (A1) A file path with a line, and a column where one is written, opens that file in the editor at that place:
  `path:12`, `path:12:5`, `path(12,5)`, and the error formats Q2 names. A path without a line opens the file at its top.
  A relative path is looked for under the shell's folder (OSC 7), then the open folder.
- [ ] R3 (A1) A folder's path opens it in the file manager.
- [ ] R4 (A1) A program's own link (OSC 8) is drawn as a link over the text it covers: a web address opens in the browser,
  and a `file:` address on this machine opens its file or folder as R2 and R3 do. An address to another host, a share
  (`\\server`) or a device is never a link.
- [ ] R5 (A1) Drawing never touches the disk or the network: whether a path is a file, a folder or nothing is asked off
  the window's thread, once a line, and kept. A line longer than 4096 characters has no links. A path that turns out to be
  missing when clicked says so in the status bar.
- [ ] R6 (A1) In a terminal logged in to a server (Connections), a path names a file on that server, never this machine's:
  it is handled as Q3 settles. Web addresses are links there as anywhere.
- [ ] R7 (A1) The link under the pointer is underlined and the pointer becomes a hand; the tip says how to open it
  (`Tips`). The colours are the theme's (a brush from `ThemeBuilder`), in light and dark.
- [ ] R8 (A1) Window tests for each kind of link and each gesture, a rule test where a fault could come again, and
  pictures of a terminal with links in light and Passenger dark, looked at beside the reference.

## Questions

- Q1 The gesture — recommendation: Ctrl+click opens every kind of link, as VS Code's terminal does (the working agreement:
  keys follow VS Code), and a plain click selects and places as it does today. Passenger opens web addresses on a plain
  click; that difference goes in `docs/passenger-decisions.md` with its reason (one gesture for every link, and a click in
  a terminal never opens anything by surprise). — answer:
- Q2 Which error lines are links — recommendation: those of the shells and languages Nibbles runs (`Languages.cs`), each
  named once in Core:
  - PowerShell's `At C:\path\script.ps1:12 char:5`;
  - Python's `File "path.py", line 12`;
  - Node's `at fn (path.js:12:5)`;
  - bash's `path.sh: line 12:`;
  - and the general `path:12:5` and `path(12,5)`, which compilers and linters write.
  No .NET stack frames: Nibbles is not a .NET IDE. — answer: as recommended (owner, 2026-12-17)
- Q3 Paths in a terminal logged in to a server — recommendation: not links for now; opening one on this machine would
  open the wrong file. Later, with the Server Explorer, a Ctrl+click could open it through that connection's session.
  — answer: as recommended (owner, 2026-12-17)
- Q4 Where a path without a known folder is looked for — recommendation: the shell's folder from OSC 7 where the shell
  sends it (Nibbles' shell integration sets it up for PowerShell and bash), else the folder the terminal started in, then
  the open folder. Never anywhere else. — answer:

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
