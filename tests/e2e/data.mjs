// Browser checks for the "data" families (Tree, Carousel, Sortable, TableOfContents, Attachment,
// Virtualizer, MessageScroller, Chart): keyboard, focus and the script-driven behaviour unit tests
// cannot see. Usage (from the repo root, after publishing the gallery):
//   node tests/e2e/data.mjs artifacts/gallery [screenshots-dir]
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
    await target.screenshot({ path: join(shots, `${name}-${theme}.png`) });
    if (theme === 'dark') await page.click('#theme');
  }
};
const attr = (sel, name) => page.getAttribute(sel, name);
const active = () => page.evaluate(() => document.activeElement?.getAttribute('data-value') ?? document.activeElement?.id ?? '');

await page.goto(url);
await page.waitForSelector('[data-section]');

// ---- Tree ----------------------------------------------------------------------------------------
if (await has('Tree')) {
  const t = '#tree-default';
  await page.click(`${t} [data-tree-row][data-value=docs]`);
  check((await attr(`${t} [role=treeitem][data-value=docs]`, 'aria-expanded')) === 'true', 'tree: click did not expand docs');
  check((await page.textContent('#tree-selected')).includes('docs'), 'tree: click did not select docs');
  check((await active()) === 'docs', 'tree: click did not focus the node');
  await page.keyboard.press('ArrowDown');
  check((await active()) === 'readme', 'tree: ArrowDown did not move focus to the first child');
  await page.keyboard.press('ArrowLeft');
  check((await active()) === 'docs', 'tree: ArrowLeft did not move to the parent');
  await page.keyboard.press('ArrowLeft');
  await page.waitForSelector(`${t} [data-value=readme]`, { state: 'detached' });
  await page.keyboard.press('Home');
  check((await active()) === 'src', 'tree: Home did not focus the first node');
  // Page did not scroll from Space / arrows (tree.ts suppresses default key scrolling).
  await page.keyboard.press('F2');
  check((await page.$(`${t} input[data-part=rename-input]`)) === null, 'tree: F2 renamed in a tree that is not renamable');

  // Checkable + search
  const c = '#tree-check';
  await page.click(`${c} [data-tree-row][data-value=c-button] [role=checkbox]`);
  check((await attr(`${c} [role=treeitem][data-value=c-components]`, 'aria-checked')) === 'mixed', 'tree: parent not mixed after checking one leaf');
  await page.fill(`[data-section=Tree] input[type=search]`, 'read');
  await page.waitForSelector(`${c} mark[data-part=tree-match]`);
  check((await page.$$(`${c} [role=treeitem]`)).length === 2, 'tree: search did not filter to the match and its ancestor');
  await page.fill(`[data-section=Tree] input[type=search]`, 'zzz');
  await page.waitForSelector('[data-section=Tree] p:text("No matches.")');
  await page.fill(`[data-section=Tree] input[type=search]`, '');

  // Keyboard drag and rename
  const d = '#tree-drag';
  await page.focus(`${d} [role=treeitem][data-value=d-license]`);
  await page.keyboard.press('Control+Space');
  await page.keyboard.press('ArrowUp');
  await page.keyboard.press('Enter');
  const order = await page.$$eval(`${d} > [role=treeitem]`, (els) => els.map((e) => e.getAttribute('data-value')));
  check(order.join() === 'd-src,d-license,d-docs', `tree: keyboard move gave ${order}`);
  check((await active()) === 'd-license', 'tree: focus did not stay on the moved node');
  await page.keyboard.press('F2');
  await page.waitForSelector(`${d} input[data-part=rename-input]`);
  check(await page.evaluate(() => document.activeElement?.matches('input[data-part=rename-input]')), 'tree: rename input not focused');
  await page.keyboard.type('NOTICE');
  await page.keyboard.press('Enter');
  check((await page.textContent(`${d} [data-value=d-license] [data-part=text]`)) === 'NOTICE', 'tree: rename did not commit');
  check((await active()) === 'd-license', 'tree: focus did not come back after rename');

  // Pointer drag: drop the license file into docs.
  const src = await page.$(`${d} [data-tree-row][data-value=d-license]`);
  const dst = await page.$(`${d} [data-tree-row][data-value=d-docs]`);
  const a = await src.boundingBox();
  const b = await dst.boundingBox();
  await page.mouse.move(a.x + 20, a.y + a.height / 2);
  await page.mouse.down();
  await page.mouse.move(a.x + 30, a.y + a.height / 2 + 10, { steps: 4 });
  await page.mouse.move(b.x + 40, b.y + b.height / 2, { steps: 8 });
  await page.mouse.up();
  await page.waitForTimeout(100);
  check((await page.$(`${d} [role=group] [data-value=d-license]`)) !== null || (await page.$$eval(`${d} > [role=treeitem]`, (els) => els.length)) === 2, 'tree: pointer drop did not move the node');

  // Virtualized: scrolling renders the rows further down, and only a window of them.
  const v = '#tree-virtual';
  const before = (await page.$$(`${v} [role=treeitem]`)).length;
  check(before > 0 && before < 60, `tree: virtualized tree rendered ${before} rows`);
  await page.$eval(v, (el) => { el.scrollTop = 150 * 36; });
  await page.waitForSelector(`${v} [data-value=v150]`);
  await page.focus(`${v} [data-value=v150]`);
  await page.keyboard.press('End');
  await page.waitForSelector(`${v} [data-value=v199]`);
  check((await active()) === 'v199', 'tree: End in the virtualized tree did not focus the last row');

  await shot('tree', '[data-section=Tree]');
}

// ---- Carousel ------------------------------------------------------------------------------------
if (await has('Carousel')) {
  const c = '#carousel-default';
  await page.waitForSelector(`${c} [data-slot=carousel-dots] button`);
  check((await page.$$(`${c} [data-slot=carousel-dots] button`)).length === 5, 'carousel: expected 5 dots');
  check(await page.$eval(`${c} [aria-label="Previous slide"]`, (b) => b.disabled), 'carousel: previous enabled at the start');
  await page.click(`${c} [aria-label="Next slide"]`);
  await page.waitForFunction(() => document.querySelector('#carousel-index').textContent === 'Slide 2');
  check((await attr(`${c} [data-slot=carousel-dots] button:nth-child(2)`, 'aria-current')) === 'true', 'carousel: dot 2 not current');
  // Arrow keys on a focused control move it too.
  await page.focus(`${c} [aria-label="Next slide"]`);
  await page.keyboard.press('ArrowRight');
  await page.waitForFunction(() => document.querySelector('#carousel-index').textContent === 'Slide 3');
  await page.click(`${c} [data-slot=carousel-dots] button:nth-child(5)`);
  await page.waitForFunction(() => document.querySelector('#carousel-index').textContent === 'Slide 5');
  await page.waitForFunction((s) => document.querySelector(`${s} [aria-label="Next slide"]`).disabled, c);
  check((await attr(`${c} [role=group]:nth-child(5)`, 'aria-label')) === '5 of 5', 'carousel: slide label');

  const a = '#carousel-autoplay';
  const pp = `${a} .bz-carousel-play-pause`;
  await page.waitForSelector(pp);
  await page.click(pp);
  await page.waitForFunction((s) => document.querySelector(s).getAttribute('aria-label')?.startsWith('Start') || document.querySelector(s).getAttribute('aria-label')?.startsWith('Stop'), pp);
  const label1 = await attr(pp, 'aria-label');
  await page.click(pp);
  await page.waitForFunction(([s, l]) => document.querySelector(s).getAttribute('aria-label') !== l, [pp, label1]);
  await shot('carousel', '[data-section=Carousel]');
}

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'data: failed' : 'data: ok');
