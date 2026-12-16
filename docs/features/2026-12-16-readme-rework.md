# The README, for people who have never seen Nibbles

status: approved
branch: docs/readme-rework

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-16) "i want to people know about this": the project is to be shown to people beyond the owner.
- A2 (2026-12-16) "Merged and pushed, now start the README rework": the rework as proposed the same day, which was
  pictures of the running app at the top, a short "why Nibbles" with measured numbers beside VS Code, a comparison, and
  what lets others help (`CONTRIBUTING.md`, issue templates).
- A3 (2026-12-16) On Q1: "Issues only for now": no pull requests invited yet.
- A4 (2026-12-16) On Q2: "Yes, measure and name it": VS Code is measured on this machine and named.
- A5 (2026-12-16) On Q3: "Now, install ffmpeg": a GIF in this change, ffmpeg installed for it.
- A6 (2026-12-16) On Q4: "Write them, you paste": the GitHub page's words and preview picture are written here; the owner
  sets them.
- A7 (2026-12-16) "i have downloaded the zip for ffmpeg that is in donwloads folder, rest you do": ffmpeg comes from the
  owner's own download; the rest, as the requirement says, is to be done.

## Requirement

Approved by the owner: 2026-12-16 ("rest you do", A7)

### What a visitor sees first

- [ ] R1 (A2) The README opens with one line on what Nibbles is and for whom, then a picture of the window at work (a
  PowerShell script, the terminal, a built-in theme), above the install section.
- [ ] R2 (A2) Three to five more pictures further down, each beside the feature it shows (the editor with a problem's card,
  Git, the Server Explorer, the Markdown preview, the themes).
- [ ] R3 (A2) The pictures are made by a test from a demo folder of made-up scripts (no private names, paths or servers),
  headless as `Rig.Shot` takes them, so the same command makes them again for each release; they are kept in
  `docs/images` at a fixed size, small enough for GitHub to show quickly.
- [ ] R4 (A2) A short "Why Nibbles" section: native and quick to start, made for scripts and servers rather than projects,
  nothing installed or sent without asking.
- [ ] R5 (A2, A4) Numbers measured on one machine, with the method written beside them: start to a usable window, memory with
  one script open, and the download's size, for Nibbles and VS Code.
- [ ] R6 (A2, A4) A comparison table with VS Code and Notepad++ that says only what can be checked, yes or no, with no claim of
  "better".
- [ ] R11 (A5) A GIF of 10 to 15 seconds near the top: a script opened, a problem shown and fixed, the script run in the
  terminal. Its frames are drawn headless by the same test as the pictures (no screen is recorded) and put together by
  ffmpeg, so it is made again with one command; under 3 MB.

### What is already there, brought up to date

- [ ] R7 (A2) The feature list names what 0.1.4 has (the Server Explorer, Bookmarks, Recent Files, Paste from History) and
  is cut to a line or two a feature; the literal `\n` in the Git line is gone.
- [ ] R8 (A2) Building, releasing and the code's map move below the features, or to `CONTRIBUTING.md`, so the README is
  for people who use it first.

### Helping

- [ ] R9 (A2, A3) `CONTRIBUTING.md`: issues are welcome, pull requests are not taken yet; how to report a fault well; and,
  for whoever builds it, how to build and test and where the rules are (`docs/`).
- [ ] R10 (A2, A3) Issue templates for a fault (version, system, what was done, what happened, `crash.log` if any) and for a
  wish. No pull request template while none are taken.
- [ ] R12 (A6) The GitHub page's words, in the ledger for the owner to paste: a description, topics, and a social preview
  picture (`docs/images/social.png`, 1280 by 640) made by the same test.

## Questions

- Q1 Pull requests from others now, or issues only for a while? — recommendation: both — answer: issues only for now (A3).
- Q2 Measure the VS Code installed here and name it in the README? — recommendation: yes — answer: yes (A4).
- Q3 A GIF or short video now or later? — recommendation: later, on its own — answer: now, install ffmpeg (A5).
- Q4 GitHub's description, topics, Discussions and preview picture? — recommendation: written here, pasted by the owner —
  answer: so (A6).

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
