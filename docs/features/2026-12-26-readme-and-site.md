# The README and the site, imagined again

status: review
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
- [x] R2 One sentence says what Nibbles is and for whom, the same in the README, the site, the shared-link picture and GitHub's description. (A1) — evidence: the README's sentence held to the site's text and descriptions by rule; `social.png` seen; GitHub's description handed to the owner with it
- [x] R3 Every claim is true of the release it is published with, and each number says how it was measured. (A1) — evidence: reviewed against the v0.1.6 tag, findings 2, 3 and 5 mended; the page says its themes are the next version's; numbers are the owner's (A6), held beside their versions by rule. `docs/compare.md`'s Notepad++ plugin and licence rows were not checked again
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
