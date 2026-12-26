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
| `assets/images/` | `scripts/pictures.ps1`, from the running app and the made-up demo in `docs/demo`. The README shows the same files |
| `assets/fonts/` | `node scripts/site-assets.mjs font <in.ttf> <out.woff2>` (Inter and JetBrains Mono, SIL Open Font License, beside them) |

A font holds only the letters the page uses: a letter the page newly needs is added to the script's list.

## Rules

- **The version has one home:** the `data-release` element in `index.html`'s download part. At a release, change it there.
- **The measured numbers** are in the `data-measured` sentence, with the version they are of.
- **Nothing is loaded from another host:** no script, style, font or picture. Links may lead away.
- **The theme picker** is one radio button a palette in `index.html`; `theme.js` names the themes with no light variant.
- Without JavaScript the page works, without the theme strip. Nothing moves where the system asks for less motion.

## Deployment

`.github/workflows/pages.yml` publishes this folder to GitHub Pages on a push to `main` that touches it. One-time setup on
GitHub: **Settings > Pages > Source: GitHub Actions**.
