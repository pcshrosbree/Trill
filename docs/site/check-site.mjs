// Browser check of the built site: every URL in urls.txt is served (an
// article, the redirect print.html, or the contents page toc.html), the
// menus link to every article, the 404 page works at a nested address, the
// home page's diagram, cards, footer and link-preview tags work, the Get
// started page's tabs show its samples' code and output, the sitemap
// lists the pages, every diagram goes live with no
// console error (a live output that differs from catalog.json is reported as
// one), the index page lists the catalogue's operators, search loads only once
// a reader uses the search box and then finds pages, every API reference page
// is served and listed, the overloads' highlighter loads only once a signature
// shows, the C# or F# choice carries between pages, a search for an
// operator's name lists its page above the API pages, a real pointer drag on
// the Join page changes its output, and the diagrams' palette follows the
// theme picked in the top bar, with the OS preference light and dark.
//
// Usage: node check-site.mjs <site dir> [chrome binary] [profile dir] [screenshot dir]
// Exit code 0 only if every check passes.
import { createServer } from 'node:http';
import { readFile, readdir, writeFile, mkdtemp, mkdir, stat } from 'node:fs/promises';
import { spawn } from 'node:child_process';
import { basename, dirname, extname, join, normalize, resolve, sep } from 'node:path';
import { tmpdir } from 'node:os';

const [bookArg, chromeBin = 'chromium', profileArg, shotDir] = process.argv.slice(2);
const root = resolve(bookArg);
const profile = profileArg ?? await mkdtemp(join(tmpdir(), 'trill-docs-'));
const MIME = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.json': 'application/json',
  '.wasm': 'application/wasm', '.svg': 'image/svg+xml', '.woff2': 'font/woff2' };
const sleep = ms => new Promise(r => setTimeout(r, ms));

// GitHub Pages publishes the fork's site under /Trill/ and answers any missing
// address under it with 404.html and status 404. The server does the same, so
// every link is checked as it resolves on Pages. build.sh gives 404.html this
// base; the check below requires it.
const prefix = '/Trill/';
const base404 = (await readFile(join(root, '404.html'), 'utf8')).match(/<base href="([^"]*)">/)?.[1];
// The file the server serves for a URL path, or null for a path outside the
// site. The index check maps links through this too.
const fileFor = pathname => {
  if (!pathname.startsWith(prefix)) return null;
  const path = normalize(join(root, decodeURIComponent(pathname.slice(prefix.length))));
  if (path !== root && !path.startsWith(root + sep)) return null;
  return path.endsWith(sep) || path === root ? join(path, 'index.html') : path;
};
// Every path the server is asked for, in order, so a check can count what a
// page fetched, its workers included.
const served = [];
// While this is a promise, the server holds the search index back until it
// settles, so a check can act while search is loading. held counts the
// requests it is holding.
let indexHold = null, held = 0;
// While set, the server answers the search worker's script with 404, so a
// check can see search fail to start.
let failWorker = false;
// While set to a path, the server answers the next request for it with 404
// and clears it, so a check can see a first load fail and a retry succeed.
let failOnce = null;
const server = createServer(async (req, res) => {
  const pathname = new URL(req.url, 'http://x').pathname;
  served.push(pathname);
  if (failWorker && pathname === `${prefix}public/search-worker.min.js`) { res.writeHead(404).end(); return; }
  if (failOnce === pathname) { failOnce = null; res.writeHead(404).end(); return; }
  if (indexHold && pathname === `${prefix}index.json`) { held++; await indexHold; held--; }
  const path = fileFor(pathname);
  if (!path) { res.writeHead(404).end(); return; }
  let body;
  try { body = await readFile(path); } catch {
    res.writeHead(404, { 'content-type': 'text/html' }).end(await readFile(join(root, '404.html')));
    return;
  }
  res.writeHead(200, { 'content-type': MIME[extname(path)] ?? 'application/octet-stream' }).end(body);
}).listen(0, '127.0.0.1');
await new Promise(r => server.on('listening', r));
const base = `http://127.0.0.1:${server.address().port}${prefix.slice(0, -1)}`;

const port = 9300 + Math.floor(Math.random() * 500);
// Headless Chrome reports no hover and no pointer; the check runs it as a
// desktop browser (hover, a fine pointer), and emulates touch where a step
// needs it.
const chrome = spawn(chromeBin, ['--headless=new', `--remote-debugging-port=${port}`, '--no-first-run',
  '--blink-settings=primaryHoverType=2,availableHoverTypes=2,primaryPointerType=4,availablePointerTypes=4',
  `--user-data-dir=${profile}`, '--window-size=1000,1200', 'about:blank'], { stdio: 'ignore' });
// A page that never goes live (a script error, say) would make every wait run
// to its limit. Stop the whole check, and the browser with it, after 5 minutes.
const watchdog = setTimeout(() => {
  console.error('check-site: gave up after 5 minutes');
  chrome.kill('SIGTERM');
  process.exit(3);
}, 300000);
let target;
for (let i = 0; i < 150 && !target; i++) {
  try { target = (await (await fetch(`http://127.0.0.1:${port}/json/list`)).json()).find(t => t.type === 'page'); }
  catch { await sleep(200); }
}
if (!target) { console.error(`could not start ${chromeBin}`); chrome.kill('SIGTERM'); process.exit(2); }

const ws = new WebSocket(target.webSocketDebuggerUrl);
await new Promise(r => ws.addEventListener('open', r));
let id = 0; const waiting = new Map(); let errors = []; let requests = []; const requestUrls = new Map();
// Each console error and exception is tagged with the document that raised it,
// so one that arrives after the check has moved on is reported against its own
// page, not the next one. Each main-frame navigation starts a new document
// (doc); an execution context belongs to the document current when it was
// created, and a worker to the document current when it started.
let doc = 0; const docUrl = new Map(); const contextDoc = new Map(); const sessionDoc = new Map();
// Every worker Chrome started, with its document. Chrome attaches the check to
// each one before it runs (Target.setAutoAttach below), so the check sees the
// worker's own requests and errors too.
const workers = [];
ws.addEventListener('message', async m => {
  const msg = JSON.parse(m.data);
  if (msg.id && waiting.has(msg.id)) { waiting.get(msg.id)(msg); waiting.delete(msg.id); }
  const session = msg.sessionId;
  if (msg.method === 'Page.frameNavigated' && !session && !msg.params.frame.parentId) { doc++; docUrl.set(doc, msg.params.frame.url); }
  if (msg.method === 'Runtime.executionContextCreated' && !session) contextDoc.set(msg.params.context.id, doc);
  const errorDoc = context => session ? sessionDoc.get(session) ?? doc : contextDoc.get(context) ?? doc;
  // Every response and failed load since the last visit, for the 404 check.
  // Each is tagged with the loader (the navigation) that made it.
  const key = `${session ?? ''}|${msg.params?.requestId}`;
  if (msg.method === 'Network.requestWillBeSent')
    requestUrls.set(key, { url: msg.params.request.url, loader: msg.params.loaderId });
  if (msg.method === 'Network.responseReceived')
    requests.push({ url: msg.params.response.url, type: msg.params.type, status: msg.params.response.status, loader: msg.params.loaderId });
  if (msg.method === 'Network.loadingFailed') {
    const sent = requestUrls.get(key);
    requests.push({ url: sent?.url ?? msg.params.requestId, type: msg.params.type, status: msg.params.errorText, loader: sent?.loader });
  }
  if (msg.method === 'Runtime.exceptionThrown')
    errors.push({ doc: errorDoc(msg.params.exceptionDetails.executionContextId), text: msg.params.exceptionDetails.exception?.description ?? 'exception' });
  if (msg.method === 'Runtime.consoleAPICalled' && msg.params.type === 'error')
    errors.push({ doc: errorDoc(msg.params.executionContextId), text: msg.params.args.map(a => a.value ?? a.description).join(' ') });
  if (msg.method === 'Target.attachedToTarget') {
    const s = msg.params.sessionId;
    sessionDoc.set(s, doc);
    workers.push({ type: msg.params.targetInfo.type, url: msg.params.targetInfo.url, doc });
    // The worker waits until it is told to run, so nothing it does is missed.
    await cdp('Network.enable', {}, s);
    await cdp('Network.setCacheDisabled', { cacheDisabled: true }, s);
    await cdp('Runtime.enable', {}, s);
    await cdp('Runtime.runIfWaitingForDebugger', {}, s);
  }
});
const cdp = (method, params = {}, sessionId) => new Promise(r => { const i = ++id; waiting.set(i, r);
  ws.send(JSON.stringify(sessionId ? { id: i, method, params, sessionId } : { id: i, method, params })); });
// The console errors that the current page raised since the last reset. Any
// that an earlier page raised (one the check had already left) fail here,
// against that page.
const docName = d => (docUrl.get(d) ?? 'an earlier page').replace(`${base}/`, '');
const pageErrors = () => {
  const own = [];
  for (const e of errors) {
    if (e.doc === doc) own.push(e.text);
    else fail(`${docName(e.doc)}: console error after the check left the page: ${e.text}`);
  }
  errors = [];
  return own;
};
// Before a navigation: any error not yet checked fails here, against the
// page that raised it, instead of being dropped.
const resetErrors = () => {
  for (const e of errors) fail(`${docName(e.doc)}: console error: ${e.text}`);
  errors = [];
};
const evaluate = async expr => (await cdp('Runtime.evaluate', { expression: expr, returnByValue: true })).result?.result?.value;
// As evaluate, but an exception thrown in the page fails the check, naming
// what the check was doing; the checks of the overloads, the mark and the API
// reference use it for their set-up and clean-up. (evaluate itself stays
// silent: the older checks poll with it while a page may be navigating.)
const mustEvaluate = async (expr, what) => {
  const r = (await cdp('Runtime.evaluate', { expression: expr, returnByValue: true, awaitPromise: true })).result;
  if (!r || r.exceptionDetails) {
    fail(`${what}: ${r?.exceptionDetails?.exception?.description ?? r?.exceptionDetails?.text ?? 'no result from the page'}`);
    return undefined;
  }
  return r.result?.value;
};
async function shot(name) {
  if (!shotDir) return;
  await mkdir(shotDir, { recursive: true });
  const { width, height } = (await cdp('Page.getLayoutMetrics')).result.cssContentSize;
  const r = await cdp('Page.captureScreenshot', { format: 'png', captureBeyondViewport: true, clip: { x: 0, y: 0, width, height, scale: 1 } });
  await writeFile(join(shotDir, `${name}.png`), Buffer.from(r.result.data, 'base64'));
}
async function visit(path) {
  resetErrors(); requests = [];
  await cdp('Page.navigate', { url: `${base}/${path}` });
  let state = {};
  for (let i = 0; i < 300; i++) {
    await sleep(100);
    state = await evaluate(`({ total: document.querySelectorAll('.trill-marbles').length,
      live: document.querySelectorAll('.trill-marbles[data-ready=live]').length })`) ?? {};
    if (state.total > 0 && state.live === state.total) break;
  }
  return state;
}

// visit(), failing if not every diagram on the page went live.
async function visitLive(path) {
  const state = await visit(path);
  if (!state.total || state.live !== state.total) fail(`${path}: ${state.live ?? 0} of ${state.total ?? 0} diagrams went live`);
  return state;
}

// Every event glyph (bar, marble, label, edge tick) must lie inside its
// diagram's viewBox: data that agrees with Trill is no use if it is clipped.
async function geometryProblems() {
  return await evaluate(`[...document.querySelectorAll('.trill-marbles svg')].flatMap(svg => {
    const vb = svg.viewBox.baseVal;
    return [...svg.querySelectorAll('.ev')].map(g => [g, g.getBBox()])
      .filter(([, b]) => b.x < -0.5 || b.x + b.width > vb.width + 0.5 || b.y < -0.5 || b.y + b.height > vb.height + 0.5)
      .map(([g, b]) => 'clipped glyph "' + g.textContent.trim() + '" spans x ' + b.x.toFixed(0) + '..' + (b.x + b.width).toFixed(0)
        + ', y ' + b.y.toFixed(0) + '..' + (b.y + b.height).toFixed(0) + ' of ' + vb.width + 'x' + vb.height);
  })`) ?? ['could not measure geometry'];
}

// Press on the element that the JavaScript expression `target` returns, move it
// by the given number of time units in small steps, release, and let the
// recompute finish.
async function drag(target, units, beforeRelease) {
  // Scroll the target into view and let layout settle before measuring it.
  await evaluate(`(${target}).scrollIntoView({ block: 'center' })`);
  await sleep(150);
  const box = await evaluate(`(() => { const t = (${target});
    const r = t.getBoundingClientRect();
    const s = t.closest('svg');
    const vb = s.viewBox.baseVal;
    return { x: r.left + Math.min(10, r.width / 2), y: r.top + r.height / 2,
      unit: s.getBoundingClientRect().width / vb.width * (vb.width - 84 - 24) / Number(s.dataset.axisEnd) }; })()`);
  const mouse = (type, x) => cdp('Input.dispatchMouseEvent', { type, x, y: box.y, button: 'left', buttons: type === 'mouseReleased' ? 0 : 1, clickCount: 1 });
  await mouse('mousePressed', box.x);
  const steps = 2 * Math.abs(units), dir = Math.sign(units);
  for (let k = 1; k <= steps; k++) { await mouse('mouseMoved', box.x + dir * k * box.unit / 2); await sleep(30); }
  await sleep(100);
  if (beforeRelease) await beforeRelease(box.x + units * box.unit, box.unit);
  await mouse('mouseReleased', box.x + units * box.unit);
  await sleep(300);
}

// After a drag scenario, before the next visit() clears them: any console
// error or exception raised during the drags is a failure, and the diagram
// must still be live.
async function scenarioErrors(name) {
  for (const e of pageErrors()) fail(`${name}: console error: ${e}`);
  const states = await evaluate("[...document.querySelectorAll('.trill-marbles')].map(d => d.dataset.ready)") ?? [];
  if (!states.length || states.some(s => s !== 'live')) fail(`${name}: not every diagram is still live (${states.join(', ')})`);
}

// Runs in the page: scrolls an element into view as a reader could. Chrome's
// scrollIntoView also scrolls a container whose overflow is hidden, which a
// reader cannot scroll, so each such container (and the viewport, if the page
// hides its overflow) is put back where it was, axis by axis. The viewport and
// containers a reader can scroll stay scrolled.
const reveal = `(el => {
  const root = document.documentElement, rootStyle = getComputedStyle(root), bodyStyle = getComputedStyle(document.body);
  // The body's overflow applies to the viewport when the root's is visible.
  const hidden = (p, axis) => {
    const own = getComputedStyle(p)['overflow' + axis];
    if (p === document.body) return rootStyle['overflow' + axis] !== 'visible' && own === 'hidden';
    return (p === root && own === 'visible' ? bodyStyle['overflow' + axis] : own) === 'hidden';
  };
  const kept = [];
  for (let p = el.parentElement; p; p = p.parentElement) kept.push([p, hidden(p, 'X'), hidden(p, 'Y'), p.scrollLeft, p.scrollTop]);
  // Instant, so that the page can be measured at once, even where it scrolls smoothly.
  el.scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'instant' });
  for (const [p, x, y, left, top] of kept)
    if (x || y) p.scrollTo({ left: x ? left : p.scrollLeft, top: y ? top : p.scrollTop, behavior: 'instant' });
})`;

// Runs in the page: whether some part of an element shows, scrolled into view
// as a reader could scroll it (scroll true; see reveal) or where it is (scroll
// false). An element under an opacity(0) filter, its own or an ancestor's,
// does not show. Each of its client rects (one per line of a wrapped link) is cut
// down to the viewport, to the padding box of every ancestor that clips its
// overflow (such as a collapsed list with max-height 0 and overflow hidden),
// on each axis it clips, and to the clip-path of the element and of each
// ancestor; the element shows if any rect keeps some area. Only a clip-path
// inset() without rounded corners is measured; any other clip-path, a rounded
// inset() included, counts as hiding everything, since the check cannot
// measure it. Rounded corners (border-radius) of a clipping ancestor are not
// measured either. Nor is a clip under a transform other than a translation,
// on the clipping element or an ancestor: its lengths are taken before the
// transform and its box after. Nor is a clip with a rotation or skew between
// it and the element, which makes the element's client rects bounding boxes
// larger than what it draws. Such clips also count as hiding everything (the
// sidebar's failure message names the transform). The check measures boxes,
// not pixels: a positive intersection can be empty padding. (A hit test
// is not used: it skips an element with pointer-events: none, as the
// template's link to the current page is, and misses a link whose text wraps.)
const visibleArea = `((el, scroll) => {
  if (!el?.checkVisibility({ checkOpacity: true, visibilityProperty: true })) return false;
  // checkVisibility does not see an opacity(0) filter on the element or an ancestor.
  for (let p = el; p; p = p.parentElement) if (/opacity\\(0(\\.0*)?\\)/.test(getComputedStyle(p).filter)) return false;
  if (scroll) (${reveal})(el);
  // Whether the element or an ancestor has a transform other than a translation.
  const transformed = e => {
    for (; e; e = e.parentElement) {
      const s = getComputedStyle(e);
      if (s.scale !== 'none' || s.rotate !== 'none'
        || (s.transform !== 'none' && !/^matrix\\(1, 0, 0, 1, [^,]+, [^,]+\\)$/.test(s.transform))) return true;
    }
    return false;
  };
  // Whether any element from e up to (not including) the clipping element
  // rotates or skews: then e's client rects are bounding boxes of a turned
  // shape, larger than what it draws. A scale or translation keeps them exact.
  const turned = (e, clip) => {
    for (; e && e !== clip; e = e.parentElement) {
      const s = getComputedStyle(e);
      const m = s.transform.match(/^matrix\\(([^,]+), ([^,]+), ([^,]+), ([^,]+), [^,]+, [^,]+\\)$/);
      if (s.rotate !== 'none' || (s.transform !== 'none' && !(m && parseFloat(m[2]) === 0 && parseFloat(m[3]) === 0))) return true;
    }
    return false;
  };
  // The rectangle an inset() clip-path without rounded corners leaves of an
  // element's border box, or null for any other clip-path.
  const inset = (e, clip) => {
    const m = clip.match(/^inset\\(([^()]*)\\)( border-box)?$/);
    const parts = m && !m[1].includes('round') ? m[1].trim().split(/\\s+/) : [];
    if (!parts.length || parts.length > 4) return null;
    const [t, r = t, b = t, l = r] = parts, q = e.getBoundingClientRect();
    const px = (v, size) => /^-?[\\d.]+%$/.test(v) ? parseFloat(v) / 100 * size : /^-?[\\d.]+(px)?$/.test(v) ? parseFloat(v) : NaN;
    const d = [px(t, q.height), px(r, q.width), px(b, q.height), px(l, q.width)];
    return d.some(Number.isNaN) ? null : { left: q.left + d[3], top: q.top + d[0], right: q.right - d[1], bottom: q.bottom - d[2] };
  };
  const clips = [];
  // The root's overflow clips to the viewport, cut below.
  for (let p = el; p; p = p.parentElement) {
    const s = getComputedStyle(p);
    // Overflow is clipped at the padding edge (inside borders and scroll
    // bars), on each axis that does not show it. It does not apply to inline boxes.
    if (p !== el && p !== document.documentElement && s.display !== 'inline' && (s.overflowX !== 'visible' || s.overflowY !== 'visible')) {
      if (transformed(p) || turned(el, p)) return false;
      const q = p.getBoundingClientRect(), left = q.left + p.clientLeft, top = q.top + p.clientTop;
      clips.push({ left: s.overflowX === 'visible' ? -Infinity : left, right: s.overflowX === 'visible' ? Infinity : left + p.clientWidth,
        top: s.overflowY === 'visible' ? -Infinity : top, bottom: s.overflowY === 'visible' ? Infinity : top + p.clientHeight });
    }
    if (s.clipPath !== 'none') {
      if (transformed(p) || (p !== el && turned(el, p))) return false;
      const q = inset(p, s.clipPath);
      if (!q) return false;
      clips.push(q);
    }
  }
  return [...el.getClientRects()].some(r => {
    let l = Math.max(r.left, 0), t = Math.max(r.top, 0), rt = Math.min(r.right, innerWidth), b = Math.min(r.bottom, innerHeight);
    for (const q of clips) { l = Math.max(l, q.left); t = Math.max(t, q.top); rt = Math.min(rt, q.right); b = Math.min(b, q.bottom); }
    return rt - l > 0 && b - t > 0;
  });
})`;

let failures = 0;
const fail = msg => { failures++; console.log(`FAIL ${msg}`); };
try {
  await cdp('Runtime.enable'); await cdp('Page.enable'); await cdp('Network.enable');
  await cdp('Network.setCacheDisabled', { cacheDisabled: true });
  await cdp('Target.setAutoAttach', { autoAttach: true, waitForDebuggerOnStart: true, flatten: true });

  // Every URL in urls.txt (beside this script) must still be served: links in
  // the README, in issues and elsewhere point at them. Add to the list; never
  // remove from it.
  const urls = (await readFile(new URL('urls.txt', import.meta.url), 'utf8')).split('\n').map(u => u.trim()).filter(Boolean);
  // Each must serve an article, except the old print URL, which must redirect
  // to the home page, and DocFX's contents page for the top bar (toc.html,
  // mdBook's contents page before). No other URL may redirect: that would turn
  // an article into a pointer to another page. The home page, index.html, is
  // an article.
  // Each body is parsed by the browser's own HTML parser (DOMParser), so a
  // refresh or an article is found however its markup is spelled, and an
  // article inside a comment does not count.
  const redirects = new Map([['print.html', 'index.html']]);
  // A refresh's target is resolved as the browser would: against the page's
  // own URL and any <base> in it, so a target that leaves /Trill/ is caught.
  const parse = (body, url) => evaluate(`(() => {
    const d = new DOMParser().parseFromString(${JSON.stringify(body)}, 'text/html');
    const base = new URL(d.querySelector('base[href]')?.getAttribute('href') ?? '', ${JSON.stringify(url)});
    const refresh = [...d.querySelectorAll('meta[http-equiv]')].filter(m => m.getAttribute('http-equiv').trim().toLowerCase() === 'refresh');
    const target = m => { const t = (m.getAttribute('content') ?? '').match(/^\\s*(\\d+)\\s*;\\s*url\\s*=\\s*'?([^']*)'?\\s*$/i);
      return !t ? '?' : t[1] !== '0' ? 'a refresh after ' + t[1] + ' s' : new URL(t[2], base).href; };
    return { targets: refresh.map(target), articles: [...d.querySelectorAll('article')].map(a => a.textContent.trim().length) };
  })()`);
  const gone = [], wrong = [];
  for (const u of urls) {
    const r = await fetch(`${base}/${u}`);
    if (r.status !== 200) { gone.push(`${u} (${r.status})`); continue; }
    const { targets = ['?'], articles = [] } = await parse(await r.text(), `${base}/${u}`) ?? {};
    if (redirects.has(u)) {
      const want = `${base}/${redirects.get(u)}`;
      if (targets.length !== 1 || targets[0] !== want) wrong.push(`${u} redirects to ${targets.join(', ') || 'nothing'}, not ${want}`);
    } else if (targets.length) wrong.push(`${u} redirects`);
    else if (u !== 'toc.html' && (articles.length !== 1 || articles[0] === 0)) wrong.push(`${u} has ${articles.length ? 'an empty article' : 'no article'}`);
  }
  if (gone.length) fail(`${gone.length} of ${urls.length} URLs are not served: ${gone.join(', ')}`);
  for (const w of wrong) fail(w);
  if (!gone.length && !wrong.length) console.log(`ok   all ${urls.length} URLs in urls.txt are served; only ${[...redirects.keys()].join(' and ')} redirects, as it should`);
  // Parsing cannot show that Chrome follows a refresh (one inside <noscript>
  // is inert while scripts run), so Chrome opens the redirect and must arrive
  // at the home page within 3 seconds, in one hop: the only pages it opens on
  // the way are print.html and index.html.
  for (const [u, to] of redirects) {
    const end = `${base}/${to}`;
    // The 3 seconds run from just before the navigation, on the monotonic clock.
    const deadline = performance.now() + 3000;
    resetErrors();
    // Each page Chrome opens from here on is a new document (doc), with its address.
    const firstDoc = doc + 1;
    await cdp('Page.navigate', { url: `${base}/${u}` });
    let at = '';
    let seenAt = Infinity;
    while (at !== end && performance.now() < deadline) {
      await sleep(100);
      at = await evaluate('location.href') ?? '';
      if (at === end) seenAt = performance.now();
    }
    // The arrival counts only if it was seen within the 3 seconds.
    const opened = [...docUrl].filter(([d]) => d >= firstDoc).map(([, url]) => url);
    if (at !== end) fail(`${u}: Chrome did not reach ${end} within 3 seconds; last URL: ${at || 'unknown'}`);
    else if (seenAt > deadline) fail(`${u}: Chrome first reported ${end} after the 3-second deadline`);
    else if (opened.length !== 2 || opened[0] !== `${base}/${u}` || opened[1] !== end)
      fail(`${u}: Chrome opened ${opened.join(', then ')} on the way to ${to}; want ${u}, then ${to}, in one hop`);
    else console.log(`ok   ${u}: Chrome arrives at ${to} in one hop`);
  }
  // The check-only page is removed before publishing, and the 404 page is no
  // search result: the search index must list neither.
  const indexed = Object.entries(JSON.parse(await readFile(join(root, 'index.json'), 'utf8'))).flatMap(([key, doc]) => [key, doc.href]);
  const unwanted = indexed.filter(h => h.startsWith('check/') || h === '404.html');
  if (!indexed.includes('introduction.html')) fail('the search index does not list the introduction, so the next check proves nothing');
  else if (unwanted.length) fail(`the search index lists ${[...new Set(unwanted)].join(', ')}`);
  else console.log('ok   the search index lists neither the check-only page nor the 404 page');
  // main.js finds the search box by its id, search-query, and DocFX's script
  // takes any element with that id for the box: no built page may give the id
  // to anything else, such as a heading titled "Search query". Each page is
  // parsed by the browser's own HTML parser (DOMParser), so the id is found
  // however its markup is spelled (an upper-case attribute name, a character
  // reference) and not inside a comment. On a page with the search form, the
  // only element with the id must be the form's search input; on any other
  // page, no element may have it.
  const idClash = [];
  for (const f of (await readdir(root, { recursive: true })).filter(f => f.endsWith('.html'))) {
    const html = await readFile(join(root, f), 'utf8');
    const ok = await evaluate(`(() => {
      const d = new DOMParser().parseFromString(${JSON.stringify(html)}, 'text/html');
      const owners = [...d.querySelectorAll('[id]')].filter(e => e.id === 'search-query');
      const input = d.querySelector('form#search input[type=search]');
      return owners.length === 0 || (owners.length === 1 && owners[0] === input);
    })()`);
    if (ok !== true) idClash.push(f);
  }
  if (idClash.length) fail(`the id search-query is used other than by the search box, on ${idClash.join(', ')}`);
  else console.log('ok   no built page uses the id search-query for anything but the search box');

  // Every operator page; operators/toc.html is DocFX's contents page for the operators' sidebar, not an operator.
  const pages = ['introduction.html', ...(await readdir(join(root, 'operators'))).filter(f => f.endsWith('.html') && f !== 'toc.html').map(f => `operators/${f}`)];
  for (const page of pages) {
    const { total, live } = await visit(page);
    if (!total || live !== total) fail(`${page}: ${live ?? 0} of ${total ?? 0} diagrams went live`);
    const pageErrs = pageErrors();
    for (const e of pageErrs) fail(`${page}: console error: ${e}`);
    const clipped = await geometryProblems();
    for (const c of clipped) fail(`${page}: ${c}`);
    if (total && live === total && !pageErrs.length && !clipped.length) console.log(`ok   ${page}`);
  }

  // The index page must list exactly the catalogue's operators, in catalogue
  // order, each under its category heading. Reading the rendered page means the
  // check sees whatever DocFX made of operators.md, HTML included. An entry is
  // a link to an operator page in the first cell of a table row, under the
  // nearest second-level heading above it. Entries are taken in the order they
  // are drawn (top to bottom, then left to right), not in source order. A link
  // or heading counts only if some text or image inside it is drawn: not
  // hidden, not under an opacity(0) filter, text painted with a fill or stroke
  // colour that is not fully transparent, with a non-zero area. Headings are
  // compared by their displayed text: innerText without the text that is not
  // drawn. Some content is not supported, because the check cannot read what
  // it displays reliably, and the check fails on it rather than guess: CSS or
  // code brought by the page's own content (style, link, script, template,
  // iframe, object or embed elements, or style, dir or on* attributes);
  // anything but text and simple inline formatting in a heading; and, on or
  // inside a heading or first-cell link, generated text (::before or ::after
  // content other than an empty string) or ::first-letter or ::first-line
  // styling that changes the letters' fill colour, opacity or size. The book's
  // own stylesheets are trusted not to restyle index text in other ways the
  // check does not read, such as a text shadow or a layout that reorders
  // words. Links are resolved against the
  // page and mapped to a file by the server's own fileFor; a link is an entry
  // when that file exists in operators/, which is exactly when the server
  // serves that operator's page for it. Visibility is judged from styles and
  // layout, not pixels: an entry that draws nothing (an empty or transparent
  // image), or that is clipped, covered by another element or placed off the
  // page, still counts.
  //
  // indexLinks runs in the page (its source is sent to the browser). It returns
  // the drawn first-cell links in drawn order as [heading, pathname] pairs, for
  // links to this site, and the unsupported content it found.
  function indexLinks() {
    // Visibility is read from the text's own element below: a child can be
    // visible inside a hidden parent, so the boxed ancestor is not asked.
    const opts = { opacityProperty: true, checkOpacity: true };
    // An element with display: contents has no box; its nearest boxed ancestor decides display and opacity.
    const boxed = el => { while (el && getComputedStyle(el).display === 'contents') el = el.parentElement; return el; };
    // checkVisibility does not see an opacity(0) filter on the element or an ancestor.
    const zeroFilter = s => /opacity\(0(\.0*)?\)/.test(s.filter);
    const filtered = el => { for (; el; el = el.parentElement) if (zeroFilter(getComputedStyle(el))) return true;
      return false; };
    // A canvas reads any CSS colour's alpha, whatever notation it is written in.
    const ctx = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
    const clear = c => { ctx.clearRect(0, 0, 1, 1); ctx.fillStyle = '#000'; ctx.fillStyle = c; ctx.fillRect(0, 0, 1, 1);
      return ctx.getImageData(0, 0, 1, 1).data[3] === 0; };
    // Glyphs are painted with the text-fill colour (which defaults to color) and any text stroke.
    const inked = s => !clear(s.webkitTextFillColor) || (parseFloat(s.webkitTextStrokeWidth) > 0 && !clear(s.webkitTextStrokeColor));
    // DocFX's template adds an AnchorJS permalink to each heading: an empty link,
    // the heading's last node, to the heading's own id, with exactly these
    // attribute values, and a CSS-generated '#'. That exact element is the
    // template's, not the page's, and every scan skips it; anything that differs
    // in any attribute, value or position is checked like any other link.
    const anchorAttrs = { class: 'anchorjs-link ', 'aria-label': 'Anchor', 'data-anchorjs-icon': '#',
      style: 'margin-left: 0.1875em; padding-right: 0.1875em; padding-left: 0.1875em;' };
    const templateChrome = e => {
      const h = e.parentElement;
      return e.localName === 'a' && h?.matches('h1, h2, h3, h4, h5, h6') && h.lastChild === e
        && e.childNodes.length === 0 && h.id !== '' && e.getAttribute('href') === '#' + h.id
        && e.attributes.length === Object.keys(anchorAttrs).length + 1
        && Object.entries(anchorAttrs).every(([name, value]) => e.getAttribute(name) === value);
    };
    // An element and everything inside it.
    const within = el => [el, ...el.querySelectorAll('*')].filter(e => !templateChrome(e));
    // Whether CSS generates content on el or inside it: ::before or ::after
    // content other than none, normal or an empty string.
    const generates = el => within(el).some(e => ['::before', '::after'].some(which =>
      !['none', 'normal', '""'].includes(getComputedStyle(e, which).content)));
    // Whether ::first-letter or ::first-line on el or inside it draws part of
    // the text differently: another fill colour, opacity or size. (Chrome does
    // not apply a text stroke there, and innerText already shows a case change.)
    const glyphStyle = ['webkitTextFillColor', 'fontSize'];
    const partStyled = el => within(el).some(e => ['::first-letter', '::first-line'].some(which => {
      const own = getComputedStyle(e), part = getComputedStyle(e, which);
      return part.opacity !== '1' || glyphStyle.some(p => part[p] !== own[p]);
    }));
    // The top-left of an element's first drawn piece and its non-blank text
    // nodes that draw nothing, or null if nothing in it is drawn.
    const drawn = el => {
      let first = null; const undrawn = [];
      const note = rs => { for (const r of rs) if (!first || r.top < first.top || (r.top === first.top && r.left < first.left)) first = r; };
      const walk = document.createTreeWalker(el, NodeFilter.SHOW_TEXT | NodeFilter.SHOW_ELEMENT);
      for (let n = walk.currentNode; n; n = walk.nextNode()) {
        const isText = n.nodeType === Node.TEXT_NODE;
        if (isText ? !n.data.trim() : !n.matches('img, svg')) continue;
        const owner = isText ? n.parentElement : n, style = getComputedStyle(owner);
        let rects = [];
        if (boxed(owner)?.checkVisibility(opts) && style.visibility === 'visible' && !filtered(owner)
            && (!isText || inked(style))) {
          if (isText) { const r = document.createRange(); r.selectNodeContents(n); rects = [...r.getClientRects()]; }
          else rects = [...n.getClientRects()];
          rects = rects.filter(r => r.width > 0 && r.height > 0);
        }
        if (!rects.length) { if (isText) undrawn.push(n); continue; }
        note(rects);
      }
      return first && { top: first.top, left: first.left, undrawn };
    };
    // An element's displayed text, with the text nodes that draw nothing blanked while it is read.
    const shownText = (el, undrawn) => {
      const saved = undrawn.map(n => n.data);
      undrawn.forEach(n => { n.data = ''; });
      const text = el.innerText;
      undrawn.forEach((n, i) => { n.data = saved[i]; });
      return text.replace(/\s+/g, ' ').trim();
    };
    const items = [], unsupported = [];
    // The page's content may not bring its own CSS or code: no style, link,
    // script, template or embedded-document element, and no style, dir or
    // event-handler attribute. The page's HTML could close the article (or
    // main) and put a stylesheet after it, so the whole body is scanned, not
    // only the article: the template keeps its own stylesheets and scripts in
    // the head, which is trusted.
    const ownCode = 'style, link, script, template, iframe, object, embed';
    const ownAttr = a => a.name === 'style' || a.name === 'dir' || a.name.startsWith('on');
    // The html and body elements themselves are included: HTML moves the
    // attributes of a second <html> or <body> tag in the page onto them.
    for (const e of [document.documentElement, document.body, ...document.querySelectorAll('body *')]) {
      if (templateChrome(e)) continue;
      const attr = [...e.attributes].find(ownAttr);
      if (e.matches(ownCode) || attr) unsupported.push(`<${e.localName}${attr ? ' ' + attr.name : ''}> in the page`);
    }
    // A heading may contain only text and simple inline formatting, so that
    // innerText holds everything it displays (an input or image would not be in it).
    const inHeading = 'a, b, strong, i, em, code, span, br, s, del, u, small, sub, sup';
    for (const e of document.querySelectorAll('article h2 *'))
      if (!templateChrome(e) && !e.matches(inHeading)) unsupported.push(`<${e.localName}> in heading "${e.closest('h2').textContent.trim()}"`);
    for (const el of document.querySelectorAll('article h2, article table tr > :is(td, th):first-child a[href]')) {
      if (generates(el) || partStyled(el)) unsupported.push(`CSS-generated text or ::first-letter/::first-line styling on ${el.tagName === 'H2' ? `heading "${el.textContent.trim()}"` : `link ${el.getAttribute('href')}`}`);
      const d = drawn(el);
      if (d) items.push({ el, top: d.top, left: d.left, text: el.tagName === 'H2' ? shownText(el, d.undrawn) : '' });
    }
    items.sort((a, b) => a.top - b.top || a.left - b.left);
    const out = []; let heading = '(no heading)';
    for (const { el, text } of items) {
      if (el.tagName === 'H2') { heading = text; continue; }
      const url = new URL(el.href);
      if (url.origin === location.origin) out.push([heading, url.pathname]);
    }
    return { linked: out, unsupported };
  }
  // Waits up to 10 seconds, on the monotonic clock, for a condition in the
  // page. A reply that arrives after that, as from a page whose main thread was
  // blocked, does not count. If the condition never holds and a failure message
  // is given, that is a failure. Returns whether it held.
  const settle = async (ready, failure) => {
    const deadline = performance.now() + 10000;
    for (;;) {
      const ok = await evaluate(ready);
      if (performance.now() > deadline) break;
      if (ok) return true;
      await sleep(100);
    }
    if (failure) fail(failure);
    return false;
  };
  resetErrors();
  await cdp('Page.navigate', { url: `${base}/operators.html` });
  await settle("document.readyState === 'complete'", 'index: operators.html did not finish loading within 10 seconds');
  const { linked = [], unsupported = [] } = await evaluate(`(${indexLinks})()`) ?? {};
  // A link is an entry when the server would serve operators/<id>.html for it.
  const operatorDir = join(root, 'operators');
  const onIndex = [];
  for (const [heading, pathname] of linked) {
    let file;
    try { file = fileFor(pathname); } catch { continue; }
    const m = file && dirname(file) === operatorDir ? basename(file).match(/^(.+)\.html$/) : null;
    // The server answers a missing file with 404.
    if (m && (await stat(file).catch(() => null))?.isFile()) onIndex.push(`${heading}: ${m[1]}`);
  }
  const catalogue = JSON.parse(await readFile(join(root, 'marbles', 'catalog.json'), 'utf8')).map(e => `${e.category}: ${e.id}`);
  const at = catalogue.findIndex((want, i) => onIndex[i] !== want);
  if (unsupported.length) {
    fail(`index: not supported: ${unsupported.join('; ')}`);
  } else if (at >= 0 || onIndex.length !== catalogue.length) {
    const i = at >= 0 ? at : catalogue.length;
    fail(`index: entry ${i + 1} is "${onIndex[i] ?? 'missing'}", the catalogue has "${catalogue[i] ?? 'nothing'}" (${onIndex.length} entries on the page, ${catalogue.length} in the catalogue)`);
  } else console.log(`ok   operators.html (${onIndex.length} entries)`);

  // Pages answers a missing address with 404.html, and the address may be
  // nested, so the page's own relative links would resolve in the wrong folder.
  // At operators/missing.html the page must still say what happened, and load
  // its styles, scripts, top bar and search: every request but the page itself
  // succeeds, every stylesheet has rules, the top bar has the same links as on
  // the introduction, the search box is enabled, which the template's script
  // does on start-up, and a query typed into it finds the Join page.
  // The template's menu toggles link to "#" (this page), so only page links are compared.
  const topBar = "[...document.querySelectorAll('#navbar a[href]')].filter(a => !a.getAttribute('href').startsWith('#')).map(a => a.href).sort().join(' ')";
  // The search box. main.js takes its id off until a reader first uses it.
  const box = "document.querySelector('#search input')";
  const navReady = `document.readyState === 'complete' && document.querySelectorAll('#navbar a[href]').length > 0
    && ${box}?.disabled === false`;
  // Typing as a reader does: a key press for each character.
  const press = async (key, text = '', keyCode = 0) => {
    await cdp('Input.dispatchKeyEvent', { type: text ? 'keyDown' : 'rawKeyDown', key, code: key.length > 1 ? key : undefined, text, windowsVirtualKeyCode: keyCode });
    await cdp('Input.dispatchKeyEvent', { type: 'keyUp', key, code: key.length > 1 ? key : undefined, windowsVirtualKeyCode: keyCode });
  };
  const type = async s => { for (const ch of s) await press(ch, ch, ch.toUpperCase().charCodeAt(0)); };
  // The box's state, and the pages its visible search results link to (as
  // full URLs without the query). The status counts only if some of it shows
  // where it is, next to the box; a result, if some of it shows once scrolled
  // into view as a reader could (visibleArea, as for the sidebar's links).
  const boxState = `(() => { const b = ${box}, st = document.querySelector('#search [role=status]');
    return { enabled: b?.disabled === false, focused: !!b && document.activeElement === b, busy: b?.getAttribute('aria-busy') ?? null,
      status: (${visibleArea})(st, false) ? st.textContent.trim() : '', value: b?.value ?? null, state: b?.form?.dataset.searchState ?? null,
      results: (() => { const x = scrollX, y = scrollY;
        const shown = [...document.querySelectorAll('#search-results .sr-item a[href]')].filter(a => (${visibleArea})(a, true))
          .map(a => { const u = new URL(a.href); return u.origin + u.pathname; });
        scrollTo({ left: x, top: y, behavior: 'instant' });
        return shown; })() }; })()`;
  // Waits up to 10 seconds for the results to list a page; returns the last state.
  const resultsWith = async url => {
    let s = {};
    for (let i = 0; i < 100; i++) { s = await evaluate(boxState) ?? {}; if (s.results?.includes(url)) break; await sleep(100); }
    return s;
  };
  const joinPage = `${base}/operators/join.html`;
  // The search files the server was asked for since `from`, and the workers
  // Chrome started since `workersFrom`. One use of the box must start one
  // worker, which asks for its script and the index once each.
  const searchFiles = from => served.slice(from).filter(p => p === `${prefix}public/search-worker.min.js` || p === `${prefix}index.json`);
  const countProblems = (from, workersFrom, where) => {
    const files = served.slice(from);
    const n = { 'worker script': files.filter(p => p === `${prefix}public/search-worker.min.js`).length,
      'index': files.filter(p => p === `${prefix}index.json`).length, 'worker': workers.length - workersFrom };
    return Object.entries(n).filter(([, k]) => k !== 1).map(([what, k]) => `${where}: one use of the box gave ${k} ${what} requests or starts, not 1`);
  };
  resetErrors(); requests = [];
  await cdp('Page.navigate', { url: `${base}/introduction.html` });
  await settle(navReady, 'introduction.html: the top bar and the search box did not load within 10 seconds');
  const introBar = await evaluate(topBar);
  resetErrors(); requests = [];
  const from404 = served.length, workers404 = workers.length;
  const loader404 = (await cdp('Page.navigate', { url: `${base}/operators/missing.html` })).result?.loaderId;
  const loaded404 = await settle(navReady);
  // Only this navigation's requests count: a request the previous page left
  // unfinished may fail after the navigation and must not be blamed on this page.
  const own = requests.filter(r => r.loader === loader404);
  const missing = {
    heading: await evaluate("document.querySelector('article h1')?.textContent.trim()"),
    sheets: await evaluate("[...document.styleSheets].map(s => { try { return s.cssRules.length; } catch { return 0; } })") ?? [],
    bar: await evaluate(topBar),
    search: await evaluate(`${box}?.disabled === false`),
    early: searchFiles(from404),
  };
  // Search loads on the first click in the box; once it is ready, a query
  // typed into the box (clicked again, to be sure it has focus) must find the
  // Join page. The checks below on equality.html cover the loading itself.
  await click(box);
  const ready404 = await settle('window.docfx?.searchReady === true');
  await click(box);
  await type('join');
  const found404 = await resultsWith(joinPage);
  const counts404 = countProblems(from404, workers404, 'search');
  const page = own.find(r => r.type === 'Document');
  const failed = own.filter(r => r !== page && r.status !== 200).map(r => `${r.url} (${r.status})`);
  if (own.length < 3) failed.push(`only ${own.length} requests were tied to the page, so this check proves little`);
  const problems404 = [
    ...(base404 === prefix ? [] : [`its base is ${base404 ?? 'missing'}, not ${prefix}`]),
    ...(page?.status === 404 ? [] : [`the page was answered with ${page?.status}, not 404`]),
    ...(missing.heading === 'Page not found' ? [] : [`the heading is "${missing.heading}"`]),
    ...failed.map(f => `request failed: ${f}`),
    ...(missing.sheets.length >= 2 && missing.sheets.every(n => n > 0) ? [] : [`stylesheet rules ${JSON.stringify(missing.sheets)}`]),
    ...(introBar && missing.bar === introBar ? [] : [`top bar "${missing.bar}", on the introduction "${introBar}"`]),
    ...(missing.search ? [] : ['the search box is disabled']),
    ...(loaded404 ? [] : ['the top bar and the search box did not load within 10 seconds']),
    ...missing.early.map(f => `before the box was used, the server was asked for ${f}`),
    ...(ready404 ? [] : ['search was not ready 10 seconds after a click in the box']),
    ...counts404,
    ...(found404.results?.includes(joinPage) ? [] : [`search for "join" lists ${JSON.stringify(found404.results ?? [])}, not ${joinPage}`]),
    ...pageErrors().map(e => `console error: ${e}`),
  ];
  for (const p of problems404) fail(`404 page at operators/missing.html: ${p}`);
  if (!problems404.length) console.log('ok   404 page at operators/missing.html: styles, top bar and search work');

  // The navigation readers get is drawn by the template's script; each menu is
  // checked on its own, as drawn. The top bar on the introduction must link to
  // exactly the articles outside operators/ (operators.html among them) but
  // the home page, which its logo links, and the repository on GitHub; and
  // the sidebar on the page its Operators link opens must link to exactly
  // operators.html and every operator page. Links are compared as full URLs,
  // so any other link off the site is caught, and each needs a label that is
  // not blank. The top bar's entries must be, in order, each with its own
  // destination: Get started (get-started.html), Operators (operators.html), Concepts (a menu of its five
  // pages in order, "Reading the diagrams", the introduction, first), API
  // reference (its first page) and GitHub (the repository). The logo must
  // link the home page, on the introduction and on where.html.
  const links = sel => evaluate(`[...document.querySelectorAll('${sel}')].filter(a => !a.getAttribute('href').startsWith('#'))
    .map(a => [a.href, a.textContent.trim()])`);
  const menuProblems = (menu, found, want) => {
    const at = new Set(found.map(([href]) => href));
    return [
      ...want.filter(h => !at.has(h)).map(h => `${menu}: ${h} is not linked`),
      ...[...at].filter(h => !want.includes(h)).map(h => `${menu}: ${h} is linked but not expected`),
      ...found.filter(([, label]) => !label).map(([href]) => `${menu}: the link to ${href} has a blank label`),
    ];
  };
  const articles = urls.filter(u => !['index.html', 'print.html', '404.html', 'toc.html'].includes(u));
  const gitHub = 'https://github.com/pcshrosbree/Trill';
  const wantBar = [...articles.filter(u => !u.startsWith('operators/')).map(u => `${base}/${u}`), gitHub];
  const wantSide = articles.filter(u => u === 'operators.html' || u.startsWith('operators/')).map(u => `${base}/${u}`);
  // A reader must also be able to reach the links: each of the top bar's
  // menus is opened with a real click, and every top-bar link must be visible
  // either at once or in a menu so opened. The Operators link is clicked, not
  // navigated to. The sidebar is checked both on operators.html and on an
  // operator page one folder down (where.html), and on each the link to the
  // page itself must be visible.
  // A link counts as visible only if some of it shows once scrolled into view
  // as a reader could (see visibleArea).
  const shown = `a => (${visibleArea})(a, true)`;
  const visibleLinks = sel => evaluate(`[...document.querySelectorAll('${sel}')].filter(${shown}).map(a => a.href)`);
  async function click(expr) {
    await evaluate(`(${reveal})(${expr})`);
    await sleep(150);
    const p = await evaluate(`(() => { const r = (${expr}).getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
    // No such element: there is nothing to click, and the caller's own check fails.
    if (!p) return;
    for (const type of ['mousePressed', 'mouseReleased'])
      await cdp('Input.dispatchMouseEvent', { type, x: p.x, y: p.y, button: 'left', buttons: type === 'mousePressed' ? 1 : 0, clickCount: 1 });
    await sleep(300);
  }
  // On a page given expandAll, every collapsed category is opened with a real
  // click on its expand control, and every operator link must then have been
  // visible: a category a reader cannot open fails.
  // What a hit test at a sidebar link's centre lands on, for a failure message.
  const hitInfo = href => evaluate(`(() => {
    const a = [...document.querySelectorAll('#toc a[href]')].find(x => x.href === ${JSON.stringify(href)});
    if (!a) return 'no such link';
    (${reveal})(a);
    const r = a.getBoundingClientRect();
    const h = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
    const name = h ? h.localName + (h.id ? '#' + h.id : '') + (typeof h.className === 'string' && h.className ? '.' + h.className.trim().replace(/ +/g, '.') : '') : 'nothing';
    const clips = [], moves = [];
    for (let p = a; p; p = p.parentElement) {
      const s = getComputedStyle(p);
      if (s.clipPath !== 'none') clips.push('<' + p.localName + '> ' + s.clipPath);
      if (s.transform !== 'none' || s.scale !== 'none' || s.rotate !== 'none') moves.push('<' + p.localName + '> ' + [s.transform, s.scale, s.rotate].join(' '));
    }
    return 'rect ' + [r.left, r.top, r.width, r.height].map(Math.round).join(',') + ' in ' + innerWidth + 'x' + innerHeight
      + ', ' + a.getClientRects().length + ' line box(es); the hit test lands on <' + name + '> "' + (h?.textContent ?? '').trim().slice(0, 40) + '"'
      + (clips.length ? '; clip-path on ' + clips.join(', ') : '') + (moves.length ? '; transform on ' + moves.join(', ') : '');
  })()`);
  const sidebar = async (page, expandAll) => {
    await settle(`document.readyState === 'complete' && document.querySelectorAll('#toc a[href]').length > 0`,
      `navigation: operators' sidebar on ${page}: the sidebar did not appear within 10 seconds`);
    const found = await links('#toc a[href]') ?? [];
    const visible = new Set(await visibleLinks('#toc a[href]') ?? []);
    const problems = [...menuProblems(`operators' sidebar on ${page}`, found, wantSide),
      ...(visible.has(`${base}/${page}`) ? [] : [`operators' sidebar on ${page}: the link to the page itself is not visible (${await hitInfo(`${base}/${page}`)})`])];
    if (expandAll) {
      const stubs = await evaluate("document.querySelectorAll('#toc .expand-stub').length") ?? 0;
      for (let i = 0; i < stubs; i++) {
        if (await evaluate(`document.querySelectorAll('#toc .expand-stub')[${i}].closest('li').classList.contains('expanded')`)) continue;
        await click(`document.querySelectorAll('#toc .expand-stub')[${i}]`);
        for (const h of await visibleLinks('#toc a[href]') ?? []) visible.add(h);
      }
      if (!stubs) problems.push(`operators' sidebar on ${page}: no category can be opened`);
      for (const h of wantSide.filter(x => !visible.has(x)))
        problems.push(`operators' sidebar on ${page}: the link to ${h} cannot be seen, even with every category opened (${await hitInfo(h)})`);
    }
    return problems;
  };
  resetErrors(); requests = [];
  await cdp('Page.navigate', { url: `${base}/introduction.html` });
  await settle(navReady, 'navigation: introduction.html: the top bar and the search box did not load within 10 seconds');
  const barLinks = await links('#navbar a[href]') ?? [];
  const seen = new Set(await visibleLinks('#navbar a[href]') ?? []);
  const toggles = await evaluate("document.querySelectorAll('#navbar [data-bs-toggle=dropdown]').length") ?? 0;
  for (let i = 0; i < toggles; i++) {
    await click(`document.querySelectorAll('#navbar [data-bs-toggle=dropdown]')[${i}]`);
    for (const h of await visibleLinks('#navbar a[href]') ?? []) seen.add(h);
  }
  const navProblems = [
    ...menuProblems('top bar', barLinks, wantBar),
    ...wantBar.filter(h => !seen.has(h)).map(h => `top bar: the link to ${h} cannot be seen, even with its menu opened`),
  ];
  // The API reference is one top-level entry of the top bar: one link, not in a menu.
  const apiLinks = barLinks.filter(([href]) => href === `${base}/api/Microsoft.StreamProcessing.html`).length;
  const apiInMenu = await evaluate(`[...document.querySelectorAll('#navbar .dropdown-menu a[href]')].some(a => a.href === '${base}/api/Microsoft.StreamProcessing.html')`);
  if (apiLinks !== 1 || apiInMenu) navProblems.push(`top bar: ${apiLinks} links to the API reference${apiInMenu ? ', one inside a menu' : ''}; want one, at the top level`);
  // Each top-level entry as [its label, its own destination], or, for a menu,
  // [its label, null, its links in order, each as [label, destination]].
  const barShape = await evaluate(`[...document.querySelectorAll('#navbar ul.navbar-nav > li')].map(li => {
    const top = li.querySelector(':scope > a'), menu = li.querySelector(':scope > ul.dropdown-menu');
    const label = top?.textContent.trim() ?? null;
    return menu ? [label, null, [...menu.querySelectorAll('a[href]')].map(a => [a.textContent.trim(), a.href])] : [label, top?.href ?? null];
  })`) ?? [];
  const wantShape = [
    ['Get started', `${base}/get-started.html`],
    ['Operators', `${base}/operators.html`],
    ['Concepts', null, [['Reading the diagrams', 'introduction.html'], ['Row mode and the RowModeReporter hook', 'row-mode.html'],
      ['Lambdas must not change their argument', 'lambdas.html'], ['How Trill compares keys and payloads', 'equality.html'],
      ['The scheduler: call Stop() before the program exits', 'scheduler.html']].map(([label, page]) => [label, `${base}/${page}`])],
    ['API reference', `${base}/api/Microsoft.StreamProcessing.html`],
    ['GitHub', gitHub],
  ];
  if (JSON.stringify(barShape) !== JSON.stringify(wantShape))
    navProblems.push(`top bar: the entries are ${JSON.stringify(barShape)}; want ${JSON.stringify(wantShape)}`);
  // The logo is the top bar's link to the home page, here and one folder down (below).
  const logoLink = "document.querySelector('a.navbar-brand')?.href ?? null";
  const logoIntro = await evaluate(logoLink);
  if (logoIntro !== `${base}/index.html`) navProblems.push(`introduction.html: the logo links ${logoIntro}; want ${base}/index.html`);
  const operatorsLink = `[...document.querySelectorAll('#navbar a[href]')].find(a => a.href === '${base}/operators.html')`;
  if (await evaluate(`!!${operatorsLink}`)) {
    await click(operatorsLink);
    await settle(`location.href === '${base}/operators.html'`, `navigation: clicking the top bar's Operators link did not open operators.html within 10 seconds`);
    const at = await evaluate('location.href');
    if (at !== `${base}/operators.html`) navProblems.push(`clicking the top bar's Operators link leads to ${at}`);
    else navProblems.push(...await sidebar('operators.html', true));
  } else navProblems.push('the top bar has no Operators link to click');
  resetErrors();
  await cdp('Page.navigate', { url: `${base}/operators/where.html` });
  navProblems.push(...await sidebar('operators/where.html'));
  const logoWhere = await evaluate(logoLink);
  if (logoWhere !== `${base}/index.html`) navProblems.push(`operators/where.html: the logo links ${logoWhere}; want ${base}/index.html`);
  // Let where.html's diagram finish loading before leaving, so that none of
  // its requests is cut off by the next navigation.
  let whereLive = false;
  for (let i = 0; i < 300 && !whereLive; i++) {
    whereLive = !!await evaluate("[...document.querySelectorAll('.trill-marbles')].some(d => d) && [...document.querySelectorAll('.trill-marbles')].every(d => d.dataset.ready === 'live')");
    if (!whereLive) await sleep(100);
  }
  if (!whereLive) navProblems.push('operators/where.html: its diagram did not go live within 30 seconds');
  for (const p of navProblems) fail(`navigation: ${p}`);
  for (const e of pageErrors()) fail(`operators/where.html: console error: ${e}`);
  if (!navProblems.length)
    console.log(`ok   navigation: the top bar shows its ${wantBar.length} links, its entries in order with their own destinations, and the logo links the home page; clicking Operators opens the sidebar of all ${wantSide.length}, on operators.html and on where.html`);

  // Search starts only when a reader first uses the search box (main.js in
  // template/public). A cold load of operators/join.html, waited on until its
  // diagram is live and for 3 seconds more, must fetch neither the search
  // worker nor the search index: the server counts every request, a worker's
  // included, and Chrome must start no worker at all (the diagram uses none).
  // The template's start-up must have finished, with the box enabled.
  {
    const from = served.length, workersFrom = workers.length;
    const { total, live } = await visit('operators/join.html');
    await sleep(3000);
    const started = await evaluate(`window.docfx?.ready === true && ${box}?.disabled === false`);
    const early = [...searchFiles(from).map(p => `the server was asked for ${p}`),
      ...workers.slice(workersFrom).map(w => `Chrome started a ${w.type}, ${w.url}`)];
    if (!total || live !== total) fail(`search: on operators/join.html only ${live ?? 0} of ${total ?? 0} diagrams went live`);
    if (!started) fail("search: on operators/join.html the template's start-up did not finish with the search box enabled");
    for (const p of early) fail(`search: the cold load of operators/join.html, before the box was used: ${p}`);
    const joinErrors = pageErrors();
    for (const e of joinErrors) fail(`search: on operators/join.html: console error: ${e}`);
    if (total && live === total && started && !early.length && !joinErrors.length)
      console.log('ok   search: a cold load of operators/join.html fetches no search worker or index and starts no worker');
  }
  // The rest runs on equality.html, which has no diagram, each scenario on a
  // fresh load of it. The server can hold the search index back until the
  // check releases it, so the check can act while search loads. While it
  // loads, the box must stay enabled and keep focus, be marked busy, and show
  // a visible status that says so. Before the release, the server must be
  // holding exactly one index request; one use of the box must start exactly
  // one worker.
  const holdIndex = () => { let release; indexHold = new Promise(r => { release = r; }); return () => { indexHold = null; release(); }; };
  const loadingProblems = (s, where, after) => [
    ...(s.enabled ? [] : ['the box is disabled']),
    ...(s.focused ? [] : ['the box does not have focus']),
    ...(s.busy === 'true' ? [] : [`the box is not marked aria-busy (${s.busy})`]),
    ...(/loading/i.test(s.status ?? '') ? [] : [`no visible status says search is loading ("${s.status ?? ''}")`]),
  ].map(p => `${where}: while the index loads, after ${after}: ${p}`);
  const pendingProblems = (from, where) => {
    const asked = served.slice(from).filter(p => p === `${prefix}index.json`).length;
    return asked === 1 && held === 1 ? []
      : [`${where}: before the index was released, the server had ${asked} index requests and was holding ${held}, not 1 and 1`];
  };
  const openFresh = async (page, where) => {
    resetErrors();
    const from = served.length, workersFrom = workers.length;
    await cdp('Page.navigate', { url: `${base}/${page}` });
    const problems = [];
    if (!await settle(`document.readyState === 'complete' && window.docfx?.ready === true`))
      problems.push(`${where}: on ${page} the template's start-up did not finish within 10 seconds`);
    if (!await evaluate(`${box}?.disabled === false`)) problems.push(`${where}: on ${page} the box is disabled before first use`);
    problems.push(...searchFiles(from).map(p => `${where}: ${page}, before the box was used: the server was asked for ${p}`));
    return { problems, from, workersFrom };
  };
  const tabIntoBox = async () => { for (let i = 0; i < 40 && !(await evaluate(boxState))?.focused; i++) await press('Tab', '', 9); };
  const scenarioEnd = (where, problems, ok, expectedError) => {
    for (const e of pageErrors()) if (!expectedError?.test(e)) problems.push(`${where}: console error: ${e}`);
    for (const p of problems) fail(p);
    if (!problems.length) console.log(`ok   ${where}: ${ok}`);
  };
  const tumbling = `${base}/operators/tumbling-window.html`;
  // Ctrl+A, as a reader selects the box's text from the keyboard.
  const selectAll = async () => {
    await cdp('Input.dispatchKeyEvent', { type: 'rawKeyDown', key: 'a', code: 'KeyA', windowsVirtualKeyCode: 65, modifiers: 2, commands: ['selectAll'] });
    await cdp('Input.dispatchKeyEvent', { type: 'keyUp', key: 'a', code: 'KeyA', windowsVirtualKeyCode: 65, modifiers: 2 });
  };
  // The box must have focus and hold the query.
  const holds = (s, where, when, query = 'join') => [
    ...(s.focused ? [] : [`${where}: ${when}, the box does not have focus`]),
    ...(s.value === query ? [] : [`${where}: ${when}, the box holds "${s.value}", not "${query}"`]),
  ];
  {
    // Keyboard only: Tab moves focus into the box, then a query is typed
    // before the index is ready. It must be kept and run once the index is,
    // with focus still in the box. Then Ctrl+A and a second query, typed once
    // the index is ready, must change the results.
    const where = 'search (keyboard)';
    const release = holdIndex();
    const { problems, from, workersFrom } = await openFresh('equality.html', where);
    await tabIntoBox();
    await sleep(300);
    problems.push(...loadingProblems(await evaluate(boxState) ?? {}, where, 'Tab moved focus into the box'));
    await type('join');
    await sleep(300);
    const typed = await evaluate(boxState) ?? {};
    problems.push(...loadingProblems(typed, where, 'typing "join"'));
    problems.push(...pendingProblems(from, where));
    await shot('search-loading');
    release();
    const done = await resultsWith(joinPage);
    if (typed.value !== 'join' || !done.results?.includes(joinPage))
      problems.push(`${where}: the query typed while the index loaded was "${typed.value}" in the box and listed ${JSON.stringify(done.results ?? [])}, not "join" and ${joinPage}`);
    else if (done.busy !== null || done.status || done.state)
      problems.push(`${where}: once the index was ready the box still shows it loading (aria-busy ${done.busy}, status "${done.status}")`);
    problems.push(...holds(done, where, 'once the first results showed'));
    if (done.results?.includes(tumbling)) problems.push(`${where}: "join" already lists ${tumbling}, so the second query proves nothing`);
    await selectAll();
    await type('tumbling');
    const later = await resultsWith(tumbling);
    if (later.value !== 'tumbling' || !later.results?.includes(tumbling) || JSON.stringify(later.results) === JSON.stringify(done.results))
      problems.push(`${where}: the second query, typed after Ctrl+A once the index was ready, is "${later.value}" in the box and listed ${JSON.stringify(later.results ?? [])}, not "tumbling" and ${tumbling}`);
    problems.push(...countProblems(from, workersFrom, where));
    scenarioEnd(where, problems, 'Tab and a query typed while the index loads: the box keeps focus, says it is loading, and runs the query once ready; Ctrl+A and a second query run too');
  }
  {
    // A click in the box starts search too. Enter while the index loads must
    // not submit the form, which would reload the page; once the index is
    // released, the query typed before must run, and Enter must keep it.
    // Before and after each Enter, the box must have focus and hold the query.
    const where = 'search (click)';
    const release = holdIndex();
    const { problems, from, workersFrom } = await openFresh('equality.html', where);
    await click(box);
    problems.push(...loadingProblems(await evaluate(boxState) ?? {}, where, 'a click in the box'));
    await type('join');
    await evaluate('window.searchCheckMark = true');
    const stays = async when => {
      const a = await evaluate("({ href: location.href, same: window.searchCheckMark === true })") ?? {};
      return a.same && a.href === `${base}/equality.html` ? [] : [`${where}: Enter ${when} left the page for ${a.href}`];
    };
    problems.push(...holds(await evaluate(boxState) ?? {}, where, 'before Enter while the index loads'));
    await press('Enter', '\r', 13);
    await sleep(500);
    problems.push(...await stays('while the index loads'));
    problems.push(...holds(await evaluate(boxState) ?? {}, where, 'after Enter while the index loads'));
    problems.push(...pendingProblems(from, where));
    release();
    if (!await settle('window.docfx?.searchReady === true')) problems.push(`${where}: search was not ready 10 seconds after the index was released`);
    const done = await resultsWith(joinPage);
    if (!done.results?.includes(joinPage))
      problems.push(`${where}: the query typed while the index loaded was "${done.value}" in the box and listed ${JSON.stringify(done.results ?? [])}, not "join" and ${joinPage}`);
    problems.push(...holds(done, where, 'before Enter once the index was ready'));
    await press('Enter', '\r', 13);
    await sleep(500);
    problems.push(...await stays('once the index was ready'));
    const after = await evaluate(boxState) ?? {};
    problems.push(...holds(after, where, 'after Enter once the index was ready'));
    if (done.results?.includes(joinPage) && !after.results?.includes(joinPage)) problems.push(`${where}: after Enter the results no longer list ${joinPage}`);
    problems.push(...countProblems(from, workersFrom, where));
    scenarioEnd(where, problems, 'a click starts it; Enter keeps the page, the focus and the query while the index loads and once it is ready; the query runs');
  }
  // When search fails to start, the box must keep the query, stay enabled,
  // stop being busy, and show a visible message that asks the reader to reload.
  const failedProblems = (s, where, ok) => ok && /reload/i.test(s.status ?? '') && s.busy === null && s.value === 'join' && s.enabled ? []
    : [`${where}: the box should keep "join", stay enabled, drop aria-busy and show a visible message to reload; it holds "${s.value}", enabled ${s.enabled}, aria-busy ${s.busy}, status "${s.status}", state ${s.state}`];
  // Records, in the page, when the box first gets focus (the first use in
  // these scenarios), and reads the time since then with the box's state.
  const markFirstFocus = `(${box}).addEventListener('focus', () => { window.searchCheckFocusAt ??= performance.now(); })`;
  const sinceFocus = `({ s: ${boxState}, t: performance.now() - window.searchCheckFocusAt })`;
  const definiteFailure = 'Search failed. Reload the page.';
  {
    // The worker's script fails to load (the server answers it with 404): the
    // message must come within 5 seconds of first use, well before main.js's
    // 10-second wait. 12 seconds after first use, when that wait would have ended, the
    // box must still hold the query, enabled and not busy, and still show the
    // message that search failed.
    const where = 'search (worker fails)';
    failWorker = true;
    const { problems, from } = await openFresh('equality.html', where);
    await evaluate(markFirstFocus);
    await tabIntoBox();
    await type('join');
    // The 5 seconds run from first focus, timed in the page.
    let first = {};
    for (let i = 0; i < 100; i++) { first = await evaluate(sinceFocus) ?? {}; if (first.s?.state === 'failed' || !(first.t < 5000)) break; await sleep(100); }
    const ok = first.s?.state === 'failed' && first.t <= 5000;
    if (!ok) problems.push(`${where}: the box's state was ${first.s?.state} when read ${((first.t ?? NaN) / 1000).toFixed(1)} s after first focus; it must be failed within 5 s`);
    problems.push(...failedProblems(first.s ?? {}, where, true));
    await shot('search-failed');
    let later = {};
    for (let i = 0; i < 200; i++) { later = await evaluate(sinceFocus) ?? {}; if (later.t >= 12000) break; await sleep(100); }
    failWorker = false;
    problems.push(...failedProblems(later.s ?? {}, `${where}, 12 seconds after first use`, true));
    if (later.s?.status !== definiteFailure)
      problems.push(`${where}: 12 seconds after first use the status reads "${later.s?.status}", not "${definiteFailure}"`);
    const asked = served.slice(from).filter(p => p === `${prefix}public/search-worker.min.js`).length;
    if (asked !== 1) problems.push(`${where}: the server was asked for the worker script ${asked} times, not once, so the failure proves little`);
    // The template logs the worker's failure itself, with exactly this text;
    // any other console error or exception fails.
    scenarioEnd(where, problems, 'when the worker fails to load, the box keeps the query and keeps asking the reader to reload',
      /^Error occurred at search-worker\. message: undefined$/);
  }
  {
    // The index is held back until main.js's message appears. The first
    // visible instruction to reload must not come before 9 seconds after first
    // focus, timed in the page, and must come by 12 seconds (main.js waits 10
    // seconds). Until then, the server must hold the one index request. Once
    // the server releases the index, the query must still run, and the
    // scenario must have started one worker and fetched the index once.
    const where = 'search (delayed index)';
    const release = holdIndex();
    const { problems, from, workersFrom } = await openFresh('equality.html', where);
    await evaluate(markFirstFocus);
    await tabIntoBox();
    await type('join');
    let shownAt = null, notHeld = 0, s = {};
    // The worker's index request reaches the server shortly after first use.
    for (let i = 0; i < 50 && held !== 1; i++) await sleep(100);
    for (let i = 0; i < 200; i++) {
      const now = await evaluate(sinceFocus) ?? {};
      s = now.s ?? {};
      if (/reload/i.test(s.status ?? '')) { shownAt = now.t; break; }
      if (held !== 1) notHeld++;
      if (now.t > 16000) break;
      await sleep(100);
    }
    if (shownAt === null || shownAt < 9000 || shownAt > 12000)
      problems.push(`${where}: the message to reload came ${shownAt === null ? 'not at all within 16 s' : `${(shownAt / 1000).toFixed(1)} s`} after first focus, not between 9 and 12 s`);
    if (shownAt !== null && s.state !== 'failed') problems.push(`${where}: when the message to reload showed, the box's state was ${s.state}, not failed`);
    if (notHeld) problems.push(`${where}: the server was not holding exactly one index request at ${notHeld} checks before the message`);
    problems.push(...failedProblems(s, where, shownAt !== null));
    // The polls stop at the message, so check the held request here too.
    problems.push(...pendingProblems(from, where));
    release();
    const done = await resultsWith(joinPage);
    if (!done.results?.includes(joinPage) || done.state || done.status)
      problems.push(`${where}: once the index arrived late, the query listed ${JSON.stringify(done.results ?? [])}, state ${done.state}, status "${done.status}"; want ${joinPage} and no message`);
    problems.push(...countProblems(from, workersFrom, where));
    scenarioEnd(where, problems, 'the box asks the reader to reload after 10 seconds, and the query runs when the index arrives');
  }

  // The API reference, which DocFX builds under api/ from the engine's
  // assembly: every page it built must be answered with one article and no
  // redirect, be listed in the API sidebar's contents (api/toc.json), and
  // have a search index entry whose link (its href, which DocFX's results
  // use) leads to it. The sidebar must list no page that was not built.
  {
    const problems = [];
    const built = (await readdir(join(root, 'api'))).filter(f => f.endsWith('.html') && f !== 'toc.html').map(f => `api/${f}`);
    const listed = [];
    const walk = items => { for (const i of items ?? []) { if (i.href) listed.push(`api/${i.href}`); walk(i.items); } };
    walk(JSON.parse(await readFile(join(root, 'api', 'toc.json'), 'utf8')).items);
    const docs = JSON.parse(await readFile(join(root, 'index.json'), 'utf8'));
    if (!built.length) problems.push('no API page was built');
    for (const p of built) {
      if (!listed.includes(p)) problems.push(`${p} is not in the API sidebar`);
      if (!docs[p]) problems.push(`${p} is not in the search index`);
      else if (docs[p].href !== p) problems.push(`the search index entry for ${p} links to ${docs[p].href}`);
      const r = await fetch(`${base}/${p}`);
      const { targets = ['?'], articles = [] } = r.status === 200 ? await parse(await r.text(), `${base}/${p}`) ?? {} : {};
      if (r.status !== 200) problems.push(`${p} is answered with ${r.status}`);
      else if (targets.length) problems.push(`${p} redirects`);
      else if (articles.length !== 1 || !articles[0]) problems.push(`${p} has ${articles.length ? 'an empty article' : 'no article'}`);
    }
    for (const p of new Set(listed)) if (!built.includes(p)) problems.push(`the API sidebar lists ${p}, which was not built`);
    for (const p of problems) fail(`API reference: ${p}`);
    if (!problems.length) console.log(`ok   API reference: all ${built.length} pages serve one article, are in its sidebar, and have a search entry that links to them`);
  }

  // The site's mark. The top bar shows the fork's horizontal lockup, the
  // light-background file, loaded. In the dark theme the stylesheet swaps in
  // the dark-background file, which the server must then be asked for. The
  // favicon is the fork's square symbol, and the title ends with the site's
  // name, "Trill documentation". The page opens with the OS preference
  // emulated light, and must show the light theme, so that the switch to dark
  // below is a real change even where Chrome prefers dark.
  {
    const where = 'mark';
    const problems = [];
    resetErrors();
    await cdp('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-color-scheme', value: 'light' }] });
    const opened = served.length;
    await cdp('Page.navigate', { url: `${base}/introduction.html` });
    if (!await settle(`document.readyState === 'complete' && window.docfx?.ready === true`))
      problems.push('introduction.html did not finish loading within 10 seconds');
    const theme = await mustEvaluate("document.documentElement.getAttribute('data-bs-theme')", `${where}: reading the theme`);
    if (theme !== 'light' || served.slice(opened).includes(`${prefix}public/brand/trill-lockup-horizontal-dark.svg`))
      problems.push(`introduction.html opened in the ${theme} theme${theme === 'light' ? ' but asked for the dark-background lockup' : ''}, not the light theme, so the switch to dark proves nothing`);
    const light = `${base}/public/brand/trill-lockup-horizontal.svg`, dark = `${base}/public/brand/trill-lockup-horizontal-dark.svg`;
    const icon = `${base}/public/brand/favicon-48.svg`;
    const mark = await mustEvaluate(`(() => { const l = document.querySelector('#logo');
      return { src: l?.src ?? null, loaded: !!l && l.complete && l.naturalWidth > 0, title: document.title.trim(),
        icons: [...document.querySelectorAll('link[rel~=icon]')].map(x => x.href) }; })()`, `${where}: reading the top bar`) ?? {};
    if (mark.src !== light || !mark.loaded) problems.push(`the logo is ${mark.src}, ${mark.loaded ? 'loaded' : 'not loaded'}; want ${light}, loaded`);
    if (!/ \| Trill documentation$/.test(mark.title ?? '')) problems.push(`the page title is "${mark.title}", not "… | Trill documentation"`);
    if (mark.icons?.length !== 1 || mark.icons[0] !== icon) problems.push(`the favicon links are ${JSON.stringify(mark.icons)}, not [${icon}]`);
    // The home link: one image, the lockup, and no visible text; its
    // accessible name, as Chrome computes it, is "Trill documentation home".
    const home = await mustEvaluate(`(() => { const a = document.querySelector('a.navbar-brand');
      return { links: document.querySelectorAll('a.navbar-brand').length, images: a?.querySelectorAll('img').length ?? 0,
        logo: !!a?.querySelector(':scope > img#logo'), text: a?.innerText.trim() ?? null }; })()`, `${where}: reading the home link`) ?? {};
    if (home.links !== 1 || home.images !== 1 || !home.logo || home.text !== '')
      problems.push(`the top bar has ${home.links} home links, with ${home.images} images (the lockup: ${home.logo}) and visible text ${JSON.stringify(home.text)}; want one link showing only the lockup`);
    await cdp('Accessibility.enable', {});
    const homeNode = (await cdp('Runtime.evaluate', { expression: "document.querySelector('a.navbar-brand')" })).result?.result?.objectId;
    const ax = homeNode ? (await cdp('Accessibility.getPartialAXTree', { objectId: homeNode, fetchRelatives: false })).result?.nodes ?? [] : [];
    const homeName = ax.find(x => x.role?.value === 'link')?.name?.value ?? null;
    await cdp('Accessibility.disable', {});
    if (homeName !== 'Trill documentation home') problems.push(`the home link's accessible name is ${JSON.stringify(homeName)}, not "Trill documentation home"`);
    for (const u of [icon, dark]) {
      const r = await fetch(u);
      const t = r.status === 200 ? await r.text() : '';
      if (!t.includes('<svg')) problems.push(`${u} is answered with ${r.status} and no <svg>`);
    }
    const from = served.length;
    const swapped = await mustEvaluate(`(() => { document.documentElement.setAttribute('data-bs-theme', 'dark');
      return getComputedStyle(document.querySelector('#logo')).content; })()`, `${where}: switching to the dark theme`) ?? '';
    await sleep(1000);
    if (!swapped.includes(dark)) problems.push(`in the dark theme the logo shows ${swapped}, not ${dark}`);
    if (!served.slice(from).includes(`${prefix}public/brand/trill-lockup-horizontal-dark.svg`))
      problems.push('in the dark theme the page did not ask the server for the dark-background lockup');
    await cdp('Emulation.setEmulatedMedia', { features: [] });
    scenarioEnd(where, problems, 'opened with the OS preference light, the top bar shows the lockup, and its dark file in the dark theme; the home link shows only the lockup and Chrome names it "Trill documentation home"; the favicon and the title are the fork\'s');
  }

  // The home page (src/index.md), and what every article shares with it. The
  // values expected come from docfx.json beside this script: the footer
  // (_appFooter), the description (_description), the site's published
  // address (_siteUrl, which GitHub Pages serves at /Trill/, as the server
  // here does) and the link-preview image under it (_ogImagePath).
  const meta = JSON.parse(await readFile(new URL('docfx.json', import.meta.url), 'utf8')).build?.globalMetadata ?? {};
  const siteUrl = meta._siteUrl ?? '';
  // The server's address for a published address under the site, or null.
  const local = url => siteUrl.startsWith('https://') && siteUrl.endsWith(prefix) && url?.startsWith(siteUrl)
    ? `${base}/${url.slice(siteUrl.length)}` : null;
  // Null if the address is answered with 200 and one article that is not
  // empty, and no refresh; otherwise what is wrong.
  const servesArticle = async url => {
    const r = await fetch(url);
    if (r.status !== 200) return `${url} is answered with ${r.status}`;
    const { targets = ['?'], articles = [] } = await parse(await r.text(), url) ?? {};
    if (targets.length) return `${url} redirects`;
    return articles.length !== 1 || !articles[0] ? `${url} has ${articles.length ? 'an empty article' : 'no article'}` : null;
  };

  // The home page must load with no console error, and its Where diagram must
  // go live, keep every glyph inside it, and answer a reader's drag: moving
  // b:2 from [3, 9) three ticks on must put an event at [6, 12) in the
  // output. Its cards must come before the diagram in the article. Its three cards must link, in order, to Get started, the
  // operator index and the API reference's first page, each served with one
  // article; each card has a title, which is its one link, and a sentence. At
  // a phone's width of 375 pixels the cards must stand one above another,
  // nothing may extend past the right edge, and the footer must hold all of
  // its text.
  {
    const where = 'home page';
    const problems = [];
    const { total, live } = await visit('index.html');
    if (!total || live !== total) problems.push(`${where}: ${live ?? 0} of ${total ?? 0} diagrams went live`);
    problems.push(...(await geometryProblems()).map(c => `${where}: ${c}`));
    const b2 = "[...document.querySelectorAll('.trill-marbles g.ev')].find(g => g.querySelector('title')?.textContent.startsWith('[3, 9)  b:2'))";
    if (!await evaluate(`!!${b2}`)) problems.push(`${where}: the diagram has no input b:2 at [3, 9) to drag`);
    else {
      await drag(`${b2}.querySelector('.fill')`, 3);
      const out = await evaluate("JSON.parse(document.querySelector('.trill-marbles').dataset.output)") ?? [];
      if (!out.some(e => e.start === 6 && e.end === 12))
        problems.push(`${where}: after a 3-tick drag of b:2 the output is ${JSON.stringify(out)}; want an event at [6, 12)`);
      const states = await evaluate("[...document.querySelectorAll('.trill-marbles')].map(d => d.dataset.ready)") ?? [];
      if (!states.length || states.some(s => s !== 'live')) problems.push(`${where}: after the drag the diagrams are ${states.join(', ') || 'gone'}, not live`);
    }
    problems.push(...pageErrors().map(e => `${where}: console error: ${e}`));
    const cards = await evaluate(`[...document.querySelectorAll('article ul.trill-cards > li')].map(li => ({
      links: [...li.querySelectorAll('a[href]')].map(a => a.href), title: li.querySelector(':scope > a')?.textContent.trim() ?? '',
      text: li.querySelector(':scope > p')?.textContent.trim() ?? '' }))`) ?? [];
    // The cards come before the diagram, so that they show on the first screen.
    const order = await evaluate(`(() => { const cs = [...document.querySelectorAll('article ul.trill-cards > li')], ds = [...document.querySelectorAll('article .trill-marbles')];
      if (!cs.length || !ds.length) return null;
      return cs.every(c => ds.every(d => !!(c.compareDocumentPosition(d) & Node.DOCUMENT_POSITION_FOLLOWING) && !c.contains(d))) && ds.every(d => !d.closest('ul.trill-cards')); })()`);
    if (order !== true) problems.push(`${where}: the cards ${order === false ? 'come after' : 'or the diagram are missing, not before'} the diagram; want the cards first`);
    const wantCards = ['get-started.html', 'operators.html', 'api/Microsoft.StreamProcessing.html'].map(u => `${base}/${u}`);
    if (cards.length !== wantCards.length) problems.push(`${where}: ${cards.length} cards; want ${wantCards.length}`);
    for (const [i, want] of wantCards.entries()) {
      const card = cards[i];
      if (!card) continue;
      if (!card.title || !card.text) problems.push(`${where}: card ${i + 1} has the title "${card.title}" and the text "${card.text}"; want both`);
      if (card.links.length !== 1 || card.links[0] !== want) problems.push(`${where}: card ${i + 1} links ${JSON.stringify(card.links)}; want only ${want}`);
      else {
        const wrong = await servesArticle(want);
        if (wrong) problems.push(`${where}: card ${i + 1}: ${wrong}`);
      }
    }
    await cdp('Emulation.setDeviceMetricsOverride', { width: 375, height: 800, deviceScaleFactor: 1, mobile: true });
    await visit('index.html');
    const narrow = await evaluate(`(() => { const f = document.querySelector('body > footer');
      const r = [...document.querySelectorAll('article ul.trill-cards > li')].map(li => li.getBoundingClientRect());
      return { viewport: innerWidth, scrollWidth: document.documentElement.scrollWidth, cards: r.length,
        stacked: r.every((b, i) => i === 0 || b.top >= r[i - 1].bottom),
        footer: f && { content: f.scrollHeight, box: f.clientHeight } }; })()`) ?? {};
    await cdp('Emulation.clearDeviceMetricsOverride', {});
    if (narrow.viewport !== 375 || !(narrow.scrollWidth <= narrow.viewport))
      problems.push(`${where} at 375 px: the page is ${narrow.scrollWidth} px wide in a ${narrow.viewport} px viewport`);
    if (!narrow.cards || !narrow.stacked) problems.push(`${where} at 375 px: the ${narrow.cards ?? 0} cards do not stand one above another`);
    if (!narrow.footer || narrow.footer.content > narrow.footer.box)
      problems.push(`${where} at 375 px: the footer's content is ${narrow.footer?.content} px high in a box of ${narrow.footer?.box} px`);
    scenarioEnd(where, problems, 'loads with no console error; its Where diagram goes live, fits, and a drag of b:2 moves its output to [6, 12); its cards come before the diagram; its three cards link Get started, the operator index and the API reference, each an article; at 375 px the cards stack, nothing overflows sideways and the footer holds its text');
  }

  // The Get started page must load with no console error. It has two tab
  // groups, the first query's and HelloWorld's, each with a C# tab and an F#
  // tab, in that order. A real click on a tab in either group must switch the
  // panel shown in both. Each panel must hold its sample's program and its .out
  // file (in either order, not checked to be visible): in the first group Samples/FirstQuery/Program.cs or
  // Samples/FirstQueryFs/Program.fs from line 6, after the file's header; in
  // the second Samples/HelloWorld/Program.cs or Samples/HelloWorldFs/Program.fs,
  // the whole file. No C#, F# or text block may be outside the tabs. Every
  // link in the article must be one of the expected kinds: a link to the site,
  // served with one article, or an address on GitHub, Microsoft's .NET
  // download site or Microsoft's samples. The links named below must be there,
  // and the paragraph on HelloWorld's join must link the equality page.
  {
    const where = 'Get started';
    const problems = [];
    const sample = async (rel, from = 0) => (await readFile(new URL(`Samples/${rel}`, import.meta.url), 'utf8'))
      .replace(/^\uFEFF/, '').replace(/\r\n/g, '\n').split('\n').slice(from).join('\n').replace(/\n+$/, '');
    // One entry per tab group, in page order.
    const want = [
      { name: 'the first query',
        csharp: { code: await sample('FirstQuery/Program.cs', 5), out: await sample('FirstQuery/FirstQuery.out') },
        fsharp: { code: await sample('FirstQueryFs/Program.fs', 5), out: await sample('FirstQueryFs/FirstQueryFs.out') } },
      { name: 'HelloWorld',
        csharp: { code: await sample('HelloWorld/Program.cs'), out: await sample('HelloWorld/HelloWorld.out') },
        fsharp: { code: await sample('HelloWorldFs/Program.fs'), out: await sample('HelloWorldFs/HelloWorldFs.out') } },
    ];
    resetErrors(); requests = [];
    await cdp('Page.navigate', { url: `${base}/get-started.html` });
    await settle(navReady, `${where}: get-started.html: the top bar and the search box did not load within 10 seconds`);
    const groups = await evaluate("document.querySelectorAll('article .tabGroup').length") ?? 0;
    if (groups !== want.length) problems.push(`${where}: ${groups} tab groups; want ${want.length}`);
    const group = g => `document.querySelectorAll('article .tabGroup')[${g}]`;
    // The text of the code blocks that match a selector inside tab group g, as the reader sees it: highlighting adds
    // markup, not text.
    const groupText = (g, sel) => `[...(${group(g)}?.querySelectorAll(${JSON.stringify(sel)}) ?? [])].map(c => c.textContent.replace(/\\n+$/, ''))`;
    // The template adds a copy of the tab list for print, hidden on screen: only the tabs a reader sees count.
    const tab = g => `[...(${group(g)}?.querySelectorAll(':scope > ul > li > a[role=tab]') ?? [])].filter(a => a.checkVisibility())`;
    for (const g of want.keys()) {
      const tabs = await evaluate(`${tab(g)}.map(a => [a.textContent.trim(), a.dataset.tab])`) ?? [];
      if (JSON.stringify(tabs) !== JSON.stringify([['C#', 'csharp'], ['F#', 'fsharp']]))
        problems.push(`${where}: ${want[g].name}'s tabs are ${JSON.stringify(tabs)}; want [["C#","csharp"],["F#","fsharp"]]`);
    }
    // The panels shown in each tab group, by language.
    const shownPanels = `[...document.querySelectorAll('article .tabGroup')].map(g => [...g.querySelectorAll(':scope > section[data-tab]')].filter(s => !s.hidden && s.checkVisibility()).map(s => s.dataset.tab))`;
    // The site may remember a language from an earlier page, so start from what each group shows now and click the
    // other language first, so that the first click changes the panels. That click is in the first group and the next
    // in the second, so each group is shown to switch the other.
    const before = await evaluate(shownPanels) ?? [];
    const start = before[0]?.[0] === 'fsharp' ? 'fsharp' : 'csharp';
    if (JSON.stringify(before) !== JSON.stringify(want.map(() => [start])))
      problems.push(`${where}: before any click the panels shown are ${JSON.stringify(before)}; want one panel in each group, the same language in each`);
    const first = start === 'csharp' ? 'fsharp' : 'csharp';
    for (const [lang, other, from] of [[first, start, 0], [start, first, want.length - 1]]) {
      await click(`${tab(from)}.find(a => a.dataset.tab === '${lang}')`);
      const shown = await evaluate(shownPanels) ?? [];
      const wantShown = want.map(() => [lang]);
      if (JSON.stringify(shown) !== JSON.stringify(wantShown)) problems.push(`${where}: after a click on ${want[from].name}'s ${lang} tab the panels shown in each group are ${JSON.stringify(shown)}; want ${JSON.stringify(wantShown)}`);
      for (const [g, w] of want.entries()) {
        const panel = `:scope > section[data-tab=${lang}]`;
        const code = await evaluate(groupText(g, `${panel} pre > code.lang-${lang}`)) ?? [];
        if (code.length !== 1 || code[0] !== w[lang].code) problems.push(`${where}: ${w.name}'s ${lang} panel shows ${code.length} ${lang} blocks${code.length ? `, the first ${JSON.stringify(code[0].slice(0, 120))}…` : ''}; want one, its sample's program`);
        const out = await evaluate(groupText(g, `${panel} pre > code.lang-text`)) ?? [];
        if (out.length !== 1 || out[0] !== w[lang].out) problems.push(`${where}: ${w.name}'s ${lang} panel shows the output blocks ${JSON.stringify(out)}; want one, ${JSON.stringify(w[lang].out)}`);
        if (await evaluate(`[...(${group(g)}?.querySelectorAll(':scope > section[data-tab=${other}] pre') ?? [])].some(p => p.checkVisibility())`))
          problems.push(`${where}: after a click on the ${lang} tab, code in ${w.name}'s ${other} panel shows`);
      }
    }
    // No C#, F# or text block may be outside the tab groups, at any depth in the article.
    const outside = await evaluate("[...document.querySelectorAll('article pre > code.lang-csharp, article pre > code.lang-fsharp, article pre > code.lang-text')].filter(c => !c.closest('.tabGroup')).length") ?? 0;
    if (outside) problems.push(`${where}: ${outside} C#, F# or text blocks outside the tabs; want none`);
    const links = await evaluate("[...document.querySelectorAll('article a[href]')].map(a => a.href)") ?? [];
    const offSite = /^https:\/\/(github\.com\/(pcshrosbree\/Trill|microsoft\/TrillSamples)\/|dotnet\.microsoft\.com\/download\/)/;
    for (const href of new Set(links)) {
      if (href.startsWith(`${base}/`)) {
        const wrong = await servesArticle(href.replace(/#.*$/, ''));
        if (wrong) problems.push(`${where}: the link to ${href}: ${wrong}`);
      } else if (!offSite.test(href)) problems.push(`${where}: the link to ${href} is neither to the site nor to an expected address`);
    }
    for (const need of ['row-mode.html', 'equality.html', 'introduction.html', 'operators.html', 'api/Microsoft.StreamProcessing.html'].map(u => `${base}/${u}`)
      .concat(['https://github.com/pcshrosbree/Trill/issues/321']))
      if (!links.includes(need)) problems.push(`${where}: no link to ${need}`);
    // The one paragraph that says HelloWorld's join runs in row mode must itself link the equality page.
    const joinLine = await evaluate(`[...document.querySelectorAll('article p')]
      .filter(p => p.textContent.includes('runs in row mode') && p.textContent.includes('NotSupported'))
      .map(p => [...p.querySelectorAll('a[href]')].map(a => a.href))`) ?? [];
    if (joinLine.length !== 1 || !joinLine[0].includes(`${base}/equality.html`))
      problems.push(`${where}: ${joinLine.length} paragraphs say that HelloWorld's join runs in row mode, linking ${JSON.stringify(joinLine)}; want one, linking ${base}/equality.html`);
    await shot('get-started');
    scenarioEnd(where, problems, 'loads with no console error; a click on a C# or F# tab in either of its two tab groups switches the panel shown in both, each panel showing its sample\'s program and output, the first query\'s and HelloWorld\'s; no C#, F# or text block is outside the tabs; its links to the site serve articles, and the others are to the expected addresses; the paragraph on HelloWorld\'s join links the equality page');
  }

  // Every article shows the footer from docfx.json, which must link the licence
  // and the repository, and carries the description and the link-preview
  // (Open Graph) tags, one of each: og:title, not empty; og:description, the
  // description; og:type, website; og:url, the page's own published address;
  // and og:image, an address under the site's that the site serves with the
  // bytes of the docs' link-preview image,
  // assets/social/trill-docs-open-graph-1200x630.png, unchanged. A sample of
  // pages is read, one of each kind, each parsed by the browser's own HTML
  // parser; the 404 page is read as served at a missing address.
  {
    const where = 'footer and page metadata';
    const problems = [];
    const footer = await evaluate(`(() => { const d = new DOMParser().parseFromString(${JSON.stringify(`<footer>${meta._appFooter ?? ''}</footer>`)}, 'text/html');
      return { text: d.body.textContent.replace(/\\s+/g, ' ').trim(), links: [...d.querySelectorAll('a[href]')].map(a => a.getAttribute('href')) }; })()`) ?? {};
    for (const want of ['https://github.com/pcshrosbree/Trill/blob/master/LICENSE', gitHub])
      if (!footer.links?.includes(want)) problems.push(`${where}: the footer in docfx.json does not link ${want}`);
    if (!meta._description?.trim()) problems.push(`${where}: docfx.json gives no description`);
    if (!local(siteUrl)) problems.push(`${where}: the site's address in docfx.json, "${siteUrl}", is not an https address ending ${prefix}`);
    const image = siteUrl + (meta._ogImagePath ?? '');
    const sample = ['index.html', 'introduction.html', 'operators/where.html', 'api/Microsoft.StreamProcessing.html', 'a/b/missing.html'];
    for (const page of sample) {
      const body = await (await fetch(`${base}/${page}`)).text();
      const got = await evaluate(`(() => { const d = new DOMParser().parseFromString(${JSON.stringify(body)}, 'text/html');
        const f = d.querySelector('body > footer');
        const m = sel => [...d.querySelectorAll(sel)].map(x => x.getAttribute('content'));
        return { footer: f && { text: f.textContent.replace(/\\s+/g, ' ').trim(), links: [...f.querySelectorAll('a[href]')].map(a => a.getAttribute('href')) },
          description: m('meta[name=description]'), title: m('meta[property="og:title"]'), ogDescription: m('meta[property="og:description"]'),
          type: m('meta[property="og:type"]'), url: m('meta[property="og:url"]'), image: m('meta[property="og:image"]') }; })()`) ?? {};
      const at = `${where}: ${page}`;
      if (JSON.stringify(got.footer) !== JSON.stringify(footer)) problems.push(`${at}: the footer is ${JSON.stringify(got.footer)}; want ${JSON.stringify(footer)}`);
      const one = (name, found, want) => {
        if (found?.length !== 1 || (want === undefined ? !found[0]?.trim() : found[0] !== want))
          problems.push(`${at}: ${name} is ${JSON.stringify(found)}; want ${want === undefined ? 'one that is not empty' : JSON.stringify(want)}`);
      };
      one('the description', got.description, meta._description);
      one('og:title', got.title);
      one('og:description', got.ogDescription, meta._description);
      one('og:type', got.type, 'website');
      one('og:url', got.url, `${siteUrl}${page === 'a/b/missing.html' ? '404.html' : page}`);
      one('og:image', got.image, image);
    }
    // The image, as the site serves it.
    const preview = await readFile(new URL('../../assets/social/trill-docs-open-graph-1200x630.png', import.meta.url));
    const r = local(image) && await fetch(local(image));
    const served = r?.status === 200 ? Buffer.from(await r.arrayBuffer()) : null;
    if (!served?.equals(preview))
      problems.push(`${where}: og:image ${image} is ${!r ? 'not under the site\'s address' : r.status !== 200 ? `answered with ${r.status}` : 'served with other bytes'}; want the docs' link-preview image, unchanged`);
    scenarioEnd(where, problems, `${sample.join(', ')} show the footer from docfx.json, which links the licence and the repository, and carry the description, og:title, og:description, og:type, og:url and og:image; the site serves ${image} as the docs' link-preview image, unchanged`);
  }

  // DocFX's sitemap (build.sitemap in docfx.json), from which build.sh drops
  // the 404 page and the check-only page: every address in it must be under
  // the site's published address and name a file the site has, and it must
  // list the home page and every operator page, and neither the 404 page nor
  // any page under check/. build.sh also drops DocFX's lastmod dates (the
  // build's time, on a 12-hour clock): none may remain.
  {
    const where = 'sitemap';
    const problems = [];
    const xml = await readFile(join(root, 'sitemap.xml'), 'utf8').catch(() => null);
    if (xml === null) problems.push(`${where}: sitemap.xml is missing`);
    else {
      const { locs = [], lastmods, error = 'nothing was parsed' } = await evaluate(`(() => {
        const d = new DOMParser().parseFromString(${JSON.stringify(xml.replace(/^\uFEFF/, ''))}, 'application/xml');
        return { error: d.querySelector('parsererror')?.textContent.slice(0, 200) ?? null,
          locs: [...d.getElementsByTagNameNS('http://www.sitemaps.org/schemas/sitemap/0.9', 'loc')].map(l => l.textContent.trim()),
          lastmods: d.getElementsByTagNameNS('*', 'lastmod').length }; })()`) ?? {};
      if (error) problems.push(`${where}: sitemap.xml does not parse: ${error}`);
      if (lastmods !== 0) problems.push(`${where}: it has ${lastmods} lastmod dates; want none`);
      const listed = [];
      for (const loc of locs) {
        if (!local(loc)) { problems.push(`${where}: it lists ${loc}, which is not under ${siteUrl}`); continue; }
        const rel = loc.slice(siteUrl.length);
        listed.push(rel);
        if (rel === '404.html' || rel.startsWith('check/')) problems.push(`${where}: it lists ${rel}`);
        else if (!(await stat(join(root, rel)).catch(() => null))?.isFile()) problems.push(`${where}: it lists ${rel}, which the site does not have`);
      }
      const operatorPages = (await readdir(join(root, 'operators'))).filter(f => f.endsWith('.html') && f !== 'toc.html').map(f => `operators/${f}`);
      for (const p of ['index.html', ...operatorPages]) if (!listed.includes(p)) problems.push(`${where}: it does not list ${p}`);
    }
    scenarioEnd(where, problems, 'every address in sitemap.xml is under the site\'s and names a file the site has; it lists the home page and every operator page, and neither the 404 page nor a check-only page; it has no lastmod dates');
  }

  // GitHub Pages answers a missing address at any depth with 404.html, so the
  // 404 page's links must not depend on the address. Two folders down, at
  // a/b/missing.html, the page must load every file it asks for, and its
  // article's links must be the home page and the operator index, each served
  // with one article.
  {
    const where = '404 page at a/b/missing.html';
    const problems = [];
    resetErrors(); requests = [];
    const loader = (await cdp('Page.navigate', { url: `${base}/a/b/missing.html` })).result?.loaderId;
    if (!await settle(navReady)) problems.push(`${where}: the top bar and the search box did not load within 10 seconds`);
    const own = requests.filter(r => r.loader === loader);
    const page = own.find(r => r.type === 'Document');
    if (page?.status !== 404) problems.push(`${where}: the page was answered with ${page?.status}, not 404`);
    problems.push(...own.filter(r => r !== page && r.status !== 200).map(r => `${where}: request failed: ${r.url} (${r.status})`));
    const links = await evaluate("[...document.querySelectorAll('article a[href]')].filter(a => !a.getAttribute('href').startsWith('#')).map(a => a.href)") ?? [];
    const want = [`${base}/index.html`, `${base}/operators.html`];
    if (JSON.stringify(links) !== JSON.stringify(want)) problems.push(`${where}: the article links ${JSON.stringify(links)}; want ${JSON.stringify(want)}`);
    else for (const u of want) {
      const wrong = await servesArticle(u);
      if (wrong) problems.push(`${where}: ${wrong}`);
    }
    scenarioEnd(where, problems, `every file the page asks for loads, and its links lead to ${want.join(' and ')}, each an article`);
  }

  // The Overloads section of each operator page (generated/overloads, and
  // main.js in template/public). Every built operator page must show the
  // overloads its generated section lists, in order: the ids are read from
  // generated/overloads beside this script, not from the page.
  //
  // The signatures are highlighted, but the highlighter (the template's file
  // that main.js names) loads only once a reader sees a signature. On
  // sum.html, whose overloads all start collapsed:
  // - a cold load must hold back every signature and not fetch it;
  // - printing before any signature shows must put every signature back, as
  //   plain code, without fetching it;
  // - opening the first overload with a click must fetch it once and colour
  //   each signature;
  // - a click on F# must switch every overload, and the choice must carry to
  //   where.html, opened afresh; C# chosen there must carry back;
  // - with storage refusing the tab key (read and write), a click must still
  //   switch the page's tabs, with no error, and the next page opens on the
  //   first tab;
  // - a link to a collapsed overload, with F# saved, must open that overload
  //   on F#, coloured; a later change of fragment must open its overload;
  // - when the first load of the highlighter fails, from opening an overload
  //   out of sight, the signatures must stay plain, and closing and opening
  //   that overload again must load it and colour them all;
  // - in DocFX's PDF build (its user agent names docfx/pdf), nothing is held
  //   back and the template colours every signature at load.
  {
    const where = 'overloads';
    const problems = [];
    const highlighter = (await readFile(join(root, 'public', 'main.js'), 'utf8')).match(/const highlighter = '\.\/([^']+)'/)?.[1];
    if (!highlighter) problems.push('main.js names no highlighter file');
    const hlPath = `${prefix}public/${highlighter}`;
    const fetched = from => served.slice(from).filter(p => p === hlPath).length;
    const generated = new URL('generated/overloads/', import.meta.url);
    const ids = text => [...text.matchAll(/<details class="trill-overload" id="([^"]+)"/g)].map(m => m[1]);
    const expected = {};
    // build.sh writes one section per operator page: the two lists of names
    // must be the same, each missing or extra section reported by name.
    const sections = (await readdir(generated).catch(() => [])).filter(f => f.endsWith('.md')).map(f => f.slice(0, -3));
    const operatorPages = (await readdir(join(root, 'operators'))).filter(f => f.endsWith('.html') && f !== 'toc.html').map(f => f.slice(0, -5));
    for (const p of operatorPages.filter(p => !sections.includes(p))) problems.push(`operators/${p}.html has no generated section (generated/overloads/${p}.md)`);
    for (const p of sections.filter(p => !operatorPages.includes(p))) problems.push(`generated/overloads/${p}.md belongs to no operator page`);
    if (operatorPages.length < 50) problems.push(`only ${operatorPages.length} operator pages found`);
    // Each built operator page is parsed by the browser's own HTML parser
    // (DOMParser), so markup inside a comment does not count. Its overloads
    // must be the generated ones: the same ids, unique, in order, none inside
    // another. Each must hold one tab group with two tabs, labelled C# and F#,
    // each controlling the panel of its own language. Each panel must hold one
    // code block whose text is the generated signature for that language (the
    // generated Markdown's fence body; the built text ends with one newline
    // more).
    const mdBodies = md => Object.fromEntries(md.split(/(?=<details class="trill-overload" id=")/).slice(1).map(chunk =>
      [chunk.match(/^<details class="trill-overload" id="([^"]+)"/)[1],
       Object.fromEntries([...chunk.split('</details>')[0].matchAll(/```(csharp|fsharp)\n([\s\S]*?)\n```/g)].map(m => [m[1], m[2]]))]));
    const domOverloads = html => mustEvaluate(`(() => {
      const d = new DOMParser().parseFromString(${JSON.stringify(html)}, 'text/html');
      return [...d.querySelectorAll('details.trill-overload')].map(x => {
        const groups = [...x.querySelectorAll('.tabGroup')];
        const g = groups.length === 1 ? groups[0] : null;
        return { id: x.id, nested: !!x.parentElement?.closest('details.trill-overload'), groups: groups.length,
          tabs: g ? [...g.querySelectorAll(':scope > ul > li > a[role=tab]')].map(a => ({ label: a.textContent.trim(), tab: a.dataset.tab ?? null, controls: a.getAttribute('aria-controls') })) : [],
          panels: g ? [...g.querySelectorAll(':scope > section[role=tabpanel]')].map(s => ({ id: s.id, tab: s.dataset.tab ?? null,
            codes: [...s.querySelectorAll('pre > code')].map(c => c.textContent) })) : [] };
      }); })()`, `${where}: parsing a built operator page`);
    const labels = { csharp: 'C#', fsharp: 'F#' };
    for (const page of sections) {
      const md = await readFile(new URL(`${page}.md`, generated), 'utf8');
      expected[page] = ids(md);
      if (!expected[page].length) { problems.push(`generated/overloads/${page}.md lists no overload`); continue; }
      const html = await readFile(join(root, 'operators', `${page}.html`), 'utf8').catch(() => null);
      if (html === null) continue;
      const shown = await domOverloads(html) ?? [];
      const shownIds = shown.map(o => o.id);
      if (JSON.stringify(shownIds) !== JSON.stringify(expected[page])) {
        problems.push(`operators/${page}.html shows ${shown.length} overloads, not the ${expected[page].length} its generated section lists, in order`);
        continue;
      }
      if (new Set(shownIds).size !== shownIds.length) problems.push(`operators/${page}.html: an overload id appears more than once`);
      const want = mdBodies(md);
      for (const o of shown) {
        const at = `operators/${page}.html#${o.id}`;
        if (o.nested) problems.push(`${at}: the overload is inside another overload`);
        if (o.groups !== 1) { problems.push(`${at}: ${o.groups} tab groups, not one`); continue; }
        const tabsOk = o.tabs.length === 2 && o.tabs.every((t, i) => t.tab === ['csharp', 'fsharp'][i] && t.label === labels[t.tab]);
        const panelsOk = o.panels.length === 2 && o.panels.every((p, i) => p.tab === ['csharp', 'fsharp'][i] && o.tabs[i]?.controls === p.id);
        if (!tabsOk || !panelsOk)
          problems.push(`${at}: tab labels ${JSON.stringify(o.tabs.map(t => `${t.label}=${t.tab}`))} for panels ${JSON.stringify(o.panels.map(p => p.tab))}; want C# then F#, each controlling the panel of its own language`);
        for (const p of o.panels) {
          const body = want[o.id]?.[p.tab];
          if (p.codes.length !== 1 || body === undefined || p.codes[0] !== `${body}\n`)
            problems.push(`${at}: the ${labels[p.tab] ?? p.tab} panel holds ${p.codes.length} code blocks${p.codes.length === 1 ? ', whose text is not the generated signature' : ''}; want one, with the generated signature`);
        }
      }
    }
    const sum = expected.sum ?? [];
    const n = 2 * sum.length;
    // The page's overloads, which are open, and its signatures: held back, in
    // code elements, and coloured (the hljs class and at least one coloured
    // token in that signature).
    const signatures = `(() => { const d = [...document.querySelectorAll('details.trill-overload')];
      const codes = [...document.querySelectorAll('details.trill-overload pre > code')];
      return { ids: d.map(x => x.id), open: d.filter(x => x.open).map(x => x.id),
        held: document.querySelectorAll('details.trill-overload pre > span.trill-signature').length, code: codes.length,
        coloured: codes.filter(c => c.classList.contains('hljs') && c.querySelector('[class^="hljs-"]')).length }; })()`;
    // The tab each overload shows, and the saved choice.
    const tabs = `(() => { const shown = [...document.querySelectorAll('details.trill-overload .tabGroup')]
        .map(g => [...g.querySelectorAll(':scope > section[data-tab]')].filter(s => !s.hidden).map(s => s.dataset.tab).join('+'));
      let saved; try { saved = localStorage.getItem('trill-docs-tab'); } catch { saved = 'unreadable'; }
      return { groups: shown.length, csharp: shown.filter(t => t === 'csharp').length, fsharp: shown.filter(t => t === 'fsharp').length, saved }; })()`;
    const allOn = (t, choice, page) => t.groups && t[choice] === t.groups ? []
      : [`${page}: ${t[choice] ?? 0} of ${t.groups ?? 0} overloads show ${choice}`];
    const open = async (page, what = page) => {
      await visit(page);
      if (!await settle('window.docfx?.ready === true')) problems.push(`${what}: the template's start-up did not finish within 10 seconds`);
    };
    const pickTab = choice => click(`document.querySelector('details.trill-overload[open] .tabGroup > ul > li > a[data-tab=${choice}]')`);
    const firstSummary = "document.querySelector('details.trill-overload > summary')";
    const setSaved = async value => {
      const ok = await mustEvaluate(value === null ? "(localStorage.removeItem('trill-docs-tab'), localStorage.getItem('trill-docs-tab') === null)"
        : `(localStorage.setItem('trill-docs-tab', '${value}'), localStorage.getItem('trill-docs-tab') === '${value}')`, `${where}: setting the saved choice to ${value}`);
      if (ok !== true) problems.push(`the saved choice could not be set to ${value}`);
    };
    await setSaved(null);
    let from = served.length;
    await open('operators/sum.html');
    await sleep(1000);
    const cold = await mustEvaluate(signatures, `${where}: reading sum.html`) ?? {};
    if (JSON.stringify(cold.ids) !== JSON.stringify(sum)) problems.push(`sum.html shows ${cold.ids?.length} overloads, not the ${sum.length} generated`);
    if (cold.open?.length || cold.held !== n || cold.code) problems.push(`sum.html, cold: ${cold.open?.length} open, ${cold.held} signatures held back and ${cold.code} in code elements; want none open and all ${n} held back`);
    if (fetched(from)) problems.push(`sum.html: a cold load fetched the highlighter ${highlighter} before any signature showed`);
    await cdp('Page.printToPDF', {});
    const printed = await mustEvaluate(signatures, `${where}: reading sum.html after printing`) ?? {};
    if (printed.held || printed.code !== n || printed.coloured) problems.push(`sum.html, printed before any signature showed: ${printed.held} held back, ${printed.code} in code elements, ${printed.coloured} coloured; want 0, ${n}, 0`);
    if (fetched(from)) problems.push('sum.html: printing fetched the highlighter');
    await click(firstSummary);
    await settle(`(${signatures}).coloured === ${n}`);
    const opened = await mustEvaluate(signatures, `${where}: reading sum.html after opening an overload`) ?? {};
    if (opened.open?.length !== 1 || opened.coloured !== n) problems.push(`sum.html, after opening the first overload: ${opened.open?.length} open, ${opened.coloured} of ${n} signatures coloured, each with its own tokens`);
    if (fetched(from) !== 1) problems.push(`sum.html: opening an overload fetched the highlighter ${fetched(from)} times, not once`);
    await pickTab('fsharp');
    const picked = await mustEvaluate(tabs, `${where}: reading the tabs`) ?? {};
    problems.push(...allOn(picked, 'fsharp', 'sum.html, after a click on F#'));
    if (picked.saved !== 'fsharp') problems.push(`sum.html: after a click on F# the saved choice is ${picked.saved}`);
    for (const e of pageErrors()) problems.push(`sum.html: console error: ${e}`);
    await open('operators/where.html');
    problems.push(...allOn(await mustEvaluate(tabs, `${where}: reading the tabs`) ?? {}, 'fsharp', 'where.html, opened after F# was chosen on sum.html'));
    await pickTab('csharp');
    for (const e of pageErrors()) problems.push(`where.html: console error: ${e}`);
    await open('operators/sum.html');
    problems.push(...allOn(await mustEvaluate(tabs, `${where}: reading the tabs`) ?? {}, 'csharp', 'sum.html, opened after C# was chosen on where.html'));
    for (const e of pageErrors()) problems.push(`sum.html: console error: ${e}`);
    // Storage that refuses main.js's key, to read and to save, as a blocked
    // or full store does. (Only that key: the template's own scripts read and
    // save the theme unguarded, so with all storage refused the template
    // itself fails to start.)
    const refuse = (await cdp('Page.addScriptToEvaluateOnNewDocument', { source: `for (const m of ['getItem', 'setItem']) {
      const own = Storage.prototype[m];
      Storage.prototype[m] = function (key, ...rest) {
        if (key === 'trill-docs-tab') throw new DOMException('The operation is insecure.', 'SecurityError');
        return own.call(this, key, ...rest);
      };
    }` })).result?.identifier;
    if (!refuse) problems.push('could not install the storage refusal');
    await open('operators/where.html', 'where.html, storage refusing');
    problems.push(...allOn(await mustEvaluate(tabs, `${where}: reading the tabs`) ?? {}, 'csharp', 'where.html, opened while storage refuses the key'));
    await pickTab('fsharp');
    problems.push(...allOn(await mustEvaluate(tabs, `${where}: reading the tabs`) ?? {}, 'fsharp', 'where.html, F# clicked while storage refuses the key'));
    for (const e of pageErrors()) problems.push(`where.html, storage refusing: console error: ${e}`);
    await open('operators/sum.html', 'sum.html, storage refusing');
    problems.push(...allOn(await mustEvaluate(tabs, `${where}: reading the tabs`) ?? {}, 'csharp', 'sum.html, opened while storage refuses the key'));
    for (const e of pageErrors()) problems.push(`sum.html, storage refusing: console error: ${e}`);
    await cdp('Page.removeScriptToEvaluateOnNewDocument', { identifier: refuse });
    await open('operators/sum.html');
    const after = await mustEvaluate(tabs, `${where}: reading the tabs`) ?? {};
    if (after.saved !== 'csharp') problems.push(`storage refused F#, yet afterwards the saved choice is ${after.saved}, not csharp`);
    // A link to a collapsed overload, with F# saved.
    await setSaved('fsharp');
    const [linked, later] = [sum[10], sum[30]];
    await open(`operators/sum.html#${linked}`, 'sum.html, linked to an overload');
    await settle(`(${signatures}).coloured === ${n}`, null, 50);
    const arrived = await mustEvaluate(`({ s: ${signatures}, tab: [...document.getElementById('${linked}').querySelectorAll('.tabGroup > section[data-tab]')].filter(s => !s.hidden).map(s => s.dataset.tab).join('+') })`,
      `${where}: reading the linked overload`) ?? {};
    if (!arrived.s?.open?.includes(linked) || arrived.tab !== 'fsharp' || arrived.s?.coloured !== n)
      problems.push(`sum.html#${linked}: open ${arrived.s?.open?.includes(linked)}, showing ${arrived.tab}, ${arrived.s?.coloured} of ${n} signatures coloured; want open, fsharp, all`);
    await mustEvaluate(`location.hash = '#${later}'`, `${where}: changing the fragment`);
    await settle(`!!document.getElementById('${later}')?.open`, null, 30);
    if (!await mustEvaluate(`!!document.getElementById('${later}')?.open`, `${where}: reading the fragment's overload`))
      problems.push(`sum.html: after the fragment changed to #${later}, that overload is not open`);
    await setSaved(null);
    for (const e of pageErrors()) problems.push(`sum.html, linked: console error: ${e}`);
    // Scrolling alone. where.html's overloads start open, below the first
    // screen: a cold load must fetch nothing; scrolling a signature into view,
    // with no block opened or closed, must fetch the highlighter once and
    // colour each signature.
    const whereN = 2 * (expected.where?.length ?? 0);
    from = served.length;
    await open('operators/where.html', 'where.html, scrolled to');
    await sleep(1000);
    const unseen = await mustEvaluate(signatures, `${where}: reading where.html`) ?? {};
    if (!whereN || unseen.open?.length !== whereN / 2 || unseen.held !== whereN || fetched(from))
      problems.push(`where.html, cold: ${unseen.open?.length} of ${whereN / 2} overloads open, ${unseen.held} of ${whereN} signatures held back, highlighter fetched ${fetched(from)} times; want all open, all held back, none`);
    await mustEvaluate("document.querySelector('details.trill-overload pre').scrollIntoView({ block: 'center', behavior: 'instant' })", `${where}: scrolling where.html`);
    await settle(`(${signatures}).coloured === ${whereN}`);
    const seen = await mustEvaluate(signatures, `${where}: reading where.html after scrolling`) ?? {};
    if (seen.coloured !== whereN || fetched(from) !== 1 || seen.open?.length !== unseen.open?.length)
      problems.push(`where.html, scrolled to a signature: ${seen.coloured} of ${whereN} signatures coloured, highlighter fetched ${fetched(from)} times, ${seen.open?.length} open; want all, once, ${unseen.open?.length}`);
    // The keyboard, on where.html's first overload (two tabs, C# then F#).
    // From the summary, Tab must reach the chosen tab, C#. On it, Right and
    // Left must choose the next or previous tab, wrapping both ways; Home and
    // End the first and last, and at the first or last tab they must leave the
    // choice and the page's scroll position alone. Each choice must switch
    // every overload, keep focus on the chosen tab, and be saved. Keys with a
    // modifier must not be prevented and must change nothing. Tab and
    // Shift+Tab must leave the group.
    // The choice made with the keyboard must carry to sum.html.
    const key = async (k, keyCode, modifiers = 0) => {
      for (const type of ['rawKeyDown', 'keyUp']) await cdp('Input.dispatchKeyEvent', { type, key: k, code: k, windowsVirtualKeyCode: keyCode, modifiers });
      await sleep(250);
    };
    const KEYS = { ArrowLeft: 37, ArrowRight: 39, Home: 36, End: 35, Tab: 9 };
    const kb = `({ t: ${tabs}, url: location.href, y: scrollY,
      focus: document.activeElement?.closest('details.trill-overload .tabGroup') === document.querySelector('details.trill-overload .tabGroup')
        && document.activeElement.getAttribute('role') === 'tab' ? document.activeElement.dataset.tab : document.activeElement?.localName ?? null })`;
    const expectKeys = async (what, choice, focus = choice) => {
      const s = await mustEvaluate(kb, `${where}: reading the tabs after ${what}`) ?? {};
      problems.push(...allOn(s.t ?? {}, choice, `where.html, after ${what}`));
      if (s.focus !== focus || s.t?.saved !== choice) problems.push(`where.html: after ${what} the focus is on ${s.focus} and the saved choice is ${s.t?.saved}; want ${focus} and ${choice}`);
      return s;
    };
    await open('operators/where.html', 'where.html, keyboard');
    const firstSummaryOpen = "document.querySelector('details.trill-overload[open] > summary')";
    await mustEvaluate(`${firstSummaryOpen}.focus()`, `${where}: focusing a summary`);
    await key('Tab', KEYS.Tab);
    const reached = (await mustEvaluate(kb, `${where}: reading the focus`))?.focus;
    if (reached !== 'csharp') problems.push(`where.html: Tab from the first overload's summary reaches ${reached}, not its C# tab`);
    await key('ArrowRight', KEYS.ArrowRight);
    await expectKeys('the right arrow on the C# tab', 'fsharp');
    await key('ArrowRight', KEYS.ArrowRight);
    await expectKeys('the right arrow on the last tab (wrapping)', 'csharp');
    await key('ArrowLeft', KEYS.ArrowLeft);
    await expectKeys('the left arrow on the first tab (wrapping)', 'fsharp');
    await key('ArrowLeft', KEYS.ArrowLeft);
    await expectKeys('the left arrow on the F# tab', 'csharp');
    // Home on the first tab and End on the last, from the middle of the page.
    const middle = `(() => { const max = document.documentElement.scrollHeight - innerHeight;
      scrollTo({ left: 0, top: Math.round(max / 2), behavior: 'instant' }); return { max, y: scrollY }; })()`;
    for (const [k, before, after, label] of [['Home', 'csharp', 'csharp', 'Home on the first tab'], ['End', 'csharp', 'fsharp', 'End on the first tab'],
      ['End', 'fsharp', 'fsharp', 'End on the last tab'], ['Home', 'fsharp', 'csharp', 'Home on the last tab']]) {
      const m = await mustEvaluate(middle, `${where}: scrolling to the middle`) ?? {};
      if (!(m.max > 0 && m.y > 0 && m.y < m.max)) problems.push(`where.html: the page cannot be scrolled to its middle (${m.y} of ${m.max}), so ${label} proves nothing about scrolling`);
      await key(k, KEYS[k]);
      const s = await expectKeys(label, after);
      if (before === after && s.y !== m.y) problems.push(`where.html: ${label} scrolled the page from ${m.y} to ${s.y}`);
    }
    // Keys pressed with a modifier are left to the browser (the choice is C#
    // here). Each is sent to the focused C# tab as a keydown event the page
    // makes itself, so the browser runs no shortcut, such as Alt+Left's Back.
    // After every listener has run, the event must not have been prevented,
    // and the choice, the focus and the saved choice must not have changed.
    // The same event without a modifier (Home on the first tab) must be
    // prevented, to show that such events reach the tabs' handler.
    const sendKey = (k, mods) => `(() => { const t = document.activeElement;
      const e = new KeyboardEvent('keydown', { key: '${k}', code: '${k}', bubbles: true, cancelable: true,
        altKey: ${mods.includes('Alt')}, ctrlKey: ${mods.includes('Ctrl')}, metaKey: ${mods.includes('Meta')}, shiftKey: ${mods.includes('Shift')} });
      t.dispatchEvent(e); return { prevented: e.defaultPrevented, tab: t.dataset?.tab ?? null }; })()`;
    const control = await mustEvaluate(sendKey('Home', []), `${where}: sending Home from the page`) ?? {};
    if (control.tab !== 'csharp' || control.prevented !== true)
      problems.push(`where.html: Home sent from the page to the ${control.tab} tab was ${control.prevented ? '' : 'not '}prevented; want the C# tab, prevented, so the modified keys below are not checked in vain`);
    for (const mod of ['Alt', 'Ctrl', 'Meta', 'Shift']) {
      for (const k of ['ArrowLeft', 'ArrowRight', 'Home', 'End']) {
        const r = await mustEvaluate(sendKey(k, [mod]), `${where}: sending ${mod}+${k}`) ?? {};
        if (r.prevented !== false) problems.push(`where.html: ${mod}+${k} on the C# tab was prevented, so the browser cannot act on it`);
        await expectKeys(`${mod}+${k}`, 'csharp');
      }
    }
    // Leaving the group: Tab forward, Shift+Tab back to the tab, Shift+Tab out.
    await key('Tab', KEYS.Tab);
    const out = (await mustEvaluate(kb, `${where}: reading the focus`))?.focus;
    if (out === 'csharp' || out === 'fsharp') problems.push(`where.html: Tab from the chosen tab stayed in its group (${out})`);
    await key('Tab', KEYS.Tab, 8);
    const back = (await mustEvaluate(kb, `${where}: reading the focus`))?.focus;
    if (back !== 'csharp') problems.push(`where.html: Shift+Tab back into the group reaches ${back}, not the chosen tab`);
    await key('Tab', KEYS.Tab, 8);
    const leftBack = (await mustEvaluate(kb, `${where}: reading the focus`))?.focus;
    if (leftBack !== 'summary') problems.push(`where.html: Shift+Tab from the chosen tab reaches ${leftBack}, not the overload's summary`);
    // Back to the tab, and F# with the right arrow, to carry to sum.html.
    await key('Tab', KEYS.Tab);
    await key('ArrowRight', KEYS.ArrowRight);
    await expectKeys('the right arrow, before leaving for sum.html', 'fsharp');
    for (const e of pageErrors()) problems.push(`where.html, keyboard: console error: ${e}`);
    await open('operators/sum.html', 'sum.html, after the keyboard choice');
    problems.push(...allOn(await mustEvaluate(tabs, `${where}: reading the tabs`) ?? {}, 'fsharp', 'sum.html, opened after F# was chosen with the keyboard on where.html'));
    await setSaved(null);
    // Copy controls, on a fresh sum.html, never printed, whose signatures come
    // back when the first overload is opened with a click. Each signature must
    // have a control like the template's (its classes, title and icon). The first C#
    // control must copy its signature; after F# is chosen, the first F#
    // control must copy its own.
    // On a desktop (hover, a fine pointer: see the browser's start), the
    // controls show on hover or focus; the touch-screen step emulates touch.
    await open('operators/sum.html', 'sum.html, copy controls');
    if (await mustEvaluate("matchMedia('(hover: hover)').matches && matchMedia('(pointer: fine)').matches", `${where}: reading the pointer`) !== true)
      problems.push('sum.html: the browser does not report hover and a fine pointer, so the copy-control steps prove nothing');
    await click(firstSummary);
    await settle(`(${signatures}).coloured === ${n}`);
    const copies = await mustEvaluate(`(() => { const t = document.querySelector('meta[name="loc:copy"]')?.content;
      const pres = [...document.querySelectorAll('details.trill-overload pre')];
      return { pres: pres.length, controls: pres.filter(p => { const a = p.querySelector(':scope > .btn.border-0.code-action');
        return !!a && !!t && a.title === t && !!a.querySelector(':scope > i.bi.bi-clipboard'); }).length }; })()`, `${where}: reading the copy controls`) ?? {};
    if (copies.pres !== n || copies.controls !== n) problems.push(`sum.html: ${copies.controls} of ${copies.pres} signatures have a copy control like the template's; want all ${n}`);
    await cdp('Browser.grantPermissions', { permissions: ['clipboardReadWrite', 'clipboardSanitizedWrite'], origin: new URL(base).origin });
    const copyFrom = async lang => {
      const control = `document.querySelector('details.trill-overload[open] .tabGroup > section[data-tab=${lang}]:not([hidden]) pre > .code-action')`;
      const signatureText = await mustEvaluate(`${control}?.parentElement.querySelector('code').innerText`, `${where}: reading the first ${lang} signature`);
      // The template shows the control only while the pointer is over the code block.
      const overCode = await mustEvaluate(`(() => { const p = ${control}.parentElement; p.scrollIntoView({ block: 'center', behavior: 'instant' });
        const r = p.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`, `${where}: finding the first ${lang} signature`) ?? { x: 0, y: 0 };
      await cdp('Input.dispatchMouseEvent', { type: 'mouseMoved', x: overCode.x, y: overCode.y });
      await sleep(200);
      await click(control);
      await settle(`!!${control}?.querySelector('i.bi-check-lg')`, null, 30);
      const copied = await mustEvaluate(`(async () => ({ tick: !!${control}?.querySelector('i.bi-check-lg'), text: await navigator.clipboard.readText() }))()`,
        `${where}: reading the clipboard`) ?? {};
      if (!copied.tick || !signatureText || copied.text !== signatureText)
        problems.push(`sum.html: a click on the first ${lang} copy control ${copied.tick ? 'showed the tick' : 'showed no tick'} and left ${JSON.stringify((copied.text ?? '').slice(0, 60))} on the clipboard, not that signature`);
    };
    await copyFrom('csharp');
    await pickTab('fsharp');
    await copyFrom('fsharp');
    // The keyboard alone, with the pointer away from every signature: Tab
    // from the chosen F# tab must reach the first F# control, shown while it
    // has focus; Enter must copy the signature, and the control must keep
    // focus while it shows the tick.
    const fsControl = "document.querySelector('details.trill-overload[open] .tabGroup > section[data-tab=fsharp]:not([hidden]) pre > .code-action')";
    await settle(`!!${fsControl}?.querySelector('i.bi-clipboard')`);
    await cdp('Input.dispatchMouseEvent', { type: 'mouseMoved', x: 1, y: 1 });
    await mustEvaluate("navigator.clipboard.writeText('')", `${where}: clearing the clipboard`);
    await mustEvaluate("document.querySelector('details.trill-overload[open] .tabGroup > ul > li > a[data-tab=fsharp]').focus()", `${where}: focusing the F# tab`);
    await key('Tab', KEYS.Tab);
    const focused = await mustEvaluate(`(() => { const c = ${fsControl}, a = document.activeElement;
      return { on: !!c && a === c, hovered: !!document.querySelector('details.trill-overload pre:hover'),
        shown: !!c && c.checkVisibility({ opacityProperty: true, visibilityProperty: true }) && c.getBoundingClientRect().width > 0,
        at: a?.closest('summary') ? 'a summary' : a?.localName ?? null }; })()`, `${where}: reading the focus after Tab`) ?? {};
    if (focused.hovered) problems.push('sum.html: the pointer is over a signature, so the keyboard copy proves nothing');
    else if (!focused.on) problems.push(`sum.html: Tab from the chosen F# tab reaches ${focused.at}, not the first F# copy control`);
    else if (!focused.shown) problems.push('sum.html: the first F# copy control has focus but is not shown');
    else {
      // A button, with the name Chrome computes for it: a focusable link would pass the steps below too.
      await cdp('Accessibility.enable', {});
      const controlNode = (await cdp('Runtime.evaluate', { expression: fsControl })).result?.result?.objectId;
      const controlAx = controlNode ? (await cdp('Accessibility.getPartialAXTree', { objectId: controlNode, fetchRelatives: false })).result?.nodes ?? [] : [];
      await cdp('Accessibility.disable', {});
      const tag = await mustEvaluate(`${fsControl}.tagName`, `${where}: reading the first F# copy control's element`);
      const role = controlAx[0]?.role?.value ?? null, name = controlAx[0]?.name?.value ?? '';
      if (tag !== 'BUTTON' || role !== 'button' || !name.trim())
        problems.push(`sum.html: the first F# copy control is a ${tag} with role ${role} and name ${JSON.stringify(name)}, not a button with a name`);
      const signatureText = await mustEvaluate(`${fsControl}.parentElement.querySelector('code').innerText`, `${where}: reading the first fsharp signature`);
      for (const type of ['keyDown', 'keyUp'])
        await cdp('Input.dispatchKeyEvent', { type, key: 'Enter', code: 'Enter', windowsVirtualKeyCode: 13, ...(type === 'keyDown' ? { text: '\r' } : {}) });
      await settle(`!!${fsControl}?.querySelector('i.bi-check-lg')`);
      // Chrome moves focus off an element that stops being focusable only at its next rendering update, so the focus
      // is read after a short wait (still within the tick's second), and the control must still be focusable then.
      const copied = await mustEvaluate(`(async () => { await new Promise(r => setTimeout(r, 150)); const c = ${fsControl};
        return { tick: !!c?.querySelector('i.bi-check-lg'), kept: !!c && document.activeElement === c && !c.matches(':disabled') && c.tabIndex >= 0,
          text: await navigator.clipboard.readText() }; })()`, `${where}: reading the clipboard after Enter`) ?? {};
      if (!copied.tick || !signatureText || copied.text !== signatureText)
        problems.push(`sum.html: Enter on the focused F# copy control ${copied.tick ? 'showed the tick' : 'showed no tick'} and left ${JSON.stringify((copied.text ?? '').slice(0, 60))} on the clipboard, not that signature`);
      else if (!copied.kept) problems.push('sum.html: the F# copy control lost focus when it showed the tick');
    }
    // A repeated copy, on the second and third overloads' F# controls (A and
    // B), which no earlier step pressed: Enter on A, then on B, whose
    // signature must then be on the clipboard; then on A again while A still
    // shows its tick, after which the clipboard must hold A's signature. The
    // page records when Enter reached A and when A's tick ended: the tick
    // must end about a second after the last press (750 to 1,250 ms), not at
    // the first press's second, and not never.
    const fsOf = i => `document.querySelectorAll('details.trill-overload')[${i}]?.querySelector('.tabGroup > section[data-tab=fsharp]:not([hidden]) pre > .code-action')`;
    const [iA, iB] = [1, 2];
    await mustEvaluate(`[${iA}, ${iB}].forEach(i => { document.querySelectorAll('details.trill-overload')[i].open = true; })`, `${where}: opening the second and third overloads`);
    const idle = await settle(`!!${fsOf(iA)}?.querySelector('i.bi-clipboard') && !!${fsOf(iB)}?.querySelector('i.bi-clipboard')`);
    const pair = await mustEvaluate(`(() => { const a = ${fsOf(iA)}, b = ${fsOf(iB)}; if (!a || !b) return [];
      const icon = a.querySelector('i'); window.trillCopyA = { presses: [], ends: [] };
      a.addEventListener('keydown', e => { if (e.key === 'Enter') window.trillCopyA.presses.push(performance.now()); }, true);
      new MutationObserver(() => { if (icon.classList.contains('bi-clipboard')) window.trillCopyA.ends.push(performance.now()); })
        .observe(icon, { attributes: true, attributeFilter: ['class'] });
      return [a, b].map(c => c.parentElement.querySelector('code').innerText); })()`, `${where}: reading two F# signatures`) ?? [];
    const enterOn = async i => {
      const ticking = await mustEvaluate(`(() => { const c = ${fsOf(i)}; c?.focus(); return !!c?.querySelector('i.bi-check-lg'); })()`, `${where}: focusing a copy control`);
      for (const type of ['keyDown', 'keyUp'])
        await cdp('Input.dispatchKeyEvent', { type, key: 'Enter', code: 'Enter', windowsVirtualKeyCode: 13, ...(type === 'keyDown' ? { text: '\r' } : {}) });
      return ticking;
    };
    const clipboard = what => mustEvaluate('navigator.clipboard.readText()', `${where}: reading the clipboard ${what}`);
    const firstCopy = performance.now();
    await enterOn(iA);
    await sleep(150);
    await enterOn(iB);
    await sleep(150);
    const afterB = await clipboard('after B');
    await sleep(Math.max(0, firstCopy + 600 - performance.now()));
    const stillTicking = await enterOn(iA);
    await sleep(150);
    const again = await clipboard('after the repeated copy');
    const ended = await settle('(() => { const t = window.trillCopyA; return !!t?.presses.length && t.ends.some(e => e > t.presses.at(-1)); })()');
    const times = await mustEvaluate('(() => { const t = window.trillCopyA; const last = t?.presses.at(-1);'
      + ' return { presses: t?.presses.length ?? 0, after: last === undefined ? null : (t.ends.find(e => e > last) ?? null) - last }; })()',
      `${where}: reading when A's tick ended`) ?? {};
    if (!idle || !pair[0] || !pair[1] || pair[0] === pair[1] || !stillTicking || times.presses !== 2)
      problems.push(`sum.html: the repeated-copy step proves nothing (A and B idle at the start: ${idle}; two distinct signatures: ${!!pair[0] && !!pair[1] && pair[0] !== pair[1]}; A still showed its tick at the repeat: ${stillTicking}; presses on A seen: ${times.presses})`);
    else if (afterB !== pair[1])
      problems.push(`sum.html: after Enter on the third overload's F# copy control the clipboard holds ${JSON.stringify((afterB ?? '').slice(0, 60))}, not its signature`);
    else if (again !== pair[0])
      problems.push(`sum.html: Enter on the second overload's F# copy control again, while it showed its tick, left ${JSON.stringify((again ?? '').slice(0, 60))} on the clipboard, not its signature`);
    else if (!ended) problems.push("sum.html: after a repeated copy the second overload's F# tick did not end within 10 seconds of the last press");
    else if (!(times.after >= 750 && times.after <= 1250))
      problems.push(`sum.html: after a repeated copy the second overload's F# tick ended ${Math.round(times.after)} ms after the last press, not about a second (750 to 1,250 ms)`);
    // Last on this page, since Chrome keeps reporting no hover once touch
    // emulation ends: on a touch screen (no hover, a coarse pointer), with
    // nothing focused and the pointer away, the first F# control must show.
    await settle(`!!${fsOf(0)}?.querySelector('i.bi-clipboard')`);
    await cdp('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 1 });
    await cdp('Input.dispatchMouseEvent', { type: 'mouseMoved', x: 1, y: 1 });
    const touch = await mustEvaluate(`(() => { document.activeElement?.blur?.(); const c = ${fsOf(0)};
      return { media: matchMedia('(hover: none)').matches && matchMedia('(pointer: coarse)').matches,
        busy: !!document.querySelector('details.trill-overload pre:hover, details.trill-overload pre > .code-action:focus'),
        shown: !!c && c.checkVisibility({ opacityProperty: true, visibilityProperty: true }) && c.getBoundingClientRect().width > 0 }; })()`,
      `${where}: reading the control on a touch screen`) ?? {};
    if (!touch.media || touch.busy) problems.push(`sum.html: the touch-screen emulation took ${touch.media}, with a signature hovered or a control focused ${touch.busy}, so the touch step proves nothing`);
    else if (!touch.shown) problems.push('sum.html: on a touch screen (no hover, a coarse pointer) the first copy control is not shown');
    await cdp('Emulation.setTouchEmulationEnabled', { enabled: false });
    for (const e of pageErrors()) problems.push(`sum.html, copy controls: console error: ${e}`);
    await setSaved(null);
    // An address whose tabs value is no language (a quote, which the template
    // would put into a selector): publish.html must still start, without a
    // console error, with the quote gone from the address and a copy control
    // on each signature.
    await visit('operators/publish.html?tabs=%22');
    await settle('window.docfx?.ready === true');
    const odd = await mustEvaluate(`({ ready: window.docfx?.ready === true, tabs: new URLSearchParams(location.search).get('tabs'),
      signatures: document.querySelectorAll('details.trill-overload pre > code').length,
      controls: document.querySelectorAll('details.trill-overload pre > .code-action').length })`, `${where}: reading publish.html?tabs=%22`) ?? {};
    const oddErrors = pageErrors();
    if (!odd.ready || oddErrors.length || odd.tabs === '"' || !odd.signatures || odd.controls !== odd.signatures)
      problems.push(`publish.html?tabs=%22: started ${odd.ready}, tabs ${JSON.stringify(odd.tabs)}, ${odd.controls} copy controls for ${odd.signatures} signatures, console errors ${JSON.stringify(oddErrors).slice(0, 300)}; want started, the quote dropped, a control on each, no error`);
    // publish.html has another code block, so the template highlights it at
    // load. Its signatures' controls must still be named buttons that keep
    // focus while they show the tick; the other block keeps the template's link.
    await visit('operators/publish.html');
    await settle('window.docfx?.ready === true');
    const pubControl = "document.querySelector('details.trill-overload[open] .tabGroup > section:not([hidden]) pre > .code-action')";
    const pub = await mustEvaluate(`(() => { const c = ${pubControl};
      return { tag: c?.tagName ?? null, name: c?.getAttribute('aria-label') ?? '', text: c?.parentElement.querySelector('code').innerText ?? null,
        other: [...document.querySelectorAll('pre > .code-action')].filter(a => !a.closest('details.trill-overload')).map(a => a.tagName).join() }; })()`,
      `${where}: reading publish.html's copy controls`) ?? {};
    if (pub.tag !== 'BUTTON' || !pub.name.trim()) problems.push(`publish.html: the first signature's copy control is a ${pub.tag} named ${JSON.stringify(pub.name)}, not a named button`);
    else {
      await mustEvaluate(`${pubControl}.focus()`, `${where}: focusing publish.html's copy control`);
      for (const type of ['keyDown', 'keyUp'])
        await cdp('Input.dispatchKeyEvent', { type, key: 'Enter', code: 'Enter', windowsVirtualKeyCode: 13, ...(type === 'keyDown' ? { text: '\r' } : {}) });
      await settle(`!!${pubControl}?.querySelector('i.bi-check-lg')`);
      const pubCopied = await mustEvaluate(`(async () => { await new Promise(r => setTimeout(r, 150)); const c = ${pubControl};
        return { tick: !!c?.querySelector('i.bi-check-lg'), kept: !!c && document.activeElement === c && !c.matches(':disabled') && c.tabIndex >= 0,
          text: await navigator.clipboard.readText() }; })()`, `${where}: reading the clipboard on publish.html`) ?? {};
      if (!pubCopied.tick || pubCopied.text !== pub.text || !pubCopied.kept)
        problems.push(`publish.html: Enter on the first signature's copy control: tick ${pubCopied.tick}, its signature copied ${pubCopied.text === pub.text}, focus kept ${pubCopied.kept}`);
    }
    if (pub.other !== 'A') problems.push(`publish.html: the other code block's copy controls are [${pub.other}], not the template's one link`);
    for (const e of pageErrors()) problems.push(`publish.html: console error: ${e}`);
    // At a phone's width (375 px), with every overload open, each description on detect.html keeps at least 80 % of
    // its list's width, and nothing makes the page scroll sideways.
    await cdp('Emulation.setDeviceMetricsOverride', { width: 375, height: 800, deviceScaleFactor: 1, mobile: true });
    await open('operators/detect.html', 'detect.html at 375 px');
    const narrow = await mustEvaluate(`(() => { document.querySelectorAll('details.trill-overload').forEach(d => d.open = true);
      const dls = [...document.querySelectorAll('details.trill-overload dl.trill-overload-doc')];
      const ratios = dls.flatMap(dl => [...dl.querySelectorAll(':scope > dd')].map(dd => dd.getBoundingClientRect().width / dl.getBoundingClientRect().width));
      const wide = [...document.querySelectorAll('body *')].filter(e => e.getBoundingClientRect().right > document.documentElement.clientWidth + 0.5)
        .map(e => e.tagName.toLowerCase() + (e.className && typeof e.className === 'string' ? '.' + e.className.split(' ')[0] : ''));
      return { viewport: document.documentElement.clientWidth, lists: dls.length, dds: ratios.length, narrowest: Math.min(...ratios),
        scrollWidth: document.documentElement.scrollWidth, wide: [...new Set(wide)].slice(0, 5) }; })()`, `${where}: measuring detect.html at 375 px`) ?? {};
    if (narrow.viewport > 375 || !narrow.dds || !(narrow.narrowest >= 0.8))
      problems.push(`detect.html at 375 px: the narrowest of ${narrow.dds} descriptions in ${narrow.lists} lists is ${Math.round(100 * narrow.narrowest)} % of its list's width (want at least 80 %; viewport ${narrow.viewport} px)`);
    if (!(narrow.scrollWidth <= narrow.viewport) || narrow.wide?.length)
      problems.push(`detect.html at 375 px: the page is ${narrow.scrollWidth} px wide in a ${narrow.viewport} px viewport; past the right edge: ${narrow.wide?.join(', ')}`);
    for (const e of pageErrors()) problems.push(`detect.html at 375 px: console error: ${e}`);
    await cdp('Emulation.clearDeviceMetricsOverride', {});
    // The first load of the highlighter fails. Only opening an overload may
    // start a load here: the overload opened is the last on the page, whose
    // signature stays below the viewport, with the page at its top, so no
    // signature is ever seen. The check waits for the failed request and its
    // error, then closes the overload and opens it again, which must retry.
    failOnce = hlPath;
    from = served.length;
    await open('operators/sum.html', 'sum.html, highlighter failing once');
    const lastBlock = "[...document.querySelectorAll('details.trill-overload')].at(-1)";
    const openLast = `(() => { scrollTo({ left: 0, top: 0, behavior: 'instant' }); const d = ${lastBlock}; d.open = true;
      const shown = [...d.querySelectorAll('pre')].map(p => p.getBoundingClientRect()).filter(r => r.height > 0);
      return { y: scrollY, shown: shown.length, top: Math.min(...shown.map(r => r.top)), height: innerHeight }; })()`;
    const firstOpen = await mustEvaluate(openLast, `${where}: opening sum.html's last overload`) ?? {};
    if (!(firstOpen.y === 0 && firstOpen.shown === 1 && firstOpen.top > firstOpen.height))
      problems.push(`sum.html: the last overload's signature is not below the viewport (${firstOpen.shown} shown, top ${firstOpen.top}, viewport ${firstOpen.height}), so the retry check could pass by scrolling`);
    const failErrors = [];
    for (let i = 0; i < 100 && !(fetched(from) && failErrors.some(e => e.includes(highlighter))); i++) {
      await sleep(100);
      failErrors.push(...pageErrors());
    }
    const failed = await mustEvaluate(signatures, `${where}: reading sum.html after a failed load`) ?? {};
    if (fetched(from) !== 1 || failOnce) problems.push(`sum.html: opening the last overload asked the server for the highlighter ${fetched(from)} times, not once (and failed)`);
    if (failed.code !== n || failed.held || failed.coloured) problems.push(`sum.html, the highlighter failing: ${failed.code} signatures in code elements, ${failed.held} held back, ${failed.coloured} coloured; want ${n}, 0, 0`);
    if (!failErrors.some(e => e.includes(highlighter))) problems.push(`sum.html: the failed load of ${highlighter} raised no error naming it`);
    for (const e of failErrors.filter(e => !e.includes(highlighter))) problems.push(`sum.html, highlighter failing: console error: ${e}`);
    await mustEvaluate(`(() => { ${lastBlock}.open = false; })()`, `${where}: closing the last overload`);
    await sleep(300);
    const reopened = await mustEvaluate(openLast, `${where}: opening the last overload again`) ?? {};
    if (!(reopened.y === 0 && reopened.top > reopened.height)) problems.push(`sum.html: on reopening, the last overload's signature is not below the viewport`);
    await settle(`(${signatures}).coloured === ${n}`);
    const retried = await mustEvaluate(signatures, `${where}: reading sum.html after the retry`) ?? {};
    if (retried.coloured !== n) problems.push(`sum.html: after the failed load, opening an overload again coloured ${retried.coloured} of ${n} signatures`);
    if (fetched(from) !== 2 || failOnce) problems.push(`sum.html: the server was asked for the highlighter ${fetched(from)} times (want 2: the failure, then the retry)`);
    failOnce = null;
    for (const e of pageErrors()) problems.push(`sum.html, after the retry: console error: ${e}`);
    // DocFX's PDF build.
    const agent = await mustEvaluate('navigator.userAgent', `${where}: reading the user agent`);
    await cdp('Emulation.setUserAgentOverride', { userAgent: `${agent} docfx/pdf` });
    from = served.length;
    await open('operators/sum.html', 'sum.html, as DocFX\'s PDF build');
    await settle(`(${signatures}).coloured === ${n}`);
    const pdf = await mustEvaluate(signatures, `${where}: reading sum.html as the PDF build`) ?? {};
    if (pdf.held || pdf.coloured !== n || fetched(from) !== 1) problems.push(`sum.html as DocFX's PDF build: ${pdf.held} held back, ${pdf.coloured} of ${n} coloured, highlighter fetched ${fetched(from)} times; want 0, all, once`);
    await cdp('Emulation.setUserAgentOverride', { userAgent: agent });
    scenarioEnd(where, problems, `every operator page has its generated section; parsed, each page shows the generated overload ids in order, none inside another, each with one tab group whose C# and F# tabs control their own panels, each panel holding the generated signature; sum.html loads the highlighter only when an overload opens, then colours each of its ${n} signatures; printing first puts them back plain; on a fresh sum.html all ${n} signatures have a copy control like the template's, and the first C# and the first F# control each copy their signature; with the pointer away, Tab from the F# tab reaches its shown control, a button with a name, and Enter copies the signature while the control keeps focus; on a touch screen the control shows without hover or focus; a second copy while the tick shows copies again and restarts the tick; publish.html, which the template highlights, starts with ?tabs=%22 (the quote dropped) and gives its signatures named buttons that keep focus while they tick; where.html colours its signatures when scrolled to; after a failed load from opening an overload out of sight, reopening it loads the highlighter again and colours every signature; links open their overload; F# and C# carry between pages, chosen by click or keyboard (arrows wrap, Home and End select the first and last tabs, Home on the first and End on the last leave the scroll position alone, Alt, Ctrl, Meta and Shift with an arrow, Home or End are not prevented and change nothing, and Tab and Shift+Tab leave the tab list); with storage refusing the tab key, tabs still switch; at 375 px, detect.html's descriptions keep at least 80 % of their list's width and nothing overflows sideways`);
  }

  // With the API reference in the index, a search for an operator's name
  // (the first word of its page's title) must list its operator pages on the
  // first page of results, above any API page. "Where" is the exception: it
  // is on the search's list of English stop words, which the index leaves
  // out, so a search for it finds nothing at all. For Where the check
  // requires the name to belong to operators/where.html alone, DocFX's own
  // no-results message, and no result entry, shown or hidden; should Where
  // find anything, this fails, and Where must join the others.
  {
    const where = 'search ranking';
    const problems = [];
    const stopWords = { Where: [`${base}/operators/where.html`] };
    const names = new Map();
    for (const f of (await readdir(join(root, 'operators'))).filter(f => f.endsWith('.html') && f !== 'toc.html')) {
      const title = (await readFile(join(root, 'operators', f), 'utf8')).match(/<h1[^>]*>([^<]+)<\/h1>/)?.[1]?.trim();
      if (!title) { problems.push(`operators/${f}: no title found`); continue; }
      const name = title.split(' ')[0];
      names.set(name, [...(names.get(name) ?? []), `${base}/operators/${f}`]);
    }
    for (const [name, pages] of Object.entries(stopWords))
      if (JSON.stringify(names.get(name)) !== JSON.stringify(pages)) problems.push(`"${name}" names ${JSON.stringify(names.get(name) ?? [])}, not ${JSON.stringify(pages)}`);
    const { problems: opening } = await openFresh('equality.html', where);
    problems.push(...opening);
    await click(box);
    if (!await settle('window.docfx?.searchReady === true')) problems.push(`${where}: search was not ready within 10 seconds`);
    const heading = "(document.querySelector('#search-results .search-list')?.textContent ?? '')";
    for (const [name, pages] of names) {
      await mustEvaluate(`(() => { const b = ${box}; b.value = ${JSON.stringify(name)}; b.dispatchEvent(new Event('input')); return true; })()`,
        `${where}: searching for "${name}"`);
      // DocFX heads the results with the query in quotes. Until that heading
      // arrives, the results on the page are the previous query's.
      if (!await settle(`${heading}.includes(${JSON.stringify(`"${name}"`)})`)) {
        problems.push(`"${name}": the results for it did not arrive within 10 seconds (the heading reads "${await evaluate(heading)}")`);
        continue;
      }
      const results = (await mustEvaluate(boxState, `${where}: reading the results for "${name}"`))?.results ?? [];
      const said = await mustEvaluate(heading, `${where}: reading the heading for "${name}"`) ?? '';
      if (name in stopWords) {
        const none = await mustEvaluate(`(() => { const m = document.querySelector('meta[name="loc:searchNoResults"]')?.content;
          return { want: m?.replace('{query}', ${JSON.stringify(name)}) ?? null, entries: document.querySelectorAll('#search-results .sr-item').length }; })()`,
          `${where}: reading the no-results message`) ?? {};
        if (!none.want || said.trim() !== none.want || none.entries !== 0)
          problems.push(`"${name}": expected DocFX's message "${none.want}" and no result entries (a stop word), got "${said}" and ${none.entries} entries`);
        continue;
      }
      const firstApi = results.findIndex(u => u.startsWith(`${base}/api/`));
      for (const p of pages) {
        const at = results.indexOf(p);
        if (at < 0) problems.push(`"${name}": the first page of results does not list ${p} ("${said}": ${results.join(' ')})`);
        else if (firstApi >= 0 && firstApi < at) problems.push(`"${name}": ${results[firstApi]} is listed above ${p}`);
      }
    }
    if (names.size < 40) problems.push(`only ${names.size} operator names found`);
    scenarioEnd(where, problems, `each of ${names.size - Object.keys(stopWords).length} operator names lists its operator pages above any API page; "Where" finds nothing, as before`);
  }

  // A drag that moves output past the inputs' 0..16 range must widen the axis,
  // not clip: move the last one-tick input of the tumbling window to the end.
  await visitLive('operators/tumbling-window.html');
  // Input marbles carry a <title>; legend swatches do not. The last one is the event at 9.
  // Moving it 5 ticks (9 to 14) takes its output past 16. The axis must stay
  // frozen during the drag, so the circle is still under the pointer just
  // before release, and the event must land exactly 5 ticks on.
  const lastMarble = "[...document.querySelectorAll('.trill-marbles g.ev')].filter(g => g.querySelector('title') && g.querySelector('circle')).at(-1)";
  await drag(lastMarble, 5, async (pointerX, tick) => {
    const cx = await evaluate(`(() => { const r = (${lastMarble}).querySelector('circle').getBoundingClientRect(); return r.left + r.width / 2; })()`);
    if (!(Math.abs(cx - pointerX) < tick / 2)) fail(`tumbling-window: during the drag the circle is ${(cx - pointerX).toFixed(1)} px from the pointer (axis rescaled mid-drag?)`);
    else console.log('ok   tumbling-window: the dragged circle stays under the pointer');
  });
  const movedTo = await evaluate("JSON.parse(document.querySelector('.trill-marbles').dataset.inputs)[0].map(e => e.start).at(-1)");
  if (movedTo !== 14) fail(`tumbling-window: a 5-tick drag of the event at 9 landed at ${movedTo}, not 14`);
  else console.log('ok   tumbling-window: a 5-tick drag lands 5 ticks on');
  await scenarioErrors('tumbling-window drag');
  const maxEnd = await evaluate("Math.max(...JSON.parse(document.querySelector('.trill-marbles').dataset.output).map(e => e.end ?? 0))");
  if (!(maxEnd > 16)) fail(`tumbling-window drag did not move output past 16 (max end ${maxEnd}), so the geometry check below proves nothing`);
  const wide = await geometryProblems();
  for (const c of wide) fail(`tumbling-window after drag: ${c}`);
  if (!wide.length) console.log('ok   tumbling-window: output past the input range stays on screen');

  // A short output at the right edge puts its label after the bar; the axis
  // must widen for the label too. Shorten LeftOuterJoin's a:3 [6,8) to one
  // tick, then move it to [15,16): its output a:3+none [15,16) has a label
  // wider than its bar.
  await visitLive('operators/left-outer-join.html');
  const a3 = "[...document.querySelectorAll('.trill-marbles g.ev')].find(g => g.querySelector('title')?.textContent.startsWith('[6, 8)  a:3'))";
  await drag(`${a3}.querySelector('.grip')`, -1);
  await drag("[...document.querySelectorAll('.trill-marbles g.ev')].find(g => g.querySelector('title')?.textContent.startsWith('[6, 7)  a:3')).querySelector('.fill')", 9);
  const placed = await evaluate("JSON.parse(document.querySelector('.trill-marbles').dataset.output).some(e => e.start === 15 && e.end === 16 && e.label === '3+none')");
  if (!placed) fail('left-outer-join drag did not produce a:3+none [15,16), so the label check below proves nothing');
  await scenarioErrors('left-outer-join drag');
  const edge = await geometryProblems();
  for (const c of edge) fail(`left-outer-join after drag: ${c}`);
  if (placed && !edge.length) console.log('ok   left-outer-join: a label after a short bar at the right edge stays on screen');

  // The check-only page holds two diagrams. Widening one diagram's axis must
  // not change another's drag scale: widen Tumbling's axis, then a 3-tick drag
  // of Join's first input must move it from [1,5) to [4,8).
  await visitLive('check/two-diagrams.html');
  const onPage = id => `document.querySelector('.trill-marbles[data-op=${id}]')`;
  await drag(`[...${onPage('tumbling-window')}.querySelectorAll('g.ev')].filter(g => g.querySelector('title') && g.querySelector('circle')).at(-1)`, 5);
  // Without this precondition the scenario proves nothing: Join's drag can
  // only be skewed if Tumbling's axis really widened first.
  const tumblingAxis = await evaluate(`Number(${onPage('tumbling-window')}.querySelector('svg').dataset.axisEnd)`);
  if (tumblingAxis !== 20) fail(`two-diagram page: the Tumbling drag did not widen its axis to 20 (got ${tumblingAxis}), so the Join check below proves nothing`);
  await drag(`${onPage('join')}.querySelector('.ev .fill')`, 3, async (pointerX, tick) => {
    // The press was 10 px into the bar, so the bar's left edge should now sit 10 px left of the pointer.
    // Find a:1 by its label: lanes re-sort by start time, so it is no longer the first bar.
    const left = await evaluate(`[...${onPage('join')}.querySelectorAll('g.ev')].find(g => g.querySelector('title')?.textContent.includes('  a:1  ')).querySelector('.fill').getBoundingClientRect().left`);
    if (!(Math.abs(left + 10 - pointerX) < tick / 2)) fail(`two-diagram page: during the Join drag its bar is ${(left + 10 - pointerX).toFixed(1)} px from the pointer`);
  });
  const joinFirst = await evaluate(`JSON.parse(${onPage('join')}.dataset.inputs)[0][0]`);
  if (joinFirst?.start !== 4 || joinFirst?.end !== 8)
    fail(`two-diagram page: after Tumbling's axis widened, a 3-tick drag of Join's first input gave [${joinFirst?.start},${joinFirst?.end}), not [4,8)`);
  else console.log('ok   two-diagram page: one diagram\'s axis does not change another\'s drag');
  await scenarioErrors('two-diagram page drags');

  await visitLive('operators/join.html');
  await shot('join');
  const before = await evaluate("document.querySelector('.trill-marbles').dataset.output");
  await drag("document.querySelector('.trill-marbles .ev .fill')", 3);
  if (before === await evaluate("document.querySelector('.trill-marbles').dataset.output")) fail('join: dragging an input did not change the output');
  else console.log('ok   join: drag recomputed the output');
  await scenarioErrors('join drag');
  await shot('join-after-drag');
  await cdp('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-color-scheme', value: 'dark' }] });
  await visitLive('operators/left-outer-join.html');
  await shot('left-outer-join-dark');
  for (const e of pageErrors()) fail(`operators/left-outer-join.html (dark): console error: ${e}`);

  // The diagrams' palette must follow the site's theme, whatever the OS
  // prefers. With the OS preference emulated light and then dark, each theme
  // is chosen as a reader chooses it, with real clicks in the template's theme
  // menu in the top bar: light, dark, and auto, which follows the OS. The
  // diagram's colours must then be the palette of that theme (for auto, the
  // OS's), both at once and after a reload, which applies the stored choice as
  // the page loads. The template also sets data-bs-theme on <html> to the
  // theme shown, which the stylesheet keys on; that is required too, so a
  // template that stops doing it fails here. Last, with the attribute removed
  // (the stylesheet used where no theme is set), the OS preference decides.
  const palettes = { light: { surface: '#fcfcfb', ink: '#0b0b0b' }, dark: { surface: '#1a1a19', ink: '#f0efec' } };
  const rgb = hex => `rgb(${[1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16)).join(', ')})`;
  const colours = `(() => { const d = document.querySelector('.trill-marbles'); if (!d) return null;
    const s = getComputedStyle(d);
    return { theme: document.documentElement.getAttribute('data-bs-theme'), stored: localStorage.getItem('theme'),
      surface: s.getPropertyValue('--surface').trim(), ink: s.getPropertyValue('--ink').trim(),
      background: s.backgroundColor, color: s.color }; })()`;
  const paletteProblems = [];
  // want: the palette expected; theme: the data-bs-theme expected (null for none); stored: the stored choice expected.
  const judge = (label, want, theme, stored, got) => {
    if (!got) { paletteProblems.push(`${label}: no diagram on the page`); return; }
    const p = palettes[want];
    const wrong = [
      ...(got.theme === theme ? [] : [`data-bs-theme is ${got.theme}, not ${theme}`]),
      ...(got.stored === stored ? [] : [`the stored choice is ${got.stored}, not ${stored}`]),
      ...(got.surface === p.surface && got.ink === p.ink && got.background === rgb(p.surface) && got.color === rgb(p.ink) ? []
        : [`the diagram has --surface ${got.surface}, --ink ${got.ink}, background ${got.background}, colour ${got.color}, not the ${want} palette`]),
    ];
    if (wrong.length) paletteProblems.push(`${label}: ${wrong.join('; ')}`);
  };
  const themeMenu = "document.querySelector('#navbar form.icons .dropdown > [data-bs-toggle=dropdown]')";
  // The menu's entries are told apart by their icons: sun, moon and half circle.
  const themeIcon = choice => `document.querySelector('#navbar form.icons .dropdown-item > i.bi-${{ light: 'sun', dark: 'moon', auto: 'circle-half' }[choice]}')`;
  for (const os of ['light', 'dark']) {
    await cdp('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-color-scheme', value: os }] });
    for (const choice of ['light', 'dark', 'auto']) {
      const want = choice === 'auto' ? os : choice;
      await visit('operators/join.html');
      await settle(`!!${themeMenu}`);
      if (!await evaluate(`!!${themeMenu} && !!${themeIcon(choice)}`)) {
        paletteProblems.push(`theme ${choice}, OS ${os}: the top bar has no theme menu with that choice`);
        continue;
      }
      await click(themeMenu);
      await click(`${themeIcon(choice)}.parentElement`);
      judge(`theme ${choice} picked in the menu, OS ${os}`, want, want, choice, await evaluate(colours));
      await visit('operators/join.html');
      judge(`theme ${choice} after a reload, OS ${os}`, want, want, choice, await evaluate(colours));
    }
    await evaluate("document.documentElement.removeAttribute('data-bs-theme')");
    judge(`no theme set, OS ${os}`, os, null, 'auto', await evaluate(colours));
  }
  await evaluate("localStorage.removeItem('theme')");
  for (const p of paletteProblems) fail(`palette: ${p}`);
  if (!paletteProblems.length)
    console.log('ok   palette: the diagrams follow the theme picked (light, dark, auto), also after a reload, with the OS light and dark; with no theme set, the OS decides');
} finally {
  clearTimeout(watchdog); ws.close(); chrome.kill(); server.close();
}
console.log(failures ? `${failures} check(s) failed` : 'all checks passed');
process.exit(failures ? 1 : 0);
