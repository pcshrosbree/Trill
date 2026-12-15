// Browser check of the built site: every URL in urls.txt is served (an
// article, one of the two redirects, or the contents page toc.html), the
// menus link to every article, the 404 page works at a nested address, every
// diagram goes live with no
// console error (a live output that differs from catalog.json is reported as
// one), the index page lists the catalogue's operators, a real pointer drag
// on the Join page changes its output, and the diagrams' palette follows the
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
const server = createServer(async (req, res) => {
  const path = fileFor(new URL(req.url, 'http://x').pathname);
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
const chrome = spawn(chromeBin, ['--headless=new', `--remote-debugging-port=${port}`, '--no-first-run',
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
ws.addEventListener('message', m => {
  const msg = JSON.parse(m.data);
  if (msg.id && waiting.has(msg.id)) { waiting.get(msg.id)(msg); waiting.delete(msg.id); }
  // Every response and failed load since the last visit, for the 404 check.
  // Each is tagged with the loader (the navigation) that made it.
  if (msg.method === 'Network.requestWillBeSent')
    requestUrls.set(msg.params.requestId, { url: msg.params.request.url, loader: msg.params.loaderId });
  if (msg.method === 'Network.responseReceived')
    requests.push({ url: msg.params.response.url, type: msg.params.type, status: msg.params.response.status, loader: msg.params.loaderId });
  if (msg.method === 'Network.loadingFailed') {
    const sent = requestUrls.get(msg.params.requestId);
    requests.push({ url: sent?.url ?? msg.params.requestId, type: msg.params.type, status: msg.params.errorText, loader: sent?.loader });
  }
  if (msg.method === 'Runtime.exceptionThrown') errors.push(msg.params.exceptionDetails.exception?.description ?? 'exception');
  if (msg.method === 'Runtime.consoleAPICalled' && msg.params.type === 'error')
    errors.push(msg.params.args.map(a => a.value ?? a.description).join(' '));
});
const cdp = (method, params = {}) => new Promise(r => { const i = ++id; waiting.set(i, r); ws.send(JSON.stringify({ id: i, method, params })); });
const evaluate = async expr => (await cdp('Runtime.evaluate', { expression: expr, returnByValue: true })).result?.result?.value;
async function shot(name) {
  if (!shotDir) return;
  await mkdir(shotDir, { recursive: true });
  const { width, height } = (await cdp('Page.getLayoutMetrics')).result.cssContentSize;
  const r = await cdp('Page.captureScreenshot', { format: 'png', captureBeyondViewport: true, clip: { x: 0, y: 0, width, height, scale: 1 } });
  await writeFile(join(shotDir, `${name}.png`), Buffer.from(r.result.data, 'base64'));
}
async function visit(path) {
  errors = []; requests = [];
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
  for (const e of errors) fail(`${name}: console error: ${e}`);
  const states = await evaluate("[...document.querySelectorAll('.trill-marbles')].map(d => d.dataset.ready)") ?? [];
  if (!states.length || states.some(s => s !== 'live')) fail(`${name}: not every diagram is still live (${states.join(', ')})`);
}

let failures = 0;
const fail = msg => { failures++; console.log(`FAIL ${msg}`); };
try {
  await cdp('Runtime.enable'); await cdp('Page.enable'); await cdp('Network.enable');
  await cdp('Network.setCacheDisabled', { cacheDisabled: true });

  // Every URL in urls.txt (beside this script) must still be served: links in
  // the README, in issues and elsewhere point at them. Add to the list; never
  // remove from it.
  const urls = (await readFile(new URL('urls.txt', import.meta.url), 'utf8')).split('\n').map(u => u.trim()).filter(Boolean);
  // Each must serve an article, except the two old URLs, which must redirect
  // where they say, and DocFX's contents page for the top bar (toc.html,
  // mdBook's contents page before). No other URL may redirect: that would turn
  // an article into a pointer to another page.
  // Each body is parsed by the browser's own HTML parser (DOMParser), so a
  // refresh or an article is found however its markup is spelled, and an
  // article inside a comment does not count.
  const redirects = new Map([['index.html', 'introduction.html'], ['print.html', 'index.html']]);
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
  if (!gone.length && !wrong.length) console.log(`ok   all ${urls.length} URLs in urls.txt are served; only ${[...redirects.keys()].join(' and ')} redirect, as they should`);
  // Parsing cannot show that Chrome follows a refresh (one inside <noscript>
  // is inert while scripts run), so Chrome opens each redirect and must arrive
  // at the introduction within 3 seconds: index.html directly, print.html by
  // way of index.html.
  for (const u of redirects.keys()) {
    const end = `${base}/introduction.html`;
    // The 3 seconds run from just before the navigation, on the monotonic clock.
    const deadline = performance.now() + 3000;
    await cdp('Page.navigate', { url: `${base}/${u}` });
    let at = '';
    let seenAt = Infinity;
    while (at !== end && performance.now() < deadline) {
      await sleep(100);
      at = await evaluate('location.href') ?? '';
      if (at === end) seenAt = performance.now();
    }
    // The arrival counts only if it was seen before the deadline.
    if (at !== end || seenAt > deadline) fail(`${u}: Chrome is at ${at || 'nothing'} 3 seconds after opening it, not ${end}`);
    else console.log(`ok   ${u}: Chrome arrives at introduction.html`);
  }
  // The check-only page is removed before publishing, and the 404 page is no
  // search result: the search index must list neither.
  const indexed = Object.entries(JSON.parse(await readFile(join(root, 'index.json'), 'utf8'))).flatMap(([key, doc]) => [key, doc.href]);
  const unwanted = indexed.filter(h => h.startsWith('check/') || h === '404.html');
  if (!indexed.includes('introduction.html')) fail('the search index does not list the introduction, so the next check proves nothing');
  else if (unwanted.length) fail(`the search index lists ${[...new Set(unwanted)].join(', ')}`);
  else console.log('ok   the search index lists neither the check-only page nor the 404 page');

  // Every operator page; operators/toc.html is DocFX's contents page for the operators' sidebar, not an operator.
  const pages = ['introduction.html', ...(await readdir(join(root, 'operators'))).filter(f => f.endsWith('.html') && f !== 'toc.html').map(f => `operators/${f}`)];
  for (const page of pages) {
    const { total, live } = await visit(page);
    if (!total || live !== total) fail(`${page}: ${live ?? 0} of ${total ?? 0} diagrams went live`);
    for (const e of errors) fail(`${page}: console error: ${e}`);
    const clipped = await geometryProblems();
    for (const c of clipped) fail(`${page}: ${c}`);
    if (total && live === total && !errors.length && !clipped.length) console.log(`ok   ${page}`);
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
  await cdp('Page.navigate', { url: `${base}/operators.html` });
  for (let i = 0; i < 100 && await evaluate("document.readyState") !== 'complete'; i++) await sleep(100);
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
  // the introduction, and the search box is enabled, which the template does
  // once the search index has loaded.
  // The template's menu toggles link to "#" (this page), so only page links are compared.
  const topBar = "[...document.querySelectorAll('#navbar a[href]')].filter(a => !a.getAttribute('href').startsWith('#')).map(a => a.href).sort().join(' ')";
  const settle = async ready => { for (let i = 0; i < 100 && !await evaluate(ready); i++) await sleep(100); };
  const navReady = `document.readyState === 'complete' && document.querySelectorAll('#navbar a[href]').length > 0
    && !document.querySelector('#search-query')?.disabled`;
  errors = []; requests = [];
  await cdp('Page.navigate', { url: `${base}/introduction.html` });
  await settle(navReady);
  const introBar = await evaluate(topBar);
  errors = []; requests = [];
  const loader404 = (await cdp('Page.navigate', { url: `${base}/operators/missing.html` })).result?.loaderId;
  await settle(navReady);
  // Only this navigation's requests count: a request the previous page left
  // unfinished may fail after the navigation and must not be blamed on this page.
  const own = requests.filter(r => r.loader === loader404);
  const missing = {
    heading: await evaluate("document.querySelector('article h1')?.textContent.trim()"),
    sheets: await evaluate("[...document.styleSheets].map(s => { try { return s.cssRules.length; } catch { return 0; } })") ?? [],
    bar: await evaluate(topBar),
    search: await evaluate("document.querySelector('#search-query')?.disabled === false"),
  };
  const page = own.find(r => r.type === 'Document');
  const failed = own.filter(r => r !== page && r.status !== 200).map(r => `${r.url} (${r.status})`);
  if (own.length < 3) failed.push(`only ${own.length} requests were tied to the page, so this check proves little`);
  const problems404 = [
    ...(base404 === prefix ? [] : [`its base is ${base404 ?? 'missing'}, not ${prefix}`]),
    ...(page?.status === 404 ? [] : [`the page was answered with ${page?.status}, not 404`]),
    ...(missing.heading === 'Document not found (404)' ? [] : [`the heading is "${missing.heading}"`]),
    ...failed.map(f => `request failed: ${f}`),
    ...(missing.sheets.length >= 2 && missing.sheets.every(n => n > 0) ? [] : [`stylesheet rules ${JSON.stringify(missing.sheets)}`]),
    ...(introBar && missing.bar === introBar ? [] : [`top bar "${missing.bar}", on the introduction "${introBar}"`]),
    ...(missing.search ? [] : ['the search box is still disabled']),
    ...errors.map(e => `console error: ${e}`),
  ];
  for (const p of problems404) fail(`404 page at operators/missing.html: ${p}`);
  if (!problems404.length) console.log('ok   404 page at operators/missing.html: styles, top bar and search load');

  // The navigation readers get is drawn by the template's script; each menu is
  // checked on its own, as drawn. The top bar on the introduction must link to
  // exactly the articles outside operators/ (operators.html among them), and
  // the sidebar on the page its Operators link opens must link to exactly
  // operators.html and every operator page. Links are compared as full URLs,
  // so a link off the site is caught, and each needs a label that is not blank.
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
  const wantBar = articles.filter(u => !u.startsWith('operators/')).map(u => `${base}/${u}`);
  const wantSide = articles.filter(u => u === 'operators.html' || u.startsWith('operators/')).map(u => `${base}/${u}`);
  // A reader must also be able to reach the links: each of the top bar's
  // menus is opened with a real click, and every top-bar link must be visible
  // either at once or in a menu so opened. The Operators link is clicked, not
  // navigated to. The sidebar is checked both on operators.html and on an
  // operator page one folder down (where.html), and on each the link to the
  // page itself must be visible.
  // A link counts as visible only if some of it shows once it is scrolled into
  // view: its box, cut down to the viewport and to every ancestor that clips
  // its overflow (such as a collapsed list with max-height 0 and overflow
  // hidden), must keep some area. (A hit test is not used: it skips an element
  // with pointer-events: none, as the template's link to the current page is,
  // and misses a link whose text wraps.)
  const shown = `a => {
    if (!a.checkVisibility({ checkOpacity: true, visibilityProperty: true })) return false;
    a.scrollIntoView({ block: 'center', inline: 'nearest' });
    const r = a.getBoundingClientRect();
    let l = Math.max(r.left, 0), t = Math.max(r.top, 0), rt = Math.min(r.right, innerWidth), b = Math.min(r.bottom, innerHeight);
    for (let p = a.parentElement; p && p !== document.documentElement; p = p.parentElement) {
      const s = getComputedStyle(p);
      if (s.overflowX === 'visible' && s.overflowY === 'visible') continue;
      const q = p.getBoundingClientRect();
      l = Math.max(l, q.left); t = Math.max(t, q.top); rt = Math.min(rt, q.right); b = Math.min(b, q.bottom);
    }
    return rt - l > 0 && b - t > 0;
  }`;
  const visibleLinks = sel => evaluate(`[...document.querySelectorAll('${sel}')].filter(${shown}).map(a => a.href)`);
  async function click(expr) {
    await evaluate(`(${expr}).scrollIntoView({ block: 'center' })`);
    await sleep(150);
    const p = await evaluate(`(() => { const r = (${expr}).getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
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
    a.scrollIntoView({ block: 'center', inline: 'nearest' });
    const r = a.getBoundingClientRect();
    const h = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
    const name = h ? h.localName + (h.id ? '#' + h.id : '') + (typeof h.className === 'string' && h.className ? '.' + h.className.trim().replace(/ +/g, '.') : '') : 'nothing';
    return 'rect ' + [r.left, r.top, r.width, r.height].map(Math.round).join(',') + ' in ' + innerWidth + 'x' + innerHeight
      + ', ' + a.getClientRects().length + ' line box(es); the hit test lands on <' + name + '> "' + (h?.textContent ?? '').trim().slice(0, 40) + '"';
  })()`);
  const sidebar = async (page, expandAll) => {
    await settle(`document.readyState === 'complete' && document.querySelectorAll('#toc a[href]').length > 0`);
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
  errors = []; requests = [];
  await cdp('Page.navigate', { url: `${base}/introduction.html` });
  await settle(navReady);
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
  const operatorsLink = `[...document.querySelectorAll('#navbar a[href]')].find(a => a.href === '${base}/operators.html')`;
  if (await evaluate(`!!${operatorsLink}`)) {
    await click(operatorsLink);
    await settle(`location.href === '${base}/operators.html'`);
    const at = await evaluate('location.href');
    if (at !== `${base}/operators.html`) navProblems.push(`clicking the top bar's Operators link leads to ${at}`);
    else navProblems.push(...await sidebar('operators.html', true));
  } else navProblems.push('the top bar has no Operators link to click');
  await cdp('Page.navigate', { url: `${base}/operators/where.html` });
  navProblems.push(...await sidebar('operators/where.html'));
  for (const p of navProblems) fail(`navigation: ${p}`);
  if (!navProblems.length)
    console.log(`ok   navigation: the top bar shows its ${wantBar.length} pages; clicking Operators opens the sidebar of all ${wantSide.length}, on operators.html and on where.html`);

  // A drag that moves output past the inputs' 0..16 range must widen the axis,
  // not clip: move the last one-tick input of the tumbling window to the end.
  await visit('operators/tumbling-window.html');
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
  await visit('operators/left-outer-join.html');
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
  await visit('check/two-diagrams.html');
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

  await visit('operators/join.html');
  await shot('join');
  const before = await evaluate("document.querySelector('.trill-marbles').dataset.output");
  await drag("document.querySelector('.trill-marbles .ev .fill')", 3);
  if (before === await evaluate("document.querySelector('.trill-marbles').dataset.output")) fail('join: dragging an input did not change the output');
  else console.log('ok   join: drag recomputed the output');
  await scenarioErrors('join drag');
  await shot('join-after-drag');
  await cdp('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-color-scheme', value: 'dark' }] });
  await visit('operators/left-outer-join.html');
  await shot('left-outer-join-dark');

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
