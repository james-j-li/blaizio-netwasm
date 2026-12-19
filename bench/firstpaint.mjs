// First paint and time to interactive for the published site, as GitHub Pages would serve it.
// Serves a published site folder (gzip, SPA fallback: /a/b -> a/b.html or a/b/index.html, else
// 404.html with status 404, else index.html as the Pages workflow's copy would be), then opens each
// route in fresh Chromium contexts with the cache disabled, under two network profiles:
//   4g:   9 Mbps down, 1.5 Mbps up, 85 ms latency (CDP Network.emulateNetworkConditions);
//   fast: no throttling (localhost).
// Per load it records FCP, LCP (the last candidate before the app was interactive), "interactive"
// (the first moment a click on the header's search button opens the search dialog: the app's
// handlers are attached), bytes transferred until then, and the HTML document's bytes on the wire.
// Every time is in ms from navigation start. The table has the median of the runs.
// Usage (from the repo root, after dotnet publish site -c Release -o <dir>):
//   node bench/firstpaint.mjs <dir> [label] [runs] [routes] [profiles]
//   e.g. node bench/firstpaint.mjs /tmp/before-site before 5 /,/components/button,/scheduler 4g,fast
// Prints markdown table rows (and the raw runs as JSON on stderr when FP_RAW=1).
// Optional, by environment:
//   FP_CONTENT='{"/scheduler":".tl-body .bar"}'  per route, a selector for the page's real content; "content"
//       is then the first moment an element matching it has a size (the schedule's first bars, say), and
//       the load waits for it as well as for "interactive";
//   FP_VIEWPORT=390x844  the viewport (default 1280x800); FP_CPU=4  CPU slowdown factor (CDP), for a phone.
import { createServer } from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import { extname, join, normalize } from 'node:path';
import { gzipSync } from 'node:zlib';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');

const root = process.argv[2];
if (!root) { console.error('usage: node bench/firstpaint.mjs <published site dir> [label] [runs] [routes] [profiles]'); process.exit(2); }
const label = process.argv[3] ?? 'site';
const RUNS = Number(process.argv[4] ?? 5);
const routes = (process.argv[5] ?? '/,/components/button,/scheduler').split(',');
const profiles = (process.argv[6] ?? '4g,fast').split(',');
const CONTENT = JSON.parse(process.env.FP_CONTENT ?? '{}');
const [VW, VH] = (process.env.FP_VIEWPORT ?? '1280x800').split('x').map(Number);
const CPU = Number(process.env.FP_CPU ?? 1);
const NET = {
  '4g': { offline: false, latency: 85, downloadThroughput: (9e6 / 8), uploadThroughput: (1.5e6 / 8) },
  fast: null,
};
const types = { '.html': 'text/html; charset=utf-8', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml', '.txt': 'text/plain', '.woff2': 'font/woff2', '.png': 'image/png' };
const compressible = new Set(['.html', '.mjs', '.js', '.css', '.wasm', '.json', '.svg', '.txt', '']);

// ---- a Pages-like static server ----------------------------------------------------------------
const cache = new Map();
async function file(path) {
  try { if ((await stat(path)).isFile()) return path; } catch {}
  return null;
}
async function resolve(urlPath) {
  const p = normalize(decodeURIComponent(urlPath)).replace(/^(\.\.[/\\])+/, '');
  const abs = join(root, p);
  if (p.endsWith('/')) return [await file(join(abs, 'index.html')), 200];
  return [(await file(abs)) ?? (await file(abs + '.html')) ?? (await file(join(abs, 'index.html'))), 200];
}
const server = createServer(async (req, res) => {
  const url = new URL(req.url, 'http://x');
  let [path, status] = await resolve(url.pathname);
  if (!path) { path = (await file(join(root, '404.html'))) ?? join(root, 'index.html'); status = (await file(join(root, '404.html'))) ? 404 : 200; }
  const ext = extname(path);
  let body = cache.get(path);
  if (!body) {
    const raw = await readFile(path);
    body = { raw, gz: compressible.has(ext) ? gzipSync(raw, { level: 6 }) : null };
    cache.set(path, body);
  }
  const gz = body.gz && /\bgzip\b/.test(req.headers['accept-encoding'] ?? '');
  res.writeHead(status, { 'content-type': types[ext] ?? 'application/octet-stream', 'cache-control': 'max-age=600', ...(gz ? { 'content-encoding': 'gzip' } : {}) });
  res.end(gz ? body.gz : body.raw);
});
await new Promise((r) => server.listen(0, '127.0.0.1', r));
const origin = `http://127.0.0.1:${server.address().port}`;

// ---- the probe, injected before any page script ------------------------------------------------
const probe = (selector) => {
  const out = (window.__fp = { fcp: null, lcp: [], interactive: null, content: null, wantContent: !!selector });
  new PerformanceObserver((l) => { for (const e of l.getEntries()) if (e.name === 'first-contentful-paint') out.fcp = e.startTime; }).observe({ type: 'paint', buffered: true });
  new PerformanceObserver((l) => { for (const e of l.getEntries()) out.lcp.push(e.startTime); }).observe({ type: 'largest-contentful-paint', buffered: true });
  const tick = () => {
    if (out.interactive != null) return;
    if (document.querySelector('[role=dialog]')) { out.interactive = performance.now(); return; }
    document.getElementById('site-search')?.click();
    setTimeout(tick, 10);
  };
  tick();
  if (selector) {
    const look = () => {
      for (const el of document.querySelectorAll(selector)) {
        const r = el.getBoundingClientRect();
        if (r.width > 0 && r.height > 0) { out.content = performance.now(); return; }
      }
      requestAnimationFrame(look);
    };
    look();
  }
};

const median = (xs) => { const s = xs.filter((x) => x != null).sort((a, b) => a - b); return s.length ? s[(s.length - 1) >> 1] + (s.length % 2 ? 0 : (s[s.length >> 1] - s[(s.length - 1) >> 1]) / 2) : null; };
const browser = await chromium.launch();
const rows = [];
const raw = [];
for (const profile of profiles) {
  for (const route of routes) {
    const runs = [];
    for (let i = 0; i < RUNS; i++) {
      const context = await browser.newContext({ viewport: { width: VW, height: VH } });
      const page = await context.newPage();
      const cdp = await context.newCDPSession(page);
      await cdp.send('Network.enable');
      await cdp.send('Network.setCacheDisabled', { cacheDisabled: true });
      if (NET[profile]) await cdp.send('Network.emulateNetworkConditions', NET[profile]);
      if (CPU > 1) await cdp.send('Emulation.setCPUThrottlingRate', { rate: CPU });
      let bytes = 0, htmlBytes = 0, docId = null, stop = false;
      cdp.on('Network.requestWillBeSent', (e) => { if (e.type === 'Document' && !docId) docId = e.requestId; });
      cdp.on('Network.loadingFinished', (e) => { if (stop) return; bytes += e.encodedDataLength; if (e.requestId === docId) htmlBytes = e.encodedDataLength; });
      await page.addInitScript(probe, CONTENT[route] ?? null);
      await page.goto(origin + route, { waitUntil: 'commit' });
      await page.waitForFunction(() => window.__fp?.interactive != null && (!window.__fp.wantContent || window.__fp.content != null), null, { timeout: 120_000, polling: 50 });
      stop = true;
      await page.waitForTimeout(200); // let the paint and LCP observers deliver
      const fp = await page.evaluate(() => ({ ...window.__fp, fcp: window.__fp.fcp ?? performance.getEntriesByName('first-contentful-paint')[0]?.startTime ?? null }));
      const lcp = fp.lcp.filter((t) => t <= fp.interactive).pop() ?? fp.lcp[0] ?? null;
      const r = { profile, route, fcp: fp.fcp, lcp, content: fp.content, interactive: fp.interactive, bytes, htmlBytes };
      runs.push(r); raw.push(r);
      await context.close();
    }
    const m = (k) => median(runs.map((r) => r[k]));
    rows.push(`| ${label} | ${profile} | \`${route}\` | ${m('fcp')?.toFixed(0)} | ${m('lcp')?.toFixed(0)} | ${m('content')?.toFixed(0) ?? '-'} | ${m('interactive')?.toFixed(0)} | ${(m('bytes') / 1024).toFixed(0)} | ${(m('htmlBytes') / 1024).toFixed(1)} |`);
    console.error(`  ${profile} ${route}: ${runs.map((r) => r.interactive.toFixed(0)).join(', ')}`);
  }
}
await browser.close();
server.close();
if (process.env.FP_RAW) console.error(JSON.stringify(raw));
console.log(`| site | network | route | FCP ms | LCP ms | content ms | interactive ms | KB transferred | HTML KB |`);
console.log(`|---|---|---|---:|---:|---:|---:|---:|---:|`);
for (const r of rows) console.log(r);
