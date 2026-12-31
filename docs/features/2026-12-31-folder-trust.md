# Trusting a folder

status: approved
path: full
branch: feature/folder-trust

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-28) "I write group 1's ledger for your approval, leaving folder trust for last": of the known faults, this one is last
  ([the group before it](2026-12-28-programs-and-secrets.md), A3).
- A2 (2026-12-31) "write the trust ledger", to: "Me look how Passenger does trust, then write ledger for your OK, no code yet?"
- A3 (2026-12-31) "Approve all six": the six questions as recommended, and with them the requirement; the design is next, no code yet.

## Requirement

Approved by the owner: 2026-12-31 ("Approve all six"), with the recommendations as the answers

The recommendations below are the answers. What is behind each item is
in the local audit (`reference/`), as the working agreement asks.

**What waits for trust**

- [ ] R1 Until a folder is trusted, Nibbles starts no Git command in it: not as it opens, not as its files change, not from a command (A1) (Q1)
- [ ] R2 Until a folder is trusted, no language server is started for it (A1) (Q2)
- [ ] R3 Reading, editing, saving, searching, the Explorer, earlier versions of files and servers over ssh work the same, trusted or not (A1)
- [ ] R4 A rule test fails where Git or a language server can be started for a folder without asking whether it is trusted (A1)

**The question**

- [ ] R5 A folder not yet answered for asks once, in a dialog that names it and says what trusting lets run: Trust, Trust Parent Folder, Open Without Trusting (A1) (Q3)
- [ ] R6 It is asked when it first matters: as a folder in a Git repository opens, or as a language server would first start. A folder of plain text files asks nothing (A1)
- [ ] R7 Enter answers nothing. Escape, or closing the dialog, leaves the folder untrusted, and it is asked again at its next open (A1)
- [ ] R8 Trust takes in every folder below. Where the folder is inside a Git repository it is the whole repository that is trusted, and the dialog says so (A1)
- [ ] R9 Trust Parent Folder is not offered where the parent is a whole disk, the home folder or a folder that holds it (A1)

**After the answer**

- [ ] R10 Trusting starts what waited, at once and with no restart, in every window on that folder (A1)
- [ ] R11 In an untrusted folder Source Control says why it is empty and has a button to trust; so does the notice over a file whose language server waits (A1)
- [ ] R12 Both answers are kept from one run to the next. A list that cannot be read trusts nothing, and is not written over (A1)
- [ ] R13 Settings lists the trusted folders and those answered with a no, and takes either back. Trust taken back ends that folder's language servers and running Git commands (A1)
- [ ] R14 Two paths to one folder (a link, another case on Windows) are one folder; a link inside a trusted folder does not make the place it leads to trusted when that is opened (A1)
- [ ] R15 The feature has one switch in Settings, on by default, whose words say that with it off every folder is trusted (A1) (Q6)
- [ ] R16 Each item has a test that fails without it, and the whole suite passes on Windows and on Linux (A1)

**What it does not promise.** What the person starts themselves is theirs: a terminal and whatever its shell runs, and a script they
run (Q4). Trust is about what Nibbles starts unasked.

## Questions

- Q1 Git in an untrusted folder: none at all, or a guarded one as Passenger has (status and diffs shown, with the repository's own
  programs held back)? — recommendation: none at all. Passenger's guard is a list of every Git setting that can name a program, over 300
  lines, and must be kept up with each Git version; one missed is a hole. Without it: no changes, branch or marks beside lines
  until the folder is trusted. — answer: as recommended (owner, 2026-12-31)
- Q2 Language servers in an untrusted folder: none, or as today? — recommendation: none. What each of the four takes from a folder has not
  been tested, and a later server (C#, Java) does run a project's code. Colours stay; completion, hover and problems wait. — answer: as recommended (owner, 2026-12-31)
- Q3 The question as a dialog, or as a banner that can be left? — recommendation: a dialog, as Passenger's. The answer decides what the window
  shows, and a banner sits over a file, which a folder just opened may not have. — answer: as recommended (owner, 2026-12-31)
- Q4 Running a script from an untrusted folder: let it run, or ask for trust first? — recommendation: let it run. The person chose that
  file and pressed Run; asking there too teaches them to click Trust. — answer: as recommended (owner, 2026-12-31)
- Q5 Folders already used, and clones made with Nibbles: trusted, or asked once like any other? — recommendation: asked once. Having opened a
  folder before is not having trusted it, and a fresh clone is the very case this is for. After the update that is one question for
  each repository; Trust Parent Folder answers for all of them kept in one place. — answer: as recommended (owner, 2026-12-31)
- Q6 A switch that turns this off, as the rule for features has it, though it guards? — recommendation: yes, with the plain words of R15.
  Someone who opens only their own work can then be left alone. — answer: as recommended (owner, 2026-12-31)

## How Passenger does it

Read at `ee4c5b4af` (`Core/WorkspaceTrust.cs`, `App/WorkspaceTrustDialog.cs`, `Vcs/UntrustedGit.cs`, `Settings/TrustedFoldersTable.cs`):

- One answer a folder, taking in all below it; a folder in a repository is answered for by the repository's top, which Passenger
  finds by reading the disk, not by asking Git. The home folder and a disk's root are never taken for one.
- The dialog has the three answers of R5. No key gives trust. A no is kept too, and the nearest answer holds.
- A guarded Git runs in an untrusted folder, and reaches no remote (Q1).
- Settings lists the folders and takes one back.

Not taken: the trust a solution lends to projects beside it, the rules for agents, and the guarded Git if Q1 is answered as recommended. The
choices go in `docs/passenger-decisions.md` once answered.

## Design

## Plan

## Crash check

## Review

## Audit
