# Three layout faults in small windows

status: done
branch: claude/beautiful-dhawan-32d470

## Asks

Found while the README's and the site's pictures were taken again; handed over in these words (a session's, not the owner's).

- A1 (2026-12-26) "In themes whose stripe has words (Phosphor, Bonbon), at a window height of 720 the vertical "Find" and
  "Bookmarks" labels in the left stripe print over each other."
- A2 (2026-12-26) "In a diff tab at 640 wide with the side panel open, the notice over the editor [...] loses its text or wraps a
  few letters a line, and its last button is cut off."
- A3 (2026-12-26) "On a Server Explorer page at 640 wide with the Explorer open, the file names are pushed out of view behind
  the `ls` columns (mode, owner, group, size, date)."
- A4 (2026-12-26) "each fault is reproduced by a window test at that size first, then fixed in the shared control rather than in
  one place"

## Requirement

Approved by the owner: 2026-12-26 ("Approve all three")

- [x] R1 (A1, A4) — evidence: SmallWindowTests.A_stripes_buttons_stand_apart_and_inside_it, Names_that_fit_in_the_next_themes_font_come_back_with_it (both failed before); pictures small-stripe-phosphor-720, small-stripe-bonbon-720, small-stripe-phosphor-400, tall-stripe-bonbon. A stripe's buttons never stand over each other: where its names do not fit its height, that whole stripe shows icons
  (each with its name in the tip, as in the other themes), and names again once they fit
- [x] R2 (A2, A4) — evidence: SmallWindowTests.A_diffs_notice_is_read_whole_and_its_buttons_reached_beside_the_side_panel (failed before), BannerTests; pictures small-diff-notice, and banner-wrapped, which looks as it did. A `Banner` whose buttons leave its words too little room puts the buttons on a line under the words, wrapping where
  they need more than one; its words are read whole and every button is inside it. Wide, it looks as it does now
- [x] R3 (A3, A4) — evidence: ServerFilesTests.In_a_narrow_window_the_names_are_read_whole (failed before), RemoteListingTests; picture small-server-page. A row with columns before its name (`ListRow`) keeps its name: where the room is too little, whole columns go, for every
  row of the list alike so that they stay in line. They go in the order group, owner, permissions, size, date, and come back
  as the page widens; the row's tip says them all. A name longer than its share is cut with an ellipsis
- [x] R4 — evidence: the tests and pictures of R1 to R3, each looked at 2026-12-26. Each is held by a window test at the size it was seen at, and by a look at its picture (A4)

## Questions

- Q1 The stripe with too little height: icons for the whole stripe, or names cut short? — recommendation: icons; names cut to a
  few letters cannot be told apart, and icons fit down to the least window height (400) — answer: icons (approved 2026-12-26)
- Q2 The order the columns go in — recommendation: group, owner, permissions, size, date, so that a narrow page still says how
  large and how new a file is — answer: that order (approved 2026-12-26)

## Design

- **Stripe:** a named button's content is a `StripeFace`, which holds the name and the icon and measures the name whichever shows.
  The `Stripe` adds the names' heights up as it is measured and turns all of its faces one way. Each stripe decides for itself,
  so the right one may keep its names while the left shows icons.
- **Banner:** its words and buttons stand in a `BesideOrUnder`; under 200 for the words (`Sizes.BannerWordsLeast`), or their own
  width where they are shorter, the buttons go under.
- **Row:** `ListRow.Content` takes a `RowColumns`. It drops columns by the row's width and the columns' lengths alone, keeping 160
  for the icon and the name (`Sizes.RowNameLeast`), so no row differs from the next. `RemoteListing.Columns` gives the parts and
  `GoOrder` their order.

## Review

**Verdict: pass with findings** (2026-12-26, on the uncommitted change). Every ask has an R item. R1 is unticked: finding 1 breaks
its "names again once they fit". R2, R3 and R4 hold at the sizes asked about.

1. **Medium. A stripe showing icons does not take its names back when the theme's font changes** (`src/Nibbles.Ui/Controls/StripeFace.cs:46`,
   `src/Nibbles.App/Docking/Stripe.cs:68`). While the icon shows, the face's desired size is the icon's, so a new `NameHeight` never
   reaches the `Stripe`, which is not measured again. Seen going from Phosphor to Slate (both named, same places, so `ToolHost.Rearrange`
   returns early and keeps the buttons): at heights 700 to 760, 720 among them, Slate stays on icons, and a resize of 1 px brings
   the names. No test changes the theme while icons show.
2. **Low. Rows can fall out of line in a band of about 1 px** (`src/Nibbles.Ui/Controls/RowColumns.cs:39`). `letter` is the shown text's
   width, rounded up to a pixel, over its length, so it depends on which columns the row shows already. Two rows of the same columns,
   one narrowed to 330 and then set to 324 and one new at 324, showed "1234567 Dec 16 10:20" and "Dec 16 10:20". That was the only
   width of 200 to 719 to differ with this history; rows made while scrolling can meet it. It breaks R3's "for every row alike" and
   the class's own comment. By reading only: once every column has gone, `letter` is not read again, so it is stale after a change of
   the code font.
3. **Low. Tests that would miss a regression.** The diff notice's test (`tests/Nibbles.Tests/Window/SmallWindowTests.cs:68`) checks the
   words' width, not that their whole height shows, though its name says "read whole". The server page's tip is checked for the
   permissions alone (`tests/Nibbles.Tests/Window/ServerFilesTests.cs:277`), not for the owner, group, size and date R3 promises.

Evidence: the pictures `small-stripe-*`, `tall-stripe-bonbon`, `small-diff-notice`, `small-server-page` and `banner-wrapped` were looked
at and show what R1 to R3 say; `banner-wrapped` is byte for byte the picture kept from before. No layout loop or overlap was seen in
Bonbon at heights 1000 to 400, in steps of 7. The 160 and 200 are in both `Sizes` and `Tokens.axaml`. No finding on literals, layering
or private names.

Tests, Release, not rebuilt: 97 of 97 passed (SmallWindow, ServerFiles, Banner, Row, DesignRules, KeyRules, Layering), and 23 of 23 in
RemoteListingTests. Findings 1 and 2 were reproduced by throwaway tests in a copy outside the repository.

Not checked: the build and the whole suite (the caller reports the suite passed but for TerminalTypingTests under load), that the
tests failed before the fix, Linux, display scaling other than 100%, and the running app.

## Audit

- Reproduced 2026-12-26, before any fix: `SmallWindowTests.A_stripes_buttons_stand_apart_and_inside_it` (Phosphor and Bonbon at 720,
  Phosphor at 400), `SmallWindowTests.A_diffs_notice_is_read_whole_and_its_buttons_reached_beside_the_side_panel` (the words had 0 of
  316) and `ServerFilesTests.In_a_narrow_window_the_names_are_read_whole` all fail; their pictures were looked at.
- The review's findings, fixed after it, each shown by a test that failed first where it was a fault: the names come back with the
  next theme's font (`SmallWindowTests.Names_that_fit_in_the_next_themes_font_come_back_with_it`); a row's columns no longer hang on what
  it showed before (`RowTests.The_same_columns_go_at_a_width_whatever_a_row_showed_before`); the notice's height and the whole tip are
  checked. The reviewer has not seen these fixes.
- Checked 2026-12-26 on the final code, Windows, Release, the suite in five parts at once: `Nibbles.UnitTests` 785 passed, 10 skipped;
  `Nibbles.Tests` 951 passed, 49 skipped, one failed: `TerminalTypingTests.ReadyAsyncWaitsOnWhileOutputKeepsComingWithinTheQuietTime`, a
  known one under load (`tests/FLAKES.md`), which passed alone.
- Not checked: Linux, display scaling other than 100%, the running app by hand. The site's Phosphor and Bonbon pictures are not taken
  again.
- Closed 2026-12-29 by the owner ("do as recommended"): merged (f049ce5) and in 0.1.7. The fixes of the review's findings are held by
  their tests; no reviewer has seen them.
