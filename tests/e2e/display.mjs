// Exercises the display families in the published gallery (the "display" port group): the parts
// that do something - hotkeys, pressable rows, copy, wrap, panel, pagination, image retry, fields,
// streaming code - and screenshots every section in light and dark. Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/display.mjs artifacts/gallery [screenshots-dir]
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
const context = await browser.newContext({ viewport: { width: 1000, height: 800 } });
await context.grantPermissions(['clipboard-read', 'clipboard-write'], { origin: url.slice(0, -1) });
const page = await context.newPage();
const errors = [];
page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', (e) => errors.push(String(e)));
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const text = (sel) => page.locator(sel).first().innerText();
const attr = (sel, name) => page.locator(sel).first().getAttribute(name);
const expect = async (what, actual, wanted) => {
  const value = await actual;
  if (value !== wanted) fail(`${what}: got ${JSON.stringify(value)}, wanted ${JSON.stringify(wanted)}`);
};
const until = async (what, fn) => {
  try { await page.waitForFunction(fn, null, { timeout: 4000 }); } catch { fail(what); }
};

await page.goto(url);
await page.waitForSelector('[data-section]');

// Avatar: the picture shows and its fallback goes; a broken picture keeps the fallback.
await until('avatar image did not load', () => document.querySelector('#avatar-ok [data-slot=avatar-image]')?.style.display === '');
await expect('loaded avatar keeps no fallback', page.locator('#avatar-ok [data-slot=avatar-fallback]').count(), 0);
await until('broken avatar lost its fallback', () => document.querySelector('#avatar-broken [data-slot=avatar-fallback]')?.textContent === 'GH');

// Image: loads and fades in; a broken one shows the fallback, and Retry tries again.
await until('image did not load', () => document.querySelector('#image-ok')?.dataset.state === 'loaded');
await expect('placeholder gone once loaded', page.locator('#image-ok [data-slot=image-placeholder]').count(), 0);
await until('broken image is not in error', () => document.querySelector('#image-broken')?.dataset.state === 'error');
const firstImg = await page.locator('#image-broken img[data-slot=image-img]').elementHandle();
await page.click('#image-retry');
await until('retry did not make a new img that fails again', () => document.querySelector('#image-broken')?.dataset.state === 'error' && document.querySelector('#image-broken [data-slot=image-fallback]'));
if (await firstImg.evaluate((el) => el.isConnected)) fail('retry kept the old img element');

// Kbd: the chip is live documentation; Ctrl+K fires it (Chromium on Linux: "mod" is Ctrl).
await expect('kbd label', text('#kbd-hotkey'), 'Ctrl+K');
await page.locator('body').click({ position: { x: 5, y: 5 } });
await page.keyboard.press('Control+k');
await expect('hotkey fired once', text('#kbd-fired'), '1');

// Pressable item and marker: a button in all but name, Enter and Space click.
for (const [id, count] of [['#item-pressable', '#item-presses'], ['#marker-pressable', '#marker-presses']]) {
  await expect(`${id} role`, attr(id, 'role'), 'button');
  await page.focus(id);
  await page.keyboard.press('Enter');
  await page.keyboard.press(' ');
  await page.click(id);
  await expect(`${id} presses`, text(count), '3');
}

// Breadcrumb: a link with only a click handler is a real button.
await expect('crumb is a button', page.locator('#crumb-button').evaluate((el) => el.tagName), 'BUTTON');
await page.click('#crumb-button');
await expect('crumb clicked', text('#crumb-clicks'), '1');

// Pagination: previous is disabled on page 1; the current page is aria-current.
await expect('previous disabled on first page', page.locator('#page-prev').isDisabled(), true);
await page.click('#page-next');
await page.click('#page-next');
await expect('page after two nexts', text('#page'), '3');
await expect('page 3 is current', attr('#page-3', 'aria-current'), 'page');
await expect('page 1 not current', attr('#page-1', 'aria-current'), null);
await page.click('#page-1');
await expect('page 1 again', text('#page'), '1');

// Field: invalid until the value is an email; aria wiring follows.
const input = page.locator('#email-field input');
await expect('field invalid', attr('#email-field', 'data-invalid'), 'true');
await expect('control invalid', input.getAttribute('aria-invalid'), 'true');
const described = (await input.getAttribute('aria-describedby')).split(' ');
await expect('described by the error', page.locator(`[id="${described[1]}"]`).innerText(), 'Enter an email address.');
await expect('label points at the control', page.locator('#email-field label').getAttribute('for'), await input.getAttribute('id'));
await input.fill('ada@example.com');
await expect('field valid', attr('#email-field', 'data-invalid'), null);
await expect('error gone', page.locator('#email-field [data-slot=field-error]').count(), 0);

// Panel: closes from its close button (inert, zero width), opens again; the splitter resizes by key.
await expect('panel open', attr('#panel', 'data-state'), 'open');
const handle = page.locator('#panel [data-slot=panel-handle]');
const before = await page.locator('#panel [data-slot=panel-inner]').evaluate((el) => el.getBoundingClientRect().width);
await handle.focus();
await page.keyboard.press('ArrowLeft');
await until('panel did not grow by key', () => document.querySelector('#panel').style.getPropertyValue('--panel-size').trim() !== '16rem');
await page.waitForTimeout(400);
const after = await page.locator('#panel [data-slot=panel-inner]').evaluate((el) => el.getBoundingClientRect().width);
if (!(after > before)) fail(`panel key resize: ${before} -> ${after}`);
await page.click('#panel-close');
await expect('panel closed', attr('#panel', 'data-state'), 'closed');
await expect('closed panel is inert', attr('#panel', 'inert'), '');
await page.waitForTimeout(400);
await expect('closed panel has no width', page.locator('#panel').evaluate((el) => el.getBoundingClientRect().width), 0);
await page.click('#panel-toggle');
await expect('panel open again', attr('#panel', 'data-state'), 'open');

// Code block: wrap toggles; copy copies the code without numbers, and diff copy skips removed lines.
await expect('not wrapped', page.locator('#code-program pre').getAttribute('data-wrap'), null);
await page.click('#code-wrap');
await expect('wrap pressed', attr('#code-wrap', 'aria-pressed'), 'true');
await expect('wrapped', page.locator('#code-program pre').getAttribute('data-wrap'), '');
await page.click('#code-copy');
await until('copy state not shown', () => document.querySelector('#code-copy')?.dataset.copyState === 'copied');
await expect('copied program', page.evaluate(() => navigator.clipboard.readText()), 'using NetWasm.UI;\n\nBrowserApp.Start(new App(), "#app");');
await page.hover('#code-diff');
await page.click('#code-copy-diff');
await until('diff copy state', () => document.querySelector('#code-copy-diff')?.dataset.copyState === 'copied');
await expect('copied diff', page.evaluate(() => navigator.clipboard.readText()), 'var total = 0;\ntotal += price * quantity;\nreturn total;');
await until('copy state did not clear', () => !document.querySelector('#code-copy')?.dataset.copyState);
await expect('ansi colours', page.locator('#code-ansi span.font-bold').first().innerText(), 'PASS');
const logLines = () => page.locator('#code-log [data-slot=code-block-line]').count();
await expect('log lines', logLines(), 1);
const firstLine = await page.locator('#code-log [data-slot=code-block-line]').first().elementHandle();
await page.click('#code-append');
await page.click('#code-append');
await expect('log grew', logLines(), 3);
if (!(await firstLine.evaluate((el) => el.isConnected))) fail('streaming re-rendered an unchanged line');

// Markdown: a model's reply renders as elements; tables scroll in their own box; an unsafe link is text.
await expect('markdown table wrapper', page.locator('#markdown-reply [data-slot=markdown-table]').count(), 1);
await expect('markdown task boxes', page.locator('#markdown-reply li input[type=checkbox][disabled]').count(), 4);
await expect('markdown checked tasks', page.locator('#markdown-reply li input[type=checkbox]:checked').count(), 2);
await expect('markdown code language', attr('#markdown-reply pre', 'data-language'), 'json');
await expect('markdown highlighted', page.locator('#markdown-reply pre [data-token]').count().then((n) => n > 0), true);
await expect('markdown external link', attr('#markdown-reply a[href^="https://github.com"]', 'rel'), 'noopener noreferrer');
await expect('markdown unsafe link is text', page.locator('#markdown-reply a[href^="javascript"]').count(), 0);
await expect('markdown unsafe link text', text('#markdown-reply [data-slot=markdown-unsafe-link]'), 'do not click');
await page.click('#markdown-stream');
await until('markdown did not start streaming', () => document.querySelector('#markdown-streamed [data-slot=markdown]')?.getAttribute('aria-busy') === 'true');
// Once the heading is complete (a paragraph follows it), it is never rendered again.
await page.waitForSelector('#markdown-streamed h3 + p', { timeout: 6000 });
const firstStreamed = await page.locator('#markdown-streamed h3').elementHandle();
await page.waitForSelector('#markdown-streamed [data-slot=markdown]:not([aria-busy])', { timeout: 15000 });
await expect('streamed list', page.locator('#markdown-streamed ol li').count(), 3);
await expect('streamed code', attr('#markdown-streamed pre', 'data-language'), 'csharp');
await expect('no caret once done', page.locator('#markdown-streamed [data-slot=streaming-caret]').count(), 0);
if (!(await firstStreamed.evaluate((el) => el.isConnected))) fail('markdown streaming re-rendered its first block');

// Copy button on its own.
await page.click('#copy-plain');
await until('copy outcome', () => document.querySelector('#copy-outcome')?.textContent === 'copied');
await expect('plain copy', page.evaluate(() => navigator.clipboard.readText()), 'npm install blaizio');

// Trace: a streaming line changes status and icon.
await expect('running', attr('#trace-live', 'data-status'), 'running');
await page.click('#trace-finish');
await expect('done', attr('#trace-live', 'data-status'), null);
await expect('done icon', page.locator('#trace-live .animate-spin').count(), 0);

// QR code: a new value redraws the symbol.
const d0 = await page.locator('#qr path').first().getAttribute('d');
await page.click('#qr-change');
const d1 = await page.locator('#qr path').first().getAttribute('d');
if (d0 === d1) fail('qr did not redraw');

// Separator semantics.
await expect('semantic vertical separator', attr('#separator-vertical', 'aria-orientation'), 'vertical');

// Markdown on a 360-wide phone: nothing reaches past the screen (the table scrolls inside its box).
await page.setViewportSize({ width: 360, height: 780 });
await page.locator('[data-section=Markdown]').scrollIntoViewIfNeeded();
const overMd = await page.evaluate(() => [...document.querySelectorAll('[data-section=Markdown] *')]
  .filter((e) => !e.closest('[data-slot=markdown-table], pre, [data-slot=code-block]') && e.getBoundingClientRect().right > innerWidth + 0.5)
  .map((e) => e.tagName + '.' + String(e.className).slice(0, 40)).slice(0, 3));
if (overMd.length) fail('markdown wider than a 360 phone: ' + overMd.join('; '));
const tableBox = await page.evaluate(() => { const t = document.querySelector('#markdown-reply [data-slot=markdown-table]'); return t.getBoundingClientRect().right <= innerWidth + 0.5; });
if (!tableBox) fail('markdown table box wider than the phone');
if (shots) await page.locator('[data-section=Markdown]').screenshot({ path: join(shots, 'display-Markdown-phone.png') });
await page.setViewportSize({ width: 1000, height: 800 });

// Release notes: the filter chips narrow the releases (and their sections), the search finds words,
// "Show older" reveals the rest, and releases newer than the last seen one are marked New.
{
  const notes = '#release-notes';
  const versions = () => page.locator(`${notes} [data-slot=release-note]`).evaluateAll((a) => a.map((e) => e.dataset.version));
  await page.locator(notes).scrollIntoViewIfNeeded();
  await expect('release notes, limited', versions().then((v) => v.join()), 'Unreleased,2.4.0,2.3.1,2.3.0');
  await expect('New marks', page.locator(`${notes} [data-new=true]`).evaluateAll((a) => a.map((e) => e.dataset.version).join()), '2.4.0,2.3.1');
  await page.click(`${notes} [data-slot=release-notes-chip][data-kind=fixed]`);
  await until('the Fixed chip filters', () => document.querySelectorAll('#release-notes [data-slot=release-note]').length === 2);
  await expect('Fixed releases', versions().then((v) => v.join()), '2.4.0,2.3.1');
  await expect('only Fixed sections', page.locator(`${notes} [data-slot=release-note-section]:not([data-kind=fixed])`).count(), 0);
  await expect('the chip is pressed', attr(`${notes} [data-slot=release-notes-chip][data-kind=fixed]`, 'aria-pressed'), 'true');
  await expect('the filter is the app\'s', text('#release-notes-filter-state'), 'Showing: Fixed');
  await page.click(`${notes} [data-slot=release-notes-chip][data-kind=all]`);
  await page.fill(`${notes} [data-slot=release-notes-search]`, 'spreadsheet');
  await until('search', () => document.querySelectorAll('#release-notes [data-slot=release-note]').length === 1);
  await expect('search finds the release', versions().then((v) => v.join()), '2.4.0');
  await page.fill(`${notes} [data-slot=release-notes-search]`, 'zzz');
  await page.waitForSelector(`${notes} [data-slot=release-notes-empty]`).catch(() => fail('the empty state shows'));
  await page.click(`${notes} [data-slot=release-notes-empty] button`);
  await until('clear filters', () => document.querySelectorAll('#release-notes [data-slot=release-note]').length === 4);
  await page.click(`${notes} [data-slot=release-notes-more]`);
  await until('show older', () => document.querySelectorAll('#release-notes [data-slot=release-note]').length === 6);

  // What's new: a dot until opened; opening marks the latest release seen.
  await expect('the dot shows', page.locator('#whats-new [data-slot=whats-new-dot]').count(), 1);
  await page.click('#whats-new [data-slot=whats-new-trigger]');
  await page.waitForSelector('[data-slot=whats-new-sheet] [data-slot=release-note]').catch(() => fail('the sheet opens with the notes'));
  await expect('New inside the sheet', page.locator('[data-slot=whats-new-sheet] [data-new=true]').count(), 2);
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-slot=whats-new-sheet]', { state: 'detached' }).catch(() => {});
  await expect('seen', text('#whats-new-seen'), 'Last seen: 2.4.0');
  await expect('the dot goes', page.locator('#whats-new [data-slot=whats-new-dot]').count(), 0);
  await page.click('#whats-new-reset');

  // On 360 and 390-wide phones: nothing reaches past the screen (the chips swipe inside their row),
  // and the chips are 44px targets on a touch screen.
  for (const width of [360, 390]) {
    await page.setViewportSize({ width, height: 780 });
    await page.locator('[data-section="Release notes"]').scrollIntoViewIfNeeded();
    const over = await page.evaluate(() => [...document.querySelectorAll('[data-section="Release notes"] *')]
      .filter((e) => !e.closest('[data-slot=release-notes-filter], [data-slot=markdown-table], pre, [data-slot=code-block]') && e.getBoundingClientRect().right > innerWidth + 0.5)
      .map((e) => e.tagName + '.' + String(e.className).slice(0, 40)).slice(0, 3));
    if (over.length) fail(`release notes wider than a ${width} phone: ` + over.join('; '));
    const row = await page.evaluate(() => document.querySelector('#release-notes [data-slot=release-notes-filter]').getBoundingClientRect().right <= innerWidth + 0.5);
    if (!row) fail(`the chip row is wider than a ${width} phone`);
  }
  if (shots) await page.locator('[data-section="Release notes"]').screenshot({ path: join(shots, 'display-ReleaseNotes-phone.png') });
  await page.setViewportSize({ width: 1000, height: 800 });
}
{
  const phone = await browser.newContext({ viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true });
  const p = await phone.newPage();
  await p.goto(url);
  await p.waitForSelector('#release-notes');
  const small = await p.evaluate(() => [...document.querySelectorAll('#release-notes [data-slot=release-notes-chip], #release-notes [data-slot=release-notes-search], #whats-new [data-slot=whats-new-trigger]')]
    .map((e) => e.getBoundingClientRect()).filter((r) => r.height < 44).length);
  if (small) fail(`${small} release-notes controls under 44px on a touch screen`);
  await phone.close();
}

if (shots) {
  for (const theme of ['light', 'dark']) {
    if (theme === 'dark') await page.click('#theme');
    await page.waitForTimeout(300);
    for (const s of await page.locator('[data-section]').all()) {
      const name = await s.getAttribute('data-section');
      if (['Button', 'Dialog'].includes(name)) continue;
      await s.screenshot({ path: join(shots, `display-${name}-${theme}.png`) });
    }
  }
}

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'display: failed' : 'display: ok');
