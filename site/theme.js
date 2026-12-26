/* Puts the visitor's kept theme on the page before it is first drawn. With nothing kept, or no JavaScript, themes.css gives
   Passenger, light or dark as the system asks. */
(() => {
  const root = document.documentElement;
  const system = window.matchMedia('(prefers-color-scheme: light)');
  const read = key => { try { return localStorage.getItem(key); } catch { return null; } };
  const keep = (key, value) => { try { localStorage.setItem(key, value); } catch { /* it lasts for this visit */ } };
  let theme = read('nibbles.theme') || 'passenger';
  let mode = read('nibbles.mode');
  if (!/^[a-z-]+$/.test(theme)) theme = 'passenger';
  if (mode !== 'light' && mode !== 'dark') mode = null;

  // The themes with no light variant. The head is read before the page's swatches exist, so they are named here; a rule test
  // holds this list to the palettes.
  const darkOnly = new Set(['slate']);
  const site = window.NibblesTheme = {
    get theme() { return theme; },
    get darkOnly() { return darkOnly.has(theme); },
    get wanted() { return mode ?? (system.matches ? 'light' : 'dark'); },
    modeOf(name) { return darkOnly.has(name) ? 'dark' : site.wanted; },
    get mode() { return site.modeOf(theme); },
    choose(name) { theme = name; keep('nibbles.theme', name); show(); },
    toggle() { mode = site.wanted === 'dark' ? 'light' : 'dark'; keep('nibbles.mode', mode); show(); },
  };
  function show() {
    root.dataset.theme = theme;
    root.dataset.mode = site.mode;
    document.dispatchEvent(new Event('nibbles:theme'));
  }
  system.addEventListener('change', show);
  show();
})();
