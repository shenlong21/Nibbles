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

Nothing here has been run; file and API names were read in the code. Objections first.

### What cannot be as proposed

- **The fix does not free space by itself.** Saving a logrotate file changes nothing until logrotate runs. Step 4 therefore begins
  "After logrotate has run". The file also needs `dateext`: without it, logrotate leaves the old files behind when `rotate` is lowered.
- **The check reads made-up figures** from `servers.json`; it measures no server. The picture test writes the new figures between the
  two runs, and the README and site say once: "The app in these pictures is real; the servers and figures are made up."
- **Not drivable headless:** a real login, a terminal on web01, logrotate itself, and the sudo password dialog (a window of its own,
  while a picture is of the main one). The fake server's login needs no sudo password; the words say Nibbles asks for one once a server.
- **R9 lists the themes as a part, and the strip sits under the opening.** One strip only, in the opening. The themes part is a
  short text (light and dark, follows the system, your own from a palette file) with a link up to it. To confirm at the first look.
- **CI skips `site/**`** (`ci.yml`, `paths-ignore`), so a site-only push would skip its rule tests. That line comes out of both lists.

### The sentence and the story

Sentence (R2), true of 0.1.6: "Nibbles is a small, fast editor for system administrators: scripts, a terminal, Git and your servers'
files in one window, on Windows and Linux." Its home is the README's first paragraph. Site headline: "web01 is low on disk. Fix it
from one window."

| Step | What the picture shows | Driven by |
|---|---|---|
| 1 Find | `Get-DiskReport.ps1` run with F5: web01 `/var/log` has 10.5% free | the real script and shell |
| 2 Open | Server Explorer at `/etc/logrotate.d`, `nginx` chosen, `root root 0644` | `FakeServer` |
| 3 Fix and save | `rotate 52` made 14 and `compress` added; the save refused; Save with sudo…; the chip "Saved with sudo". The film is this step | `FakeServer`, sudo `NoPassword` |
| 4 Check | the check run again under the first run: web01 ok, 0 low | the real script, new figures |
| 5 Commit | the server's file downloaded over its copy in the folder: its diff, both files ticked, a message | `ServerWork.Download` answered Replace; real Git |

The opening picture is the whole story in one window: the server's file open, the folder beside it, the check's LOW line in the terminal.

**Demo changes.** New `docs/demo/ops-scripts/web01/logrotate.d/nginx` (daily, `dateext`, `rotate 52`, no `compress`), the one home of
that text: `Demo.Server()` reads it. The server gets `/etc/logrotate.d` with a few neighbours, root-owned, `Unwritable` and `DenyWrite`.
In `servers.json` db01's free space rises, so that web01 alone is low. `Demo.Repository()` commits the demo clean; the story makes the
changes: `web01/logrotate.d/nginx` and `servers.json` (new figures and `updated`). `runbook.md` names the logrotate step.

### Pictures and film

- **One home, `site/assets/images`;** the README links there, as Passenger's does, so R4's "same ones" needs no copying.
  `docs/images` goes. The worker amends item 1 of the README part of `docs/passenger-decisions.md`, and `CONTRIBUTING.md`.
- `ReadmePictures.cs` becomes the story's scenes, `opening/`, the film and `social.png`. The problem card, Markdown, four themes and
  folding pictures go.
- **Sharp:** Avalonia.Headless 12.2 has `SetRenderScaling`. Each scene is taken at 1 and at 2; `Rig.ShotTo` gets a scale. If text or
  layout is wrong at 2, only the 1x files are made and the owner is told.
- **Sizes:** opening 1280x720 (so the strip sits higher on a laptop), story 1280x800; each as `-1280.webp`, `-2560.webp`, and
  `-phone.webp`, a 960x1200 crop of the 2x picture round the control that matters (the test knows its bounds).
- **Opening set:** `opening/<slug>-<dark|light>-<size>.webp`, slug being the palette's file name. 27 looks (Slate has no light
  variant), taken in one window by changing theme.
- **Budgets, starting values, set after the first look:** 1280 at 110 KB, 2560 at 260 KB, phone at 70 KB; `opening/` at 8 MB; the
  film's GIF at 3 MB and MP4 at 1.5 MB.
- **Loading:** only the opening in Passenger, light or dark by the system, loads at once (`<picture>`, `srcset`, `fetchpriority`).
  A theme's picture is fetched when chosen, and swapped in once decoded; if it fails, the old one stays. Story pictures are
  `loading="lazy"` with their width and height, in Passenger dark throughout.
- **Film:** `film.gif` in the README; on the site `film.mp4` in a `<video controls muted playsinline preload="none">` with step 3 as
  its poster. It never plays by itself, so it is still under reduced motion and works without JavaScript.
- `pictures.ps1` turns the tests' PNGs into WebP, GIF and MP4, checks that ffmpeg has `libwebp` and `libx264`, and checks the budgets.
- `social.png` is drawn by the picture test (as `Four_themes` drew its sheet) from the README's sentence and the opening;
  `scripts/site-social.html` goes.

### The site

- **Colours: a generated `site/themes.css`, not `themes.js`.** CSS lets the page be right with no JavaScript: `:root` is Passenger
  dark, a media query gives its light, then a rule for each `data-theme` and `data-mode`. A picker chip carries its own `data-theme`,
  so it wears its own colours. `themes.js` goes; `theme.js` (in the head) only sets the two attributes, from the kept choice.
- **Made by** `SiteThemes` in `tests/Nibbles.Tests`, through `ThemeBuilder`; `scripts/site-themes.ps1` writes the file, and a rule
  test fails when it is stale, naming the script. The site is not Core's business, so nothing goes into `src/`.
- **Brushes:** `Editor` (page), `Frame` (band), `Panel` (surface), `Text`, `Muted`, `SyntaxLink`, `Accent`, `AccentHover`,
  `AccentText`, `FieldBorder` (edges), `BorderLine` (decorative rules), `ChosenMark` (focus ring, chosen chip). All opaque.
- **AA:** the test takes every variant: words (`Text`, `Muted`, `SyntaxLink`) on page, band and surface, and `AccentText` on `Accent`
  and `AccentHover`, at 4.5; `ChosenMark` on the three grounds at 3. Where an app colour misses, `SiteThemes` moves that one with
  Core's `Colour.Legible`, never by hand. The app's palette is not touched. `styles.css` may hold no colour of its own, nor use
  `--accent` as a text colour.
- **Picker:** a `fieldset` of radio buttons (arrow keys for free), 14 names in `index.html`, wrapping on a phone, hidden until `app.js`
  shows it. A Light/Dark button beside it; on Slate it is disabled and says "Slate is dark only".
- **Counts and version:** no text says how many themes there are; the picker is the count, held against the palettes. The version
  is written once, in the download part (`data-release`), held against the first **dated** heading of `CHANGELOG.md`: that is what
  was published, while `Directory.Build.props` may be ahead. The README names no current version. The numbers' versions are marked
  `data-measured` (0.1.4, VS Code 1.150).
- **Download:** Windows then Linux in the HTML; `app.js` puts Linux first on desktop Linux, moving the elements so that Tab follows.
  Links use `releases/latest/download`. macOS is "not yet".
- **Look:** as the main session set it: left aligned, no card grid, no eyebrows, headings in JetBrains Mono, text in Inter, numbered
  steps. The tour, lightbox, tabs and comparison go. Every transition is inside `prefers-reduced-motion: no-preference`.

### The README and `docs/`

Order: name, sentence, opening picture, download links; the five steps; "Small and fast" (two lines, 0.1.4's numbers, link to how);
"What keeps your files and passwords safe"; "Not yet"; Install; links; Licence.
**Not yet:** opening a file only root can read; jump hosts, ssh-agent and `~/.ssh/config`; macOS; signed downloads.

- `docs/shortcuts.md`: the whole table, checked against `Shortcuts.cs` at the `v0.1.6` tag.
- `docs/updates.md`: how updates work.
- `docs/compare.md`: the facts table with VS Code and Notepad++, the measured table and how it was measured.

### R item to proof

`ReadmeRulesTests` keeps its rules, changed to the new home and order; `SiteRulesTests` is new, both in `tests/Nibbles.Tests`. "Seen"
means the main session looks in a browser and writes it in the Audit.

| R | Proof |
|---|---|
| R1 | Rule: README and site have the same five step headings, in order, with the same pictures. The scenes assert each state |
| R2 | Rule: the README's sentence is in the site's text, `description` and `og:description`. `social.png` seen; GitHub's text given to the owner |
| R3 | Rule: numbers sit beside their version and a link to `docs/compare.md`; Termius, WinSCP and PuTTY are not named. Each claim listed with its `CHANGELOG.md` line or `v0.1.6` file for the reviewer |
| R4 | Rule: every picture linked exists and none is unused; right size and weight (a small WebP header reader). `pictures.ps1` run; all seen |
| R5 | Rule: above the first `##`, only the name, sentence, one picture and download links (replaces "before the install") |
| R6 | Rule: five steps, each one picture and at most three lines of text; seen on GitHub's width |
| R7 | Rule: the three pages exist and are linked, every local link leads to a file, no shortcut table in the README |
| R8 | Rule: one "Not yet" list; its items checked by the reviewer |
| R9 | Rule: `main` has exactly five sections, with these ids in order |
| R10 | Rule: the 1280 and 2560 files and `sizes`; seen at 1440: the picture at 1280 CSS px, its text read |
| R11 | Rule: no drawn window in the HTML, all story pictures from the scenes, the film a file of theirs |
| R12 | Rules: `themes.css` is fresh; picker names and variants equal the palettes'; every look has its three pictures. Seen in several themes |
| R13 | Rules: one version, equal to the changelog's; no theme count in words. The order seen with Windows and Linux user agents |
| R14 | Seen at 375: page at most 6,121 px high, `scrollWidth` 375. No browser runs in the tests |
| R15 | Rule: no `src`, stylesheet, `url()`, `import` or `fetch` leads to another host; no package or build file in `site/`. Page seen with JavaScript off |
| R16 | Rules: the AA test above; no motion outside the media query; no `autoplay`. Seen: the page used by keyboard alone |

The demo's "nothing real" rule is extended to `site/`, the README and the three new pages, with GitHub's hosts allowed.

### First look (the slice before the owner's yes)

`themes.css` and its test; the demo changes; the opening scene (all 27 looks come from one loop, so the strip really works and the
weights are known) and step 3's still; `index.html` with the opening, strip and step 3 only; `styles.css`, `theme.js`, `app.js` for those.
Shown at 1440 and 375, dark and light. The README outline is given in chat. Not in it: the film, other steps, `docs/` pages.

### Open points

1. At 1440x900 the strip falls just under the fold, even with a 720-high picture. Seen at the first look: keep, or strip above picture.
2. The themes part without a strip of its own (above).
3. On a phone the opening is a crop, since a whole window cannot be read at 375.
4. Pictures come from this branch, so Dracula and other themes look different in 0.1.6 (Q5 accepts this). The site does not say so.
5. `social.png` can fall behind if the sentence changes; no test reads a picture. `pictures.ps1` must be run again then.

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
