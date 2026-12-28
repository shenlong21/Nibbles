# The site, unslopped

status: refining
branch: feature/site-unslop

## Asks

- A1 (2026-12-28) "see this github repo and unslop the website: https://github.com/heydamir/unslop"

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

Approved by the owner: not yet

- [ ] R1 No label is in spaced capitals. The five that repeat their heading go; "One job, start to finish", "Latest" and "Next up"
  stay, as written, and so do the footer's (A1)
- [ ] R2 The six cards have no numbers, and a card's small label is in the quiet text colour. The story's 01 to 03 stay: they are steps (A1)
- [ ] R3 No wash, glow or gradient of two colours stands behind content; the drawings stand on one flat surface of the theme (A1)
- [ ] R4 The accent marks the main button, what is chosen and the measured figures. The heading's second line is in the text's
  colour, and "Planned" and "Later" are quiet words. Colours inside code and drawings of the app stay (A1)
- [ ] R5 Headings are at weight 600, and the sections' end without a full stop (A1)
- [ ] R6 Headings and first lines say what Nibbles does in its own words, claiming nothing new (A1)
- [ ] R7 "What's new" has an icon that is not a sparkle; a card's border answers the pointer and the card stays put (A1)
- [ ] R8 Margins, paddings and gaps of the page's own parts are steps of 4 px (A1)
- [ ] R9 Every theme still reads at AA, nothing scrolls sideways on a phone, and a rule test holds R1, R3 and R5 (A1)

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
  (its A12). Keep them? — recommendation: keep all four; they are the site's character — answer:
- Q2 The labels were kept as 0.1.5 had them (its R23, A9, A10). May R1 change them? — recommendation: yes; they are the plainest sign — answer:

## Design

(after approval)

## Plan

(after approval)

## Review

(reviewer)

## Audit

(commits, what was checked, what was not)
