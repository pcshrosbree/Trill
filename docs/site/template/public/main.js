// Load the diagram widget only on pages that have a diagram. This file is served
// from public/ at the site root, so the widget is one level up, in marbles/.
if (document.querySelector('.trill-marbles')) {
  import(new URL('../marbles/marbles.js', import.meta.url).href);
}

// Start search only when a reader first uses the search box.
//
// On every page load the template's script calls start() below, then starts
// search: it looks up the box by its id, search-query, and does nothing if
// there is no such box. Otherwise it starts a worker that fetches the whole
// search index (index.json), and keeps the box disabled until the index is
// ready. To defer that download, start() removes the box's id and enables
// the box. The first focus, pointer press, key press or input restores the
// id and starts the template's search code. The reader can type while the
// index loads. Once the template is ready, it receives the query currently
// in the box.
//
// If search fails to start (its worker fails to load, or it is not ready
// after 10 seconds), the box keeps the query and asks the reader to reload
// the page. If the index arrives later after all, search still runs.
//
// This relies on the box being the page's only element with the id
// search-query; check-site.mjs checks every built page for that. In a
// browser without workers, the box stays disabled, as the template leaves it.
function deferSearch() {
  const box = document.getElementById('search-query');
  if (!box || !box.form || !window.Worker) return;
  const form = box.form;
  box.removeAttribute('id');
  box.disabled = false;
  // The template stops Enter from submitting the form only once the index is
  // ready; before that, Enter would reload the page.
  form.addEventListener('submit', e => e.preventDefault());
  // A live region, in the page before its text changes, so that screen
  // readers announce the change.
  const status = document.createElement('span');
  status.className = 'search-status';
  status.setAttribute('role', 'status');
  form.append(status);
  // state: loading, failed, or null once search is ready.
  const show = (state, text) => {
    if (state) form.dataset.searchState = state;
    else delete form.dataset.searchState;
    status.textContent = text;
    if (state === 'loading') box.setAttribute('aria-busy', 'true');
    else box.removeAttribute('aria-busy');
  };
  let started = false;
  const begin = async () => {
    if (started) return;
    started = true;
    show('loading', 'Loading search…');
    let ready = false, slow = 0;
    // A definite failure stops the 10-second wait, so that its message stays.
    const failed = (text, definite) => {
      if (definite) clearTimeout(slow);
      if (!ready) show('failed', text);
    };
    slow = setTimeout(() => failed('Search is slow. Reload to retry.'), 10000);
    // The template sets docfx.searchReady once the index is ready, just after
    // it starts listening for input in the box.
    Object.defineProperty(window.docfx, 'searchReady', {
      configurable: true,
      get: () => ready,
      set: value => {
        ready = value;
        if (!value) return;
        clearTimeout(slow);
        show(null, '');
        if (box.value) box.dispatchEvent(new Event('input'));
      },
    });
    box.id = 'search-query';
    try {
      // The template's script has already loaded this module, so this fetches nothing.
      const { enableSearch } = await import('./search.min.js');
      // enableSearch creates its worker before it first waits. Catch that
      // worker, to hear if its script fails to load; the template only logs it.
      const Native = window.Worker;
      let worker = null;
      window.Worker = class extends Native { constructor(...args) { super(...args); worker = this; } };
      let starting;
      try { starting = enableSearch(); } finally { window.Worker = Native; }
      worker?.addEventListener('error', () => failed('Search failed. Reload the page.', true));
      await starting;
    } catch (e) {
      failed('Search failed. Reload the page.', true);
      console.error(e);
    }
  };
  for (const type of ['focus', 'pointerdown', 'keydown', 'input']) box.addEventListener(type, begin);
}

export default { start: deferSearch };
