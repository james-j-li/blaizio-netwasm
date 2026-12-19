// The scheduler's calendar views in Blaizio's chrome (BlaizioNw.Scheduler.Calendar): the /scheduler/calendar page and the
// Timeline / Calendar switch on /scheduler. On a wide screen: Day / Week / Month, Previous / Today / Next and the date
// jump changing the title; a range drawn in the week (the quick New event form, Save, the toast and its Undo); a block
// moved and resized; the editor from a block, renaming it; "+n more" listing a day and picking an event; a month day's
// number opening the day; the switch keeping the selection and the date both ways; the --cal-* tokens on Nova and Nova
// Calm, light and dark. On an iPhone 13 and a Pixel 7 by real touch: the same through the phone's own controls (the view
// select, the date sheet, a long press that draws, moves and resizes, a second tap for the editor, a month day's list in
// a sheet), 44 px targets, and no sideways scroll. 0.8.0 part 2: List, Year (its tint and legend), By person, the Print
// preview, and Split (the timeline beside the calendar, stacked on a phone) with a drag each way by mouse and by touch. At 360 px in German, Japanese and Arabic: no word clipped, Arabic
// mirrored. Every position comes from the page (no day of the week assumed; the clock is pinned all the same).
// Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/scheduler-calendar.mjs artifacts/site [screenshots-dir]
import { createServer } from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';
import { pinClock } from './lib/fixed-clock.mjs';
import { touchOn, PHONES, devices, sideways, still } from './lib/phone.mjs';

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
const shot = async (page, name) => { if (shots) await page.screenshot({ path: join(shots, `scheduler-calendar-${name}.png`) }); };
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
const step = async (name, run) => { if (process.env.ONLY && !name.includes(process.env.ONLY)) return; try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}${detail(e)} @${(e.stack.match(/scheduler-calendar.mjs:(\d+)/g) ?? []).join(',')}`); } };

const CAL = '#calendar-demo';
const title = (p, scope = CAL) => p.$eval(`${scope} [data-scheduler=cal-title]`, (e) => e.textContent.trim());
const titleNot = (p, was, scope = CAL) => p.waitForFunction(([s, w]) => document.querySelector(`${s} [data-scheduler=cal-title]`)?.textContent.trim() !== w, [scope, was]);
const viewIs = (p, v, scope = CAL) => p.waitForSelector(`${scope} .cal-viewport[data-view=${v}]`);
const status = (p) => p.$eval('#calendar-status', (e) => e.textContent.trim());
const statusMatches = (p, re) => p.waitForFunction((src) => new RegExp(src).test(document.querySelector('#calendar-status')?.textContent ?? ''), re.source, { timeout: 5000 });
// Two frames: the page has answered the last input.
const frames = (p) => p.evaluate(() => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r))));
// The element's top just under the site's sticky header (the page scrolled, not the element).
const toTop = (p, sel) => p.$eval(sel, (e) => window.scrollTo({ top: e.getBoundingClientRect().top + scrollY - 64, behavior: 'instant' }));
const open = async (p, query = '') => {
  await p.goto(base + '/scheduler/calendar' + query);
  await p.waitForSelector(`${CAL} .cal-viewport`);
  await p.waitForSelector(`${CAL} .cal-ev, ${CAL} .cal-dot`);
  await toTop(p, CAL);
  await still(p);
};
const openScheduler = async (p) => {
  await p.goto(base + '/scheduler');
  // The app's timeline, not the prerendered one (its bars are in the HTML before the app starts, InitialViewport).
  await p.waitForSelector('#scheduler-demo .tl-viewport:not([data-initial]) .bar');
  await toTop(p, '#scheduler-demo');
  await still(p);
};

// Empty time in the week's grid, clear of events for `span` px down (from the page: its grid, its columns).
const emptyTime = (p, span, minTop = 0) => p.evaluate(([span, minTop]) => {
  const g = document.querySelector('#calendar-demo .cal-grid');
  const sc = document.querySelector('#calendar-demo .cal-scroll').getBoundingClientRect();
  const r = g.getBoundingClientRect(), w = +g.dataset.colW;
  const top = Math.max(r.top, sc.top, minTop) + 24, bottom = Math.min(r.bottom, sc.bottom, innerHeight) - span - 24;
  for (let y = top; y < bottom; y += 12) {
    for (let c = 0; c < +g.dataset.cols; c++) {
      const x = r.left + (c + 0.5) * w;
      let clear = true;
      for (let dy = 0; dy <= span && clear; dy += 6) { const at = document.elementFromPoint(x, y + dy); clear = !!at?.closest('.cal-grid') && !at.closest('.cal-ev'); }
      if (clear) return { x: Math.round(x), y: Math.round(y) };
    }
  }
  return null;
}, [span, minTop]);
// A block wholly on screen, tall enough to hold and to resize by its bottom edge.
const aBlock = (p, not = '') => p.evaluate((not) => {
  const sc = document.querySelector('#calendar-demo .cal-scroll').getBoundingClientRect();
  const e = [...document.querySelectorAll(`#calendar-demo .cal-block${not}`)].find((x) => { const r = x.getBoundingClientRect(); return r.height >= 40 && r.width >= 24 && r.top > sc.top + 40 && r.bottom < Math.min(sc.bottom, innerHeight) - 100; });
  if (!e) return null;
  const r = e.getBoundingClientRect();
  return { id: e.dataset.id, x: Math.round(r.left + r.width / 2), y: Math.round(r.top + Math.min(16, r.height / 3)), mid: Math.round(r.top + r.height / 2), bottom: Math.round(r.bottom - 2), w: +document.querySelector('#calendar-demo .cal-grid').dataset.colW };
}, not);
const blockText = (p, id) => p.$eval(`${CAL} .cal-ev[data-id="${id}"]`, (e) => e.textContent);

// The --cal-* tokens are the theme's own colours (resolved through a probe in the calendar's viewport).
const tokens = (p) => p.evaluate(() => {
  const v = document.querySelector('#calendar-demo .cal-viewport');
  const probe = (value) => { const d = document.createElement('div'); d.style.background = value; v.appendChild(d); const c = getComputedStyle(d).backgroundColor; d.remove(); return c; };
  const cs = getComputedStyle(v);
  return {
    today: probe('var(--cal-today-disc)'), primary: probe('var(--primary)'),
    quietText: (() => { const d = document.createElement('div'); d.style.color = 'var(--cal-quiet-text)'; v.appendChild(d); const c = getComputedStyle(d).color; d.remove(); return c; })(),
    mutedText: (() => { const d = document.createElement('div'); d.style.color = 'var(--muted-foreground)'; v.appendChild(d); const c = getComputedStyle(d).color; d.remove(); return c; })(),
    strip: probe('var(--cal-strip)'), grid: cs.getPropertyValue('--tl-grid').trim(), radius: cs.getPropertyValue('--tl-bar-radius').trim(),
    bg: getComputedStyle(v).backgroundColor,
  };
});

// ---- a wide screen -----------------------------------------------------------------------------------------------------

await step('desktop: views, Previous / Today / Next, the date jump', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  await viewIs(p, 'week');
  const week = await title(p);
  check(week.length > 0, 'title: empty');
  check((await p.getAttribute(`${CAL} [data-scheduler=cal-views] [data-value=week]`, 'aria-checked')) === 'true', 'views: Week is not the checked segment');
  // The shortcuts are named in the tooltips' keys.
  check((await p.getAttribute(`${CAL} [data-scheduler=cal-next]`, 'aria-keyshortcuts')) === 'PageDown', 'next: no PageDown shortcut');
  await shot(p, 'week');

  await p.click(`${CAL} [data-scheduler=cal-views] [data-value=month]`);
  await viewIs(p, 'month');
  await titleNot(p, week);
  const month = await title(p);
  await shot(p, 'month');
  await p.click(`${CAL} [data-scheduler=cal-views] [data-value=day]`);
  await viewIs(p, 'day');
  await titleNot(p, month);
  await p.click(`${CAL} [data-scheduler=cal-views] [data-value=week]`);
  await viewIs(p, 'week');
  check((await title(p)) === week, `views: back to Week is "${await title(p)}", not "${week}"`);

  // Next, Previous, Today.
  await p.click(`${CAL} [data-scheduler=cal-next]`);
  await titleNot(p, week);
  const next = await title(p);
  await p.click(`${CAL} [data-scheduler=cal-previous]`);
  await titleNot(p, next);
  check((await title(p)) === week, `previous: "${await title(p)}" is not this week "${week}"`);
  await p.click(`${CAL} [data-scheduler=cal-next]`);
  await titleNot(p, week);
  await p.click(`${CAL} [data-scheduler=cal-today]`);
  await titleNot(p, next);
  check((await title(p)) === week, `today: "${await title(p)}" is not this week "${week}"`);

  // The date jump: a popover with a month; a day in the next month goes there.
  await p.click(`${CAL} [data-scheduler=cal-jump]`);
  await p.waitForSelector('[data-scheduler=cal-jump-surface] [data-slot=calendar-day-button]');
  await still(p);
  await shot(p, 'jump');
  await p.click('[data-scheduler=cal-jump-surface] [data-slot=calendar-button-next]');
  await frames(p);
  const day = await p.$$eval('[data-scheduler=cal-jump-surface] [data-slot=calendar-day]:not([data-outside]) [data-slot=calendar-day-button]', (b) => { const e = b[Math.floor(b.length / 2)]; e.setAttribute('data-test-pick', ''); return e.getAttribute('aria-label') ?? e.textContent; });
  await p.click('[data-scheduler=cal-jump-surface] [data-test-pick]');
  await p.waitForSelector('[data-scheduler=cal-jump-surface]', { state: 'detached' });
  await titleNot(p, week);
  check((await title(p)) !== next, `jump: "${day}" did not move past next week ("${await title(p)}")`);
  await p.click(`${CAL} [data-scheduler=cal-today]`);
  await p.waitForFunction((w) => document.querySelector('#calendar-demo [data-scheduler=cal-title]').textContent.trim() === w, week);

  // Hide weekends: the week loses its days off.
  const days = await p.$$eval(`${CAL} .cal-dayhead`, (h) => h.length);
  await p.click(`${CAL} [data-scheduler=cal-hide-weekends]`);
  await p.waitForFunction((n) => document.querySelectorAll('#calendar-demo .cal-dayhead').length < n, days);
  await p.click(`${CAL} [data-scheduler=cal-hide-weekends]`);
  await p.waitForFunction((n) => document.querySelectorAll('#calendar-demo .cal-dayhead').length === n, days);
  const side = await sideways(p);
  check(side.over <= 0, `desktop: the page scrolls sideways ${side.over}px: ${side.who}`);
  await p.close();
});

await step('desktop: draw, quick New event, Save, the toast and Undo; move, resize, edit', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  const before = await p.$$eval(`${CAL} .cal-ev`, (e) => e.length);
  const spot = await emptyTime(p, 72);
  check(spot, 'draw: no empty time in the week');
  await p.mouse.move(spot.x, spot.y);
  await p.mouse.down();
  for (let i = 1; i <= 12; i++) { await p.mouse.move(spot.x, spot.y + (60 * i) / 12); await frames(p); }
  await p.mouse.up();
  await p.waitForSelector('[data-scheduler=quick-surface]');
  await still(p);
  // Beside where the pointer let go, not in a corner.
  const box = await p.$eval('[data-scheduler=quick-surface]', (e) => e.getBoundingClientRect().toJSON());
  check(Math.abs(box.left - spot.x) < 480 && Math.abs(box.top - (spot.y + 60)) < 480, `quick: the form is far from the range (${Math.round(box.left)},${Math.round(box.top)} for ${spot.x},${spot.y + 60})`);
  check((await p.$$eval(`${CAL} .cal-ev:not(.cal-draft)`, (e) => e.length)) <= before, 'quick: an event was made before Save');
  check((await p.inputValue('[data-scheduler=quick-name]')) === 'New event', 'quick: the name does not start as New event');
  await shot(p, 'quick');
  await p.fill('[data-scheduler=quick-name]', 'Design sync');
  await p.click('[data-scheduler=quick-save]');
  await p.waitForSelector('[data-scheduler=quick-surface]', { state: 'detached' });
  await p.waitForSelector(`${CAL} .cal-ev:has-text("Design sync")`);
  const toast = await p.waitForSelector('[data-bz-toast]:has-text("Design sync"):has([data-action])', { timeout: 5000 });
  check((await toast.textContent()).includes('Undo'), 'toast: no Undo: ' + await toast.textContent());
  await shot(p, 'added-toast');
  await toast.$eval('[data-action]', (b) => b.click());
  await p.waitForSelector(`${CAL} .cal-ev:has-text("Design sync")`, { state: 'detached' });

  // A drag a day on (from the grid's own column width).
  const b = await aBlock(p);
  check(b, 'move: no block on screen');
  await p.mouse.move(b.x, b.y);
  await p.mouse.down();
  for (let i = 1; i <= 20; i++) { await p.mouse.move(b.x + (b.w * i) / 20, b.y + i); await frames(p); }
  await p.mouse.up();
  await statusMatches(p, /now starts/);
  // Its bottom edge: longer.
  const r = await aBlock(p);
  check(r, 'resize: no block on screen');
  await p.mouse.click(r.x, r.mid);
  await p.waitForSelector(`${CAL} .cal-block.selected[data-id="${r.id}"] .cal-edge.bottom`);
  const edge = await p.$eval(`${CAL} .cal-block.selected[data-id="${r.id}"] .cal-edge.bottom`, (e) => { const q = e.getBoundingClientRect(); return { x: Math.round(q.left + q.width / 2), y: Math.round(q.top + q.height / 2) }; });
  await p.mouse.move(edge.x, edge.y);
  await p.mouse.down();
  for (let i = 1; i <= 12; i++) { await p.mouse.move(edge.x, edge.y + (48 * i) / 12); await frames(p); }
  await p.mouse.up();
  await statusMatches(p, /ends/);
  await shot(p, 'resized');

  // A double click opens the editor; a new name is saved.
  const e = await aBlock(p);
  await p.mouse.dblclick(e.x, e.mid);
  await p.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
  await p.waitForFunction(() => document.activeElement?.dataset.scheduler === 'editor-name');
  await shot(p, 'editor');
  await p.fill('[data-scheduler=editor-name]', 'Renamed review');
  await p.click('[data-scheduler=editor-save]');
  await p.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
  await p.waitForFunction((id) => document.querySelector(`#calendar-demo .cal-ev[data-id="${id}"]`)?.textContent.includes('Renamed review'), e.id);
  // Ctrl+Z undoes it once (the rename, not the resize before it as well).
  await p.keyboard.press('Control+z');
  await p.waitForFunction((id) => !document.querySelector(`#calendar-demo .cal-ev[data-id="${id}"]`)?.textContent.includes('Renamed review'), e.id);
  await p.close();
});

await step('desktop: "+n more", a pick, a month day opening the day', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p, '?view=month');
  await viewIs(p, 'month');
  const more = await p.waitForSelector(`${CAL} .cal-more[data-more]`);
  const day = await more.getAttribute('data-more');
  await more.click();
  await p.waitForSelector('[data-scheduler=cal-more-surface] [data-scheduler=cal-more-item]');
  await still(p);
  const count = await p.$$eval('[data-scheduler=cal-more-surface] [data-scheduler=cal-more-item]', (i) => i.length);
  const shown = await p.$$eval(`${CAL} .cal-cell[data-day] .cal-ev`, (es, d) => es.filter((e) => e.closest('.cal-cell')?.querySelector(`[data-nav="${d}"]`)).length, day);
  check(count > shown || count >= 4, `more: the list holds ${count} events for ${day}`);
  await shot(p, 'more');
  const id = await p.$eval('[data-scheduler=cal-more-surface] [data-scheduler=cal-more-item]:last-child, [data-scheduler=cal-more-surface] li:last-child [data-scheduler=cal-more-item]', (b) => b.dataset.id);
  await p.click(`[data-scheduler=cal-more-surface] [data-scheduler=cal-more-item][data-id="${id}"]`);
  await p.waitForSelector('[data-scheduler=cal-more-surface]', { state: 'detached' });
  // Picked: listed as the current one when the day is listed again.
  await p.click(`${CAL} .cal-more[data-more="${day}"]`);
  await p.waitForSelector(`[data-scheduler=cal-more-surface] [data-scheduler=cal-more-item][data-id="${id}"][aria-current=true]`);
  await p.keyboard.press('Escape');
  await p.waitForSelector('[data-scheduler=cal-more-surface]', { state: 'detached' });

  // A day's number in the month opens that day.
  const was = await title(p);
  const nav = await p.$$eval(`${CAL} .cal-cell:not(.quiet) .cal-daynum[data-nav]`, (n) => n[Math.floor(n.length / 2)].dataset.nav);
  await p.click(`${CAL} .cal-cell .cal-daynum[data-nav="${nav}"]`);
  await viewIs(p, 'day');
  await titleNot(p, was);
  check((await title(p)).includes(String(+nav.slice(8, 10))), `day link: "${await title(p)}" is not ${nav}`);
  check((await p.getAttribute(`${CAL} [data-scheduler=cal-views] [data-value=day]`, 'aria-checked')) === 'true', 'day link: Day is not checked in the views');
  await p.close();
});

await step('desktop: the Timeline / Calendar switch keeps the selection and the date', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await openScheduler(p);
  const sw = '[data-scheduler=view-switch]';
  check((await p.getAttribute(`${sw} [data-value=timeline]`, 'aria-checked')) === 'true', 'switch: Timeline is not checked first');
  // A bar on screen, selected.
  const id = await p.evaluate(() => {
    const v = document.querySelector('#scheduler-demo .tl-viewport').getBoundingClientRect();
    const b = [...document.querySelectorAll('#scheduler-demo .bar')].find((x) => { const r = x.getBoundingClientRect(); return r.width > 30 && r.left > v.left + 260 && r.right < v.right - 20 && r.top > v.top + 60 && r.bottom < Math.min(v.bottom, innerHeight) - 20; });
    return b?.dataset.id;
  });
  check(id, 'switch: no bar on screen');
  await p.click(`#scheduler-demo .bar[data-id="${id}"]`);
  await p.waitForSelector(`#scheduler-demo .bar.selected[data-id="${id}"]`);
  await p.click(`${sw} [data-value=calendar]`);
  await p.waitForSelector('[data-scheduler=views][data-showing=calendar]');
  await p.waitForSelector('[data-scheduler=views] .cal-viewport .cal-ev');
  await still(p);
  // The calendar shows the selected event's day, selected.
  await p.waitForSelector(`[data-scheduler=views] .cal-ev.selected[data-id="${id}"]`, { timeout: 5000 });
  // The timeline-only tools go; the calendar's own toolbar is there.
  check(!(await p.isVisible('[data-scheduler=zoom]')), 'switch: the timeline zoom is still shown');
  check(await p.isVisible('[data-scheduler=views] [data-scheduler=cal-title]'), 'switch: no calendar title');
  await shot(p, 'switch-calendar');
  // The calendar a week on: back on the timeline that week is in view.
  const scope = '[data-scheduler=views]';
  const was = await title(p, scope);
  await p.click(`${scope} [data-scheduler=cal-next]`);
  await titleNot(p, was, scope);
  await still(p);
  const ids = await p.$$eval(`${scope} .cal-ev[data-id]`, (e) => [...new Set(e.map((x) => x.dataset.id))]);
  check(ids.length > 0, 'switch: no events in the next week');
  await p.click(`${sw} [data-value=timeline]`);
  await p.waitForSelector('[data-scheduler=views][data-showing=timeline]');
  await p.waitForSelector(`#scheduler-demo .bar.selected[data-id="${id}"]`, { state: 'attached' });
  // The middle of the timeline's view lies among the bars of the calendar's week.
  await p.waitForFunction((ids) => {
    const v = document.querySelector('#scheduler-demo .tl-viewport').getBoundingClientRect();
    const bars = [...document.querySelectorAll('#scheduler-demo .bar')].filter((b) => ids.includes(b.dataset.id)).map((b) => b.getBoundingClientRect());
    if (bars.length === 0) return false;
    const mid = (v.left + v.right) / 2;
    return Math.min(...bars.map((r) => r.left)) - 400 < mid && Math.max(...bars.map((r) => r.right)) + 400 > mid;
  }, ids, { timeout: 5000 }).catch(() => fail('switch: back on the timeline, the calendar\'s week is not in view'));
  check(await p.isVisible('[data-scheduler=zoom]'), 'switch: the timeline zoom is not back');
  await p.close();
});

await step('desktop: List, Year, By person and the Print preview', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  const views = `${CAL} [data-scheduler=cal-views]`;
  // List: the days' rows, with its span and "Show empty days".
  await p.click(`${views} [data-value=list]`);
  await viewIs(p, 'list');
  await p.waitForSelector(`${CAL} .cal-lrow`);
  check(await p.isVisible(`${CAL} [data-scheduler=cal-list-options]`), 'list: no span / empty days options');
  await still(p);
  await shot(p, 'list');
  // Year: tinted days and a legend of the five steps.
  await p.click(`${views} [data-value=year]`);
  await viewIs(p, 'year');
  await p.waitForSelector(`${CAL} .cal-yday:not(.l0)`);
  await p.waitForSelector(`${CAL} [data-scheduler=cal-year-legend]`, { state: 'visible' });
  check(await p.isVisible(`${CAL} [data-scheduler=cal-tint]`), 'year: no tint choice');
  await still(p);
  await shot(p, 'year');
  // By person: the day a column each.
  await p.click(`${views} [data-value=day]`);
  await viewIs(p, 'day');
  await p.click(`${CAL} [data-scheduler=cal-person-options]:not([hidden]) [data-scheduler=cal-by-person]`);
  await p.waitForFunction(() => document.querySelectorAll('#calendar-demo .cal-resname').length >= 2);
  await still(p);
  await shot(p, 'by-person');
  await p.click(`${CAL} [data-scheduler=cal-person-options]:not([hidden]) [data-scheduler=cal-by-person]`);
  await p.waitForFunction(() => document.querySelectorAll('#calendar-demo .cal-resname').length === 0);
  // Print: a dialog with the pages previewed.
  await p.click(`${CAL} [data-scheduler=cal-print]`);
  await p.waitForSelector('[data-scheduler=cal-print-surface]', { state: 'visible' });
  await p.waitForFunction(() => (document.querySelector('[data-scheduler=cal-print-preview]')?.children.length ?? 0) > 0);
  await still(p);
  await shot(p, 'print-preview');
  await p.keyboard.press('Escape');
  await p.waitForSelector('[data-scheduler=cal-print-surface]', { state: 'detached' });
  await p.close();
});

// Split: a block carried out of the calendar onto a timeline row, and a bar out of the timeline onto empty calendar time;
// each says where it went (a toast with Undo, one step).
const SPLIT_TL = `${CAL} [data-scheduler=cal-split-timeline]`;
const splitPoints = (p) => p.evaluate(() => {
  const sc = document.querySelector('#calendar-demo .cal-scroll').getBoundingClientRect();
  const block = [...document.querySelectorAll('#calendar-demo .cal-block')].find((x) => { const r = x.getBoundingClientRect(); return r.height >= 24 && r.top > sc.top + 20 && r.bottom < Math.min(sc.bottom, innerHeight) - 20; });
  const v = document.querySelector('#calendar-demo [data-scheduler=cal-split-timeline] .tl-viewport').getBoundingClientRect();
  const names = document.querySelector('#calendar-demo [data-scheduler=cal-split-timeline] .tl-labels')?.getBoundingClientRect();
  const rows = [...document.querySelectorAll('#calendar-demo [data-scheduler=cal-split-timeline] .tl-row')].map((r) => r.getBoundingClientRect()).filter((q) => q.top > v.top + 30 && q.bottom < Math.min(v.bottom, innerHeight) - 4);
  const bar = [...document.querySelectorAll('#calendar-demo [data-scheduler=cal-split-timeline] .bar')].sort((a, b) => b.getBoundingClientRect().width - a.getBoundingClientRect().width).find((b) => { const r = b.getBoundingClientRect(); return r.width >= 28 && r.left > (names?.right ?? v.left) + 4 && r.right < Math.min(v.right, innerWidth) - 4 && r.top > v.top + 30 && r.bottom < Math.min(v.bottom, innerHeight) - 4; });
  if (!block || !rows.length || !bar) return null;
  const b = block.getBoundingClientRect(), row = rows[rows.length - 1], br = bar.getBoundingClientRect();
  const left = Math.max(names?.right ?? v.left, v.left);
  return {
    block: block.dataset.id, from: { x: Math.round(b.left + b.width / 2), y: Math.round(b.top + Math.min(12, b.height / 3)) },
    row: { x: Math.round(left + (Math.min(v.right, innerWidth) - left) * 0.4), y: Math.round(row.top + row.height / 2) },
    bar: bar.dataset.id, barAt: { x: Math.round(br.left + br.width / 2), y: Math.round(br.top + br.height / 2) },
  };
});
const movedToast = (p, n) => p.waitForFunction((n) => [...document.querySelectorAll('[data-bz-toast]')].filter((t) => /moved|stays/i.test(t.textContent)).length >= n, n, { timeout: 8000 });
const openSplit = async (p) => {
  await open(p);
  await p.click(`${CAL} [data-scheduler=cal-split-toggle]`);
  await p.waitForSelector(`${SPLIT_TL} .bar`);
  check((await p.getAttribute(`${CAL} [data-scheduler=cal-split-toggle]`, 'aria-pressed')) === 'true', 'split: the toggle is not pressed');
  // The timeline at rest: it glides to the calendar's dates and hours first.
  await p.waitForFunction(() => {
    const v = document.querySelector('#calendar-demo [data-scheduler=cal-split-timeline] .tl-viewport');
    const at = v.scrollLeft + ':' + v.scrollTop + ':' + document.querySelector('#calendar-demo [data-scheduler=cal-split-timeline] .tl-body')?.dataset.pxPerHour, was = window.__splitAt;
    window.__splitAt = at;
    window.__splitStill = at === was ? (window.__splitStill ?? 0) + 1 : 0;
    return window.__splitStill >= 4;
  }, null, { polling: 100 });
  await still(p);
};

await step('desktop: Split, the timeline beside the calendar on the same dates, a drag each way, one Undo', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await openSplit(p);
  // Side by side.
  const [tl, cal] = await Promise.all([SPLIT_TL, `${CAL} .bz-cal-stage`].map((s) => p.$eval(s, (e) => e.getBoundingClientRect().toJSON())));
  check(tl.right <= cal.left + 1 && Math.abs(tl.top - cal.top) < 2, `split: not side by side (${Math.round(tl.right)} / ${Math.round(cal.left)})`);
  await shot(p, 'split');
  const d = await splitPoints(p);
  check(d, 'split: no block, row or bar on screen');
  // A block out of the calendar onto a row of the timeline (a mouse carries it at once).
  const before = await p.$eval(`${CAL} .cal-ev[data-id="${d.block}"]`, (e) => e.getBoundingClientRect().toJSON());
  await p.mouse.move(d.from.x, d.from.y);
  await p.mouse.down();
  for (let i = 1; i <= 20; i++) { await p.mouse.move(d.from.x + ((d.row.x - d.from.x) * i) / 20, d.from.y + ((d.row.y - d.from.y) * i) / 20); await frames(p); }
  await p.mouse.up();
  await movedToast(p, 1);
  const said = await p.$$eval('[data-bz-toast]', (t) => t.map((x) => x.textContent).join(' | '));
  check(/moved/i.test(said), `split: the drag to the timeline was refused: ${said}`);
  await still(p);
  const after = await p.$eval(`${CAL} .cal-ev[data-id="${d.block}"]`, (e) => e.getBoundingClientRect().toJSON()).catch(() => null);
  check(!after || Math.abs(after.top - before.top) > 2 || Math.abs(after.left - before.left) > 2, 'split: the block did not move');
  // One Undo puts it back.
  await p.click('[data-bz-toast] button:has-text("Undo")');
  await p.waitForFunction(([id, t, l]) => { const r = document.querySelector(`#calendar-demo .cal-ev[data-id="${id}"]`)?.getBoundingClientRect(); return r && Math.abs(r.top - t) < 2 && Math.abs(r.left - l) < 2; }, [d.block, before.top, before.left], { timeout: 5000 })
    .catch(() => fail('split: Undo did not put the block back'));
  // A bar out of the timeline onto empty time in the calendar.
  await still(p);
  const e = await splitPoints(p);
  // (Clear of the first slot under the all-day strip.)
  const to = await emptyTime(p, 40, await p.$eval(`${CAL} .cal-scroll`, (x) => x.getBoundingClientRect().top + 120));
  check(e && to, 'split: no bar or no empty time');
  // The toast that names this bar (the first one may still be leaving).
  const barName = await p.$eval(`${SPLIT_TL} .bar[data-id="${e.bar}"]`, (b) => (b.getAttribute('aria-label') ?? '').split(' · ')[0].split(',')[0].trim());
  await p.mouse.move(e.barAt.x, e.barAt.y);
  await p.mouse.down();
  await p.mouse.move(e.barAt.x, e.barAt.y + 6, { steps: 3 });
  await p.mouse.move(to.x, to.y + 8, { steps: 25 });
  // The ghost shows where it lands, then it is let go.
  await p.waitForSelector(`${CAL} .cal-ghost`, { timeout: 3000 }).catch(() => fail('split: no ghost in the calendar under the bar'));
  await p.mouse.up();
  await p.waitForFunction((n) => [...document.querySelectorAll('[data-bz-toast]')].some((t) => /moved/i.test(t.textContent) && t.textContent.includes(n)), barName, { timeout: 8000 })
    .catch(async () => fail(`split: the bar was not moved into the calendar: ${await p.$$eval('[data-bz-toast]', (t) => t.map((x) => x.textContent).join(' | '))} / ${await status(p)}`));
  // Out of Split: the calendar alone again.
  // A drop that overlaps someone's meeting asks what to do (the conflict dialog): keep it as it is.
  // (It opens a moment after the toast, later still on a slow runner: give it time to come before deciding it will not.)
  if (await p.waitForSelector('[data-slot=dialog-overlay][data-state=open]', { timeout: 2500 }).then(() => true, () => false)) {
    await p.waitForFunction(() => document.querySelector('[role=dialog], [role=alertdialog]')?.contains(document.activeElement), null, { timeout: 3000 }).catch(() => {});
    await p.keyboard.press('Escape');
    await p.waitForSelector('[data-slot=dialog-overlay][data-state=open]', { state: 'detached' });
  }
  await p.click(`${CAL} [data-scheduler=cal-split-toggle]`);
  await p.waitForSelector(SPLIT_TL, { state: 'detached' });
  await p.close();
});

await step('desktop: Split beside the Timeline / Calendar switch on /scheduler', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await openScheduler(p);
  await p.click('[data-scheduler=view-switch] [data-value=split]');
  await p.waitForSelector('[data-scheduler=views][data-showing=split] .cal-viewport');
  check(await p.isVisible('#scheduler-demo .tl-viewport'), 'split: the timeline is gone');
  await still(p);
  await shot(p, 'scheduler-split');
  await p.click('[data-scheduler=view-switch] [data-value=timeline]');
  await p.waitForSelector('[data-scheduler=views][data-showing=timeline]');
  await p.waitForSelector('[data-scheduler=views] .cal-viewport', { state: 'detached' });
  await p.close();
});

await step('desktop: Nova and Nova Calm, light and dark', async () => {
  const p = await browser.newPage({ viewport: { width: 1280, height: 860 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p);
  const seen = {};
  for (const cls of [[], ['dark'], ['preset-calm'], ['preset-calm', 'dark']]) {
    await p.evaluate((cls) => { document.documentElement.classList.remove('dark', 'preset-calm'); for (const c of cls) document.documentElement.classList.add(c); }, cls);
    await frames(p);
    const t = await tokens(p);
    const name = cls.join('+') || 'nova';
    seen[name] = t;
    check(t.today === t.primary, `${name}: today's disc ${t.today} is not the theme's primary ${t.primary}`);
    check(t.quietText === t.mutedText, `${name}: other months' days ${t.quietText} are not the muted text ${t.mutedText}`);
    check(t.strip !== 'rgba(0, 0, 0, 0)', `${name}: the all-day strip has no colour`);
    await shot(p, 'theme-' + name);
  }
  check(seen.nova.bg !== seen.dark.bg, `dark: the calendar's surface did not change (${seen.nova.bg})`);
  check(seen.nova.primary !== seen['preset-calm'].primary || seen.nova.grid !== seen['preset-calm'].grid, 'calm: neither the accent nor the grid changed');
  check(seen.nova.radius !== seen['preset-calm'].radius, `calm: the blocks' radius did not change (${seen.nova.radius})`);
  check(seen['preset-calm'].grid !== seen['preset-calm+dark'].grid, 'calm dark: the grid is calm light\'s');
  await p.evaluate(() => document.documentElement.classList.remove('dark', 'preset-calm'));
  // The empty and the loading states.
  await p.goto(base + '/scheduler/calendar?empty=1');
  await p.waitForSelector(`${CAL} [data-scheduler=cal-empty]:not([hidden])`);
  await shot(p, 'empty');
  await p.goto(base + '/scheduler/calendar?loading=1');
  await p.waitForSelector(`${CAL} [data-scheduler=cal-loading][aria-busy=true]:not([hidden])`);
  await p.close();
});

// ---- phones, by touch ----------------------------------------------------------------------------------------------------

const small = (p, sel) => p.$$eval(sel, (els) => els
  .filter((e) => e.offsetParent !== null && !e.closest('[hidden]'))
  .filter((e) => { const r = e.getBoundingClientRect(), a = getComputedStyle(e, '::after'); const w = Math.max(r.width, parseFloat(a.width) || 0), h = Math.max(r.height, parseFloat(a.height) || 0); return w < 43.5 || h < 43.5; })
  .map((e) => `${e.dataset.scheduler ?? e.dataset.slot ?? e.tagName} ${e.getBoundingClientRect().width.toFixed(0)}x${e.getBoundingClientRect().height.toFixed(0)}`));

for (const device of PHONES) {
  const tag = device.replace(/\s+/g, '-').toLowerCase();
  const phone = async () => {
    const context = await browser.newContext({ ...devices[device], reducedMotion: 'reduce' });
    const p = await context.newPage();
    watch(p);
    return { context, p, t: await touchOn(context, p) };
  };
  const noSideways = async (p, where) => { const side = await sideways(p); check(side.over <= 0, `${device}: ${where}: the page scrolls sideways ${side.over}px: ${side.who}`); };

  await step(`${device}: the view select, Previous / Today / Next and the date sheet by touch`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    await viewIs(p, 'week');
    check(await p.isVisible(`${CAL} [data-scheduler=cal-views-select]`), `${device}: no view select`);
    check(!(await p.isVisible(`${CAL} [data-scheduler=cal-views]`)), `${device}: the wide view segments are shown`);
    const tiny = await small(p, `${CAL} .bz-cal-toolbar button, ${CAL} .bz-cal-toolbar [data-slot=select-trigger]`);
    check(tiny.length === 0, `${device}: small targets in the calendar's toolbar: ${tiny}`);
    await noSideways(p, 'week');
    await shot(p, `${tag}-week`);
    const week = await title(p);
    await t.tapOn(`${CAL} [data-scheduler=cal-views-select]`);
    await p.waitForSelector('[role=option][data-value=month]');
    await t.tapOn('[role=option][data-value=month]');
    await viewIs(p, 'month');
    await titleNot(p, week);
    await noSideways(p, 'month');
    await shot(p, `${tag}-month`);
    await t.tapOn(`${CAL} [data-scheduler=cal-views-select]`);
    await p.waitForSelector('[role=option][data-value=week]');
    await t.tapOn('[role=option][data-value=week]');
    await viewIs(p, 'week');
    const shown = await title(p);
    await t.tapOn(`${CAL} [data-scheduler=cal-next]`);
    await titleNot(p, shown);
    const next = await title(p);
    await t.tapOn(`${CAL} [data-scheduler=cal-previous]`);
    await titleNot(p, next);
    await t.tapOn(`${CAL} [data-scheduler=cal-next]`);
    await t.tapOn(`${CAL} [data-scheduler=cal-next]`);
    await p.waitForFunction(([a, b]) => { const s = document.querySelector('#calendar-demo [data-scheduler=cal-title]').textContent.trim(); return s !== a && s !== b; }, [shown, next]);
    await t.tapOn(`${CAL} [data-scheduler=cal-today]`);
    await p.waitForFunction((w) => document.querySelector('#calendar-demo [data-scheduler=cal-title]').textContent.trim() === w, shown);
    // The date jump is a sheet.
    await t.tapOn(`${CAL} [data-scheduler=cal-jump]`);
    await p.waitForSelector('[data-scheduler=cal-jump-sheet] [data-slot=calendar-day-button]');
    await still(p);
    await shot(p, `${tag}-jump`);
    await t.tapOn('[data-scheduler=cal-jump-sheet] [data-slot=calendar-button-next]');
    await p.$$eval('[data-scheduler=cal-jump-sheet] [data-slot=calendar-day]:not([data-outside]) [data-slot=calendar-day-button]', (b) => b[Math.floor(b.length / 2)].setAttribute('data-test-pick', ''));
    await t.tapOn('[data-scheduler=cal-jump-sheet] [data-test-pick]');
    await p.waitForSelector('[data-scheduler=cal-jump-sheet]', { state: 'detached' });
    await titleNot(p, shown);
    await noSideways(p, 'after the date sheet');
    await context.close();
  });

  await step(`${device}: a long press draws (quick form, Save, Undo), moves and resizes; a second tap edits`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    const spot = await emptyTime(p, 72, 120);
    check(spot, `${device}: no empty time in the week`);
    await t.press(spot, [[spot.x, spot.y + 60]]);
    await p.waitForSelector('[data-scheduler=quick-surface]');
    await still(p);
    check(await p.$('[data-scheduler=quick-surface][data-scheduler-sheet]'), `${device}: the quick form is not a sheet`);
    await shot(p, `${tag}-quick`);
    await p.fill('[data-scheduler=quick-name]', 'Phone sync');
    await t.tapOn('[data-scheduler=quick-save]');
    await p.waitForSelector('[data-scheduler=quick-surface]', { state: 'detached' });
    await p.waitForSelector(`${CAL} .cal-ev:has-text("Phone sync")`);
    await p.waitForSelector('[data-bz-toast]:has-text("Phone sync") [data-action]');
    await t.tapOn('[data-bz-toast] [data-action]');
    await p.waitForSelector(`${CAL} .cal-ev:has-text("Phone sync")`, { state: 'detached' });

    // A long press lifts a block; a drag moves it.
    const b = await aBlock(p);
    check(b, `${device}: no block on screen`);
    await t.press({ x: b.x, y: b.y }, [[b.x, b.y + 48]]);
    await statusMatches(p, /now starts/);
    // A tap selects it: its handle then resizes it at once, 44 px under a finger.
    await t.tapOn(`${CAL} .cal-block[data-id="${b.id}"]`);
    await p.waitForSelector(`${CAL} .cal-block.selected[data-id="${b.id}"] .cal-edge.bottom`);
    await still(p);
    const h = await p.$eval(`${CAL} .cal-block.selected .cal-edge.bottom`, (e) => { const r = e.getBoundingClientRect(); return { x: Math.round(r.left + r.width / 2), y: Math.round(r.top + r.height / 2), w: r.width, h: r.height }; });
    check(h.w >= 43.5 && h.h >= 43.5, `${device}: the resize handle is ${h.w}x${h.h}`);
    await t.press(h, [[h.x, h.y + 48]], 30);
    await statusMatches(p, /ends/);
    await shot(p, `${tag}-moved`);
    // A second tap on the selected block asks for the editor, a sheet.
    const s = await p.$eval(`${CAL} .cal-block.selected`, (e) => { const r = e.getBoundingClientRect(); return { id: e.dataset.id, x: Math.round(r.left + r.width / 2), y: Math.round(r.top + r.height / 2) }; });
    await t.tap(s);
    await p.waitForSelector('[data-scheduler=editor-surface][role=dialog]');
    await still(p);
    check(await p.$('[data-scheduler=editor-surface].bz-scheduler-editor-sheet'), `${device}: the editor is not a sheet`);
    await p.fill('[data-scheduler=editor-name]', 'Renamed by touch');
    await t.tapOn('[data-scheduler=editor-save]');
    await p.waitForSelector('[data-scheduler=editor-surface]', { state: 'detached' });
    await p.waitForFunction((id) => document.querySelector(`#calendar-demo .cal-ev[data-id="${id}"]`)?.textContent.includes('Renamed by touch'), s.id);
    await noSideways(p, 'after editing');
    await context.close();
  });

  await step(`${device}: a month day's list in a sheet, a pick, the day from it`, async () => {
    const { context, p, t } = await phone();
    await open(p, '?view=month');
    await viewIs(p, 'month');
    // The busiest day (the most dots).
    const day = await p.$$eval(`${CAL} .cal-cell[data-day]`, (cells) => cells.map((c) => ({ d: c.dataset.day, n: c.querySelectorAll('.cal-dot').length })).sort((a, b) => b.n - a.n)[0]);
    check(day.n > 0, `${device}: no dots in the month`);
    await t.tapOn(`${CAL} .cal-cell[data-day="${day.d}"]`);
    await p.waitForSelector('[data-scheduler=cal-more-surface][data-scheduler-sheet] [data-scheduler=cal-more-item]');
    await still(p);
    const items = await p.$$eval('[data-scheduler=cal-more-surface] [data-scheduler=cal-more-item]', (i) => i.map((e) => ({ id: e.dataset.id, h: e.getBoundingClientRect().height })));
    check(items.length >= day.n, `${device}: the list holds ${items.length} events for ${day.n} dots`);
    check(items.every((i) => i.h >= 43.5), `${device}: list rows under 44 px: ${items.map((i) => i.h)}`);
    await shot(p, `${tag}-more`);
    await t.tapOn(`[data-scheduler=cal-more-surface] [data-scheduler=cal-more-item][data-id="${items.at(-1).id}"]`);
    await p.waitForSelector('[data-scheduler=cal-more-surface]', { state: 'detached' });
    await t.tapOn(`${CAL} .cal-cell[data-day="${day.d}"]`);
    await p.waitForSelector(`[data-scheduler=cal-more-surface] [data-scheduler=cal-more-item][data-id="${items.at(-1).id}"][aria-current=true]`);
    // The day's name opens the day.
    const was = await title(p);
    await t.tapOn('[data-scheduler=cal-more-surface] [data-scheduler=cal-more-day]');
    await p.waitForSelector('[data-scheduler=cal-more-surface]', { state: 'detached' });
    await viewIs(p, 'day');
    await titleNot(p, was);
    await noSideways(p, 'day');
    await context.close();
  });

  await step(`${device}: the Timeline / Calendar switch by touch keeps the selection`, async () => {
    const { context, p, t } = await phone();
    await openScheduler(p);
    const sw = '[data-scheduler=view-switch]';
    const box = await p.$eval(`${sw}`, (e) => e.getBoundingClientRect().toJSON());
    check(box.right <= (await p.evaluate(() => innerWidth)) + 0.5 && box.height >= 43.5, `${device}: the switch is off screen or small (${Math.round(box.right)}, ${Math.round(box.height)} px)`);
    const id = await p.evaluate(() => {
      const v = document.querySelector('#scheduler-demo .tl-viewport').getBoundingClientRect();
      const b = [...document.querySelectorAll('#scheduler-demo .bar')].find((x) => { const r = x.getBoundingClientRect(); return r.width > 24 && r.left > v.left + 8 && r.right < Math.min(v.right, innerWidth) - 8 && r.top > v.top + 40 && r.bottom < Math.min(v.bottom, innerHeight) - 8; });
      return b?.dataset.id;
    });
    check(id, `${device}: no bar on screen`);
    await t.tapOn(`#scheduler-demo .bar[data-id="${id}"]`);
    await p.waitForSelector(`#scheduler-demo .bar.selected[data-id="${id}"]`);
    await t.tapOn(`${sw} [data-value=calendar]`);
    await p.waitForSelector('[data-scheduler=views][data-showing=calendar]');
    await p.waitForSelector(`[data-scheduler=views] .cal-ev.selected[data-id="${id}"], [data-scheduler=views] .cal-viewport .cal-dot`, { timeout: 5000 });
    await still(p);
    // In a phone's week (three days) the selected event is on screen and selected.
    check(await p.$(`[data-scheduler=views] .cal-ev.selected[data-id="${id}"]`), `${device}: the calendar does not show the selected event ${id}`);
    await noSideways(p, 'the switch');
    await shot(p, `${tag}-switch`);
    await t.tapOn(`${sw} [data-value=timeline]`);
    await p.waitForSelector('[data-scheduler=views][data-showing=timeline]');
    await p.waitForSelector(`#scheduler-demo .bar.selected[data-id="${id}"]`, { state: 'attached' });
    await context.close();
  });

  await step(`${device}: Split by touch: one over the other, a long-press drag each way`, async () => {
    const { context, p, t } = await phone();
    await openSplit(p);
    // Both halves on screen (the page scrolled, not the views).
    await p.$eval(`${CAL} [data-scheduler=cal-split]`, (e) => e.scrollIntoView({ block: 'end', behavior: 'instant' }));
    await still(p);
    const [tl, cal] = await Promise.all([SPLIT_TL, `${CAL} .bz-cal-stage`].map((s) => p.$eval(s, (e) => e.getBoundingClientRect().toJSON())));
    check(tl.bottom <= cal.top + 1, `${device}: split is not stacked (${Math.round(tl.bottom)} / ${Math.round(cal.top)})`);
    await noSideways(p, 'split');
    await shot(p, `${tag}-split`);
    const d = await splitPoints(p);
    check(d, `${device}: split: no block, row or bar on screen`);
    await t.press(d.from, [[d.from.x, d.from.y - 30], [d.row.x, d.row.y]]);
    await movedToast(p, 1);
    const said = await p.$$eval('[data-bz-toast]', (x) => x.map((y) => y.textContent).join(' | '));
    check(/moved/i.test(said), `${device}: split: the drag to the timeline was refused: ${said}`);
    await still(p);
    const e = await splitPoints(p);
    const to = await emptyTime(p, 30);
    check(e && to, `${device}: split: no bar or no empty time`);
    await t.press(e.barAt, [[e.barAt.x, e.barAt.y + 30], [to.x, to.y + 8]]);
    await p.waitForFunction(() => [...document.querySelectorAll('[data-bz-toast]')].filter((x) => /moved/i.test(x.textContent)).length >= 2, null, { timeout: 8000 })
      .catch(async () => fail(`${device}: split: the bar was not moved into the calendar: ${await p.$$eval('[data-bz-toast]', (x) => x.map((y) => y.textContent).join(' | '))} / ${await status(p)}`));
    await noSideways(p, 'split after the drags');
    await context.close();
  });
}

// ---- 360 px in German, Japanese and Arabic -------------------------------------------------------------------------------

for (const lang of ['de', 'ja', 'ar']) {
  await step(`360 px, ${lang}: no word clipped${lang === 'ar' ? ', mirrored' : ''}`, async () => {
    const context = await browser.newContext({ ...devices['Pixel 7'], viewport: { width: 360, height: 760 }, reducedMotion: 'reduce' });
    const p = await context.newPage();
    watch(p);
    await open(p, '?lang=' + lang);
    await p.waitForFunction((l) => document.querySelector('#calendar-demo [data-scheduler=calendar]')?.getAttribute('lang') === l, lang);
    await still(p);
    const today = await p.$eval(`${CAL} [data-scheduler=cal-today]`, (e) => e.textContent.trim());
    check(today && today !== 'Today', `${lang}: Today is not translated ("${today}")`);
    // Every word in the toolbar and the day heads: whole, on screen.
    const clipped = await p.$$eval(`${CAL} .bz-cal-toolbar button, ${CAL} .bz-cal-toolbar [data-slot=select-value], ${CAL} .bz-cal-toolbar label, ${CAL} [data-scheduler=cal-title], ${CAL} .cal-dayhead, ${CAL} .cal-allday-label`, (els) => els
      .filter((e) => e.offsetParent !== null && e.textContent.trim())
      .filter((e) => { const r = e.getBoundingClientRect(); return e.scrollWidth > e.clientWidth + 1 || r.left < -0.5 || r.right > innerWidth + 0.5; })
      .map((e) => `${e.dataset.scheduler ?? e.className.toString().slice(0, 30)} "${e.textContent.trim().slice(0, 30)}" ${e.scrollWidth}>${e.clientWidth}`));
    check(clipped.length === 0, `${lang}: clipped at 360 px: ${clipped.join('; ')}`);
    const side = await sideways(p);
    check(side.over <= 0, `${lang}: the page scrolls sideways ${side.over}px at 360: ${side.who}`);
    if (lang === 'ar') {
      const dir = await p.$eval(`${CAL} [data-scheduler=calendar]`, (e) => getComputedStyle(e).direction);
      check(dir === 'rtl', `ar: the calendar is ${dir}`);
      const [prev, next] = await Promise.all(['cal-previous', 'cal-next'].map((k) => p.$eval(`${CAL} [data-scheduler=${k}]`, (e) => e.getBoundingClientRect().left)));
      check(next < prev, `ar: Next (${next}) is not left of Previous (${prev})`);
      const heads = await p.$$eval(`${CAL} .cal-dayhead`, (h) => h.map((e) => e.getBoundingClientRect().left));
      check(heads.length > 1 && heads[0] > heads[1], `ar: the days run left to right (${heads.map(Math.round)})`);
    }
    await shot(p, '360-' + lang);
    await context.close();
  });
}

check(errors.length === 0, 'console errors:\n' + errors.slice(0, 8).join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'scheduler-calendar: failed' : 'scheduler-calendar: ok');
