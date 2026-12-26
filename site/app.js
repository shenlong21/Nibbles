/* The theme strip: each choice recolours the page and shows its windows (the opening's and the strip's own) in that theme. */
(() => {
  const strip = document.querySelector('.strip');
  const pictures = [...document.querySelectorAll('.window picture')];
  const button = document.querySelector('.mode');
  const choices = [...strip.querySelectorAll('input')];
  const site = window.NibblesTheme;
  const system = window.matchMedia('(prefers-color-scheme: light)');
  // What the opening's window is at: one of the four things its heading names.
  let view = 'terminal';
  const file = (look, tall, size) => tall ? `assets/images/opening/${look}-${view}.webp` : `assets/images/themes/${look}-${size}.webp`;
  // Until another look is swapped in, the page's own <picture> shows Passenger, light or dark as the system now asks.
  const own = () => `passenger-${system.matches ? 'light' : 'dark'}`;
  const isTall = picture => picture.closest('.tall') !== null;
  const swapped = new Map();
  let asked = null;

  async function showPicture() {
    const look = `${site.theme}-${site.mode}`;
    const mine = asked = {};
    const wants = picture => file(look, isTall(picture), '1x');
    const has = picture => swapped.get(picture) ?? (isTall(picture) ? `assets/images/opening/${own()}-terminal.webp` : `assets/images/themes/${own()}-1x.webp`);
    const stale = pictures.filter(picture => has(picture) !== wants(picture));
    const names = stale.map(wants);
    const drawn = await Promise.all(stale.map(picture => draw(picture.querySelector('img'), look)));
    if (asked !== mine) return false;
    stale.forEach((picture, place) => {
      // An old picture stays until its new one can be drawn, and for good if that cannot be fetched.
      if (!drawn[place]) return;
      // The old one stands behind while the new one comes up over it.
      if (isTall(picture)) picture.style.backgroundImage = `url("${picture.querySelector('img').currentSrc}")`;
      picture.replaceChildren(...drawn[place].childNodes);
      swapped.set(picture, names[place]);
    });
    return !drawn.includes(null);
  }

  // True once the opening's window shows what was asked for, in the words that say it.
  window.NibblesOpening = { async show(name, says) {
    const before = view;
    view = name;
    const shown = await showPicture();
    if (shown) document.querySelector('.hero-shot img').alt = says;
    else if (view === name) view = before;
    return shown;
  } };

  async function draw(image, look) {
    const next = document.createElement('picture');
    // The window beside the heading is the tall picture, at the one size whose words can be read there.
    const tall = image.closest('.tall') !== null;
    const img = document.createElement('img');
    for (const name of ['width', 'height', 'sizes', 'alt']) if (image.hasAttribute(name)) img.setAttribute(name, image.getAttribute(name));
    next.append(img);
    if (!tall) img.srcset = `${file(look, tall, '1x')} 1040w, ${file(look, tall, '2x')} 2080w`;
    img.src = file(look, tall, '1x');
    try { await img.decode(); } catch { return null; }
    return next;
  }

  function show() {
    for (const choice of choices) {
      choice.checked = choice.value === site.theme;
      choice.parentElement.dataset.mode = site.modeOf(choice.value);
    }
    button.disabled = site.darkOnly;
    button.textContent = site.darkOnly ? 'Dark only' : site.mode === 'dark' ? 'Go light' : 'Go dark';
    showPicture();
  }

  // A kept name that no swatch has (a theme since renamed) is Passenger.
  if (!choices.some(choice => choice.value === site.theme)) site.choose('passenger');
  strip.addEventListener('change', event => { if (event.target.name === 'theme') site.choose(event.target.value); });
  button.addEventListener('click', () => site.toggle());
  document.addEventListener('nibbles:theme', show);
  strip.hidden = false;
  show();
})();

/* The visitor's system first among the opening's buttons. The elements are moved, so Tab follows. */
const onLinux = /Linux/i.test(navigator.userAgent) && !/Android/i.test(navigator.userAgent);
if (onLinux) {
  const list = document.querySelector('.hero-cta');
  const [windows, linux] = ['windows', 'linux'].map(name => list.querySelector(`[data-os="${name}"]`));
  list.prepend(linux);
  linux.classList.replace('btn-secondary', 'btn-primary');
  windows.classList.replace('btn-primary', 'btn-secondary');
}

/* What moves waits here. With less motion asked for, every wait is nothing and each thing simply stands there. */
const still = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
const wait = time => still ? Promise.resolve() : new Promise(done => setTimeout(done, time));

/* A set of tabs: a click, the arrows, Home and End. Without JavaScript the panels stand one under the other. */
function tabs(list, first, shown) {
  const all = [...list.querySelectorAll('[role="tab"]')];
  const panels = all.map(tab => document.getElementById(tab.getAttribute('aria-controls')));
  function choose(place, focus) {
    all.forEach((tab, each) => {
      tab.setAttribute('aria-selected', String(each === place));
      tab.tabIndex = each === place ? 0 : -1;
      panels[each].hidden = each !== place;
    });
    if (focus) all[place].focus({ preventScroll: true });
    shown?.(place, panels[place]);
  }
  all.forEach((tab, place) => {
    tab.addEventListener('click', () => choose(place));
    tab.addEventListener('keydown', event => {
      const to = { ArrowRight: (place + 1) % all.length, ArrowLeft: (place + all.length - 1) % all.length, Home: 0, End: all.length - 1 }[event.key];
      if (to === undefined) return;
      event.preventDefault();
      choose(to, true);
    });
  });
  list.hidden = false;
  choose(first);
  return choose;
}

/* The heading's words show what they name: each in turn, once, in the window beside them, and any of them by a click. */
(() => {
  const heading = document.querySelector('.hero h1');
  const says = {
    scripts: 'Nibbles with a PowerShell script open.',
    terminal: "The script's output in Nibbles' terminal: web01.example.test /var/log has 10.5% free.",
    git: 'Source Control in Nibbles, with the change to the nginx file beside it.',
    servers: "The Server Explorer in Nibbles: web01's /var/log/nginx, with a log for every day.",
  };
  const words = [...heading.querySelectorAll('[data-view]')].map(word => {
    const button = document.createElement('button');
    button.type = 'button';
    button.dataset.view = word.dataset.view;
    button.textContent = word.textContent;
    word.replaceWith(button);
    return button;
  });
  let turn = 0;

  async function show(word) {
    const mine = ++turn;
    const shown = await window.NibblesOpening.show(word.dataset.view, says[word.dataset.view]);
    if (!shown || mine !== turn) return false;
    for (const each of words) each.setAttribute('aria-pressed', String(each === word));
    return true;
  }

  words.forEach(word => word.addEventListener('click', () => {
    heading.classList.remove('in-turn');
    show(word);
  }));
  (async () => {
    if (still) { show(words[1]); return; }
    // The four windows have become one by then.
    await wait(3600);
    if (turn) return;
    heading.classList.add('in-turn');
    // Round once, and back to the whole of it.
    for (const word of [...words, words[1]]) {
      const mine = turn + 1;
      if (!await show(word)) return;
      await wait(3200);
      if (mine !== turn) return;
    }
    heading.classList.remove('in-turn');
  })();
})();

/* The story's window: a small copy of Nibbles. It plays its scenes one after another until the visitor takes over, by a click
   on a tab, a moment, Next, Pause or one of its own buttons; then each scene waits for them. */
(() => {
  const shell = document.querySelector('.workspace-shell');
  const steps = [...shell.querySelectorAll('.ws-panel')];
  const playing = shell.querySelector('[data-playing]');
  const scenes = steps.flatMap(step => {
    const beats = [...step.querySelectorAll('[data-beat]')];
    return [...step.querySelectorAll('[data-scene]')].map((box, place) => {
      const beat = document.createElement('button');
      beat.type = 'button';
      beat.append(...beats[place].childNodes);
      beats[place].append(beat);
      return { step, box, beat, name: beat.querySelector('b').textContent };
    });
  });
  let started = false;
  let visible = false;
  let alone = !still;
  // Pause holds the scene where it is, and Play goes on from there.
  let paused = false;
  let busy = false;
  let current = 0;
  // Each run has its own number: opening another scene, or running this one again, ends the run before it.
  let run = 0;

  function lead(on, hold = false) {
    alone = on;
    paused = hold;
    playing.textContent = on ? 'Pause' : 'Play';
  }

  async function type(element, words, live, pace = 34) {
    element.classList.add('caret');
    for (let length = 1; length <= words.length && live(); length++) {
      element.textContent = words.slice(0, length);
      await wait(pace);
      await held(live);
    }
    element.classList.remove('caret');
  }

  async function held(live) {
    while (live() && paused) await new Promise(next => setTimeout(next, 100));
  }

  // A window playing by itself waits while nobody can see it.
  async function rest(time, live) {
    await wait(time);
    while (live() && alone && !visible) await wait(300);
  }

  // The button asks to be pressed; a window playing by itself presses it after a moment.
  async function pressed(button, live) {
    button.disabled = false;
    button.classList.add('asks');
    let done = false;
    // Its own handler, so that the run before this one, as it ends, takes away only its own.
    const press = event => { done = true; if (event.isTrusted) lead(false); };
    button.addEventListener('click', press);
    for (let waited = 0; live() && !done; waited += 100) {
      await new Promise(next => setTimeout(next, 100));
      if (alone && visible && waited >= 1300) button.click();
    }
    button.removeEventListener('click', press);
    if (!live()) return;
    button.classList.remove('asks');
    if (button.dataset.press !== 'next') button.disabled = true;
  }

  // True where a press leads on to the next scene, null where the scene is over, false where another took its place.
  async function perform({ box }, live) {
    const parts = [...box.querySelectorAll('.line, [data-type], [data-from], [data-press]')];
    for (const part of parts) {
      if (part.matches('.line')) part.classList.add('wait');
      if (part.matches('[data-type], [data-from]')) {
        part.dataset.words ??= part.textContent;
        part.textContent = part.dataset.from ?? '';
        part.closest('.changed')?.classList.replace('changed', 'unchanged');
      }
      if (part.matches('[data-press]')) { part.disabled = true; part.classList.remove('asks'); }
    }
    await rest(350, live);
    for (const part of parts) {
      await held(live);
      if (!live()) return false;
      if (part.matches('.line')) {
        part.classList.remove('wait');
        if (!part.querySelector('[data-type]')) await wait(95);
      }
      if (part.matches('[data-type]')) {
        await type(part, part.dataset.words, live);
        await wait(250);
      }
      if (part.matches('[data-from]')) {
        await wait(400);
        part.closest('.unchanged')?.classList.replace('unchanged', 'changed');
        await type(part, part.dataset.words, live, 90);
      }
      if (part.matches('[data-press]:not(.line)')) {
        await pressed(part, live);
        if (!live()) return false;
        if (part.dataset.press === 'next') return true;
        // A question goes once it is answered.
        if (part.closest('.ask')) box.querySelectorAll('.ask, .notice').forEach(asked => asked.classList.add('wait'));
      }
    }
    // A row to click waits until its whole list is there.
    const row = box.querySelector('button.line');
    if (row) {
      await pressed(row, live);
      return live();
    }
    return live() ? null : false;
  }

  async function play(place) {
    current = place;
    const mine = ++run;
    const live = () => mine === run;
    const scene = scenes[place];
    const next = scene.step.querySelector('[data-next]');
    const held = document.activeElement?.closest('[data-scene]');
    for (const each of scenes) {
      if (each.step !== scene.step) continue;
      each.box.hidden = each !== scene;
      if (each === scene) each.beat.setAttribute('aria-current', 'step');
      else each.beat.removeAttribute('aria-current');
    }
    // A button that led here is hidden now: the keyboard goes on from this moment.
    if (held) scene.beat.focus({ preventScroll: true });
    next.classList.remove('asks');
    next.textContent = place + 1 < scenes.length ? `Next: ${scenes[place + 1].name}` : 'Start over';
    if (!started) return;
    busy = true;
    const done = await perform(scene, live);
    if (done === false) return;
    busy = false;
    if (done === null) {
      if (alone) await rest(2600, live);
      if (!live()) return;
      if (!alone) { next.classList.add('asks'); return; }
    }
    if (place + 1 < scenes.length) open(place + 1);
    else lead(false);
  }

  // A scene of another step is reached through its tab, which then plays it.
  let wanted = null;
  function open(place) {
    const step = steps.indexOf(scenes[place].step);
    if (!steps[step].hidden) { play(place); return; }
    wanted = place;
    // The keyboard goes on from the new step's moment, where it stood on something of the step that is now hidden.
    const inside = document.activeElement?.closest('.ws-panel');
    choose(step);
    if (inside) scenes[place].beat.focus({ preventScroll: true });
  }

  const choose = tabs(shell.querySelector('.workspace-tabs'), 0, (place, step) => {
    const to = wanted ?? scenes.findIndex(scene => scene.step === step);
    if (wanted === null && started) lead(false);
    wanted = null;
    play(to);
  });
  scenes.forEach(({ beat }, place) => beat.addEventListener('click', () => { lead(false); open(place); }));
  for (const step of steps) {
    const next = step.querySelector('[data-next]');
    next.hidden = false;
    next.addEventListener('click', () => {
      lead(false);
      const to = (current + 1) % scenes.length;
      open(to);
      scenes[to].step.querySelector('[data-next]').focus({ preventScroll: true });
    });
  }
  playing.hidden = still;
  playing.addEventListener('click', () => {
    lead(!alone, alone);
    // A scene that was held goes on by itself; one that is over leads to the next.
    if (alone && !busy) open((current + 1) % scenes.length);
  });
  // It starts when the window is reached, not before anyone can see it, and rests while it is out of sight.
  new IntersectionObserver(seen => {
    visible = seen.at(-1).isIntersecting;
    if (!visible || started) return;
    started = true;
    play(current);
  }, { threshold: 0.35 }).observe(shell);
})();

/* The downloads, the visitor's system first a command. */
(() => {
  tabs(document.querySelector('.os-tabs'), onLinux ? 1 : 0);
  for (const button of document.querySelectorAll('[data-copy]')) {
    button.hidden = false;
    button.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(document.getElementById(button.dataset.copy).textContent);
        button.textContent = 'Copied';
      } catch { button.textContent = 'Select it, then Ctrl+C'; }
      setTimeout(() => { button.textContent = 'Copy'; }, 1600);
    });
  }
})();

/* Parts come up as they are reached: a heading is typed, a card's lines are printed, the bars fill. Only what is still below
   the window is made ready, so nothing seen goes away; with less motion asked for, all of it simply stands there. */
(() => {
  if (!('IntersectionObserver' in window) || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
  const below = element => element.getBoundingClientRect().top > window.innerHeight;

  // Each run of words becomes what is typed and what is still to come. Both keep their place, so the lines never move.
  function split(heading) {
    const walker = document.createTreeWalker(heading, NodeFilter.SHOW_TEXT);
    const texts = [];
    while (walker.nextNode()) texts.push(walker.currentNode);
    return texts.map(text => {
      const typed = document.createElement('span');
      const rest = document.createElement('span');
      rest.className = 'untyped';
      rest.textContent = text.data;
      text.replaceWith(typed, rest);
      return { words: text.data, typed, rest };
    });
  }

  const headings = new Map();
  for (const heading of document.querySelectorAll('[data-types]')) {
    if (!below(heading)) continue;
    const whole = [...heading.childNodes].map(node => node.cloneNode(true));
    // Read whole by a screen reader while it is being typed.
    const named = heading.closest('h1, h2');
    named.setAttribute('aria-label', named.textContent);
    headings.set(heading, { whole, runs: split(heading) });
  }

  function type(heading) {
    const { whole, runs } = headings.get(heading);
    const length = runs.reduce((sum, run) => sum + run.words.length, 0);
    const pace = Math.min(26, 750 / length);
    const start = performance.now();
    (function step(now) {
      let left = Math.min(length, Math.max(0, Math.ceil((now - start) / pace)));
      const done = left === length;
      for (const run of runs) {
        const part = Math.min(run.words.length, left);
        run.typed.textContent = run.words.slice(0, part);
        run.rest.textContent = run.words.slice(part);
        run.typed.classList.toggle('caret', part > 0 && (part < run.words.length || run === runs.at(-1)));
        left -= part;
      }
      if (!done) { requestAnimationFrame(step); return; }
      setTimeout(() => {
        heading.replaceChildren(...whole);
        heading.closest('h1, h2').removeAttribute('aria-label');
      }, 400);
    })(start);
  }

  const watch = new IntersectionObserver(seen => {
    for (const { target, isIntersecting } of seen) {
      if (!isIntersecting) continue;
      watch.unobserve(target);
      if (headings.has(target)) type(target);
      else target.classList.replace('coming', 'here');
    }
  }, { rootMargin: '0px 0px -12% 0px', threshold: 0.2 });

  for (const heading of headings.keys()) watch.observe(heading);
  for (const part of document.querySelectorAll('[data-comes]')) {
    if (!below(part)) continue;
    part.querySelectorAll('.line').forEach((line, turn) => line.style.setProperty('--turn', turn));
    part.classList.add('coming');
    watch.observe(part);
  }
})();
