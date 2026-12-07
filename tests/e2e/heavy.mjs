// Browser checks for the "heavy" group (DataTable, the radar and radial charts, CodeBlock's syntax
// highlighting and tooltips): what unit tests cannot see. Usage (from the repo root, after
// publishing the gallery):
//   node tests/e2e/heavy.mjs artifacts/gallery [screenshots-dir]
// Each family's checks run only when its section is on the page.
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const root = process.argv[2] ?? 'artifacts/gallery';
const shots = process.argv[3];
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml' };

const server = createServer(async (req, res) => {
  let path = decodeURIComponent(new URL(req.url, 'http://x').pathname);
  if (path.endsWith('/')) path += 'index.html';
  try {
    const body = await readFile(join(root, path));
    res.writeHead(200, { 'content-type': types[extname(path)] ?? 'application/octet-stream' }).end(body);
  } catch {
    res.writeHead(404).end();
  }
}).listen(0);
const url = `http://127.0.0.1:${server.address().port}/`;

const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 1100, height: 900 } });
const errors = [];
page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', (e) => errors.push(String(e)));
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const check = (cond, msg) => { if (!cond) fail(msg); };
const has = async (title) => (await page.$(`[data-section="${title}"]`)) !== null;
const shot = async (name, el) => {
  if (!shots) return;
  for (const theme of ['light', 'dark']) {
    if (theme === 'dark') await page.click('#theme');
    const target = el ? await page.$(el) : page;
    await target.screenshot({ path: join(shots, `heavy-${name}-${theme}.png`) });
    if (theme === 'dark') await page.click('#theme');
  }
};
const attr = (sel, name) => page.getAttribute(sel, name);
const active = () => page.evaluate(() => document.activeElement?.getAttribute('data-value') ?? document.activeElement?.id ?? '');

await page.goto(url);
await page.waitForSelector('[data-section]');

// ---- DataTable -----------------------------------------------------------------------------------
if (await has('DataTable')) {
  const t = '#dt-payments';
  const firstId = () => page.$eval(`${t} tbody tr td:nth-child(2)`, (e) => e.textContent.trim());
  check((await page.$$(`${t} tbody tr`)).length === 5, 'datatable: page of five rows');
  check((await firstId()) === 'PAY-001', 'datatable: natural order');
  await page.click(`${t} th:nth-child(2) button[data-bz-sort]`);
  await page.click(`${t} th:nth-child(2) button[data-bz-sort]`);
  check((await attr(`${t} th:nth-child(2)`, 'aria-sort')) === 'descending', 'datatable: two clicks sort descending');
  check((await firstId()) === 'PAY-023', 'datatable: descending order');
  await page.click(`${t} th:nth-child(2) button[data-bz-sort]`);
  check((await attr(`${t} th:nth-child(2)`, 'aria-sort')) === 'none', 'datatable: third click clears the sort');

  await page.click(`${t} [aria-label="Go to page 2"]`);
  check((await firstId()) === 'PAY-006', 'datatable: page 2');
  await page.click(`${t} [aria-label="Go to previous page"]`);
  check((await firstId()) === 'PAY-001', 'datatable: previous page');

  // A row click outside the checkbox selects the row and reports it.
  await page.click(`${t} tbody tr:nth-child(2) td:nth-child(4)`);
  await page.waitForFunction(() => document.querySelector('#dt-last-click').textContent.includes('PAY-002'));
  check((await attr(`${t} tbody tr:nth-child(2)`, 'data-state')) === 'selected', 'datatable: row click selects');
  check((await page.textContent(`${t} .bz-data-table-status`)).trim() === '1 of 5 row(s) selected.', 'datatable: summary');
  await page.click(`${t} th button[role=checkbox]`);
  check((await page.textContent(`${t} .bz-data-table-status`)).trim() === '5 of 5 row(s) selected.', 'datatable: select all');
  await page.click(`${t} th button[role=checkbox]`);

  await page.fill(`${t} input[type=search]`, 'abe');
  await page.waitForFunction((s) => document.querySelectorAll(`${s} tbody tr`).length === 4, t);
  check((await page.$$(`${t} [aria-label="Go to page 2"]`)).length === 0, 'datatable: search leaves one page');
  await page.fill(`${t} input[type=search]`, '');

  // Column menu: hiding Email drops its header, and the menu stays open.
  await page.click(`${t} .bz-data-table-columns-trigger`);
  await page.waitForSelector('[role=menuitemcheckbox]');
  await page.click('[role=menuitemcheckbox]:has-text("Email")');
  check((await page.$$(`${t} thead th`)).length === 4, 'datatable: hidden column leaves the header');
  check((await page.$$('[role=menuitemcheckbox]')).length === 4, 'datatable: the menu stays open');
  await page.keyboard.press('Escape');
  await page.waitForFunction(() => !document.querySelector('[role=menuitemcheckbox]'));
  await shot('datatable', t);
  await page.click(`${t} .bz-data-table-columns-trigger`);
  await page.click('[role=menuitemcheckbox]:has-text("Email")');
  check((await page.$$(`${t} thead th`)).length === 5, 'datatable: the column comes back');
  await page.keyboard.press('Escape');
  await page.waitForFunction(() => !document.querySelector('[role=menuitemcheckbox]'));

  // Virtualized: only a window of the 2000 rows exists, and scrolling the box brings others in.
  const v = '#dt-virtual';
  const rows = (await page.$$(`${v} tbody tr[data-bz-virtual-index]`)).length;
  check(rows > 0 && rows < 60, `datatable: virtual window (${rows} rows)`);
  await page.$eval(`${v} [data-slot=table-container]`, (e) => { e.scrollTop = 40 * 1000; });
  await page.waitForSelector(`${v} tr[data-bz-virtual-index="1000"]`);
  check((await page.textContent(`${v} tr[data-bz-virtual-index="1000"] td`)).trim() === 'ROW-1001', 'datatable: virtual row content');
  await page.$eval(`${v} [data-slot=table-container]`, (e) => { e.scrollTop = 0; });
  await shot('datatable-virtual', v);
}

// ---- Radar and radial bar charts -------------------------------------------------------------
if (await has('Chart')) {
  check((await page.$$('#chart-radar polygon.bz-chart-radar-shape')).length === 2, 'radar: two shapes');
  const wedges = await page.$$('#chart-radar path.bz-chart-hit');
  check(wedges.length === 6, `radar: one hit wedge per month (${wedges.length})`);
  await wedges[1].hover();
  await page.waitForSelector('#chart-radar [data-slot=chart-tooltip]');
  check((await page.textContent('#chart-radar .bz-chart-tooltip-label')).trim() === 'Feb', 'radar: tooltip names the hovered spoke');
  check((await page.$$('#chart-radar circle.bz-chart-dot')).length === 2, 'radar: a dot per series');
  await page.mouse.move(0, 0);
  await page.waitForFunction(() => !document.querySelector('#chart-radar [data-slot=chart-tooltip]'));

  const bars = await page.$$('#chart-radial path.bz-chart-radial-bar');
  check(bars.length === 5, `radial: a ring per browser (${bars.length})`);
  const len = await page.$eval('#chart-radial path.bz-chart-radial-track', (p) => p.getTotalLength());
  check(len > 100, `radial: the track draws (${len})`);
  // A stroked arc's box centre is off the stroke: hover a point on the arc itself.
  await bars[0].scrollIntoViewIfNeeded();
  const at = await bars[0].evaluate((p) => {
    const pt = p.getPointAtLength(p.getTotalLength() / 2).matrixTransform(p.getScreenCTM());
    return { x: pt.x, y: pt.y };
  });
  await page.mouse.move(at.x, at.y);
  await page.waitForSelector('#chart-radial [data-slot=chart-tooltip]');
  check((await page.textContent('#chart-radial [data-slot=chart-tooltip]')).includes('Chrome'), 'radial: tooltip');
  await page.mouse.move(0, 0);
  await page.waitForTimeout(300);
  await shot('chart-radar', '#chart-radar');
  await shot('chart-radial', '#chart-radial');
}

// ---- CodeBlock: syntax highlighting and the buttons' tooltips --------------------------------------
if (await has('CodeBlock')) {
  const tokens = (sel, kind) => page.$$eval(`${sel} [data-token=${kind}]`, (es) => es.map((e) => e.textContent));
  check((await page.getAttribute('#code-program pre', 'class')).includes('bz-code-block-syntax'), 'codeblock: highlighted content has the syntax class');
  check((await tokens('#code-program', 'keyword')).includes('using'), 'codeblock: C# keyword');
  check((await tokens('#code-program', 'string')).includes('"#app"'), 'codeblock: C# string');
  const props = await tokens('#code-json', 'property');
  check(JSON.stringify(props) === JSON.stringify(['"name"', '"private"', '"port"', '"tags"']), `codeblock: JSON properties (${props})`);
  check((await tokens('#code-json', 'number')).join() === '5173', 'codeblock: JSON number');
  // A token is coloured differently from plain text, in both themes.
  const colours = () => page.evaluate(() => {
    const kw = document.querySelector('#code-program [data-token=keyword]');
    const plain = document.querySelector('#code-program [data-slot=code-block-line-content]');
    return [getComputedStyle(kw).color, getComputedStyle(plain).color];
  });
  let [kw, plain] = await colours();
  check(kw !== plain, `codeblock: keyword colour (${kw} vs ${plain})`);
  await page.click('#theme');
  [kw, plain] = await colours();
  check(kw !== plain, `codeblock: keyword colour, dark (${kw} vs ${plain})`);
  await page.click('#theme');
  check((await page.$$('#code-diff [data-token], #code-log [data-token]')).length === 0, 'codeblock: no language, no tokens');

  // Tooltips: hover names the button, a press closes it; the wrap tooltip follows the state.
  const tip = async () => (await page.textContent('[data-slot=tooltip-content]')).trim();
  await page.hover('#code-copy');
  await page.waitForSelector('[role=tooltip]');
  check((await tip()) === 'Copy', `codeblock: copy tooltip (${await tip()})`);
  await shot('codeblock-tooltip', '#code-program');
  await page.click('#code-copy');
  await page.waitForFunction(() => !document.querySelector('[role=tooltip]'));
  await page.mouse.move(0, 0);
  await page.waitForTimeout(400);
  await page.hover('#code-wrap');
  await page.waitForSelector('[role=tooltip]');
  const pressed = await page.getAttribute('#code-wrap', 'aria-pressed');
  check((await tip()) === (pressed === 'true' ? 'Stop wrapping lines' : 'Wrap lines'), `codeblock: wrap tooltip (${await tip()}, pressed ${pressed})`);
  await page.mouse.move(0, 0);
  await page.waitForFunction(() => !document.querySelector('[role=tooltip]'));
  // Keyboard focus opens it too.
  await page.focus('#code-copy');
  await page.keyboard.press('Shift+Tab');
  await page.waitForFunction(() => document.querySelector('#code-wrap').getAttribute('aria-describedby'), null, { timeout: 3000 })
    .catch(() => fail('codeblock: keyboard focus opens the wrap tooltip'));
  await page.keyboard.press('Escape');
  await page.waitForFunction(() => !document.querySelector('[role=tooltip]'));
  await shot('codeblock-json', '#code-json');
}


if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'heavy: failed' : 'heavy: ok');
