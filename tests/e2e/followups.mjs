// Exercises the round-2 follow-ups in the published gallery: script results (the bridge itself, the
// Kbd platform probe, Resizable reading the document order back) and the families built on them.
// Fails on any console error. Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/followups.mjs artifacts/gallery [screenshots-dir]
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const root = process.argv[2] ?? 'artifacts/gallery';
const shots = process.argv[3];
const bridgeSource = await readFile(join(dirname(fileURLToPath(import.meta.url)), '../../src/BlaizioNw.Browser/bridge.mjs'), 'utf8');
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json' };

const server = createServer(async (req, res) => {
  let path = decodeURIComponent(new URL(req.url, 'http://x').pathname);
  if (path === '/bridge-under-test.mjs') {
    res.writeHead(200, { 'content-type': 'text/javascript' }).end(bridgeSource);
    return;
  }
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
// A Mac, as far as the page can tell: the Kbd chips should label themselves with glyphs.
const context = await browser.newContext({ viewport: { width: 1000, height: 800 } });
await context.addInitScript(() => {
  Object.defineProperty(Navigator.prototype, 'platform', { get: () => 'MacIntel' });
  Object.defineProperty(Navigator.prototype, 'userAgentData', { get: () => ({ platform: 'macOS' }) });
});
const page = await context.newPage();
const errors = [];
page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', (e) => errors.push(String(e)));
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const attr = (sel, name) => page.locator(sel).first().getAttribute(name);
const expect = async (what, actual, wanted) => {
  const value = await actual;
  if (JSON.stringify(value) !== JSON.stringify(wanted)) fail(`${what}: got ${JSON.stringify(value)}, wanted ${JSON.stringify(wanted)}`);
};
const until = async (what, fn, arg) => {
  try { await page.waitForFunction(fn, arg, { timeout: 4000 }); } catch { fail(what); }
};

await page.goto(url);
await page.waitForSelector('[data-section]');

// ---- the bridge: results come back through the dispatcher -------------------------------------
// The source file, loaded beside the app's own copy: it resolves modules against the same base.
const bridge = await page.evaluate(async () => {
  const b = await import('/bridge-under-test.mjs');
  const answers = new Map();
  b.onDispatch((json) => { const m = JSON.parse(json); if ('result' in m) answers.set(m.result, m.value); });
  const wait = (id) => new Promise((resolve) => {
    const poll = () => (answers.has(id) ? resolve(answers.get(id)) : setTimeout(poll, 10));
    poll();
  });
  const out = {};
  let sync = true;
  b.callAsync('hotkeys', 'getPlatform', '[]', null, null, null, 1);
  out.answeredLater = sync && !answers.has(1);
  sync = false;
  out.platform = await wait(1);
  // A handle made while its module loads: the call is queued, then answered.
  const h = b.create('hotkeys', 'getPlatform', '[]', null, null, null);
  b.invokeAsync(h, 'toUpperCase', '[]', null, null, null, 2);
  out.queued = await wait(2);
  b.invokeAsync(h, 'slice', '[1,3]', null, null, null, 3);
  out.direct = await wait(3);
  b.invokeAsync(9999, 'anything', '[]', null, null, null, 4);
  out.unknownHandle = await wait(4);
  // More than three elements: staged, then passed as lists.
  const host = document.createElement('div');
  const [p1, hA, p2, p3, hB] = ['p', 'h', 'p', 'p', 'h'].map(() => host.appendChild(document.createElement('div')));
  document.body.appendChild(host);
  for (const el of [p3, p1, p2, hB, hA]) b.stageElement(el);
  b.callAsync('resizable', 'readPanelOrder',
    JSON.stringify([[{ $bzEl: 0 }, { $bzEl: 1 }, { $bzEl: 2 }], [{ $bzEl: 3 }, { $bzEl: 4 }]]), null, null, null, 5);
  out.order = await wait(5);
  host.remove();
  return out;
});
await expect('bridge answers after the call returns', bridge.answeredLater, true);
await expect('callAsync result', bridge.platform, 'mac');
await expect('invokeAsync queued before the object existed', bridge.queued, 'MAC');
await expect('invokeAsync on a live object', bridge.direct, 'ac');
await expect('invokeAsync on an unknown handle', bridge.unknownHandle, null);
// Asked [p3, p1, p2] and handles [hB, hA]: document order is p1, p2, p3 -> [1, 2, 0]; hB follows p3 (0), hA follows p1 (1).
await expect('readPanelOrder through staged elements', bridge.order, [1, 2, 0, 0, 1]);

// ---- Kbd: the chip asks the platform and relabels itself ----------------------------------------
await until('kbd did not switch to the Mac label', () => document.querySelector('#kbd-hotkey')?.textContent === '⌘K');
await expect('kbd arrows on a Mac', page.locator('#kbd-hotkey ~ * kbd, #kbd-hotkey').first().innerText(), '⌘K');

// ---- Resizable: a panel that appears first is put in its place ----------------------------------
await page.click('#resizable-outline-toggle');
await page.waitForSelector('#resize-outline');
await until('outline handle does not mirror the outline panel', () => document.querySelector('#resize-outline')?.getAttribute('aria-valuenow') === '20');
await page.focus('#resize-outline');
await page.keyboard.press('ArrowRight');
await until('outline handle did not resize the outline', () => Number(document.querySelector('#panel-outline')?.dataset.panelSize) > 20);
const sizes = (await page.textContent('#resizable-layout')).split(' / ').map(Number);
await expect('layout lists three panels', sizes.length, 3);
await expect('layout is in document order (outline first)', sizes[0], Number(await attr('#panel-outline', 'data-panel-size')));
await expect('the panel after the sidebar keeps its size', sizes[2], 56);
await expect('the sidebar gave up the space', Number(await attr('#panel-side', 'data-panel-size')) < 24, true);
// The old handle still resizes the sidebar against the panel after it.
await page.focus('#resize-handle');
const before = Number(await attr('#panel-side', 'data-panel-size'));
await page.keyboard.press('ArrowRight');
await expect('old handle resizes the sidebar', Number(await attr('#panel-side', 'data-panel-size')), before + 10);
await page.click('#resizable-outline-toggle');
await page.waitForSelector('#panel-outline', { state: 'detached' });
if (shots) await page.locator('#resizable').screenshot({ path: join(shots, 'followups-resizable.png') });

// ---- Calendar: the caption pickers are BzSelects; a pick keeps focus on the picker ---------------
await page.click('#calendar-dropdown button[aria-label=Month]');
await page.waitForSelector('[role=listbox][data-state=open]');
await page.keyboard.press('ArrowDown');
await page.keyboard.press('Enter');
await until('month pick did not move the grid', () => document.querySelector('#calendar-dropdown button[aria-label=Month]')?.textContent.includes('July'));
await expect('focus stays on the month picker', page.evaluate(() => document.activeElement.getAttribute('aria-label')), 'Month');

// ---- Combobox: a new Items list re-renders the options -----------------------------------------
const shown = () => {
  const list = document.getElementById(document.querySelector('[data-test=cbs-input]').getAttribute('aria-controls'));
  return [...(list?.querySelectorAll('[role=option]:not([hidden])') ?? [])].map((o) => o.textContent).join();
};
await page.click('[data-test=cbs-input]');
await page.keyboard.type('Gr');
await until('combobox did not show the new list', `(${shown})() === 'Greece'`);
await page.keyboard.press('Backspace');
await page.keyboard.press('Backspace');
await page.keyboard.type('Fr');
await until('combobox did not follow the next list', `(${shown})() === 'France'`);
await page.keyboard.press('ArrowDown');
await page.keyboard.press('Enter');
await expect('combobox picked from the new list', page.inputValue('[data-test=cbs-input]'), 'France');

// ---- Theme menu: marks the preference; a choice applies it and closes the menu -------------------
await page.click('[data-test=theme-menu-trigger]');
await page.waitForSelector('#theme-menu [role=menuitemradio]');
const checked = () => page.$$eval('#theme-menu [role=menuitemradio][aria-checked=true]', (els) => els.map((e) => e.textContent));
await expect('theme menu marks the preference', checked(), ['System']);
await page.locator('#theme-menu [role=menuitemradio]', { hasText: 'Dark' }).click();
await page.waitForSelector('#theme-menu', { state: 'detached' });
await until('dark theme not applied', () => document.documentElement.classList.contains('dark'));
await page.click('[data-test=theme-menu-trigger]');
await page.waitForSelector('#theme-menu [role=menuitemradio]');
await expect('theme menu follows the choice', checked(), ['Dark']);
await page.locator('#theme-menu [role=menuitemradio]', { hasText: 'System' }).click();
await page.waitForSelector('#theme-menu', { state: 'detached' });

// ---- Trace: a collapsible row follows the running step until the reader toggles it ---------------
const rowTrigger = '#trace-collapsible [data-slot=trace-collapsible-trigger]';
await expect('trace row open while the step runs', attr(rowTrigger, 'aria-expanded'), 'true');
await page.click('#trace-finish');
await until('trace row did not close when the step finished', (sel) => document.querySelector(sel)?.getAttribute('aria-expanded') === 'false', rowTrigger);
await page.click(rowTrigger);
await expect('reader opens the row', attr(rowTrigger, 'aria-expanded'), 'true');

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'followups: failed' : 'followups: ok');
