// The rich text editor in the published gallery (BzRichTextEditor): typing, shortcuts, Markdown input
// rules, lists, paste, undo, the Markdown source view, loading and exporting a .md file, and on phones
// (real touch): a toolbar tap that keeps the keyboard up, 44px targets and no sideways scroll at 360
// and 390 wide. Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/editor.mjs artifacts/gallery [screenshots-dir]
import { createServer } from 'node:http';
import { readFile, writeFile, mkdtemp } from 'node:fs/promises';
import { tmpdir } from 'node:os';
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
const until = async (page, what, fn, arg) => {
  try { await page.waitForFunction(fn, arg, { timeout: 4000 }); } catch { fail(what); }
};

const content = (id) => `#${id} [data-slot=rich-text-content]`;
const md = (page) => page.locator('#rte-basic-md').innerText();
// The editor sends its Markdown 150 ms after typing stops.
const settled = async (page, wanted) => {
  try {
    await page.waitForFunction((w) => document.querySelector('#rte-basic-md').textContent === w, wanted, { timeout: 3000 });
  } catch { /* the expect below names it */ }
  await expect('Markdown', md(page), wanted);
};
const clear = async (page, id) => {
  await page.locator(content(id)).click();
  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.press('Delete');
};
const focusedIn = (page, id) => page.evaluate((sel) => document.activeElement === document.querySelector(sel), content(id));

// ---- desktop ----
{
  const context = await browser.newContext({ viewport: { width: 1200, height: 900 } });
  const page = await context.newPage();
  watch(page);
  await page.goto(url);
  await page.waitForSelector(content('rte-basic'));
  await page.locator('#rte-basic').scrollIntoViewIfNeeded();

  // Typing, Mod+B, and the "# " and "- " rules; Enter on an empty item leaves the list.
  await clear(page, 'rte-basic');
  await page.keyboard.type('# Title');
  await page.keyboard.press('Enter');
  await page.keyboard.type('Hello ');
  await page.keyboard.press('ControlOrMeta+b');
  await page.keyboard.type('bold');
  await page.keyboard.press('ControlOrMeta+b');
  await page.keyboard.type(' and *soft*');
  await page.keyboard.press('Enter');
  await page.keyboard.type('- one');
  await page.keyboard.press('Enter');
  await page.keyboard.type('two');
  await page.keyboard.press('Enter');
  await page.keyboard.press('Enter');
  await page.keyboard.type('after');
  await settled(page, '# Title\n\nHello **bold** and *soft*\n\n- one\n- two\n\nafter\n');
  await expect('the list sits at the top level', page.locator(`${content('rte-basic')} > ul > li`).count(), 2);

  // The caret in bold presses Bold.
  await page.locator(`${content('rte-basic')} :is(b,strong)`).first().click();
  await until(page, 'Bold pressed in bold text', () => document.querySelector('#rte-basic [data-command=bold]').getAttribute('aria-pressed') === 'true');

  // A toolbar click formats and leaves the caret in the text.
  await page.locator(`${content('rte-basic')} p`).last().click();
  await page.keyboard.press('End');
  await page.click('#rte-basic [data-command=italic]');
  await expect('a toolbar click keeps focus', focusedIn(page, 'rte-basic'), true);
  await page.keyboard.type(' slanted');
  await settled(page, '# Title\n\nHello **bold** and *soft*\n\n- one\n- two\n\nafter *slanted*\n');

  // Undo takes the last edit back; redo restores it.
  await page.keyboard.press('ControlOrMeta+z');
  await until(page, 'undo', () => !document.querySelector('#rte-basic [data-slot=rich-text-content]').textContent.includes('slanted'));
  await page.keyboard.press('ControlOrMeta+Shift+z');
  await until(page, 'redo', () => document.querySelector('#rte-basic [data-slot=rich-text-content]').textContent.includes('slanted'));

  // Pasted HTML keeps its structure (a bold span, as Google Docs pastes, stays bold) and loses styles,
  // scripts and javascript: links.
  await clear(page, 'rte-basic');
  await page.evaluate((sel) => {
    const dt = new DataTransfer();
    dt.setData('text/html', '<meta charset="utf-8"><h2 style="color:red">Pasted</h2><p class="x">With <b>bold</b>, <span style="font-weight:700">heavy</span> and <a href="javascript:alert(1)">bad</a> <a href="https://example.com">good</a>.</p><script>window.pwned=1</script><ul><li>item</li></ul>');
    dt.setData('text/plain', 'Pasted');
    document.querySelector(sel).dispatchEvent(new ClipboardEvent('paste', { clipboardData: dt, bubbles: true, cancelable: true }));
  }, content('rte-basic'));
  await settled(page, '## Pasted\n\nWith **bold**, **heavy** and bad [good](https://example.com).\n\n- item\n');
  await expect('no style survives a paste', page.locator(`${content('rte-basic')} [style]`).count(), 0);

  // Pasted Markdown text becomes formatting.
  await clear(page, 'rte-basic');
  await page.evaluate((sel) => {
    const dt = new DataTransfer();
    dt.setData('text/plain', '### From text\n\n- [ ] a task\n- [x] done');
    document.querySelector(sel).dispatchEvent(new ClipboardEvent('paste', { clipboardData: dt, bubbles: true, cancelable: true }));
  }, content('rte-basic'));
  await settled(page, '### From text\n\n- [ ] a task\n- [x] done\n');

  // Pasted remote images do not load (a mail's tracking pixel): they are parked in data-src, keep their URL in the
  // Markdown, and load when tapped. A local image loads as usual.
  const pixels = [];
  await page.route('https://t.example/**', (route) => { pixels.push(route.request().url()); route.fulfill({ status: 204 }); });
  for (const [label, data] of [
    ['HTML', { 'text/html': '<p>Hi<img src="https://t.example/open.gif?id=7" width="1" height="1" alt="">!</p>', 'text/plain': 'Hi!' }],
    ['Markdown', { 'text/plain': '## Mail\n\n![logo](https://t.example/logo.png)' }],
  ]) {
    await clear(page, 'rte-basic');
    pixels.length = 0;
    await page.evaluate(([sel, data]) => {
      const dt = new DataTransfer();
      for (const [k, v] of Object.entries(data)) dt.setData(k, v);
      document.querySelector(sel).dispatchEvent(new ClipboardEvent('paste', { clipboardData: dt, bubbles: true, cancelable: true }));
    }, [content('rte-basic'), data]);
    await page.waitForSelector(`${content('rte-basic')} img[data-src^="https://t.example/"]:not([src])`);
    await until(page, `a pasted remote image (${label}) is kept in the Markdown`, () => document.querySelector('#rte-basic-md').innerText.includes('](https://t.example/'));
    await page.waitForTimeout(300);
    await expect(`a pasted remote image (${label}) was not fetched`, pixels.length, 0);
  }
  await page.click(`${content('rte-basic')} img[data-src]`);
  await until(page, 'a tapped parked image loads', () => !!document.querySelector('#rte-basic [data-slot=rich-text-content] img[src^="https://t.example/"]'));
  await page.unroute('https://t.example/**');

  // The Markdown view shows exactly what is saved, and its edits come back.
  const segment = (id, value) => `#${id} [data-slot=rich-text-mode] .md\\:block [data-value=${value}]`;
  await page.click(segment('rte-basic', 'source'));
  const source = page.locator('#rte-basic [data-slot=rich-text-source]');
  await expect('the source view shows the Markdown', source.inputValue(), await md(page));
  await source.fill('Back to **rich**');
  await source.blur();
  await page.click(segment('rte-basic', 'rich'));
  await until(page, 'source edits reach the rich view', () => document.querySelector('#rte-basic [data-slot=rich-text-content] strong')?.textContent === 'rich');
  await expect('a source edit is the value', md(page), 'Back to **rich**');

  // Split from md up: the source beside a live preview.
  await page.locator('#rte-split').scrollIntoViewIfNeeded();
  await expect('split preview', page.locator('#rte-split [data-slot=rich-text-preview] h2').innerText(), 'Split view');

  // Loading a .md and exporting it gives the canonical Markdown (Markdown.Normalize).
  const normalized = await page.locator('#rte-sample-normalized').textContent();
  const exported = async () => {
    const href = await page.locator('#rte-export').getAttribute('href');
    return decodeURIComponent(href.slice(href.indexOf(',') + 1));
  };
  const dir = await mkdtemp(join(tmpdir(), 'rte-'));
  const sample = await page.evaluate(() => document.querySelector('#rte-sample-normalized').textContent);
  await writeFile(join(dir, 'sample.md'), sample.replace(/\n/g, '\r\n').replace('| EU     | Ana   | Yes   |', '|EU|Ana|Yes|'));
  await page.locator('#rte-open input[type=file]').setInputFiles(join(dir, 'sample.md'));
  await until(page, 'the file loads', () => document.querySelector('#rte-file [data-slot=rich-text-content] h1')?.textContent === 'Launch notes');
  await expect('export of a loaded file', exported(), normalized);
  await page.click('#rte-load');
  await expect('export of the sample', exported(), normalized);
  // Every block round-trips through the editor: an edit at the end changes only that line.
  await page.locator(`${content('rte-file')} > p`).last().click();
  await page.keyboard.press('End');
  await page.keyboard.type(' Thanks.');
  await page.waitForFunction(() => decodeURIComponent(document.querySelector('#rte-export').getAttribute('href')).includes('Thanks.'), null, { timeout: 3000 }).catch(() => {});
  await expect('export after an edit', exported(), normalized.replace('team channel.\n', 'team channel. Thanks.\n'));

  // A task's box toggles it.
  const box = await page.locator(`${content('rte-file')} li[data-task=unchecked]`).first().boundingBox();
  await page.mouse.click(box.x + 8, box.y + box.height / 2);
  await page.waitForFunction(() => decodeURIComponent(document.querySelector('#rte-export').getAttribute('href')).includes('- [x] Test on a real phone'), null, { timeout: 3000 })
    .catch(() => fail('a click on the task box checks it'));

  // Read-only: no editing until the switch flips.
  await expect('read only', page.locator(content('rte-readonly')).getAttribute('contenteditable'), 'false');
  await page.click('#rte-readonly-toggle');
  await until(page, 'editable again', () => document.querySelector('#rte-readonly [data-slot=rich-text-content]').contentEditable === 'true');

  // The scripted AI draft streams into the editor while the thinking line shows.
  await page.locator('#rte-ai').scrollIntoViewIfNeeded();
  await page.click('#rte-ai-draft');
  await page.waitForSelector('#rte-ai-status [data-slot=thinking]', { timeout: 3000 }).catch(() => fail('the thinking line shows'));
  await page.waitForSelector('#rte-ai-status [data-slot=thinking]', { state: 'detached', timeout: 15000 }).catch(() => fail('the draft finishes'));
  await expect('drafted paragraphs', page.locator(`${content('rte-ai')} > p`).count(), 3);

  if (shots) {
    for (const id of ['rte-basic', 'rte-file', 'rte-split', 'rte-ai']) {
      await page.locator(`#${id}`).screenshot({ path: `${shots}/editor-${id}.png` });
    }
  }
  await context.close();
}

// ---- phones (real touch) ----
for (const phone of PHONES) {
  const context = await browser.newContext({ ...devices[phone], reducedMotion: 'reduce' });
  const page = await context.newPage();
  watch(page);
  const t = await touchOn(context, page);
  await page.goto(url);
  await page.waitForSelector(content('rte-basic'));
  // Only this section: the gallery's other sections are not all phone-sized, and a wider page would
  // zoom the layout viewport out and move every touch.
  await page.evaluate(() => document.querySelectorAll('[data-section]').forEach((s) => { if (!s.querySelector('#rte-basic')) s.style.display = 'none'; }));
  await page.waitForFunction((w) => innerWidth === w, devices[phone].viewport.width, { timeout: 3000 })
    .catch(() => fail(`${phone}: the editor section is wider than the phone`));

  await t.tapOn(content('rte-basic'));
  await expect(`${phone}: a tap focuses the editor`, focusedIn(page, 'rte-basic'), true);
  await page.keyboard.press('ControlOrMeta+a');
  await page.keyboard.press('Delete');
  await page.keyboard.type('- milk');
  await page.keyboard.press('Enter');
  await page.keyboard.type('eggs');
  await settled(page, '- milk\n- eggs\n');

  // A toolbar tap formats without taking focus (the keyboard stays up).
  await t.tapOn('#rte-basic [data-command=bold]');
  await expect(`${phone}: a toolbar tap keeps focus`, focusedIn(page, 'rte-basic'), true);
  await page.keyboard.type(' fresh');
  await settled(page, '- milk\n- eggs **fresh**\n');

  // 44px targets: the toolbar's controls and the view switch.
  const small = await page.evaluate(() => [...document.querySelectorAll('#rte-basic [data-slot=toolbar-button], #rte-basic [data-slot=rich-text-block], #rte-basic [data-slot=segment]')]
    .filter((e) => e.offsetParent !== null)
    .map((e) => ({ e, r: e.getBoundingClientRect() }))
    .filter(({ r }) => r.height < 44 || r.width < 44)
    .map(({ e, r }) => `${e.getAttribute('aria-label') ?? e.dataset.value ?? e.dataset.slot} ${r.width.toFixed(0)}x${r.height.toFixed(0)}`));
  if (small.length) fail(`${phone}: targets under 44px: ${small.join(', ')}`);
  await expect(`${phone}: no Split on a phone`, page.locator('#rte-basic [data-slot=segment][data-value=split]:visible').count(), 0);

  // The toolbar row swipes sideways inside itself, never the page.
  for (const width of [360, 390]) {
    await page.setViewportSize({ width, height: 780 });
    await page.locator('#rte-file').scrollIntoViewIfNeeded();
    await page.click('#rte-load');
    await still(page);
    const s = await sideways(page);
    if (s.over > 0) fail(`${phone} at ${width}: the page scrolls sideways by ${s.over}px (${s.who})`);
  }
  if (shots && phone === PHONES[0]) {
    await page.locator('#rte-file').screenshot({ path: `${shots}/editor-phone-file.png` });
  }
  await context.close();
}

const real = errors.filter((e) => !/favicon|ERR_FILE_NOT_FOUND|404/.test(e));
if (real.length) fail('console errors: ' + real.slice(0, 5).join(' | '));
await browser.close();
server.close();
console.log(process.exitCode ? 'editor: failures' : 'editor: ok');
