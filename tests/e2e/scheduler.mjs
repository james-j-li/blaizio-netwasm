// The website's scheduler page with BlaizioNw.Scheduler's chrome (src/BlaizioNw.Scheduler): the toolbar
// (the zoom slider, presets and fits, Today, Earlier and Later, undo, the selection badge, the row
// filter), the grid (sorting, group by and folding, layouts, badge contrast), the footer (summary,
// minimap, histograms), the event filter (hide and dim), the editor below the sticky header, the context menu (Delete and its toast's
// Undo, Mark as done, Copy and Paste, New milestone, Delete N events), the editor (Shift+Enter, one undo
// per Save, as soon as possible, progress, Milestone, Escape), the link editor (lag, Remove), the View
// popover (dependency lines, density, time ranges), range-label contrast in Nova and Nova Calm, light
// and dark, the skeleton (?loading=1), the empty state (?empty=1), a phone's width and dark mode; the quick
// "New event" form (?select=report), the selection bar in the toolbar, and on an iPhone and a Pixel by real
// touch (lib/scheduler-phone.mjs): the editor, menu, link, conflict, level and View sheets, the selection bar,
// the toolbar's one scrolling row, and landscape.
// Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/scheduler.mjs artifacts/site [screenshots-dir]
import { createServer } from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';
import { pinClock } from './lib/fixed-clock.mjs';
import { touchOn, PHONES } from './lib/phone.mjs';
import { phoneChecks } from './lib/scheduler-phone.mjs';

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
    file = (await exists(join(root, '404.html'))) ? join(root, '404.html') : join(root, 'index.html');
  }
  res.writeHead(200, { 'content-type': types[extname(file)] ?? 'application/octet-stream' }).end(await readFile(file));
}).listen(0);
const base = `http://127.0.0.1:${server.address().port}`;

const browser = pinClock(await chromium.launch());
const errors = [];
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const check = (ok, msg) => { if (!ok) fail(msg); };
const watch = (page) => {
  page.on('console', (m) => {
    if (m.type() !== 'error') return;
    const at = m.location();
    errors.push(`${m.text()}${at?.url ? ` (${at.url}:${at.lineNumber}:${at.columnNumber})` : ''}`);
  });
  page.on('pageerror', (e) => errors.push(`${e.message} ${(e.stack ?? '').split('\n')[1]?.trim() ?? ''}`));
};
const shot = async (page, name) => { if (shots) await page.screenshot({ path: join(shots, `scheduler-${name}.png`) }); };
// The editor scrolled back to its top (its tabs) for a picture of the whole tab.
const editorTop = (page) => page.evaluate(() => new Promise((r) => {
  for (let e = document.querySelector('[role=tablist][aria-label="Event details"]'); e && e !== document.body; e = e.parentElement) e.scrollTop = 0;
  requestAnimationFrame(() => requestAnimationFrame(r));
}));
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
// ONLY=text runs the steps whose names hold it (to look at one part while working on it).
const step = async (name, run) => { if (process.env.ONLY && !name.includes(process.env.ONLY)) return; try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}${detail(e)} @${(e.stack.match(/scheduler.mjs:(\d+)/g) ?? []).join(',')}`); } };

// Where bars can be seen on the timeline (client pixels): right of the grid, under the header, above
// the summary row and the minimap. Defined in every page before it loads.
const boxScript = () => {
  window.__tlBox = (v) => {
    const r = v.getBoundingClientRect();
    const labels = v.querySelector('.tl-labels')?.getBoundingClientRect();
    const foot = v.querySelector('.tl-foot:not(.off)')?.getBoundingClientRect();
    return { left: labels ? Math.max(r.left, labels.right) : r.left, right: r.right, top: r.top + 52, bottom: foot && foot.height > 0 ? Math.min(r.bottom, foot.top) : r.bottom };
  };
};
const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
await page.addInitScript(boxScript);
watch(page);
// Motion off: bars land at once, so their boxes can be measured right after an edit.
await page.emulateMedia({ reducedMotion: 'reduce' });

// Ungrouped (?group=0) unless asked: the checks of editing need many bars on screen.
const open = async (p, query = '?group=0') => {
  await p.goto(base + '/scheduler' + query);
  // The app's timeline, not the prerendered one: its bars are in the HTML before the app starts (InitialViewport), and
  // the viewport loses data-initial once the page has measured it.
  await p.waitForSelector('#scheduler-demo .tl-viewport:not([data-initial]) .bar');
  await p.waitForSelector('[data-slot=scheduler-toolbar] [data-scheduler=today]');
};
// A bar wholly on screen, clear of the edges (the names column, the header, the bottom for a popover). Not the
// legend's locked one: nothing can be done to it from the timeline.
const someBar = (p) => p.$eval('#scheduler-demo .tl-viewport', (v) => {
  const r = window.__tlBox(v);
  const hit = [...v.querySelectorAll('.bar:not(.locked)')].map((b) => ({ b, q: b.getBoundingClientRect() }))
    .find(({ q }) => q.width > 40 && q.left > r.left + 20 && q.right < r.right - 60 && q.top > r.top + 8 && q.bottom < r.bottom - 40);
  return hit && { id: hit.b.dataset.id, x: hit.q.left + 14, y: hit.q.top + hit.q.height / 2, w: hit.q.width, name: hit.b.getAttribute('aria-label') };
});
const barWidth = (p, id) => p.$eval(`#scheduler-demo .bar[data-id="${id}"]`, (b) => b.getBoundingClientRect().width);
const undoLabel = (p) => p.getAttribute('#scheduler-undo', 'aria-label');
// The timeline at rest: its scroll has stopped (Today scrolls smoothly, for over a second on a slow
// machine) and no bar is gliding, so a position read now is still right when the pointer gets there.
const settled = (p) => p.waitForFunction(() => {
  const v = document.querySelector('#scheduler-demo .tl-viewport');
  const at = v.scrollLeft + ':' + v.scrollTop, was = window.__tlAt;
  window.__tlAt = at;
  window.__tlStill = at === was ? (window.__tlStill ?? 0) + 1 : 0;
  return window.__tlStill >= 3 && !v.getAnimations({ subtree: true }).some((a) => a.playState === 'running' && a.effect?.target?.classList?.contains('bar'));
}, null, { polling: 100 });
// Watches the next context menu: by the time it is shown (its style turns visible) it must have the focus. It
// used to be on screen 18 to 53 ms before it took the focus, and an Escape pressed then went to the timeline
// and left the menu open (CI, PR 58). Read the answer with menuFocusedWhenShown.
const watchMenuFocus = (p) => p.evaluate(() => {
  const seen = window.__menuFocus = { focused: null };
  const watch = new MutationObserver(() => {
    const m = document.querySelector('[data-scheduler=menu]');
    if (!m || m.style.visibility !== 'visible') return;
    watch.disconnect();
    // After every other observer of this change (the menu's own) has run, still in the same task: no key
    // can arrive in between.
    queueMicrotask(() => { seen.focused = m.contains(document.activeElement); });
  });
  watch.observe(document.body, { subtree: true, childList: true, attributes: true, attributeFilter: ['style'] });
});
const menuFocusedWhenShown = (p) => p.waitForFunction(() => window.__menuFocus.focused !== null).then(() => p.evaluate(() => window.__menuFocus.focused));
// Where a bar is now (it may have moved since it was first found).
const barPoint = (p, id) => p.$eval(`#scheduler-demo .bar[data-id="${id}"]`, (b) => { const q = b.getBoundingClientRect(); return { x: q.left + 14, y: q.top + q.height / 2 }; });

await step('toolbar', async () => {
  await open(page);
  check((await page.getAttribute('[data-slot=scheduler-toolbar]', 'role')) === 'toolbar', 'toolbar: no role=toolbar');
  check(!!(await page.getAttribute('[data-slot=scheduler-toolbar]', 'aria-label')), 'toolbar: no name');
  // Every control has a name.
  const unnamed = await page.$$eval('[data-slot=scheduler-toolbar] :is(button, input, [role=radio])', (els) =>
    els.filter((e) => !(e.getAttribute('aria-label') || e.textContent.trim() || e.getAttribute('aria-labelledby') || e.closest('label')?.textContent.trim())).map((e) => e.outerHTML.slice(0, 80)));
  check(unnamed.length === 0, 'toolbar: unnamed controls: ' + unnamed.join(' | '));
  await page.evaluate(() => window.scrollTo(0, 300));

  // Zoom: the preset menu drives the timeline, and its button and the slider name where it is.
  const pph = () => page.$eval('#scheduler-demo .tl-body', (b) => +b.dataset.pxPerHour);
  const zoomLabel = () => page.$eval('[data-scheduler=zoom-menu]', (b) => b.textContent.trim());
  const valueText = () => page.getAttribute('[data-scheduler=zoom-slider] [role=slider]', 'aria-valuetext');
  const preset = async (name) => {
    await page.click('[data-scheduler=zoom-menu]');
    await page.click(`[data-scheduler=zoom-list] [data-scheduler=preset-${name.toLowerCase()}]`);
    await page.waitForFunction((n) => document.querySelector('[data-scheduler=zoom-menu]')?.textContent.trim() === n, name);
  };
  await preset('Hours');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-body')?.dataset.pxPerHour === '40');
  check((await valueText()) === 'Hours', 'zoom: slider valuetext at Hours: ' + (await valueText()));
  check((await page.getAttribute('[data-scheduler=zoom-slider] [role=slider]', 'aria-label')) === 'Zoom', 'zoom: the slider is not named Zoom');
  // The slider: a step to the left is a little less detail, between two presets.
  await page.focus('[data-scheduler=zoom-slider] [role=slider]');
  for (let i = 0; i < 20; i++) await page.keyboard.press('ArrowLeft');
  await page.waitForFunction(() => +document.querySelector('#scheduler-demo .tl-body').dataset.pxPerHour < 39);
  check((await zoomLabel()) === 'Custom', 'zoom: the menu button does not say Custom between presets: ' + (await zoomLabel()));
  check((await valueText()) === 'between Hours and Days', 'zoom: slider valuetext between presets: ' + (await valueText()));
  // + and − multiply the scale; the slider follows.
  const sliderBefore = +(await page.getAttribute('[data-scheduler=zoom-slider] [role=slider]', 'aria-valuenow'));
  const scaleBefore = await pph();
  await page.click('#scheduler-zoom-out');
  await page.waitForFunction((b) => +document.querySelector('#scheduler-demo .tl-body').dataset.pxPerHour < b * 0.7, scaleBefore);
  check(+(await page.getAttribute('[data-scheduler=zoom-slider] [role=slider]', 'aria-valuenow')) < sliderBefore, 'zoom: the slider did not follow −');
  await preset('Weeks');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-body')?.dataset.pxPerHour === '1.25');
  check((await valueText()) === 'Weeks', 'zoom: slider valuetext at Weeks: ' + (await valueText()));
  await preset('Days');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-body')?.dataset.pxPerHour === '6');

  // Later scrolls right by most of a screen, Earlier back, Today says where it went.
  const left = () => page.$eval('#scheduler-demo .tl-viewport', (v) => v.scrollLeft);
  const before = await left();
  await page.click('#scheduler-later');
  await page.waitForFunction((b) => document.querySelector('#scheduler-demo .tl-viewport').scrollLeft > b + 500, before);
  await page.click('#scheduler-earlier');
  await page.waitForFunction((b) => Math.abs(document.querySelector('#scheduler-demo .tl-viewport').scrollLeft - b) < 40, before);
  await page.click('#scheduler-today');
  await page.waitForFunction(() => /Today/.test(document.querySelector('#scheduler-status').textContent));

  // Undo and redo: disabled with nothing to do, named after the edit, and they work.
  check(await page.isDisabled('#scheduler-undo'), 'undo: enabled before any edit');
  check((await undoLabel(page)) === 'Nothing to undo', 'undo: name before any edit: ' + (await undoLabel(page)));
  const bar = await someBar(page);
  check(bar, 'toolbar: no bar on screen');
  await page.mouse.move(bar.x, bar.y);
  await page.mouse.down();
  for (let i = 1; i <= 8; i++) await page.mouse.move(bar.x + i * 12, bar.y);
  await page.mouse.up();
  await page.waitForFunction(() => !document.querySelector('#scheduler-undo').disabled);
  check(/^Undo “Move /.test(await undoLabel(page)), 'undo: does not name the move: ' + (await undoLabel(page)));
  await page.click('#scheduler-undo');
  await page.waitForFunction(() => document.querySelector('#scheduler-undo').disabled && !document.querySelector('#scheduler-redo').disabled);
  await page.click('#scheduler-redo');
  await page.waitForFunction(() => !document.querySelector('#scheduler-undo').disabled);
  await page.click('#scheduler-undo');
  await page.waitForFunction(() => document.querySelector('#scheduler-undo').disabled);

  // Find: Enter goes to a match; no match shows a muted note for a moment.
  await page.fill('#scheduler-find', 'Job 250 ');
  await page.press('#scheduler-find', 'Enter');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .bar.selected')?.getAttribute('aria-label')?.startsWith('Job 250 '));
  await page.fill('#scheduler-find', 'nothing like this');
  await page.press('#scheduler-find', 'Enter');
  await page.waitForSelector('.bz-scheduler-find[data-state=no-match]');
  await page.waitForSelector('.bz-scheduler-find[data-state=no-match]', { state: 'detached', timeout: 4000 });
  await page.fill('#scheduler-find', '');
  await shot(page, 'toolbar');
});

await step('menu', async () => {
  await page.click('#scheduler-today');
  await settled(page);
  const bar = await someBar(page);
  check(bar, 'menu: no bar on screen');
  await page.mouse.click(bar.x, bar.y, { button: 'right' });
  await page.waitForSelector('[data-scheduler=menu][role=menu]');
  const items = await page.$$eval('[data-scheduler=menu] [role=menuitem]', (els) => els.map((e) => e.dataset.scheduler));
  check(['edit', 'rename', 'previous', 'next', 'delete'].every((i) => items.includes(i)), 'menu: items ' + items);
  check((await page.textContent('[data-scheduler=menu]')).includes(bar.name), 'menu: does not name the event');
  await shot(page, 'menu');
  await page.click('[data-scheduler=menu] [data-scheduler=delete]');
  await page.waitForSelector(`#scheduler-demo .bar[data-id="${bar.id}"]`, { state: 'detached' });
  check(/^Undo “Delete /.test(await undoLabel(page)), 'menu: undo does not name the delete');
  // The focus went back to the timeline.
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  // A toast names what was deleted; its Undo brings it back.
  const toast = await page.waitForSelector('[data-bz-toast]:has([data-action])', { timeout: 5000 });
  const toastText = await toast.textContent();
  check(/Deleted “.+”/.test(toastText) && toastText.includes('Undo'), 'toast: does not name the delete: ' + toastText);
  await shot(page, 'toast');
  await toast.$eval('[data-action]', (b) => b.click());
  await page.waitForSelector(`#scheduler-demo .bar[data-id="${bar.id}"]`);
  check(!/^Undo “Delete /.test(await undoLabel(page)), 'toast: Undo did not undo the delete');
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));

  // Escape closes it and gives the focus back, keeping the selection. The bar glided back in after
  // the undo: wait for it to land, and aim at where it is now.
  await settled(page);
  const again = await barPoint(page, bar.id);
  await watchMenuFocus(page);
  await page.mouse.click(again.x, again.y, { button: 'right' });
  await page.waitForSelector('[data-scheduler=menu][role=menu]');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=menu]', { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  check(await page.$(`#scheduler-demo .bar.selected[data-id="${bar.id}"]`), 'menu: Escape lost the selection');
  check(await menuFocusedWhenShown(page), 'menu: on screen before it had the focus (a key pressed then goes to the timeline)');

  // Empty space: a new event, four hours, named by typing.
  const empty = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const r = window.__tlBox(v);
    const bars = [...v.querySelectorAll('.bar')].map((b) => b.getBoundingClientRect());
    for (let y = r.top + 18; y < r.bottom - 30; y += 8) {
      for (let x = r.left + 40; x < r.right - 200; x += 20) {
        if (!bars.some((q) => x > q.left - 120 && x < q.right + 4 && y > q.top - 4 && y < q.bottom + 4)) return { x, y };
      }
    }
    return null;
  });
  check(empty, 'menu: no empty space on screen');
  await page.mouse.click(empty.x, empty.y, { button: 'right' });
  await page.waitForSelector('[data-scheduler=menu] [data-scheduler=new]');
  check(await page.$('[data-scheduler=menu] [data-scheduler=today]'), 'menu: no Go to today on empty space');
  await page.click('[data-scheduler=menu] [data-scheduler=new]');
  await page.waitForSelector('#scheduler-demo .tl-rename', { timeout: 5000 });
  await page.keyboard.press('Control+a');
  await page.keyboard.type('From the menu');
  await page.keyboard.press('Enter');
  await page.waitForSelector('#scheduler-demo .bar[aria-label^="From the menu"]');
  await page.keyboard.press('Control+z'); // the rename
  await page.keyboard.press('Control+z'); // the new event
  await page.waitForFunction(() => !document.querySelector('#scheduler-demo .bar[aria-label^="New event"], #scheduler-demo .bar[aria-label^="From the menu"]'));
});

await step('editor', async () => {
  const bar = await someBar(page);
  check(bar, 'editor: no bar on screen');
  await page.mouse.click(bar.x, bar.y);
  await page.waitForSelector(`#scheduler-demo .bar.selected[data-id="${bar.id}"]`);
  await page.keyboard.press('Shift+Enter');
  await page.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
  check((await page.textContent('[data-scheduler=editor-surface]')).includes('Edit event'), 'editor: no title');
  // The name has the focus, all of it selected.
  await page.waitForFunction(() => document.activeElement?.dataset.scheduler === 'editor-name');
  check(await page.evaluate(() => { const i = document.activeElement; return i.selectionStart === 0 && i.selectionEnd === i.value.length && i.value.length > 0; }), 'editor: the name is not selected');
  check(/Scheduled \w{3} \d+ \w{3} \d\d:\d\d – /.test(await page.textContent('[data-scheduler=editor-summary]')), 'editor: no schedule summary');
  // The popover sits under the bar, 384 px wide, with four tabs.
  const box = await page.$eval('[data-scheduler=editor-surface]', (e) => e.getBoundingClientRect().toJSON());
  check(Math.abs(box.width - 384) < 2, 'editor: width ' + box.width);
  const tabs = await page.$$eval('[data-scheduler=editor-tabs] [role=tab]', (t) => t.map((x) => x.textContent.trim()));
  check(tabs.join() === 'General,Schedule,Resources,Links', 'editor: tabs ' + tabs);
  await shot(page, 'editor');

  // An empty name disables Save and says why.
  await page.fill('[data-scheduler=editor-name]', ' ');
  await page.waitForSelector('[data-scheduler=editor-save][disabled]');
  check(await page.$('[data-scheduler=editor-surface] [data-slot=field-error]'), 'editor: no message for an empty name');
  await page.fill('[data-scheduler=editor-name]', bar.name);

  // More work makes the bar longer: one save.
  const before = await barWidth(page, bar.id);
  const work = Number(await page.inputValue('[data-scheduler=editor-work]'));
  await page.fill('[data-scheduler=editor-work]', String(work + 6));
  await page.press('[data-scheduler=editor-work]', 'Tab');
  await page.click('[data-scheduler=editor-save]');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  await page.waitForFunction(([id, w]) => document.querySelector(`#scheduler-demo .bar[data-id="${id}"]`)?.getBoundingClientRect().width > w + 20, [bar.id, before]);
  check(/^Undo “Edit /.test(await undoLabel(page)), 'editor: the save is not undoable: ' + (await undoLabel(page)));
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));

  // Another resource, from the combobox (its list stacks above the popover): the bar moves there.
  await page.keyboard.press('Shift+Enter');
  await page.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
  await page.click('input[data-scheduler=editor-resource]');
  await page.keyboard.press('Control+a');
  await page.keyboard.type('Paint 002');
  await page.click('[data-scheduler=editor-resources] [role=option][data-value="Paint 002"]');
  check(await page.$('[data-scheduler=editor-surface]'), 'editor: picking a resource closed it');
  await page.click('[data-scheduler=editor-save]');
  await page.waitForFunction(() => / on Paint 002: /.test(document.querySelector('#scheduler-status').textContent));
  check(/^Undo “Edit /.test(await undoLabel(page)), 'editor: the resource change is not undoable');
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Control+z');
  await page.waitForFunction(() => !/ on Paint 002: /.test(document.querySelector('#scheduler-status').textContent));

  // Escape closes it, changing nothing.
  await page.keyboard.press('Shift+Enter');
  await page.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
  await page.fill('[data-scheduler=editor-name]', 'Not kept');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  check(!(await page.$('#scheduler-demo .bar[aria-label^="Not kept"]')), 'editor: Escape kept the change');
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Control+z');
  await page.waitForFunction(([id, w]) => Math.abs(document.querySelector(`#scheduler-demo .bar[data-id="${id}"]`)?.getBoundingClientRect().width - w) < 2, [bar.id, before]);
});

await step('editor: one undo, as soon as possible, progress, milestone', async () => {
  await page.click('#scheduler-today');
  await settled(page);
  const bar = await someBar(page);
  check(bar, 'editor+: no bar on screen');
  await page.mouse.click(bar.x, bar.y);
  await page.waitForSelector(`#scheduler-demo .bar.selected[data-id="${bar.id}"]`);
  const openEditor = async () => {
    await page.keyboard.press('Shift+Enter');
    await page.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
    // The name takes the focus once it is open: wait for that before focusing anything else.
    await page.waitForFunction(() => document.activeElement?.dataset.scheduler === 'editor-name');
  };
  const closed = () => page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  const focused = () => page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));

  // Name and work in one save: one Ctrl+Z restores both.
  const before = await barWidth(page, bar.id);
  await openEditor();
  const work = Number(await page.inputValue('[data-scheduler=editor-work]'));
  await page.fill('[data-scheduler=editor-name]', 'Both at once');
  await page.fill('[data-scheduler=editor-work]', String(work + 6));
  await page.press('[data-scheduler=editor-work]', 'Tab');
  await page.click('[data-scheduler=editor-save]');
  await closed();
  await page.waitForSelector(`#scheduler-demo .bar[data-id="${bar.id}"][aria-label^="Both at once"]`);
  check(/^Undo “Edit /.test(await undoLabel(page)), 'editor+: one undo step is not named Edit: ' + (await undoLabel(page)));
  await focused();
  await page.keyboard.press('Control+z');
  await page.waitForFunction(([id, name, w]) => {
    const b = document.querySelector(`#scheduler-demo .bar[data-id="${id}"]`);
    return b && b.getAttribute('aria-label') === name && Math.abs(b.getBoundingClientRect().width - w) < 2;
  }, [bar.id, bar.name, before]);

  // A date rule saves on the Schedule tab; "as soon as possible" takes it away again.
  const start = await undoLabel(page);
  const segments = page.locator('[data-scheduler=editor-rule-date] input');
  const ruleText = () => page.textContent('[data-scheduler=editor-rule]');
  await openEditor();
  await page.click('[data-scheduler=editor-tab-schedule]');
  await page.click('[data-scheduler=editor-rule]');
  await page.click('[data-scheduler=editor-rules] [data-value="1"]');
  await segments.nth(0).fill(String(new Date().getFullYear() + 1));
  await segments.nth(1).fill('01');
  await segments.nth(2).fill('05');
  await page.waitForFunction(() => /It starts then/.test(document.querySelector('[data-scheduler=editor-panel-schedule]').textContent));
  await page.click('[data-scheduler=editor-save]');
  await closed();
  await focused();
  await openEditor();
  await page.click('[data-scheduler=editor-tab-schedule]');
  check(/Start no earlier than/.test(await ruleText()), 'editor+: the rule was not kept: ' + (await ruleText()));
  await page.click('[data-scheduler=editor-rule]');
  await page.click('[data-scheduler=editor-rules] [data-value="0"]');
  await page.click('[data-scheduler=editor-save]');
  await closed();
  await focused();
  await openEditor();
  await page.click('[data-scheduler=editor-tab-schedule]');
  check(/As soon as possible/.test(await ruleText()), 'editor+: as soon as possible did not save: ' + (await ruleText()));
  await page.keyboard.press('Escape');
  await closed();
  await focused();
  await page.keyboard.press('Control+z');
  await page.keyboard.press('Control+z');
  await page.waitForFunction((l) => document.querySelector('#scheduler-undo').getAttribute('aria-label') === l, start);
  // The bar glided back: select it again where it landed.
  await settled(page);
  const back = await barPoint(page, bar.id);
  await page.mouse.click(back.x, back.y);
  await page.waitForSelector(`#scheduler-demo .bar.selected[data-id="${bar.id}"]`);

  // Progress: the slider, in steps of 5, shown as a percentage; the bar's done part follows.
  await openEditor();
  await page.focus('[data-scheduler=editor-progress] [role=slider]');
  await page.keyboard.press('Home');
  for (let i = 0; i < 12; i++) await page.keyboard.press('ArrowRight');
  check((await page.textContent('[data-scheduler=editor-progress-value]')).trim() === '60%', 'editor+: progress reads ' + (await page.textContent('[data-scheduler=editor-progress-value]')));
  await page.click('[data-scheduler=editor-save]');
  await closed();
  await page.waitForFunction((id) => document.querySelector(`#scheduler-demo .bar[data-id="${id}"] .bar-done`)?.style.width === '60%', bar.id);
  await focused();
  await page.keyboard.press('Control+z');
  await page.waitForFunction((id) => (document.querySelector(`#scheduler-demo .bar[data-id="${id}"] .bar-done`)?.style.width ?? '') !== '60%', bar.id);

  // Milestone: the switch disables the work (0) and the bar becomes a diamond; the summary says so.
  await openEditor();
  await page.click('[data-scheduler=editor-milestone]');
  await page.waitForSelector('[data-scheduler=editor-work][disabled]');
  check((await page.inputValue('[data-scheduler=editor-work]')) === '0', 'editor+: a milestone shows work ' + (await page.inputValue('[data-scheduler=editor-work]')));
  await page.click('[data-scheduler=editor-save]');
  await closed();
  await page.waitForSelector(`#scheduler-demo .bar.milestone[data-id="${bar.id}"]`);
  await focused();
  await openEditor();
  check((await page.getAttribute('[data-scheduler=editor-milestone]', 'aria-checked')) === 'true', 'editor+: the switch is off for a milestone');
  check(/^Milestone on \w{3} \d+ \w{3} \d\d:\d\d$/.test((await page.textContent('[data-scheduler=editor-summary] .bz-scheduler-summary-text')).trim()), 'editor+: summary ' + (await page.textContent('[data-scheduler=editor-summary]')));
  await shot(page, 'editor-milestone');
  await page.keyboard.press('Escape');
  await closed();
  await focused();
  await page.keyboard.press('Control+z');
  await page.waitForSelector(`#scheduler-demo .bar.milestone[data-id="${bar.id}"]`, { state: 'detached' });
});

await step('editor tabs: each saves as one undo, Cancel changes nothing', async () => {
  await page.click('#scheduler-today');
  await settled(page);
  const bar = await someBar(page);
  check(bar, 'tabs: no bar on screen');
  if (!bar) return;
  await page.mouse.click(bar.x, bar.y);
  await page.waitForSelector(`#scheduler-demo .bar.selected[data-id="${bar.id}"]`);
  const openEditor = async (tab) => {
    await page.keyboard.press('Shift+Enter');
    await page.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
    await page.waitForFunction(() => document.activeElement?.dataset.scheduler === 'editor-name');
    if (tab) {
      await page.click(`[data-scheduler=editor-tab-${tab}]`);
      await page.waitForSelector(`[data-scheduler=editor-panel-${tab}]`);
    }
  };
  const save = async () => {
    await page.click('[data-scheduler=editor-save]');
    await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
    await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  };
  const steps = () => page.evaluate(() => document.querySelector('#scheduler-undo').getAttribute('aria-label'));
  const before = await steps();

  // Cancel changes nothing, whatever was typed on any tab.
  await openEditor();
  await page.fill('[data-scheduler=editor-name]', 'Not kept either');
  await page.click('[data-scheduler=editor-tab-schedule]');
  await page.fill('[data-scheduler=editor-priority]', '20');
  await page.click('[data-scheduler=editor-cancel]');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  check((await steps()) === before && !(await page.$('#scheduler-demo .bar[aria-label^="Not kept either"]')), 'tabs: Cancel changed something: ' + (await steps()));
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));

  // A rule without its date: a red dot on Schedule, Save waits, and the message says so in words.
  await openEditor('schedule');
  await page.click('[data-scheduler=editor-rule]');
  await page.click('[data-scheduler=editor-rules] [data-value="5"]');
  await page.waitForSelector('[data-scheduler=editor-tab-schedule][data-mark=error]');
  check(await page.isDisabled('[data-scheduler=editor-save]'), 'tabs: Save is enabled with a rule but no date');
  check(/Pick a date/.test(await page.textContent('[data-scheduler=editor-rule-error]')), 'tabs: no message for the missing date');
  check(/needs a fix/.test(await page.textContent('[data-scheduler=editor-tab-schedule]')), 'tabs: the dot says nothing to a screen reader');
  await shot(page, 'editor-schedule-error');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));

  // Schedule: a deadline, pinned, a priority and buffers in one save; one Ctrl+Z takes them all back.
  await openEditor('schedule');
  const year = String(new Date().getFullYear() + 1);
  const dl = page.locator('[data-scheduler=editor-deadline-date] input');
  await dl.nth(0).fill(year);
  await dl.nth(1).fill('02');
  await dl.nth(2).fill('01');
  await page.click('[data-scheduler=editor-pinned]');
  await page.fill('[data-scheduler=editor-priority]', '900');
  await page.press('[data-scheduler=editor-priority]', 'Tab');
  await page.fill('[data-scheduler=editor-buffer-before]', '1');
  await page.press('[data-scheduler=editor-buffer-before]', 'Tab');
  await editorTop(page);
  await shot(page, 'editor-schedule');
  await save();
  check(/^Undo “Edit /.test(await steps()), 'tabs: the Schedule save is not one Edit step: ' + (await steps()));
  await page.waitForSelector(`#scheduler-demo .bar[data-id="${bar.id}"] .bar-pin`);
  await openEditor('schedule');
  check((await page.inputValue('[data-scheduler=editor-priority]')) === '900' && (await page.getAttribute('[data-scheduler=editor-pinned]', 'aria-checked')) === 'true',
    'tabs: the Schedule tab did not keep priority and pinned');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Control+z');
  await page.waitForSelector(`#scheduler-demo .bar[data-id="${bar.id}"] .bar-pin`, { state: 'detached' });
  check((await steps()) === before, 'tabs: one Ctrl+Z did not take the whole Schedule save back: ' + (await steps()));

  // Resources: a second resource at half time, effort-driven: a bar on its row too; one Ctrl+Z.
  const bars = () => page.$$eval(`#scheduler-demo .bar[data-id="${bar.id}"]`, (b) => b.length);
  await openEditor('resources');
  await page.click('[data-scheduler=editor-add-assignment]');
  await page.waitForFunction(() => document.querySelectorAll('[data-scheduler=editor-assignment]').length === 2);
  await page.locator('[data-scheduler=editor-units]').nth(1).fill('50');
  await page.locator('[data-scheduler=editor-units]').nth(1).press('Tab');
  await page.click('[data-scheduler=editor-effort]');
  await page.waitForFunction(() => /shared by 2 resources/.test(document.querySelector('[data-scheduler=editor-duration]').textContent));
  await shot(page, 'editor-resources');
  await save();
  check(/^Undo “Edit /.test(await steps()), 'tabs: the Resources save is not one Edit step');
  await openEditor('resources');
  const rows = await page.$$eval('[data-scheduler=editor-assignment]', (r) => r.length);
  const units = await page.locator('[data-scheduler=editor-units]').nth(1).inputValue();
  check(rows === 2 && units === '50', `tabs: Resources reopened with ${rows} rows, units ${units}`);
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Control+z');
  await page.waitForFunction(() => document.querySelector('#scheduler-undo').disabled || !/^Undo “Edit /.test(document.querySelector('#scheduler-undo').getAttribute('aria-label')));
  check((await steps()) === before, 'tabs: one Ctrl+Z did not take the Resources save back');
  await openEditor('resources');
  check((await page.$$eval('[data-scheduler=editor-assignment]', (r) => r.length)) === 1, 'tabs: the second resource is still on after Ctrl+Z');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));

  // Links: the first link becomes start to start with a 2 h lead, and a new one is added; one Ctrl+Z.
  await openEditor('links');
  const links = () => page.$$eval('[data-scheduler=editor-preds] [data-scheduler=editor-link]', (r) => r.length);
  const had = await links();
  if (had > 0) {
    await page.locator('[data-scheduler=editor-preds] [data-scheduler=editor-link-type]').first().click();
    await page.click('[role=listbox] [data-value="1"]');
    await page.waitForFunction(() => /Start to start: .+ cannot start before .+ starts\./.test(document.querySelector('[data-scheduler=editor-preds] [data-scheduler=editor-link]').textContent));
    await page.locator('[data-scheduler=editor-preds] [data-scheduler=editor-link-lag]').first().fill('-2');
    await page.locator('[data-scheduler=editor-preds] [data-scheduler=editor-link-lag]').first().press('Tab');
    check(/lead/.test(await page.locator('[data-scheduler=editor-preds] [data-scheduler=editor-link-lag-word]').first().textContent()), 'tabs: a negative lag is not called a lead');
  }
  await page.click('[data-scheduler=editor-add-preds]');
  await page.keyboard.type('Job 2 · Prepare');
  await page.click('[data-scheduler=editor-preds-options] [role=option]');
  await page.waitForFunction((n) => document.querySelectorAll('[data-scheduler=editor-preds] [data-scheduler=editor-link]').length === n + 1, had);
  await editorTop(page);
  await shot(page, 'editor-links');
  await save();
  check(/^Undo “Edit /.test(await steps()), 'tabs: the Links save is not one Edit step');
  await openEditor('links');
  check((await links()) === had + 1, 'tabs: the new link was not made');
  if (had > 0) check(/Start to start/.test(await page.locator('[data-scheduler=editor-preds] [data-scheduler=editor-link-type]').first().textContent()), 'tabs: the type change was not kept');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Control+z');
  await page.waitForFunction((b) => (document.querySelector('#scheduler-undo').getAttribute('aria-label')) === b, before);
  await openEditor('links');
  check((await links()) === had, 'tabs: one Ctrl+Z did not take the links back');
  if (had > 0) check(/Finish to start/.test(await page.locator('[data-scheduler=editor-preds] [data-scheduler=editor-link-type]').first().textContent()), 'tabs: the type is not back to finish to start');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
});

// A point on a dependency line of the selected event, on screen and clear of every bar (client pixels).
const lineOf = (p) => p.evaluate(() => {
  const d = document.querySelector('#scheduler-demo .tl-dep.selected')?.getAttribute('d') ?? '';
  const body = document.querySelector('#scheduler-demo .tl-body').getBoundingClientRect();
  const vp = document.querySelector('#scheduler-demo .tl-viewport').getBoundingClientRect();
  const bars = [...document.querySelectorAll('#scheduler-demo .bar')].map((b) => b.getBoundingClientRect());
  const free = (x, y) => x > vp.left + 260 && x < vp.right - 40 && y > vp.top + 80 && y < vp.bottom - 40 && y < innerHeight - 260
    && !bars.some((q) => x > q.left - 24 && x < q.right + 24 && y > q.top - 16 && y < q.bottom + 16);
  let cur = null;
  for (const m of d.matchAll(/([MLQ])([-\d.]+),([-\d.]+)(?: ([-\d.]+),([-\d.]+))?/g)) {
    const q = m[1] === 'Q' ? { x: +m[4], y: +m[5] } : { x: +m[2], y: +m[3] };
    if (m[1] === 'L' && cur) {
      const len = Math.hypot(q.x - cur.x, q.y - cur.y);
      for (let t = 0; t <= len; t += 4) {
        const x = body.left + cur.x + (q.x - cur.x) * (t / len), y = body.top + cur.y + (q.y - cur.y) * (t / len);
        if (free(x, y)) return { x, y };
      }
    }
    cur = q;
  }
  return null;
});

await step('link editor', async () => {
  await page.click('#scheduler-today');
  await page.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'center' }));
  await page.waitForTimeout(300);
  // An event with a line drawn long enough to hit: try the bars on screen until one has one.
  const bars = await page.$$eval('#scheduler-demo .bar:not(.milestone)', (bs) => bs.map((b) => ({ id: b.dataset.id, r: b.getBoundingClientRect().toJSON() })));
  let line = null;
  let at = null;
  const depCount = () => page.evaluate(() => (document.querySelector('#scheduler-demo .tl-dep.selected')?.getAttribute('d') ?? '').split('M').length - 1);
  const box = await page.$eval('#scheduler-demo .tl-viewport', (v) => window.__tlBox(v));
  for (const { r } of bars.filter(({ r }) => r.left > box.left + 20 && r.left < box.right - 60 && r.top > box.top + 8 && r.bottom < box.bottom - 8).slice(0, 40)) {
    const point = { x: r.left + Math.min(14, r.width / 2), y: r.top + r.height / 2 };
    await page.mouse.click(point.x, point.y);
    await page.waitForTimeout(80);
    const l = await lineOf(page);
    if (l) { line = l; at = point; break; }
  }
  check(line, 'link editor: no dependency line on screen');
  if (!line) return;
  const links = await depCount();
  // The event stays selected, so its lines stay drawn. A double-click on the line opens the editor at that point.
  await page.mouse.dblclick(line.x, line.y);
  await page.waitForSelector('[data-scheduler=link-surface][role=dialog]');
  // The surface scales in from 95%: its box is read once that has ended (it measured 266 of 280 once in CI).
  await page.waitForFunction(() => !document.querySelector('[data-scheduler=link-surface]').getAnimations({ subtree: true }).some((a) => a.playState === 'running'));
  const surface = await page.$eval('[data-scheduler=link-surface]', (e) => e.getBoundingClientRect().toJSON());
  check(Math.abs(surface.width - 280) < 2, 'link editor: width ' + surface.width);
  check(Math.abs(surface.left + surface.width / 2 - line.x) < 160, 'link editor: not at the line');
  const text = await page.textContent('[data-scheduler=link-surface]');
  check(/Link/.test(text) && /From/.test(text) && /To/.test(text) && /Type/.test(text) && /cannot (start|finish) before .+ (starts|finishes)\./.test(text), 'link editor: text ' + text);
  await page.waitForFunction(() => document.activeElement?.dataset.scheduler === 'link-lag');
  await page.waitForTimeout(200);
  await shot(page, 'link-editor');
  // A new lag: Save, undoable.
  await page.fill('[data-scheduler=link-lag]', '2.5');
  await page.press('[data-scheduler=link-lag]', 'Tab');
  await page.click('[data-scheduler=link-save]');
  await page.waitForSelector('[data-scheduler=link-surface]', { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  check(/^Undo “Lag /.test(await undoLabel(page)), 'link editor: the lag is not undoable: ' + (await undoLabel(page)));
  // The line stays selected: Enter on the timeline opens the editor again, with the new lag.
  await page.waitForFunction(() => (document.querySelector('#scheduler-demo .tl-dep.picked')?.getAttribute('d') ?? '') !== '');
  await page.keyboard.press('Enter');
  await page.waitForSelector('[data-scheduler=link-surface][role=dialog]');
  await page.waitForFunction(() => document.activeElement?.dataset.scheduler === 'link-lag');
  check((await page.inputValue('[data-scheduler=link-lag]')) === '2.5', 'link editor: the lag reads ' + (await page.inputValue('[data-scheduler=link-lag]')));
  // Start to start with a 2 h lead: the line says what it means, and both are one undo step.
  const typeBefore = (await page.textContent('[data-scheduler=link-type]')).trim();
  await page.click('[data-scheduler=link-type]');
  await page.click('[data-scheduler=link-types] [data-value="1"]');
  await page.waitForFunction(() => /^Start to start: .+ cannot start before .+ starts\.$/.test(document.querySelector('[data-scheduler=link-type-hint]').textContent));
  await page.fill('[data-scheduler=link-lag]', '-2');
  await page.press('[data-scheduler=link-lag]', 'Tab');
  await page.waitForFunction(() => document.querySelector('[data-scheduler=link-lag-word]').textContent === 'h lead');
  check(/2 h of lead: the two overlap/.test(await page.textContent('[data-scheduler=link-surface]')), 'link editor: a lead is not said in words');
  await shot(page, 'link-editor-lead');
  await page.click('[data-scheduler=link-save]');
  await page.waitForSelector('[data-scheduler=link-surface]', { state: 'detached' });
  check(/^Undo “Edit the link to /.test(await undoLabel(page)), 'link editor: type and lag are not one step: ' + (await undoLabel(page)));
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Enter');
  await page.waitForSelector('[data-scheduler=link-surface][role=dialog]');
  check((await page.inputValue('[data-scheduler=link-lag]')) === '-2' && /Start to start/.test(await page.textContent('[data-scheduler=link-type]')),
    'link editor: type and lead were not kept');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=link-surface]', { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Control+z');
  await page.waitForFunction(() => /^Undo “Lag /.test(document.querySelector('#scheduler-undo').getAttribute('aria-label')));
  await page.keyboard.press('Enter');
  await page.waitForSelector('[data-scheduler=link-surface][role=dialog]');
  check((await page.inputValue('[data-scheduler=link-lag]')) === '2.5' && (await page.textContent('[data-scheduler=link-type]')).trim() === typeBefore,
    'link editor: one Ctrl+Z did not bring back the type and the lag');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=link-surface]', { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  // Remove link: gone, and undoable.
  await page.keyboard.press('Enter');
  await page.waitForSelector('[data-scheduler=link-surface][role=dialog]');
  await page.click('[data-scheduler=link-remove]');
  await page.waitForSelector('[data-scheduler=link-surface]', { state: 'detached' });
  check(/^Undo “Unlink /.test(await undoLabel(page)), 'link editor: the removal is not undoable: ' + (await undoLabel(page)));
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Control+z');
  await page.keyboard.press('Control+z');
  await page.waitForFunction(() => !/^Undo “(Lag|Unlink|Edit the link) /.test(document.querySelector('#scheduler-undo').getAttribute('aria-label')));
  check(links > 0, 'link editor: no line counted');
});

// Two bars on one row, the first ending before the second starts, both well on screen: dragging the
// first onto the second makes an overlap, which asks what to do.
const overlapPair = (p, room = 280, side = 360) => p.$eval('#scheduler-demo .tl-viewport', (v, [room, side]) => {
  const r = window.__tlBox(v);
  const bars = [...v.querySelectorAll('.bar:not(.milestone)')].map((b) => ({ id: b.dataset.id, ok: !b.classList.contains('conflict') && !b.classList.contains('locked'), row: (b.dataset.tip ?? '').split('\n')[1], q: b.getBoundingClientRect() }))
    .filter(({ q }) => q.width > 12 && q.left > r.left + 4 && q.right < r.right - 4 && q.top > r.top + 4 && q.bottom < r.bottom - 4);
  for (const a of bars) {
    if (!a.ok || a.q.width < 24 || a.q.top < 60 || a.q.bottom > innerHeight - room || a.q.left > r.right - side) continue;
    for (const b of bars) {
      if (b !== a && b.row && b.row === a.row && b.q.left > a.q.right + 4 && b.q.left - a.q.left < 400) {
        return { a: { id: a.id, x: a.q.left + 8, y: a.q.top + a.q.height / 2, left: a.q.left }, b: { id: b.id, x: b.q.left + 8 } };
      }
    }
  }
  return null;
}, [room, side]);
const dragOnto = async (p, pair) => {
  await p.mouse.move(pair.a.x, pair.a.y);
  await p.mouse.down();
  const dx = pair.b.x - pair.a.x + 6;
  for (let i = 1; i <= 10; i++) await p.mouse.move(pair.a.x + (dx * i) / 10, pair.a.y);
  await p.mouse.up();
};
const barLeft = (p, id) => p.$eval(`#scheduler-demo .bar[data-id="${id}"]`, (b) => b.getBoundingClientRect().left);

await step('conflict dialog', async () => {
  await page.click('#scheduler-today');
  await settled(page);
  const pair = await overlapPair(page);
  check(pair, 'conflict: no two bars on one row to overlap');
  if (!pair) return;
  const before = await undoLabel(page);
  const surface = '[data-scheduler=conflict-surface]';

  // Dropped on its neighbour: the dialog says so, just under the bar, with a way out ticked and Apply.
  await dragOnto(page, pair);
  await page.waitForSelector(`${surface}[role=alertdialog]`);
  const title = await page.textContent('[data-scheduler=conflict-title]');
  check(/now overlaps .+ on .+\./.test(title), 'conflict: title ' + title);
  const fixes = await page.$$eval('[data-scheduler=conflict-fix]', (f) => f.map((x) => x.dataset.kind));
  check(fixes.join() === 'LevelResource', 'conflict: fixes ' + fixes);
  check((await page.getAttribute('[data-scheduler=conflict-radio]', 'aria-checked')) === 'true', 'conflict: no way out is ticked');
  check(/delayed until nothing does/.test(await page.textContent(surface)), 'conflict: a fix does not say what it does');
  const box = await page.$eval(surface, (e) => e.getBoundingClientRect().toJSON());
  const bar = await page.$eval(`#scheduler-demo .bar[data-id="${pair.a.id}"]`, (b) => b.getBoundingClientRect().toJSON());
  check(box.top > bar.bottom - 2 && box.top < bar.bottom + 40 && Math.abs(box.left - bar.left) < 60, `conflict: not under the bar (${Math.round(box.left)},${Math.round(box.top)} vs ${Math.round(bar.left)},${Math.round(bar.bottom)})`);
  await page.waitForFunction(() => document.activeElement?.dataset.scheduler === 'conflict-radio');
  await shot(page, 'conflict');

  // Apply: the overlap is levelled; a toast names it, and its Undo takes the move and the fix back together.
  await page.click('[data-scheduler=conflict-apply]');
  await page.waitForSelector(surface, { state: 'detached' });
  check(/^Undo “Move .+ \(level .+\)”/.test(await undoLabel(page)), 'conflict: the fix is not one step with the move: ' + (await undoLabel(page)));
  const toast = await page.waitForSelector('[data-bz-toast]:has-text("Levelled ")', { timeout: 5000 });
  check(/With “Move /.test(await toast.textContent()), 'conflict: the toast does not name the edit: ' + (await toast.textContent()));
  await shot(page, 'conflict-toast');
  await toast.$eval('[data-action]', (b) => b.click());
  await page.waitForFunction((l) => document.querySelector('#scheduler-undo').getAttribute('aria-label') === l, before);
  await settled(page);
  check(Math.abs((await barLeft(page, pair.a.id)) - pair.a.left) < 2, 'conflict: Undo did not put the bar back');

  // Take the change back: the move is undone, and there is nothing to redo.
  await dragOnto(page, pair);
  await page.waitForSelector(`${surface}[role=alertdialog]`);
  await page.click('[data-scheduler=conflict-cancel]');
  await page.waitForSelector(surface, { state: 'detached' });
  await page.waitForFunction((l) => document.querySelector('#scheduler-undo').getAttribute('aria-label') === l, before);
  check(await page.isDisabled('#scheduler-redo'), 'conflict: taking it back left something to redo');
  await settled(page);
  check(Math.abs((await barLeft(page, pair.a.id)) - pair.a.left) < 2, 'conflict: taking it back did not put the bar back');

  // Escape keeps the move as it is, and the selection as it was.
  await dragOnto(page, pair);
  await page.waitForSelector(`${surface}[role=alertdialog]`);
  await page.waitForFunction(() => document.activeElement?.dataset.scheduler === 'conflict-radio');
  const selected = await page.$$eval('#scheduler-demo .bar.selected', (b) => b.map((x) => x.dataset.id).join());
  await page.keyboard.press('Escape');
  await page.waitForSelector(surface, { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  check(/^Undo “Move /.test(await undoLabel(page)), 'conflict: Escape did not keep the move');
  const after = await page.$$eval('#scheduler-demo .bar.selected', (b) => b.map((x) => x.dataset.id).join());
  check(after === selected, `conflict: Escape changed the selection (${selected} to ${after})`);
  await page.keyboard.press('Control+z');
  await page.waitForFunction((l) => document.querySelector('#scheduler-undo').getAttribute('aria-label') === l, before);
});

await step('level: split button, options, toast with details', async () => {
  await page.click('#scheduler-today');
  await settled(page);
  const before = await undoLabel(page);
  const toastOf = (text) => page.waitForSelector(`[data-bz-toast]:has-text("${text}")`, { timeout: 5000 });

  // Only the selected event: one that overlaps, picked on the timeline.
  const hit = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const r = window.__tlBox(v);
    const b = [...v.querySelectorAll('.bar.conflict:not(.milestone)')].map((b) => ({ id: b.dataset.id, name: b.getAttribute('aria-label'), q: b.getBoundingClientRect() }))
      .find(({ q }) => q.width > 20 && q.left > r.left + 10 && q.right < r.right - 10 && q.top > r.top + 8 && q.bottom < r.bottom - 8);
    return b && { id: b.id, name: b.name, x: b.q.left + Math.min(10, b.q.width / 2), y: b.q.top + b.q.height / 2 };
  });
  check(hit, 'level: no overlapping bar on screen');
  if (!hit) return;
  await page.mouse.click(hit.x, hit.y);
  await page.waitForSelector(`#scheduler-demo .bar.selected[data-id="${hit.id}"]`);
  await page.click('[data-scheduler=level-options]');
  await page.waitForSelector('[data-scheduler=level-panel]');
  check(/1 is selected/.test(await page.textContent('[data-scheduler=level-panel]')), 'level: the panel does not count the selection');
  check((await page.getAttribute('[data-scheduler=level-priority]', 'aria-checked')) === 'true', 'level: priority is not respected by default');
  await page.click('[data-scheduler=level-selected]');
  await page.waitForSelector('[data-scheduler=level-selected][aria-checked=true]');
  // A range that ends before it starts says so and holds the button back; a wide one lets it go.
  const year = new Date().getFullYear();
  const segs = async (part, y, mo, d) => {
    const i = page.locator(`[data-scheduler=${part}] input`);
    await i.nth(0).fill(String(y)); await i.nth(1).fill(mo); await i.nth(2).fill(d);
  };
  await segs('level-from', year - 1, '01', '01');
  await segs('level-to', year - 2, '12', '31');
  await page.waitForSelector('[data-scheduler=level-range-error]:not([hidden])');
  check(await page.isDisabled('[data-scheduler=level-run]'), 'level: Level is enabled with a range that ends first');
  await shot(page, 'level-options');
  await page.locator('[data-scheduler=level-to] input').nth(0).fill(String(year + 1));
  await page.waitForSelector('[data-scheduler=level-range-error][hidden]', { state: 'attached' });
  await page.click('[data-scheduler=level-run]');
  await page.waitForSelector('[data-scheduler=level-panel]', { state: 'detached' });
  check((await undoLabel(page)) === 'Undo “Level resources”', 'level: not one undo step: ' + (await undoLabel(page)));
  const only = await toastOf('Levelled: ');
  const onlyText = await only.textContent();
  const moved = Number((/Levelled: ([\d,]+) events? moved/.exec(onlyText)?.[1] ?? '0').replace(/,/g, ''));
  check(moved >= 1 && moved < 40, 'level: only the selected event moved ' + moved + ': ' + onlyText);
  // Its Undo takes the levelling back.
  await only.$eval('[data-action]', (b) => b.click());
  await page.waitForFunction((l) => document.querySelector('#scheduler-undo').getAttribute('aria-label') === l, before);

  // The main part levels everything; Details lists each move by name, from and to.
  await page.waitForSelector('[data-bz-toast]:has-text("Levelled: ")', { state: 'detached', timeout: 10000 }).catch(() => {});
  await page.click('[data-scheduler=level]');
  const all = await toastOf('Levelled: ');
  check(/Undo/.test(await all.textContent()) && /Details/.test(await all.textContent()), 'level: the toast has no Undo or Details: ' + (await all.textContent()));
  await shot(page, 'level-toast');
  await all.$eval('[data-cancel]', (b) => b.click());
  await page.waitForSelector('[data-scheduler=level-details]');
  const first = await page.textContent('[data-scheduler=level-move]');
  check(/^.+: \w{3} \d+ \w{3} \d\d:\d\d to \w{3} \d+ \w{3} \d\d:\d\d \(\+[^)]+\)$/.test(first.trim()), 'level: a move reads ' + first);
  check((await page.textContent('#scheduler-status')).includes('· 0 overlapping'), 'level: overlaps left after Level');
  // Settled: its opening animation over, then a frame painted.
  await page.waitForFunction(() => { const d = document.querySelector('[data-scheduler=level-details]'); return document.getAnimations().every((a) => a.playState !== 'running' || !(a.effect?.target && d.closest('[data-slot], [role=dialog]')?.contains(a.effect.target))); });
  await shot(page, 'level-details');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=level-details]', { state: 'detached' });
  await page.focus('#scheduler-demo .tl-viewport');
  await page.keyboard.press('Control+z');
  await page.waitForFunction((l) => document.querySelector('#scheduler-undo').getAttribute('aria-label') === l, before);
});

await step('row menu, and pin, split and deadline from the bar menu', async () => {
  await page.click('#scheduler-today');
  await settled(page);
  const before = await undoLabel(page);
  const rowMenu = '[data-scheduler=row-menu][role=menu]';
  const label = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const top = v.getBoundingClientRect().top + 60;
    const r = [...v.querySelectorAll('.tl-labels > .tl-row-label')].map((x) => ({ x, q: x.getBoundingClientRect() })).find(({ q }) => q.top > top && q.bottom < innerHeight - 200);
    return r && { key: r.x.dataset.key, name: r.x.textContent, x: r.q.left + 40, y: r.q.top + Math.min(14, r.q.height / 2), h: r.q.height };
  });
  check(label, 'row menu: no row on screen');
  if (!label) return;
  const rowHeight = () => page.$eval(`#scheduler-demo .tl-labels > [data-key="${label.key}"]`, (r) => r.getBoundingClientRect().height);
  // Right-click a row of the grid: its name, its histogram, Level this resource.
  await page.mouse.click(label.x, label.y, { button: 'right' });
  await page.waitForSelector(rowMenu);
  const items = await page.$$eval(`${rowMenu} [role=menuitem]`, (els) => els.map((e) => e.dataset.scheduler));
  check(items.includes('row-show-histogram') && items.includes('row-level'), 'row menu: items ' + items);
  check(label.name.includes(await page.textContent(`${rowMenu} .bz-scheduler-menu-title`)), 'row menu: does not name the row');
  await shot(page, 'row-menu');
  const h = await rowHeight();
  await page.click(`${rowMenu} [data-scheduler=row-show-histogram]`);
  await page.waitForSelector(rowMenu, { state: 'detached' });
  await page.waitForFunction(([k, h]) => document.querySelector(`#scheduler-demo .tl-labels > [data-key="${k}"]`).getBoundingClientRect().height > h + 4, [label.key, h]);
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.mouse.click(label.x, label.y, { button: 'right' });
  await page.waitForSelector(`${rowMenu} [data-scheduler=row-hide-histogram]`);
  await page.click(`${rowMenu} [data-scheduler=row-hide-histogram]`);
  await page.waitForFunction(([k, h]) => Math.abs(document.querySelector(`#scheduler-demo .tl-labels > [data-key="${k}"]`).getBoundingClientRect().height - h) < 2, [label.key, h]);
  // Level this resource: one undo step, and a toast.
  await page.mouse.click(label.x, label.y, { button: 'right' });
  await page.waitForSelector(rowMenu);
  await page.click(`${rowMenu} [data-scheduler=row-level]`);
  const toast = await page.waitForSelector('[data-bz-toast]:has-text("Levelled: "), [data-bz-toast]:has-text("Nothing needed to move")', { timeout: 5000 });
  if (/Levelled: /.test(await toast.textContent())) {
    check((await undoLabel(page)) === 'Undo “Level resources”', 'row menu: Level this resource is not one step: ' + (await undoLabel(page)));
    await page.keyboard.press('Control+z');
  }
  await page.waitForFunction((l) => document.querySelector('#scheduler-undo').getAttribute('aria-label') === l, before);
  // Escape closes it, and the focus goes back to the timeline.
  await page.mouse.click(label.x, label.y, { button: 'right' });
  await page.waitForSelector(rowMenu);
  await page.waitForFunction(() => document.activeElement?.closest('[data-scheduler=row-menu]'));
  await page.keyboard.press('Escape');
  await page.waitForSelector(rowMenu, { state: 'detached' });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));

  // The bar menu: Pin here, Split here (in the middle of its work) and Add deadline here, each one undo step.
  const bar = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const r = window.__tlBox(v);
    const b = [...v.querySelectorAll('.bar:not(.milestone)')].map((b) => ({ id: b.dataset.id, q: b.getBoundingClientRect(), b }))
      .find(({ q, b }) => q.width > 120 && !b.querySelector('.bar-pin, .bar-deadline') && q.left > r.left + 10 && q.right < r.right - 10 && q.top > r.top + 8 && q.bottom < innerHeight - 380);
    return b && { id: b.id, x: b.q.left + b.q.width / 2, y: b.q.top + b.q.height / 2 };
  });
  check(bar, 'bar menu: no wide bar on screen');
  if (!bar) return;
  const menu = '[data-scheduler=menu][role=menu]';
  const choose = async (part) => {
    const at = await barPoint(page, bar.id).catch(() => null);
    const point = at ? { x: (await page.$eval(`#scheduler-demo .bar[data-id="${bar.id}"]`, (b) => { const q = b.getBoundingClientRect(); return q.left + q.width / 2; })), y: at.y } : bar;
    await page.mouse.click(point.x, point.y, { button: 'right' });
    await page.waitForSelector(`${menu} [data-scheduler=${part}]`);
    await page.click(`${menu} [data-scheduler=${part}]`);
    await page.waitForSelector(menu, { state: 'detached' });
  };
  await page.mouse.click(bar.x, bar.y, { button: 'right' });
  await page.waitForSelector(menu);
  const barItems = await page.$$eval(`${menu} [role=menuitem]`, (els) => els.map((e) => e.dataset.scheduler));
  check(['pin', 'split', 'deadline'].every((i) => barItems.includes(i)), 'bar menu: items ' + barItems);
  await shot(page, 'menu-pin-split');
  await page.keyboard.press('Escape');
  await page.waitForSelector(menu, { state: 'detached' });
  await choose('pin');
  await page.waitForSelector(`#scheduler-demo .bar[data-id="${bar.id}"] .bar-pin`);
  check(/^Undo “Pin /.test(await undoLabel(page)), 'bar menu: Pin is not one step: ' + (await undoLabel(page)));
  await choose('unpin');
  await page.waitForSelector(`#scheduler-demo .bar[data-id="${bar.id}"] .bar-pin`, { state: 'detached' });
  await choose('deadline');
  await page.waitForSelector(`#scheduler-demo .bar[data-id="${bar.id}"] .bar-deadline`);
  await settled(page);
  const parts = () => page.$$eval(`#scheduler-demo .bar[data-id="${bar.id}"]`, (b) => b.length);
  const had = await parts();
  await choose('split');
  await page.waitForFunction(([id, n]) => document.querySelectorAll(`#scheduler-demo .bar[data-id="${id}"]`).length > n || /^Undo “Split /.test(document.querySelector('#scheduler-undo').getAttribute('aria-label')), [bar.id, had]);
  check(/^Undo “Split /.test(await undoLabel(page)), 'bar menu: Split is not one step: ' + (await undoLabel(page)));
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  for (let i = 0; i < 4; i++) await page.keyboard.press('Control+z');
  await page.waitForFunction((l) => document.querySelector('#scheduler-undo').getAttribute('aria-label') === l, before);
});

await step('row menu: a group header', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p, '');
  await p.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'start' }));
  await p.evaluate(() => window.scrollBy(0, -70));
  const head = await p.$eval('#scheduler-demo .tl-viewport', (v) => {
    const top = v.getBoundingClientRect().top + 40;
    const g = [...v.querySelectorAll('.tl-labels > .tl-group-label')].map((x) => ({ x, q: x.getBoundingClientRect() })).find(({ q }) => q.top > top && q.bottom < innerHeight - 160 && q.width > 0);
    return g && { x: g.q.left + 60, y: g.q.top + g.q.height / 2 };
  });
  check(head, 'row menu: no group header on screen');
  if (head) {
    await p.mouse.click(head.x, head.y, { button: 'right' });
    await p.waitForSelector('[data-scheduler=row-menu] [data-scheduler=row-collapse]');
    const rows = await p.$$eval('#scheduler-demo .tl-labels > .tl-row-label', (r) => r.length);
    await p.click('[data-scheduler=row-menu] [data-scheduler=row-collapse]');
    await p.waitForFunction((n) => document.querySelectorAll('#scheduler-demo .tl-labels > .tl-row-label').length !== n, rows);
    await p.mouse.click(head.x, head.y, { button: 'right' });
    await p.waitForSelector('[data-scheduler=row-menu] [data-scheduler=row-expand]');
    await p.click('[data-scheduler=row-menu] [data-scheduler=row-expand]');
    await p.waitForFunction((n) => document.querySelectorAll('#scheduler-demo .tl-labels > .tl-row-label').length === n, rows);
  }
  await p.close();
});

await step('this week: one of each rule, named under the timeline', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p, '');
  await p.waitForSelector('#scheduler-legend [data-showcase=holiday]');
  const parts = await p.$$eval('#scheduler-legend [data-showcase]', (b) => b.map((x) => x.dataset.showcase));
  // The examples come from the events of the week the page opens on: each is there when such an event is.
  check(parts.length >= 4, 'legend: only ' + parts);
  await p.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'start' }));
  await p.evaluate(() => window.scrollBy(0, -70));
  await settled(p);
  check(await p.$('#scheduler-demo .tl-header :text("Holiday"), #scheduler-demo :text-is("Holiday")'), 'legend: the holiday is not marked on the timeline');
  await shot(p, 'page');
  const marks = { deadline: '.bar-deadline', pinned: '.bar-pin' };
  check(parts.includes('locked'), 'legend: no locked event: ' + parts);
  for (const part of parts.filter((x) => x !== 'holiday')) {
    await p.click(`#scheduler-legend [data-showcase=${part}]`);
    const id = await p.waitForFunction(() => document.querySelector('#scheduler-demo .bar.selected')?.dataset.id).then((h) => h.jsonValue());
    if (marks[part]) check(await p.$(`#scheduler-demo .bar[data-id="${id}"] ${marks[part]}`), `legend: ${part} has no mark`);
    if (part === 'locked') check(await p.$(`#scheduler-demo .bar.locked[data-id="${id}"]`), 'legend: the locked event has no lock');
    if (part === 'shared') {
      await p.waitForFunction((i) => document.querySelectorAll(`#scheduler-demo .bar[data-id="${i}"]`).length >= 2, id).catch(() => fail('legend: the event on two crews has one bar'));
    }
  }
  await p.close();
});

// Empty space on screen, clear of every bar (client pixels), or null.
const emptySpot = (p) => p.$eval('#scheduler-demo .tl-viewport', (v) => {
  const r = window.__tlBox(v);
  const bars = [...v.querySelectorAll('.bar')].map((b) => b.getBoundingClientRect());
  // On screen: the page may be taller above the timeline than the window.
  for (let y = r.top + 18; y < Math.min(r.bottom, innerHeight) - 30; y += 8) {
    for (let x = r.left + 40; x < r.right - 200; x += 20) {
      if (!bars.some((q) => x > q.left - 120 && x < q.right + 30 && y > q.top - 6 && y < q.bottom + 6)) return { x, y };
    }
  }
  return null;
});
const menuItems = (p) => p.$$eval('[data-scheduler=menu] [role=menuitem]', (els) => els.map((e) => e.dataset.scheduler));
const closeMenu = async (p) => {
  // The menu takes the focus a frame after it opens; Escape before that goes to the page (slow runners show it).
  await p.waitForFunction(() => document.querySelector('[data-scheduler=menu]')?.contains(document.activeElement), null, { timeout: 3000 }).catch(() => {});
  await p.keyboard.press('Escape');
  await p.waitForSelector('[data-scheduler=menu]', { state: 'detached' });
};

await step('menu: done, copy and paste, milestone', async () => {
  await page.click('#scheduler-today');
  await page.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'center' }));
  await page.waitForTimeout(300);
  const bar = await someBar(page);
  check(bar, 'menu+: no bar on screen');
  // Mark as done fills the bar; Ctrl+Z empties it again.
  await page.mouse.click(bar.x, bar.y, { button: 'right' });
  await page.waitForSelector('[data-scheduler=menu][role=menu]');
  let items = await menuItems(page);
  check(['copy', 'cut'].every((i) => items.includes(i)) && (items.includes('done') || items.includes('not-done')), 'menu+: event items ' + items);
  const doneBefore = await page.$eval(`#scheduler-demo .bar[data-id="${bar.id}"]`, (b) => b.querySelector('.bar-done')?.style.width ?? '');
  await page.click(`[data-scheduler=menu] [data-scheduler=${items.includes('done') ? 'done' : 'not-done'}]`);
  await page.waitForFunction(([id, w]) => (document.querySelector(`#scheduler-demo .bar[data-id="${id}"] .bar-done`)?.style.width ?? '') !== w, [bar.id, doneBefore]);
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Control+z');
  await page.waitForFunction(([id, w]) => (document.querySelector(`#scheduler-demo .bar[data-id="${id}"] .bar-done`)?.style.width ?? '') === w, [bar.id, doneBefore]);

  // Copy from the menu, then Paste here on empty space: a copy, a toast, one Ctrl+Z.
  await page.mouse.click(bar.x, bar.y, { button: 'right' });
  await page.waitForSelector('[data-scheduler=menu] [data-scheduler=copy]');
  await page.click('[data-scheduler=menu] [data-scheduler=copy]');
  await page.waitForSelector('[data-scheduler=menu]', { state: 'detached' });
  const spot = await emptySpot(page);
  check(spot, 'menu+: no empty space on screen');
  const count = () => page.$$eval(`#scheduler-demo .bar[aria-label^="${bar.name.split(',')[0]}"]`, (b) => b.length);
  const copies = await count();
  await page.mouse.click(spot.x, spot.y, { button: 'right' });
  await page.waitForSelector('[data-scheduler=menu][role=menu]');
  items = await menuItems(page);
  check(['paste', 'new', 'new-milestone', 'today'].every((i) => items.includes(i)), 'menu+: empty-space items ' + items);
  await page.click('[data-scheduler=menu] [data-scheduler=paste]');
  await page.waitForFunction(() => /^Undo “Paste /.test(document.querySelector('#scheduler-undo').getAttribute('aria-label')));
  await page.waitForSelector('[data-bz-toast]:has-text("Pasted 1 event")', { timeout: 5000 });
  await page.waitForFunction(() => document.activeElement?.classList.contains('tl-viewport'));
  await page.keyboard.press('Control+z');
  await page.waitForFunction(() => !/^Undo “Paste /.test(document.querySelector('#scheduler-undo').getAttribute('aria-label')));
  check((await count()) === copies, 'menu+: the paste was not undone');

  // New milestone here: a diamond, named by typing.
  await page.mouse.click(spot.x, spot.y, { button: 'right' });
  await page.waitForSelector('[data-scheduler=menu] [data-scheduler=new-milestone]');
  await page.click('[data-scheduler=menu] [data-scheduler=new-milestone]');
  await page.waitForSelector('#scheduler-demo .tl-rename', { timeout: 5000 });
  await page.keyboard.press('Control+a');
  await page.keyboard.type('Gate');
  await page.keyboard.press('Enter');
  await page.waitForSelector('#scheduler-demo .bar.milestone[aria-label^="Gate"]');
  await page.keyboard.press('Control+z'); // the name
  await page.keyboard.press('Control+z'); // the milestone
  await page.waitForFunction(() => !document.querySelector('#scheduler-demo .bar[aria-label^="Gate"], #scheduler-demo .bar[aria-label^="Milestone"]'));
});

await step('several selected', async () => {
  // Ctrl+click two bars: the toolbar counts them, the menu speaks of both, and the x lets go.
  const bars = await page.$$eval('#scheduler-demo .bar:not(.milestone)', (bs) => bs.map((b) => ({ id: b.dataset.id, r: b.getBoundingClientRect().toJSON() })));
  const vp = await page.$eval('#scheduler-demo .tl-viewport', (v) => window.__tlBox(v));
  const two = bars.filter(({ r }) => r.width > 30 && r.left > vp.left + 20 && r.right < vp.right - 40 && r.top > vp.top + 8 && r.bottom < vp.bottom - 20).slice(0, 2);
  check(two.length === 2, 'selection: fewer than two bars on screen');
  if (two.length < 2) return;
  check(!(await page.isVisible('[data-scheduler=selection]')), 'selection: the badge shows for one or none');
  await page.mouse.click(two[0].r.left + 10, two[0].r.top + two[0].r.height / 2);
  await page.keyboard.down('Control');
  await page.mouse.click(two[1].r.left + 10, two[1].r.top + two[1].r.height / 2);
  await page.keyboard.up('Control');
  await page.waitForSelector('[data-scheduler=selection]', { state: 'visible' });
  check((await page.textContent('[data-scheduler=selection]')).includes('2 selected'), 'selection: badge reads ' + (await page.textContent('[data-scheduler=selection]')));
  await shot(page, 'selection');
  await page.mouse.click(two[1].r.left + 10, two[1].r.top + two[1].r.height / 2, { button: 'right' });
  await page.waitForSelector('[data-scheduler=menu][role=menu]');
  const items = await menuItems(page);
  const text = await page.textContent('[data-scheduler=menu]');
  check(text.includes('2 events') && !items.includes('edit') && !items.includes('rename'), 'selection: menu ' + items + ' / ' + text);
  check((await page.textContent('[data-scheduler=menu] [data-scheduler=delete]')).includes('Delete 2 events'), 'selection: Delete does not say how many');
  await closeMenu(page);
  await page.click('[data-scheduler=clear-selection]');
  await page.waitForSelector('[data-scheduler=selection]', { state: 'hidden' });
  check(!(await page.$('#scheduler-demo .bar.selected')), 'selection: the x left a bar selected');
});

await step('time ranges', async () => {
  // Next week (the maintenance) on screen; View hides the Warning tone, then shows it again.
  await page.click('#scheduler-today');
  await page.click('#scheduler-later');
  await page.waitForTimeout(400);
  const warnings = () => page.$$eval('#scheduler-demo .tone-warning', (els) => els.length);
  check((await warnings()) > 0, 'ranges: no maintenance range on screen');
  await page.click('#scheduler-view');
  await page.waitForSelector('[data-scheduler=view-panel] [data-scheduler=ranges]');
  const tones = await page.$$eval('[data-scheduler=view-panel] .bz-scheduler-tone', (els) => els.map((e) => e.textContent.trim()));
  check(tones.includes('Maintenance') && tones.includes('Deadlines') && tones.includes('Crews away'), 'ranges: tone rows ' + tones);
  await shot(page, 'view-ranges');
  await page.click('[data-scheduler=tone-warning]');
  await page.waitForFunction(() => document.querySelectorAll('#scheduler-demo .tone-warning').length === 0);
  await page.click('[data-scheduler=tone-warning]');
  await page.waitForFunction(() => document.querySelectorAll('#scheduler-demo .tone-warning').length > 0);
  // The switch hides them all.
  await page.click('[data-scheduler=ranges-all]');
  await page.waitForFunction(() => document.querySelectorAll('#scheduler-demo :is(.tl-range, .tl-deadline)').length === 0);
  await page.click('[data-scheduler=ranges-all]');
  await page.waitForFunction(() => document.querySelectorAll('#scheduler-demo .tone-warning').length > 0);
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=view-panel]', { state: 'detached' });
  await page.click('#scheduler-today');
});

await step('view', async () => {
  await page.click('#scheduler-view');
  await page.waitForSelector('[data-scheduler=view-panel]');
  await shot(page, 'view');
  // Every dependency line: the body leaves focus mode and draws them.
  await page.click('[data-scheduler=deps] [data-value=All]');
  await page.waitForFunction(() => !document.querySelector('#scheduler-demo .tl-body').dataset.deps && document.querySelector('#scheduler-demo path.tl-dep:not(.selected)').getAttribute('d')?.length > 0);
  await page.click('[data-scheduler=deps] [data-value=Off]');
  await page.waitForFunction(() => !document.querySelector('#scheduler-demo path.tl-dep:not(.selected)').getAttribute('d'));
  await page.click('[data-scheduler=deps] [data-value=Focus]');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-body').dataset.deps === 'focus');
  // Density: compact rows, then back.
  const rowHeight = () => page.$eval('#scheduler-demo .tl-viewport', (v) => v.style.getPropertyValue('--tl-row-height'));
  await page.click('[data-scheduler=density] [data-value=Compact]');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-viewport').classList.contains('tl-compact'));
  check((await rowHeight()) === '28px', 'view: compact row height ' + (await rowHeight()));
  await page.click('[data-scheduler=density] [data-value=Default]');
  await page.waitForFunction(() => !document.querySelector('#scheduler-demo .tl-viewport').classList.contains('tl-compact'));
  await page.click('[data-scheduler=zebra]');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-viewport').classList.contains('tl-zebra'));
  await page.click('[data-scheduler=zebra]');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=view-panel]', { state: 'detached' });
});

await step('read-only', async () => {
  // Undo, Redo and Level hide while the timeline is read-only (the page's own switch, in the toolbar's
  // trailing slot), and the menu leaves out what would edit.
  check(await page.isVisible('#scheduler-level'), 'read-only: Level hidden while editable');
  await page.click('#scheduler-readonly');
  await page.waitForSelector('#scheduler-level', { state: 'hidden' });
  check(!(await page.isVisible('#scheduler-undo')), 'read-only: Undo still shown');
  const bar = await someBar(page);
  await page.mouse.click(bar.x, bar.y, { button: 'right' });
  await page.waitForSelector('[data-scheduler=menu][role=menu]');
  const items = await page.$$eval('[data-scheduler=menu] [role=menuitem]', (els) => els.map((e) => e.dataset.scheduler));
  check(!items.some((i) => ['edit', 'rename', 'delete'].includes(i)), 'read-only: the menu offers edits: ' + items);
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=menu]', { state: 'detached' });
  await page.click('#scheduler-readonly');
  await page.waitForSelector('#scheduler-level', { state: 'visible' });
});

// Every piece of text (and every filled input) in a surface against what is behind it: below 4.5:1 is listed.
const lowContrast = (p, selector) => p.$eval(selector, (surface) => {
    const rgb = (c) => { const m = c.match(/[\d.]+/g)?.map(Number) ?? [0, 0, 0, 1]; return { r: m[0], g: m[1], b: m[2], a: m[3] ?? 1 }; };
    // Resolve any colour syntax (oklch too) to rgb through a canvas.
    const ctx = document.createElement('canvas').getContext('2d');
    const solid = (c) => { ctx.fillStyle = '#000'; ctx.fillStyle = c; ctx.fillRect(0, 0, 1, 1); const d = ctx.getImageData(0, 0, 1, 1).data; ctx.clearRect(0, 0, 1, 1); return { r: d[0], g: d[1], b: d[2] }; };
    const lum = ({ r, g, b }) => [r, g, b].map((v) => { v /= 255; return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4; }).reduce((s, v, i) => s + v * [0.2126, 0.7152, 0.0722][i], 0);
    const behind = (el) => { for (let e = el; e; e = e.parentElement) { const c = getComputedStyle(e).backgroundColor; if (rgb(c).a > 0.5) return solid(c); } return solid(getComputedStyle(document.body).backgroundColor); };
    const out = [];
    const walker = document.createTreeWalker(surface, NodeFilter.SHOW_TEXT);
    for (let n = walker.nextNode(); n; n = walker.nextNode()) {
      const el = n.parentElement;
      if (!n.textContent.trim() || !el.getClientRects().length || getComputedStyle(el).visibility === 'hidden') continue;
      const fg = solid(getComputedStyle(el).color), bg = behind(el);
      const [a, b] = [lum(fg), lum(bg)].sort((x, y) => y - x);
      const ratio = (a + 0.05) / (b + 0.05);
      if (ratio < 4.5) out.push(`${n.textContent.trim().slice(0, 30)} ${ratio.toFixed(2)}`);
    }
    for (const input of surface.querySelectorAll('input')) {
      if (!input.value || input.disabled) continue;
      const fg = solid(getComputedStyle(input).color), bg = behind(input);
      const [a, b] = [lum(fg), lum(bg)].sort((x, y) => y - x);
      if ((a + 0.05) / (b + 0.05) < 4.5) out.push(`input ${input.value.slice(0, 20)} ${((a + 0.05) / (b + 0.05)).toFixed(2)}`);
    }
    return out;
  });

await step('dark editor', async () => {
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  const bar = await someBar(page);
  await page.mouse.click(bar.x, bar.y);
  await page.keyboard.press('Shift+Enter');
  await page.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
  await page.waitForTimeout(300);
  // Every piece of text in the editor against what is behind it: no light-on-light (or dark-on-dark).
  const low = await lowContrast(page, '[data-scheduler=editor-surface]');
  check(low.length === 0, 'dark editor: low contrast: ' + low.join('; '));
  await shot(page, 'editor-dark');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
});

await step('dark link editor', async () => {
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  await page.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'center' }));
  const bars = await page.$$eval('#scheduler-demo .bar:not(.milestone)', (bs) => bs.map((b) => b.getBoundingClientRect().toJSON()));
  let line = null;
  const box = await page.$eval('#scheduler-demo .tl-viewport', (v) => window.__tlBox(v));
  for (const r of bars.filter((r) => r.left > box.left + 20 && r.left < box.right - 60 && r.top > box.top + 8 && r.bottom < box.bottom - 8).slice(0, 40)) {
    await page.mouse.click(r.left + Math.min(14, r.width / 2), r.top + r.height / 2);
    await page.waitForTimeout(80);
    line = await lineOf(page);
    if (line) break;
  }
  check(line, 'dark link editor: no line on screen');
  if (line) {
    await page.mouse.dblclick(line.x, line.y);
    await page.waitForSelector('[data-scheduler=link-surface][role=dialog]');
    await page.waitForTimeout(300);
    const low = await lowContrast(page, '[data-scheduler=link-surface]');
    check(low.length === 0, 'dark link editor: low contrast: ' + low.join('; '));
    await shot(page, 'link-editor-dark');
    await page.keyboard.press('Escape');
    await page.waitForSelector('[data-scheduler=link-surface]', { state: 'detached' });
  }
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
});

await step('range labels', async () => {
  // A range's name is written on its tint (and a resource's range on its hatching too): 4.5:1 and up,
  // over the row shading, in light and dark, Nova and Nova Calm.
  for (const cls of [[], ['dark'], ['preset-calm'], ['preset-calm', 'dark']]) {
    await page.evaluate((cls) => { document.documentElement.classList.remove('dark', 'preset-calm'); for (const c of cls) document.documentElement.classList.add(c); }, cls);
    const low = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
      const ctx = document.createElement('canvas').getContext('2d');
      const solid = (c) => { ctx.clearRect(0, 0, 1, 1); ctx.fillStyle = '#000'; ctx.fillStyle = c; ctx.fillRect(0, 0, 1, 1); const d = ctx.getImageData(0, 0, 1, 1).data; return [d[0], d[1], d[2], d[3] / 255]; };
      const lum = ([r, g, b]) => [r, g, b].map((x) => { x /= 255; return x <= 0.03928 ? x / 12.92 : ((x + 0.055) / 1.055) ** 2.4; }).reduce((t, x, i) => t + x * [0.2126, 0.7152, 0.0722][i], 0);
      const over = (fg, bg) => [0, 1, 2].map((i) => fg[i] * fg[3] + bg[i] * (1 - fg[3])).concat(1);
      const ratio = (a, b) => { const [x, y] = [lum(a), lum(b)].sort((p, q) => q - p); return (x + 0.05) / (y + 0.05); };
      const s = getComputedStyle(v);
      const shade = over(solid(s.getPropertyValue('--tl-weekend')), over(solid(s.getPropertyValue('--tl-night')), solid(s.getPropertyValue('--tl-surface'))));
      const out = [];
      for (const t of ['neutral', 'accent', 'warning', 'danger']) {
        const tint = over(solid(s.getPropertyValue(`--tl-range-${t}`)), shade);
        const hatch = over(solid(s.getPropertyValue(`--tl-range-${t}-hatch`)), tint);
        const text = solid(s.getPropertyValue(`--tl-range-${t}-text`));
        const worst = Math.min(ratio(text, tint), ratio(text, hatch));
        if (worst < 4.5) out.push(`${t} ${worst.toFixed(2)}`);
      }
      return out;
    });
    check(low.length === 0, `range labels (${cls.join(' ') || 'nova'}): low contrast: ${low.join(', ')}`);
  }
  await page.evaluate(() => document.documentElement.classList.remove('dark', 'preset-calm'));
});

await step('nova calm', async () => {
  // Calm's quieter timeline tokens (styles/preset-calm.css), light and dark; Nova's otherwise.
  const tokens = () => page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const s = getComputedStyle(v);
    return ['--tl-shadow', '--tl-grid', '--tl-bar-radius', '--tl-surface'].map((t) => s.getPropertyValue(t).trim()).join(' | ');
  });
  const nova = await tokens();
  await page.evaluate(() => document.documentElement.classList.add('preset-calm'));
  const calm = await tokens();
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  const calmDark = await tokens();
  await page.evaluate(() => document.documentElement.classList.remove('preset-calm'));
  const novaDark = await tokens();
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
  check(calm !== nova, 'calm: the timeline tokens are Nova\'s: ' + calm);
  check(calmDark !== calm && calmDark !== novaDark, 'calm dark: tokens ' + calmDark);
  check(/rgba\(0, 0, 0, 0\.5\)/.test(novaDark), 'nova dark: the timeline\'s own dark shadow is gone: ' + novaDark);
});

// ---- Timeline 0.5: zoom fits, the row filter, the grid, groups, layouts, the footer, the event filter --

const openView = async () => {
  await page.click('#scheduler-view');
  await page.waitForSelector('[data-scheduler=view-panel]');
  await page.waitForTimeout(150);
};
const closeView = async () => {
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=view-panel]', { state: 'detached' });
};

await step('zoom: fit', async () => {
  await page.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'start' }));
  await page.evaluate(() => window.scrollBy(0, -70));
  // Fit selection waits for a selection.
  await page.click('[data-scheduler=zoom-menu]');
  await page.waitForSelector('[data-scheduler=zoom-list]');
  check((await page.getAttribute('[data-scheduler=fit-selection]', 'aria-disabled')) === 'true' || (await page.getAttribute('[data-scheduler=fit-selection]', 'data-disabled')) !== null,
    'zoom: Fit selection is enabled with nothing selected');
  await shot(page, 'zoom-menu');
  // Fit project: the whole project, start to end marker, across the screen.
  await page.click('[data-scheduler=zoom-list] [data-scheduler=fit]');
  await page.waitForFunction(() => +document.querySelector('#scheduler-demo .tl-body').dataset.pxPerHour < 1.25);
  await page.waitForTimeout(400);
  const fit = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const box = window.__tlBox(v);
    const end = v.querySelector('.tl-marker.end').getBoundingClientRect();
    const body = v.querySelector('.tl-body').getBoundingClientRect();
    return { box, end: end.left, start: body.left, scrollLeft: v.scrollLeft };
  });
  check(fit.end > fit.box.left && fit.end < fit.box.right, `zoom: Fit leaves the project's end off screen (${fit.end} not in ${fit.box.left}-${fit.box.right})`);
  check(fit.scrollLeft < 60, 'zoom: Fit does not start at the project start: scrollLeft ' + fit.scrollLeft);
  check((await page.textContent('[data-scheduler=zoom-menu]')).trim() === 'Custom', 'zoom: the menu does not say Custom after a fit');
  await shot(page, 'fit');
  await page.click('[data-scheduler=zoom-menu]');
  await page.click('[data-scheduler=zoom-list] [data-scheduler=preset-days]');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-body')?.dataset.pxPerHour === '6');
  await page.click('#scheduler-today');
  await settled(page);
  // Empty space: Zoom to fit in the menu.
  const spot = await emptySpot(page);
  if (spot) {
    await page.mouse.click(spot.x, spot.y, { button: 'right' });
    await page.waitForSelector('[data-scheduler=menu][role=menu]');
    check((await menuItems(page)).includes('zoom-fit'), 'menu: no Zoom to fit on empty space');
    await closeMenu(page);
  }
});

await step('row filter', async () => {
  const count = () => page.textContent('[data-scheduler=filter-count]');
  check((await count()).trim() === '', 'filter: a count shows with no filter');
  await page.fill('#scheduler-filter', 'Paint');
  await page.waitForFunction(() => document.querySelector('[data-scheduler=filter-count]')?.textContent === '38 of 300 rows');
  const names = await page.$$eval('#scheduler-demo .tl-labels .tl-row-label', (rows) => rows.map((r) => r.textContent));
  check(names.length > 0 && names.every((n) => n.includes('Paint')), 'filter: rows that do not match: ' + names.filter((n) => !n.includes('Paint')).slice(0, 3).join(' | '));
  await shot(page, 'filter');
  await page.click('[data-scheduler=filter-clear]');
  await page.waitForFunction(() => document.querySelector('[data-scheduler=filter-count]')?.textContent === '');
  check((await page.inputValue('#scheduler-filter')) === '', 'filter: clear left text');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-labels')?.getAttribute('aria-rowcount') === '300');
});

await step('sort', async () => {
  const head = '#scheduler-demo .tl-col-head[data-col=status]';
  check((await page.getAttribute(head, 'aria-sort')) === 'none', 'sort: status starts sorted');
  await page.click(head + ' .tl-sort');
  await page.waitForFunction((h) => document.querySelector(h).getAttribute('aria-sort') === 'ascending', head);
  const first = await page.$$eval('#scheduler-demo .tl-labels .tl-row-label .tl-badge', (b) => b.slice(0, 3).map((x) => x.textContent));
  check(first.every((t) => t === 'Active'), 'sort: ascending status does not start with Active: ' + first.join(', '));
  await page.click(head + ' .tl-sort');
  await page.waitForFunction((h) => document.querySelector(h).getAttribute('aria-sort') === 'descending', head);
  await page.click(head + ' .tl-sort');
  await page.waitForFunction((h) => document.querySelector(h).getAttribute('aria-sort') === 'none', head);
});

await step('group by', async () => {
  await openView();
  await page.click('[data-scheduler=group-by]');
  await page.click('[data-scheduler=group-by-list] [data-value=Department]');
  await page.waitForSelector('#scheduler-demo .tl-group-label');
  // Grouped another way, the rows go back to the top a moment later: wait for the first group to be drawn there.
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-group-label')?.textContent.includes('Assembly'), null, { timeout: 5000 }).catch(() => {});
  const groups = await page.$$eval('#scheduler-demo .tl-group-label', (g) => g.map((x) => x.textContent));
  check(groups[0]?.includes('Assembly'), 'group by: the first group is not Assembly: ' + groups[0]);
  await shot(page, 'grouped');
  await page.click('[data-scheduler=collapse-all]');
  await page.waitForFunction(() => document.querySelectorAll('#scheduler-demo .tl-labels .tl-row-label').length === 0);
  check((await page.$$('#scheduler-demo .tl-group-label')).length === 8, 'group by: Collapse all does not leave the 8 headers');
  await page.click('[data-scheduler=expand-all]');
  await page.waitForSelector('#scheduler-demo .tl-labels .tl-row-label');
  await page.click('[data-scheduler=group-by]');
  await page.click('[data-scheduler=group-by-list] [data-value=None]');
  await page.waitForSelector('#scheduler-demo .tl-group-label', { state: 'detached' });
  await closeView();
});

await step('layout', async () => {
  const heights = () => page.$$eval('#scheduler-demo .tl-labels .tl-row-label', (rows) => [...new Set(rows.map((r) => Math.round(r.getBoundingClientRect().height)))]);
  check((await heights()).length > 1, 'layout: Stack rows are all one height (no overlaps on screen?)');
  await openView();
  await page.click('[data-scheduler=layout] [data-value=Pack]');
  await page.waitForFunction(() => /thinner/.test(document.querySelector('[data-scheduler=layout-hint]').textContent));
  await page.waitForTimeout(200);
  const packed = await heights();
  check(packed.length === 1, 'layout: Pack rows differ in height: ' + packed.join(', '));
  await page.click('[data-scheduler=layout] [data-value=Overlap]');
  await page.waitForFunction(() => /over each other/.test(document.querySelector('[data-scheduler=layout-hint]').textContent));
  await page.click('[data-scheduler=layout] [data-value=Stack]');
  await page.waitForFunction(() => /grows/.test(document.querySelector('[data-scheduler=layout-hint]').textContent));
  await closeView();
});

await step('footer: summary, minimap, histograms', async () => {
  const foot = (cls) => page.$eval(`#scheduler-demo .${cls}`, (e) => !e.classList.contains('off') && e.getBoundingClientRect().height > 0);
  check(await foot('tl-minimap-row'), 'minimap: not shown on a wide screen');
  check(await foot('tl-summary-row'), 'summary: not shown by default');
  await openView();
  await page.click('[data-scheduler=minimap]');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-minimap-row').classList.contains('off'));
  await page.click('[data-scheduler=minimap]');
  await page.waitForFunction(() => !document.querySelector('#scheduler-demo .tl-minimap-row').classList.contains('off'));
  await page.click('[data-scheduler=summary] [data-value=Hours]');
  await page.waitForFunction(() => /Booked hours/.test(document.querySelector('#scheduler-demo .tl-summary-row').textContent));
  await page.click('[data-scheduler=summary] [data-value=Off]');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-summary-row').classList.contains('off'));
  await page.click('[data-scheduler=summary] [data-value=Events]');
  await page.waitForFunction(() => !document.querySelector('#scheduler-demo .tl-summary-row').classList.contains('off'));
  // Every histogram: each row grows by one.
  const height = () => page.$eval('#scheduler-demo .tl-body-row', (r) => parseFloat(r.style.height));
  const before = await height();
  await page.click('[data-scheduler=histograms]');
  await page.waitForFunction((b) => parseFloat(document.querySelector('#scheduler-demo .tl-body-row').style.height) > b + 300 * 20, before);
  await shot(page, 'histograms');
  await page.click('[data-scheduler=histograms]');
  await page.waitForFunction((b) => parseFloat(document.querySelector('#scheduler-demo .tl-body-row').style.height) === b, before);
  await closeView();
});

await step('event filter', async () => {
  const bars = () => page.$$eval('#scheduler-demo .bar', (b) => b.length);
  const all = await bars();
  check(!(await page.isVisible('[data-scheduler=filter-mode-section]')), 'event filter: Filtered events shows with no filter');
  await page.click('#scheduler-event-filter button:has-text("Unfinished")');
  await page.waitForFunction((n) => document.querySelectorAll('#scheduler-demo .bar').length < n, all);
  await openView();
  check(await page.isVisible('[data-scheduler=filter-mode-section]'), 'event filter: no Filtered events choice while a filter is on');
  await page.click('[data-scheduler=filter-mode] [data-value=Dim]');
  await page.waitForSelector('#scheduler-demo .bar.filtered');
  await closeView();
  await shot(page, 'event-filter-dim');
  await openView();
  await page.click('[data-scheduler=filter-mode] [data-value=Hide]');
  await closeView();
  await page.click('#scheduler-event-filter button:has-text("Overlapping")');
  await page.waitForFunction(() => [...document.querySelectorAll('#scheduler-demo .bar')].every((b) => b.classList.contains('conflict')));
  await page.click('#scheduler-event-filter button:has-text("All")');
  await page.waitForFunction((n) => document.querySelectorAll('#scheduler-demo .bar').length >= n, all);
});

await step('badges', async () => {
  // The grid's badges: their text 4.5:1 and up on their tint, light and dark, Nova and Nova Calm.
  for (const cls of [[], ['dark'], ['preset-calm'], ['preset-calm', 'dark']]) {
    await page.evaluate((cls) => { document.documentElement.classList.remove('dark', 'preset-calm'); for (const c of cls) document.documentElement.classList.add(c); }, cls);
    const low = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
      const ctx = document.createElement('canvas').getContext('2d');
      const solid = (c) => { ctx.clearRect(0, 0, 1, 1); ctx.fillStyle = '#000'; ctx.fillStyle = c; ctx.fillRect(0, 0, 1, 1); const d = ctx.getImageData(0, 0, 1, 1).data; return [d[0], d[1], d[2], d[3] / 255]; };
      const lum = ([r, g, b]) => [r, g, b].map((x) => { x /= 255; return x <= 0.03928 ? x / 12.92 : ((x + 0.055) / 1.055) ** 2.4; }).reduce((t, x, i) => t + x * [0.2126, 0.7152, 0.0722][i], 0);
      const over = (fg, bg) => [0, 1, 2].map((i) => fg[i] * fg[3] + bg[i] * (1 - fg[3])).concat(1);
      const ratio = (a, b) => { const [x, y] = [lum(a), lum(b)].sort((p, q) => q - p); return (x + 0.05) / (y + 0.05); };
      const s = getComputedStyle(v);
      const surface = solid(s.getPropertyValue('--tl-surface'));
      const out = [];
      for (const t of ['neutral', 'accent', 'warning', 'danger']) {
        const tint = over(solid(s.getPropertyValue(`--tl-badge-${t}`)), surface);
        const r = ratio(solid(s.getPropertyValue(`--tl-badge-${t}-text`)), tint);
        if (r < 4.5) out.push(`${t} ${r.toFixed(2)}`);
      }
      // And a badge as drawn.
      const b = v.querySelector('.tl-badge');
      if (b) {
        const bs = getComputedStyle(b);
        const r = ratio(solid(bs.color), over(solid(bs.backgroundColor), surface));
        if (r < 4.5) out.push(`${b.textContent} as drawn ${r.toFixed(2)}`);
      }
      return out;
    });
    check(low.length === 0, `badges (${cls.join(' ') || 'nova'}): low contrast: ${low.join(', ')}`);
    if (cls.includes('dark')) await shot(page, `grid-${cls.join('-')}`);
  }
  await page.evaluate(() => document.documentElement.classList.remove('dark', 'preset-calm'));
});

await step('editor below the header', async () => {
  // A short window and a bar low on it: the editor opens above the bar but not over the sticky header.
  await page.setViewportSize({ width: 1440, height: 640 });
  await page.click('#scheduler-today');
  await settled(page);
  const header = await page.$eval('header', (h) => h.getBoundingClientRect().bottom);
  const target = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const box = window.__tlBox(v);
    const bars = [...v.querySelectorAll('.bar:not(.milestone)')].map((b) => ({ b, q: b.getBoundingClientRect() }))
      .filter(({ q }) => q.width > 40 && q.left > box.left + 20 && q.right < box.right - 60 && q.top > box.top + 8 && q.bottom < box.bottom - 8);
    const low = bars.sort((a, b) => b.q.top - a.q.top)[0];
    return low && { id: low.b.dataset.id, top: low.q.top - v.getBoundingClientRect().top };
  });
  check(target, 'editor: no bar to open');
  if (!target) return;
  // Scroll the page so that the bar sits 100 px from the window's bottom.
  await page.evaluate(({ top }) => {
    const v = document.querySelector('#scheduler-demo .tl-viewport');
    const y = v.getBoundingClientRect().top + top;
    window.scrollBy(0, y - (innerHeight - 100));
  }, target);
  await page.waitForTimeout(200);
  const bar = await page.$eval(`#scheduler-demo .bar[data-id="${target.id}"]`, (b) => b.getBoundingClientRect().toJSON());
  await page.mouse.click(bar.left + 14, bar.top + bar.height / 2);
  await page.keyboard.press('Shift+Enter');
  await page.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
  await page.waitForTimeout(300);
  const surface = await page.$eval('[data-scheduler=editor-surface]', (e) => e.getBoundingClientRect().toJSON());
  check(surface.top >= header - 1, `editor: over the sticky header (top ${surface.top}, header ends at ${header})`);
  check(surface.bottom <= 640 + 1, `editor: past the window's bottom (${surface.bottom})`);
  await shot(page, 'editor-low');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  await page.setViewportSize({ width: 1440, height: 900 });
});

// ---- phone ----------------------------------------------------------------------------------------
const phone = await browser.newPage({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
await phone.addInitScript(boxScript);
watch(phone);
await step('phone', async () => {
  await open(phone);
  await phone.waitForTimeout(300);
  const over = await phone.evaluate(() => document.documentElement.scrollWidth - innerWidth);
  check(over <= 0, `phone: the page scrolls ${over} px sideways`);
  // The toolbar wraps inside the page.
  // The toolbar fits; its row of controls scrolls inside it (lib/scheduler-phone.mjs plays that by touch).
  const right = await phone.$eval('[data-slot=scheduler-toolbar]', (t) => Math.max(t.getBoundingClientRect().right,
    ...[...t.querySelectorAll('button, input')].filter((e) => e.offsetParent && !e.closest('[data-scheduler=toolbar-row]')).map((e) => e.getBoundingClientRect().right)));
  check(right <= 390, 'phone: the toolbar or a control outside its scrolling row reaches ' + right);
  await phone.$eval('[data-slot=scheduler-toolbar]', (t) => t.scrollIntoView());
  await shot(phone, 'phone');
  // The editor is a bottom sheet on a phone.
  await phone.focus('#scheduler-demo .tl-viewport');
  await phone.keyboard.press('ArrowRight'); // selects the first event on screen
  await phone.waitForSelector('#scheduler-demo .bar.selected');
  await phone.keyboard.press('Shift+Enter');
  await phone.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
  check(await phone.$('[data-scheduler=editor-surface].bz-scheduler-editor-sheet'), 'phone: the editor is not a bottom sheet');
  const over2 = await phone.evaluate(() => document.documentElement.scrollWidth - innerWidth);
  check(over2 <= 0, `phone: the editor makes the page scroll ${over2} px sideways`);
  await phone.waitForTimeout(300);
  await shot(phone, 'phone-editor');
  await phone.keyboard.press('Escape');
  await phone.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
});

await step('phone: conflict dialog', async () => {
  // A phone: the keyboard moves a bar later, step by step, until it overlaps its neighbour; the
  // question comes as a bottom sheet, its buttons in a footer that stays on screen.
  const p = await browser.newPage({ viewport: { width: 390, height: 844 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  await p.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'start' }));
  await p.focus('#scheduler-demo .tl-viewport');
  await p.keyboard.press('ArrowRight'); // selects the first event on screen
  await p.waitForSelector('#scheduler-demo .bar.selected');
  // One that overlaps nothing yet: ] goes to the next on its row.
  for (let k = 0; k < 12 && (await p.$('#scheduler-demo .bar.selected.conflict')); k++) {
    const was = await p.$eval('#scheduler-demo .bar.selected', (b) => b.dataset.id);
    await p.keyboard.press(']');
    await p.waitForFunction((w) => document.querySelector('#scheduler-demo .bar.selected')?.dataset.id !== w, was);
  }
  let asked = false;
  for (let i = 0; i < 60 && !asked; i++) {
    // Each step changes the bar's times (its tip), or asks.
    const tip = await p.evaluate(() => document.querySelector('#scheduler-demo .bar.selected')?.dataset.tip ?? '');
    await p.keyboard.press('ArrowRight');
    await p.waitForFunction((t) => document.querySelector('[data-scheduler=conflict-surface]') || (document.querySelector('#scheduler-demo .bar.selected')?.dataset.tip ?? '') !== t, tip);
    asked = !!(await p.$('[data-scheduler=conflict-surface]'));
  }
  check(asked, 'phone conflict: moving a bar along its row never overlapped');
  if (asked) {
    await p.waitForSelector('[data-scheduler=conflict-surface].bz-scheduler-conflict-sheet[role=alertdialog]');
    // Measured once the dialog has stopped opening; a failure names what reaches past the edge.
    await p.waitForFunction(() => !document.querySelector('[data-scheduler=conflict-surface]').getAnimations({ subtree: true }).some((a) => a.playState === 'running'));
    const { over, who } = await p.evaluate(() => {
      const edge = document.documentElement.clientWidth;
      const who = [...document.querySelectorAll('body *')]
        .filter((e) => { const r = e.getBoundingClientRect(); return r.width > 0 && r.right > edge + 0.5 && !e.closest('.tl-viewport, pre, [data-slot=code-block]'); })
        .slice(0, 4)
        .map((e) => `${e.tagName.toLowerCase()}${e.dataset.scheduler ? '[' + e.dataset.scheduler + ']' : ''}${e.dataset.slot ? '{' + e.dataset.slot + '}' : ''}.${String(e.className.baseVal ?? e.className).slice(0, 40)} right ${e.getBoundingClientRect().right.toFixed(1)}`);
      return { over: document.documentElement.scrollWidth - innerWidth, who: `inner ${innerWidth}, client ${edge}: ${who.join('; ')}` };
    });
    check(over <= 0, `phone conflict: the dialog makes the page scroll ${over} px sideways (${who})`);
    const right = await p.$eval('[data-scheduler=conflict-surface]', (d) => Math.max(...[...d.querySelectorAll('button')].map((b) => b.getBoundingClientRect().right)));
    check(right <= 390, 'phone conflict: a button reaches ' + right);
    await shot(p, 'phone-conflict');
    await p.keyboard.press('Escape');
    await p.waitForSelector('[data-scheduler=conflict-surface]', { state: 'detached' });
  }
  await p.close();
});


// ---- phones, by touch ------------------------------------------------------------------------------
for (const device of PHONES) {
  await phoneChecks(device, { browser, base, step, check, fail, watch, shot: (p, name) => shot(p, name) });
}

// ---- 0.7.0 on a wide screen: the quick New event form, the selection bar in the toolbar ----------------
await step('quick New event (?select=report)', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  await p.addInitScript(boxScript);
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p, '?group=0&select=report');
  await p.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'center' }));
  await settled(p);
  const spot = await emptySpot(p);
  check(spot, 'quick: no empty space to drag across');
  if (!spot) { await p.close(); return; }
  const before = await p.$$eval('#scheduler-demo .bar', (b) => b.length);
  await p.mouse.move(spot.x, spot.y);
  await p.mouse.down();
  for (let i = 1; i <= 10; i++) await p.mouse.move(spot.x + i * 12, spot.y);
  await p.mouse.up();
  await p.waitForSelector('[data-scheduler=quick-surface]');
  check((await p.$$eval('#scheduler-demo .bar', (b) => b.length)) === before, 'quick: a drag made an event before the form was saved');
  check((await p.inputValue('[data-scheduler=quick-name]')) === 'New event', 'quick: the name does not start as New event');
  await p.fill('[data-scheduler=quick-name]', 'Site visit');
  await shot(p, 'quick');
  await p.click('[data-scheduler=quick-save]');
  await p.waitForSelector('[data-scheduler=quick-surface]', { state: 'detached' });
  await p.waitForSelector('#scheduler-demo .bar[aria-label="Site visit"]');
  // Drawn over a day off (a holiday), the event starts on the next working day: the chart brings it on screen.
  await settled(p);
  const seen = await p.$eval('#scheduler-demo .tl-viewport', (v) => {
    const r = window.__tlBox(v), q = v.querySelector('.bar[aria-label="Site visit"]').getBoundingClientRect();
    return q.right > r.left && q.left < r.right && q.bottom > r.top && q.top < r.bottom;
  });
  check(seen, 'quick: the new event is not on screen');
  // Cancel clears the range and makes nothing (on empty space as the chart is now).
  const spot2 = await emptySpot(p);
  check(spot2, 'quick: no empty space for Cancel');
  if (!spot2) { await p.close(); return; }
  await p.mouse.move(spot2.x, spot2.y);
  await p.mouse.down();
  for (let i = 1; i <= 10; i++) await p.mouse.move(spot2.x + i * 12, spot2.y);
  await p.mouse.up();
  await p.waitForSelector('[data-scheduler=quick-surface]');
  await p.click('[data-scheduler=quick-cancel]');
  await p.waitForSelector('[data-scheduler=quick-surface]', { state: 'detached' });
  check((await p.$$eval('#scheduler-demo .bar[aria-label="New event"]', (b) => b.length)) === 0, 'quick: Cancel made an event');
  await p.close();
});

await step('selection bar in the toolbar (a wide touch screen)', async () => {
  const context = await browser.newContext({ viewport: { width: 1280, height: 860 }, hasTouch: true, reducedMotion: 'reduce' });
  const p = await context.newPage();
  await p.addInitScript(boxScript);
  watch(p);
  const t = await touchOn(context, p);
  await open(p);
  await p.$eval('#scheduler-demo .tl-viewport', (v) => v.scrollIntoView({ block: 'center', behavior: 'instant' }));
  await settled(p);
  const b = await someBar(p);
  await t.press({ x: Math.round(b.x + 10), y: Math.round(b.y) });
  await p.waitForSelector('[data-scheduler=menu] [data-scheduler=select-several]');
  check(!(await p.$('[data-scheduler-sheet][data-scheduler=menu]')), 'selection bar: on a wide screen the menu is a sheet');
  await p.click('[data-scheduler=menu] [data-scheduler=select-several]');
  await p.waitForSelector('[data-scheduler=selection-bar]:not([hidden])');
  const where = await p.$eval('[data-scheduler=selection-bar]', (e) => ({ inToolbar: !!e.closest('[data-slot=scheduler-toolbar]'), position: getComputedStyle(e).position }));
  check(where.inToolbar && where.position !== 'fixed', 'selection bar: not in the toolbar on a wide screen: ' + JSON.stringify(where));
  check(/^1 selected/.test(await p.textContent('[data-scheduler=selection-count]')), 'selection bar: the count');
  await p.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'start' }));
  await shot(p, 'selection-bar-desktop');
  await p.click('[data-scheduler=selection-done]');
  await p.waitForSelector('[data-scheduler=selection-bar][hidden]', { state: 'attached' });
  await context.close();
});

// ---- 0.7.0 parts 2 and 3: Export and Import, the unplanned list, repeating events, language and zone ------
// A calendar file of two events tomorrow and one that cannot be read (no start), made in the page's (pinned) day.
const sampleIcs = (p) => p.evaluate(() => {
  const d = new Date(Date.now() + 86400000);
  const day = d.toISOString().slice(0, 10).replaceAll('-', '');
  return ['BEGIN:VCALENDAR', 'VERSION:2.0', 'PRODID:-//checks//EN',
    'BEGIN:VEVENT', 'UID:a@checks', `DTSTART:${day}T100000Z`, `DTEND:${day}T120000Z`, 'SUMMARY:Imported audit', 'END:VEVENT',
    'BEGIN:VEVENT', 'UID:b@checks', `DTSTART:${day}T130000Z`, `DTEND:${day}T140000Z`, 'SUMMARY:Imported call', 'END:VEVENT',
    'BEGIN:VEVENT', 'UID:c@checks', 'SUMMARY:No start', 'END:VEVENT', 'END:VCALENDAR'].join('\r\n');
});
const exportItem = async (p, kind) => {
  await p.click('[data-scheduler=export]');
  await p.waitForSelector(`[data-scheduler=export-menu] [data-scheduler=${kind}]`);
  await p.click(`[data-scheduler=export-menu] [data-scheduler=${kind}]`);
};
const closeExport = async (p) => {
  await p.click('[data-scheduler=export-surface] [data-scheduler=export-cancel]');
  await p.waitForSelector('[data-scheduler=export-surface]', { state: 'detached' });
};

await step('export: spreadsheet, picture, print, calendar file', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 }, acceptDownloads: true });
  await p.addInitScript(boxScript);
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  await p.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'start' }));
  // The menu: the four files and Import.
  await p.click('[data-scheduler=export]');
  await p.waitForSelector('[data-scheduler=export-menu]');
  const items = await p.$$eval('[data-scheduler=export-menu] [role=menuitem]', (els) => els.map((e) => e.dataset.scheduler));
  check(JSON.stringify(items) === JSON.stringify(['export-csv', 'export-png', 'export-print', 'export-ics', 'import-ics']), 'export: menu items ' + items);
  await shot(p, 'export-menu');
  await p.keyboard.press('Escape');
  await p.waitForSelector('[data-scheduler=export-menu]', { state: 'detached' });

  // CSV: what goes in, how many lines, and the download.
  await exportItem(p, 'export-csv');
  await p.waitForSelector('[data-scheduler=export-surface][data-kind=csv] [data-scheduler=csv-lines]');
  const lines = await p.textContent('[data-scheduler=csv-lines]');
  check(/^\d{3,} lines$/.test(lines.trim()), 'export: csv lines ' + lines);
  await p.click('[data-scheduler=csv-what] [data-value=rows]');
  await p.waitForFunction((was) => document.querySelector('[data-scheduler=csv-lines]').textContent !== was, lines);
  const [csv] = await Promise.all([p.waitForEvent('download'), p.click('[data-scheduler=export-surface] [data-scheduler=export-download]')]);
  check(csv.suggestedFilename() === 'workshop-plan-rows.csv', 'export: csv file name ' + csv.suggestedFilename());
  await p.waitForSelector('[data-scheduler=export-surface]', { state: 'detached' });

  // Picture: its size and a preview drawn in the dialog.
  await exportItem(p, 'export-png');
  await p.waitForSelector('[data-scheduler=png-preview] :is(img, canvas)');
  const size = await p.textContent('[data-scheduler=png-size]');
  check(/^\d+ × \d+ px$/.test(size.trim()), 'export: picture size ' + size);
  await p.click('[data-scheduler=png-scale] [data-value="2"]');
  await p.waitForFunction((was) => document.querySelector('[data-scheduler=png-size]').textContent !== was, size);
  await shot(p, 'export-png');
  await closeExport(p);

  // Print: the pages previewed, more of them two pages wide.
  await exportItem(p, 'export-print');
  await p.waitForSelector('[data-scheduler=print-preview] .tl-print-page');
  await p.waitForFunction(() => /\d+ pages/.test(document.querySelector('[data-scheduler=print-pages]').textContent));
  const one = await p.$$eval('[data-scheduler=print-preview] .tl-print-page', (e) => e.length);
  await p.click('[data-scheduler=print-wide] [data-value="2"]');
  await p.waitForFunction((n) => document.querySelectorAll('[data-scheduler=print-preview] .tl-print-page').length >= n * 2, one);
  await p.click('[data-scheduler=print-orientation] [data-value=portrait]');
  await shot(p, 'export-print');
  await closeExport(p);

  // A calendar file, at once.
  const [ics] = await Promise.all([p.waitForEvent('download'), exportItem(p, 'export-ics')]);
  check(ics.suggestedFilename() === 'workshop-plan.ics', 'export: ics file name ' + ics.suggestedFilename());
  const text = await readFile(await ics.path(), 'utf8');
  check(text.startsWith('BEGIN:VCALENDAR') && text.includes('X-WR-CALNAME:Workshop plan') && (text.match(/BEGIN:VEVENT/g) ?? []).length > 1000, 'export: ics text');
  await p.close();
});

await step('import a calendar file: what it found, then one undo', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  await p.addInitScript(boxScript);
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  await exportItem(p, 'import-ics');
  await p.waitForSelector('[data-scheduler=export-surface][data-kind=import] [data-scheduler=import-text]');
  check(await p.isDisabled('[data-scheduler=import-add]'), 'import: Add before anything was read');
  await p.fill('[data-scheduler=import-text]', await sampleIcs(p));
  await p.click('[data-scheduler=import-read]');
  await p.waitForSelector('[data-scheduler=import-found]:not([hidden])');
  check((await p.textContent('[data-scheduler=import-found] .bz-scheduler-section-title')).trim() === '2 events found', 'import: count');
  check((await p.$$eval('[data-scheduler=import-events] li', (l) => l.length)) === 2, 'import: list');
  check((await p.$$eval('[data-scheduler=import-warnings] li', (l) => l.length)) >= 1, 'import: no warning for the event without a start');
  check((await p.textContent('[data-scheduler=import-add]')).includes('Add 2 events'), 'import: Add button');
  await shot(p, 'import');
  await p.click('[data-scheduler=import-add]');
  await p.waitForSelector('[data-scheduler=export-surface]', { state: 'detached' });
  await p.waitForFunction(() => document.querySelector('#scheduler-undo')?.getAttribute('aria-label') === 'Undo “Added 2 events”');
  await p.click('#scheduler-undo');
  await p.waitForFunction(() => document.querySelector('#scheduler-redo')?.getAttribute('aria-label') === 'Redo “Added 2 events”');
  await p.close();
});

await step('unplanned list: search, a refused place, plan one by keyboard, undo puts it back', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  await p.addInitScript(boxScript);
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  await p.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'center' }));
  await settled(p);
  // Shut at first: the toolbar's button (with its count) opens it beside the chart.
  check((await p.getAttribute('[data-scheduler=backlog-toggle]', 'aria-pressed')) === 'false', 'unplanned: open at first');
  await p.click('[data-scheduler=backlog-toggle]');
  await p.waitForSelector('[data-scheduler=backlog][data-open=true]');
  await settled(p);
  const items = () => p.$$eval('[data-scheduler=backlog] [data-drag-key]', (e) => e.map((i) => i.dataset.dragKey));
  check((await items()).length === 8, 'unplanned: 8 jobs');
  check((await p.textContent('[data-scheduler=backlog-count]')).trim() === '8 to plan', 'unplanned: count');
  check((await p.textContent('[data-scheduler=backlog] .bz-scheduler-backlog-work')).trim() === '6 h', 'unplanned: duration badge');
  await p.fill('[data-scheduler=backlog-search]', 'weld');
  await p.waitForFunction(() => document.querySelectorAll('[data-scheduler=backlog] [data-drag-key]').length === 1);
  await p.fill('[data-scheduler=backlog-search]', 'nothing like it');
  await p.waitForSelector('[data-scheduler=backlog] .bz-scheduler-backlog-empty:not([hidden])');
  await p.fill('[data-scheduler=backlog-search]', '');
  await p.waitForFunction(() => document.querySelectorAll('[data-scheduler=backlog] [data-drag-key]').length === 8);
  // The keyboard: Enter picks it up over the first row (Assembly 001): a welding job is refused there, and says why.
  await p.focus('[data-drag-key=weld-bracket]');
  await p.keyboard.press('Enter');
  await p.waitForSelector('[data-scheduler=backlog-refusal]:not([hidden])');
  check((await p.textContent('[data-scheduler=backlog-refusal]')).includes('needs a Welding crew'), 'unplanned: refusal reason');
  check(await p.$('#scheduler-demo .tl-drop-row.refused'), 'unplanned: the refused row is not drawn refused');
  await shot(p, 'unplanned-refused');
  // Down to Welding 001: allowed; Enter places it.
  await p.keyboard.press('ArrowDown');
  await p.waitForSelector('[data-scheduler=backlog-refusal][hidden]', { state: 'attached' });
  await p.keyboard.press('Enter');
  await p.waitForFunction(() => !document.querySelector('[data-scheduler=backlog] [data-drag-key=weld-bracket]'));
  check((await p.textContent('[data-scheduler=backlog-count]')).trim() === '7 to plan', 'unplanned: count after planning');
  check((await p.textContent('[data-scheduler=backlog-said]')).includes('“Weld frame bracket” planned on Welding 001'), 'unplanned: what it said');
  await p.waitForSelector('#scheduler-demo .bar[aria-label^="Weld frame bracket"]');
  await shot(p, 'unplanned-planned');
  // Undo: it is back in the list; Redo: gone again.
  await p.click('#scheduler-undo');
  await p.waitForSelector('[data-scheduler=backlog] [data-drag-key=weld-bracket]');
  await p.click('#scheduler-redo');
  await p.waitForFunction(() => !document.querySelector('[data-scheduler=backlog] [data-drag-key=weld-bracket]'));
  // The toolbar's button hides and shows the list.
  await p.click('[data-scheduler=backlog-toggle]');
  await p.waitForSelector('[data-scheduler=backlog][data-open=false]', { state: 'attached' });
  check(!(await p.isVisible('[data-scheduler=backlog] .bz-scheduler-backlog-body')), 'unplanned: still shown after hiding');
  await p.click('[data-scheduler=backlog-toggle]');
  await p.waitForSelector('[data-scheduler=backlog][data-open=true]');
  await p.close();
});

await step('repeating event: Edit series, its rule and summary, which-ones dialog, Detach', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  await p.addInitScript(boxScript);
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  await p.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'center' }));
  await p.click('[data-showcase=repeats]');
  await settled(p);
  const walk = '#scheduler-demo .bar[aria-label^="Safety walk"]';
  await p.waitForSelector(walk);
  const at = await p.$eval(walk, (b) => { const q = b.getBoundingClientRect(); return { x: q.left + Math.min(10, q.width / 2), y: q.top + q.height / 2 }; });
  await p.mouse.click(at.x, at.y, { button: 'right' });
  await p.waitForSelector('[data-scheduler=menu] [data-scheduler=edit-series]');
  check(await p.$('[data-scheduler=menu] [data-scheduler=detach]'), 'repeat: no Detach from series');
  await shot(p, 'repeat-menu');
  await p.click('[data-scheduler=menu] [data-scheduler=edit-series]');
  await p.waitForSelector('[data-scheduler=repeat-badge]:not([hidden])');
  await p.click('[role=tab]:has-text("Schedule")');
  await p.waitForSelector('[data-scheduler=repeat-summary]');
  check((await p.textContent('[data-scheduler=repeat-summary]')).trim() === 'Every week on Tuesday until 7 February', 'repeat: summary ' + await p.textContent('[data-scheduler=repeat-summary]'));
  await p.fill('[data-scheduler=repeat-interval]', '2');
  await p.keyboard.press('Tab');
  await p.click('[data-scheduler=repeat-day][data-day="4"]');
  await p.waitForFunction(() => document.querySelector('[data-scheduler=repeat-summary]').textContent.trim() === 'Every 2 weeks on Tuesday and Thursday until 7 February');
  await editorTop(p);
  await shot(p, 'repeat-editor');
  // No day at all: it says so, and Save waits.
  await p.click('[data-scheduler=repeat-day][data-day="2"]');
  await p.click('[data-scheduler=repeat-day][data-day="4"]');
  await p.waitForSelector('.bz-scheduler-editor-section .bz-scheduler-field-error:not([hidden])');
  check(await p.isDisabled('[data-scheduler=editor-save]'), 'repeat: Save with no day');
  await p.click('[data-scheduler=repeat-day][data-day="2"]');
  await p.click('[data-scheduler=editor-save]');
  await p.waitForSelector('[data-scheduler=editor-save]', { state: 'detached' });
  // Moving an occurrence asks which ones it is for.
  await settled(p);
  await p.click(walk);
  await p.keyboard.press('ArrowRight');
  await p.waitForSelector('[data-scheduler=recurring-surface] [data-scheduler=recurring-thisone]');
  const choices = await p.$$eval('[data-scheduler=recurring-surface] .bz-scheduler-recurring-choice', (b) => b.map((e) => e.dataset.scheduler));
  check(choices.includes('recurring-all') && choices.includes('recurring-thisone'), 'repeat: choices ' + choices);
  await shot(p, 'repeat-dialog');
  await p.click('[data-scheduler=recurring-surface] [data-scheduler=recurring-thisone]');
  await p.waitForSelector('[data-scheduler=recurring-surface]', { state: 'detached' });
  await p.close();
});

await step('language and time zone in View', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  await p.addInitScript(boxScript);
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  await p.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'start' }));
  const view = async () => { await p.click('#scheduler-view'); await p.waitForSelector('[data-scheduler=view-panel]'); };
  await view();
  check(await p.$('[data-scheduler=view-panel] [data-scheduler=view-language]'), 'language: no picker in View');
  check(await p.$('[data-scheduler=view-panel] [data-scheduler=view-zone]'), 'zone: no picker in View');
  await shot(p, 'view-language-zone');
  // German: the toolbar's words follow.
  await p.click('[data-scheduler=view-language]');
  await p.click('[data-scheduler=view-language-list] [data-value=de]');
  await p.waitForFunction(() => document.querySelector('#scheduler-today')?.textContent.trim() === 'Heute');
  check((await p.textContent('#scheduler-view')).trim() === 'Ansicht', 'language: View in German');
  // A zone: the list opens in place; your zone and the common ones first; a search finds Tokyo.
  await p.click('[data-scheduler=view-zone]');
  await p.waitForSelector('[data-scheduler=view-zone-list] [data-group=common]');
  await p.fill('[data-scheduler=view-zone-search]', 'tokyo');
  await p.click('[data-scheduler=view-zone-list] [data-zone="Asia/Tokyo"]');
  await p.waitForFunction(() => document.querySelector('[data-scheduler=view-zone]').textContent.includes('Tokyo · UTC+09:00'));
  // A second zone's row in the header.
  await p.click('[data-scheduler=view-second-zone]');
  await p.click('[data-scheduler=view-second-zone-list] [data-zone="America/New_York"]');
  await p.waitForFunction(() => document.querySelector('[data-scheduler=view-second-zone]').textContent.includes('New York'));
  await shot(p, 'view-zone');
  // Arabic: the chrome reads right to left.
  await p.click('[data-scheduler=view-language]');
  await p.click('[data-scheduler=view-language-list] [data-value=ar]');
  await p.waitForFunction(() => document.querySelector('#scheduler-toolbar')?.getAttribute('dir') === 'rtl');
  check((await p.textContent('#scheduler-today')).trim() === 'اليوم', 'language: Today in Arabic');
  await p.keyboard.press('Escape');
  await p.close();
});

// ---- loading and empty ----------------------------------------------------------------------------
await step('skeleton', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await p.goto(base + '/scheduler?loading=1');
  await p.waitForSelector('#scheduler-demo [data-slot=scheduler-skeleton][role=status]');
  const rows = await p.$$eval('#scheduler-demo .bz-scheduler-skeleton-row', (r) => r.map((row) => row.querySelectorAll('.bz-scheduler-skeleton-bar').length));
  check(rows.length >= 8 && rows.every((n) => n >= 2 && n <= 3), 'skeleton: rows and bars ' + rows);
  const lefts = await p.$$eval('#scheduler-demo .bz-scheduler-skeleton-row', (r) => r.map((row) => row.querySelector('.bz-scheduler-skeleton-bar')?.style.left));
  check(new Set(lefts).size > 3, 'skeleton: the bars do not vary: ' + lefts);
  // Reduced motion: no shimmer.
  const moving = await p.$$eval('#scheduler-demo [data-slot=skeleton]', (els) => els.filter((e) => getComputedStyle(e).animationName !== 'none').length);
  check(moving === 0, `skeleton: ${moving} blocks still animate under reduced motion`);
  await p.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'center' }));
  await shot(p, 'skeleton');
  await p.close();
});

await step('empty', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await p.goto(base + '/scheduler?empty=1&group=0');
  await p.waitForSelector('#scheduler-demo [data-scheduler=empty]', { state: 'visible' });
  check((await p.textContent('#scheduler-demo [data-scheduler=empty]')).includes('Drag on a row to add the first event.'), 'empty: text');
  check((await p.$eval('#scheduler-demo [data-scheduler=empty]', (e) => getComputedStyle(e).pointerEvents)) === 'none', 'empty: it catches the pointer');
  await p.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'center' }));
  await shot(p, 'empty');
  // A drag on a row, through the message: the first event, and the message goes.
  const box = await p.$eval('#scheduler-demo [data-scheduler=empty]', (e) => e.getBoundingClientRect().toJSON());
  const y = box.top + box.height / 2 + 4;
  await p.mouse.move(box.left + box.width / 2 - 80, y);
  await p.mouse.down();
  for (let i = 1; i <= 10; i++) await p.mouse.move(box.left + box.width / 2 - 80 + i * 16, y);
  await p.mouse.up();
  await p.waitForSelector('#scheduler-demo .bar', { timeout: 5000 });
  await p.waitForSelector('#scheduler-demo [data-scheduler=empty]', { state: 'hidden' });
  await p.close();
});

await step('Timeline / Calendar switch, and ?view=calendar', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await p.goto(base + '/scheduler');
  // The app's timeline, not the prerendered one: its bars are in the HTML before the app starts (InitialViewport), and
  // the viewport loses data-initial once the page has measured it.
  await p.waitForSelector('#scheduler-demo .tl-viewport:not([data-initial]) .bar');
  // The switch is in the toolbar, Timeline first; the calendar is not built until it is asked for.
  check((await p.getAttribute('[data-scheduler=view-switch] [data-value=timeline]', 'aria-checked')) === 'true', 'switch: Timeline is not checked first');
  check(!(await p.$('#scheduler-demo .cal-viewport')), 'switch: the calendar is built before it is shown');
  await p.click('[data-scheduler=view-switch] [data-value=calendar]');
  await p.waitForSelector('#scheduler-demo [data-scheduler=views][data-showing=calendar] .cal-viewport .cal-ev');
  check(!(await p.isVisible('#scheduler-demo .tl-viewport')), 'switch: the timeline is still shown under the calendar');
  check(!(await p.isVisible('[data-scheduler=zoom]')), 'switch: the timeline zoom is shown with the calendar');
  await p.click('[data-scheduler=view-switch] [data-value=timeline]');
  await p.waitForSelector('#scheduler-demo [data-scheduler=views][data-showing=timeline]');
  await p.waitForSelector('#scheduler-demo .tl-viewport', { state: 'visible' });
  check(await p.isVisible('[data-scheduler=zoom]'), 'switch: the zoom is not back with the timeline');
  // ?view=calendar opens on the calendar.
  await p.goto(base + '/scheduler?view=calendar');
  await p.waitForSelector('#scheduler-demo [data-scheduler=views][data-showing=calendar] .cal-viewport');
  check((await p.getAttribute('[data-scheduler=view-switch] [data-value=calendar]', 'aria-checked')) === 'true', 'switch: ?view=calendar does not check Calendar');
  await p.close();
});

if (errors.length) fail('console errors:\n' + [...new Set(errors)].join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'scheduler: failed' : 'scheduler: ok');
