# The README and the site, imagined again

status: approved
branch: docs/readme-and-site

## Asks

- A1 (2026-12-26) "get me the backlog, lets do the read me. Re-imagine whole readme and the web site we have made for nibbles."
- A2 (2026-12-26) "if you need anything skills of component that we can add give me the list i will add."
- A3 (2026-12-26) "0.1.6 is already released. You are in ithe main branch, create a worktree to make changes there. added both of the
  plugins for you and yes you can use ffmpeg in the downloads folder."

- A4 (2026-12-26) "Redo the Nibbles README and website from the plan in docs/features/2026-12-26-readme-and-site.md. [...] I approve
  the ledger's Requirement (R1 to R16)." With the answers under Questions, and:
  "Do the Design step in the ledger, then show me the README outline and a real first version of the site's opening and one story
  step, at desktop and phone width. Wait for my yes on the look before building the rest." "Keep the site plain HTML, CSS and
  JavaScript: no build step, and nothing loaded from another host." "No private names, paths or real servers in any picture or
  file. Use the made-up demo in docs/demo." "If a rule test no longer fits the new README, change it to hold the new rule. Do not
  just remove it." "Look at every picture, and at the site in dark, light and several themes, at 1440 and 375 wide. Run the full
  tests before the last commit." "Do not push, merge, tag or release. At the end, give me the merge and push commands, the GitHub
  description and topics to paste, and a short list of what was and was not checked."

## What is there now

Looked at 2026-12-26: the README, `site/`, and the published site at 1440 and 375 wide.

- The two tell different stories: the README opens on "small, fast, native", the site on replacing other tools.
- The site is long (6,864 px at 1440 wide, 12,242 px on a phone) and says most things three times: the tour, the two lists
  and the six cards. It has seven sections and reads as a list of features.
- The first picture is about 490 px wide on a 1280 px screenshot of the page: its text cannot be read.
- The tour is a drawing of the app in HTML, which has to be kept true by hand.
- Out of date: "15 built-in themes" (there are 14 palettes); sudo saves as "Next" (they are in 0.1.6); the version, written by
  hand in several places; the numbers, which are 0.1.4's.
- The pictures are older than the themes' new colours and the editor's changes of 2026-12-26.
- 0.1.6 was published 2026-12-26 without what `main` has had since: the terminal key's fix, the editor's fixes, and the themes'
  new colours and names (Nocturne became Dracula). Pictures taken from `main` show those.

## Requirement

Approved by the owner: 2026-12-26, R1 to R16 (A4)

### Both

- [ ] R1 One story, told by both: a server is low on disk; find it, open its file, fix it, save it safely, run the check, commit. The same demo folder, words and pictures. (A1)
- [ ] R2 One sentence says what Nibbles is and for whom, the same in the README, the site, the shared-link picture and GitHub's description. (A1)
- [ ] R3 Every claim is true of the release it is published with, and each number says how it was measured. (A1)
- [ ] R4 The pictures and the film are made again in today's look, by `scripts/pictures.ps1`, and the site takes the same ones. (A1)

### The README

- [ ] R5 The first screen holds the sentence, one large picture and the download links; nothing else. (A1)
- [ ] R6 Then the story in four or five short steps, each a picture and at most three lines. (A1)
- [ ] R7 The long shortcut table, the update details and the full comparison move to pages under `docs/`, linked. (A1)
- [ ] R8 What it does not do yet is said plainly, in one short list. (A1)

### The site

- [ ] R9 Five parts: the opening, the story, what keeps your files and passwords safe, the themes, the download. (A1)
- [ ] R10 The opening picture is wide enough for its text to be read at 1440. (A1)
- [ ] R11 The story uses real pictures and film of the app, not a drawing of it. (A1)
- [ ] R12 A picker of all the built-in themes recolours the whole page and changes the picture, from the app's own palettes. (A1)
- [ ] R13 The download names the visitor's system first; the version and theme count have one home, held by a rule test. (A1)
- [ ] R14 On a phone it is no longer than half of today's, with no sideways scroll. (A1)
- [ ] R15 Still plain HTML, CSS and JavaScript with no build step, and nothing asked of another host. (A1)
- [ ] R16 It works by keyboard, holds AA contrast in every theme offered, and stays still when the system asks for less motion. (A1)

## Questions

- Q1 The direction: one story told by both, and the site wearing the app's themes? — recommendation: yes — answer: yes (A4): "a server is low on disk; find it, open the file, fix it, save it safely, run the check, commit. The site wears the app's themes."
- Q2 Written for 0.1.6, and merged when it is published? — recommendation: yes; sudo saves are half the story — answer: write it for 0.1.6, which is published (A3, A4)
- Q3 Measure 0.1.6 and VS Code again? It opens real windows on the owner's screen. — recommendation: yes, run by the owner — answer: yes (A4); the owner runs `scripts/measure.ps1`. Until the results come, the old numbers stay, labelled 0.1.4
- Q4 Name the other tools (Termius, WinSCP, PuTTY)? — recommendation: no; keep the facts table with VS Code and Notepad++, in `docs/` — answer: do not name them; the facts table moves to `docs/` (A4)
- Q5 Pictures and theme names from `main`, or from 0.1.6? — recommendation: `main`, with no words about its unreleased fixes — answer: from this branch (A4); its unreleased work (terminal key fix, editor fixes, new theme colours) is not described as part of 0.1.6; claims are checked against `CHANGELOG.md` and the `v0.1.6` tag

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
