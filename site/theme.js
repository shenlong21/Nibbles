/* Sets the page's colours from the palettes in themes.js. Run in the head, so the first frame is already right:
   the visitor's own choice if they made one, else what their system asks for. */
(() => {
  const palettes = (window.NIBBLES_THEMES || [])[0];
  const system = window.matchMedia('(prefers-color-scheme: light)');
  const KEY = 'nibbles.mode';

  function chosen() {
    try {
      const kept = localStorage.getItem(KEY);
      return kept === 'light' || kept === 'dark' ? kept : null;
    } catch {
      return null;
    }
  }

  const NAMES = {
    ground: '--ground', frame: '--frame', panel: '--panel', tile: '--tile', popup: '--popup', border: '--border',
    text: '--text', muted: '--muted', accent: '--accent', glance: '--glance', red: '--red', orange: '--orange',
    yellow: '--yellow', green: '--green', cyan: '--cyan', blue: '--blue', purple: '--purple', pink: '--pink',
    comment: '--comment', chip: '--chip', chipText: '--chip-text', row: '--row',
  };

  function apply(mode) {
    const root = document.documentElement;
    const palette = palettes?.[mode];
    if (!palette) return;
    for (const [key, name] of Object.entries(NAMES)) root.style.setProperty(name, palette[key]);
    root.style.colorScheme = mode;
    root.dataset.mode = mode;
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', palette.ground);
    document.dispatchEvent(new CustomEvent('nibbles:mode', { detail: { mode, palette } }));
  }

  window.NibblesTheme = {
    get mode() { return document.documentElement.dataset.mode || 'dark'; },
    get palette() { return palettes?.[this.mode]; },
    toggle() {
      const next = this.mode === 'dark' ? 'light' : 'dark';
      try { localStorage.setItem(KEY, next); } catch { /* the choice lasts for this visit */ }
      apply(next);
    },
  };

  system.addEventListener('change', () => { if (!chosen()) apply(system.matches ? 'light' : 'dark'); });
  apply(chosen() ?? (system.matches ? 'light' : 'dark'));
})();
