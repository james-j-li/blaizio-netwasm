// The mail components in the published gallery (BzMailbox, BzMailList, BzMailThread, BzMailComposer):
// on a wide screen the folder rail, list and reading pane side by side, search, keyboard navigation,
// bulk actions, writing a message with address chips and sending it, and 1,000 threads rendered only
// where they show; on phones (real touch) the list, a tap to the thread, Back to the list, writing in
// a full-height sheet, 44px targets and no sideways scroll at 360 and 390 wide. Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/mail.mjs artifacts/gallery [screenshots-dir]
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';
import { touchOn, devices, PHONES, sideways, still } from './lib/phone.mjs';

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
const errors = [];
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const expect = async (what, actual, wanted) => {
  const value = await actual;
  if (value !== wanted) fail(`${what}: got ${JSON.stringify(value)}, wanted ${JSON.stringify(wanted)}`);
};
const watch = (page) => {
  page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
  page.on('pageerror', (e) => errors.push(String(e)));
};
const until = async (page, what, fn, arg, timeout = 5000) => {
  try { await page.waitForFunction(fn, arg, { timeout }); } catch { fail(what); }
};
const step = async (name, run) => {
  try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}`); }
};

const box = '#mail-demo';
const rows = `${box} [data-slot=mail-row]`;
const visible = (page, sel) => page.locator(sel).first().isVisible();
const view = (page) => page.getAttribute(box, 'data-view');
const rowIds = (page) => page.$$eval(rows, (els) => els.map((e) => e.dataset.thread));
// A folder, from the rail or the chips, whichever shows.
const folder = (page, name) => page.locator(`${box} [data-folder=${name}]:visible`).first().click();
// Only the mail section: the gallery's other sections are not all phone-sized.
const only = (page) => page.evaluate(() => document.querySelectorAll('[data-section]').forEach((s) => { if (!s.querySelector('#mail-demo')) s.style.display = 'none'; }));

// ---- desktop ----
{
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const page = await context.newPage();
  watch(page);
  await page.goto(url);
  await page.waitForSelector(rows);
  await only(page);
  await page.locator(box).scrollIntoViewIfNeeded();

  await step('desktop: rail, list and reading pane side by side', async () => {
    // The layout follows the mailbox's own width: the rail from 64rem, chips below.
    const wide = (await page.$eval(box, (e) => e.getBoundingClientRect().width)) >= 1024;
    await expect('the folder rail shows from 64rem', visible(page, `${box} [data-slot=mailbox-folders]`), wide);
    await expect('the folder chips show below 64rem', visible(page, `${box} [data-slot=mailbox-folder-chips]`), !wide);
    await expect('the reading pane shows with no thread open', visible(page, `${box} [data-slot=mail-thread-empty]`), true);
    const first = (await rowIds(page))[0];
    await page.click(`${rows}[data-thread="${first}"]`);
    await page.waitForSelector(`${box} [data-slot=mail-thread-subject]`);
    await expect('the list stays beside the thread', visible(page, `${box} [data-slot=mail-list]`), true);
    await expect('the open row is selected', page.getAttribute(`${rows}[data-thread="${first}"]`, 'aria-selected'), 'true');
    await expect('the Back button hides on a wide screen', visible(page, `${box} [data-slot=mail-thread-back]`), false);
    const panes = await page.evaluate((b) => {
      const l = document.querySelector(`${b} [data-slot=mailbox-list-pane]`).getBoundingClientRect();
      const r = document.querySelector(`${b} [data-slot=mailbox-reading-pane]`).getBoundingClientRect();
      return r.left >= l.right - 1 && Math.abs(r.top - l.top) < 2;
    }, box);
    if (!panes) fail('desktop: the list and the reading pane are not side by side');
    // The newest message is open, with its body rendered as Markdown.
    await expect('the last message is open', page.getAttribute(`${box} [data-slot=mail-message]:last-child`, 'data-state'), 'open');
    if (shots) await page.locator(box).screenshot({ path: `${shots}/mail-desktop-light.png` });
  });

  await step('desktop: a mailbox 64rem wide gets the folder rail', async () => {
    await page.$eval(box, (e) => { e.style.width = '1120px'; });
    await page.waitForTimeout(100);
    await expect('the rail', visible(page, `${box} [data-slot=mailbox-folders]`), true);
    await expect('no chips', visible(page, `${box} [data-slot=mailbox-folder-chips]`), false);
    if (shots) await page.locator(box).screenshot({ path: `${shots}/mail-desktop-wide-light.png` });
    await page.$eval(box, (e) => { e.style.width = ''; });
  });

  await step('desktop: keyboard', async () => {
    const ids = await rowIds(page);
    await page.focus(`${box} [role=listbox]`);
    await page.keyboard.press('Home');
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('ArrowDown');
    await expect('ArrowDown moves the active row', page.getAttribute(`${box} [role=listbox]`, 'aria-activedescendant'),
      await page.getAttribute(`${rows}[data-thread="${ids[2]}"]`, 'id'));
    await page.keyboard.press('Enter');
    await until(page, 'Enter opens the active row', (id) => document.querySelector(`#mail-demo [data-slot=mail-row][data-thread="${id}"]`)?.getAttribute('aria-selected') === 'true', ids[2]);
    await page.keyboard.press(' ');
    await until(page, 'Space checks the active row', () => !!document.querySelector('#mail-demo [data-slot=mail-bulk-bar]'));
    const scroll = await page.evaluate(() => scrollY);
    await page.keyboard.press('ArrowDown');
    await expect('the arrow keys do not scroll the page', page.evaluate(() => scrollY), scroll);
  });

  await step('desktop: bulk actions', async () => {
    const before = (await rowIds(page)).length;
    await page.click(`${rows}:nth-child(1) [data-slot=mail-row-check]`);
    await expect('two checked', page.locator(`${box} [data-slot=mail-bulk-count]`).innerText(), '2 selected');
    await page.click(`${box} [data-slot=mail-bulk-archive]`);
    await until(page, 'Archive takes them out of the inbox', (n) => document.querySelectorAll('#mail-demo [data-slot=mail-row]').length === n - 2, before);
    await expect('the bulk bar goes', page.locator(`${box} [data-slot=mail-bulk-bar]`).count(), 0);
  });

  await step('desktop: search and folders', async () => {
    const all = (await rowIds(page)).length;
    await page.fill(`${box} [data-slot=mail-search]`, 'pallets coffee');
    await until(page, 'search narrows the list', (n) => {
      const r = [...document.querySelectorAll('#mail-demo [data-slot=mail-row]')];
      return r.length > 0 && r.length < n && r.every((x) => /40 pallets/i.test(x.textContent));
    }, all);
    await page.fill(`${box} [data-slot=mail-search]`, '');
    await folder(page, 'archive');
    await until(page, 'the Archive folder lists the archived threads', () => document.querySelectorAll('#mail-demo [data-slot=mail-row]').length >= 2);
    await folder(page, 'inbox');
  });

  await step('desktop: compose with chips and send', async () => {
    await page.click('#mail-compose');
    await page.waitForSelector('#mail-dialog #mail-composer');
    await still(page);
    const to = '#mail-composer [data-slot=mail-composer-to] input';
    await page.fill(to, 'maja.lind@fjordvik.no');
    await page.keyboard.press('Enter');
    await page.keyboard.type('not an email,');
    await until(page, 'two chips', () => document.querySelectorAll('#mail-composer [data-slot=mail-composer-to] [data-slot=input-tags-chip]').length === 2);
    await expect('the bad address is marked', page.locator('#mail-composer [data-slot=mail-composer-to] [data-invalid]').count(), 1);
    await expect('Send waits for valid addresses', page.locator('#mail-composer [data-slot=mail-composer-send]').isDisabled(), true);
    await page.keyboard.press('Backspace');
    await until(page, 'Backspace removes the bad chip', () => document.querySelectorAll('#mail-composer [data-slot=mail-composer-to] [data-slot=input-tags-chip]').length === 1);
    await page.fill('#mail-composer [data-slot=mail-composer-subject] input', 'Delivery in week 51');
    await page.click('#mail-composer [data-slot=rich-text-content]');
    await page.keyboard.type('Hi Maja, the pallets leave on **Monday**.');
    await page.waitForTimeout(300);
    if (shots) await page.locator('#mail-dialog').screenshot({ path: `${shots}/mail-composer-light.png` });
    await page.click('#mail-composer [data-slot=mail-composer-send]');
    await page.waitForSelector('#mail-dialog', { state: 'detached' });
    await expect('the status names it', page.locator('#mail-status').innerText(), 'Sent: Delivery in week 51');
    await folder(page, 'sent');
    await page.waitForSelector(`${rows}:has-text("Delivery in week 51")`);
    await page.click(`${rows}:has-text("Delivery in week 51")`);
    await until(page, 'the sent body is Markdown', () => /Monday/.test(document.querySelector('#mail-demo [data-slot=mail-message-body] strong')?.textContent ?? ''));
    await folder(page, 'inbox');
  });

  await step('desktop: reply prefills the composer', async () => {
    await page.click(`${rows} >> nth=0`);
    await page.click(`${box} [data-slot=mail-reply]`);
    await page.waitForSelector('#mail-dialog #mail-composer');
    const subject = await page.inputValue('#mail-composer [data-slot=mail-composer-subject] input');
    if (!subject.startsWith('Re: ')) fail(`reply subject: ${subject}`);
    await expect('one recipient', page.locator('#mail-composer [data-slot=mail-composer-to] [data-slot=input-tags-chip]').count(), 1);
    await page.keyboard.press('Escape');
    await page.waitForSelector('#mail-dialog', { state: 'detached' });
  });

  await step('desktop: dark', async () => {
    await page.evaluate(() => document.documentElement.classList.add('dark'));
    await page.waitForTimeout(150);
    if (shots) await page.locator(box).screenshot({ path: `${shots}/mail-desktop-dark.png` });
    await page.evaluate(() => document.documentElement.classList.remove('dark'));
  });

  await step('desktop: 1,000 threads render only the rows in view', async () => {
    await page.click('#mail-many');
    await until(page, 'the virtualized list fills', () => document.querySelectorAll('#mail-demo [data-slot=mail-row]').length > 5);
    const n = await page.locator(rows).count();
    if (n > 80) fail(`1,000 threads put ${n} rows in the page`);
    await page.focus(`${box} [role=listbox]`);
    await page.keyboard.press('End');
    await until(page, 'End reaches the last thread', () => {
      const lb = document.querySelector('#mail-demo [role=listbox]');
      const id = lb.getAttribute('aria-activedescendant');
      return !!id && !!document.getElementById(id);
    }, undefined, 8000);
  });
  await context.close();
}

// ---- phones (real touch) ----
for (const phone of PHONES) {
  const context = await browser.newContext({ ...devices[phone], reducedMotion: 'reduce' });
  const page = await context.newPage();
  watch(page);
  const t = await touchOn(context, page);
  await page.goto(url);
  await page.waitForSelector(rows);
  await only(page);
  await page.waitForFunction((w) => innerWidth === w, devices[phone].viewport.width, { timeout: 3000 })
    .catch(() => fail(`${phone}: the mail section is wider than the phone`));

  await step(`${phone}: list, tap, thread, Back`, async () => {
    await expect(`${phone}: the list shows`, visible(page, `${box} [data-slot=mail-list]`), true);
    await expect(`${phone}: the reading pane waits`, visible(page, `${box} [data-slot=mailbox-reading-pane]`), false);
    await expect(`${phone}: no folder rail`, visible(page, `${box} [data-slot=mailbox-folders]`), false);
    if (shots && phone === PHONES[0]) await page.locator(box).screenshot({ path: `${shots}/mail-phone-list-light.png` });
    await t.tapOn(`${rows}:nth-child(2) [data-slot=mail-row-subject]`);
    await until(page, `${phone}: a tap opens the thread`, () => document.querySelector('#mail-demo')?.dataset.view === 'thread');
    await expect(`${phone}: the list hides`, visible(page, `${box} [data-slot=mail-list]`), false);
    await expect(`${phone}: the thread shows`, visible(page, `${box} [data-slot=mail-thread-subject]`), true);
    const back = await page.$eval(`${box} [data-slot=mail-thread-back]`, (e) => e.getBoundingClientRect().height);
    if (back < 44) fail(`${phone}: Back is ${back}px tall`);
    if (shots && phone === PHONES[0]) await page.locator(box).screenshot({ path: `${shots}/mail-phone-thread-light.png` });
    await t.tapOn(`${box} [data-slot=mail-thread-back]`);
    await until(page, `${phone}: Back returns to the list`, () => document.querySelector('#mail-demo')?.dataset.view === 'list');
    await expect(`${phone}: view`, view(page), 'list');
  });

  await step(`${phone}: 44px targets`, async () => {
    const small = await page.evaluate(() => [...document.querySelectorAll('#mail-demo [data-slot=mail-row-check], #mail-demo [data-slot=mail-row-star], #mail-demo [data-slot=mailbox-folder-chip], #mail-demo [data-slot=mail-select-all], #mail-demo [data-slot=mail-search], #mail-demo [data-slot=mailbox-compose]')]
      .filter((e) => e.offsetParent !== null)
      .map((e) => ({ e, r: e.getBoundingClientRect() }))
      .filter(({ r }) => r.height < 44)
      .map(({ e, r }) => `${e.dataset.slot} ${r.width.toFixed(0)}x${r.height.toFixed(0)}`));
    if (small.length) fail(`${phone}: targets under 44px: ${small.slice(0, 6).join(', ')}`);
    // Checking a row by touch shows the bulk bar, whose buttons are 44px too.
    await t.tapOn(`${rows}:nth-child(1) [data-slot=mail-row-check]`);
    await page.waitForSelector(`${box} [data-slot=mail-bulk-bar]`);
    const bulk = await page.$$eval('#mail-demo [data-slot=mail-bulk-bar] button', (els) => els.filter((e) => e.getBoundingClientRect().height < 44).length);
    if (bulk) fail(`${phone}: ${bulk} bulk buttons under 44px`);
    await expect(`${phone}: the check does not open the thread`, view(page), 'list');
    await t.tapOn(`${box} [data-slot=mail-bulk-clear]`);
  });

  await step(`${phone}: compose in a full-height sheet`, async () => {
    await t.tapOn('#mail-compose');
    await page.waitForSelector('#mail-sheet #mail-composer');
    await still(page);
    const h = await page.$eval('#mail-sheet', (e) => e.getBoundingClientRect().height);
    if (h < innerHeightOf(devices[phone]) - 2) fail(`${phone}: the sheet is ${h}px tall`);
    await t.tapOn('#mail-composer [data-slot=mail-composer-to] input');
    await page.keyboard.type('erik@polarhandel.no,');
    await until(page, `${phone}: a chip`, () => document.querySelectorAll('#mail-composer [data-slot=input-tags-chip]').length === 1);
    const s = await sideways(page);
    if (s.over > 0) fail(`${phone}: the composer scrolls sideways by ${s.over}px (${s.who})`);
    if (shots && phone === PHONES[0]) await page.screenshot({ path: `${shots}/mail-phone-composer-light.png` });
    await t.tapOn('#mail-composer [data-slot=mail-composer-send]');
    await page.waitForSelector('#mail-sheet', { state: 'detached' });
    await expect(`${phone}: sent`, page.locator('#mail-status').innerText(), 'Sent: (no subject)');
  });

  for (const width of [360, 390]) {
    await step(`${phone} at ${width}: no sideways scroll`, async () => {
      await page.setViewportSize({ width, height: 780 });
      await still(page);
      let s = await sideways(page);
      if (s.over > 0) fail(`${phone} at ${width}: the list scrolls sideways by ${s.over}px (${s.who})`);
      await t.tapOn(`${rows}:nth-child(1) [data-slot=mail-row-subject]`);
      await until(page, 'open', () => document.querySelector('#mail-demo')?.dataset.view === 'thread');
      s = await sideways(page);
      if (s.over > 0) fail(`${phone} at ${width}: the thread scrolls sideways by ${s.over}px (${s.who})`);
      if (shots && phone === PHONES[0] && width === 390) {
        await page.evaluate(() => document.documentElement.classList.add('dark'));
        await page.waitForTimeout(150);
        await page.locator(box).screenshot({ path: `${shots}/mail-phone-thread-dark.png` });
        await page.evaluate(() => document.documentElement.classList.remove('dark'));
      }
      await t.tapOn(`${box} [data-slot=mail-thread-back]`);
      await until(page, 'back', () => document.querySelector('#mail-demo')?.dataset.view === 'list');
    });
  }
  await context.close();
}

function innerHeightOf(device) { return device.viewport.height; }

const real = errors.filter((e) => !/favicon|ERR_FILE_NOT_FOUND|404/.test(e));
if (real.length) fail('console errors: ' + real.slice(0, 5).join(' | '));
await browser.close();
server.close();
console.log(process.exitCode ? 'mail: failures' : 'mail: ok');
