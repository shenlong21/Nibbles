# Themes

A theme is a **palette**: a few colours for each of its two variants (dark and light). Every colour the window paints is
worked out from them when the theme is chosen, and each is moved in lightness until it reads on the grounds it sits on
(words at 4.5:1, marks and edges at 3:1, WCAG's), so a palette never has to be tuned colour by colour. The method is that
of [Passenger](https://github.com/Zaneris/passenger)'s theme generator (MIT), ported to `src/Nibbles.Core/Theming`.

Nibbles carries two: **Passenger** (the default) and **Dracula**, in `src/Nibbles.App/Themes/palettes`. Your own go in `%APPDATA%\Nibbles\themes`, one `.json` file each
(Settings | Open themes folder), and appear in Settings and the command palette the next time Nibbles starts. A file that
is wrong is named, with why, in Settings.

```json
{
  "format": 1,
  "name": "Harbour",
  "description": "Warm and quiet.",
  "tabs": "rounded",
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
- The hues (`red` to `pink`, `comment`, and optionally `member` and `string`) colour the code, Git marks, the terminal's
  ANSI colours and file icons.
- `code` says which hue each kind of code takes (`keyword`, `string`, `escape`, `number`, `type`, `struct`, `method`,
  `member`, `event`, `tag`, `attribute`, `heading`); `"text"` is the plain text colour.
- `tabs` is `"rounded"` (a pill on the strip, as Passenger's and Dracula's) or `"flat"` (square, with an underline).
- `override` fixes colours instead of working them out: `frame`, `panel`, `field`, `list`, `button`, `popup`,
  `popupBorder`, `fieldBorder`, `divider`, `titleBar` and `popupCrown` (a colour, or two for a sweep), `popupShadow` (a colour with its alpha), the welcome page's `tile`, `tileBorder`, `chip` and `chipIcon`,
  and `icon`, `hover`, `row` (a chosen row), `chosenMark`, `stripe` and `stripeIcon` (a chosen stripe button) and `textSelection`.
- A palette with no `light` leaves its light mode to Passenger's.

The code takes what it needs by brush name (`PanelBrush`, `TextBrush`, ...) and never writes a colour: a new brush is
added in `ThemeBuilder`, and `ThemeTests` checks that every brush the window uses is made, and that every built-in theme
reads (text on every ground, code on the editor, areas told apart).
