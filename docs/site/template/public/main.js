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

// Remember the reader's choice of C# or F# from page to page.
//
// Operator pages show each overload's signature in a C# | F# tab pair. The
// template keeps the choice only in the address (?tabs=fsharp), so the next
// page would open on C#. start() runs before the template reads the address:
// if the address names no tab and a choice was saved, start() puts that
// choice into the address; a tab the address names wins. A reader's click on
// a tab saves the choice in localStorage. If storage refuses to save, a new
// choice does not carry to the next page, though a choice saved earlier is
// still read. If storage cannot be read, the page opens as the template
// opens it, on the first tab. An address naming anything but csharp or
// fsharp loses that value first: the template puts it into a selector
// unescaped, and a quote there stops the page's start-up.
const tabKey = 'trill-docs-tab';
const tabChoices = ['csharp', 'fsharp'];
function rememberTab() {
  if (!document.querySelector('.tabGroup')) return;
  let saved = null;
  try { saved = localStorage.getItem(tabKey); } catch { /* storage unavailable */ }
  const params = new URLSearchParams(location.search);
  const asked = params.get('tabs');
  if (asked !== null && !tabChoices.includes(asked)) params.delete('tabs');
  if (!params.has('tabs') && tabChoices.includes(saved)) params.set('tabs', saved);
  if (params.get('tabs') !== asked) {
    const query = params.toString();
    history.replaceState(history.state, '', `${location.pathname}${query ? `?${query}` : ''}${location.hash}`);
  }
  const save = tab => {
    if (!tabChoices.includes(tab)) return;
    try { localStorage.setItem(tabKey, tab); } catch { /* storage unavailable */ }
  };
  // Only a reader's click: the template clicks the tab the address names,
  // which must not overwrite the saved choice.
  document.addEventListener('click', e => {
    if (e.isTrusted) save(e.target.closest?.('.tabGroup a[data-tab]')?.getAttribute('data-tab'));
  });
  // The keyboard. The template lets only the chosen tab take focus and
  // answers clicks, not keys. As in the usual tabs pattern, the Left and
  // Right arrows (and Home and End) on a focused tab choose the group's
  // previous or next tab (or first or last) and move focus to it.
  document.addEventListener('keydown', e => {
    // A key pressed with a modifier is the browser's or the reader's (Alt+Left
    // is Back), not the tabs'.
    if (e.altKey || e.ctrlKey || e.metaKey || e.shiftKey) return;
    const tab = e.target.closest?.('.tabGroup > ul > li > a[role=tab]');
    if (!tab || !['ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(e.key)) return;
    // Every such key belongs to the tabs, even when it leaves the choice as it
    // is (Home on the first tab): otherwise Home and End would scroll the page.
    e.preventDefault();
    const tabs = [...tab.closest('ul').querySelectorAll(':scope > li:not([hidden]) > a[role=tab]')];
    const at = tabs.indexOf(tab);
    const step = { Home: -at, End: tabs.length - 1 - at, ArrowLeft: -1, ArrowRight: 1 }[e.key];
    const next = tabs[(at + step + tabs.length) % tabs.length];
    if (!next || next === tab) return;
    next.click();
    next.focus();
    save(next.getAttribute('data-tab'));
  });
}

// Load the highlighter only when a reader first sees an overload's signature.
//
// The template loads its highlighter (highlight.js, about 326 KB compressed)
// on any page with a code block, as soon as the page loads. On most operator
// pages the only code blocks are the overloads' signatures, most of them in
// collapsed blocks. start() runs just before the template looks for code
// blocks. If the signatures are the page's only code blocks, it moves each
// one's text from its <code> element into a stand-in <span>, so the template
// finds none and loads nothing. When a signature first shows (its block open,
// its tab chosen, and scrolled into view), main.js puts every signature back
// and loads the highlighter to colour them. If that load fails, the
// signatures stay plain and the next signature to show, or the next block
// opened, tries again. Before printing, the signatures are put back, plain
// if the highlighter has not loaded. A page with any other code block, a
// browser without IntersectionObserver, and DocFX's PDF build are left to
// the template, which highlights every block as before.
//
// The file name is the template's, for the DocFX version in
// dotnet-tools.json; build.sh fails if the template no longer loads it.
const highlighter = './es-SW5M7S7F.min.js';
function deferHighlight() {
  const signatures = [...document.querySelectorAll('details.trill-overload pre > code')];
  if (!signatures.length || !window.IntersectionObserver || navigator.userAgent.includes('docfx/pdf')
    || document.querySelectorAll('pre code').length !== signatures.length) return false;
  const held = signatures.map(code => {
    const stand = document.createElement('span');
    stand.className = 'trill-signature';
    stand.append(...code.childNodes);
    code.replaceWith(stand);
    return [code, stand];
  });
  const restore = () => {
    for (const [code, stand] of held) {
      if (!stand.isConnected) continue;
      code.append(...stand.childNodes);
      stand.replaceWith(code);
      addCopyControl(code);
    }
  };
  // state: idle, loading, or done; attempts counts the loads tried.
  let state = 'idle', attempts = 0;
  const load = async () => {
    if (state !== 'idle') return;
    state = 'loading';
    restore();
    attempts++;
    try {
      // A failed module load is remembered by its address, so a retry asks
      // for the same file under another address.
      const { default: hljs } = await import(attempts === 1 ? highlighter : `${highlighter}?retry=${attempts}`);
      for (const [code] of held) hljs.highlightElement(code);
      state = 'done';
      observer.disconnect();
      document.removeEventListener('toggle', onToggle, true);
    } catch (e) {
      state = 'idle';
      console.error(e);
    }
  };
  const observer = new IntersectionObserver(entries => { if (entries.some(e => e.isIntersecting)) load(); });
  const onToggle = e => { if (e.target.matches?.('details.trill-overload') && e.target.open) load(); };
  for (const [, stand] of held) observer.observe(stand.parentElement);
  document.addEventListener('toggle', onToggle, true);
  window.addEventListener('beforeprint', restore);
  return true;
}

// The template gives each code block a copy control as the page starts,
// before main.js puts the held-back signatures back. This gives each of them
// a control that looks the same when it is put back (the same classes, title
// and icon), copying the signature's text and showing a tick for a second
// after each copy. It is a named button, which stays in the tab order while
// it shows the tick; main.css shows it on focus as well as on hover, and
// always on a screen without hover.
function addCopyControl(code) {
  const pre = code.parentElement;
  if (!pre || pre.querySelector(':scope > .code-action') || !code.textContent.trim()) return;
  const title = document.querySelector('meta[name="loc:copy"]')?.content ?? 'Copy';
  const button = document.createElement('button');
  const icon = document.createElement('i');
  button.type = 'button';
  button.title = title;
  button.setAttribute('aria-label', title);
  const ready = () => {
    button.className = 'btn border-0 code-action';
    icon.className = 'bi bi-clipboard';
  };
  ready();
  button.append(icon);
  let timer = 0;
  button.addEventListener('click', async () => {
    try { await navigator.clipboard.writeText(code.innerText); } catch { return; }
    button.className = 'btn border-0 link-success code-action';
    icon.className = 'bi bi-check-lg';
    clearTimeout(timer);
    timer = setTimeout(ready, 1000);
  });
  pre.append(button);
}

// On a page left to the template (see deferHighlight), the template gives
// the signatures its own copy links, which stop being focusable while they
// show the tick. It does so just after start() returns, in the same task, so
// a microtask then swaps each signature's link for main.js's button. Other
// code blocks keep the template's link.
function replaceCopyControls() {
  queueMicrotask(() => {
    for (const code of document.querySelectorAll('details.trill-overload pre > code')) {
      code.parentElement.querySelector(':scope > a.code-action')?.remove();
      addCopyControl(code);
    }
  });
}

// Open the overload a link points to (#ovl-…), on arrival and when the
// address's fragment changes, since each overload's block may start closed.
function openLinkedOverload() {
  const open = () => {
    let id = '';
    try { id = decodeURIComponent(location.hash.slice(1)); } catch { return; }
    const block = id && document.getElementById(id)?.closest('details.trill-overload');
    if (block && !block.open) block.open = true;
  };
  open();
  window.addEventListener('hashchange', open);
}

// The top bar's home link shows only the lockup, whose alternative text the
// template leaves empty (it would take _appName, which would also print the
// name beside the lockup). This gives the link its name.
function nameHomeLink() {
  document.querySelector('a.navbar-brand')?.setAttribute('aria-label', 'Trill documentation home');
}

export default {
  start() {
    nameHomeLink();
    deferSearch();
    rememberTab();
    if (!deferHighlight()) replaceCopyControls();
    openLinkedOverload();
  },
};
