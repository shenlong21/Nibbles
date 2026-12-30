# The background picture and the corners, in Settings

status: done
path: small
branch: feature/background-picture-switch

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-29) "in the appearance section of the settings, we should also be have an option for disabling the background image,"
- A2 (2026-12-29) "along with that the shape of the corners: soft, default, square, etc, what all of are there."
- A3 (2026-12-30) "Approve as recommended. Build both: greyed switch when no picture, Corners sets the whole shape"

## Requirement

Approved by the owner: 2026-12-30 (A3)

- [x] R1 Settings, Appearance has a switch "Background picture", under "Light or dark", on by default: who changes nothing sees no change (A1) — evidence: Nibbles.Tests.Window.SettingsWindowTests.The_picture_switch_is_greyed_with_its_reason_while_the_theme_has_no_picture_and_turns_it_off_at_once, Nibbles.Tests.Window.ThemeWindowTests.With_the_picture_off_no_window_draws_one_in_any_place_and_the_rest_of_the_theme_stays
- [x] R2 Off, no theme's picture is drawn in any of its places (editor, welcome page, tool windows, frame), dark or light, a built-in theme's or the user's own; the theme's colours, shape, fonts and layout stay (A1) — evidence: Nibbles.Tests.Window.ThemeWindowTests.With_the_picture_off_no_window_draws_one_in_any_place_and_the_rest_of_the_theme_stays, Nibbles.Tests.Window.ThemeWindowTests.A_picture_that_is_off_is_not_read_and_a_users_own_is_not_drawn
- [x] R3 Off, the picture's file is not read (A1) — evidence: Nibbles.Tests.Window.ThemeWindowTests.A_picture_that_is_off_is_not_read_and_a_users_own_is_not_drawn
- [x] R4 Turning it off or on holds at once in every open window, with no restart, and is kept for the next start and when another theme is chosen (A1) — evidence: Nibbles.Tests.Window.ThemeWindowTests.With_the_picture_off_no_window_draws_one_in_any_place_and_the_rest_of_the_theme_stays, Nibbles.Tests.Window.SettingsWindowTests.The_picture_switch_is_greyed_with_its_reason_while_the_theme_has_no_picture_and_turns_it_off_at_once
- [x] R5 The row is greyed, and says why, while the theme in use has no picture (A1, Q1) — evidence: Nibbles.Tests.Window.SettingsWindowTests.The_picture_switch_is_greyed_with_its_reason_while_the_theme_has_no_picture_and_turns_it_off_at_once
- [x] R6 Settings, Appearance has a choice "Corners" with every shape there is: Theme (as the theme says; what a new install and a kept setting have), Default (`pill`), Card, Soft, Flat, Square, Stark, Glass (A2) — evidence: Nibbles.Tests.Window.SettingsWindowTests.Corners_offers_the_themes_own_and_every_shape_there_is_each_by_its_own_word
- [x] R7 A chosen shape holds over every theme's own, in dark and light, and stays when another theme is chosen; Theme gives the theme's own back (A2) — evidence: Nibbles.Tests.Window.ThemeWindowTests.Corners_put_a_shape_over_every_theme_in_every_window_and_Theme_gives_its_own_back
- [x] R8 It holds at once in every open window, with no restart, and is kept for the next start (A2) — evidence: Nibbles.Tests.Window.ThemeWindowTests.Corners_put_a_shape_over_every_theme_in_every_window_and_Theme_gives_its_own_back
- [x] R9 It sets all that a shape sets: the corners, and the tabs' and headers' form and height; colours, fonts, layout and picture stay (A2, Q2) — evidence: Nibbles.Tests.Window.ThemeWindowTests.Corners_put_a_shape_over_every_theme_in_every_window_and_Theme_gives_its_own_back, Nibbles.Tests.ThemeTests.Only_the_open_tab_and_its_mark_take_a_colour_from_the_shape
  The open tab's colour, and its mark's, are part of how a tab stands (Q2): in the dark a flat tab takes the editor's colour and a
  rounded one a tint, where the theme fixes none.
- [x] R10 While the system's high contrast is in force the row is greyed with the reason, and High Contrast keeps its own shape (A2) — evidence: Nibbles.Tests.Window.SettingsWindowTests.A_row_turned_off_is_greyed_and_says_why, Nibbles.Tests.Window.ThemeWindowTests.High_contrast_takes_over_only_while_the_system_asks_and_that_is_wanted
- [x] R11 A shape added later is in the choice by itself, or a test fails (A2) — evidence: Nibbles.Tests.Window.SettingsWindowTests.Corners_offers_the_themes_own_and_every_shape_there_is_each_by_its_own_word

## Questions

- Q1 What does the row do while the theme has no picture (Passenger, the default, has none)? — recommendation: greyed with
  the reason beside it, as "Light or dark" is for a theme that is dark only; the choice is kept for the next theme — answer: as recommended (owner, 2026-12-30)

- Q2 A shape today is more than corners: it also sets how tall tabs and headers are and how a tab stands. Does the choice
  take the whole shape, or the corners alone? — recommendation: the whole shape, as each was drawn to go together — answer: the whole shape (owner, 2026-12-30)

## Design

None: the small path. Both are plain settings, made from parts that exist (a feature switch, a `ChoiceSetting`).

## Plan

One group, one worker.

1. **The picture's switch** (R1 to R5). `AppFeatures.BackgroundPicture`, on, with no parent; `Settings.BackgroundPicture` and its
   `ToggleSetting` in `Declared` after `Appearance`, with its words. `When`: not while High Contrast stands in (as `Theme`), `And` the
   theme has a picture (`ThemePalette.HasPicture`, new: either variant has one that is drawn; the test of "is drawn", opacity and
   places, moves to `ThemeBackground` and `Themes.Picture` uses it). `Themes.Picture` gives null before reading while the feature is
   off. `Themes` itself hears the feature's `Changed`, once however many apps a test run makes, and puts the two variants'
   `ResourceKeys.Backdrop` anew; no case in `WindowsController`, and no window or controller listens.
2. **Corners** (R6 to R11). `Settings.Corners`, "Theme" at first; a `ChoiceSetting` whose choices are "Theme" and then every one of
   `ThemePalette.Shapes`, which is put in the order pill, card, soft, flat, square, stark, glass. Each shape's name is a word of
   `SettingsWords`; a shape with none fails a test. `When` as `Theme`'s. `Settings.ApplyTheme` gives the shape to `Themes.Apply` (none for
   "Theme" and while High Contrast stands in), which takes the palette `with { Shape = ... }`, so that the colours that hang on the
   form of the tabs follow. `WindowsController.SettingChanged` applies the theme for `Corners` as for `Appearance`.
3. **Tests and words.** Window tests of both, off as well as on, with pictures; the built-in themes' colour rules held for each shape;
   `docs/feature-list.md`, `docs/feature-switches.md` if it needs it, `docs/themes.md`, `CHANGELOG.md`.

Files: src/Nibbles.Core/Features/AppFeatures.cs, src/Nibbles.Core/Theming/ThemePalette.cs, src/Nibbles.Core/Theming/ThemeBackground.cs
Files: src/Nibbles.App/Settings.cs, src/Nibbles.App/Ui/Themes.cs, src/Nibbles.App/Preferences/Declared.cs
Files: src/Nibbles.App/Preferences/SettingsWords.cs, src/Nibbles.App/Windows/WindowsController.cs
Files: tests/Nibbles.Tests/ThemeTests.cs, tests/Nibbles.Tests/Window/ThemeWindowTests.cs, tests/Nibbles.Tests/Window/SettingsWindowTests.cs
Files: docs/feature-list.md, docs/feature-switches.md, docs/themes.md, CHANGELOG.md

## Crash check

Killed while: the picture's switch and Corners were being changed again and again, Settings open, a file just typed in; three times.
Files and unsaved text: the file held what was typed, and the next start opened it with that text.
Settings: `settings.json` was whole each time, and the next start had the picture and the tabs' height it said.
Left behind: nothing; the home folder held `history`, `session.json` and `settings.json` alone, before the next start and after it.

Not done as `README.md` says: Passenger runs only the folder it has open, which is the main one. The app's own windows and
`WindowsController` were run headless in a process of their own on a scratch `NIBBLES_HOME`, killed by its id, and started again
in a new process. `nibbles.exe` itself was not started. The test that did it is not kept.

## Review

Folder: `.claude/worktrees/background-picture-switch`, holding `main` at 5540106; `main` has nothing it lacks.

**Verdict: pass with findings.** No fault found in what the app does. Findings 1 and 2 are to be mended before the merge; 3 is the
owner's to accept.

Asks: A1 is R1 to R5, A2 is R6 to R11, A3 is Q1 and Q2 as built. R1 to R8, R10 and R11 hold by their evidence. R9 is unticked.

1. **R9 unticked: "colours stay" is held by no test, and is not so to the letter.** `ThemeBuilder.cs:167` gives the open tab the
   editor's colour for a flat shape and a tint for a rounded one, in the dark, where the palette fixes no `tab` (Dracula, Ledger,
   Orbit, Saffron, Sorbet, High Contrast); line 169 can move the chosen mark with it. Against the owner's words it holds: the answer to
   Q2 is the whole shape, "how a tab stands" included. But `ThemeWindowTests.cs:210` compares no colour, and `ThemeTests` holds only
   that both forms can be read. Mend: say the exception in R9, and a test step that no other brush changes with the shape.
2. **`docs/themes.md:42` says too much:** "High Contrast keeps its own" is so only while the system asks for it. Chosen by hand
   as the theme it takes Corners as any other (`Settings.cs:229`), which is what R7 says.
3. **The crash check is not the one `README.md` asks for.** `nibbles.exe` was never started, so its real start and end were not tried,
   and with the test not kept the four answers cannot be checked again. It says so openly. The risk is small: the feature
   keeps two plain settings through the existing `Settings.Save`, and starts nothing. It is a departure for the owner to accept, not
   a check that was done; the reason given (Passenger runs only its open folder) will meet every worktree, so the rule needs an answer.
4. **Small: a flat shape does not join the tab to the editor where the palette fixes `tab`:** Passenger, the default, in the
   dark (`passenger.json:17`, #22304D on #0F131C), Nightjar and Phosphor. No picture shows a chosen shape in the dark. Worth a look.
5. **Small: the places are proven through their one source, not each drawn.** `ThemeWindowTests.cs:111` sees Moss drawn before the
   switch, never names the welcome page's place, and never sees the frame's drawn first; the light and dark checks read the resource.
   It is enough for R2, as every `ThemeBackdrop` reads that one resource, but a step with Orbit would show both places.
6. **Small, the process:** a6ee80f changed `docs/STATUS.md` on the branch, and the ledger was never on `main`, so `main`'s count of
   open features does not see this one. "Being built" in `docs/STATUS.md` will land with the merge and must be moved then.

Looked at and found right: what a shape sets is read live everywhere (`WhatAThemeShapesFollowsTheTheme` passes, and the code's own
readers bind), so dialogs and popups follow as they do for a change of theme; both windows are tested for both settings. A kept value that is
unknown, null or in another case goes back to Theme on load; one put in past `Load` draws as the default shape and breaks nothing
(read, not tested). The tests put the settings file, the features and the theme back in `finally`.

Tests: `pwsh scripts/test.ps1`, Debug, Windows: 2188 passed, 0 failed, 60 skipped, of 2248; the rule tests are among them. Nothing for
`FLAKES.md`. Linux was not needed: no programs, paths, terminal or ssh. The five pictures were looked at, all in light.

Not checked: the running `nibbles.exe`, the crash check done again, a dialog or popup open while Corners changes, a picture in the
dark, and the 60 skipped tests (at least 52 of them need a real server, sudo or the network; the others were not looked into).

**Mended after the review** (main session, 2026-12-30): 1, R9 says the exception and `ThemeTests` holds that no other colour changes
with any shape; 2, `docs/themes.md`; 4, pictures in the dark of Passenger and Sorbet, square and soft, looked at and right: where a
theme fixes the open tab's colour it keeps it; 5, Orbit is seen drawn over the frame, the editor and the welcome page. 3 waits for the
owner, 6 for the close. Run again: the theme, theme window and rule tests, 392 passed.

## Audit

- Commits: 17a8585 (both settings and their tests), a3756f4 (the crash check), 61a4415 (the review, its findings mended); merged as
  9de84c1 on 2026-12-30, on the owner's yes ("Merge it"), given with the crash check as it was done (the review's 3). `main` had
  gained nothing since the review. Not pushed.
- Checked: as the Review and what was mended after it say. The whole suite was run once, on a3756f4.
- Not checked: `nibbles.exe` itself, by hand or in the crash check; a dialog or popup open while Corners changes; Linux; the whole
  suite since 61a4415, which changed tests and documents alone.
- Left open: how a crash check is run from a worktree, as Passenger runs only the folder it has open.
