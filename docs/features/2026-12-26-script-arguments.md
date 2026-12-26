# Arguments for local scripts

status: approved
branch: feature/script-arguments

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-26) "in one of the features, i made i feature for passing arguments to script in remote scripts, how much effort
  will be required to do the same for the local scripts"
- A2 (2026-12-26) "Write the ledger. Uses the defaults above; no code until you approve it". The defaults, as put to the owner:
  arguments last while the window is open, as the remote ones do; they apply only when the whole file runs, not a selection; the
  parts local and remote share move out of `ServerScripts`, one code for both; PowerShell keeps `-File`, the line split into words.
- A3 (2026-12-26) "Approve both. Starts the design with one switch for both and the exit code fix as R12"

## Requirement

Approved by the owner: 2026-12-26 ("Approve both", A3)

What is there now: a server's script has its arguments ([Server scripts](2026-12-18-server-scripts.md), R7). A local script
(`.ps1`, `.sh`, `.bash`) runs with none, through `TerminalsController.Run`, `TerminalPanel.Run` and `Shells.Run`, each run in a new
shell started in the open folder.

- [ ] R1 (A1) The path bar's Set Arguments button and the palette's Set Script Arguments work for a local script in front, with
  the same one-line dialog: it opens with the arguments set now, all selected, and an empty line clears them. A file that is
  not run has neither.
- [ ] R2 (A1) While arguments are set, the notice over the editor says "Runs with arguments: …" with Clear, as for a server's script.
- [ ] R3 (A1, A2) Every run of the whole file passes them: F5, Run Script in the menus and the palette, the gutter's Run. A
  selection runs without them.
- [ ] R4 (A2) They are kept for each file while the window is open, closing and reopening its tab included, and are gone after a
  restart. Two files never share them.
- [ ] R5 (A1) A file, or a folder above it, renamed or moved in the Explorer keeps its arguments; one deleted there loses them.
- [ ] R6 (A1, A2) PowerShell: the line is split into words, quotes keeping a word whole and an empty one (`""`) kept, and each is
  passed after `-File`. `-Name "John Smith" -Force` works. Nothing is evaluated: `$env:USERNAME` arrives as those letters, and
  `a,b` as one text, not a list. An unclosed quote is refused under the box.
- [ ] R7 (A1) Bash: the line is read by the shell, as on a server: `$HOME` and `*` expand, `"b c"` is one word. What a server's
  line is refused for (an unclosed quote, a `#`, …) is refused here with the same words.
- [ ] R8 (A1) The script's own path is still never read as code, whatever characters it or the arguments hold.
- [ ] R9 (A2) Local and remote use one code for keeping, asking, showing and clearing arguments. A server's script behaves as it
  did, and its tests pass with what they check unchanged.
- [ ] R10 (A1, A3) One switch in Settings, Script arguments, on by default, for local scripts and a server's. Off, at once: no
  button, command, menu item or notice, and scripts run without arguments. (Q1)
- [ ] R11 (A1) Unit tests run the real shells with arguments (PowerShell, bash); window tests cover R1 to R5 and R10, off as well as
  on; pictures of the button and the notice in light and Passenger dark are looked at.
- [ ] R12 (A3) A local bash run ends with the exit code its script returned, with or without arguments; a test runs a script that
  exits with 3 and reads 3.

Not in it: arguments kept after a restart, several saved sets for one script, environment variables, choosing the folder a
script runs in.

## Questions

- Q1 Does the switch cover a server's scripts too? — recommendation: yes. It is one feature with one code, and a switch for only half
  of it would be hard to explain. It is on by default, so nothing changes until it is turned off. — answer: as recommended (owner, 2026-12-26)
- Q2 A fault found while reading: a local bash run always ends with "[finished with exit code 0]", whatever the script returned,
  because `Shells.Run` prints an empty line before it reads the code. Fix it here? — recommendation: yes, as R12 with a test. R7
  changes that same line, and a wrong argument is just when the code matters. — answer: as recommended, R12 (owner, 2026-12-26)

## Design

(architect)

What was tried or read for this ledger, for the design to start from:

- `-File` was tried in PowerShell 7 and Windows PowerShell: a quoted word, a switch and an empty word arrive as they should;
  `$env:USERNAME` and `a,b` arrive as text (R6).
- `-Command` would evaluate them, but the path and the line would then be code to quote, against R8.
- Bash was tried with the line placed after `bash "$1"` in the text of `-c`: words, quotes and `*` are read as they should be,
  and the path stays an argument of its own.
- `RemoteRun.CheckArguments` already holds the refusals of R7. R6 needs a splitter of its own.
- A new folder in `Nibbles.App` must have a feature of its name (`FeatureRulesTests`).
- `IExplorerHost.Moved` and `Removed` already tell the bookmarks and recent files what R5 needs. Paths are compared through `Paths`.

## Plan

(main session, after the design)

## Review

(reviewer)

## Audit
