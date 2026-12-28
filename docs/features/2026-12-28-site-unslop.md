# The site, unslopped

status: review
branch: feature/site-unslop

## Asks

- A1 (2026-12-28) "see this github repo and unslop the website: https://github.com/heydamir/unslop"
- A2 (2026-12-28) "Approve as listed I build all of it and keep the animation, centred and typed headings, icons, drawings"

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
- [x] R8 (A1) — evidence: the same test. Margins, paddings and gaps of the page's own parts are steps of 4 px (A1)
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

(reviewer: not yet)

## Audit

- **One heading is not as the table had it:** "Servers saved for each folder", not "with the folder". They are kept in the user's
  profile and not in the folder, so "with" would have claimed something untrue.
- Besides the list: the version beside the name is a quiet label and no blue pill, and a section's heading breaks into even lines.
- Checked 2026-12-28, Windows, Release, the whole suite in four parts at once: all passed but
  `PathCrumbsTests.A_click_on_the_empty_end_...`, known to fail now and then (`tests/FLAKES.md`), which passed twice with its class.
  After it only the height of the security cards' drawings changed, by 4 px, and the rule tests passed again.
- Below AA, as before and no text: the two small squares of the memory drawing's key.
- Not checked: a real phone, Firefox, Safari, a screen reader. `inter-bold.woff2` is used by nothing now and is still there.
