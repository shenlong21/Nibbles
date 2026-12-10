# Passenger's window parts: rows, following, scrollbars, tool window options

status: done
branch: feature/passenger-window-parts

## Asks

The owner's words, as said, dated. Only ever added to.

- A1 (2026-12-10) "we make a release first and then we start from the feature difference we made and after that after the
  bug fixes the language supports. Also we have only diff-ed the passenger's feature, diff the UI features too. Like every
  panel have the move to, in the passenger theme's explorer active file don't have the rounded borders as in passenger. So
  diff those, all of those."
- A2 (2026-12-10) "okay, lets go with the next task." (after 0.1.2: the differences from Passenger, `docs/passenger-diff.md`,
  its "What to do first" 1 to 5)
- A3 (2026-12-10) "Yes, approve" (the requirement, with the recommended answers to Q1 to Q5)
- A4 (2026-12-10) On the Design's open points: Move to "Any of six places", sizes "The area's size", square and stark
  rows "Their corner size", the tabs' marks "Later, own ledger".

## Requirement

Approved by the owner: 2026-12-10 ("Yes, approve"), with the recommended answer to each question

The chosen row (A1, "the rounded borders")

- [x] R1 A chosen row in every list and tree (Explorer, Source Control, Problems, Find, Structure, History, Connections, the palette) is a wash inset from both sides of the list and rounded, with its accent bar inside the rounding, as in Passenger's pictures; the row under the pointer has the same shape in the hover colour. (A1) — evidence: RowTests.A_chosen_tree_row_is_a_rounded_wash_inset_from_both_sides (Explorer tree, dark and light, chosen and hovered, wash, corner pixel, mark between the corners), RowTests.A_chosen_row_of_a_list_has_the_same_shape (the shared `rows` list style all those lists take; PanelTests holds each list's class), pictures rows-explorer-passenger-dark/light, rows-explorer-hover-passenger-dark/light, rows-list-passenger-dark (tested on the Explorer tree and a `rows` list, not window by window)
- [x] R2 Each built-in theme's shape sets that rounding (none where a theme has square corners). (A1) — evidence: RowTests.EachThemesShapeSetsTheRowCorner (every built-in palette, glass 0), picture rows-explorer-glass
- [x] R3 A rule test fails a list or tree row that draws its own selection instead of the shared style. (A1) — evidence: DesignRulesTests.RowsAreChosenOnlyByTheSharedStyle, DesignRulesTests.WhatAThemeShapesFollowsTheTheme (learnt `Inset.Tree`)

The Explorer follows the file in front (A1, "explorer active file")

- [x] R4 When a file's tab comes to the front (opened, clicked, Ctrl+Tab, Back), the Explorer opens its folders, chooses its row and scrolls it into view, without taking the keys from the editor. (A1) — evidence: ExplorerFollowTests.A_file_opened_is_chosen_with_its_folders_open_and_in_view_while_the_editor_keeps_the_keys, ExplorerFollowTests.A_tab_clicked_Ctrl_Tab_and_Back_each_choose_the_files_row, ExplorerFollowTests.A_file_outside_the_folder_and_a_filter_with_words_leave_the_tree_as_it_was, picture explorer-follows (cb4fb25)
- [x] R5 A setting, Always Select Opened File, on by default, turns it off, as Passenger's does. (A1) — evidence: in Settings, ExplorerFollowTests.With_the_setting_off_the_tree_is_left_and_Locate_still_works, ExplorerFollowTests.The_setting_is_on_at_first_and_its_check_box_flips_and_keeps_it (cb4fb25); the Explorer's Options item: ExplorerFollowTests.The_Explorers_Options_item_flips_the_setting_and_shows_it_ticked (G3)

Scrollbars (A2)

- [x] R6 Every scrollbar is thin and rounded, has no arrows, and shows its track only while the pointer is over it; Passenger's sizes (14 in the editor, 10 elsewhere) as tokens. (A2) — evidence: ScrollBarTests.A_scrollbar_is_thin_and_rounded_with_no_arrows_and_a_track_only_under_the_pointer, ScrollBarTests.The_editors_bar_is_broader, pictures scrollbars-rest/hover-passenger-dark/light, DesignRulesTests.ScrollBarsAreStyledInOnePlace
- [x] R7 The editor's marks (problems, changes, the caret) stay readable in the editor's scrollbar. (A2) — evidence: ScrollBarTests.EditorMarksStayReadable (every stripe mark, the error's among them, inside the 14-wide track, which runs the bar's height; the error's pixel is red), pictures editor-stripe-passenger-dark/light

A tool window's Options (A1, "every panel have the move to")

- [x] R8 Every tool window's header has a ⋮ Options button, after its own buttons and before Hide; a right click on its stripe button opens the same menu. (A1) — evidence: ToolWindowOptionsTests.Every_header_has_its_own_buttons_then_Options_then_Hide_and_the_stripe_button_opens_the_same_menu (all eight windows), pictures options-explorer-dark/light
- [x] R9 Options holds the window's own items, then Move to (the six places: Left Top, Left Bottom, Right Top, Right Bottom, Bottom Left, Bottom Right, the one it is in ticked), Maximize or Restore Size, and Hide. (A1) — evidence: ToolWindowOptionsTests.Options_holds_the_windows_own_items_then_Move_to_Maximize_Reset_Layout_and_Hide (items in order, the six places with the current one ticked, Maximize becomes Restore Size, greyed while the window is away, Hide)
- [x] R10 Move to puts the window and its stripe button in that place at once, and the window keeps its size there. (A1) — evidence: ToolWindowOptionsTests.Move_to_puts_the_window_and_its_button_in_the_place_and_keeps_the_sizes, ToolWindowOptionsTests.A_window_moved_to_a_place_that_is_taken_takes_it_and_the_other_keeps_its_button, pictures moved-explorer-right, moved-problems-left
- [x] R11 Where a window was moved is kept across restarts and over the theme's layout; Options has Reset Layout, which brings back the theme's places. (A1) — evidence: ToolArrangementTests (all), SessionTests.WhereTheWindowsWereMovedIsKeptByNameAndComesBack, ToolWindowOptionsTests.Where_a_window_was_moved_is_kept_over_a_restart_and_a_theme_until_Reset_Layout (restart through the saved session, another theme, Reset Layout from the menu)
- [x] R12 A double click on a tool window's header maximizes it; another restores it. Any place can be maximized, not only the bottom one. (A2) — evidence: ToolWindowOptionsTests.A_double_click_on_a_header_maximizes_its_area_and_another_restores_it_in_any_place (left, right and bottom; the size kept is the one from before), picture maximized-explorer
- [x] R13 Source Control's ··· menu becomes this Options menu (one kind of menu button for every window). (A1) — evidence: ToolWindowOptionsTests.Source_Controls_menu_is_its_Options_with_Pull_Push_Fetch_and_Stash, Source_Control_has_nothing_of_its_own_in_Options_without_a_repository, ToolWindowRulesTests.OneMenuButtonForEveryWindow, picture options-source-control

The window that has the keys (A2)

- [x] R14 The tool window that holds the keys shows Passenger's chosen mark on its header; moving the keys to the editor or another window moves the mark. (A2) — evidence: ToolWindowOptionsTests.The_window_that_has_the_keys_shows_the_mark_on_its_header_and_no_other_does (the Explorer, none for the editor, Problems, the terminal), pictures focus-mark-explorer, focus-mark-problems, focus-mark-terminal (the tree itself takes no focus in the headless window, so the Explorer is tested with its filter box)

For every item: a window test and a picture beside Passenger's, in the Passenger theme dark and light.

## Questions

- Q1 Is this the right first piece: the five window items above, then the popups, title bar and status bar
  (`passenger-diff.md`, "What to do first" 6 and 7) as the next ledger, then the feature list's short list
  (`passenger-features.md`)? — recommendation: yes; these five are seen on every screen and are each small. — answer: yes (owner, 2026-12-10)
- Q2 Dragging a window, floating it, or opening it as its own window or an editor tab (Passenger's View Mode): still not
  (decision 14), Move to only? — recommendation: Move to only; decision 14 stands. — answer: Move to only (owner, 2026-12-10)
- Q3 Is a moved window kept over every theme (R11), or does each theme keep its own arrangement? — recommendation: one
  arrangement over every theme, as Passenger does, with Reset Layout to go back to the theme's. — answer: one arrangement over every theme, with Reset Layout (owner, 2026-12-10)
- Q4 Does Always Select Opened File go in Settings, in the Explorer's Options menu, or both? — recommendation: both, as
  Passenger has it; the Explorer's Locate button stays for when the setting is off. — answer: both, Locate kept (owner, 2026-12-10)
- Q5 Several windows in one place with tabs at its foot (Passenger has it; Nibbles shows one at a time): now, or later?
  — recommendation: later, its own ledger; Move to works without it (a window moved to a taken place takes it, and the
  stripe switches between them as now). — answer: later, its own ledger (owner, 2026-12-10)

## Design

Written 2026-12-10, by the architect, from Passenger `a5b028d48` and Nibbles at `4e6382c`.

**Said first:**

- **R9's six places cross the two kinds of view.** Today a side window's view must be a `PanelView` with a header made by
  the dock (`ToolPane`), and a bottom one's a `BottomView` that draws its own bar. `ToolHost.SpotOf` refuses to put either in
  the other's place. "The six places" for every window means both kinds must be able to stand anywhere. This design does
  that with one shared header (`ToolHeader`, below) and a pane in every place. The other reading, moving side windows only
  among the four side places and bottom ones between the two bottom places, would be much smaller. That would be a change
  to R9, so it is the owner's call (open point 1).
- **"Beside Passenger's, dark and light" cannot be met fully.** Passenger's own pictures (`site/images/*-dark.webp`) are of
  its dark theme only. The light pictures can be compared with Passenger's shapes and parts, not its colours (open point 2).
- **R10 "keeps its size":** sizes belong to an area (the left side's width, the right side's, the bottom panel's height),
  as in Passenger (`DockHost.Move` keeps `leftWidth`, `rightWidth`, `bottomHeight`). A moved window shows at the size its new
  area has, or had when it was last open. Nothing is resized by a move. Moved back, it has its old area's size again. If the
  owner meant a size kept for each window, that is more than Passenger does (open point 3).
- **The cause of the edge-to-edge row (measured by G1, `RowTests`):** the tree was inset 4 on both sides already (row at
  x 44 in a tree at 40), but its row's border had `CornerRadius` 0. The template's border binds `CornerRadius` with
  `{TemplateBinding}` to the item, whose own corners were never set, and a template binding outranks a style setter, so the
  style `TreeViewItem /template/ Border#PART_LayoutRoot { CornerRadius = Radius.Control }` never applied. The list rows
  were right because their style sets the item's own corners. Fixed by setting `CornerRadius` on the `TreeViewItem` itself
  (`RowCorner`).

### How it works

**The chosen row (R1–R3), all in `Nibbles.Ui`**

- A new shared control, **`ChosenMark`** (`Controls/ChosenMark.cs`), is Passenger's `ChosenMark` made smaller:
  - It draws a bar `Hairlines.Marker` broad, with rounded ends, along one side (`Side`), kept clear of the host's corners
    (`Corners`, bound to the host's `CornerRadius`). The brush is `ChosenMarkBrush`, given by a style.
  - It replaces `Border.chosenMark.side` in the `TreeViewItem` and `:is(ListBox).rows ListBoxItem` templates (Styles.axaml)
    and on the stripe button (App.axaml).
  - The mark then follows each theme's corners by itself, so `Inset.RowMark` (a fixed 0,6) goes.
  - Tabs keep their `chosenMark.foot` for now (open point 6).
- **What a theme's shape sets:** `ThemeShape` gains `Row` (a row's corners, by default the shape's `Control`; glass 0,
  square 2, stark 4) and `RowInset` (by default `Insets.Tree`).
  - `Themes.cs` publishes them as `ResourceKeys.RowCorner` and `ResourceKeys.RowInset`.
  - `Styles.axaml` takes `{DynamicResource RowCorner}` for the tree row's `PART_LayoutRoot` and the list row, and
    `{DynamicResource RowInset}` as the `Padding` of every `TreeView` and `.rows` list.
  - `ExplorerView.axaml` drops its own `Padding`.
- **Hover:** `TreeViewItem:pointerover` gets the same wash shape in `HoverBrush`. Today only the list rows have a hover.
- **R2 for each built-in theme:** each theme's shape decides the corners, so no palette is edited.
- **R3, a rule** in `DesignRulesTests`, `RowsAreChosenOnlyByTheSharedStyle`. It fails:
  - a `:selected` or `:pointerover` style, or a `Template`, for `ListBoxItem` or `TreeViewItem` outside `Nibbles.Ui/Styles.axaml`;
  - C# that sets a row's `Background` or `CornerRadius`, or names `BrushKeys.Selection` or `BrushKeys.Hover`, outside `Nibbles.Ui`;
  - a list or tree given its own `Padding`.

  `WhatAThemeShapesFollowsTheTheme` also learns `Inset.Tree`/`Insets.Tree`.

**The Explorer follows the file in front (R4, R5)**

- `ExplorerController.Follow()` is called from `ShowActive` in `MainWindow.axaml.cs`, beside `structure.Follow()`. Every
  way a tab comes to the front goes through it: opened, clicked, Ctrl+Tab, Back.
- `Follow` and the Locate button share one walk, `Reveal(path, clearFilter)`, taken out of `SelectOpened`. It opens the
  folders, sets `tree.SelectedItem` and posts `BringIntoView`. Nothing is focused, so the editor keeps the keys.
- **When it does nothing:**
  - the setting is off;
  - no editor tab is in front (a terminal, a diff, Untitled);
  - the file is outside the folder;
  - the filter has words (the person's filter is not cleared; Locate still clears it, as now).
- **When the Explorer is hidden:** the row is still chosen. The Explorer's `ToolWindow.Shown` calls `Follow` again so the
  row is scrolled to when the Explorer opens (wired by G3).
- **The setting:** `Settings.AlwaysSelectOpenedFile`, on by default. `IExplorerHost` gains `FollowsEditor { get; set; }`,
  which saves the settings and follows at once when turned on.
- **Where it is set:**
  - Settings has a check box for it (`SettingsWindow`, beside the other window choices).
  - `ExplorerController.OptionItems()` gives the Explorer's own Options item, `ListMenus.Toggle("Always Select Opened File", …)`.
  - The Locate button stays.

**Scrollbars (R6, R7), all in `Nibbles.Ui`**

- **One look for every scrollbar,** in a new `src/Nibbles.Ui/ScrollBars.axaml`, included by `Styles.axaml`. It takes the
  shape of Passenger's `ControlThemes.axaml` lines 30–150, written as selector styles (decision 13):
  - the template is a `Track` of a thumb and two page areas, with no arrow buttons;
  - the bar is `Sizes.ScrollBar` (10) and the thumb `Sizes.ScrollThumb` (6), broadening to `Sizes.ScrollThumbHover` (8);
  - the thumb is at least `Sizes.ScrollThumbLeast` (24) long and rounded by `Radii.Thumb` (4);
  - the track is transparent, and shows in a new `ScrollTrackBrush` (`BrushKeys.ScrollTrack`, made in `ThemeBuilder`)
    only under the pointer;
  - the thumb takes the existing `ThumbBrush` and `ThumbHoverBrush`.
- **The editor's bar** is `ScrollBar.stripe:vertical` at `Sizes.EditorScrollBar` (14). `stripe` is the class Passenger's
  `CodeEditor` gives its bar, and it is added to `StyleClasses` with the same word.
- **R7:** the editor draws its marks itself on `StripeTrack`. Without the arrows, the track runs the bar's whole height.
  `FindBar`'s margin moves from `Sizes.Stripe` to `Sizes.EditorScrollBar` so it stays clear of the bar.
- The terminal draws no scrollbar, so there is none to change there.

**A tool window's Options (R8–R13), and the window that has the keys (R14)**

- **One header for every tool window,** a new shared control **`ToolHeader`** (`Nibbles.Ui/Controls/ToolHeader.cs`):
  - It is made from `ToolbarRow`/`ShrinkingRow` and holds the title, any parts after it, the window's own buttons, ⋮
    Options (`ToolButtons.Glyph(IconKeys.More, …)`, upright) and Hide, in that order.
  - Its height comes from `ResourceKeys.HeaderHeight`, the title's margin from `ResourceKeys.ToolTitle`, and it has the
    class `toolHeader`.
  - A `ChosenMark` lies along its top.
  - It raises `HideRequested`, `OptionsRequested(Control at)` and `MaximizeRequested`. The last comes from a double click
    on the header that is not on one of its buttons, as Passenger's `ToolPane` does.
  - `Hide()` raises `HideRequested`, so the Options menu's Hide and the header's Hide button take one path.
  - Its words (Options, Hide) are constants on `ToolHeader`. `DockingWords` reuses them.
  - **Where it is used:** `BottomView.AddBar` keeps its signature and builds a `ToolHeader` over its hairline, exposed as
    `BottomView.Header`. `ToolPane` builds its header as a `ToolHeader`.
- **R14:** a style in `Styles.axaml` shows the header's `ChosenMark` while its window's host (class `toolWindow`: a
  `ToolPane`, a `BottomView`) has the keys inside it (`:focus-within`). This is Passenger's Shell.axaml rule. Nothing
  tracks focus in code.
- **A pane in every place:** `BottomArea` holds two `ToolPane`s side by side, as `SideArea` holds two one above the other.
  (The worker may merge the two into one area with an orientation.)
  - A pane hides its own header when its view is a `BottomView`, which brings its own.
  - A `PanelView` at the bottom gets the pane's header.
  - `ToolHost.Add` still refuses a view that is neither kind. `SpotOf` stops refusing the other kind's places.
  - `ToolWindow.Place` now names only the kind of view and its first place. Everything else asks the window's spot:
    - the stripe's group (top for a side place, foot for a bottom place);
    - `OpenSide`, `ShowSide`, `Bottom`;
    - `MainWindow.Session`'s restore.
- **Options** comes from `ToolHost.ShowOptions(window, at, atPointer)`, a `MenuFlyout` made only with `ListMenus` and
  `MenuChoice`. It opens from ⋮ (down from it, as Passenger places it) and from a right click (`ContextRequested`) on the
  window's stripe button, which `Stripe.Add` is given. Its items, in order:
  1. the window's own items (`ToolWindow.Options`, a `Func<IReadOnlyList<Control>>`), then a separator;
  2. **Move to**, a submenu of six `MenuChoice`s, the current one ticked;
  3. **Maximize** or **Restore Size**, greyed while the window does not show;
  4. **Reset Layout** (open point 4);
  5. a separator, then **Hide** while the window shows.

  The words live in a new `Docking/DockingWords.cs`.
- **R10, `ToolHost.Move(id, spot)`:**
  - A size that is maximised is given back first.
  - The window and its stripe button go to the new spot. If the window showed, it shows there and takes the spot; the
    window that stood there is put away but keeps its stripe button (the answer to Q5). The spot it left is left empty.
  - Area sizes are kept as they are.
- **R11, kept across restarts and over every theme:**
  - New pure logic in Core, `Theming/ToolArrangement.cs`. A window's place is the person's move, else the theme's place,
    else the first place of its kind. `Move` and `Reset` change it, and the names of windows this version lacks are kept.
  - It is kept in `session.json` as `WindowLayout.Moved` (window id to `ToolSpot`, written by name through a
    `JsonStringEnumConverter` on `ToolSpot`).
  - `MainWindow.Layout.FollowTheme` arranges the theme's places with the moves over them.
  - **Reset Layout** is an `AppAction` ("Reset Layout", in the menu and the palette; Options runs the same action). It
    clears the moves, arranges by the theme, then calls `OpenAsThemeSays` (the theme's sizes and open windows).
- **R12, maximize any place:** `ToolHost.ToggleMaximised(window)` replaces the bottom-only version.
  - A side window's side is widened to the most `Fit` allows (the editor keeps `EditorKeeps`). A bottom window's panel is
    made as tall as it may be, as now.
  - The sizes from before are held. `SideWidth`, `RightWidth` and `BottomHeight` give those back while maximised, so the
    session never keeps a maximised size.
  - Restore, Move, Hide and Reset Layout give the sizes back.
  - The existing `MaximisePanel` action becomes "Maximize Tool Window". It acts on the tool window that has the keys, else
    the bottom one that shows.
- **R13:** `GitPanel` loses its rotated ··· button and its `Actions`. `GitPanel.OptionItems()` returns Pull, Push, Fetch, a
  separator and Stash Changes…, or nothing while there is no repository. The Source Control `ToolWindow` declares
  `Options = gitPanel.OptionItems`.
- **Wiring in `MainWindow.ToolWindows.cs`:** Explorer gets `Options = explorer.OptionItems` and `Shown = explorer.Follow`;
  Source Control as above.

### Shared parts, and where state is kept

| Part | Where | Reuses or extends |
|---|---|---|
| `ChosenMark` | `Nibbles.Ui/Controls` (new) | replaces `Border.chosenMark.side`; Passenger's `ChosenMark` |
| `ToolHeader` | `Nibbles.Ui/Controls` (new) | `ToolbarRow`, `ShrinkingRow`, `ToolButtons.Glyph`, `ChosenMark`; used by `BottomView` and `ToolPane` |
| Row corner and inset | `ThemeShape.Row` and `RowInset`; `ResourceKeys.RowCorner` and `RowInset` | `Themes.cs` publishes them as it does the other shape resources |
| Scrollbar look | `Nibbles.Ui/ScrollBars.axaml` (new) | tokens: `Sizes.ScrollBar`, `EditorScrollBar`, `ScrollThumb`, `ScrollThumbHover`, `ScrollThumbLeast`, `Radii.Thumb` (in `Design/*.cs` and `Tokens.axaml`); brush: `BrushKeys.ScrollTrack` |
| Options menu | `ToolHost.ShowOptions`, `DockingWords` | `ListMenus.Item`, `Toggle`, `Sub`, `MenuChoice.Of` |
| Arrangement | `Nibbles.Core/Theming/ToolArrangement.cs` (new) | `ToolSpot`, `ThemeLayout` |
| New keys | `StyleClasses.ToolHeader`, `ToolWindow`, `Stripe` (= "stripe") | no new icon: `IconKeys.More` (⋮) and `Minimize` exist |

**Where state is kept:**

- the moved arrangement: `session.json`, `WindowLayout.Moved`;
- Always Select Opened File: `settings.json`, `Settings.AlwaysSelectOpenedFile`;
- the size held while maximised: in memory only.

### R item and its proof

Pictures are `Rig.Shot`, in the Passenger theme, dark and light, set beside `passenger/site/images/*-dark.webp`.

| R | Test | Picture |
|---|---|---|
| R1 | `Window/RowTests`: in the Explorer, Problems, Find, Source Control, Structure, the palette (and History, Connections where the test can fill them), choose a row, then check: <br>• the wash's left edge is `RowInset.Left` in from the list's, its right edge at least `RowInset.Right` in;<br>• its `CornerRadius` is the theme's `RowCorner`;<br>• the mark's `Bar` lies between the corners;<br>• in the drawn frame, the pixel at the wash's corner is not the selection colour while the pixel one corner in is;<br>• the same for the row under the pointer, in `HoverBrush`. | `rows-<window>-passenger-dark/light` |
| R2 | `RowTests.EachThemesShapeSetsTheRowCorner`: for each built-in palette, the applied `RowCorner` is its shape's `Row`; glass is 0 | `rows-explorer-glass` |
| R3 | `DesignRulesTests.RowsAreChosenOnlyByTheSharedStyle` (rule); `WhatAThemeShapesFollowsTheTheme` extended | |
| R4 | `Window/ExplorerFollowTests`: open, click a tab, Ctrl+Tab, and Back each choose the file's row with its folders open and the row in view, while the keys stay in the editor (`FocusManager`); an outside file and a filter with words leave the tree as it was | `explorer-follows-passenger-dark/light` |
| R5 | `ExplorerFollowTests`: with the setting off, Ctrl+Tab leaves the tree and Locate still works; the Settings check box flips and keeps the setting (`settings.json` read again). G3 adds: the Explorer's Options item flips it too. | |
| R6 | `Window/ScrollBarTests`: <br>• a long Explorer: its bar is 10 wide, has no line buttons, a rounded thumb, and a transparent track that turns `ScrollTrackBrush` under the pointer;<br>• the editor's bar is 14 wide.<br>Rule `ScrollBarsAreStyledInOnePlace`: no `ScrollBar` template, width or brush outside `ScrollBars.axaml`. | `scrollbars-rest`, `scrollbars-hover`, dark and light |
| R7 | `ScrollBarTests.EditorMarksStayReadable`: a file with an error, a changed line and the caret has every `StripePoint` inside the 14-wide bar and `StripeTrack` spans its height; the pixel at an error mark is the error colour | `editor-stripe-passenger-dark/light` |
| R8 | `Window/ToolWindowOptionsTests`: every window's header has its own buttons, ⋮, then Hide, in that order; a right click on its stripe button opens a menu with the same items as ⋮ | `options-explorer`, `options-problems` |
| R9 | `ToolWindowOptionsTests`: the items in order, as listed in How it works; the six places, the current one ticked; Maximize becomes Restore Size once used | |
| R10 | `ToolWindowOptionsTests`: <br>• Explorer to Right Top is in the right side, its button on the right stripe, it still shows, and the side widths are unchanged;<br>• Problems to Left Bottom stands under the left side's upper window with its own bar, and the pane's header is hidden;<br>• Source Control to Left Top, where the Explorer is, takes the place and the Explorer's button stays. | `moved-problems-left`, `moved-explorer-right` |
| R11 | Unit `ToolArrangementTests` (moves over the theme over the first places, Reset, unknown names kept, written by name); `SessionTests` round trip; window: moved, `Rig.Reopen`, still moved; another theme, still moved; Reset Layout, back to the theme's | |
| R12 | `ToolWindowOptionsTests`: double-clicking the Explorer's header widens the left side to its most and double-clicking again restores it; the same for Problems at the bottom and the right side; the kept session has the size from before | `maximized-explorer` |
| R13 | `ToolWindowOptionsTests`: Source Control's header has no ···, and its Options start with Pull, Push, Fetch, Stash Changes…; rule `ToolWindowRulesTests.OneMenuButtonForEveryWindow` (`IconKeys.More` is used only by `ToolHeader`) | `options-source-control` |
| R14 | `ToolWindowOptionsTests`: <br>• focus the Explorer's tree: its header's mark shows and no other does;<br>• focus the editor: none shows;<br>• focus the terminal: the Terminal's shows. | `focus-mark-explorer`, `focus-mark-terminal` |

`PanelTests` (row heights, icon alignment, the bottom bar) and `ThemeLayoutTests` must still pass unchanged.

### Build groups

No file is in two groups. **G1 and G2 run together. G3 starts when G1 has landed, and wires G2's items as its last step.**

- **G1, the design system (R1–R3, R6, R7; the parts G3 needs: `ToolHeader`, the mark's style).**
  - Ui design and keys: `src/Nibbles.Ui/Design/Sizes.cs`, `Insets.cs`, `Radii.cs`, `Tokens.axaml`, `ThemeShape.cs`;
    `src/Nibbles.Ui/Keys/StyleClasses.cs`, `ResourceKeys.cs`.
  - Ui controls and styles: `src/Nibbles.Ui/Controls/ChosenMark.cs` (new), `ToolHeader.cs` (new), `BottomView.cs`;
    `src/Nibbles.Ui/Styles.axaml`, `ScrollBars.axaml` (new).
  - Theming: `src/Nibbles.Core/Theming/BrushKeys.cs`, `ThemeBuilder.cs`.
  - App and editor: `src/Nibbles.App/Ui/Themes.cs`, `App.axaml`, `Explorer/ExplorerView.axaml`;
    `src/Nibbles.Editor/FindBar.cs`.
  - Tests: `tests/Nibbles.Tests/DesignRulesTests.cs`, `Window/RowTests.cs` (new), `Window/ScrollBarTests.cs` (new).
  - Docs: `docs/look.md`, `docs/side-panels.md` (the header's ⋮ and mark, the shared row inset, the scrollbar).
- **G2, the Explorer follows (R4, R5).**
  - Code: `src/Nibbles.App/Explorer/ExplorerController.cs`, `IExplorerHost.cs`; `Shell/MainWindow.Explorer.cs`,
    `Shell/MainWindow.axaml.cs`; `Settings.cs`; `Preferences/SettingsWindow.cs`.
  - Tests: `tests/Nibbles.Tests/Window/ExplorerFollowTests.cs` (new).
- **G3, tool windows (R8–R14).**
  - Docking: `src/Nibbles.App/Docking/ToolHost.cs`, `ToolPane.cs`, `ToolWindow.cs`, `Stripe.cs`, `SideArea.cs`,
    `BottomArea.cs`, `DockingWords.cs` (new).
  - Shell: `Shell/MainWindow.ToolWindows.cs`, `MainWindow.Actions.cs`, `MainWindow.Layout.cs`, `MainWindow.Session.cs`.
  - Source Control: `SourceControl/GitPanel.cs`.
  - Core: `src/Nibbles.Core/Theming/ThemeLayout.cs`, `ToolArrangement.cs` (new); `State/Session.cs`.
  - Tests: `tests/Nibbles.Tests/Window/ToolWindowOptionsTests.cs` (new), `Window/Rig.cs` (double and right click),
    `ToolWindowRulesTests.cs` (new); `tests/Nibbles.UnitTests/ToolArrangementTests.cs` (new), `SessionTests.cs`.
  - Docs: `docs/passenger-decisions.md`, `docs/architecture.md`.
  - **Passenger decisions to write** (G3, in `passenger-decisions.md`):
    - Themes, "A layout's places hold while its theme does": now the person's moves stand over every theme.
    - Docking: Move to only (14 stands: no drag, View Mode or float); Options' Hide only, no Close or Auto Hide; one window
      a place, tabs at a place's foot later.
    - Reset Layout's name (Passenger: Restore Default Layout, Shift+F12).

### Risks

- **Two kinds of view in every place.** A `BottomView` at a side is narrow: its bar's parts must give way (`ShrinkingRow`).
  No built-in layout puts a window in the other kind's place, so themes do not change.
- **A bottom window's `Shown` takes the keys** (the terminal starts). If it is moved to a side and reopened at start,
  `Restore` must place it without `Shown` (`ToolHost.Place`), or the terminal steals the keys at startup.
- **Maximize** today acts on the bottom panel only and is in the menu as "Maximise Bottom Panel". Its name, what it acts
  on, and the sizes the session keeps all change. Restore must come before any move, hide or reset.
- **R14:** a click on a file in the Explorer opens it and `ShowActive` gives the editor the keys, so the mark leaves the
  Explorer at once. That is right (the editor has the keys), but it may surprise. An open popup (the palette) takes the
  mark too.
- **R4:** opening folders down a large tree on every tab switch, and making sure a chosen row by code never opens a file
  (it should not: only `ListKeys` clicks and Enter open one).
- **`session.json` is shared by every window** (decision 8). The arrangement kept is the one of the last window to save.
- **Rows:** the inset could move row icons out of line with the bars above (`PanelTests` hold this). The bar overlays a
  row's end, as in Passenger.

### Open points

1. Move to across kinds (R9 as written, designed here) or within a kind only (smaller). The owner's call.
2. Passenger has no light pictures: light is compared by shape only.
3. Sizes per area (Passenger's, designed here) or per window.
4. Where Reset Layout sits in Options: designed as an item after Maximize. It could be the foot of Move to instead.
5. Square and stark shapes: their rows designed rounded 2 and 4 (their `Control`). Should they be 0, as glass is?
6. The editor tabs' and `PanelTabs`' marks stay `Border.chosenMark.foot`. Should they move to `ChosenMark` in a later
   piece, so there is one mark everywhere?

Answers (owner, 2026-12-10): 1 across kinds, any of the six places; 3 sizes per area; 5 their corner size (2 and 4);
6 later, its own ledger. Decided by the main session as designed: 2 light by shape only; 4 Reset Layout after Maximize.

## Plan

Three workers, each owning only its group's files as the Design's **Build groups** list them; no file is in two groups.

1. **G1 and G2 together.**
   - G1 (design system): R1, R2, R3, R6, R7, and `ToolHeader` and the mark's style ready for G3. It first takes a
     picture and measures why rows run edge to edge, writes the cause here, then fixes it.
   - G2 (Explorer follows): R4, R5, without the Explorer's Options item (G3 adds it).
   - Each runs its own tests and the rule tests (`DesignRulesTests`, `KeyRulesTests`, `PanelTests`, `LayeringTests`),
     commits on this branch, and ticks only what it proves.
2. **G3 after G1 has been committed:** R8 to R14, the Explorer's Options item for R5, the decisions in
   `passenger-decisions.md`, `architecture.md`.
3. **Whole suite** (`dotnet test Nibbles.slnx -c Release`), then the `reviewer`.

(main session: file-level steps, one group a worker, no file in two groups)

## Review

Reviewed 2026-12-10 by the reviewer, `51e28d8..72cc4e0`, against A1 to A4 and the Requirement.

**Verdict: pass with findings.** No finding blocks.

**Asks against R items.**
- A1 is covered: the rounded chosen row is R1 to R3, the Explorer's active file is R4 and R5, and "every panel have the move to" is R8 to R13.
- A2 is covered: the scrollbars are R6 and R7, the key mark is R14, and maximize anywhere is R12.
- A3 and A4 are the owner's answers. They are carried into the Design's open points and the items.
- No ask lacks an item.

**Each R item.** For each one I opened the named test, read what it asserts and looked at the named pictures.
- R1: holds for shape. The Explorer tree is tested dark and light, chosen and hovered: inset on both sides, the theme's corner, the corner pixel, and the mark between the corners. A bare `rows` list is tested too. The other lists are shown to take `rows` by `PanelTests`/`DesignRulesTests`, not window by window, as the evidence says. The colour is not Passenger's (finding 3).
- R2: holds. Every built-in palette is checked, and Phosphor (glass) is 0.
- R3: holds. `RowsAreChosenOnlyByTheSharedStyle` is a real rule over axaml and C#.
- R4: holds. Open, tab click, Ctrl+Tab and Back are each asserted with the editor keeping the keys. The outside file and the filter are tested.
- R5: holds. The setting is on by default, the Settings check box keeps it (settings.json read again), the Options item is ticked and flips it, and Locate works with it off.
- R6: holds. Bar 10, thumb 6 then 8, least 24, `Radii.Thumb`, no line buttons, the track transparent and then `ScrollTrackBrush`; the editor's bar is 14. The rule `ScrollBarsAreStyledInOnePlace` holds it.
- R7: holds. Every stripe mark is inside the 14-wide track, the track runs the bar's height, and the error pixel is red.
- R8: holds. All eight windows end their headers with Options then Hide, and the stripe right click gives the same menu.
- R9: holds. The items are in order, the six places are named, the current one is ticked, Restore Size replaces Maximize once used, Maximize is greyed while away, and Hide is there.
- R10: holds. Explorer to Right Top (by the menu, sizes unchanged), Problems to Left Bottom and Explorer to Bottom Right (by `ToolHost.Move`), and a taken place taken. The pictures show a narrow side cutting a bottom bar's tab (finding 2).
- R11: holds for places. Tested through `ToolArrangementTests`, the `SessionTests` round trip, and the window test (restart through the saved session, the Ledger theme, Reset Layout from the menu). The windows that were open are not all brought back (finding 6).
- R12: holds. Left, right and bottom each grow by a double click and come back with a second one. The kept size is the one from before, and Hide gives the size back.
- R13: holds. Source Control has no `···` of its own. Its Options start Pull, Push, Fetch, Stash Changes…, and are empty without a repository. Rule `OneMenuButtonForEveryWindow`.
- R14: holds, with one limit. Explorer, the editor (no mark), Problems and the terminal are tested. The Explorer is proven through its filter box, not its tree, because the tree takes no focus headless. `:focus-within` covers any descendant, but the tree's own case is not proven.

**Tests run** (Debug, `--no-build`, `--blame-hang-timeout 3m`):
- `dotnet build Nibbles.slnx -c Debug`: 0 warnings, 0 errors.
- Rule tests (`DesignRulesTests`, `KeyRulesTests`, `LayeringTests`, `PanelTests`, `LookTests`, `ThemeTests`, `ProcessRulesTests`, `ToolWindowRulesTests`): 162 passed.
- The feature's window tests (`RowTests`, `ScrollBarTests`, `ExplorerFollowTests`, `ToolWindowOptionsTests`, `ThemeLayoutTests`): 26 passed.
- `ToolArrangementTests` and `SessionTests`: 13 passed, 160 ms.
- Whole suite: `Nibbles.UnitTests` 245 passed in 28 s; `Nibbles.Tests` 296 passed in 2 m 25 s.

**Checked as asked:**
- The 1 h 40 m `Nibbles.UnitTests` run is not from this change. The change's unit tests are pure and run in 160 ms, nothing in them waits, and the whole project took 28 s here with no hang reported. The cause is outside the change, most likely the machine at the time; it was not looked for further.
- `DesignRulesTests`' regexes: the old `GrammarLoaded` and the C# half of `fixedOnce` held literal backspace characters (0x08) where `\b` was meant. They could never match, so those rules were empty. They now say `\b`, and mean what they say. No 0x08 is left in `src` or `tests`.
- R14's filter box: see R14 above.

**Findings**, most serious first. None blocks.

1. `ToolArrangement.Spot` (src/Nibbles.Core/Theming/ToolArrangement.cs:21) is called by nothing in `src`. `ToolHost.SpotOf` (src/Nibbles.App/Docking/ToolHost.cs:125) writes the same rule again: the move, else the theme, else the first place of the window's kind. So the rule the unit tests prove is not the one that runs. Have `SpotOf` ask `arrangement.Spot(...)`, or remove `Spot`.
2. A bottom window moved to a narrow side has its bar's parts cut mid-glyph. In `moved-problems-left-dark.png`, Problems' "Open Files" tab shows as "O". The cause is `ClipToBounds = true` on the parts row (src/Nibbles.Ui/Controls/ToolHeader.cs:55). The parts should go whole (`ShrinkingRow.GoesWhole`), as `BottomView.AddBar`'s doc promises. The Design named this risk, and no test asserts the bar's parts in a side. It wants a test when fixed.
3. The chosen row's wash in Passenger dark is duller than Passenger's own. Compare `rows-explorer-hover-passenger-dark.png` with Passenger's `project-files-dark.webp`, where the row is a clear blue. The shape (inset, corners, mark inside) matches. The colour is the palette's `row`, which `ThemeBuilder` makes as `BrushKeys.Selection` (src/Nibbles.Core/Theming/ThemeBuilder.cs:124). It was not in this design. Passenger's picture may show a tree that has the keys. R1's "as in Passenger's pictures" is met in shape only; whether the colour is in this ledger or the next is the owner's call.
4. Code nothing uses:
   - `ThemeShape.RowCorners` (src/Nibbles.Ui/Design/ThemeShape.cs:19) is a private `init` that nothing sets, so `Row` is always `Control`.
   - `DockingWords.Options` (src/Nibbles.App/Docking/DockingWords.cs:8) is never read.
5. `ToolHeader`'s docs (src/Nibbles.Ui/Controls/ToolHeader.cs:320 class summary, :406 `Hide`) say the Options menu's Hide goes through `ToolHeader.Hide()`. It does not: `ToolHost.ShowOptions` calls `Toggle` directly (src/Nibbles.App/Docking/ToolHost.cs:264). Today both paths do the same thing; the docs are wrong.
6. A side window moved to the bottom does not come back open at the next start. `OpenSide` lists only the side places (ToolHost.cs:323), and `Restore` opens only the windows standing in a side (src/Nibbles.App/Shell/MainWindow.Session.cs:37). The Explorer moved to Bottom Right is in its place after a restart but closed. R11 asks for the place, not that it is open; the window test checks only the place.
7. Minor:
   - docs/look.md's new "Tool window header" row names `PanelTests` as its test. Its tests are `ToolWindowOptionsTests` and `ToolWindowRulesTests`.
   - src/Nibbles.Editor/FindBar.cs:37 is missing a space: `Sizes.EditorScrollBar +Gaps.Page`.
   - The setting's name is written twice in two forms: "Always Select Opened File" in `ExplorerController.OptionItems` and "Always select the opened file" in `SettingsWindow` (:83). This matches how the other Settings check boxes are written.

**Diff against the rules:**
- No literal size, colour, key or class: the new steps are tokens in both `Design/*.cs` and `Tokens.axaml`, and the new brush is made in `ThemeBuilder`.
- `ChosenMark` and `ToolHeader` are in `Nibbles.Ui`.
- Reset Layout is one `AppAction`, used by the menu, the palette and Options.
- The Explorer's work stays in `ExplorerController` behind `IExplorerHost.FollowsEditor`.
- `ToolArrangement` is in Core and takes no Avalonia.
- No private names, paths or emails in the diff.

**Not checked:**
- The running app: no `app_*` tools were used, and the pictures are headless.
- Light against Passenger: Passenger has no light pictures, so light was compared by shape only.
- The rows of History, Connections, Find, Structure and the palette, window by window (they are held by the shared style and the rules).
- Hide or Restore All Panels, and Maximize Tool Window from the menu, with a window moved across kinds.
- Two windows sharing `session.json`.

## Audit

- Commits: cb4fb25 (G2, Explorer follows), 85953f9 (G1, rows, scrollbars, header and mark), 4902160 and d329ea9 (G3,
  Options, Move to, Maximize, Reset Layout, focus mark, decisions), f956552 (the review's findings); ledger commits
  cee897b to 72cc4e0.
- The review's findings: 1, 2, 4, 5 and 7 fixed in f956552 (2 with a test in
  `ToolWindowOptionsTests.Move_to_puts_the_window_and_its_button_in_the_place_and_keeps_the_sizes`). 6 kept as it is: no
  bottom window is reopened at start, so a side window moved there acts as the others do. 3 (the chosen row's colour in
  Passenger dark is duller than Passenger's picture; the palette's `Selection`, not this design) left to the owner.
- Checked: the whole suite after the fixes, Debug (a copy of the app held the Release build): `Nibbles.UnitTests` 245
  passed in 1 m 26 s, `Nibbles.Tests` 296 passed in 2 m 22 s. The 1 h 40 m unit run before was not repeated. Pictures
  looked at by the main session beside Passenger's: rows-explorer-hover-passenger-dark, scrollbars-hover-passenger-dark,
  explorer-follows, options-explorer-dark, moved-problems-left-dark (after the fix: the bar's tabs go whole).
- Not checked: the running app by hand (every picture is headless); light themes against Passenger (no light pictures);
  the other built-in themes' rows and headers; each list's rows window by window (held by the shared style and the
  rules); Hide or Restore All Panels and Maximize Tool Window from the menu with a window moved across kinds; two windows
  sharing `session.json`; the Explorer's tree itself taking the focus mark (proven through its filter box); a bottom
  window's tabs in a narrow side go whole, so Problems' Current File and Open Files cannot be switched there.
