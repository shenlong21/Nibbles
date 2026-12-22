# Nibbles Site

Static landing page for **Nibbles** (zero build step, zero npm dependencies).

## Preview locally

```powershell
# Python (any version)
python -m http.server 8080

# Or open index.html directly in your browser
```

Then visit `http://localhost:8080`.

## Assets needed in `assets/images/`

Copy these files from `Nibbles/docs/images/` into `assets/images/`:
- `hero.png`
- `server-explorer.png`
- `problem-card.png`
- `git.png`
- `markdown-preview.png`
- `themes.png`
- `nibbles.gif`
- `social.png`

## Themes

`themes.js` contains the real **Passenger** dark and light palettes extracted directly from `Nibbles/src/Nibbles.App/Themes/palettes/passenger.json`. Default is **Passenger (Dark)**.

## Deployment

Automatically deployed to `https://shenlong21.github.io/Nibbles/` by `.github/workflows/pages.yml` on pushes to `main` touching `site/`.

One-time GitHub setup: **Settings → Pages → Source: GitHub Actions**.

## TODO before announcing
- Replace `assets/images/nibbles.gif` in the video slot with a crisp 1080p MP4/WebM demo recording.
- Upload `assets/images/social.png` under **Settings → Social preview**.
