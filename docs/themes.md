# Themes

A theme is a **palette**: a few colours for each of its two variants (dark and light). Every colour the window paints is
worked out from them when the theme is chosen, and each is moved in lightness until it reads on the grounds it sits on
(words at 4.5:1, marks and edges at 3:1, WCAG's), so a palette never has to be tuned colour by colour. The method is that
of [Passenger](https://github.com/Zaneris/passenger)'s theme generator (MIT), ported to `src/Nibbles.Core/Theming`.

Nibbles carries fourteen, in `src/Nibbles.App/Themes/palettes`: **Passenger** (the default) and **Dracula**
(Passenger's Nocturne under its own name; its light variant is Dracula's own Alucard); Passenger's **Cubicle** and **High Contrast**; and those of its themes repository, **Harbour**, **Sorbet**, **Saffron**, **Bonbon**,
**Ledger**, **Orbit**, **Moss**, **Phosphor**, **Slate** (dark only) and **Nightjar** (by day Night Owl Light). Their pictures are in
`src/Nibbles.App/Themes/pictures`. Your own go in `%APPDATA%\Nibbles\themes`, one `.json` file each
(Settings | Open themes folder), and appear in Settings and the command palette the next time Nibbles starts. A file that
is wrong is named, with why, in Settings.

```json
{
  "format": 1,
  "name": "Harbour",
  "description": "Warm and quiet.",
  "shape": "card",
  "italicComments": false,
  "dark": {
    "ground": "#15171C", "text": "#E6E1D8", "muted": "#A29D93", "accent": "#2CB5A3", "glance": "#F0B35A",
    "red": "#EF7B72", "orange": "#F0A06A", "yellow": "#F0CD7A", "green": "#8FCB8A", "cyan": "#6FD0C8",
    "blue": "#7FB0E8", "purple": "#B89BE8", "pink": "#E89BC0", "comment": "#7E8590", "member": "#9CC7E8",
    "override": { "titleBar": ["#1B2A38", "#12322E"] }
  },
  "light": { "...": "the same, for the light variant (optional)" },
  "code": { "keyword": "purple", "string": "green", "number": "orange", "type": "cyan", "method": "blue" }
}
```

- `ground` is the editor's colour. The frame (tab strip, status bar), the side panels, fields, buttons and popups are each
  a step in lightness from it. `text`, `muted` and `accent` are the window's words, quieter words and accent; `glance` is
  what says "you are here": the caret, the current line's number.
- The hues (`red` to `pink`, `comment`, and optionally `member`, `string`, `number` and `method`) colour the code, Git marks, the terminal's
  ANSI colours and file icons.
- `code` says which hue each kind of code takes (`keyword`, `string`, `escape`, `number`, `type`, `struct`, `method`,
  `member`, `event`, `tag`, `attribute`, `heading`); `"text"` is the plain text colour.
- `shape` is how round the window is and how its tabs stand: `pill` (the default), `card`, `soft` (round), `square`,
  `stark` (strong edges), `glass` (no corners) or `flat` (the default's corners with flat tabs). The older `"tabs": "flat"`
  still means `flat`. Settings, Appearance, Corners can put any of these over every theme's own (`Theme` there gives it
  back), but not over High Contrast while the system asks for it.
- `"contrast": "high"` holds words to 7:1 and marks to 4.5:1. While the system asks for high contrast, **High Contrast**
  takes the chosen theme's place; Settings can turn that off.
- `scopes` gives a TextMate scope a hue of its own: `{ "markup.heading": "pink" }`.
- `override` fixes colours instead of working them out: `frame`, `panel`, `field`, `list`, `button`, `popup`,
  `popupBorder`, `fieldBorder`, `divider`, `titleBar` and `popupCrown` (a colour, or two for a sweep), `popupShadow` (a colour with its alpha), the welcome page's `tile`, `tileBorder`, `chip` and `chipIcon`,
  and `icon`, `hover`, `row` (a chosen row), `chosenMark`, `stripe` and `stripeIcon` (a chosen stripe button), `stripeRule` (the line parting a stripe's windows), `tab` (the open tab),
  `folder` (a folder's icon), `modified` (a changed file) and, in the editor, `textSelection`, `line` (the caret's), `lineNumber`,
  `searchMatch`, `searchCurrent`, `brace`, `usageRead`, `usageWrite`, `diffAdded` and `diffRemoved`. A theme set by hand
  may fix the rest too: the accent's and the buttons' states, `titleText`, `error`, `run`, `added`, `caret`, a terminal colour (`ansi0` to
  `ansi15`), a file icon's (`icon.red`) and one kind of code (`code.constant`); all are named in `PaletteVariant.OverridableRoles`.
- A palette with no `light` is dark whatever Light or dark says, and Settings says so on that row.

## Fonts, a picture, an arrangement

```json
"fonts": { "code": { "family": "Fira Code", "size": 13 }, "window": { "family": "Fira Sans" } },
"background": { "image": "dusk.webp", "opacity": 0.2, "places": ["editor", "welcome"], "fit": "cover",
                "align": "bottom right", "light": "none" },
"layout": { "places": { "rightTop": ["explorer"], "bottomRight": ["problems"] }, "open": ["explorer", "problems"],
            "sizes": { "right": 280, "bottom": 220 }, "editorTabs": "left", "toolWindows": "tabs", "findResults": "window" }
```

- **Fonts** are used where they are installed; Nibbles downloads none and carries only Inter and JetBrains Mono. A size
  you have chosen wins over the theme's; Ctrl+0 goes back to the theme's.
- **The picture** is a PNG, JPEG or WebP beside the theme's file, at most 8 MB, drawn over its places (`editor`,
  `toolWindows`, `frame`, `welcome`) at an opacity of at most 0.3. `fit` is `cover`, `contain`, `tile` or `centre`.
  `dark` and `light` say what differs in one variant, or `"none"`. Settings, Appearance, Background picture turns every
  theme's picture off.
- **The layout** names where tool windows stand (`leftTop`, `leftBottom`, `rightTop`, `rightBottom`, `bottomLeft`,
  `bottomRight`; the windows are `explorer`, `git`, `connections`, `structure`, `history`, `find`, `problems`,
  `terminal`). `places`, `editorTabs` and `toolWindows` hold while the theme does; `open` and `sizes` are taken once, when
  you choose it. `toolWindows: "tabs"` writes the windows' names on the stripes. Settings can overrule where the editor's
  tabs stand and whether the stripes show icons or names.

The code takes what it needs by brush name (`PanelBrush`, `TextBrush`, ...) and never writes a colour: a new brush is
added in `ThemeBuilder`, and `ThemeTests` checks that every brush the window uses is made, and that every built-in theme
reads (text on every ground, code on the editor, areas told apart).
