# The background picture and the corners, in Settings

status: review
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
- [x] R9 It sets all that a shape sets: the corners, and the tabs' and headers' form and height; colours, fonts, layout and picture stay (A2, Q2) — evidence: Nibbles.Tests.Window.ThemeWindowTests.Corners_put_a_shape_over_every_theme_in_every_window_and_Theme_gives_its_own_back, Nibbles.Tests.ThemeTests (both forms of tabs)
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

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
