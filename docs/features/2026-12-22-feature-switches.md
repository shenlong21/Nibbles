# Feature switches, and the animations as the first of them

status: done
branch: feature/sidebar-slide

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-22) "I have added some animations in the nibbles ide while opening of the sidebars, and whicle collapsing of
  files in file explorer and code wrapping in the editor. Check for all of the changes according to the coding practices we
  follow and check if that is scalable and modular."
- A2 (2026-12-22) "What i am planning in future is that features will be modular, with all the added animations, user may
  not be wanting the animations, so we will toggle that off in the settings, but the heavy work will be here to toggle all
  the animations in sidebar, editor, files collapase, etc."
- A3 (2026-12-22) "So write this down as a detailed rule and maybe some tests too or hard requirements, to create the
  features as feature flags (even for animations), so one toggle and that feature is no longer being used."
- A4 (2026-12-22) "create the base for this toggle mechanism for animations and the overall base for the projects, and lets go"

## Requirement

Approved by the owner: 2026-12-22 ("create the base ... and lets go")

- [x] R1 (A1) — evidence: Findings F1 to F6; `PanelTests.A_side_opened_in_a_narrow_window_has_its_own_width_again_in_a_wide_one` (failed with F5 put back)
      The animation changes are read against the project's rules; what breaks one is named under Findings and fixed
- [x] R2 (A2, A3) — evidence: `FeatureSwitchTests.Turning_the_animations_off_ends_the_one_that_runs_and_on_again_brings_them_back` (a side and a fold under way), `The_working_ring_turns_only_with_the_animations_on` (one turning already); what it does not reach is in `docs/feature-switches.md`
      One setting, Animations, turns off every animation Nibbles makes, at once, with no restart
- [x] R3 (A2) — evidence: `FeatureSwitchTests.With_its_animation_off_*` (each switch, and the one over them), `The_animations_page_greys_each_one_while_they_are_all_off`; picture settings-animations-off
      The side panels, the folders and the code's folds each have a switch of their own under it
- [x] R4 (A3, A4) — evidence: `FeatureRulesTests.Every_feature_is_listed_and_has_one_switch_in_Settings_that_turns_it`, `A_feature_is_asked_of_and_turned_in_one_way`
      A feature is declared once and asked of in one way, whether it is an animation or a whole tool window
- [x] R5 (A3, A4) — evidence: `FeatureSwitchTests.A_command_whose_feature_is_off_is_in_no_menu_hears_no_keys_and_does_nothing`, `A_tool_window_whose_feature_is_off_has_no_button_and_cannot_be_shown`
      A feature that is off has no command, no keys and no tool window
- [x] R6 (A3) — evidence: `docs/feature-switches.md`, `FeatureRulesTests`
      The rule is written down, and tests fail what breaks it: a feature with no switch, an animation made outside the
      shared one, a new feature folder with no switch
- [x] R7 (A2) — evidence: `FeatureSwitchTests.With_its_animation_off_*`, `ExplorerFollowTests.A_file_far_down_a_folder_that_slides_open_is_brought_into_view`, `PanelTests.With_little_room_one_side_gives_way_as_the_other_slides_in_and_not_in_one_step`
      With the animations off the window ends as it does with them on: the same panels, widths, rows and folds

## Findings

What the review of the animation changes found (R1).

- F1 `external/passenger` was edited, which `docs/architecture.md` forbids, and its README still said "so far: none". The
  rows' places are private to `CodeEditor`, so it cannot be done from `Nibbles.Editor`. Now: the change stays
  in `CodeEditor.Folding.cs` and `CodeEditor.Rows.cs`, is listed in the README, and does nothing unless the app gives a time.
- F2 The same frame loop, clock and easing was written three times (`ToolHost`, `TreeFold`, `CodeEditor`), and the 180 ms
  twice. Now: one `Slide` in `Nibbles.Ui`; the editor takes its time from it and its easing from Avalonia.
- F3 Nothing could turn any of it off, and each place would have needed a check of its own. Now: `Slide` asks the feature.
- F4 `ToolHost` had gained ten fields a side and four methods of animation. Now: a `Slide` a side.
- F5 A fault: a side opened in a narrow window kept the narrowed width as its own, so a larger window no longer brought its
  width back, which `Fit` promises. Now: the side's own width is put back as it lands, and the room only limits it.
- F6 The tests looked at the middle of a slide after a guessed 30 ms, which fails on a slow machine
  (`docs/engineering-rules.md`, Tests). Now: they hold the clock.

## Questions

- Q1 Should the working ring stop with the animations? — recommendation: yes, "one toggle" means every one; the words
  beside it still say what is going on — answer: built so, for the owner to say otherwise

## Design

**A feature** (`Nibbles.Core/Features/Feature.cs`) is a name, a parent it goes off with, and whether it is on. All are
declared in `AppFeatures`, in Core, so that Ui, the editor and the App can each ask `AppFeatures.X.IsOn`; none of them can
reach the App's settings.

**Its switch** is a `ToggleSetting` in `Declared.cs` whose member has the feature's name. `FeatureSwitches` (App) puts the
settings in force: as a window is made and at each change. Nothing else turns a feature, and no `case` is added for one.

**An animation** is a `Slide` (`Nibbles.Ui/Motion`), made with the feature it belongs to. While that is off a run lands at
once, through the same callback that ends a slide, so whoever uses one writes no check and has one end state, not two.

**A feature with commands or a tool window** names itself on them (`AppAction.Feature`, `ToolWindow.Feature`). The command
is then in no menu or palette, hears no keys and does nothing; the window has no stripe button and cannot be shown.

## Plan

One group, built in the main session: the parts lean on one another and are small.

## Review

Reviewed 2026-12-22, the working tree against `b34e83f` (nothing committed). **Verdict: fail**, for V1 and V2; the rest can
follow. R2 and R7 are unticked: their evidence does not hold. "Seen" means run by the reviewer in a copy of the tree.

Faults:

- V1 (R7) The Explorer no longer brings the chosen file into view when its folder has to open. `ExplorerController.cs:184`
  asks once for `BringIntoView`, while `TreeFold.cs:74` gives the rows only the height come so far, so the tree cannot
  scroll far enough, and nothing asks again. Seen with the clock held: a folder of 90 files, the 86th opened, its row left at
  1625 in a view 664 high after the slide landed. With the animations off it is in view. On a slow frame it may work by
  chance. No test sees it.
- V2 (R2) A working ring that is already turning goes on turning after Animations is turned off: `WorkingRing.cs:82` asks
  only as it comes into view. Seen: its style is still there. R2, `CLAUDE.md` and `feature-switches.md` say "at once"; the
  test only makes new rings. "What no test sees" does not name it.
- V3 (R5) `AppAction.Feature` off leaves the command on screen in two places. A button made by `ActionButtons.Give`
  (`ActionButtons.cs:13`) stays and does nothing when pressed; the Git list (`MainWindow.SourceControl.cs:70`) asks `Can()`
  and not `Offered`. No command has a feature yet, so nobody meets it today, but the first one will.
- V4 (R4) `FeatureRulesTests.A_feature_is_asked_of_and_turned_in_one_way` lets the commonest breach through: the `(?!\))`
  meant for `nameof(Settings.X)` also passes `if (settings.Animations)`.
- V5 With both sides open and little room, the other side jumps as a slide lands. While it runs `ToolHost.Side.Taken` (:57)
  is the fitted width, after it the wanted one. Seen at 1200 wide, left 600, right 500: the left stays 600 through the slide,
  then goes to 340 in one frame. The end is the same with the animations off.
- V6 `FeatureRulesTests` turns the shared features off and on outside the window tests' thread, and xUnit runs classes side
  by side, so in one `dotnet test` run either can upset the other. Read, not seen: four runs of the two with `PanelTests` passed.
  The split run hides it, as the two were in different processes.

Small:

- V7 A side's splitter can be dragged while it slides, and the drag is lost (`ToolHost.cs:605`). Seen: 100 px dragged, landed at 280.
- V8 `ToolHost.ShowSide` (:531) brings the first offered window where none was; with every side window's feature off that is
  a bottom one.
- V9 A fold round one already folded does not slide (`FindSingleChangedRange` sees as many ranges as before), and a fold's
  slide under way runs out its 180 ms after its switch is turned off. Neither is written down.

Tests (Release, in parts): unit 669 passed. `Nibbles.Tests` 815 passed, 3 failed, 35 skipped. The failures:
`ProcessRulesTests.Every_ledger_has_a_status...` (this ledger's R6, since rewritten),
`TerminalTypingTests.ReadyAsyncWaitsOn...` and `PathCrumbsTests.A_click_on_the_empty_end...`; the last two passed when run
again alone, and nothing in this change touches them.

Not checked: the running app by hand, Linux, the Debug build, the whole suite in one process, a fold's slide with word wrap on.

### After the review (main session, 2026-12-22)

Every fault is fixed. The new tests for V1, V2, V3, V5, V7 and the second half of V9 were run on the reviewer's copy of the
code as it was, where each fails, and here, where each passes. The fixes themselves were not reviewed again.

- V1 `TreeFold.BringIntoView` opens the folders above the row at once, then scrolls.
- V2 `Feature.Changed`; a ring hears it while it is in a window.
- V3 `AppAction.Can` is false with the feature off, which every list asks; a button made by `ActionButtons` goes with it.
- V4 The rule passes only `nameof(Settings.X)`, and looks at `Held.X` too.
- V5 A side asks for as much of its width as it has come, so the other gives way along with it.
- V6 The rule test that turns the features runs on the window tests' thread, one at a time with them.
- V7 A splitter cannot be dragged while its side slides.
- V8 Only a window that stands at a side is brought. No test: no feature has a side window yet.
- V9 A fold's slide ends as its switch is turned off. The fold that does not slide is written in `feature-switches.md`.

## Audit

One commit on `feature/sidebar-slide` ("Side panels, folders and folded code slide, ..."), the animations and their switches
together: they are in the same files. Designed and built in the main session, without the architect and worker agents; the
reviewer read it once, before the fixes above.

Checked, on Windows in Release, after the fixes: the whole suite in four parts, 669 unit tests and 821 others passed, none
failed, 35 skipped (the real server's and the README's pictures). The pictures settings-animations-off, folder-sliding and
code-fold-sliding were looked at. An earlier run in six parts at once failed two tests of other features, which passed alone
and in this run (`tests/FLAKES.md`).

Not checked: the running app by hand, Linux, the Debug build, the whole suite in one process, a fold's slide with word wrap
on, what Avalonia's own theme moves.

Left: the 20 feature folders from before the rule have no switch yet (`FeatureRulesTests.BeforeTheRule`).
