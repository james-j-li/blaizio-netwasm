// Browser checks for the "data" families (Tree, Carousel, Sortable, TableOfContents, Attachment,
// Virtualizer, MessageScroller, Chart, Data Grid): keyboard, focus and the script-driven behaviour unit tests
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
    await target.screenshot({ path: join(shots, `data-${name}-${theme}.png`) });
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

// ---- Sortable ------------------------------------------------------------------------------------
if (await has('Sortable')) {
  const l = '#sortable-list';
  const order = () => page.textContent('#sortable-order');
  const item = (text) => `${l} [data-slot=sortable-item]:has-text("${text}")`;
  // Keyboard: grab, move down twice, drop; focus stays on the moved item.
  await page.focus(item('Write the spec'));
  await page.keyboard.press('Space');
  check((await attr(item('Write the spec'), 'aria-grabbed')) === 'true', 'sortable: Space did not grab');
  await page.keyboard.press('ArrowDown');
  await page.keyboard.press('ArrowDown');
  await page.keyboard.press('Space');
  check((await order()) === 'Port the component, Add tests, Write the spec, Check the screenshots, Commit', `sortable: keyboard move gave ${await order()}`);
  check(await page.evaluate(() => document.activeElement?.textContent === 'Write the spec'), 'sortable: focus did not stay on the moved item');
  check((await page.textContent('[data-section=Sortable] [role=status]')).startsWith('Dropped at position 3'), 'sortable: no drop announcement');
  // Escape puts it back.
  await page.keyboard.press('Space');
  await page.keyboard.press('Home');
  await page.keyboard.press('Escape');
  check((await order()).startsWith('Port the component, Add tests, Write the spec'), 'sortable: Escape did not restore the order');
  // Arrows without a grab only move focus.
  await page.keyboard.press('ArrowUp');
  check(await page.evaluate(() => document.activeElement?.textContent === 'Add tests'), 'sortable: ArrowUp did not move focus');

  // page.mouse does not scroll: a press outside the viewport reaches no element at all, and the
  // drag silently does nothing. Which part of the page is on screen depends on the checks above
  // (the Carousel's clicks scroll the page up to it, so focusing the list only brings its upper
  // items into view and "Commit" sat below the fold), so bring both ends on screen and say so if
  // they cannot be.
  const drag = async (fromSel, toSel, dy = 0) => {
    const fromEl = await page.$(fromSel);
    const toEl = await page.$(toSel);
    await page.evaluate(([f, t]) => {
      const a = f.getBoundingClientRect();
      const b = t.getBoundingClientRect();
      window.scrollBy({ top: (Math.min(a.top, b.top) + Math.max(a.bottom, b.bottom)) / 2 - innerHeight / 2, behavior: 'instant' });
    }, [fromEl, toEl]);
    const a = await fromEl.boundingBox();
    const b = await toEl.boundingBox();
    const vh = page.viewportSize().height;
    const onScreen = (r) => r.y >= 0 && r.y + r.height <= vh;
    check(onScreen(a) && onScreen(b), `sortable: drag ends not both on screen (${a.y}, ${b.y})`);
    await page.mouse.move(a.x + a.width / 2, a.y + a.height / 2);
    await page.mouse.down();
    await page.mouse.move(a.x + a.width / 2, a.y + a.height / 2 + 6, { steps: 3 });
    await page.mouse.move(b.x + b.width / 2, b.y + b.height / 2 + dy, { steps: 12 });
    await page.mouse.up();
    await page.waitForTimeout(500);
  };
  // Pointer: drag "Commit" by its handle to the top.
  await drag(`${item('Commit')} [data-slot=sortable-handle]`, `${item('Port the component')} [data-slot=sortable-handle]`, -10);
  check((await order()).startsWith('Commit'), `sortable: pointer drag gave ${await order()}`);
  check((await page.$$eval(`${l} [data-slot=sortable-item]`, (els) => els.every((e) => !e.style.transform))), 'sortable: transforms left behind after the drop');

  // Cross-list: Design moves from To do into Done.
  await drag('#sortable-todo [data-slot=sortable-item]:has-text("Design")', '#sortable-done [data-slot=sortable-item]:has-text("Plan")', 20);
  const done = await page.$$eval('#sortable-done [data-slot=sortable-item]', (els) => els.map((e) => e.textContent));
  check(done.includes('Design'), `sortable: cross-list drop gave ${done}`);
  await shot('sortable', '[data-section=Sortable]');
}

// ---- Table of contents ---------------------------------------------------------------------------
if (await has('Table of contents')) {
  const t = '#toc-rail';
  await page.waitForSelector(`${t} a[data-toc-id=overview]`);
  check((await page.$$(`${t} a[data-slot=toc-link]`)).length === 9, 'toc: expected 9 links (6 h2 + 3 h3)');
  check((await attr(t, 'hidden')) === null, 'toc: nav still hidden');
  check((await page.$eval('#toc-doc h2', (h) => h.id)) === 'overview', 'toc: heading not given an id');
  await page.waitForSelector(`${t} a[data-toc-id=overview][data-active]`);
  await page.click(`${t} a[data-toc-id=usage]`);
  await page.waitForFunction(() => document.querySelector('#toc-doc').scrollTop > 100);
  await page.waitForSelector(`${t} a[data-toc-id=usage][data-active]`);
  await page.waitForSelector('#toc-marks a[data-toc-id=usage][data-active]');
  check(await page.$eval(t, (n) => parseFloat(n.style.getPropertyValue('--bz-toc-indicator-h')) > 0), 'toc: indicator not measured');
  // Marks open their labels on hover.
  await page.hover('#toc-marks');
  await page.waitForFunction(() => getComputedStyle(document.querySelector('#toc-marks [data-slot=toc-label]')).opacity === '1');
  await page.mouse.move(0, 0);
  await page.$eval('#toc-doc', (el) => el.scrollTo(0, 0));
  await page.waitForSelector(`${t} a[data-toc-id=overview][data-active]`);
  await page.waitForTimeout(600);
  await shot('toc', '[data-section="Table of contents"]');
}

// ---- Attachment ----------------------------------------------------------------------------------
if (await has('Attachment')) {
  const z = '#attachment-dropzone';
  const input = `${z} input[type=file]`;
  const names = () => page.$$eval('#attachment-group [data-slot=attachment-title]', (els) => els.map((e) => e.textContent));
  // Picking files goes through the same input a drop lands on.
  await page.setInputFiles(input, [
    { name: 'hello.txt', mimeType: 'text/plain', buffer: Buffer.from('hello') },
    { name: 'tool.exe', mimeType: 'application/octet-stream', buffer: Buffer.from('MZ') },
  ]);
  await page.waitForFunction(() => [...document.querySelectorAll('#attachment-group [data-slot=attachment-title]')].some((e) => e.textContent === 'hello.txt'));
  check((await page.textContent('#attachment-rejected')).includes('tool.exe: UnsupportedType'), 'attachment: exe not rejected');
  // A dragenter on the zone lights it, a drop clears it.
  await page.dispatchEvent(input, 'dragenter');
  check((await attr(z, 'data-dragging')) === '', 'attachment: dragenter did not set data-dragging');
  await page.dispatchEvent(input, 'dragleave');
  check((await attr(z, 'data-dragging')) === null, 'attachment: dragleave did not clear data-dragging');
  check((await attr('#attachment-group [data-name="archive.zip"]', 'data-state')) === 'error', 'attachment: error state not on the card');
  await page.click('#attachment-group [aria-label="Remove archive.zip"]');
  check(!(await names()).includes('archive.zip'), 'attachment: remove did not drop the card');
  await page.mouse.move(0, 0);
  await page.$eval('#attachment-group', (el) => el.scrollTo(0, 0));
  await page.waitForTimeout(300);
  await shot('attachment', '[data-section=Attachment]');
}

// ---- Virtualizer ---------------------------------------------------------------------------------
if (await has('Virtualizer')) {
  const rows = (id) => page.$$eval(`${id} [data-bz-virtual-index]`, (els) => els.map((e) => +e.getAttribute('data-bz-virtual-index')));
  const scrollBox = (id, top) => page.$eval(id, (el, t) => { el.parentElement.scrollTop = t === 'end' ? el.parentElement.scrollHeight : t; }, top);

  const f = '#virtualizer-fixed';
  await page.waitForFunction((s) => document.querySelectorAll(`${s} [data-bz-virtual-index]`).length > 0, f);
  const first = await rows(f);
  check(first.length > 0 && first.length < 30, `virtualizer: fixed list rendered ${first.length} rows`);
  check(await page.$eval(f, (el) => el.parentElement.scrollHeight >= 10000 * 40), 'virtualizer: spacers do not cover 10,000 rows');
  await scrollBox(f, 5000 * 40);
  await page.waitForSelector(`${f} [data-bz-virtual-index="5000"]`);
  check((await page.textContent(`${f} [data-bz-virtual-index="5000"]`)).includes('Row 5000'), 'virtualizer: row 5000 text');

  const d = '#virtualizer-dynamic';
  await page.waitForSelector(`${d} [data-bz-virtual-index="0"]`);
  for (let i = 0; i < 6; i++) { await scrollBox(d, 'end'); await page.waitForTimeout(100); }
  await page.waitForSelector(`${d} [data-bz-virtual-index="999"]`);
  check(await page.$eval(d, (el) => {
    const box = el.parentElement.getBoundingClientRect();
    const last = el.querySelector('[data-bz-virtual-index="999"]').getBoundingClientRect();
    return last.bottom <= box.bottom + 1 && last.bottom > box.top;
  }), 'virtualizer: the last dynamic row is not in view at the end');

  const p = '#virtualizer-provider';
  await page.waitForSelector(`${p} [data-bz-virtual-index="0"]`);
  await scrollBox(p, 50000 * 40);
  await page.waitForFunction((s) => [...document.querySelectorAll(`${s} [data-bz-virtual-index]`)].some((e) => e.textContent === 'Record 50000'), p);
  check((await page.$$(`${p} [data-slot=skeleton]`)).length === 0, 'virtualizer: placeholders left after the window loaded');
  await scrollBox(f, 0);
  await scrollBox(d, 0);
  await scrollBox(p, 0);
  await page.waitForSelector(`${p} [data-bz-virtual-index="0"]`);
  await shot('virtualizer', '[data-section=Virtualizer]');
}

// ---- Message scroller ----------------------------------------------------------------------------
if (await has('Message scroller')) {
  const s = '#message-scroller';
  const vp = `${s} [data-slot=message-scroller-viewport]`;
  const gap = () => page.$eval(vp, (el) => el.scrollHeight - el.clientHeight - el.scrollTop);
  const endButton = `${s} [data-slot=message-scroller-button][data-direction=end]`;
  await page.waitForFunction((v) => { const el = document.querySelector(v); return el.scrollHeight - el.clientHeight - el.scrollTop < 2; }, vp);
  check((await attr(endButton, 'data-active')) === 'false', 'message scroller: end button shown at the end');
  // Scrolling up shows the button; pressing it goes back to the end.
  await page.$eval(vp, (el) => el.scrollTo(0, 0));
  await page.waitForFunction((b) => document.querySelector(b).getAttribute('data-active') === 'true', endButton);
  check((await attr(`${s} [data-slot=message-scroller-button][data-direction=start]`, 'data-active')) === 'false', 'message scroller: start button shown at the top');
  await page.click(endButton);
  await page.waitForFunction((v) => { const el = document.querySelector(v); return el.scrollHeight - el.clientHeight - el.scrollTop < 2; }, vp);
  // A new anchored turn scrolls near the top of the viewport.
  await page.click('#message-send');
  await page.waitForSelector(`${s} [data-message-id=m30]`);
  await page.waitForFunction(([v, id]) => {
    const box = document.querySelector(v).getBoundingClientRect();
    const turn = document.querySelector(`[data-message-id=${id}]`).getBoundingClientRect();
    return turn.top >= box.top && turn.top < box.top + 60;
  }, [vp, 'm30']);
  // Prepending history: the engine shifts the scroll position by what was inserted above. (It
  // measures the new rows while content-visibility:auto still sizes them at their 10rem estimate, so
  // the reader drifts by the difference once they render - upstream behaviour, not checked here.)
  await page.waitForTimeout(1000); // the anchor's smooth settle
  await page.$eval('#message-earlier', (b) => b.scrollIntoView({ block: 'center' }));
  await page.$eval(vp, (el) => el.scrollTo(0, 300));
  await page.waitForFunction((b) => document.querySelector(b).getAttribute('data-active') === 'true', endButton);
  await page.waitForTimeout(100);
  await page.click('#message-earlier');
  await page.waitForSelector(`${s} [data-message-id=m8]`);
  check((await page.$eval(vp, (el) => el.scrollTop)) > 300, 'message scroller: prepend did not shift the scroll position');
  check((await gap()) >= 0, 'message scroller: negative gap');
  await page.waitForTimeout(400);
  await shot('message-scroller', '[data-section="Message scroller"]');
}

// ---- Chart -------------------------------------------------------------------------------------
if (await has('Chart')) {
  const bar = '#chart-bar';
  check((await page.$$(`${bar} rect.bz-chart-bar`)).length === 12, 'chart: 12 bars');
  const heights = await page.$$eval(`${bar} rect.bz-chart-bar`, (rs) => rs.map((r) => r.getBoundingClientRect().height));
  check(heights.every((h) => h > 0), 'chart: a bar has no height on screen');
  // Hovering a band shows its tooltip, inside the chart, and dims the other bars.
  // Element screenshots scroll a taller target into view, which moves it out from under the pointer.
  await page.$eval(bar, (e) => e.scrollIntoView({ block: 'center' }));
  const hit = (await page.$$(`${bar} rect.bz-chart-hit`))[1];
  await hit.hover();
  await page.waitForSelector(`${bar} [data-slot=chart-tooltip]`);
  check((await page.$eval(`${bar} .bz-chart-tooltip-label`, (e) => e.textContent)) === 'Feb', 'chart: tooltip label');
  const inside = await page.$eval(bar, (root) => {
    const c = root.getBoundingClientRect(), t = root.querySelector('[data-slot=chart-tooltip]').getBoundingClientRect();
    return t.width > 0 && t.left >= c.left - 1 && t.right <= c.right + 1;
  });
  check(inside, 'chart: tooltip outside the chart');
  check((await page.$$eval(`${bar} rect.bz-chart-bar[opacity="0.55"]`, (r) => r.length)) === 10, 'chart: other bars not dimmed');
  await page.waitForTimeout(300);
  await shot('chart-hover', bar);
  await page.mouse.move(0, 0);
  await page.waitForFunction((b) => !document.querySelector(`${b} [data-slot=chart-tooltip]`), bar);
  // New data redraws the bars.
  const before = await page.$eval(`${bar} rect.bz-chart-bar`, (r) => r.getAttribute('height'));
  await page.click('#chart-shuffle');
  await page.waitForFunction(([b, h]) => document.querySelector(`${b} rect.bz-chart-bar`).getAttribute('height') !== h, [bar, before]);
  // Areas, scatter, donut.
  check((await page.$$('#chart-area path.bz-chart-area-gradient')).length === 2, 'chart: two gradient areas');
  check((await page.$$('#chart-area linearGradient')).length === 2, 'chart: gradient defs');
  check((await page.$$('#chart-scatter circle.bz-chart-point')).length === 6, 'chart: scatter points');
  check((await page.$$('#chart-pie path.bz-chart-slice')).length === 5, 'chart: five slices');
  const slice = (await page.$$('#chart-pie path.bz-chart-slice'))[0];
  await slice.hover();
  await page.waitForSelector('#chart-pie [data-slot=chart-tooltip]');
  check((await page.$eval('#chart-pie [data-slot=chart-tooltip]', (e) => e.textContent)).includes('Chrome'), 'chart: pie tooltip');
  await page.mouse.move(0, 0);
  await page.waitForTimeout(300);
  await shot('chart', '[data-section="Chart"]');
}

// ---- Data grid ---------------------------------------------------------------------------------
// The gallery's BzDataGrid (tests/e2e/grid.mjs covers the grid itself on the website): it renders in its
// card with sparklines, sorts from a header and stays inside the card.
if (await has('Data Grid')) {
  const g = '#data-grid-demo';
  await page.$eval(g, (e) => e.scrollIntoView({ block: 'center' }));
  await page.waitForSelector(`${g} [role=gridcell][data-col=customer]`);
  check((await page.getAttribute(`${g} [role=grid]`, 'aria-rowcount')) === '1001', 'data grid: not 1,000 rows');
  check((await page.$$(`${g} svg[data-slot=grid-sparkline]`)).length > 0, 'data grid: no sparklines');
  const t = await page.$eval(`${g} [role=columnheader][data-col=customer] .bz-grid-htitle`, (e) => { const r = e.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; });
  await page.mouse.click(t.x, t.y);
  await page.waitForSelector(`${g} [role=columnheader][data-col=customer][aria-sort=ascending]`);
  const fits = await page.$eval(g, (e) => {
    const card = e.closest('[data-section]').getBoundingClientRect(), r = e.getBoundingClientRect();
    return r.width > 0 && r.right <= card.right + 1;
  });
  check(fits, 'data grid: wider than its section');
  await shot('data-grid', g);
}

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'data: failed' : 'data: ok');
