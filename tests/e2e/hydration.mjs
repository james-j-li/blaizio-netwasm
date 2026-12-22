// Every prerendered page of the website (site/), hydrated as a visitor would see it: at desktop size and on a
// Pixel 7. The publish writes each listed route's first screen into its own .html (NetWasmUIPrerender) and the
// app adopts that markup when it starts (NetWasmUIHydrate). Where the client's first render differs, NetWasm.UI
// throws the differing nodes away and builds them again ("N prerendered or server-rendered node(s) did not
// match the client render and were replaced"): wasted work and, often, a visible jump. The rule that keeps the
// two equal is the library's: the first render reads nothing from the page, the clock, the viewport or storage,
// and the real value is applied on mount. This check fails when a page
//   - replaces more nodes than its entry in ALLOWED below (default 0),
//   - throws (a page error) or logs a console error,
//   - is wider than the screen,
//   - is a prerendered timeline page (TIMELINES below) whose HTML has no bars, or whose bars hydration did not keep, or
//     none of whose bars is in the timeline's visible box before the app starts, or whose bars in view then are not in
//     view after the start, where they were (MOVE_PX).
// Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/hydration.mjs artifacts/site [screenshots-dir] [desktop|phone]
// HYDRATION_ROUTES=/grid,/plot checks only those pages. HYDRATION_SHIFT_DAYS=n moves the visitor's clock n days past the build, to see what a stale snapshot costs.
import { createServer } from 'node:http';
import { readFile, readdir, stat } from 'node:fs/promises';
import { extname, join, relative } from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium, devices } = require('playwright');
const root = process.argv[2] ?? 'artifacts/site';
const only = process.argv[4];
const shiftDays = Number(process.env.HYDRATION_SHIFT_DAYS ?? 0);

// Pages whose first render cannot equal the build's, each with how many nodes it may replace and why. Keep an
// entry as small as the page allows: a new difference elsewhere on the same page should still fail.
// Each is { count, why }, count a number for both sizes or { desktop, phone } when they differ.
// None today. What does differ between the build and a visit is text, which hydration patches in place without
// replacing a node: the plot's live data (/plot), the grid's generated rows (/grid). The scheduler pages' demo
// schedules are built around the build's day, so a later day differs in nodes too (a "Tomorrow" section, "Starts
// in 2 days"): this check visits on the build's day, and pages.yml rebuilds the site every morning.
const ALLOWED = {
};
// The prerendered timelines (TimelineOptions.InitialViewport, scheduler 0.9.3): each of these pages' HTML has the
// timeline's bars, and hydration keeps every one of them (the same elements, not rebuilt). Any other page whose HTML
// has a timeline with an initial viewport (data-initial) is held to the same.
const TIMELINES = ['/scheduler', '/scheduler/event-dialog', '/scheduler/showcase', '/scheduler/my', '/scheduler/assistant', '/examples/dashboard'];
// How far a bar in view may move when the app starts (rounding of the opening offset against the real scroll).
const MOVE_PX = 2;
const allowed = (route, mode) => {
  const a = ALLOWED[route];
  return a === undefined ? 0 : typeof a.count === 'number' ? a.count : (a.count?.[mode] ?? 0);
};

const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml', '.txt': 'text/plain', '.png': 'image/png', '.woff2': 'font/woff2' };
const exists = async (p) => { try { return (await stat(p)).isFile(); } catch { return false; } };
const server = createServer(async (req, res) => {
  let path = decodeURIComponent(new URL(req.url, 'http://x').pathname);
  if (path.endsWith('/')) path += 'index.html';
  let file = join(root, path);
  if (!(await exists(file)) && !extname(path) && (await exists(file + '.html'))) file += '.html';
  if (!(await exists(file))) {
    if (extname(path)) { res.writeHead(404).end(); return; }
    file = join(root, '404.html');
  }
  // Cached as Pages caches (10 minutes), so the one browser context downloads the Wasm once, not per page.
  res.writeHead(200, { 'content-type': types[extname(file)] ?? 'application/octet-stream', 'cache-control': 'max-age=600' }).end(await readFile(file));
}).listen(0);
const base = `http://127.0.0.1:${server.address().port}`;

// The prerendered routes: every .html the publish wrote (components/button.html is /components/button), but not
// 404.html (the bare shell) and nothing under the app's own folders.
const routes = [];
const walk = async (dir) => {
  for (const e of await readdir(dir, { withFileTypes: true })) {
    const f = join(dir, e.name);
    if (e.isDirectory()) { if (!['_content', '_framework', 'browser', 'source', 'img'].includes(e.name)) await walk(f); }
    else if (e.name.endsWith('.html') && f !== join(root, '404.html')) routes.push('/' + relative(root, f).replace(/\.html$/, '').replace(/(^|\/)index$/, ''));
  }
};
await walk(root);
routes.sort();
const picked = process.env.HYDRATION_ROUTES?.split(',');
if (picked) routes.splice(0, routes.length, ...routes.filter((r) => picked.includes(r)));
if (!picked) for (const r of Object.keys(ALLOWED)) if (!routes.includes(r)) console.error(`FAIL ALLOWED names ${r}, which is not a prerendered page: remove the entry`);
if (!picked && Object.keys(ALLOWED).some((r) => !routes.includes(r))) process.exitCode = 1;

// The hydration script, as served, with a note of each node it replaces (where, and what the page had against
// what the client rendered), so a failure says which part of the page differs, and a flag once it has run. If a
// NetWasm.UI update changes the script, the count (from its warning) still works; only the details go.
const describe = `
const __nwPath = (e) => { const p = []; for (let n = e; n && n.nodeType === 1 && p.length < 6; n = n.parentElement) p.unshift(n.localName + (n.id ? '#' + n.id : '') + (n.dataset?.slot ? '{' + n.dataset.slot + '}' : '')); return p.join(' > '); };
const __nwText = (n) => !n ? '(none)' : n.nodeType === 1 ? n.outerHTML.slice(0, 160) : JSON.stringify(n.data.slice(0, 80));
const __nwMiss = (y, x, yc) => (globalThis.__nwuiMisses ??= []).push(__nwPath(y) + '\\n      page:   ' + __nwText(yc) + '\\n      client: ' + __nwText(x));`;
const patch = (js) => describe + js
  .replace(/y\.appendChild\(xc\);(\s*)s\.mismatches\+\+;/, 'y.appendChild(xc);$1s.mismatches++; __nwMiss(y, xc, null);')
  .replace(/y\.replaceChild\(xc, yc\);(\s*)s\.mismatches\+\+;/, 'y.replaceChild(xc, yc);$1s.mismatches++; __nwMiss(y, xc, yc);')
  .replace(/yc\.remove\(\);(\s*)s\.mismatches\+\+;/, 'yc.remove();$1s.mismatches++; __nwMiss(y, null, yc);')
  + `
;(() => { const h = globalThis.__nwuiHydrate; if (!h) return;
  const w = function (...a) { try { return h.apply(this, a); } finally {
    globalThis.__nwuiKept = (globalThis.__nwuiBars ?? []).filter((b) => b.isConnected).length;
    globalThis.__nwuiHydrated = (globalThis.__nwuiHydrated ?? 0) + 1; } };
  Object.assign(w, h); globalThis.__nwuiHydrate = w; })();`;

// The pages built around "today" (the scheduler's demo schedules, a calendar's today) were prerendered on the
// publish's day: the visitor's clock is put back to that day when this runs on a later one (a publish just
// before midnight), so the check sees what a visitor on the build day sees. HYDRATION_SHIFT_DAYS moves it on.
const built = (await stat(join(root, 'index.html'))).mtimeMs;
const day = (ms) => new Date(ms).toDateString();
const offset = (day(built) === day(Date.now()) ? 0 : built - Date.now()) + shiftDays * 864e5;

const browser = await chromium.launch();
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const counts = {};
const bars = {};

for (const mode of only ? [only] : ['desktop', 'phone']) {
  // One context per mode, reused by every page, so the Wasm and the assets load from the cache after the first.
  const context = await browser.newContext(mode === 'phone' ? { ...devices['Pixel 7'] } : { viewport: { width: 1280, height: 800 } });
  await context.route('**/nwui.hydrate.js', async (route) => {
    const r = await route.fetch();
    await route.fulfill({ response: r, body: patch(await r.text()) });
  });
  // The timeline bars the page's HTML has, before the app starts (DOMContentLoaded comes while the Wasm downloads).
  await context.addInitScript(() => {
    // The bars inside a timeline's visible box (right of its names column, under its header), with where they are on
    // screen: before the app starts and after. inset: how far inside the box a bar must reach to count.
    globalThis.__nwuiInView = (inset) => {
      const out = [];
      // An event on two resources has a bar in each row, with the same data-id: told apart by their order.
      const seen = {};
      for (const v of document.querySelectorAll('.tl-viewport')) {
        const r = v.getBoundingClientRect();
        const labels = v.querySelector('.tl-labels')?.getBoundingClientRect();
        const head = v.querySelector('.tl-header')?.getBoundingClientRect();
        const box = { left: Math.max(r.left, labels && labels.width > 0 ? labels.right : r.left), right: r.right, top: Math.max(r.top, head ? head.bottom : r.top), bottom: r.bottom };
        for (const b of v.querySelectorAll('.tl-body .bar')) {
          const id = v.dataset.tl + ':' + b.dataset.id + '#' + (seen[v.dataset.tl + ':' + b.dataset.id] = (seen[v.dataset.tl + ':' + b.dataset.id] ?? 0) + 1);
          const q = b.getBoundingClientRect();
          if (q.width > 0 && q.right > box.left + inset && q.left < box.right - inset && q.bottom > box.top + inset && q.top < box.bottom - inset) out.push({ id, x: q.left, y: q.top - r.top });
        }
      }
      return out;
    };
    document.addEventListener('DOMContentLoaded', () => {
      globalThis.__nwuiBars = [...document.querySelectorAll('.tl-body .bar')];
      globalThis.__nwuiInitial = document.querySelectorAll('.tl-viewport[data-initial]').length;
      // After the stylesheets apply (the opening offset is drawn by CSS), before the app starts.
      requestAnimationFrame(() => { globalThis.__nwuiBefore = globalThis.__nwuiInView(2); globalThis.__nwuiBeforeEdge = globalThis.__nwuiInView(0); });
    });
  });
  if (offset) {
    await context.addInitScript((off) => {
      const RealDate = Date;
      globalThis.Date = class extends RealDate { constructor(...a) { if (a.length === 0) super(RealDate.now() + off); else super(...a); } static now() { return RealDate.now() + off; } };
    }, offset);
  }
  for (const route of routes) {
    const page = await context.newPage();
    const errors = [];
    let replaced = 0;
    page.on('console', (m) => {
      const n = /NetWasm\.UI: (\d+) prerendered or server-rendered node\(s\) did not match/.exec(m.text());
      if (n) replaced += Number(n[1]);
      else if (m.type() === 'error') errors.push(m.text().slice(0, 300));
    });
    page.on('pageerror', (e) => errors.push(`${e.message} ${(e.stack ?? '').split('\n')[1]?.trim() ?? ''}`));
    try {
      await page.goto(base + route);
      await page.waitForFunction(() => globalThis.__nwuiHydrated > 0, null, { timeout: 30000 });
      // Mount comes after the adoption: what it measures and applies (and any error it throws) lands here.
      await page.evaluate(() => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r))));
      await page.waitForTimeout(500);
    } catch (e) {
      errors.push(`did not hydrate: ${e.message.split('\n')[0]}`);
    }
    const misses = await page.evaluate(() => globalThis.__nwuiMisses ?? []).catch(() => []);
    // A bar that only just reaches into the box may fall on either side of the 2 px line when it moves a fraction of a
    // pixel (some days' schedules have one), so a bar is gone, or new, only if the other look has it nowhere in the box.
    const tl = await page.evaluate(() => {
      const before = globalThis.__nwuiBefore ?? [];
      const seen = globalThis.__nwuiInView(2);
      const after = new Map(globalThis.__nwuiInView(0).map((b) => [b.id, b]));
      // Of the bars in view before the start: how many are still in view after, and the furthest one moved.
      const stayed = before.filter((b) => after.has(b.id));
      const moved = Math.max(0, ...stayed.map((b) => Math.max(Math.abs(after.get(b.id).x - b.x), Math.abs(after.get(b.id).y - b.y))));
      const was = new Set((globalThis.__nwuiBeforeEdge ?? []).map((b) => b.id));
      const appeared = seen.filter((b) => !was.has(b.id)).length;
      return { html: globalThis.__nwuiBars?.length ?? 0, kept: globalThis.__nwuiKept ?? 0, initial: globalThis.__nwuiInitial ?? 0, inView: before.length, stayed: stayed.length, after: seen.length, appeared, moved: Math.round(moved) };
    }).catch(() => null);
    if (tl && (TIMELINES.includes(route) || tl.initial > 0)) {
      (bars[route] ??= {})[mode] = tl;
      if (tl.initial === 0) fail(`${mode} ${route}: the prerendered timeline has no initial viewport (data-initial): TimelineOptions.InitialViewport not set or not copied`);
      if (tl.html === 0) fail(`${mode} ${route}: the prerendered timeline has no bars in its HTML`);
      else if (tl.kept !== tl.html) fail(`${mode} ${route}: hydration kept ${tl.kept} of the HTML's ${tl.html} timeline bars`);
      // The HTML opens where the page will be (TimelineViewport.Start): its bars are in the visible box before the app
      // starts, and they are the bars there after, where they were.
      // A phone's narrower box may open on a stretch with nothing in it (a weekend): then it has nothing after the start either.
      if (tl.html > 0 && tl.inView === 0 && (mode === 'desktop' || tl.after > 0)) fail(`${mode} ${route}: none of the HTML's ${tl.html} timeline bars is inside the visible box before the app starts`);
      else if (tl.appeared > 0) fail(`${mode} ${route}: ${tl.appeared} bar(s) came into view when the app started (the HTML opened somewhere else)`);
      else if (tl.stayed < tl.inView) fail(`${mode} ${route}: ${tl.inView - tl.stayed} of the ${tl.inView} bars in view before the app started are out of view after it`);
      else if (tl.moved > MOVE_PX) fail(`${mode} ${route}: a bar in view before the app started moved ${tl.moved} px when it started`);
    }
    const over = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth).catch(() => 0);
    (counts[route] ??= {})[mode] = replaced;
    const max = allowed(route, mode);
    if (replaced > max) fail(`${mode} ${route}: ${replaced} replaced node(s), ${max} allowed\n    ${misses.slice(0, 6).join('\n    ')}`);
    if (over > 1) fail(`${mode} ${route}: the page is ${over} px wider than the screen`);
    for (const e of [...new Set(errors)]) fail(`${mode} ${route}: ${e}`);
    await page.close();
  }
  await context.close();
}

const changed = Object.entries(counts).filter(([, c]) => Object.values(c).some((n) => n > 0));
console.log(`replaced nodes per route (${routes.length} routes${shiftDays ? `, clock +${shiftDays} days` : ''}):` + (changed.length ? '' : ' none'));
for (const [route, c] of changed) console.log(`  ${route}: ${Object.entries(c).map(([m, n]) => `${m} ${n}`).join(', ')}`);
console.log('timeline bars in the HTML, kept by hydration:');
for (const [route, c] of Object.entries(bars)) console.log(`  ${route}: ${Object.entries(c).map(([m, t]) => `${m} ${t.kept} of ${t.html} (in view before the start ${t.inView}, ${t.stayed} of them still there after, moved at most ${t.moved} px)`).join(', ')}`);
await browser.close();
server.close();
console.log(process.exitCode ? 'hydration: failed' : 'hydration: ok');
