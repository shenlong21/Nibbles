# The README and the site, imagined again

status: done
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
- A5 (2026-12-26) "Approved, build it" (the first look and the README's outline, as shown).
- A6 (2026-12-26) The owner's measurement, by `scripts/measure.ps1`: "Nibbles 0.1.6 | 0.6 s | 159 MB | 1", "VS Code 1.151.1 | 1.3 s |
  1,419 MB | 11". The numbers written are these, no longer 0.1.4's. (Installers, asked of the servers the same day: 93.2 and 249.7 MiB.)
- A7 (2026-12-26, after the first round was merged) "the site only have one story, previous ones was having some good content that we
  can keep. Like the version number in the header. this attached ss, also this where ssh connect, sftp tree, drag and drop are shown
  or this core capabilites ones, not the both as they are redundent. the next up and the latest ones was good there. in the
  current, the themes ones is good, but that shows too much emphasis on themes, keep it a little down. Also can you make something
  like the things that comes up here: https://winc.si/ or similar just the inspiration?" (With four pictures of the site of 0.1.5:
  the opening, the four-tab demo, Core Capabilities, and the latest release beside the roadmap.)
- A8 (2026-12-26) "i am saying with the things i told you, we can show more in our site, keeping things subtle."
- A9 (2026-12-26, of the second round's first version) "the previous one;s heading and content showing was better, your story is better, with
  the text coming animation is better. can you combine those both?" (Taken as: the 0.1.5 site's heading and way of showing its content, with
  the story's tabs and the typed headings.)
- A10 (2026-12-26) "skip for phone at this moment, focus on desktop only. the new ones dont seems to have a life. keep the overall
  structue as the previous ones (the ones that is hosted as of now) and redract the repeating ones. Keep your header in that and the
  animating text with this story."
- A11 (2026-12-26) "remove the screenshots in the hosted with the themes ones that you have built" and "Keep the story as "Open, fix, run""
  (Taken as: the themes part stands where the screenshots stood, and the story has those three steps.)
- A12 (2026-12-26) "do the first three, yes, having only text in the card kills it, you can take inspiration from these SS" (With two pictures of
  another editor's site: its measured numbers drawn, and its cards each with a small piece of the app. The first three: the story starts with
  the low disk, its empty room is filled, and the themes show another view of the app than the opening.)
- A13 (2026-12-26) "good work with the capabilites ones. i think we can elaborate a bit the open fix and run part."
- A14 (2026-12-26) "the header, the one you created (not sticky) get that. the main page top ones, lets do something of it too." Then: "reimagine that
  screen, the initial ones that you are doing right now." Then: "the image is too big the animation is good" (So the whole window fits the first screen.)
- A15 (2026-12-26) "Approved, finish it" (R17 to R29, as shown), with "phone stays for later". Then: "one more thing, add some icons in the header".
- A16 (2026-12-26) "after this, take a look at readme too,"
- A17 (2026-12-26) "get me a good ss for social png in github" Then, asked whether the site's shared link takes the same picture: "Yes, use it"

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

- [x] R1 One story, told by both: a server is low on disk; find it, open its file, fix it, save it safely, run the check, commit. The same demo folder, words and pictures. (A1) — evidence: `ReadmeRulesTests` holds the same five headings, order and pictures in both; every step's picture seen
- [x] R2 One sentence says what Nibbles is and for whom, the same in the README, the site, the shared-link picture and GitHub's description. (A1) — evidence: the README's sentence held whole to the site's descriptions, and up to its colon to its first line, by rule; `social.png` seen; GitHub's description handed to the owner with it
- [x] R3 Every claim is true of the release it is published with, and each number says how it was measured. (A1) — evidence: reviewed against the v0.1.6 tag, findings 2, 3 and 5 mended; the page says its themes are the next version's; numbers are the owner's (A6), held beside their versions by rule. `docs/compare.md`'s Notepad++ plugin and licence rows were not checked again; the second round's claims reviewed against the tag too, its findings 1 to 4 and 7 mended
- [x] R4 The pictures and the film are made again in today's look, by `scripts/pictures.ps1`, and the site takes the same ones. (A1) — evidence: `scripts/pictures.ps1` ran to the end, 8 of 8 scenes; README and site use the one folder, `site/assets/images`, held by rule

### The README

- [x] R5 The first screen holds the sentence, one large picture and the download links; nothing else. (A1) — evidence: `The_first_screen_is_the_name_the_sentence_a_picture_and_the_downloads`
- [x] R6 Then the story in four or five short steps, each a picture and at most three lines. (A1) — evidence: `The_story_is_five_short_steps_with_a_picture_each`
- [x] R7 The long shortcut table, the update details and the full comparison move to pages under `docs/`, linked. (A1) — evidence: `docs/shortcuts.md`, `updates.md`, `compare.md`, linked by rule; `Every_shortcut_of_the_app_is_on_the_shortcuts_page`, shown to fail with a row taken out
- [x] R8 What it does not do yet is said plainly, in one short list. (A1) — evidence: one 'Not yet' of four lines, held by rule

### The site

- [x] R9 Five parts: the opening, the story, what keeps your files and passwords safe, the themes, the download. (A1) — evidence: `SiteRulesTests`: exactly the five sections
- [x] R10 The opening picture is wide enough for its text to be read at 1440. (A1) — evidence: 1280 and 2560 wide pictures by rule; read in the browser at 1440
- [x] R11 The story uses real pictures and film of the app, not a drawing of it. (A1) — evidence: no drawn window by rule; the pictures and the film are the app's own scenes
- [x] R12 A picker of all the built-in themes recolours the whole page and changes the picture, from the app's own palettes. (A1) — evidence: swatches held to the palettes by rule; all 14 chosen in the browser, each recoloured the page and brought its picture; a failed picture keeps the old one
- [x] R13 The download names the visitor's system first; the version and theme count have one home, held by a rule test. (A1) — evidence: Linux first seen with a faked user agent; the version held to CHANGELOG.md and no theme count written, by rule
- [x] R14 On a phone it is no longer than half of today's, with no sideways scroll. (A1) — evidence: 6,102 px at 375 wide (limit 6,121), no sideways scroll at 375 or 320
- [x] R15 Still plain HTML, CSS and JavaScript with no build step, and nothing asked of another host. (A1) — evidence: `SiteRulesTests`: nothing from another host, no build file; the page read with scripts off keeps its downloads and follows the system's light and dark
- [x] R16 It works by keyboard, holds AA contrast in every theme offered, and stays still when the system asks for less motion. (A1) — evidence: arrow keys and the focus ring seen in the browser; AA in all 27 looks and motion only under no-preference, by rule

### The site, second round (A7)

Approved by the owner: 2026-12-26, R17 to R29 (A15), on the look as built; R30 asked with it. The second round is for the desktop: a phone's
layout waits for the owner's word (A10, A15), so R14's length no longer holds. R17 and R18 change R9's five parts, and R21 may change R14's length.

- [x] R17 The site says all that Nibbles does, in one part of six cards; the four-tab demo does not come back beside it. (A7) — evidence: `SiteRulesTests.Every_card_shows_its_point` (six cards in `does`), `The_page_has_its_parts_in_order`; no four-tab demo
- [x] ~~R18 The low disk story stays, folded into its five steps as tabs, so that it is one part among others. (A7)~~ — dropped: owner, 2026-12-26, A11 (three steps, R25)
- [x] R19 The version is in the header, held to CHANGELOG.md with the download's. (A7) — evidence: `Every_version_is_the_released_one_and_no_theme_count_is_written`: the header, the download and the newest release
- [x] R20 The newest release and what comes next stand side by side; what is on main and in no release is only under next. (A7) — evidence: seen in the browser; the roadmap read against `docs/STATUS.md`, the release against CHANGELOG.md's 0.1.6
- [x] R21 The themes come near the end and take less room; choosing one still recolours the page. (A7) — evidence: the parts' order by rule; all 27 looks chosen in the browser, each recoloured the page
- [x] R22 Parts come up as they are reached, in Nibbles' own way (its terminal's caret types and prints them), taken from winc.si as an idea only. Nothing is hidden without JavaScript or with less motion, and nothing jumps. (A7) — evidence: seen: headings typed, cards printed as reached; read whole with the scripts taken out, and with less motion nothing runs (0 animations)
- [x] ~~R23 The heading, its place beside the window, the labels, the cards and the roadmap look as the 0.1.5 site had them; the window beside the heading can be read. R10's wide picture moves to the themes. (A9)~~ — dropped: owner, 2026-12-26, A14: the heading stands over the window (R29). The labels, cards and roadmap kept 0.1.5's look
- [x] R24 The page has the hosted site's structure and look, and says each thing once: the four-tab demo, the workflow comparison, the comparison table and the screenshots are gone. The phone waits. (A10) — evidence: the parts' order by rule; seen at 1440 and 1865 wide
- [x] R25 The story is a working window of three steps, Open, Fix and Run, that a visitor can click through; themes stand where the screenshots stood. This replaces R18's five tabs. (A10, A11) — evidence: `The_story_is_three_steps_of_three_moments`, which also holds the drawn file to the demo's own
- [x] R26 Each capability, security and speed card shows its point with a small drawn piece of the app or its measure, to scale, in our own look; the measured numbers have a part of their own, once. The story opens on the low disk. The themes' window shows Source Control. (A12) — evidence: `Every_card_shows_its_point`, `The_measured_numbers_stand_beside_their_versions`; the drawings seen in dark and light
- [x] R27 Open, Fix and Run each show three moments of the job (find, browse, read; edit, save as root, test; the next day, the check, the commit). They play by themselves until the visitor takes over, with a Pause, and each can be opened by a click. (A13) — evidence: `The_story_is_three_steps_of_three_moments`; played through by itself in the browser, all nine moments, and taken over by a click
- [x] R28 The header is the first round's: plain and not sticky, with the version beside the name. (A14, A6) — evidence: seen in the browser; the version in the header by rule
- [x] R29 The first screen is one centred heading over one wide window. Four tools (editor, terminal, Git, SFTP) lie about and become that window; then the heading's words show in turn, or by a click, what they name, in the real app and the chosen theme. (A14) — evidence: `The_opening_shows_the_app_at_each_thing_its_heading_names`; the four windows, the turn of the words and a click seen, the window whole at 1440x900 and 1865x958
- [x] R30 The header's links have icons, in the theme's own colour, beside their words. (A15) — evidence: seen in dark and light, drawn in the text's own colour (`currentColor`)
- [x] R31 The README also says, in one short list above the story, the six things the site's cards say Nibbles does, and gives the measured numbers in a small table. (A16) — evidence: `README.md`, "What it does" and "Small and fast"; `What_it_does_is_one_short_list_above_the_story`; the owner saw it rendered and said "Yes, keep it" (2026-12-26)
- [x] R32 The picture a shared link shows has the logo, the name, the heading and a whole window, readable at a card's size. It says who Nibbles is for in short, in place of R2's whole sentence. (A17) — evidence: `The_social_picture` draws it, `social.png` seen; the heading by `A_shared_link_shows_the_sites_heading`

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

The first look (A5) settled the open points: the strip stands on top of the picture; the themes part is a short text that links up
to it; a phone's picture is of a real narrow window, not a crop; the opening has the coloured script in front and web01's file in
the tab beside it, since a logrotate file has no colours. Where this Plan and the Design differ, the Plan holds.

**Names every group uses.** Step headings: "Find the low disk", "Open its file on the server", "Fix it, and save it safely", "Run
the check again", "Commit the change". Pictures in `site/assets/images`: `opening/<slug>-<dark|light>-{1x,2x,phone}.webp` and
`{find,open,save,check,commit}-{1x,2x,phone}.webp` (a step's window is 920x560; its phone picture 640x560 units); `film.gif`,
`film.mp4`; `social.png` (1280x640). The README shows `opening/passenger-dark-2x.webp`, the four stills at `-2x`, and `film.gif` as step 3.

- **Group 1, pictures:** `tests/Nibbles.Tests/Window/{ReadmePictures,Demo,Film,Rig}.cs`, `scripts/pictures.ps1`,
  `docs/demo/ops-scripts/**`, `site/assets/images/**`; takes away `docs/images/**`, `scripts/site-social.html` and the site's old pictures.
  The only group that builds or runs `dotnet` while the others write.
- **Group 2, the site:** `site/{index.html,styles.css,app.js,theme.js,README.md}`.
- **Group 3, the README and `docs/`:** `README.md`, `CONTRIBUTING.md`, `docs/{shortcuts,updates,compare,passenger-decisions}.md`,
  `.github/workflows/ci.yml` (its `paths-ignore` of `site/**`).
- **Group 4, the rules, after the other three:** `tests/Nibbles.Tests/{ReadmeRulesTests,SiteRulesTests}.cs`, as the table above says.
- **Main session:** the ledger, `docs/STATUS.md`, the critique, the browser checks, the commits.

## Review

Reviewed 2026-12-26: `95b9d07..47c464b` and the uncommitted work. **Verdict: pass with findings. 1 to 3 are to be mended before the merge.**

**Tests**, run by the main session, read from `artifacts/full-tests.log` (Release, exit 0): unit 785 passed, 10 skipped; window and
rule 961 passed, 49 skipped; 0 failed. The picture scenes are among the skipped, as they should be.

### Findings

1. **A new rule test fails in a checkout with CRLF, so on CI's Windows runner.** `ReadmeRulesTests.cs:255` finds "\n## " in the
   README with LF ends, then cuts the README as it is on disk by that number. With CRLF the cut falls 5 letters short and the
   download line no longer matches. It passes today only because the file here is LF; `.gitattributes` is `text=auto` and Git for
   Windows checks out CRLF. Shown by running the same cut and pattern on both forms. Mend: `Readme` through `Read(...)`, which gives LF.
2. **The site promises a backup where 0.1.6 makes none** (R3). `site/index.html:136`: "a folder you may not write ... it writes in place
   with a backup beside it". In that very case `SafeSave.MakeBackupAsync` returns null and the outcome is `NoBackup`. The
   0.1.4 changelog has the same mistake. `README.md:51` leaves the folder out, but says "with a backup beside it" without limit.
   Also, "does not leave a file cut short" is held by the swap; a link lost during a write in place can leave a file half new, which
   is what the backup is for. Mend both: the swap is never cut short; in place there is a backup where the folder may be written.
3. **"Each theme brings its own colours, corners, fonts and layout, and can follow your system's light and dark"** is not true
   (`site/index.html:160`; R3). Slate has no light variant, as the picker on the same page says. Passenger, Dracula and High Contrast
   name no fonts or layout; Harbour and Saffron no layout. In 0.1.6 Dracula, Nightjar, Nocturne and Slate are dark only. Mend: "A
   theme can bring its own ...; most have a light and a dark side".
4. **The picker offers looks the 0.1.6 download does not have:** Dracula light and Nightjar light; and 0.1.6's Nocturne is missing.
   Q5 accepts pictures from this branch, but Q5 also says the new colours are not told as 0.1.6's, and the page says "Try its themes"
   beside "Version 0.1.6". For the owner: accept it, or say on the page that the pictures are of the next version.
5. **"Not yet" is too wide on SSH** (`README.md:63`). A connection's terminal runs the system's ssh (`Ssh.Arguments`, no `-F`), which reads
   `~/.ssh/config`, jump hosts included. The Server Explorer (SSH.NET) reads none of it. Mend: "in the Server Explorer".
6. **Nothing holds `docs/shortcuts.md` to `Shortcuts.cs`.** The table is right for 0.1.6, but is a second home for some 80 keys and will
   fall behind. A rule test: every key in `Shortcuts` is in the page.
7. Small:
   - `site/index.html:63-64`: the opening's phone sources have no width and height (the story's have), so on a phone the
     page is laid out for 1280x720 and jumps when the 1280x1400 picture comes. `app.js` makes its phone source the same way.
   - `site/index.html:99`: "It asks for the password once per server" lacks the README's "where sudo wants a password". It is
     also held only until that server's last page and file close.
   - `SiteThemes.cs:66`: `rule` is written for every look, and `styles.css` never uses it.
   - `ReadmePictures.cs:39`: `Look`'s summary stands over the field `before`, which has two.
   - `ReadmeRulesTests.cs`, `Pictures_have_their_fixed_size_and_stay_small`: says its weights are those `pictures.ps1` holds; the
     script holds no weight for a single opening picture.

### Mended, by the main session

1 to 3, 5 and 6 as the review says, each small one of 7 too. 4: the themes part of the page now says its themes are the next
version's, and that today's release differs. The 0.1.4 changelog's line on the backup is left as it was published.

### R items

| R | Does its evidence hold |
|---|---|
| R1 | Yes: same steps, headings and pictures by rule; the scenes assert their states |
| R2 | Yes for the README, the site and `social.png` (seen). GitHub's description is still to be given to the owner |
| R3 | **No**, until 2 and 3 are mended (and 4 answered). The numbers are A6's, each beside its version |
| R4 | Yes: linked, sized and weighed by rule. The script was not run by the reviewer |
| R5 | The README does; its rule does not hold on Windows' CRLF (1) |
| R6, R7 | Yes. GitHub's own rendering not seen |
| R8 | One short list, yes; one line of it is too wide (5) |
| R9, R11, R13 | Yes by rule. The Linux-first order was read in `app.js`, not seen |
| R10 | The rule holds and the picture's text is readable; not seen in a browser at 1440 |
| R12 | Yes by rule; the recolouring was read, not seen |
| R14 | **No evidence yet**: needs the main session's measure at 375 (at most 6,121 px, no sideways scroll) |
| R15 | Yes by rule; the page without JavaScript not seen |
| R16 | Contrast and stillness yes by rule; use by keyboard alone not seen |

### Checked with nothing found

- True of `v0.1.6`: the update check and what it sends, SHA-256, install on close; sudo's password in memory; saves read back, with sudo
  too; where passwords are kept; Local History owner-only (by file mode on Linux; on Windows by the profile folder's own rights);
  each row of the shortcuts table against `Shortcuts.cs`. No unreleased fix is told in words.
- Privacy: no private name or path in the text files changed or in the site; the WebP files hold only their image chunk, the PNG no text,
  the GIF only its loop mark, the MP4 only the encoder's name and options. The commits use the no-reply address.
- No live reference to a deleted file (one line of history in `passenger-decisions.md`). `ci.yml`: the change is right, so the site's rules
  now run on a site-only push; `pages.yml` still publishes without waiting for them, as before.
- The old README rules are all kept or made stricter.

### Not checked

- The page in a browser; the pictures by the script; Linux. Of the 27 looks, three pictures were opened (Passenger dark, Passenger
  light on a phone, Moss light), with the five steps at 2x, two phone steps, `social.png` and the film from its 5th second.
- `docs/compare.md`, not confirmed (no web): the plugin names NppLspClient, NppExec and NppFTP and what they do, Notepad++'s Git and
  Markdown plugins, the licence row, and both installer sizes, which rest on A6.

## Review, second round

Reviewed 2026-12-26: the uncommitted work over `f049ce5`, R17 to R30. **Verdict: pass with findings. 1 to 5 are to be mended before the
commit.** R3 is unticked until 1 to 4 are. Build, tests and pictures were not run here, as asked: the main session has their counts.

### Findings

1. **The story's fix does not work as told** (`site/index.html:241`, `:252`, `:256`). With `dateext`, logrotate counts only the old files that
   have the `compress` ending, so the 52 plain ones stay for good. Run with logrotate 3.21 in a temporary folder: 52 old files, `rotate 14` and
   `compress` leave 53, not 14, and no room is made. `rotate 14` alone leaves 14; so does `compress` once the old files are
   gzipped. Mend: gzip the old files once in web01's terminal (a moment of Fix), or leave `compress` out. The README's step 4 has the same fault (A16).
2. **Language servers are promised more than they do** (`:385`). The installed JSON server names no `definitionProvider` and no
   `renameProvider`, so F12 and F2 do nothing in JSON. Mend: say JSON has problems, hover, completion and formatting.
3. **"With saved arguments" is not 0.1.6's** (`:371`). They are for a server's script only, and kept while the window is open
   (`ServerScriptsController.cs:31` at the tag); a local script has none. Mend: "a server's script can be given arguments".
4. **"From your file manager ... and back"** (`:356`). Nothing can be dragged out to the file manager (`DragAndDrop.Begin` carries only Nibbles'
   own format; `docs/STATUS.md`, Later). The hosted page had it right: "back down into the Explorer".
5. **With less motion, a story button can go dead** (`app.js:216`). There every wait is nothing, so clicking the moment already open starts a
   new run that sets `onclick` before the old run's 100 ms timer fires; the old run then sets it to null. "Save with sudo…" does nothing from
   then on. Read, not run. Mend: clear it only if it is still this run's own handler.
6. **Pause does not pause** (`app.js:323`, `:186`). It only sets `alone`: the scene goes on typing and printing to its next button or its end, under
   a button that already says Play. Play then starts the scene over, or the whole story if it was the last scene.
7. **Words on trust that leave something out**, in the part that says it is plain about it:
   - `:478`: the file used with no keyring is **unencrypted**; the app and the README both say so, the page does not.
   - `:493-494`: "Swapped in, then read back" is true of a save to a server only. A local save is not read back, and has no backup where it is written
     in place (`AtomicFile`). The card does not say "server".
   - `:327` and the pill at `:136`: a save with sudo makes a second login (`RemoteSession.RunWithCommandsAsync`), which may ask again. True of the
     page and its files as worded, but the story shows "one login" just before it saves with sudo.
8. **The drawn window says things the app does not** (`:145`, `:214-216`, `:288`): "host key matches known_hosts", three ticked lines of a save, "Committed to
   main". 0.1.6 says "Saved nginx with sudo" and no more. The page calls it "a small copy of Nibbles". Mend: word them as notes beside the window.
9. **Rules that pass while the page is wrong:**
   - The gauges are "to scale" by hand (`:420`, `:434`, `:457`): new measures change the words by rule and leave the drawings.
   - The app's words in the story (the refusal, sudo's question) and the report's rows are held to neither `ServerFilesWords` nor `servers.json`. They match today.
   - `Every_card_shows_its_point` takes "at least" six, four and four; R17 says six.
   - R2's evidence is out of date: the site's visible text now has the sentence only up to its colon. The reason is given in the test.
10. **Focus is lost when the story moves on by itself** (`app.js:273`). `held` looks only inside a scene: a keyboard user standing on a moment or on Next
    loses their place when the next step hides that panel.
11. **A picture that fails to load** (`app.js:36-39`, `:134-139`): the word is still marked and the old picture gets the new one's `alt`. One failed picture also
    keeps the other window from changing theme (`:27`).
12. Left over:
    - `app.js:374`: `data-types="now"`, which nothing has.
    - `styles.css:495-496`: `.ws-words p` and `strong`. The class rule cannot see these.
    - `styles.css`: the first half still has 0.1.5's values that the second half sets again (`.hero`, `.hero h1`, `.hero-sub`, `.workspace-tabs`,
      `.workspace-body`, `.ws-split`, `.cap-grid`, `.progress-fill`).
    - `pictures.ps1` weighs `opening/` and not `themes/`; the rule test does both.
    - Terminal links are "Planned" (`:603`), while `docs/STATUS.md` has them set aside until the owner says so.

### Checked with nothing found

- Against `v0.1.6`: the sudo refusal, question and "Saved" words, host keys, what the update check sends and who updates itself, npm and Node.js, connections
  kept for each folder, the release's four lines, the downloads. The theme note tells the unreleased colours as the next version's.
- The drawings' scale today; the numbers against `docs/compare.md`; the report's rows against `servers.json`.
- No private name or path, no other product named, nothing from another host in the files listed. Tinted grounds read at 4.4 or more where used.

### Not checked

- The page in a browser, a screen reader, the phone (out of scope), the pictures (being taken again), the README's words (A16).
- Rename in PowerShell's server.

### Mended, second round, by the main session

- 1: confirmed in WSL (53 files left with `compress`, 14 once the old ones are gzipped). The third moment of Fix, and the README's step 4,
  gzip the old files once.
- 2 to 11 as the review says. Seen in the browser: Pause in the middle of typing holds and Play goes on; a moment clicked three times
  over with less motion keeps its buttons; a picture that fails leaves the old one, its words and the other window alone.
- 9: `The_story_quotes_the_app_and_the_demo` and `The_measures_are_drawn_to_scale` are new; the cards are counted exactly.
- 12: all but the sheet's first half, whose values the second half sets again: left, as it changes nothing seen.

## Audit

2026-12-26. Nothing is merged, pushed or released.

**Checked**

- The whole suite, Release, on Windows: unit 785 passed, 10 skipped; window and rule tests 1,011 in four parts run at once, 962 passed
  and 49 skipped in the end. `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime` failed once under that
  load (it allows 60 ms gaps) and passed 7 times out of 7 with nothing beside it; this feature does not touch it. The rule tests were
  run again after the last edits to the pages.
- Skipped: 51 that need a real server or sudo, and the 8 picture scenes, which passed through `scripts/pictures.ps1`.
- The site in a browser at 1440, 720, 375 and 320: dark, light, all 14 themes by click, some by arrow key, a picture that fails to
  load, the film played, scripts off. 6,102 px long at 375.
- Every picture seen, the openings of all 27 looks as small contact sheets.

**Not checked**

- Linux, a real phone, Safari or Firefox, a screen reader; less motion switched on in a browser (held by rule only).
- The README as GitHub shows it, and the site as published.
- `docs/compare.md`'s Notepad++ plugins and licence row.

**Seen in the app, not mended here:** the stripe's "Find" and "Bookmarks" overlap at 720 high (Phosphor, Bonbon); a diff's notice
is squeezed in a narrow window; a server's file names leave the view in a narrow window beside the Explorer.

### The second round

2026-12-26. The site is `f0c2a4a`, merged to `main` here by the owner; the README's part (R31) is the commit after it. Not released. `main`'s small-window fixes are in this branch, and the pictures show them.

**Checked**

- The whole suite, on Windows: unit 785 passed, 10 skipped; window and rule tests 1,026 in four parts run at once, 977 passed
  and 49 skipped in the end. The same `TerminalTypingTests` timing test as in the first round failed once under that load and passed 3 times out of
  3 alone. After it only the themes' picture scene changed; the picture scenes passed through `scripts/pictures.ps1`.
- Seven of the rules shown to fail with the page broken for each by hand; the two made after the review were not.
- The site in a browser at 1440x900, and its first screen at 1865x958, dark and light; the story played through by itself; with the scripts taken
  out; and with less motion, by a copy of the page that takes the setting as on.
- Every word's contrast against its ground in all 27 looks, measured in the browser: 4.5 or more, but for the drawings and what is switched off.
- The pictures seen as contact sheets: the opening's and the themes' in every look, the README's four steps, `social.png`.
- The README rendered on this machine at 1100 wide, every picture loading; the rule for its list shown to fail with a line taken out.

**Not checked**

- The reviewer did not read the README's part (R31): it came after the review.
- The phone (it waits for the owner), Linux, Firefox and Safari, a screen reader, the system's own less-motion setting.
- The site as published, and the README as GitHub shows it.
