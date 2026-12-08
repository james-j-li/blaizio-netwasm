// BzDataGrid against other data grids, on the same machine, in the same browser, showing the same
// thing: n rows of the 16-column dataset in bench/grid/data.js (mirrored by site/Pages/GridDemoData.cs;
// the two checksums are compared before anything is measured) in a 1200×600 box, 32 px rows, 150 px
// columns, animations off. For each library and size it measures:
//   - first render: from the data being ready to the second frame after rows are on screen;
//   - scroll: vertical, horizontal and diagonal, 120 steps each (60 steps of 120 px, then 60 jumps of
//     2% of the range), each timed from setting the scroll position to the end of the next frame: mean,
//     p95, frames over 33.4 ms, and blank frames (no cell at the centre of the viewport);
//   - sort: a click on the library's own Price header, then on Name, timed to the first frame where the
//     first visible row is the one the harness computed;
//   - filter: Name contains "an", then also Price > 500 (through each library's filter API), timed the
//     same way against the expected first id and row count;
//   - memory after a GC, and the number of DOM elements.
// Each (library, size) runs three times in fresh browser contexts; the report has the medians.
// Usage (from the repo root; the site must be published first, see README):
//   cd bench/grid && npm ci && npm run build && cd ../..
//   node bench/grid.mjs artifacts/site [10000,100000,1000000,wide] [bzgrid,aggrid,tabulator,tanstack,revogrid,handsontable,glide] [runs]
//   node bench/grid.mjs artifacts/site serve [port]   (only serves the pages, to look at them in a browser)
// "wide" is 10,000 rows by 100 columns. It prints a table and writes bench/results/grid-<date>.md.
import { createServer } from 'node:http';
import { readFile, stat, writeFile, mkdir } from 'node:fs/promises';
import { extname, join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';
import os from 'node:os';
import { rows as makeRows, checksum } from './grid/data.js';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const here = dirname(fileURLToPath(import.meta.url));
const site = process.argv[2] ?? 'artifacts/site';
const serveOnly = process.argv[3] === 'serve';
const cases = (serveOnly ? '10000' : process.argv[3] ?? '10000,100000,1000000,wide').split(',').map((s) => (s === 'wide' ? { n: 10000, cols: 100 } : { n: Number(s), cols: 16 }));
const libs = (process.argv[4] ?? 'bzgrid,aggrid,tabulator,tanstack,revogrid,handsontable,glide').split(',');
const RUNS = Number(process.argv[5] ?? 3);
const READY_TIMEOUT = 120_000, PHASE_TIMEOUT = 180_000;
const debug = (...a) => { if (process.env.BENCH_DEBUG) console.error('  ·', ...a); };
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml', '.txt': 'text/plain', '.woff2': 'font/woff2', '.woff': 'font/woff', '.ttf': 'font/ttf' };

// ---- the pages for the other libraries ------------------------------------------------------------

const lib = (p) => `/lib/${p}`;
const heads = {
  aggrid: { head: `<script src="${lib('ag-grid-community/dist/ag-grid-community.min.js')}"></script>`, src: '/pages/aggrid.js' },
  tabulator: { head: `<link rel="stylesheet" href="${lib('tabulator-tables/dist/css/tabulator.min.css')}"><script src="${lib('tabulator-tables/dist/js/tabulator.min.js')}"></script>`, src: '/pages/tabulator.js' },
  handsontable: { head: `<link rel="stylesheet" href="${lib('handsontable/styles/handsontable.min.css')}"><link rel="stylesheet" href="${lib('handsontable/styles/ht-theme-main.min.css')}"><script src="${lib('handsontable/dist/handsontable.full.min.js')}"></script>`, src: '/pages/handsontable.js' },
  revogrid: { head: `<script type="module" src="${lib('@revolist/revogrid/dist/revo-grid/revo-grid.esm.js')}"></script>`, src: '/pages/revogrid.js' },
  tanstack: { head: '', src: '/dist/tanstack.js' },
  glide: { head: '<link rel="stylesheet" href="/dist/glide.css">', src: '/dist/glide.js' },
};

const page = (name) => `<!doctype html><html><head><meta charset="utf-8"><title>${name}</title>${heads[name].head}</head>
<body style="margin:0;padding:16px;font-family:system-ui;font-size:13px"><div id="grid" style="width:1200px;height:600px"></div><div id="portal" style="position:fixed;left:0;top:0;z-index:9999"></div>
<script type="module" src="${heads[name].src}"></script></body></html>`;

// ---- the server: the published site at /, the libraries at /lib, the pages at /bench ----------------

const exists = async (p) => { try { return (await stat(p)).isFile(); } catch { return false; } };
const isolated = { 'cross-origin-opener-policy': 'same-origin', 'cross-origin-embedder-policy': 'require-corp', 'cache-control': 'no-store' };
const server = createServer(async (req, res) => {
  const url = new URL(req.url, 'http://x');
  const path = decodeURIComponent(url.pathname);
  const m = path.match(/^\/bench\/(\w+)\/(\d+)$/);
  if (m && heads[m[1]]) { res.writeHead(200, { 'content-type': 'text/html', ...isolated }).end(page(m[1])); return; }
  let file;
  if (path.startsWith('/lib/')) file = join(here, 'grid/node_modules', path.slice(5));
  else if (path.startsWith('/pages/') || path.startsWith('/dist/') || path === '/data.js') file = join(here, 'grid', path);
  else file = join(site, path.endsWith('/') ? path + 'index.html' : path);
  if (!(await exists(file))) {
    if (extname(path)) { res.writeHead(404).end(); return; }
    file = join(site, 'index.html');
  }
  res.writeHead(200, { 'content-type': types[extname(file)] ?? 'application/octet-stream', ...isolated }).end(await readFile(file));
}).listen(serveOnly ? Number(process.argv[4] ?? 8765) : 0);
const base = `http://127.0.0.1:${server.address().port}`;
if (serveOnly) {
  console.log(`Serving the site and the competitor pages at ${base} (pages: /bench/<library>/<rows>, /grid/bench/<rows>)`);
  await new Promise(() => {});
}

// ---- the expected results, from the same generator ------------------------------------------------

// A row may be first after a sort or filter when its key equals the smallest one: with ties (a
// million rows share 98,000 names), a library whose sort is not stable may put any of them first,
// so the check takes every id with that key (and, for filters, that passes them).
function expectations(n) {
  const data = makeRows(n);
  const firsts = (list, key) => {
    let min = list[0];
    for (const i of list) if (data[i][key] < data[min][key]) min = i;
    return list.filter((i) => data[i][key] === data[min][key]).map((i) => data[i].id);
  };
  const all = data.map((_, i) => i);
  const f1 = all.filter((i) => data[i].name.toLowerCase().includes('an'));
  const f2 = f1.filter((i) => data[i].price > 500);
  return {
    sorts: [['price', firsts(all, 'price')], ['name', firsts(all, 'name')]],
    filters: [
      { specs: [{ field: 'name', op: 'contains', value: 'an' }], firsts: firsts(f1, 'name'), count: f1.length },
      { specs: [{ field: 'name', op: 'contains', value: 'an' }, { field: 'price', op: 'gt', value: 500 }], firsts: firsts(f2, 'name'), count: f2.length },
    ],
  };
}

// ---- BzDataGrid's window.bench, over the surface grid.mjs keeps in globalThis.bzGrid ---------------

// The page (site/Pages/GridBenchPage.cs) marks "bench:data" once the rows are generated, puts the
// generator's checksum on #grid, and takes filters through globalThis.bzBench.filter (a channel into
// C#, since the filter is the grid model's API); sorting is a click on the grid's own header.
const bzgridBench = `(() => {
  const raf = () => new Promise((r) => requestAnimationFrame(r));
  const s = () => [...globalThis.bzGrid.surfaces.values()][0];
  const vp = () => s().viewport;
  const root = () => document.querySelector('#grid [role=grid], #grid [role=treegrid]');
  const click = (el) => {
    const r = el.getBoundingClientRect();
    const o = { bubbles: true, cancelable: true, composed: true, clientX: r.left + Math.min(20, r.width / 2), clientY: r.top + r.height / 2, button: 0, view: window };
    el.dispatchEvent(new PointerEvent('pointerdown', { ...o, pointerId: 1, isPrimary: true }));
    el.dispatchEvent(new MouseEvent('mousedown', o));
    el.dispatchEvent(new PointerEvent('pointerup', { ...o, pointerId: 1, isPrimary: true }));
    el.dispatchEvent(new MouseEvent('mouseup', o));
    el.dispatchEvent(new MouseEvent('click', o));
  };
  const visibleIds = () => {
    const b = vp().getBoundingClientRect(), out = [];
    for (const el of root().querySelectorAll('[role=row][aria-rowindex]')) {
      const r = el.getBoundingClientRect(), mid = (r.top + r.bottom) / 2;
      if (r.height > 0 && mid > b.top && mid < b.bottom) {
        const c = el.querySelector('[data-col="id"]');
        const id = Number((c?.textContent ?? '').replace(/[^0-9]/g, ''));
        if (c && id) out.push([r.top, id]);
      }
    }
    return out.sort((a, b) => a[0] - b[0]).map((x) => x[1]);
  };
  const ready = (async () => {
    while (!performance.getEntriesByName('bzgrid:first-frame').length) await raf();
    await raf();
    await raf();
    performance.mark('bench:drawn');
  })();
  window.bench = {
    ready,
    scroll: (top, left) => { vp().scrollTop = top; vp().scrollLeft = left; },
    range: () => ({ top: vp().scrollHeight - vp().clientHeight, left: vp().scrollWidth - vp().clientWidth }),
    sortClick: (field) => click(root().querySelector('[role=columnheader][data-col="' + field + '"] [data-sort], [role=columnheader][data-col="' + field + '"]')),
    filter: (specs) => globalThis.bzBench.filter(JSON.stringify(specs)),
    visibleIds,
    rowCount: () => s().rowCount,
    blank: () => {
      const b = vp().getBoundingClientRect();
      const el = document.elementFromPoint(b.left + b.width / 2 + 40, b.top + b.height / 2 + 7);
      return !el?.closest('[role=gridcell]');
    },
    dom: () => document.getElementsByTagName('*').length,
  };
})()`;

// ---- measuring ----------------------------------------------------------------------------------------

function scrollSteps(range, dir) {
  const out = [];
  const v = dir !== 'h', h = dir !== 'v';
  let top = 0, left = 0;
  for (let i = 0; i < 60; i++) {
    if (v) top = Math.min(range.top, top + 120);
    if (h) left = Math.min(range.left, left + 120);
    out.push([top, left]);
  }
  for (let i = 0; i < 60; i++) {
    if (v) top = Math.min(range.top, top + range.top * 0.02);
    if (h) left = Math.min(range.left, left + range.left * 0.02);
    out.push([Math.round(top), Math.round(left)]);
  }
  return out;
}

const stats = (times) => {
  const sorted = [...times].sort((x, y) => x - y);
  return { mean: times.reduce((s, t) => s + t, 0) / times.length, p95: sorted[Math.floor(sorted.length * 0.95)], slow: times.filter((t) => t > 33.4).length, steps: times.length };
};

const withLimit = (promise, what) => Promise.race([promise, new Promise((_, reject) => setTimeout(() => reject(new Error(`${what} took over 3 minutes`)), PHASE_TIMEOUT))]);

async function run(browser, name, { n, cols }, expect, sum) {
  const context = await browser.newContext({ viewport: { width: 1280, height: 720 }, deviceScaleFactor: 1 });
  // WebAssembly memory is not part of the JavaScript heap: keep a reference to every memory the page
  // creates or instantiates, so its size can be added to the heap's.
  await context.addInitScript(() => {
    const memories = (globalThis.__benchMemories = []);
    const W = WebAssembly, Memory = W.Memory;
    W.Memory = new Proxy(Memory, { construct(target, args) { const m = new target(...args); memories.push(m); return m; } });
    const keep = (result) => {
      const instance = result?.instance ?? result;
      for (const v of Object.values(instance?.exports ?? {})) if (v instanceof Memory && !memories.includes(v)) memories.push(v);
      return result;
    };
    for (const name of ['instantiate', 'instantiateStreaming']) {
      const original = W[name];
      if (original) W[name] = function (...args) { return original.apply(this, args).then(keep); };
    }
  });
  const p = await context.newPage();
  const errors = [];
  p.on('pageerror', (e) => errors.push(String(e)));
  if (process.env.BENCH_DEBUG) p.on('console', (m) => debug('console:', m.text()));
  const q = cols !== 16 ? `?cols=${cols}` : '';
  const out = { errors };
  try {
    if (name === 'bzgrid') {
      await p.goto(`${base}/grid/bench/${n}${q}`);
      await p.waitForFunction(() => globalThis.bzGrid?.surfaces?.size > 0 && globalThis.bzBench, null, { timeout: READY_TIMEOUT });
      const theirs = await p.evaluate(() => document.querySelector('#grid')?.dataset.checksum);
      if (theirs !== sum) throw new Error(`the C# data differs from data.js (checksum ${theirs}, expected ${sum})`);
      await p.evaluate(bzgridBench);
    } else {
      await p.goto(`${base}/bench/${name}/${n}${q}`, { timeout: READY_TIMEOUT });
      await p.waitForFunction(() => window.bench, null, { timeout: READY_TIMEOUT });
    }
    await withLimit(p.evaluate(() => window.bench.ready), 'first render');
    out.first = await p.evaluate(() => performance.measure('first', 'bench:data', 'bench:drawn').duration);
    debug(name, 'first render', out.first);
    out.dom = await p.evaluate(() => window.bench.dom());
    // Memory after a full GC: the JavaScript heap (from the DevTools protocol) plus the size of every
    // WebAssembly memory, the same way for every page.
    const cdp = await context.newCDPSession(p);
    await cdp.send('HeapProfiler.collectGarbage');
    const heap = await cdp.send('Runtime.getHeapUsage');
    const wasm = await p.evaluate(() => globalThis.__benchMemories.reduce((s, m) => s + m.buffer.byteLength, 0));
    out.memory = heap.usedSize + (heap.backingStorageSize ?? 0) + wasm;
    out.wasm = wasm;
    debug(name, 'memory', out.memory, 'wasm', out.wasm, 'dom', out.dom);

    // Scrolling.
    const frame = `async () => { await new Promise((r) => requestAnimationFrame(r)); await new Promise((r) => { const c = new MessageChannel(); c.port1.onmessage = r; c.port2.postMessage(0); }); }`;
    for (const dir of ['v', 'h', 'd']) {
      const range = await p.evaluate(() => window.bench.range());
      const list = scrollSteps(range, dir);
      const r = await withLimit(p.evaluate(async ([list, frameSrc]) => {
        const frame = eval(frameSrc);
        window.bench.scroll(0, 0);
        await frame(); await frame(); await frame();
        const times = [];
        let blank = 0;
        for (const [top, left] of list) {
          const t0 = performance.now();
          window.bench.scroll(top, left);
          await frame();
          times.push(performance.now() - t0);
          if (window.bench.blank()) blank++;
        }
        return { times, blank };
      }, [list, frame]), 'scrolling');
      out[dir] = { ...stats(r.times), blank: r.blank, moved: range[dir === 'h' ? 'left' : 'top'] > 0 };
      debug(name, 'scroll', dir, JSON.stringify(range), out[dir]);
    }

    // Sorting and filtering, from the top left.
    const timed = (want) => p.evaluate(async ([want, frameSrc, kind]) => {
      const frame = eval(frameSrc);
      const ok = () => {
        const ids = window.bench.visibleIds();
        return want.firsts.includes(ids[0]) && (want.count == null || window.bench.rowCount() === want.count);
      };
      const t0 = performance.now();
      if (kind === 'sort') await window.bench.sortClick(want.field);
      else await window.bench.filter(want.specs);
      for (;;) {
        await frame();
        if (ok()) return performance.now() - t0;
        if (performance.now() - t0 > 170000) {
          return { wrong: `first visible ${window.bench.visibleIds()[0]} (expected ${want.firsts.slice(0, 3).join(' or ')}), ${window.bench.rowCount()} rows (expected ${want.count ?? 'any'})` };
        }
      }
    }, [want, frame, want.specs ? 'filter' : 'sort']);
    await p.evaluate(async (frameSrc) => { const frame = eval(frameSrc); window.bench.scroll(0, 0); for (let i = 0; i < 5; i++) await frame(); }, frame);
    out.sort = [];
    for (const [field, firsts] of expect.sorts) out.sort.push(await withLimit(timed({ field, firsts }), `sorting by ${field}`));
    debug(name, 'sort', JSON.stringify(out.sort));
    out.filter = [];
    for (const f of expect.filters) out.filter.push(await withLimit(timed(f), 'filtering'));
    debug(name, 'filter', JSON.stringify(out.filter));
  } catch (e) {
    out.failed = e.message.split('\n')[0];
  } finally {
    await context.close();
  }
  return out;
}

const median = (xs) => {
  const v = xs.filter((x) => typeof x === 'number' && Number.isFinite(x)).sort((a, b) => a - b);
  return v.length ? v[Math.floor(v.length / 2)] : undefined;
};

function combine(runs) {
  const ok = runs.filter((r) => !r.failed);
  if (!ok.length) return { failed: runs[0].failed, errors: runs[0].errors };
  const pick = (f) => median(ok.map(f));
  const dir = (d) => ({ mean: pick((r) => r[d].mean), p95: pick((r) => r[d].p95), slow: pick((r) => r[d].slow), steps: ok[0][d].steps, blank: pick((r) => r[d].blank), moved: ok[0][d].moved });
  const timedAt = (k, i) => {
    const vals = ok.map((r) => r[k]?.[i]);
    const wrong = vals.find((x) => x && typeof x === 'object');
    return median(vals) ?? (wrong ? wrong : undefined);
  };
  return {
    runs: ok.length, first: pick((r) => r.first), dom: pick((r) => r.dom), memory: pick((r) => r.memory),
    v: dir('v'), h: dir('h'), d: dir('d'),
    sort: [timedAt('sort', 0), timedAt('sort', 1)], filter: [timedAt('filter', 0), timedAt('filter', 1)],
    errors: runs.flatMap((r) => r.errors),
  };
}

const names = { bzgrid: 'BzDataGrid (this repo)', aggrid: 'AG Grid Community', tabulator: 'Tabulator', tanstack: 'TanStack Table + Virtual', revogrid: 'RevoGrid', handsontable: 'Handsontable', glide: 'Glide Data Grid' };
const pkgs = { aggrid: ['ag-grid-community'], tabulator: ['tabulator-tables'], tanstack: ['@tanstack/table-core', '@tanstack/virtual-core'], revogrid: ['@revolist/revogrid'], handsontable: ['handsontable'], glide: ['@glideapps/glide-data-grid'] };
const versions = {};
for (const [k, list] of Object.entries(pkgs)) {
  versions[k] = (await Promise.all(list.map(async (p) => {
    try { return `${p} ${JSON.parse(await readFile(join(here, 'grid/node_modules', p, 'package.json'), 'utf8')).version}`; } catch { return `${p} (not installed)`; }
  }))).join(', ');
}

const sum = checksum(1000);
const browser = await chromium.launch();
const version = browser.version();
const results = [];
const ms = (t) => (typeof t === 'number' ? `${t.toFixed(0)} ms` : t?.wrong ? `wrong (${t.wrong})` : 'n/a');
const caseName = (c) => (c.cols !== 16 ? `${c.n.toLocaleString('en')} × ${c.cols}` : c.n.toLocaleString('en'));
for (const c of cases) {
  const expect = expectations(c.n);
  for (const name of libs) {
    const runs = [];
    for (let i = 0; i < RUNS; i++) {
      const r = await run(browser, name, c, expect, sum);
      runs.push(r);
      if (r.failed) break;
    }
    const r = combine(runs);
    results.push({ lib: name, c, ...r });
    const line = r.failed
      ? `${names[name].padEnd(26)} ${caseName(c).padStart(11)}  did not finish: ${r.failed}`
      : `${names[name].padEnd(26)} ${caseName(c).padStart(11)}  first ${ms(r.first).padStart(8)}  scroll v ${r.v.mean.toFixed(1)}/${r.v.p95.toFixed(1)} ms (${r.v.slow} slow, ${r.v.blank} blank)  h ${r.h.mean.toFixed(1)}/${r.h.p95.toFixed(1)}  d ${r.d.mean.toFixed(1)}/${r.d.p95.toFixed(1)}  sort ${ms(r.sort[0])}, ${ms(r.sort[1])}  filter ${ms(r.filter[0])}, ${ms(r.filter[1])}  mem ${(r.memory / 2 ** 20).toFixed(0)} MB  dom ${r.dom}`;
    console.log(line + (r.errors.length ? `  (page errors: ${r.errors[0]})` : ''));
  }
}
await browser.close();
server.close();

// ---- the report -------------------------------------------------------------------------------------

const cpu = os.cpus()[0]?.model ?? 'unknown CPU';
const date = new Date().toISOString().slice(0, 10);
const mb = (b) => (Number.isFinite(b) ? `${(b / 2 ** 20).toFixed(0)} MB` : 'n/a');
const scroll = (s) => (s.moved ? `${s.mean.toFixed(1)} / ${s.p95.toFixed(1)} ms, ${s.slow} slow, ${s.blank} blank` : 'n/a');
const cell = (t) => (typeof t === 'number' ? `${t.toFixed(0)} ms` : t?.wrong ? 'wrong result' : 'n/a');
const notes = [];
const rowsMd = results.map((r) => {
  if (r.failed) return `| ${names[r.lib]} | ${caseName(r.c)} | did not finish (${r.failed}) | | | | | | | |`;
  for (const t of [...r.sort, ...r.filter]) if (t?.wrong) notes.push(`${names[r.lib]}, ${caseName(r.c)}: ${t.wrong}.`);
  return `| ${names[r.lib]} | ${caseName(r.c)} | ${cell(r.first)} | ${scroll(r.v)} | ${scroll(r.h)} | ${scroll(r.d)} | ${cell(r.sort[0])} / ${cell(r.sort[1])} | ${cell(r.filter[0])} / ${cell(r.filter[1])} | ${mb(r.memory)} | ${r.dom.toLocaleString('en')} |`;
});
const report = `# Data grid benchmark, ${date}

n rows of the same 16-column dataset (bench/grid/data.js; BzDataGrid's copy, site/Pages/GridDemoData.cs,
is checked against it by checksum first) in a 1200×600 box, 32 px rows, 150 px columns, animations off.
The wide case is 10,000 rows by 100 columns. Each cell is the median of ${RUNS} runs in fresh browser contexts.

- **First render**: from the data being ready to the second frame after rows are on screen.
- **Scroll** (vertical, horizontal, diagonal): 120 programmatic scroll steps each (60 of 120 px, 60 jumps of
  2% of the range), each timed from setting the position to the end of the next frame: mean / p95 frame,
  frames over 33.4 ms, and blank frames (no cell at the centre of the viewport after the frame).
- **Sort**: a click on the library's own Price header, then on Name, until the expected row is first.
- **Filter**: Name contains "an", then also Price > 500, through each library's filter API, until the
  expected first row and row count are on screen.
- **Memory**: after a full GC, the JavaScript heap (from the DevTools protocol) plus the size of every
  WebAssembly memory on the page; it includes the data itself, which every page generates the same way (as
  JavaScript objects, or as C# objects in WebAssembly memory for BzDataGrid, which only grows).

Machine: ${cpu}, ${os.cpus().length} cores, ${(os.totalmem() / 2 ** 30).toFixed(0)} GB. Headless Chromium ${version} (Playwright).

| Library | Rows | First render | Scroll vertical | Scroll horizontal | Scroll diagonal | Sort price / name | Filter 1 / 2 | Memory | DOM elements |
|---|---|---|---|---|---|---|---|---|---|
${rowsMd.join('\n')}

Versions: ${Object.entries(versions).filter(([k]) => libs.includes(k)).map(([k, v]) => `${names[k]}: ${v}`).join('; ')}.

Notes:
- No GPU: the browser rasterises on the CPU. A machine with a GPU is faster for every library.
- Scrolling is programmatic, so it measures the main thread's work for a frame (script, style, layout),
  not touch or wheel latency.
- Glide Data Grid draws on a canvas, with no element per cell: its visible rows are read from the page's
  own state, and a blank frame cannot be detected (always 0). Sorting and filtering are not part of the
  library; its page does them (as an application would), on a header click.
- TanStack Table is headless: its page has its own minimal DOM renderer (TanStack Virtual for the rows
  and columns), which is part of what is measured.
- Handsontable runs with the \`non-commercial-and-evaluation\` licence key, which is for evaluation only.
- BzDataGrid runs in WebAssembly; its first render includes building the model's column caches.
${notes.map((x) => `- ${x}`).join('\n')}
`;
await mkdir(join(here, 'results'), { recursive: true });
const out = join(here, 'results', `grid-${date}.md`);
await writeFile(out, report);
console.log('\nWrote ' + out);
