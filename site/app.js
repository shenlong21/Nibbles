/* The theme strip: each choice recolours the page and shows the window in that theme. */
(() => {
  const strip = document.querySelector('.strip');
  const picture = document.querySelector('.opening picture');
  const image = picture.querySelector('img');
  const button = document.querySelector('.mode');
  const choices = [...strip.querySelectorAll('input')];
  const site = window.NibblesTheme;
  const system = window.matchMedia('(prefers-color-scheme: light)');
  const file = (look, size) => `assets/images/opening/${look}-${size}.webp`;
  // Until another look is swapped in, the page's own <picture> shows Passenger, light or dark as the system now asks.
  let swapped = null;
  let asked = null;
  const shown = () => swapped ?? `passenger-${system.matches ? 'light' : 'dark'}`;

  async function showPicture() {
    const look = `${site.theme}-${site.mode}`;
    // Set even when nothing is fetched, so that a picture still on its way is dropped.
    asked = look;
    if (look === shown()) return;
    const next = document.createElement('picture');
    const phone = document.createElement('source');
    phone.media = '(max-width: 640px)';
    phone.srcset = file(look, 'phone');
    phone.width = 1280;
    phone.height = 1400;
    const img = document.createElement('img');
    for (const name of ['width', 'height', 'sizes', 'alt']) img.setAttribute(name, image.getAttribute(name));
    // Inside its picture before it has a source, so that a phone fetches only the phone's.
    next.append(phone, img);
    img.srcset = `${file(look, '1x')} 1280w, ${file(look, '2x')} 2560w`;
    img.src = file(look, '1x');
    // The old picture stays until the new one can be drawn, and for good if it cannot be fetched.
    try { await img.decode(); } catch { return; }
    if (asked !== look) return;
    picture.replaceChildren(...next.childNodes);
    swapped = look;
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
  document.querySelector('.back').hidden = false;
  show();
})();

/* The visitor's system first, among the opening's buttons and in the download part. The elements are moved, so Tab follows. */
(() => {
  if (!/Linux/i.test(navigator.userAgent) || /Android/i.test(navigator.userAgent)) return;
  for (const selector of ['.opening .get', '.platforms']) {
    const list = document.querySelector(selector);
    list.prepend(list.querySelector('[data-os="linux"]'));
    list.querySelectorAll('.button').forEach((button, place) => button.classList.toggle('second', place > 0));
  }
})();

/* The film's still: a sharper one for a dense screen, and on a phone one whose words can be read. */
(() => {
  const film = document.querySelector('video');
  const narrow = window.matchMedia('(max-width: 640px)');
  const plain = film.getAttribute('poster');
  function still() {
    film.classList.toggle('tall', narrow.matches);
    film.poster = narrow.matches ? film.dataset.phonePoster : window.devicePixelRatio > 1 ? film.dataset.sharpPoster : plain;
  }
  narrow.addEventListener('change', still);
  // The phone's still is taller than the film: once it plays, the box is the film's own shape, with no band above it.
  film.addEventListener('play', () => { narrow.removeEventListener('change', still); film.classList.remove('tall'); }, { once: true });
  still();
})();
