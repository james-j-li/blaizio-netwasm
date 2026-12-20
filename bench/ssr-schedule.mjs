// The Ssr sample's schedule page (samples/Ssr: BlaizioNw.Scheduler's chrome, the timeline and a week calendar for one
// team, from the server's store), rendered per request on the server against the same page rendered in the browser only.
// Start the sample first, in Release (from the repo root):
//   dotnet build samples/Ssr/Ssr.Server -c Release
//   cd samples/Ssr/Ssr.Server/bin/Release/net10.0 && ASPNETCORE_ENVIRONMENT=Production dotnet Ssr.Server.dll --urls http://127.0.0.1:5190
// Usage: node bench/ssr-schedule.mjs [origin] [runs] [parts]
//   parts: "server" (render times), "browser" (first paint), or both (the default "server,browser").
//
// server: Node fetch on the same machine, after 10 warm-up requests per route; the time to the whole response (render
//   plus transfer, gzip as the browser asks). 100 sequential requests, then 100 more in waves of 10 at once. The
//   schedule's requests go round the ten teams, so no two in a wave render the same data.
// browser: like bench/firstpaint.mjs (a fresh Chromium context per load, cache disabled, median of the runs, ms from
//   navigation start), for /schedule?team=2 (server-rendered, hydrated) and /schedule/csr?team=2 (the client's bare
//   shell, the page built by the app), on desktop 4g and fast and on a phone (390x844, CPU 4x, 4g).
//   "schedule" = the first moment a timeline bar with a size is inside the timeline's visible box (right of the
//   labels, below the header); "interactive" = the first moment the app has started (html[data-ready]) and the
//   timeline's browser half has attached (no .tl-viewport[data-initial]), so a drag moves a bar.
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');

const origin = process.argv[2] ?? 'http://127.0.0.1:5190';
const RUNS = Number(process.argv[3] ?? 5);
const parts = (process.argv[4] ?? 'server,browser').split(',');
const quantile = (xs, q) => { const s = [...xs].sort((a, b) => a - b); return s[Math.min(s.length - 1, Math.floor(q * s.length))]; };
const median = (xs) => { const s = xs.filter((x) => x != null).sort((a, b) => a - b); return s.length ? (s.length % 2 ? s[s.length >> 1] : (s[s.length / 2 - 1] + s[s.length / 2]) / 2) : null; };

if (parts.includes('server')) {
  const routes = [
    ['/', () => '/'],
    ['/orders', () => '/orders'],
    ['/schedule?team=N', (i) => `/schedule?team=${(i % 10) + 1}`],
    ['/schedule/csr (shell)', (i) => `/schedule/csr?team=${(i % 10) + 1}`],
  ];
  const once = async (path) => {
    const t = performance.now();
    const r = await fetch(origin + path, { headers: { 'accept-encoding': 'gzip' } });
    const body = await r.arrayBuffer();
    if (!r.ok) throw new Error(`${path}: ${r.status}`);
    return { ms: performance.now() - t, bytes: body.byteLength };
  };
  console.log('| route | p50 sequential | p95 sequential | p50 10 concurrent | p95 10 concurrent | HTML KB |');
  console.log('|---|---:|---:|---:|---:|---:|');
  for (const [name, path] of routes) {
    for (let i = 0; i < 10; i++) await once(path(i));
    const seq = [];
    let bytes = 0;
    for (let i = 0; i < 100; i++) { const r = await once(path(i)); seq.push(r.ms); bytes = r.bytes; }
    const con = [];
    for (let w = 0; w < 10; w++) {
      const wave = await Promise.all(Array.from({ length: 10 }, (_, i) => once(path(w * 10 + i))));
      con.push(...wave.map((r) => r.ms));
    }
    const f = (x) => x.toFixed(1);
    console.log(`| \`${name}\` | ${f(quantile(seq, 0.5))} | ${f(quantile(seq, 0.95))} | ${f(quantile(con, 0.5))} | ${f(quantile(con, 0.95))} | ${(bytes / 1024).toFixed(1)} |`);
  }
  console.log();
}

if (parts.includes('browser')) {
  const NET = { '4g': { offline: false, latency: 85, downloadThroughput: 9e6 / 8, uploadThroughput: 1.5e6 / 8 }, fast: null };
  const setups = [
    { label: 'desktop', profile: '4g', vw: 1280, vh: 800, cpu: 1 },
    { label: 'desktop', profile: 'fast', vw: 1280, vh: 800, cpu: 1 },
    { label: 'phone', profile: '4g', vw: 390, vh: 844, cpu: 4 },
  ];
  const pages = [['server', '/schedule?team=2'], ['client only', '/schedule/csr?team=2']];
  const probe = () => {
    const out = (window.__fp = { fcp: null, schedule: null, interactive: null });
    new PerformanceObserver((l) => { for (const e of l.getEntries()) if (e.name === 'first-contentful-paint') out.fcp = e.startTime; }).observe({ type: 'paint', buffered: true });
    const look = () => {
      const now = performance.now();
      const v = document.querySelector('#timeline .tl-viewport');
      if (v && out.schedule == null) {
        const box = v.getBoundingClientRect();
        const left = v.querySelector('.tl-labels')?.getBoundingClientRect().right ?? box.left;
        const top = v.querySelector('.tl-header')?.getBoundingClientRect().bottom ?? box.top;
        for (const b of v.querySelectorAll('.tl-body .bar')) {
          const r = b.getBoundingClientRect();
          if (r.width > 0 && r.height > 0 && r.right > left && r.left < box.right && r.bottom > top && r.top < box.bottom) { out.schedule = now; break; }
        }
      }
      if (out.interactive == null && document.documentElement?.dataset.ready === 'true' && v && !v.hasAttribute('data-initial')) out.interactive = now;
      if (out.schedule == null || out.interactive == null) requestAnimationFrame(look);
    };
    look();
  };
  const browser = await chromium.launch();
  const rows = [];
  for (const s of setups) {
    for (const [mode, route] of pages) {
      const runs = [];
      for (let i = 0; i < RUNS; i++) {
        const context = await browser.newContext({ viewport: { width: s.vw, height: s.vh } });
        const page = await context.newPage();
        const cdp = await context.newCDPSession(page);
        await cdp.send('Network.enable');
        await cdp.send('Network.setCacheDisabled', { cacheDisabled: true });
        if (NET[s.profile]) await cdp.send('Network.emulateNetworkConditions', NET[s.profile]);
        if (s.cpu > 1) await cdp.send('Emulation.setCPUThrottlingRate', { rate: s.cpu });
        let bytes = 0, htmlBytes = 0, docId = null, stop = false;
        cdp.on('Network.requestWillBeSent', (e) => { if (e.type === 'Document' && !docId) docId = e.requestId; });
        cdp.on('Network.loadingFinished', (e) => { if (stop) return; bytes += e.encodedDataLength; if (e.requestId === docId) htmlBytes = e.encodedDataLength; });
        await page.addInitScript(probe);
        await page.goto(origin + route, { waitUntil: 'commit' });
        await page.waitForFunction(() => window.__fp?.interactive != null && window.__fp.schedule != null, null, { timeout: 120_000, polling: 50 })
          .catch(async (e) => { throw new Error(`${route}: ${JSON.stringify(await page.evaluate(() => window.__fp))} ${e.message}`); });
        stop = true;
        await page.waitForTimeout(200);
        const fp = await page.evaluate(() => ({ ...window.__fp, fcp: window.__fp.fcp ?? performance.getEntriesByName('first-contentful-paint')[0]?.startTime ?? null }));
        runs.push({ ...fp, bytes, htmlBytes });
        await context.close();
      }
      const m = (k) => median(runs.map((r) => r[k]));
      rows.push(`| ${s.label} | ${s.profile} | ${mode} | \`${route}\` | ${m('fcp').toFixed(0)} | ${m('schedule').toFixed(0)} | ${m('interactive').toFixed(0)} | ${(m('bytes') / 1024).toFixed(0)} | ${(m('htmlBytes') / 1024).toFixed(1)} |`);
      console.error(`  ${s.label} ${s.profile} ${mode}: schedule ${runs.map((r) => r.schedule.toFixed(0)).join(', ')}; interactive ${runs.map((r) => r.interactive.toFixed(0)).join(', ')}`);
    }
  }
  await browser.close();
  console.log('| device | network | rendered | route | FCP ms | schedule ms | interactive ms | KB transferred | HTML KB |');
  console.log('|---|---|---|---|---:|---:|---:|---:|---:|');
  for (const r of rows) console.log(r);
}
