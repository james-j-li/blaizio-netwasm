// Browser checks for BzDataTable editing (the gallery's "DataTable editing" section): the keyboard
// grid of ts/dataTable.ts against the .NET side, in the four edit modes, with a mouse and keys on a
// desktop and by real touch on a phone. Usage (from the repo root, after publishing the gallery):
//   node tests/e2e/table-edit.mjs artifacts/gallery [screenshots-dir]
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
const errors = [];
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const check = (cond, msg) => { if (!cond) fail(msg); };

const cellOf = (table, row, col) => `${table} tbody tr[data-bz-row-index="${row}"] td:nth-child(${col})`;
const text = async (page, sel) => (await page.textContent(sel)).trim();
const statusIs = (page, id, prefix) =>
  page.waitForFunction(([s, p]) => document.querySelector(s).textContent.startsWith(p), [id, prefix], { timeout: 10000 });
// A surface opens with a short zoom: measure it once its animations have ended.
const settled = (page, sel) => page.waitForFunction((s) => {
  const el = document.querySelector(s);
  return el && el.getAnimations({ subtree: true }).every((a) => a.playState !== 'running');
}, sel);

// ---- desktop: mouse and keys ---------------------------------------------------------------------
{
  const page = await browser.newPage({ viewport: { width: 1100, height: 900 } });
  page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
  page.on('pageerror', (e) => errors.push(String(e)));
  await page.goto(url);
  await page.waitForSelector('#dte-cell table[role=grid]');

  // Cell mode: typing over a cell replaces it, Enter commits and moves down.
  const t = '#dte-cell';
  await page.click(cellOf(t, 0, 1));
  await page.keyboard.type('Zed keyboard');
  check((await page.$$(`${t} [data-bz-cell-editor=text]`)).length === 1, 'cell: typing opens the text editor');
  await page.keyboard.press('Enter');
  await statusIs(page, '#dte-cell-status', 'Name of Zed keyboard');
  check(await text(page, cellOf(t, 0, 1)) === 'Zed keyboard', 'cell: the typed value is written');
  check(await page.evaluate(() => document.activeElement?.closest('tr')?.dataset.bzRowIndex) === '1', 'cell: Enter moves down a row');
  check((await page.$$(`${t} [data-bz-cell-editor]`)).length === 0, 'cell: the editor closes on commit');

  // A double-click opens the number field; a refused value keeps it open with the column's message.
  await page.dblclick(cellOf(t, 1, 3));
  await page.waitForSelector(`${t} [data-bz-cell-editor=number] input`);
  check(await page.evaluate(() => document.activeElement?.value) === '299', 'cell: the number field holds the value');
  await page.keyboard.press('Control+a');
  await page.keyboard.type('0');
  await page.keyboard.press('Enter');
  await page.waitForSelector(`${t} .bz-table-cell-error`);
  check(await text(page, `${t} .bz-table-cell-error`) === 'Price must be above zero.', 'cell: Validate refuses the value');
  check(await page.getAttribute(`${t} [data-bz-cell-editor=number] input`, 'aria-invalid') === 'true', 'cell: the field is marked invalid');
  if (shots) await page.screenshot({ path: join(shots, 'table-edit-cell-error.png'), clip: await (await page.$(t)).boundingBox() });
  await page.keyboard.press('Escape');
  await page.waitForFunction((s) => !document.querySelector(`${s} [data-bz-cell-editor]`), t);
  check(await text(page, cellOf(t, 1, 3)) === '$299.00', 'cell: Escape keeps the old value');

  // Typing over a pick list opens it on the matching option; Enter picks it.
  await page.click(cellOf(t, 2, 2));
  await page.keyboard.type('h');
  await page.waitForSelector(`${t} [data-bz-cell-editor=select] [aria-expanded=true]`);
  await page.keyboard.press('Enter');
  await statusIs(page, '#dte-cell-status', 'Category of Setup call: Service to Hardware');

  // Space flips a switch cell in place.
  await page.click(cellOf(t, 2, 6));
  await page.keyboard.press('ArrowRight');
  await page.keyboard.press('Space');
  await statusIs(page, '#dte-cell-status', 'Listed of Setup call: False to True');
  check(await page.getAttribute(`${cellOf(t, 2, 7)} [role=switch]`, 'aria-checked') === 'true', 'cell: Space flips the switch');

  // A block pasted from a spreadsheet fills down from the cell, as one edit.
  await page.click(cellOf(t, 2, 4));
  await page.evaluate(() => {
    const data = new DataTransfer();
    data.setData('text/plain', '5\n6');
    document.activeElement.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
  });
  await statusIs(page, '#dte-cell-status', 'Paste: 2 cells changed');
  check(await text(page, cellOf(t, 2, 4)) === '5' && await text(page, cellOf(t, 3, 4)) === '6', 'cell: the paste fills two rows');

  // A date cell opens its calendar from a double-click.
  await page.dblclick(cellOf(t, 0, 5));
  await page.waitForSelector(`${t} [data-bz-cell-editor=date]`);
  await page.waitForSelector('[data-slot=popover-content]');
  if (shots) await page.screenshot({ path: join(shots, 'table-edit-date.png') });
  await page.keyboard.press('Escape');
  await page.waitForFunction(() => !document.querySelector('[data-slot=popover-content]'));
  await page.keyboard.press('Escape');
  await page.waitForFunction((s) => !document.querySelector(`${s} [data-bz-cell-editor]`), t);

  // Row mode with the edit-actions column: Edit opens the row's editors, Save spins while OnEdit runs.
  const r = '#dte-row';
  const row = (i) => `${r} tbody tr[data-bz-row-index="${i}"]`;
  await page.click(`${row(1)} button[aria-label=Edit]`);
  await page.waitForSelector(`${row(1)}[data-editing]`);
  check((await page.$$(`${row(1)} [data-bz-cell-editor]`)).length === 4, 'row: every editable cell opens');
  check(await page.evaluate(() => document.activeElement?.getAttribute('aria-label')) === 'Name', 'row: focus in the first editor');
  await page.keyboard.press('Control+a');
  await page.keyboard.type('Lucas F.');
  if (shots) await page.screenshot({ path: join(shots, 'table-edit-row.png'), clip: await (await page.$(r)).boundingBox() });
  await page.click(`${row(1)} button[aria-label=Save]`);
  await page.waitForSelector(`${row(1)} button[aria-label=Save][aria-busy=true]`);
  await statusIs(page, '#dte-row-status', 'Saved Lucas F.: 1 field(s) changed.');
  await page.waitForFunction((s) => !document.querySelector(`${s}[data-editing]`), row(1));

  // Enter opens the row from the keyboard; an invalid value keeps it open; Escape cancels.
  await page.click(cellOf(r, 0, 4));
  await page.keyboard.press('Enter');
  await page.waitForSelector(`${row(0)}[data-editing]`);
  await page.keyboard.press('Control+a');
  await page.keyboard.type('99');
  await page.keyboard.press('Enter');
  await page.waitForSelector(`${r} .bz-table-cell-error`);
  check(await text(page, `${r} .bz-table-cell-error`) === 'Hours must be from 1 to 60.', 'row: Validate keeps the row open');
  await page.keyboard.press('Escape');
  await page.waitForFunction((s) => !document.querySelector(`${s} tr[data-editing]`), r);
  check(await text(page, cellOf(r, 0, 4)) === '40', 'row: Escape keeps the old value');

  // Dialog mode: a double-click opens the row's form, focused on the field of the cell.
  const d = '#dte-dialog';
  await page.dblclick(cellOf(d, 1, 2));
  await page.waitForSelector('[role=dialog] form.bz-data-table-edit-form');
  await settled(page, '[role=dialog]');
  check(await page.evaluate(() => document.activeElement?.value) === 'Lucas Ferreira', 'dialog: focus on the double-clicked field');
  await page.fill('[role=dialog] form textarea', 'Yearly billing from March.');
  if (shots) await page.screenshot({ path: join(shots, 'table-edit-dialog.png') });
  await page.click('[role=dialog] button[type=submit]');
  await page.waitForFunction(() => !document.querySelector('[role=dialog]'));
  check(await text(page, '#dte-dialog-status') === 'Saved Blue Harbor: Notes.', 'dialog: Save raises OnEdit with the changed column');

  // A changed form asks before closing.
  await page.dblclick(cellOf(d, 0, 2));
  await page.waitForSelector('[role=dialog] form.bz-data-table-edit-form');
  await settled(page, '[role=dialog]');
  await page.fill('[role=dialog] form input[aria-invalid], [role=dialog] form input', 'Changed');
  await page.click('[role=dialog] [data-bz-edit-cancel]');
  await page.waitForSelector('.bz-data-table-edit-confirm');
  await page.click('.bz-data-table-edit-confirm button:has-text("Discard")');
  await page.waitForFunction(() => !document.querySelector('[role=dialog]'));
  check(await text(page, cellOf(d, 0, 1)) === 'Northwind Studio', 'dialog: Discard keeps the row as it was');

  // Drawer mode: Next saves and opens the next row in the same drawer.
  const w = '#dte-drawer';
  await page.click(`${w} tbody tr[data-bz-row-index="0"] button[aria-label=Edit]`);
  await page.waitForSelector('[data-slot=sheet-content] form.bz-data-table-edit-form');
  await settled(page, '[data-slot=sheet-content]');
  if (shots) await page.screenshot({ path: join(shots, 'table-edit-drawer.png') });
  await page.fill('[data-slot=sheet-content] input[role=spinbutton]', '50');
  await page.click('[data-slot=sheet-content] button[aria-label="Next row"]');
  await statusIs(page, '#dte-drawer-status', 'Saved Northwind Studio: Seats.');
  await page.waitForFunction(() => document.querySelector('[data-slot=sheet-content] form input')?.value === 'Blue Harbor');
  check(await text(page, cellOf(w, 0, 4)) === '50', 'drawer: Next wrote the row');
  await page.keyboard.press('Escape');
  await page.waitForFunction(() => !document.querySelector('[data-slot=sheet-content]') && !history.state?.bzSheet);

  await page.close();
}

// ---- phone: real touch ----------------------------------------------------------------------------
{
  const ctx = await browser.newContext({ viewport: { width: 360, height: 780 }, isMobile: true, hasTouch: true, deviceScaleFactor: 2 });
  const phone = await ctx.newPage();
  phone.on('pageerror', (e) => errors.push(String(e)));
  await phone.goto(url);
  await phone.waitForSelector('#dte-cell table[role=grid]');
  await phone.$eval('#dte-cell', (e) => e.scrollIntoView({ block: 'center' }));
  const wide = () => phone.evaluate(() => document.documentElement.scrollWidth);
  check(await wide() <= 360, `phone: the page is no wider than the screen (${await wide()})`);

  // A cell is a 44px target; a double tap edits it in place.
  const c = cellOf('#dte-cell', 1, 1);
  const ch = await phone.$eval(c, (e) => e.getBoundingClientRect().height);
  check(ch >= 44, `phone: a cell is 44px tall (${ch})`);
  await phone.tap(c);
  await phone.waitForTimeout(80);
  await phone.tap(c);
  await phone.waitForSelector('#dte-cell [data-bz-cell-editor=text] input');
  check(await phone.evaluate(() => document.activeElement?.getAttribute('aria-label')) === 'Name', 'phone: a double tap edits the cell');
  if (shots) await phone.screenshot({ path: join(shots, 'table-edit-phone-cell.png') });
  await phone.keyboard.press('Escape');
  await phone.waitForFunction(() => !document.querySelector('#dte-cell [data-bz-cell-editor]'));

  // Row mode: the edit actions are 44px and a tap opens the row.
  const r = '#dte-row tbody tr[data-bz-row-index="2"]';
  await phone.$eval(r, (e) => e.scrollIntoView({ block: 'center' }));
  const eb = await (await phone.$(`${r} button[aria-label=Edit]`)).boundingBox();
  check(eb.width >= 44 && eb.height >= 44, `phone: Edit is 44px (${eb.width}x${eb.height})`);
  await phone.tap(`${r} button[aria-label=Edit]`);
  await phone.waitForSelector(`${r}[data-editing]`);
  for (const label of ['Save', 'Cancel']) {
    const b = await (await phone.$(`${r} button[aria-label=${label}]`)).boundingBox();
    check(b.width >= 44 && b.height >= 44, `phone: ${label} is 44px (${b.width}x${b.height})`);
  }
  await phone.tap(`${r} button[aria-label=Cancel]`);
  await phone.waitForFunction((s) => !document.querySelector(`${s}[data-editing]`), r);
  check(await wide() <= 360, `phone: no wider with a row open (${await wide()})`);

  // The drawer fills the screen; its buttons and fields are 44px; Save writes the row.
  const w = '#dte-drawer tbody tr[data-bz-row-index="1"]';
  await phone.$eval(w, (e) => e.scrollIntoView({ block: 'center' }));
  await phone.tap(`${w} button[aria-label=Edit]`);
  await phone.waitForSelector('[data-slot=sheet-content] form');
  await settled(phone, '[data-slot=sheet-content]');
  const sb = await (await phone.$('[data-slot=sheet-content]')).boundingBox();
  check(sb.x >= 0 && sb.x + sb.width <= 360, `phone: the drawer fits the screen (${JSON.stringify(sb)})`);
  const small = await phone.$$eval('[data-slot=sheet-content] :is(button, input:not([type=hidden]))', (els) => els
    .filter((e) => !e.closest('[hidden], .sr-only'))
    .map((e) => {
      const b = e.getBoundingClientRect();
      // A switch takes presses from the area around it (its ::after).
      const after = getComputedStyle(e, '::after');
      const h = e.matches('[role=switch]') ? b.height - 2 * parseFloat(after.top) : b.height;
      return { name: e.getAttribute('aria-label') ?? e.textContent.trim(), h: Math.round(h) };
    })
    .filter((x) => x.h < 44));
  check(small.length === 0, `phone: the drawer's targets are 44px (${JSON.stringify(small)})`);
  if (shots) await phone.screenshot({ path: join(shots, 'table-edit-phone-drawer.png') });
  await phone.fill('[data-slot=sheet-content] form input', 'Blue Harbor AS');
  await phone.tap('[data-slot=sheet-content] button[type=submit]');
  await phone.waitForFunction(() => !document.querySelector('[data-slot=sheet-content]') && !history.state?.bzSheet);
  check(await text(phone, cellOf('#dte-drawer', 1, 1)) === 'Blue Harbor AS', 'phone: the drawer saved the row');

  // The dialog fits the screen with its margin.
  const d = '#dte-dialog tbody tr[data-bz-row-index="0"]';
  await phone.$eval(d, (e) => e.scrollIntoView({ block: 'center' }));
  await phone.tap(`${d} button[aria-label=Edit]`);
  await phone.waitForSelector('[role=dialog] form');
  await settled(phone, '[role=dialog]');
  const db = await (await phone.$('[role=dialog]')).boundingBox();
  check(db.x >= 0 && db.x + db.width <= 360 && db.y >= 0 && db.y + db.height <= 780, `phone: the dialog fits the screen (${JSON.stringify(db)})`);
  check(await wide() <= 360, `phone: no wider with the dialog open (${await wide()})`);
  if (shots) await phone.screenshot({ path: join(shots, 'table-edit-phone-dialog.png') });
  await phone.tap('[role=dialog] [data-bz-edit-cancel]');
  await phone.waitForFunction(() => !document.querySelector('[role=dialog]'));
  await ctx.close();
}

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'table-edit: failed' : 'table-edit: ok');
