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

  // Column layout: resize, move and pin (ts/dataTable.ts createColumns), by mouse and by keys.
  const c = '#dt-columns';
  await page.waitForSelector(`${c} table[data-bz-columns][data-bz-sized]`);
  const keys = () => page.$$eval(`${c} thead th[data-bz-column]`, (ths) => ths.map((th) => th.dataset.bzColumn).join(','));
  const stateHas = (text) => page.waitForFunction((t) => document.querySelector('#dt-columns-state').textContent.includes(t), text);
  const widthOf = (key) => page.$eval(`${c} thead th[data-bz-column="${key}"]`, (th) => Math.round(th.getBoundingClientRect().width));
  check(await keys() === 'Id,Status,Email,Method,Amount', `datatable columns: declared order (${await keys()})`);
  check(await attr(`${c} thead th[data-bz-column=Id]`, 'data-pinned') === 'start', 'datatable columns: Id pinned to the start');
  check(await attr(`${c} thead th[data-bz-column=Amount]`, 'data-pinned') === 'end', 'datatable columns: Amount pinned to the end');
  check((await page.$$(`${c} thead th[data-bz-column=Amount] [data-bz-resizer]`)).length === 0, 'datatable columns: Amount opts out of resizing');
  check(Math.abs(await widthOf('Status') - 130) <= 1, `datatable columns: Width=130 laid out (${await widthOf('Status')})`);
  // The column menu is for touch: a mouse page shows none.
  check(!(await page.isVisible(`${c} [data-slot=data-table-column-menu]`)), 'datatable columns: no column menu for a mouse');

  // Drag the Status header's end edge 60px.
  await page.$eval(c, (e) => e.scrollIntoView({ block: 'center' }));
  const grip = await page.$(`${c} thead th[data-bz-column=Status] [data-bz-resizer]`);
  const gb = await grip.boundingBox();
  await page.mouse.move(gb.x + gb.width / 2, gb.y + gb.height / 2);
  await page.mouse.down();
  for (let i = 1; i <= 6; i++) await page.mouse.move(gb.x + gb.width / 2 + i * 10, gb.y + gb.height / 2);
  await page.mouse.up();
  await page.waitForFunction(() => /Status 1[89]\dpx/.test(document.querySelector('#dt-columns-state').textContent));
  check(Math.abs(await widthOf('Status') - 190) <= 3, `datatable columns: dragged to about 190px (${await widthOf('Status')})`);

  // Keys on a focused header: Method has no sort button, so the header is the tab stop.
  await page.focus(`${c} thead th[data-bz-column=Method]`);
  await page.keyboard.press('Alt+Shift+ArrowRight');
  await stateHas('Method 130px');
  await page.keyboard.press('Control+Shift+ArrowLeft');
  await stateHas('Order: Id, Status, Method, Email, Amount');
  check(await keys() === 'Id,Status,Method,Email,Amount', `datatable columns: Ctrl+Shift+Left moved Method (${await keys()})`);
  await page.waitForTimeout(200);
  check(await page.evaluate(() => document.activeElement?.closest('th')?.dataset.bzColumn) === 'Method', 'datatable columns: focus follows the moved column');
  const firstRow = await page.$$eval(`${c} tbody tr:first-child td`, (tds) => tds.map((td) => td.textContent.trim()));
  check(['Card', 'Invoice', 'Transfer'].includes(firstRow[2]), `datatable columns: cells follow the header (${firstRow.join('|')})`);
  // A pinned column cannot leave its group.
  await page.focus(`${c} thead th[data-bz-column=Id] button`);
  await page.keyboard.press('Control+Shift+ArrowRight');
  await page.waitForTimeout(300);
  check(await keys() === 'Id,Status,Method,Email,Amount', 'datatable columns: a pinned column stays in its group');

  // Drag a header: Status over Email's far half (the live move slides the others out of its way).
  const from = await (await page.$(`${c} thead th[data-bz-column=Status]`)).boundingBox();
  const to = await (await page.$(`${c} thead th[data-bz-column=Email]`)).boundingBox();
  const y = from.y + from.height / 2;
  await page.mouse.move(from.x + 20, y);
  await page.mouse.down();
  for (let i = 1; i <= 12; i++) await page.mouse.move(from.x + 20 + ((to.x + to.width * 0.8 - from.x - 20) * i) / 12, y);
  await page.mouse.up();
  await stateHas('Order: Id, Method, Email, Status, Amount');
  check(await keys() === 'Id,Method,Email,Status,Amount', `datatable columns: a header drag moved Status (${await keys()})`);
  await shot('datatable-columns', c);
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
// ---- DataTable columns on a phone: the column menu, 44px targets, no page wider than the screen --
if (await has('DataTable')) {
  const ctx = await browser.newContext({ viewport: { width: 360, height: 780 }, isMobile: true, hasTouch: true, deviceScaleFactor: 2 });
  const phone = await ctx.newPage();
  phone.on('pageerror', (e) => errors.push(String(e)));
  await phone.goto(url);
  const c = '#dt-columns';
  await phone.waitForSelector(`${c} table[data-bz-columns]`);
  await phone.$eval(c, (e) => e.scrollIntoView({ block: 'center' }));
  const wide = await phone.evaluate(() => document.documentElement.scrollWidth);
  check(wide <= 360, `datatable phone: the page is no wider than the screen (${wide})`);
  const pkeys = () => phone.$$eval(`${c} thead th[data-bz-column]`, (ths) => ths.map((th) => th.dataset.bzColumn).join(','));
  const stateHas = (text) => phone.waitForFunction((t) => document.querySelector('#dt-columns-state').textContent.includes(t), text);
  const menu = `${c} thead th[data-bz-column=Status] [data-slot=data-table-column-menu]`;
  check(await phone.isVisible(menu), 'datatable phone: the header has a column menu');
  const mb = await (await phone.$(menu)).boundingBox();
  check(mb.width >= 44 && mb.height >= 44, `datatable phone: the menu button is 44px (${mb.width}x${mb.height})`);
  await phone.tap(menu);
  await phone.waitForSelector('[data-column-action=later]');
  // Layout height, not the box on screen: the menu opens with a short zoom from 95%.
  const ih = await phone.$eval('[data-column-action=later]', (e) => e.offsetHeight);
  check(ih >= 44, `datatable phone: a menu item is 44px tall (${ih})`);
  await phone.tap('[data-column-action=later]');
  await stateHas('Order: Id, Email, Status, Method, Amount');
  check(await pkeys() === 'Id,Email,Status,Method,Amount', `datatable phone: Move later (${await pkeys()})`);
  const before = await phone.$eval(`${c} thead th[data-bz-column=Status]`, (th) => th.getBoundingClientRect().width);
  await phone.tap(menu);
  await phone.waitForSelector('[data-column-action=wider]');
  await phone.tap('[data-column-action=wider]');
  await phone.waitForFunction(() => /Status \d+px/.test(document.querySelector('#dt-columns-state').textContent));
  await phone.waitForTimeout(100);
  const after = await phone.$eval(`${c} thead th[data-bz-column=Status]`, (th) => th.getBoundingClientRect().width);
  check(after >= before + 30, `datatable phone: Wider (${before} -> ${after})`);
  await phone.tap(menu);
  await phone.waitForSelector('[data-column-action=reset]:not([data-disabled])');
  await phone.tap('[data-column-action=reset]');
  await phone.waitForFunction(() => !/Status \d+px/.test(document.querySelector('#dt-columns-state').textContent));
  // Pinned: scrolled sideways, Id keeps to the start edge and Amount to the end.
  const box = `${c} [data-slot=table-container]`;
  check(await phone.$eval(box, (e) => e.scrollWidth > e.clientWidth), 'datatable phone: the table scrolls sideways');
  await phone.$eval(box, (e) => { e.scrollLeft = 150; });
  await phone.waitForTimeout(150);
  const edges = await phone.$eval(box, (e) => {
    const r = e.getBoundingClientRect();
    const id = e.querySelector('tbody tr td[data-pinned=start]').getBoundingClientRect();
    const amount = e.querySelector('tbody tr td[data-pinned=end]').getBoundingClientRect();
    return { start: Math.round(id.left - r.left), end: Math.round(r.right - amount.right) };
  });
  check(Math.abs(edges.start) <= 2 && edges.end >= -2 && edges.end <= 20, `datatable phone: pinned cells stay at the edges (${JSON.stringify(edges)})`);
  if (shots) await phone.screenshot({ path: join(shots, 'heavy-datatable-columns-phone.png') });
  await ctx.close();
}

await browser.close();
server.close();
console.log(process.exitCode ? 'heavy: failed' : 'heavy: ok');
