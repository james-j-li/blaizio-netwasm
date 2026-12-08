// The website's Data Grid page (/grid): BzDataGrid's keyboard model, sorting, filtering and search,
// column resize, pin and hide, editing with validation and undo, a range copied to the clipboard,
// grouping, the chart panel following the grid, a million rows scrolled to the end, dark mode, a
// phone, and reduced motion. Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/grid.mjs artifacts/site [screenshots-dir]
import { createServer } from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const root = process.argv[2] ?? 'artifacts/site';
const shots = process.argv[3];
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml', '.txt': 'text/plain' };

const exists = async (p) => { try { return (await stat(p)).isFile(); } catch { return false; } };
const server = createServer(async (req, res) => {
  let path = decodeURIComponent(new URL(req.url, 'http://x').pathname);
  if (path.endsWith('/')) path += 'index.html';
  let file = join(root, path);
  if (!(await exists(file))) {
    if (extname(path)) { res.writeHead(404).end(); return; }
    file = join(root, 'index.html');
  }
  res.writeHead(200, { 'content-type': types[extname(file)] ?? 'application/octet-stream' }).end(await readFile(file));
}).listen(0);
const base = `http://127.0.0.1:${server.address().port}`;

const browser = await chromium.launch();
const errors = [];
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const check = (ok, msg) => { if (!ok) fail(msg); };
const watch = (page) => {
  page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
  page.on('pageerror', (e) => errors.push(`${e.message} ${(e.stack ?? '').split('\n')[1]?.trim() ?? ''}`));
};
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
const step = async (name, run) => { try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}${detail(e)}`); } };
const shot = async (page, name, opts = {}) => { if (shots) await page.screenshot({ path: join(shots, `grid-${name}.png`), ...opts }); };
const frames = (page, n = 3) => page.evaluate(async (n) => { for (let i = 0; i < n; i++) await new Promise((r) => requestAnimationFrame(r)); }, n);

// Helpers over one grid, by the id of the element around it.
const grid = (id) => `#${id} [role=grid], #${id} [role=treegrid]`;
const header = (id, col) => `#${id} [role=columnheader][data-col="${col}"]`;
// The texts of one column in the rows on screen, top first (pooled rows are ordered by aria-rowindex).
const column = (page, id, col) => page.evaluate(([id, col]) => {
  const vp = document.querySelector(`#${id} [data-slot=grid-viewport]`).getBoundingClientRect();
  return [...document.querySelectorAll(`#${id} [data-slot=grid-row][aria-rowindex]`)]
    .map((r) => ({ r, b: r.getBoundingClientRect(), i: Number(r.getAttribute('aria-rowindex')) }))
    .filter(({ b }) => b.height > 0 && b.top + b.height / 2 > vp.top && b.top + b.height / 2 < vp.bottom)
    .sort((a, b) => a.i - b.i)
    .map(({ r }) => r.querySelector(`[role=gridcell][data-col="${col}"]`)?.textContent.trim())
    .filter((t) => t != null);
}, [id, col]);
const num = (t) => Number(String(t).replace(/[^0-9.\-]/g, ''));
// A cell by display row (0 is the first row under the header, aria-rowindex 2).
const cell = (id, col, row = 0) => `#${id} [data-slot=grid-row][aria-rowindex="${row + 2}"] [role=gridcell][data-col="${col}"]`;
// A plain click on a header's title (the filter and menu buttons and the histogram are elsewhere in it).
const clickHeader = async (page, id, col, modifiers = []) => {
  const t = `${header(id, col)} .bz-grid-htitle`;
  await page.locator(t).scrollIntoViewIfNeeded();
  const r = await page.$eval(t, (e) => { const b = e.getBoundingClientRect(); return { x: b.left + b.width / 2, y: b.top + b.height / 2 }; });
  for (const m of modifiers) await page.keyboard.down(m);
  await page.mouse.click(r.x, r.y);
  for (const m of modifiers) await page.keyboard.up(m);
};
const rowCount = (page, id) => page.evaluate((s) => Number(document.querySelector(s).getAttribute('aria-rowcount')) - 1, grid(id));

// ---- desktop ------------------------------------------------------------------------------------
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.grantPermissions(['clipboard-read', 'clipboard-write'], { origin: base });
const page = await context.newPage();
watch(page);
await page.goto(base + '/grid');
await page.waitForSelector('#grid-hero [role=gridcell][data-col=symbol]');
await frames(page);

await step('page', async () => {
  check((await page.title()).startsWith('Data Grid'), 'page: title');
  check((await rowCount(page, 'grid-hero')) === 100000, `page: ${await rowCount(page, 'grid-hero')} rows, not 100,000`);
  const dom = await page.evaluate(() => document.querySelectorAll('#grid-hero [role=gridcell]').length);
  check(dom > 0 && dom <= 900, `page: ${dom} cells in the DOM`);
  check(await page.isVisible('#grid-hero [data-slot=grid-sparkline]'), 'page: no sparkline');
  check(await page.isVisible('#grid-hero [data-slot=grid-chart]'), 'page: the chart panel is not open');
  await shot(page, 'hero-light', { fullPage: false });
});

await step('keyboard', async () => {
  await page.focus(grid('grid-hero'));
  await page.keyboard.press('ArrowDown');
  await page.keyboard.press('ArrowRight');
  const a = await page.getAttribute(grid('grid-hero'), 'aria-activedescendant');
  check(!!a, 'keyboard: no aria-activedescendant');
  const role = a && await page.evaluate((id) => document.getElementById(id)?.getAttribute('role'), a);
  check(role === 'gridcell', `keyboard: the active descendant ${a} is a ${role}`);
  await page.keyboard.press('ArrowDown');
  const b = await page.getAttribute(grid('grid-hero'), 'aria-activedescendant');
  check(b && b !== a, 'keyboard: ArrowDown did not move the active cell');
  check(await page.evaluate((s) => document.activeElement === document.querySelector(s), grid('grid-hero')), 'keyboard: focus left the grid');
});

await step('sort', async () => {
  await clickHeader(page, 'grid-hero', 'price');
  await page.waitForSelector(`${header('grid-hero', 'price')}[aria-sort=ascending]`);
  await frames(page);
  let prices = (await column(page, 'grid-hero', 'price')).map(num);
  check(prices.length > 5 && prices.every((p, i) => i === 0 || p >= prices[i - 1]), `sort: prices not ascending: ${prices.slice(0, 6)}`);
  await clickHeader(page, 'grid-hero', 'price');
  await page.waitForSelector(`${header('grid-hero', 'price')}[aria-sort=descending]`);
  await frames(page);
  prices = (await column(page, 'grid-hero', 'price')).map(num);
  check(prices.every((p, i) => i === 0 || p <= prices[i - 1]), `sort: prices not descending: ${prices.slice(0, 6)}`);
  // Shift adds a second key and keeps the first.
  await clickHeader(page, 'grid-hero', 'sector');
  await clickHeader(page, 'grid-hero', 'price', ['Shift']);
  await page.waitForSelector(`${header('grid-hero', 'price')}[aria-sort]`);
  check((await page.getAttribute(header('grid-hero', 'sector'), 'aria-sort')) === 'ascending', 'sort: Shift-click dropped the first key');
  await frames(page);
  const sectors = await column(page, 'grid-hero', 'sector');
  check(sectors.every((s, i) => i === 0 || s >= sectors[i - 1]), 'sort: sectors not ascending under a second key');
  await shot(page, 'sorted');
});

await step('search and filter', async () => {
  const before = await rowCount(page, 'grid-hero');
  const title = await page.textContent('#grid-hero [data-slot=grid-chart]');
  await page.fill('#grid-hero [data-slot=grid-search]', 'Labs');
  await page.waitForFunction(([s, n]) => Number(document.querySelector(s).getAttribute('aria-rowcount')) - 1 < n, [grid('grid-hero'), before]);
  await frames(page);
  const names = await column(page, 'grid-hero', 'name');
  check(names.length > 0 && names.every((t) => /labs/i.test(t)), `search: names ${names.slice(0, 3)} do not all match`);
  const searched = await rowCount(page, 'grid-hero');
  check(searched > 0 && searched < before, `search: ${searched} rows of ${before}`);
  // The chart follows the grid.
  await page.waitForFunction(([s, t]) => document.querySelector(s).textContent !== t, ['#grid-hero [data-slot=grid-chart]', title], { timeout: 5000 });

  // A number filter from the column's filter button: Price greater than 900.
  await page.hover(header('grid-hero', 'price'));
  await page.click(`#grid-hero button[aria-label="Filter Price"]`);
  const pop = '[data-slot=grid-filter]';
  await page.waitForSelector(pop);
  await shot(page, 'filter-popover');
  const op = await page.$(`${pop} select[aria-label=Condition]`);
  if (op) await op.selectOption({ label: await page.evaluate((s) => [...document.querySelectorAll(`${s} select[aria-label=Condition] option`)].map((o) => o.textContent).find((t) => /greater|>/i.test(t)), pop) });
  const input = (await page.$$(`${pop} input`)).find(Boolean);
  await input.fill('900');
  await input.press('Enter');
  await page.waitForFunction(([s, n]) => Number(document.querySelector(s).getAttribute('aria-rowcount')) - 1 < n, [grid('grid-hero'), searched]);
  await page.keyboard.press('Escape');
  await frames(page);
  const prices = (await column(page, 'grid-hero', 'price')).map(num);
  check(prices.length > 0 && prices.every((p) => p > 900), `filter: prices ${prices.slice(0, 5)} not over 900`);
  await shot(page, 'filtered');
  // Clear everything for the next steps.
  await page.fill('#grid-hero [data-slot=grid-search]', '');
  if (await page.isVisible('#grid-hero [data-slot=grid-clear-filters]')) await page.click('#grid-hero [data-slot=grid-clear-filters]');
  await page.waitForFunction((s) => Number(document.querySelector(s).getAttribute('aria-rowcount')) - 1 === 100000, grid('grid-hero'));
});

await step('resize, pin, hide', async () => {
  const h = header('grid-hero', 'name');
  const w0 = (await page.$eval(h, (e) => e.getBoundingClientRect().width));
  const handle = await page.$eval(`${h} [data-resize]`, (e) => { const r = e.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; });
  await page.mouse.move(handle.x, handle.y);
  await page.mouse.down();
  await page.mouse.move(handle.x + 40, handle.y, { steps: 4 });
  await page.mouse.move(handle.x + 80, handle.y, { steps: 4 });
  await page.mouse.up();
  await frames(page);
  const w1 = (await page.$eval(h, (e) => e.getBoundingClientRect().width));
  check(Math.abs(w1 - w0 - 80) < 6, `resize: ${w0} -> ${w1}, not +80`);
  const cellW = await page.$eval(`#grid-hero [role=gridcell][data-col=name]`, (e) => e.getBoundingClientRect().width);
  check(Math.abs(cellW - w1) < 2, `resize: cells are ${cellW} px under a ${w1} px header`);

  // Pin Country left from its column menu, then hide it.
  await page.hover(header('grid-hero', 'country'));
  await page.click('#grid-hero button[aria-label="Country column menu"]');
  await page.waitForSelector('[data-slot=grid-column-menu]');
  await page.click('[data-slot=grid-column-menu] [role=menuitem]:has-text("Pin left"), [data-slot=grid-column-menu] [role=menuitemradio]:has-text("Left")');
  await frames(page);
  const order = await page.$$eval('#grid-hero [role=columnheader][data-col]', (hs) => hs.sort((a, b) => a.getBoundingClientRect().left - b.getBoundingClientRect().left).map((e) => e.dataset.col));
  check(order.indexOf('country') >= 0 && order.indexOf('country') <= 2, `pin: Country is at ${order.indexOf('country')} (${order.slice(0, 4)})`);
  await page.hover(header('grid-hero', 'country'));
  await page.click('#grid-hero button[aria-label="Country column menu"]');
  await page.waitForSelector('[data-slot=grid-column-menu]');
  await page.click('[data-slot=grid-column-menu] [role=menuitem]:has-text("Hide")');
  await page.waitForSelector(header('grid-hero', 'country'), { state: 'detached' });
});

await step('range and copy', async () => {
  await page.evaluate((s) => { const v = document.querySelector(s); v.scrollTop = 0; v.scrollLeft = 0; }, '#grid-hero [data-slot=grid-viewport]');
  await frames(page);
  const a = await page.$eval(cell('grid-hero', 'name', 0), (e) => { const r = e.getBoundingClientRect(); return { x: r.left + 10, y: r.top + r.height / 2 }; });
  const b = await page.$eval(cell('grid-hero', 'sector', 2), (e) => { const r = e.getBoundingClientRect(); return { x: r.left + 10, y: r.top + r.height / 2 }; });
  await page.mouse.move(a.x, a.y);
  await page.mouse.down();
  await page.mouse.move((a.x + b.x) / 2, (a.y + b.y) / 2, { steps: 4 });
  await page.mouse.move(b.x, b.y, { steps: 4 });
  await page.mouse.up();
  await page.keyboard.press('Control+C');
  await page.waitForTimeout(200);
  const text = await page.evaluate(() => navigator.clipboard.readText());
  const lines = text.trim().split('\n');
  check(lines.length === 3 && lines.every((l) => l.split('\t').length === 2), `copy: clipboard has ${JSON.stringify(text.slice(0, 120))}`);
  const names = await column(page, 'grid-hero', 'name');
  check(lines[0]?.split('\t')[0] === names[0], `copy: first cell ${lines[0]?.split('\t')[0]}, not ${names[0]}`);
  await shot(page, 'range');
});

await step('group', async () => {
  await page.click('#grid-group-sector');
  await page.waitForSelector('#grid-hero [role=treegrid]');
  await page.waitForSelector('#grid-hero [data-slot=grid-row][aria-expanded]');
  const groups = await rowCount(page, 'grid-hero');
  check(groups === 12, `group: ${groups} rows, not 12 sectors`);
  await page.click('#grid-hero [data-slot=grid-row][aria-rowindex="2"] [data-toggle]');
  await page.waitForSelector('#grid-hero [data-slot=grid-row][aria-expanded=true]');
  check((await rowCount(page, 'grid-hero')) > 12, 'group: expanding added no rows');
  await shot(page, 'grouped');
  await page.click('#grid-group-sector');
  await page.waitForSelector('#grid-hero [role=grid]');
});

await step('edit and undo', async () => {
  await page.locator('#grid-edit').scrollIntoViewIfNeeded();
  const q = cell('grid-edit', 'quantity', 0);
  const before = (await page.textContent(q)).trim();
  await page.dblclick(q);
  const editor = '#grid-edit [data-slot=grid-editor-input]';
  await page.waitForSelector(editor);
  await page.fill(editor, '0');
  await page.press(editor, 'Enter');
  await page.waitForSelector('#grid-edit [data-slot=grid-editor] [role=alert]');
  check((await page.getAttribute(editor, 'aria-invalid')) === 'true', 'edit: the refused value is not marked invalid');
  await shot(page, 'edit-invalid');
  await page.fill(editor, before === '7' ? '8' : '7');
  await page.press(editor, 'Enter');
  await page.waitForSelector(editor, { state: 'detached' });
  const after = (await page.textContent(q)).trim();
  check(after === (before === '7' ? '8' : '7'), `edit: the cell shows ${after}`);
  check(!(await page.isDisabled('#grid-edit button[aria-label=Undo]')), 'edit: Undo is disabled after an edit');
  await page.focus(grid('grid-edit'));
  await page.keyboard.press('Control+Z');
  await page.waitForFunction(([s, v]) => document.querySelector(s)?.textContent.trim() === v,
    [cell('grid-edit', 'quantity', 0), before]);
  check(!(await page.isDisabled('#grid-edit button[aria-label=Redo]')), 'edit: Redo is disabled after an undo');
});

await step('wide', async () => {
  await page.locator('#grid-wide').scrollIntoViewIfNeeded();
  const vp = '#grid-wide [data-slot=grid-viewport]';
  await page.evaluate((s) => { const v = document.querySelector(s); v.scrollLeft = v.scrollWidth; }, vp);
  await page.waitForSelector('#grid-wide [role=columnheader][data-col=c199]');
  const cells = await page.evaluate(() => document.querySelectorAll('#grid-wide [role=gridcell]').length);
  check(cells <= 900, `wide: ${cells} cells in the DOM for 200 columns`);
  check(await page.isVisible('#grid-wide [role=columnheader][data-col=id]'), 'wide: the pinned id column scrolled away');
});

await step('a million rows', async () => {
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.click('#grid-size-1m');
  await page.waitForFunction((s) => Number(document.querySelector(s).getAttribute('aria-rowcount')) - 1 === 1000000, grid('grid-hero'), { timeout: 60000 });
  const vp = '#grid-hero [data-slot=grid-viewport]';
  await page.locator('#grid-hero').scrollIntoViewIfNeeded();
  await page.evaluate((s) => { const v = document.querySelector(s); v.scrollTop = v.scrollHeight; }, vp);
  await frames(page, 6);
  const last = await page.evaluate(() => Math.max(...[...document.querySelectorAll('#grid-hero [data-slot=grid-row][aria-rowindex]')].map((r) => Number(r.getAttribute('aria-rowindex')))));
  check(last === 1000001, `1M: the last row shown is ${last - 1}`);
  const blank = await page.evaluate((s) => {
    const b = document.querySelector(s).getBoundingClientRect();
    return !document.elementFromPoint(b.left + b.width / 2, b.bottom - 40)?.closest('[role=gridcell]');
  }, vp);
  check(!blank, '1M: nothing drawn at the bottom of the viewport');
  await shot(page, '1m-end');
  await page.evaluate((s) => { document.querySelector(s).scrollTop = 0; }, vp);
  await page.click('#grid-size-100k');
  await page.waitForFunction((s) => Number(document.querySelector(s).getAttribute('aria-rowcount')) - 1 === 100000, grid('grid-hero'), { timeout: 60000 });
});

await step('dark', async () => {
  await page.evaluate(() => { document.documentElement.classList.add('dark'); window.scrollTo(0, 0); });
  await frames(page, 4);
  const bg = await page.$eval('#grid-hero [data-slot=grid]', (e) => getComputedStyle(e).backgroundColor);
  const fg = await page.$eval('#grid-hero [role=gridcell][data-col=name]', (e) => getComputedStyle(e).color);
  check(bg !== 'rgb(255, 255, 255)', `dark: the grid is still white (${bg})`);
  check(fg !== 'rgb(0, 0, 0)', `dark: text is black (${fg})`);
  await shot(page, 'hero-dark');
  await page.locator('#grid-edit').scrollIntoViewIfNeeded();
  await shot(page, 'edit-dark');
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
});

await step('leave', async () => {
  await page.click('header nav a[href$="components"]');
  await page.waitForSelector('#components-grid');
  check((await page.evaluate(() => globalThis.bzGrid?.surfaces?.size ?? 0)) === 0, 'leave: grid surfaces left after leaving the page');
});
await context.close();

// ---- phone --------------------------------------------------------------------------------------
const phone = await browser.newPage({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
watch(phone);
await step('phone', async () => {
  await phone.goto(base + '/grid');
  await phone.waitForSelector('#grid-hero [role=gridcell][data-col=symbol]');
  await frames(phone);
  const over = await phone.evaluate(() => document.documentElement.scrollWidth - innerWidth);
  check(over <= 0, `phone: the page scrolls ${over} px sideways`);
  const g = await phone.$eval('#grid-hero [data-slot=grid-root]', (e) => e.getBoundingClientRect());
  const side = await phone.$eval('#grid-hero [data-slot=grid-side]', (e) => e.getBoundingClientRect());
  check(side.top >= g.bottom - 1, `phone: the chart panel is not below the grid (${side.top} < ${g.bottom})`);
  check(side.right <= 391, 'phone: the chart panel is wider than the screen');
  await shot(phone, 'phone', { fullPage: false });
  await phone.evaluate(() => document.documentElement.classList.add('dark'));
  await frames(phone);
  await shot(phone, 'phone-dark', { fullPage: false });
});
await phone.close();

// ---- reduced motion -----------------------------------------------------------------------------
const calm = await browser.newPage({ viewport: { width: 1280, height: 800 }, reducedMotion: 'reduce' });
watch(calm);
await step('reduced motion', async () => {
  await calm.goto(base + '/grid');
  await calm.waitForSelector('#grid-hero [role=gridcell][data-col=symbol]');
  await clickHeader(calm, 'grid-hero', 'change');
  await frames(calm, 2);
  const running = await calm.evaluate(() => document.getAnimations()
    .filter((a) => a.playState === 'running' && a.effect?.target?.closest?.('[data-slot=grid]'))
    .map((a) => `${a.animationName ?? a.transitionProperty ?? a.id ?? 'animation'} on ${a.effect.target.getAttribute('data-slot') ?? a.effect.target.className}`));
  check(running.length === 0, `reduced motion: animations running in the grid after a sort: ${running.join(', ')}`);
});
await calm.close();

if (errors.length) fail('console errors:\n' + [...new Set(errors)].join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'grid: failed' : 'grid: ok');
