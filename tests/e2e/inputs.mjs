// Drives the input families in the published gallery (text, group, number, OTP, tags, calendar,
// color area) in Chromium, fails on any console error, and screenshots them in light and dark.
// Needs the Input*, Calendar and ColorArea sections in samples/Gallery/Sections/All.cs.
// Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/inputs.mjs artifacts/gallery [screenshots-dir]
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const root = process.argv[2] ?? 'artifacts/gallery';
const shots = process.argv[3];
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json' };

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
const page = await browser.newPage({ viewport: { width: 1000, height: 800 } });
const errors = [];
page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', (e) => errors.push(String(e)));
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const text = (sel) => page.locator(sel).innerText();
const expectText = async (sel, want, what) => {
  try {
    await page.waitForFunction(([s, w]) => document.querySelector(s)?.textContent === w, [sel, want], { timeout: 2000 });
  } catch {
    fail(`${what}: expected "${want}", got "${await text(sel)}"`);
  }
};
const active = () => page.evaluate(() => document.activeElement?.textContent?.trim() ?? '');

await page.goto(url);
await page.waitForSelector('[data-section]');
await page.waitForSelector('#color-area [role=slider]');

// Input text: live, and debounced (nothing until the pause, then the whole word).
await page.fill('#text-name', 'Ada');
await expectText('#text-echo', 'Hello, Ada', 'live text');
await page.locator('#text-debounced').pressSequentially('wasm', { delay: 20 });
if ((await text('#text-debounced-echo')).trim() !== 'Search:') fail('debounced text changed before the pause');
await expectText('#text-debounced-echo', 'Search: wasm', 'debounced text');

// Input group: the in-group button clears its control.
const groupInput = page.locator('#group-search input');
await groupInput.fill('query');
await page.click('#group-clear');
if ((await groupInput.inputValue()) !== '') fail('the group button did not clear the input');

// Input number: arrow keys step, the + button stops at the bound and disables itself.
const spin = page.locator('#number-quantity [role=spinbutton]');
await spin.focus();
await page.keyboard.press('ArrowUp');
await expectText('#number-echo', 'Quantity: 4', 'number ArrowUp');
await page.keyboard.press('Shift+ArrowUp');
await expectText('#number-echo', 'Quantity: 10', 'number Shift+ArrowUp clamps to Max');
if (!(await page.locator('#number-quantity [data-direction=increment]').isDisabled())) fail('increment not disabled at Max');
await page.click('#number-quantity [data-direction=decrement]');
await expectText('#number-echo', 'Quantity: 9', 'number decrement button');
await spin.selectText();
await page.keyboard.type('7x', { delay: 20 });
if ((await spin.inputValue()) !== '7') fail(`number field took a letter: "${await spin.inputValue()}"`);
// Tab into a formatted field, then type: the value is replaced, not appended to. The field swaps
// "9.50" for the raw "9.5" on focus, and that rewrite used to drop the select-all Tab makes.
const price = page.locator('#number-price [role=spinbutton]');
if ((await price.inputValue()) !== '9.50') fail(`price not formatted at rest: "${await price.inputValue()}"`);
await page.keyboard.press('Tab');
if (!(await price.evaluate((el) => el === document.activeElement))) fail('Tab did not reach the price field');
if ((await price.inputValue()) !== '9.5') fail(`price not raw while focused: "${await price.inputValue()}"`);
await page.keyboard.type('4', { delay: 20 });
if ((await price.inputValue()) !== '4') fail(`typing after Tab into the price field gave "${await price.inputValue()}"`);
await page.keyboard.press('Tab');
if ((await price.inputValue()) !== '4.00') fail(`price after blur: "${await price.inputValue()}"`);

// Input OTP: digits only, the active slot follows, completion fires once full.
await page.click('#otp');
await page.keyboard.type('12a3', { delay: 20 });
await expectText('#otp-echo', 'Code: 123', 'OTP rejects a letter');
if ((await page.locator('#otp [data-slot=input-otp-slot][data-active=true]').count()) !== 1) fail('no active OTP slot');
await page.keyboard.type('456', { delay: 20 });
await expectText('#otp-echo', 'Complete: 123456', 'OTP completion');

// Input tags: Enter and comma commit, a paste splits, Backspace on empty removes the newest, X removes one.
const tagInput = page.locator('#tags input:not([type=hidden])');
await tagInput.fill('blazor');
await tagInput.press('Enter');
await tagInput.pressSequentially('nw,', { delay: 20 });
await expectText('#tags-echo', 'Tags: design|wasm|blazor|nw', 'tags Enter and comma');
await tagInput.press('Backspace');
await expectText('#tags-echo', 'Tags: design|wasm|blazor', 'tags Backspace');
await page.click('#tags [data-slot=input-tags-chip-remove] >> nth=0');
await expectText('#tags-echo', 'Tags: wasm|blazor', 'tags remove button');

// Calendar: click selects; the arrow keys and PageDown move DOM focus (and the month); Enter selects.
const day = (cal, n) => page.locator(`${cal} [data-slot=calendar-day-button]:not([data-outside])`).getByText(String(n), { exact: true });
await day('#calendar', 20).click();
await expectText('#calendar-echo', 'Picked: 2026-06-20', 'calendar click');
await page.keyboard.press('ArrowRight');
if ((await active()) !== '21') fail(`ArrowRight focused "${await active()}"`);
await page.keyboard.press('ArrowDown');
if ((await active()) !== '28') fail(`ArrowDown focused "${await active()}"`);
await page.keyboard.press('PageDown');
if ((await active()) !== '28') fail(`PageDown focused "${await active()}"`);
if (!(await text('#calendar')).includes('July 2026')) fail('PageDown did not show July');
await page.keyboard.press('Enter');
await expectText('#calendar-echo', 'Picked: 2026-07-28', 'calendar Enter');
if ((await page.locator('#calendar [data-slot=calendar-day-button][tabindex="0"]').count()) !== 1) fail('calendar has not exactly one tab stop');

// Range calendar: two clicks make a range with a middle.
await day('#calendar-range', 15).first().click();
await day('#calendar-range', 18).first().click();
if ((await page.locator('#calendar-range [data-range-middle][data-slot=calendar-day-button]').count()) !== 2) fail('range middle is not two days');

// Dropdown caption + bounds: Min in June disables "previous"; picking July moves the grid.
if ((await page.locator('#calendar-dropdown [aria-label="Go to the previous month"]').getAttribute('aria-disabled')) !== 'true') fail('previous not disabled at Min');
await page.click('#calendar-dropdown button[aria-label=Month]');
await page.locator('[role=listbox][data-state=open] [role=option]', { hasText: 'July' }).click();
await page.waitForFunction(() => document.querySelector('#calendar-dropdown button[aria-label=Month]').textContent.includes('July'));
if ((await page.locator('#calendar-dropdown [aria-label="Go to the next month"]').getAttribute('aria-disabled')) !== 'true') fail('next not disabled at Max');
if (!(await day('#calendar-dropdown', 21).first().getAttribute('aria-disabled'))) fail('a day after Max is not disabled');

// Color area: keys step the thumb, a click jumps it.
const thumb = page.locator('#color-area [role=slider]');
await thumb.focus();
await page.keyboard.press('ArrowLeft');
await page.keyboard.press('ArrowUp');
await expectText('#color-area-echo', 'x 0.69, y 0.81', 'color area keys');
const box = await page.locator('#color-area').boundingBox();
await page.mouse.click(box.x + box.width * 0.25, box.y + box.height * 0.75);
await expectText('#color-area-echo', 'x 0.25, y 0.25', 'color area click');

if (shots) {
  const first = page.locator('[data-section]').filter({ hasText: 'Input Text' });
  await first.scrollIntoViewIfNeeded();
  await page.screenshot({ path: join(shots, 'inputs-light.png'), fullPage: true });
  await page.click('#theme');
  await page.screenshot({ path: join(shots, 'inputs-dark.png'), fullPage: true });
  await page.click('#theme');
}

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'inputs: failed' : 'inputs: ok');
