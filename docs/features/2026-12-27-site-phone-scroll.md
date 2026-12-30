# The site scrolls sideways on a phone

status: done
branch: fix/site-phone-scroll

## Asks

- A1 (2026-12-27) "Fix the scroll I fix the header links and the opening's drawn pieces at phone widths" (the answer to: at 375
  wide the page is 446 wide; the header's links stick out past the edge, and some of the opening's drawn pieces do too)

## Requirement

A fix: no approval needed (`README.md`, A fix). The rest of the phone's layout still waits
([the site](2026-12-26-readme-and-site.md), A10).

- [x] R1 At phone widths the page does not scroll sideways, and the header's links are whole (A1) — evidence: measured in the
  browser, the page is as wide as the window at 320, 360, 375, 414, 480, 640, 641, 700, 768 and 960; seen at 375
- [x] R2 At phone widths the opening's four drawn windows stand inside the page (A1) — evidence: measured at the same widths at
  seven moments of their motion, none past an edge and no line of theirs cut; seen at 375
- [x] R3 A test holds both (A1) — evidence: SiteRulesTests.On_a_phone_the_header_wraps_and_the_openings_windows_fit (failed before)

## Review

None was made; the owner closed it without one (Audit).

## Audit

- The cause: the header's links alone made the page wide. The opening hides what runs past it, so its windows, 440 px wide each,
  were cut off at the edge and did not scroll.
- Up to 640 px the links stand under the name, and the windows take their width and the size of their words from the page's.
- Checked 2026-12-27, Windows, Release, the whole suite in four parts at once: all passed (1,943 passed, 59 skipped).
- Not checked: a real phone, Safari, Firefox. The test reads the stylesheet's rules; it does not lay the page out.
- Closed 2026-12-29 by the owner ("do as recommended"): merged (125bbe0) and pushed. No reviewer has seen it. The later work on the site
  measured again: no sideways scroll at eleven widths, 320 to 1440 ([the site, unslopped](2026-12-28-site-unslop.md), R9).
