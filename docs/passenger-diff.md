# Nibbles against Passenger: component by component

Passenger's values are read from its source (`src/Passenger.App/Theme/Tokens.axaml`, `Shell.axaml`, `ListRow.cs`, `RowIcon.cs`,
`FieldInsets.cs`, MIT) and checked against its running window. Nibbles' are from `src/Nibbles.Ui/Design` and `Styles.axaml`.
A row is closed when the same state has been looked at in both windows; "done" says when and what was seen.

## The base numbers

| | Passenger | Nibbles |
|---|---|---|
| Control height (button, field) | 28 | 28 |
| Control radius | 6 | 6 |
| Tool radius (toolbar, stripe, widget, segment) | 8 | 8 |
| Popup and card radius | 10 | 10 |
| Panel header, tab strip | 38, 38 | 38, 38 |
| Status bar, its items | 26, 22 | 26, 22 |
| List row | 24 | 24 |
| Icons | 16 beside words, 14 in a row, 12 in the status bar, 10 chevron | 16, 14, 12, 10 |
| Text | 13 body, 12 caption and status, 14 panel title, 11 badge | 13, 12, 12, 13 |
| Gap scale | Hair, Tight, Small, Normal, Wide, Group... | the same names and steps |

## Component by component

| Component | Passenger | Nibbles | Change |
|---|---|---|---|
| Title bar | 40; its buttons are 28 high, centred, radius 8, 2 apart; a widget (project, branch) has 8 side padding, 10 chevron 6 away | 40; flat buttons stretch the whole bar, radius 4 | done 2026-12-02: measured equal to Passenger (positions and sizes of every button) |
| Window buttons | 46 wide, no radius, 10 glyph | 46 wide, 10 glyph | same |
| Left icon strip | 40 wide; button 30x30, radius 8, 4 apart, 5 in from the edge; a rule between groups, 12 margin | 40 wide; button 30, radius 8 | done 2026-12-04: button 30, radius 8; the side panel's views (Explorer, Git, Connections) at its top, the bottom panel's (Problems, Terminal) at its foot, as Passenger's left stripe |
| Tool window header | 38 high; title 14 text, 14 in from the left; buttons 28, 2 apart, 6 from the edge | 32 high; title 13 | done 2026-12-02: header 38, title 14, 14 in; the Git and Connections headers' buttons are `ToolButton`s, 28, 2 apart, 6 from the edge (checked 2026-12-04) |
| View switch ("Solution") | a 28 high widget beside the title, 8 away | none | open: no Nibbles view has a choice to switch (the Git switcher went with the VS Code layout); add with the first one that does |
| Filter field | 28 high, radius 6, padding 8,4,6,4, 6 in from the edges, search icon 14 | 30 high | done 2026-12-02: 28 field in a 32 row with a line under it |
| Tree row | 24, padding 6, radius 6, list padding 4,0, indent 16, selected is a whole-row wash | 24; a transparent border that turns accent on selection | done 2026-12-02: own row template (Fluent sets its margins on the template), 4 at the edges, 24 rows, chevron slot 16, icon 2 on, text 38 from the row start, rounded wash, chosen mark inset 6 |
| Editor tab strip | 38 high, 6 padding at the start | 38 | done |
| Editor tab | a pill: margin 2,5; padding 10,0,6,0; radius 7; a faint shadow; a 3 high chosen mark along the open tab's foot, in from the corners by the radius | rounded above, square below, an accent underline | done 2026-12-02: pill, shadow, inset mark (the first reading of this row said "no underline", which was wrong) |
| Status bar | 26 high, 12 in from the sides, items 22 high, padding 6, radius 6, text 12, 16 between groups, the right items reach 6 into their neighbours | 26 high, items 22 (`StatusItem`) | done |
| Button | min 28, padding 12,0, radius 6, 1 border | min 28 | done |
| Text field | min 28, padding 8,4,6,4, radius 6 | min 28 | done |
| Menu item | row 24, margin 4,0, radius 6, padding 12,2,12,4; a menu has 12 of room for its shadow | radius 6; no shadow (known wrong) | done 2026-12-02: row 24, margin 4,0, radius 6, padding 12,2,12,4, frame with 12,12,12,20 of room, list padding 0,4, separators in the edge colour. Not seen: the shadow on a real desktop, and a submenu opening beside its item (Passenger moves it with MenuShadow) |
| Popup, card | radius 10; border 1,3,1,1 with a blue-to-teal crown along the top; shadow `0 6 20` | radius 10; plain border; card shadow | done 2026-12-02: edge 1,3,1,1 in the theme's blue-to-teal crown (Passenger theme only; others a plain edge), shadow `0 6 20` from the palette, radius 10, on the palette and the hover cards |
| Dialog footer | padding 16,10; buttons 8 apart, at least 80 wide | edges 20 | done 2026-12-02: a bar across the window on the frame's ground, padding 16,10, buttons 8 apart and at least 80 wide, the page 16 in (every Nibbles dialog goes through `Dialogs.WithFooter`); looked at in Settings only |
| Welcome screen | page 920 wide, margin 32,32,32,20; mark 64; title 28; action tiles 76 high, radius 10, padding 12 | monogram 72, a list, not tiles | done 2026-12-02: hero with the 64 mark, 28 title and a line under it; tiles 76 high with the icon on a 40 chip, hint 12, 12 apart, evened across the width as Passenger does; recent rows 44 high with the initials; colours from the palette (tile, tileBorder, chip, chipIcon). Not seen: the recent list, which was empty, and a narrow window; Passenger's search box over the recent list is not added |
| Markdown | text 14, line 21; headings 20, 17, 14 | the same, scaled with the editor's size (`TextSizes.Prose`, `HeadingOne`, `HeadingTwo`) | done 2026-12-04: sizes and leading from Passenger's values; code blocks in a box of the field's edge on the editor's ground, tables framed and rounded with rules between cells and the header row on the hover's tint, quotes on a bar of the rules' colour, as Passenger's. Looked at in light and dark |
| Completion list, tips | a framed list of 24 rows: a 16 kind badge (a letter on its kind's code colour), the name in the code font, the server's detail at the end; the documentation in a card beside it | the same: `KindBadges` (Core) maps the server's kind, `Tags.Kind` draws it, the list box takes `popup` and `rows`, the card is an `InfoCard` | done 2026-12-04: looked at with PowerShell's list in light and dark. A long signature in the card is cut, not wrapped (the InfoCard's code boxes, as a hover's) |
| Light and Dracula variants | Passenger Light | made from the palettes; Passenger's light fixes its text, icon, hover, chosen row and mark, chosen stripe button and text selection to Passenger Light's values (`override`) | Passenger Light done 2026-12-04: its brushes compared with Passenger's light tokens and looked at. Dracula open |

The Git view follows VS Code's Source Control view, not Passenger's (the owner's choice, with two screenshots of VS Code as the reference): the message box (one line, an accent ring when it has the keys) and a full-width Commit button at the top; Staged Changes, Changes and Stashes as sections that fold, each with its count in a round badge; 22 high square rows made of the file's icon, its name, its folder set back and its status letter, the button that stages a file showing under the pointer; the header holds Commit, Refresh and a menu (Pull, Push, Fetch, Stash Changes). The "Git" switcher and the Stash pane are gone, and the stashes are a section. Not in it, as Nibbles has no such thing: discard changes, open file on a row, the split button beside Commit, the Repositories and Graph sections, a tree view of the changes. Looked at on a scratch repo with a staged, a changed and a new file; not seen: a stash, the hover buttons, a long folder path, the light theme.

## Shared pieces, as Passenger's

Where Passenger has one piece that every view takes, Nibbles now has the same, and a rule test refuses a hand-made copy.

| Passenger | Nibbles | Held by |
|---|---|---|
| `SearchBox` (the magnifier, the search style) | `SearchBox.Of`, `SearchBox.InPopup` | `SearchFieldsAreMadeOnlyBySearchBox` |
| A search's option toggles (case, whole word, regex), with their keys | `OptionToggles` | |
| `ListRow` (row height, insets, the detail at the end) | `ListRow` | |
| A list's keys and clicks (Enter, F2, Delete, a click, a double click; a search field moving the list) | `ListKeys`, `ListActs` | `ListsHearClicksOnlyThroughListKeys` |
| Menus (an item with its keys, a toggle, a submenu, a row's Rename and Delete; the value in force ticked) | `ListMenus`, `MenuChoice` | `MenuItemsAreMadeOnlyByListMenus` |
| `Tags` (count, initials, key chip) | `Tags` | `BadgesAreMadeOnlyByTags` |
| `TypeRamp` (text roles) | the classes `caption`, `small`, `muted`, `strong`, `paneTitle`, `code` | `WordsTakeTheirRoleByClass` |
| The action registry (one command: menu, palette, keys) | `AppAction`, the window's `Actions`, `KeyWords` | `KeyWordsTests` |
| `PopupHost` (one popup at a time over the window) | `PopupLayer`: the palette, Go to File, Find in Files | |
| `WorkingRing` | `WorkingRing` (Find in Files while it searches) | |
| `StatusBar` (the words at the left, the items at the right) | `StatusBar`: its items declared with `Add`; the words keep 300 before the branch goes, then are cut | `StatusItemsAreDeclaredOnlyByStatusBar` |
| `ToolbarRow`, `ShrinkingRow` (a bar whose parts give way in turn) | the same: the title bar (the branch's name, then the project's, before Settings and the window's buttons), a tool window's header (its title before its buttons), the terminal's bar (its tabs before its buttons) | `BarsAreMadeOnlyByToolbarRow` |

Not taken yet, as nothing needs them: reused rows for very long lists, and `Segments`.

## How they differ in structure

1. **Passenger has its own controls; Nibbles patches Fluent.** Passenger keeps its own control themes (`ControlThemes.axaml`) and
   styles a part by a class: `tool`, `widget`, `stripe`, `statusItem`, `tab`, `toolHeader`. Nibbles keeps `FluentTheme` and
   changes it with selectors on its template parts (`/template/ ContentPresenter`, `Border#PART_LayoutRoot`). So a Nibbles
   button is still a Fluent button with a few things overridden, and sizes can leak back in from Fluent.
2. **Passenger's pieces are controls, Nibbles' are panels.** Passenger has `ToolbarRow`, `ShrinkingRow` (items that give way when
   the window is narrow), `ToolPane`, `Stripe`, `DockHost`, `EditorGroup`, `StatusLine`, `TreeList`, `RowIcon`. Nibbles builds
   the same places from `Grid`, `DockPanel` and `StackPanel` in `MainWindow.axaml` and code-behind. The same bar therefore
   exists once in Passenger and as separate hand-built copies in Nibbles (title bar, panel header, terminal bar, strip).
3. **Passenger names what a thing is; Nibbles names what it is made of.** `Passenger.ToolRadius`, `TabStripHeight`,
   `ToolHeaderHeight`, `DialogFooterPadding` say where the number is used. Nibbles has the same scale (`Gaps`, `Radii`) but has
   no `Tool` radius, and `Size.Bar` (32) stands for a header, a tab, a strip button and a form row at once, which is why
   those cannot be set apart.
4. **Row and field insets are code constants in Passenger** (`ListRow`, `FieldInsets`, `RowIcon`), used by both code and
   styles. Nibbles has `Insets` and `Tokens.axaml` instead, which is the same idea; they need the Passenger names and values.
5. **Colours:** Passenger writes every colour once per variant in `Tokens.axaml`, and a Python tool (`tools/themes.py`) makes the
   other themes. Nibbles makes them in code (`ThemeBuilder`). Nothing to change; the result is what matters.

## What follows from this

Matching exactly means, in this order:
1. Add the missing tokens to `Design/` and `Tokens.axaml`: Tool radius 8, control height 28, tool header 38, tab strip 38,
   status bar 26, status item 22, stripe button 30, tab margin, padding and radius 7, and the row and icon sizes.
2. Split `Size.Bar` into what it stands for.
3. Restyle by component, in the order of the table above, and look at each next to Passenger.
4. Only then think about replacing Fluent's templates with Nibbles' own control themes, which is the larger and riskier change.
