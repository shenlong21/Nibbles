# The site, unslopped

status: done
branch: feature/site-unslop

## Asks

- A1 (2026-12-28) "see this github repo and unslop the website: https://github.com/heydamir/unslop"
- A2 (2026-12-28) "Approve as listed I build all of it and keep the animation, centred and typed headings, icons, drawings"
- A3 (2026-12-28) "Fix all eight I fix every finding and delete inter-bold.woff2, then retest and commit" (the review's eight findings)

## Audit against unslop

Read 2026-12-28: its `SKILL.md`, `signs.md` and `tokens.md` (by Damir Sokolovsky, @heydamir, CC BY 4.0). Nothing of it is installed
or copied here. The site was looked at at 1440 wide, in Passenger dark. **Verdict: light slop, so polish and no redesign:** the
palette, the fonts, the sections and their order stay.

Signs found:

1. Capitals with wide spacing over every section, and over the footer's columns. Five only say again what the heading says.
2. "01 · SSH" to "06 · Every day" number cards that are no sequence.
3. Colour behind content: a wash behind the opening and one behind the story, a 120 px glow round the opening's window, and a
   blue to green gradient in ten cards.
4. Four colours ask to be looked at: teal in the heading, amber labels, amber boxes, blue figures and buttons.
5. Headings at weight 700, each ending in a full stop.
6. Words any product could use: "Core Capabilities", "Purpose-built for", "Local-first", "One-click", "No heavyweight workspace".
7. A sparkle beside "What's new"; cards that rise as the pointer passes.
8. Spaces off a 4 px step (0.65rem, 0.42rem, 1.35rem, 1.1rem).

Direction: **product**, an editor for people who look after servers; **character**, exact, plain, quick; **world**, a terminal on a
night shift; **moments**, the opening's window and the measured numbers; **signature**, the terminal's caret that types the headings.

## Requirement

Approved by the owner: 2026-12-28 (A2)

- [x] R1 (A1) — evidence: seen; `SiteRulesTests.The_page_is_quiet_and_its_spaces_are_steps`. No label is in spaced capitals. The five that repeat their heading go; "One job, start to finish", "Latest" and "Next up"
  stay, as written, and so do the footer's
- [x] R2 (A1) — evidence: seen at 1240 and 375 wide. The six cards have no numbers, and a card's small label is in the quiet text colour. The story's 01 to 03 stay: they are steps (A1)
- [x] R3 (A1) — evidence: seen; the same test, whose glow and capitals checks find the old sheet's. No wash, glow or gradient of two colours stands behind content; the drawings stand on one flat surface of the theme (A1)
- [x] R4 (A1) — evidence: seen in Passenger, Bonbon, High Contrast, Phosphor and Ledger. The accent marks the main button, what is chosen and the measured figures. The heading's second line is in the text's
  colour, and "Planned" and "Later" are quiet words. Colours inside code and drawings of the app stay
- [x] R5 (A1) — evidence: seen; the same test. Headings are at weight 600, and the sections' end without a full stop (A1)
- [x] R6 (A1) — evidence: the page's headings and first lines; one differs from the table, see Audit. Headings and first lines say what Nibbles does in its own words, claiming nothing new (A1)
- [x] R7 (A1) — evidence: seen; the card's rule in `styles.css` changes the border alone. "What's new" has an icon that is not a sparkle; a card's border answers the pointer and the card stays put (A1)
- [x] R8 (A1) — evidence: `SiteRulesTests.The_page_is_quiet_and_its_spaces_are_steps`, which now reads px too. Margins, paddings and gaps of the page's own parts are steps of 4 px (A1)
- [x] R9 (A1) — evidence: every text measured in the browser in 14 themes, dark and light: at AA; no sideways scroll at eleven widths, 320 to 1440. Every theme still reads at AA, nothing scrolls sideways on a phone, and a rule test holds R1, R3 and R5 (A1)

Words proposed for R6:

| Now | Then |
|---|---|
| Purpose-built for ops scripts and remote hosts. | For your scripts, and the servers they run on |
| No heavyweight workspace to set up, no extensions to hunt for. All of this is built in; [...] | All of this is built in. A language server is installed when you say yes. |
| One-click SSH profiles | Servers saved with the folder |
| Local-first, and plain about trust. | Where your passwords and files go |
| What shipped most recently | What's new |

## Questions

- Q1 unslop would also take out what the owner chose for the site: the four windows that gather and the centred heading (A14 of
  [the site](2026-12-26-readme-and-site.md)), the typed headings (its A9, A10), the header's icons (its A15) and the cards' drawings
  (its A12). Keep them? — recommendation: keep all four; they are the site's character — answer: keep all four (A2)
- Q2 The labels were kept as 0.1.5 had them (its R23, A9, A10). May R1 change them? — recommendation: yes; they are the plainest sign — answer: yes, as listed (A2)

## Design

The rules in `site/styles.css` and the words in `site/index.html`, changed in place; no new part.

## Plan

One group: the page, its sheet, its rule test.

## Review

Reviewed 2026-12-28: `0567372..ce4a932`, by reading; no browser. **Verdict: pass with findings.** A1 and A2 are covered by R1 to R9,
the approved words are in, and what A2 keeps is still in the page (the four windows, the centred and typed headings, the header's
icons, the cards' drawings). 1 and 2 are to be settled before the merge; the rest are small.

1. **R8 is not true as written, and its evidence does not show it; it should be unticked.** The item says margins, paddings and
   gaps are steps of 4 px. The test reads `rem` alone, so spaces in px pass whatever they are: `site/styles.css:55` (14px), `:96`
   (2px 8px, written by this change), `:258` (2px 7px), `:565` (1px 6px), `:617` (gap 6px, padding 11px 10px), `:629` (4px 6px).
   Either step them and have the test read px, or have R8 say which small parts are let off.
2. **Balanced headings may move while they are typed** (`site/styles.css:67` with `:691`; not seen, to be looked at). The caret is an
   inline-block, a place where a line may break, and it passes through the middle of words. `text-wrap: balance` breaks near the
   middle of a two-line heading, so a word there can split or the lines shift for some frames. `site/app.js` promises that "the
   lines never move". It was not on the approved list and touches what A2 keeps. Watch "For your scripts, and the servers they run
   on" being typed at desktop and phone widths, or take the rule out.
3. **Two other colours still answer the visitor (R4).** A footer link turns teal under the pointer (`site/styles.css:433`,
   `--cyan`) where the header's turn to the link's colour (`:82`), and a button's or tab's focus ring is amber (`:117`, `--glance`)
   where every other is the accent's (`:440`). Both are older than this change.
4. **The new test misses near forms of what it holds** (`tests/Nibbles.Tests/SiteRulesTests.cs:220`). Run against the old sheet, its
   checks find the capitals, weight 700, three gradients, the glow and 89 odd spaces. Tried on added rules, they let through
   `font: 700 ...`, `font-weight: bolder`, `font-weight:700` with no space, a glow written `0px 0px 40px` or in rem, `drop-shadow`,
   and `row-gap: 0.65rem`. They fail on two harmless things: `text-transform: none` and a hairline `box-shadow: 0 0 1px`. The
   heading check skips an `h2` with markup inside, and nothing holds R1's five labels gone, or capitals typed in the page.
5. **`site/assets/fonts/inter-bold.woff2` (34 KB) should be deleted.** Nothing names it, visitors never fetch it, and
   `scripts/site-assets.mjs` can make it again. No rule finds a font the sheet does not use; one line in `SiteRulesTests` would.
6. **The main buttons are lower:** `.btn` (`site/styles.css:111`) works out at about 41 px, from about 45, under the 44 px the
   header's links keep (`:80`). It matters on a phone, for the two downloads.
7. **Drawn pieces placed by px were not moved with their rows.** By the padding, a row of the file drawings is about 3 px
   shorter, but `.menu` (`:566`, top 78px), `.flying` (`:574`) and its `carry` keyframes (`:681`) are as before. The flying file now
   ends about 13 px below the row it lands on, from about 7. To be looked at.
8. **Dead declarations were stepped too:** `.hero`'s padding (`:128`), `.hero-sub`'s margin (`:161`), `.workspace-tabs`' columns
   (`:199`), `.workspace-body`'s height (`:228`) and `.cap-grid`'s columns (`:299`) are each overridden later in the sheet. Older
   than this change; no variable is unused.

**What differs from the approved list.** "Servers saved for each folder" is sound: `ConnectionStore`
(`src/Nibbles.Core/Remote/Connections.cs:58`) keeps them by folder in the user's profile, never in the folder. It is still a change
to approved words, so the owner should be told. The quiet version label follows from R4. Balanced headings follow from no item (2).
Not named in the Audit: the SSH card's sentence now starts "Kept in your own profile"; every `b` and `strong`, the measured figures
among them, went to 600 where R5 speaks of headings; the roadmap's labels have a column of one width. All three are harmless.

**The rest of the sheet, read:** the negative margins match their paddings (1rem in `.code`, 0.75rem in `.beside .code`); the phone
rules still come after what they override; everything that moves is still inside the reduced motion block.

**Evidence:** "seen" and R9's measuring in 14 themes left no picture or figures, so they are taken on the builder's word.
`Every_theme_reads_at_AA` does hold the quiet text on the page, band and surface colours in every theme.

**Tests:** `Nibbles.Tests`, Release, not built again, without the window tests: 347 passed, 0 failed, 41 skipped (real servers).

**Not checked:** how anything looks or moves, at any width or in any theme; the build, the unit tests and the window tests (the main
session's run); Firefox, Safari, a real phone, a screen reader; the page's claims that this change did not touch.

## Audit

- **One heading is not as the table had it:** "Servers saved for each folder", not "with the folder". They are kept in the user's
  profile and not in the folder, so "with" would have claimed something untrue.
- Besides the list: the version beside the name is a quiet label and no blue pill, and a section's heading breaks into even lines.
- Checked 2026-12-28, Windows, Release, the whole suite in four parts at once: all passed but
  `PathCrumbsTests.A_click_on_the_empty_end_...`, known to fail now and then (`tests/FLAKES.md`), which passed twice with its class.
  After it only the height of the security cards' drawings changed, by 4 px, and the rule tests passed again.
- Below AA, as before and no text: the two small squares of the memory drawing's key.
- Not checked: a real phone, Firefox, Safari, a screen reader.
- After the review, measured in the browser 2026-12-28, nothing fixed yet. **Finding 2 is a fault:** while a heading of two lines is
  typed, words jump from line to line. Without the even lines it happened at many widths already; with them, at every width where a
  heading wraps. **Finding 7 is a fault:** the flying file ends 13 px below its row, 6 before. **Finding 6 is so:** the main buttons are 40 px
  high, 44 before.
- **All eight findings fixed 2026-12-28 (A3).** The reviewer has not seen these fixes.
  1. The px spaces are steps too. Two stay, named in the test: a line's border taken from its padding, and the hidden words' -1 px.
  2. The caret stands outside the line, so a heading keeps its lines while it is typed, and keeps its even lines. Measured on all
     eight headings at 89 widths each: of 253 that wrap, two still move, each at one width, where a word fits by a hair.
  3. A footer link's hover is the link colour, and every focus ring is the accent's mark.
  4. The test reads `font:`, `bolder`, any spacing, `drop-shadow`, rem glows and `row-gap`, and lets `none` and a 1 px shadow be:
     tried with each. `Labels_and_headings_are_plain` holds the labels and the headings.
  5. `inter-bold.woff2` is deleted; `Every_font_is_used` holds that no other is left behind.
  6. The main buttons are 44 px high again.
  7. The flying file starts and ends on its row, within 1 px, and the menu stands by its row again.
  8. The declarations that a later one overrode are gone.
- Checked again on the final code: the whole suite, Windows, Release, all passed (1,946 passed, 59 skipped); no sideways scroll at eleven widths, 320 to
  1440; seen at 1240 and 375 wide in Passenger dark.
- Closed 2026-12-29 by the owner ("do as recommended"), who was told of the heading that differs, "Servers saved for each folder": merged
  (14d5fc5) and pushed. No reviewer has seen the fixes of the eight findings.
