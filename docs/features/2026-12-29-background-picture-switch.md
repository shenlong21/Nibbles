# The background picture and the corners, in Settings

status: refining
branch: feature/background-picture-switch

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-29) "in the appearance section of the settings, we should also be have an option for disabling the background image,"
- A2 (2026-12-29) "along with that the shape of the corners: soft, default, square, etc, what all of are there."

## Requirement

Approved by the owner: not yet

- [ ] R1 Settings, Appearance has a switch "Background picture", under "Light or dark", on by default: who changes nothing sees no change (A1)
- [ ] R2 Off, no theme's picture is drawn in any of its places (editor, welcome page, tool windows, frame), dark or light, a built-in theme's or the user's own; the theme's colours, shape, fonts and layout stay (A1)
- [ ] R3 Off, the picture's file is not read (A1)
- [ ] R4 Turning it off or on holds at once in every open window, with no restart, and is kept for the next start and when another theme is chosen (A1)
- [ ] R5 The row is greyed, and says why, while the theme in use has no picture (A1, Q1)
- [ ] R6 Settings, Appearance has a choice "Corners" with every shape there is: Theme (as the theme says; what a new install and a kept setting have), Default (`pill`), Card, Soft, Flat, Square, Stark, Glass (A2)
- [ ] R7 A chosen shape holds over every theme's own, in dark and light, and stays when another theme is chosen; Theme gives the theme's own back (A2)
- [ ] R8 It holds at once in every open window, with no restart, and is kept for the next start (A2)
- [ ] R9 It sets all that a shape sets: the corners, and the tabs' and headers' form and height; colours, fonts, layout and picture stay (A2, Q2)
- [ ] R10 While the system's high contrast is in force the row is greyed with the reason, and High Contrast keeps its own shape (A2)
- [ ] R11 A shape added later is in the choice by itself, or a test fails (A2)

## Questions

- Q1 What does the row do while the theme has no picture (Passenger, the default, has none)? — recommendation: greyed with
  the reason beside it, as "Light or dark" is for a theme that is dark only; the choice is kept for the next theme — answer:

- Q2 A shape today is more than corners: it also sets how tall tabs and headers are and how a tab stands. Does the choice
  take the whole shape, or the corners alone? — recommendation: the whole shape, as each was drawn to go together — answer:

## Design

(architect)

## Plan

(main session: file-level steps, one group a worker, no file in two groups)

## Review

(reviewer: verdict, each R item checked, rule tests run, findings)

## Audit

(commits, what was checked, what was not)
