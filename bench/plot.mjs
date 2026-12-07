// BzPlot against other chart libraries, on the same machine, in the same browser, drawing the same
// thing: two line series of n/2 points each (a second apart, a sensor-like random walk) in a 1200×600
// box. For each library and size it measures:
//   - first draw: from the data being ready (generated) to the frame after the chart's first draw;
//   - zoom and pan: 180 programmatic view changes (60 zooming in to 1/2000 of the range, 60 panning,
//     60 zooming back out), each timed from the change to the next animation frame. 16.7 ms is a
//     smooth 60 fps; over 33 ms is a visibly dropped frame.
// Usage (from the repo root; the site must be published first, see README):
//   cd bench/plot && npm ci && cd ../..
//   node bench/plot.mjs artifacts/site [100000,1000000,10000000] [bzplot,uplot,echarts,chartjs,plotly]
// It prints a table and writes it to bench/results/plot-<date>.md with the machine it ran on.
import { createServer } from 'node:http';
import { readFile, stat, writeFile, mkdir } from 'node:fs/promises';
import { extname, join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';
import os from 'node:os';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const here = dirname(fileURLToPath(import.meta.url));
const site = process.argv[2] ?? 'artifacts/site';
const sizes = (process.argv[3] ?? '100000,1000000,10000000').split(',').map(Number);
const libs = (process.argv[4] ?? 'bzplot,uplot,echarts,chartjs,plotly').split(',');
const READY_TIMEOUT = 120_000;
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml', '.txt': 'text/plain' };

// ---- the pages for the other libraries ------------------------------------------------------------

// The same data as the site's PlotDemoData.Sensor, from a seeded generator (mulberry32).
const generator = `
function rng(seed) { return () => { seed |= 0; seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
function gauss(r) { return Math.sqrt(-2 * Math.log(1 - r())) * Math.cos(2 * Math.PI * r()); }
function sensor(count, seed, level, scale) {
  const r = rng(seed), x = new Float64Array(count), y = new Float64Array(count);
  let walk = 0, vol = 1;
  for (let i = 0; i < count; i++) {
    x[i] = 1767225600000 + i * 1000;
    const day = i / 86400 * Math.PI * 2;
    vol = Math.max(0.2, Math.min(4, vol + (r() - 0.5) * 0.08));
    walk += gauss(r) * 0.03 * vol; walk *= 0.99995;
    const spike = r() < 0.00005 ? gauss(r) * 12 : 0;
    y[i] = level + scale * (Math.sin(day) * 4 + Math.sin(day * 7.3) * 0.6 + walk + gauss(r) * 0.15 * vol + spike);
  }
  return { x, y };
}
const raf = () => new Promise((r) => requestAnimationFrame(r));
const painted = async () => { await raf(); await raf(); performance.mark('bench:drawn'); };
`;

const pages = {
  uplot: (n) => `
<link rel="stylesheet" href="/lib/uplot/dist/uPlot.min.css"><script src="/lib/uplot/dist/uPlot.iife.min.js"></script>
<script>${generator}
const a = sensor(${n} / 2, 1, 21, 1), b = sensor(${n} / 2, 2, 8, 0.6);
const xs = new Float64Array(a.x.length); for (let i = 0; i < xs.length; i++) xs[i] = a.x[i] / 1000;
performance.mark('bench:data');
const u = new uPlot({ width: 1200, height: 600, scales: { x: { time: true } }, cursor: { drag: { x: true } },
  series: [{}, { label: 'A', stroke: '#8b5cf6', width: 1.5 }, { label: 'B', stroke: '#6366f1', width: 1.5 }] }, [xs, a.y, b.y], document.getElementById('chart'));
window.bench = { extent: [a.x[0], a.x[a.x.length - 1]], ready: painted(), setRange: (lo, hi) => u.setScale('x', { min: lo / 1000, max: hi / 1000 }) };
</script>`,

  echarts: (n) => `
<script src="/lib/echarts/dist/echarts.min.js"></script>
<script>${generator}
const a = sensor(${n} / 2, 1, 21, 1), b = sensor(${n} / 2, 2, 8, 0.6);
// ECharts' own large-data path: typed arrays as a column dataset, LTTB sampling, no symbols or animation.
performance.mark('bench:data');
const chart = echarts.init(document.getElementById('chart'), null, { renderer: 'canvas' });
chart.setOption({
  animation: false,
  dataset: [{ source: { x: a.x, y: a.y } }, { source: { x: b.x, y: b.y } }],
  xAxis: { type: 'time' }, yAxis: { type: 'value', scale: true },
  dataZoom: [{ type: 'inside', filterMode: 'filter' }],
  tooltip: { trigger: 'axis' },
  series: [
    { type: 'line', name: 'A', datasetIndex: 0, encode: { x: 'x', y: 'y' }, showSymbol: false, sampling: 'lttb', lineStyle: { width: 1.5 } },
    { type: 'line', name: 'B', datasetIndex: 1, encode: { x: 'x', y: 'y' }, showSymbol: false, sampling: 'lttb', lineStyle: { width: 1.5 } },
  ],
});
window.bench = { extent: [a.x[0], a.x[a.x.length - 1]], ready: painted(), setRange: (lo, hi) => chart.dispatchAction({ type: 'dataZoom', startValue: lo, endValue: hi }) };
</script>`,

  chartjs: (n) => `
<script src="/lib/chart.js/dist/chart.umd.min.js"></script>
<script>${generator}
const a = sensor(${n} / 2, 1, 21, 1), b = sensor(${n} / 2, 2, 8, 0.6);
// Chart.js's large-data path: pre-parsed {x, y} points, the min-max decimation plugin, no animation.
const pts = (s) => { const out = new Array(s.x.length); for (let i = 0; i < out.length; i++) out[i] = { x: s.x[i], y: s.y[i] }; return out; };
const da = pts(a), db = pts(b);
performance.mark('bench:data');
const canvas = document.createElement('canvas'); canvas.width = 1200; canvas.height = 600; document.getElementById('chart').append(canvas);
const chart = new Chart(canvas, {
  type: 'line',
  data: { datasets: [
    { label: 'A', data: da, borderColor: '#8b5cf6', borderWidth: 1.5, pointRadius: 0, indexAxis: 'x' },
    { label: 'B', data: db, borderColor: '#6366f1', borderWidth: 1.5, pointRadius: 0, indexAxis: 'x' },
  ] },
  options: { animation: false, parsing: false, normalized: true, responsive: false, spanGaps: true,
    scales: { x: { type: 'linear' } }, plugins: { decimation: { enabled: true, algorithm: 'min-max' } } },
});
window.bench = { extent: [a.x[0], a.x[a.x.length - 1]], ready: painted(),
  setRange: (lo, hi) => { chart.options.scales.x.min = lo; chart.options.scales.x.max = hi; chart.update('none'); } };
</script>`,

  plotly: (n) => `
<script src="/lib/plotly.js-dist-min/plotly.min.js"></script>
<script>${generator}
const a = sensor(${n} / 2, 1, 21, 1), b = sensor(${n} / 2, 2, 8, 0.6);
// Plotly's WebGL trace (scattergl), the one meant for large data.
performance.mark('bench:data');
const el = document.getElementById('chart');
const drawn = Plotly.newPlot(el, [
  { type: 'scattergl', mode: 'lines', name: 'A', x: a.x, y: a.y, line: { width: 1.5 } },
  { type: 'scattergl', mode: 'lines', name: 'B', x: b.x, y: b.y, line: { width: 1.5 } },
], { width: 1200, height: 600, xaxis: { type: 'date' }, yaxis: { autorange: true } }, { responsive: false });
window.bench = { extent: [a.x[0], a.x[a.x.length - 1]], ready: drawn.then(painted),
  setRange: (lo, hi) => Plotly.relayout(el, { 'xaxis.range': [lo, hi] }) };
</script>`,
};

const page = (lib, n) => `<!doctype html><html><head><meta charset="utf-8"><title>${lib} ${n}</title></head>
<body style="margin:0;padding:16px;font-family:system-ui"><div id="chart" style="width:1200px;height:600px"></div>${pages[lib](n)}</body></html>`;

// ---- the server: the published site at /, the libraries at /lib, the pages at /bench ----------------

const exists = async (p) => { try { return (await stat(p)).isFile(); } catch { return false; } };
const server = createServer(async (req, res) => {
  const url = new URL(req.url, 'http://x');
  let path = decodeURIComponent(url.pathname);
  const m = path.match(/^\/bench\/(\w+)\/(\d+)$/);
  if (m) { res.writeHead(200, { 'content-type': 'text/html' }).end(page(m[1], Number(m[2]))); return; }
  let file = path.startsWith('/lib/') ? join(here, 'plot/node_modules', path.slice(5)) : join(site, path.endsWith('/') ? path + 'index.html' : path);
  if (!(await exists(file))) {
    if (extname(path)) { res.writeHead(404).end(); return; }
    file = join(site, 'index.html');
  }
  res.writeHead(200, { 'content-type': types[extname(file)] ?? 'application/octet-stream' }).end(await readFile(file));
}).listen(0);
const base = `http://127.0.0.1:${server.address().port}`;

// ---- measuring ----------------------------------------------------------------------------------------

// BzPlot gets the same window.bench, over its surface (plot.mjs keeps them in globalThis.bzPlot).
// It draws in an animation frame, so the frame after that one is when its first draw has been
// painted: plot.mjs marks it "bzplot:first-frame". (The other libraries draw at once when created,
// and their pages mark the second frame after that.)
const bzplotBench = `(() => {
  const s = [...globalThis.bzPlot.surfaces.values()][0];
  const raf = () => new Promise((r) => requestAnimationFrame(r));
  const ready = (async () => {
    while (!performance.getEntriesByName('bzplot:first-frame').length) await raf();
    performance.mark('bench:drawn', { startTime: performance.getEntriesByName('bzplot:first-frame')[0].startTime });
  })();
  window.bench = { extent: [s.extent.x0, s.extent.x1], ready, setRange: (lo, hi) => s.setView(lo, hi, s.view.y0, s.view.y1, 0) };
})()`;

function steps(x0, x1) {
  const out = [];
  const width = x1 - x0, centre = x0 + width * 0.37;
  let w = width;
  for (let i = 1; i <= 60; i++) { w = width * Math.pow(1 / 2000, i / 60); out.push([centre - w / 2, centre + w / 2]); }
  let c = centre;
  for (let i = 1; i <= 60; i++) { c += w * 0.02; out.push([c - w / 2, c + w / 2]); }
  for (let i = 1; i <= 60; i++) { const ww = w * Math.pow(2000, i / 60); out.push([c - ww / 2, c + ww / 2]); }
  return out;
}

async function run(browser, lib, n) {
  const context = await browser.newContext({ viewport: { width: 1280, height: 720 }, deviceScaleFactor: 1 });
  const p = await context.newPage();
  const errors = [];
  p.on('pageerror', (e) => errors.push(String(e)));
  try {
    if (lib.startsWith('bzplot')) {
      if (lib === 'bzplot-canvas') await p.addInitScript(() => { globalThis.bzPlot = { prefer: 'canvas2d' }; });
      await p.goto(`${base}/plot/bench/${n}`);
      await p.waitForFunction(() => globalThis.bzPlot?.surfaces?.size > 0 && [...globalThis.bzPlot.surfaces.values()][0].extent, null, { timeout: READY_TIMEOUT });
      await p.evaluate(bzplotBench);
    } else {
      await p.goto(`${base}/bench/${lib}/${n}`, { timeout: READY_TIMEOUT });
      await p.waitForFunction(() => window.bench, null, { timeout: READY_TIMEOUT });
    }
    await p.evaluate(() => window.bench.ready);
    const first = await p.evaluate(() => performance.measure('first', 'bench:data', 'bench:drawn').duration);
    const extent = await p.evaluate(() => window.bench.extent);
    const times = await Promise.race([
      p.evaluate(async (list) => {
        const raf = () => new Promise((r) => requestAnimationFrame(r));
        await raf();
        await raf();
        const out = [];
        for (const [lo, hi] of list) {
          const t0 = performance.now();
          await window.bench.setRange(lo, hi);
          await raf();
          out.push(performance.now() - t0);
        }
        return out;
      }, steps(extent[0], extent[1])),
      new Promise((_, reject) => setTimeout(() => reject(new Error('zoom and pan took over 3 minutes')), 180_000)),
    ]);
    const sorted = [...times].sort((x, y) => x - y);
    return {
      first,
      mean: times.reduce((s, t) => s + t, 0) / times.length,
      p95: sorted[Math.floor(sorted.length * 0.95)],
      slow: times.filter((t) => t > 33.4).length,
      steps: times.length,
      errors,
    };
  } catch (e) {
    return { failed: e.message.split('\n')[0], errors };
  } finally {
    await context.close();
  }
}

const names = { bzplot: 'BzPlot (this repo)', 'bzplot-canvas': 'BzPlot, Canvas 2D', uplot: 'uPlot', echarts: 'ECharts', chartjs: 'Chart.js', plotly: 'Plotly (scattergl)' };
const browser = await chromium.launch();
const version = browser.version();
const results = [];
for (const n of sizes) {
  for (const lib of libs) {
    const r = await run(browser, lib, n);
    results.push({ lib, n, ...r });
    const line = r.failed
      ? `${names[lib].padEnd(20)} ${n.toLocaleString('en').padStart(11)}  did not finish: ${r.failed}`
      : `${names[lib].padEnd(20)} ${n.toLocaleString('en').padStart(11)}  first draw ${r.first.toFixed(0).padStart(6)} ms   frame mean ${r.mean.toFixed(1).padStart(6)} ms  p95 ${r.p95.toFixed(1).padStart(6)} ms  over 33 ms: ${r.slow}/${r.steps}`;
    console.log(line + (r.errors.length ? `  (page errors: ${r.errors[0]})` : ''));
  }
}
await browser.close();
server.close();

// ---- the report -------------------------------------------------------------------------------------

const cpu = os.cpus()[0]?.model ?? 'unknown CPU';
const date = new Date().toISOString().slice(0, 10);
const rows = results.map((r) => r.failed
  ? `| ${names[r.lib]} | ${r.n.toLocaleString('en')} | did not finish (${r.failed}) | | | |`
  : `| ${names[r.lib]} | ${r.n.toLocaleString('en')} | ${r.first.toFixed(0)} ms | ${r.mean.toFixed(1)} ms | ${r.p95.toFixed(1)} ms | ${r.slow} of ${r.steps} |`);
const report = `# Plot benchmark, ${date}

Two line series of n/2 points each in a 1200×600 chart. First draw: from the data being ready to the
frame after the first draw. Zoom and pan: 180 view changes (zoom in to 1/2000, pan, zoom out), each
timed from the change to the next animation frame; 16.7 ms is 60 fps.

Machine: ${cpu}, ${os.cpus().length} cores, ${(os.totalmem() / 2 ** 30).toFixed(0)} GB. Headless Chromium ${version}
(Playwright), no GPU: WebGL runs on SwiftShader, on the CPU. A machine with a GPU will be faster for
every library, most of all for the WebGL ones (BzPlot, Plotly).

| Library | Points | First draw | Zoom and pan: mean frame | p95 frame | Frames over 33 ms |
|---|---|---|---|---|---|
${rows.join('\n')}
`;
await mkdir(join(here, 'results'), { recursive: true });
const out = join(here, 'results', `plot-${date}.md`);
await writeFile(out, report);
console.log('\nWrote ' + out);
