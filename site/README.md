# The Nibbles site

The page at <https://shenlong21.github.io/Nibbles/>: plain HTML, CSS and JavaScript, with no build step and no packages.

## Preview

From the repository's root, then open <http://localhost:8080>:

```
py -m http.server 8080 --directory site
```

## What is made by a script

| Files | Made by |
|---|---|
| `themes.css` | `scripts/site-themes.ps1`, from the app's palettes. Never edited by hand |
| `assets/images/` | `scripts/pictures.ps1`, from the running app and the made-up demo in `docs/demo`. The README shows some of the same files |
| `assets/fonts/` | `node scripts/site-assets.mjs font <in.ttf> <out.woff2>` (Inter and JetBrains Mono, SIL Open Font License, beside them) |

A font holds only the letters the page uses: a letter the page newly needs is added to the script's list.

## Rules

- **The version** is in the `data-release` elements of `index.html` (the header, the download, the newest release), and a rule
  test holds each to `CHANGELOG.md`. At a release, change them, and what the newest release and the roadmap say.
- **The measured numbers** are the cards under the `data-measured` sentence, which names the versions; they are
  `docs/compare.md`'s, and drawn to scale.
- **The story's window and the cards' pieces are drawn in HTML.** The server's file in it is the demo's, held by a rule test;
  the rest is kept true to the app by hand. The windows that stand still are real pictures.
- **Nothing is loaded from another host:** no script, style, font or picture. Links may lead away.
- **The theme picker** is one radio button a palette in `index.html`; `theme.js` names the themes with no light variant.
- Without JavaScript the page works: the story's scenes stand one under the other, and there is no theme strip. Nothing moves where the system asks for less motion.

## Deployment

`.github/workflows/pages.yml` publishes this folder to GitHub Pages on a push to `main` that touches it. One-time setup on
GitHub: **Settings > Pages > Source: GitHub Actions**.
