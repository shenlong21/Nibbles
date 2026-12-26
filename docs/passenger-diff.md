# Nibbles against Passenger: the window, part by part

A comparison to choose from, not a list of work: what is chosen, and its order, is in `STATUS.md`. Much of what is marked ✗ here
has been built since.

Compared afresh on 2026-12-10, at Passenger `a5b028d48` (0.5.2), not from the earlier study (that one is in Git:
`git show d28406b:docs/passenger-diff.md`). The features are compared in `passenger-features.md`; this file is the
window's parts, how they look and what they do.

**How it was made:** Passenger's pictures of its own window (`site/images/*-dark.webp`: Explorer, Commit and Git, Find in
Files, Usages), its docking and theme source (`Docking/`, `ToolWindows/`, `Theme/Shell.axaml`, `Theme/ControlThemes.axaml`,
`DockingWords.resx`), against Nibbles' window-test pictures (`Rig.Shot`, taken 2026-12-09 on `main`) and its source.
Nothing was driven by hand. Passenger's pictures are of its dark theme on macOS; Nibbles' are mostly of its light one,
so colours are not compared here, only shapes, parts and behaviour.

**Marks:** ✓ the same · ≈ close, a difference named · ✗ Nibbles lacks it · ◇ decided otherwise
(`passenger-decisions.md`, its number). **Size:** S a few hours, M a day or two, L more.

## 1. Tool windows (every panel)

| Part | Passenger | Nibbles | | Size |
|---|---|---|---|---|
| Header | Title, the window's own buttons, **⋮ Options** and **— Hide** at the end | Title, own buttons, Hide | ≈ no Options | |
| **Options menu** (⋮, or a right click on the window's tab or stripe button) | The window's own items, then **View Mode** (Dock, Float, Window, Editor Tab), **Move to** (Left Top, Left Bottom, Right Top, Right Bottom, Bottom Left, Bottom Right), **Maximize** or Restore Size, then Dock, Hide or Auto Hide, Close | None | ✗ | M for Move to, Maximize and Hide; ◇ 14 for Float, Window and dragging |
| Move a window to another place | Move to, or drag its header, tab or stripe button; the place lights up where it will drop | The theme's layout alone places it | ✗ Move to; ◇ 14 drag | M |
| Kept arrangement | The person's own, merged across windows, over any theme's | The theme's | ✗ follows from Move to | S with it |
| Double-click a header | Maximizes the window, again restores it | Nothing | ✗ | S |
| Maximize any window | Any place, from Options or the double-click | The bottom panel only, from the menu | ≈ | S |
| The window that has the keys | Its header carries the chosen mark (Passenger's blue line over the Git window) | Not marked | ✗ | S |
| Several windows in one place | Tabs with their names along the place's foot, those without room behind a ⌄ list | One at a time, switched from the stripe | ✗ | M |
| Expand All, Collapse All | In the header of every window with a tree | Collapse in the Explorer only | ≈ | S |
| Narrow header | Gives way in order: what follows the title, then Hide and Close (into Options), then the title down to a few letters | The same order without Options | ✓ | |
| Header buttons | 28, 2 apart, 6 from the edge; ⋮ is vertical | The same sizes; Source Control's menu is a horizontal ··· | ≈ use ⋮ | S |
| Tabs inside a window (Changes, Stashes; a search's) | Name, the open one underlined in the accent, × on the open tab and under the pointer, middle-click closes | The same (`PanelTabs`) | ✓ | |
| A window's filter field | In its bar, Down moves into the list, Enter opens the row; a funnel for sort and filter where a list has choices | Filter fields (`SearchBox`), no funnel | ≈ | S |
| An empty window | Words in the middle and, under them, links that would fill it (Create Git Repository) | `EmptyState` with words | ≈ check the links | S |

## 2. The stripes

| Part | Passenger | Nibbles | | Size |
|---|---|---|---|---|
| Where | Down both the left and the right edge, groups parted by a rule, ⋮ for More Tool Windows | Down the left edge only; the right where a theme puts windows there | ≈ | |
| Chosen button | A rounded tile in the accent's wash, a bar at its left | A bar at its left; the tile is fainter | ≈ look at both in one theme | S |
| Right click | A list of the place's windows to take off the stripe or put back | Nothing | ✗ | S |
| Drag a button | Moves its window to another stripe or place | Nothing | ◇ 14 | |

## 3. Lists and trees (Explorer, Git, Problems, Find, Structure, History)

| Part | Passenger | Nibbles | | Size |
|---|---|---|---|---|
| **The file in front, in the Explorer** | Chosen in the tree whenever its tab is in front, so the tree always shows where you are | Not chosen; only the Locate button finds it | ✗ | S |
| **A chosen row** | A wash **4 in from each side of the list, rounded 6**, its bar inside the rounding at the left | The wash runs **from edge to edge** of the panel and its bar sits on the panel's edge, so the rounding the style sets (`Radius.Control`) does not show; seen in the Explorer, Find and Problems pictures | ✗ | S, one style in `Styles.axaml` |
| Row under the pointer | The same rounded, inset shape in the hover colour | Edge to edge | ✗ with the above | S |
| Row | 24 high, 14 icon, indent 16 | The same | ✓ | |
| A tree's detail after a name (`4 projects`, `net10.0`, a folder) | Muted, after the name | The same (Git's folder, Find's folder) | ✓ | |
| Git's change letter | After the name (`M`, `U`) in its colour, name in the colour too | At the row's end | ≈ ◇ follows VS Code (decisions, Git window) | |
| A row's tick box | Square, the accent filled | The same | ✓ | |
| Screen readers | Each row named by what it shows | Not checked | ✗ | S |

## 4. Editor tabs and the editor's frame

| Part | Passenger | Nibbles | | Size |
|---|---|---|---|---|
| Tab | A pill with a faint shadow, the open one's mark along its foot inside the rounding | The same | ✓ | |
| Tab's right-click menu | Close, Others, All, Left, Right, Unpinned; Pin; Split Right or Down; Move to the Other Group; Open in a New Window; Copy Path; Open In; Reopen Closed | Close, Others, All, to the Right, Pin, Copy Path, Show in Files, Terminal Here, Reopen | ≈ no Left, Unpinned, the splits | S, splits M–L |
| Tabs without room | A ⌄ list, narrowed by typing | The same | ✓ | |
| Breadcrumbs | Under the tabs: the file's place in the code, each with its kind's badge (namespace, class, member) | The file's folders | ◇ 21 (no symbols to show then); the server's document symbols now could | M |
| Scrollbars | A thin rounded thumb over the text, no arrows and no track until the pointer comes (14 in the editor, 10 elsewhere) | Fluent's: arrows at both ends and a grey track always shown, the editor's 16 wide | ✗ | S–M, one control theme |
| The overview stripe (problems, changes, the caret beside the scrollbar) | Marks inside the thin scrollbar | Marks in the scrollbar's track | ≈ follows from the scrollbar | |
| Usages and the last author above a declaration | Grey words over the line | None | ◇ inlay hints deferred | |

## 5. Popups (palette, Go to File, Find in Files, Usages)

| Part | Passenger | Nibbles | | Size |
|---|---|---|---|---|
| Frame | Radius 10, the crowned edge, a shadow | The same | ✓ | |
| Title row | The popup's name and what it found (`Usages of DaysBetweenWatering 4 usages`), a link at the end (`Open in Find Window`) | No title: the field is the top row | ✗ | S |
| Field | Large, the accent's ring, a hint saying what to type | The same ring; hint `Type a command` | ✓ | |
| Find in Files | Title, the options, File mask with a tick box, scope tabs (Solution, Project, Directory, Scope), the count, the rows, **a preview of the file under the rows** | Field, options, rows | ≈ no preview, no scopes | M |
| A row | The match bold, file and line at the end, muted | The same | ✓ | |
| Keys | Tab stays in the popup | Not held | ✗ | S |

## 6. Title bar

| Part | Passenger | Nibbles | | Size |
|---|---|---|---|---|
| Project | Badge with two letters, name, ⌄ | The same | ✓ | |
| Branch | Branch icon, name, ⌄ | The same ("Version control" with no repository) | ✓ | |
| Back and Forward | Arrows after the branch | In the menu and keys only | ✗ | S |
| Search Everywhere | A magnifier at the right | None | ✗ (with Search Everywhere, ask) | S |
| Run widgets | Configuration, Run, Debug, Profile, Stop | None | ◇ not a .NET IDE | |
| The menu | The system's on macOS; elsewhere a menu in the bar | ☰ at the left | ✓ | |

## 7. Status bar

| Part | Passenger | Nibbles | | Size |
|---|---|---|---|---|
| Left | The file's path as crumbs (`src › Greenhouse.Core › Plant.cs`), then what was last said | The file's name; what was last said | ≈ | S |
| Branch, changes | Branch; a pencil with the count | Branch; "3 changes" in words | ≈ | S |
| Problems | A tick when the file has none, the counts when it has | "1 error" in words | ≈ | S |
| Line and column, line ends, encoding | The same, each a menu | The same | ✓ | |
| Indentation | `4 spaces, from .editorconfig` (says where it came from) | `4 spaces` | ≈ | S |
| Language | Its name | The same | ✓ | |

## 8. Menus, tips, dialogs

| Part | Passenger | Nibbles | | Size |
|---|---|---|---|---|
| Menu | Rows 24, rounded 6, keys at the end, a shadow | The same without the shadow | ≈ (known) | S |
| A greyed item | Its tip says why it is greyed | Greyed, no reason | ✗ | S–M |
| Tips | With the command's keys | The same (`Tips`) | ✓ | |
| Dialog footer | Buttons in the system's order, stacking when narrow | One order | ◇ 20 | |

## What to do first

All S, and each one is seen on every screen:

1. **The chosen row:** the wash 4 in from each side, rounded, its bar inside (and the hover the same). One style.
2. **The Explorer follows the file in front.**
3. **Scrollbars:** thin, rounded, no arrows, the track only under the pointer.
4. **Tool windows' Options (⋮):** Move to, Maximize, Hide; the right click on a stripe button opens the same; a
   double-click on a header maximizes. Then keep the person's arrangement over the theme's.
5. **The focused window's header marked.**
6. **Popups:** a title row with the count and a link; Tab kept inside.
7. **Back and Forward in the title bar; the status bar's path crumbs, counts as icons, and where the indentation came
   from.**

Larger, and to decide: several windows in one place with tabs at its foot (M), Find in Files' preview and scopes (M),
breadcrumbs with symbols (M), splitting the editor (M–L).
