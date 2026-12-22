# Nibbles Site

Static landing page for **Nibbles** (zero build step, zero npm dependencies).

## Preview locally

```powershell
# Python (any version)
python -m http.server 8080

# Or open index.html directly in your browser
```

Then visit `http://localhost:8080`.

## Assets

- `assets/images/*.webp`: the app's pictures, 1920 by 1080. **A picture must show no person's name, home folder or real server**:
  take it from a folder at the drive's root (`C:\ops-fleet`), not one under `C:\Users`, with a made-up server.
- `assets/images/social.png`: the picture a shared link shows, 1280 by 640, drawn from `scripts/site-social.html`.
- `assets/images/nibbles.gif`: the README's film, from `scripts/pictures.ps1`.
- `assets/fonts/`: Inter and JetBrains Mono (SIL Open Font License, beside them), cut down to the letters the page uses by
  `node scripts/site-assets.mjs font <in.ttf> <out.woff2>`. A letter the page newly needs is added to its list.

## Themes

`themes.js` contains the real **Passenger** dark and light palettes extracted directly from `Nibbles/src/Nibbles.App/Themes/palettes/passenger.json`. `theme.js` applies the visitor's own choice, else what their system asks for.

## Deployment

Automatically deployed to `https://shenlong21.github.io/Nibbles/` by `.github/workflows/pages.yml` on pushes to `main` touching `site/`.

One-time GitHub setup: **Settings → Pages → Source: GitHub Actions**.

## Later

- A 1080p recording (connect, browse, edit, save, run) in the GIF's place.
- `assets/images/social.png` uploaded under **Settings > Social preview**.
- At a release: the version in the header, the hero and "Latest", and what shipped.
