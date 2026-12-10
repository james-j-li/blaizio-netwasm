// The website's scheduler feature demos (/scheduler/demos): the index (a card for each of the catalog's
// demos, in src/Scheduling.Demos of the scheduler submodule), every demo's own page (no console or page
// errors, its box, its bars, its controls, its code, its rail entry, no step done at the start, the
// chrome its table gives it), one step played in each group and its tick, Blaizio's menu
// on a demo with the chrome and the demo's own popup on one without, Reset, Previous and Next, an unknown
// id, dark mode, and a phone's width (the rail becomes a select, no sideways scrolling).
// Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/scheduler-demos.mjs artifacts/site [screenshots-dir]
import { createServer } from 'node:http';
import { readFile, readdir, stat } from 'node:fs/promises';
import { extname, join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';
import { pinClock } from './lib/fixed-clock.mjs';
import { touchOn, devices, PHONES, sideways, still } from './lib/phone.mjs';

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

// ---- the catalog, from its source: every `new("id", DemoCatalog.Group, "Title", ...)` ---------------
// In the catalog's order: DemoCatalog.All spreads each class's All() (`.. RuleDemos.All()`), and a class's
// All() lists its demos and may spread another's (RuleDemos ends with ConflictDemos), in source order.
const demosDir = join(dirname(fileURLToPath(import.meta.url)), '..', '..', 'external', 'netwasm-scheduler', 'src', 'Scheduling.Demos', 'Demos');
const parts = new Map();   // class name -> [{ demo } | { spread: class }] in source order
const noTimeline = new Set();
for (const file of (await readdir(demosDir)).filter((f) => f.endsWith('.cs')).sort()) {
  const text = await readFile(join(demosDir, file), 'utf8');
  const owner = text.match(/internal static class (\w+)/)?.[1];
  const list = [];
  for (const m of text.matchAll(/new\("([a-z0-9-]+)", DemoCatalog\.(\w+), "([^"]*)"|\.\. (\w+)\.All\(\)/g)) {
    list.push(m[4] ? { spread: m[4] } : { demo: { id: m[1], group: m[2], title: m[3] } });
  }
  if (owner) parts.set(owner, list);
  for (const m of text.matchAll(/HasTimeline = false/g)) {
    const before = [...text.slice(0, m.index).matchAll(/new\("([a-z0-9-]+)", DemoCatalog\./g)].pop();
    if (before) noTimeline.add(before[1]);
  }
}
const expand = (owner) => (parts.get(owner) ?? []).flatMap((x) => x.spread ? expand(x.spread) : [x.demo]);
const catalogSource = await readFile(join(demosDir, '..', 'DemoCatalog.cs'), 'utf8');
const catalog = [...catalogSource.matchAll(/\.\. (\w+)\.All\(\)/g)].flatMap((m) => expand(m[1]));
const groupCount = new Set(catalog.map((d) => d.group)).size;
// The chrome each demo should have (site/Pages/SchedulerDemoChrome.cs); every other demo has the full chrome.
const chromeOf = {
  'read-only-veto': 'overlays', hooks: 'none', theming: 'none', 'link-select': 'none', 'big-data': 'none', 'conflict-prompts': 'none', 'row-menu': 'none',
  'click-hover': 'none', 'date-click': 'overlays', 'range-select': 'none', 'drag-lifecycle': 'overlays', 'selection-range': 'none',
  // 0.9.0: My schedule's box is the person's phone screen, with no toolbar over it.
  'my-day': 'none', 'my-week': 'none', 'my-progress': 'none', 'my-swap': 'none', 'my-time-off': 'none', 'my-changes': 'none',
};
// The expected counts come from the catalog's source too (DemoCatalog.Groups, and every demo its classes list), so a
// submodule sync that adds demos or a group needs no edit here: every demo listed must still open and render.
const groupList = catalogSource.match(/Groups \{ get; \} = \[([^\]]*)\]/)?.[1].split(',').map((g) => g.trim()).filter(Boolean) ?? [];
const DEMOS = catalog.length, GROUPS = groupList.length;
// 0.8.0: the Calendar group's demos show calendars (CalendarView) in place of the timeline: their events are .cal-ev.
// The views each part 2 demo offers (DemoInstance.CalendarViews), in the switcher's order.
const calendarViews = {
  'calendar-list': 'list,week,month', 'calendar-year': 'year,month,day', 'calendar-resources': 'day,days', 'calendar-days': 'days,week,day',
  'calendar-weeks': 'weeks,month', 'calendar-timeline-drag': 'day,week,month',
};
const isCalendar = (id) => catalog.find((d) => d.id === id)?.group === 'Calendars';
// 0.8.0 part 2: the list's rows and the year's tinted days count as its events too.
// 0.9.0: a My schedule demo's box is one person's phone screen (.my-root): its events are .my-item.
const EVENTS = '[data-demo-box] .bar, [data-demo-box] .cal-ev, [data-demo-box] .cal-dot, [data-demo-box] .cal-lrow, [data-demo-box] .cal-yday:not(.l0), [data-demo-box] .my-item';
const isMy = (id) => catalog.find((d) => d.id === id)?.group === 'MySchedule';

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
const shot = async (page, name, fullPage = false) => { if (shots) await page.screenshot({ path: join(shots, `scheduler-demos-${name}.png`), fullPage }); };
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
const step = async (name, run) => { try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}${detail(e)}`); } };
// Errors raised since the mark, for a check to name.
const since = (mark) => errors.slice(mark);

const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
watch(page);
// Motion off: bars land at once, so their boxes can be measured right after an edit.
await page.emulateMedia({ reducedMotion: 'reduce' });

// The timeline at rest: its scroll has stopped and no bar is gliding, so a position read now is still
// right when the pointer gets there (as tests/e2e/scheduler.mjs).
const settled = (p) => p.waitForFunction(() => {
  const v = document.querySelector('[data-demo-box] .tl-viewport');
  if (!v) return true;
  const at = v.scrollLeft + ':' + v.scrollTop, was = window.__tlAt;
  window.__tlAt = at;
  window.__tlStill = at === was ? (window.__tlStill ?? 0) + 1 : 0;
  return window.__tlStill >= 3 && !v.getAnimations({ subtree: true }).some((a) => a.playState === 'running' && a.effect?.target?.classList?.contains('bar'));
}, null, { polling: 100 });
const open = async (p, id) => {
  await p.goto(`${base}/scheduler/demos/${id}`);
  await p.waitForSelector(`[data-demo-page="${id}"] [data-demo-box][data-demo-id="${id}"]`);
  if (!noTimeline.has(id)) await p.waitForSelector(EVENTS);
  await settled(p);
};
const done = (p, n) => p.$eval(`#demo-steps [data-step="${n}"]`, (e) => e.dataset.done === 'true').catch(() => false);
const tick = (p, n) => p.waitForFunction((n) => document.querySelector(`#demo-steps [data-step="${n}"]`)?.dataset.done === 'true', n, { timeout: 10000 }).then(() => true, () => false);
// A right-click on a bar until something answers it: a right-click in the first moments after a load
// can be lost, so the bar is found again and clicked again, at most five times.
const rightClick = async (p, name, answer) => {
  for (let i = 0; i < 5; i++) {
    const b = await bar(p, name);
    if (b) await p.mouse.click(b.x, b.y, { button: 'right' });
    if (await p.waitForSelector(answer, { timeout: 2000 }).then(() => true, () => false)) return true;
  }
  return false;
};
const bar = (p, name) => p.evaluate((name) => {
  const b = [...document.querySelectorAll('[data-demo-box] .bar')].find((b) => b.getAttribute('aria-label') === name);
  if (!b) return null;
  const r = b.getBoundingClientRect();
  return { id: b.dataset.id, x: r.left + r.width / 2, y: r.top + r.height / 2 };
}, name);

await step('index', async () => {
  const mark = errors.length;
  check(DEMOS > 0 && groupCount === GROUPS && catalog.every((d) => groupList.includes(d.group)) && new Set(catalog.map((d) => d.id)).size === catalog.length,
    `the catalog source lists ${catalog.length} demos in ${groupCount} groups (DemoCatalog.Groups names ${GROUPS}: ${groupList.join(', ')}), each id once`);
  await page.goto(base + '/scheduler/demos');
  await page.waitForSelector('[data-demo-card]');
  const index = await page.evaluate(() => ({
    cards: [...document.querySelectorAll('a[data-demo-card]')].map((a) => a.dataset.demoCard),
    groups: document.querySelectorAll('section[data-demo-group]').length,
    h1: document.querySelector('h1')?.textContent,
    title: document.title,
  }));
  check(index.cards.length === DEMOS, `index: ${index.cards.length} cards, ${DEMOS} expected`);
  const missing = catalog.filter((d) => !index.cards.includes(d.id)).map((d) => d.id);
  check(missing.length === 0, 'index: no card for ' + missing.join(', '));
  check(index.cards.join() === catalog.map((d) => d.id).join(), 'index: the cards are not in the catalog\'s order');
  check(index.groups === GROUPS, `index: ${index.groups} group sections, ${GROUPS} expected`);
  check(index.h1 === 'Scheduler demos' && /Scheduler demos/.test(index.title), `index: heading “${index.h1}”, title “${index.title}”`);
  check(since(mark).length === 0, 'index: errors: ' + since(mark).join(' | '));
  await shot(page, 'index', true);

  // A card opens its demo, in the app.
  await page.evaluate(() => { window.__sameDocument = true; });
  await page.click('a[data-demo-card="link-drag"]');
  await page.waitForSelector('[data-demo-page="link-drag"] [data-demo-box] .bar');
  check(await page.evaluate(() => window.__sameDocument === true), 'index: a card reloads the page instead of routing');

  // The way in from /scheduler.
  await page.goto(base + '/scheduler?group=0');
  await page.waitForSelector('#scheduler-feature-demos');
  const links = await page.$$eval('#scheduler-demos a[href*="/scheduler/demos/"]', (a) => a.length);
  check(links === DEMOS, `scheduler page: ${links} demo links in its Feature demos section, ${DEMOS} expected`);
  await page.click('#scheduler-feature-demos');
  await page.waitForSelector('[data-demos-index] [data-demo-card]');
});

await step('unknown id', async () => {
  await page.goto(base + '/scheduler/demos/no-such-demo');
  await page.waitForSelector('main h1');
  const h1 = await page.textContent('main h1');
  check(/does not exist/.test(h1) && !(await page.$('[data-demo-box]')), `unknown id: “${h1}” instead of the not-found page`);
});

for (const demo of catalog) {
  await step(demo.id, async () => {
    const mark = errors.length;
    await open(page, demo.id);
    const p = await page.evaluate(() => {
      const live = document.querySelector('[data-controls]');
      return {
        title: document.title,
        h1: document.querySelector('main h1')?.textContent ?? '',
        boxes: document.querySelectorAll('[data-demo-box]').length,
        bars: document.querySelectorAll('[data-demo-box] .bar, [data-demo-box] .cal-ev, [data-demo-box] .cal-dot, [data-demo-box] .cal-lrow, [data-demo-box] .cal-yday:not(.l0), [data-demo-box] .my-item').length,
        my: !!document.querySelector('[data-demo-box] .my-root'),
        // 0.9.0: the answers of an Assistant demo, as Blaizio rows.
        results: document.querySelectorAll('#demo-results [data-result]').length,
        frame: (() => { const b = document.querySelector('[data-demo-my-frame] [data-demo-box]'); return b ? Math.round(b.getBoundingClientRect().width) : 0; })(),
        // 0.8.0 part 2: the calendar toolbar offers the demo's own views (list, year, 4 days, 2 weeks).
        views: [...document.querySelectorAll('#demo-toolbar [data-scheduler=cal-views] [data-value]')].map((e) => e.dataset.value).join(','),
        viewChecked: document.querySelector('#demo-toolbar [data-scheduler=cal-views] [aria-checked=true]')?.dataset.value ?? '',
        shown: document.querySelector('[data-demo-box] .cal-viewport')?.dataset.view ?? '',
        calendar: !!document.querySelector('[data-demo-box] .cal-viewport'),
        controls: document.querySelectorAll('#demo-controls [data-control]').length,
        expected: Number(live?.getAttribute('data-controls') ?? -1),
        chrome: live?.getAttribute('data-chrome'),
        toolbar: !!document.querySelector('#demo-toolbar[role=toolbar]'),
        code: document.querySelector('#demo-code')?.textContent?.trim().length ?? 0,
        copy: !!document.querySelector('#demo-code [data-slot=code-block-copy-button], #demo-code button'),
        steps: document.querySelectorAll('#demo-steps [data-step]').length,
        doneAtStart: document.querySelectorAll('#demo-steps [data-step][data-done="true"]').length,
        current: document.querySelector('[data-demo-rail] [aria-current=page]')?.dataset.demo,
      };
    });
    const what = [];
    if (since(mark).length) what.push('errors: ' + since(mark).join(' | '));
    if (p.boxes !== 1) what.push(`${p.boxes} boxes`);
    if (!noTimeline.has(demo.id) && p.bars === 0) what.push('no bars');
    if (noTimeline.has(demo.id) && p.bars > 0) what.push('bars in a demo without a timeline');
    if (p.calendar !== isCalendar(demo.id) && !isMy(demo.id)) what.push(p.calendar ? 'a calendar in a timeline demo' : 'no calendar in a Calendar demo');
    if (p.my !== isMy(demo.id)) what.push(p.my ? 'My schedule in another demo' : 'no My schedule screen in a My schedule demo');
    // On a desktop the person's screen sits in a phone-sized frame (390 px and its 8 px border at most).
    if (isMy(demo.id) && (p.frame < 300 || p.frame > 410)) what.push(`the My schedule frame is ${p.frame} px wide, a phone's width expected`);
    if (catalog.find((d) => d.id === demo.id)?.group === 'Assistant' && demo.id !== 'assistant-explain' && demo.id !== 'assistant-preview' && p.results === 0) what.push('no results listed');
    if (p.expected < 0 || p.controls < p.expected) what.push(`${p.controls} of ${p.expected} controls`);
    if (p.code === 0 || !p.copy) what.push(`code: ${p.code} chars, copy button ${p.copy}`);
    if (p.h1 !== demo.title || !p.title.startsWith(demo.title)) what.push(`heading “${p.h1}”, title “${p.title}”`);
    if (p.doneAtStart > 0) what.push(`${p.doneAtStart} step(s) done before anything was tried`);
    if (p.current !== demo.id) what.push(`the rail marks ${p.current}`);
    const chrome = chromeOf[demo.id] ?? 'full';
    if (p.chrome !== chrome) what.push(`chrome ${p.chrome}, ${chrome} expected`);
    if (p.toolbar !== (chrome === 'full')) what.push(p.toolbar ? 'a toolbar it should not have' : 'no toolbar');
    if (calendarViews[demo.id] && p.views !== calendarViews[demo.id]) what.push(`the view switcher offers ${p.views}, ${calendarViews[demo.id]} expected`);
    if (isCalendar(demo.id) && p.views && p.viewChecked !== p.shown) what.push(`the switcher marks ${p.viewChecked} while the calendar shows ${p.shown}`);
    check(what.length === 0, `${demo.id}: ${what.join('; ')}`);
  });
}

// ---- one step per group, played ----------------------------------------------------------------------
await step('Editing (create-delete)', async () => {
  const mark = errors.length;
  await open(page, 'create-delete');
  const empty = await page.evaluate(() => {
    for (const row of document.querySelectorAll('[data-demo-box] .tl-row')) {
      const r = row.getBoundingClientRect();
      const y = r.top + r.height / 2;
      for (let x = r.left + 20; x < r.right - 120; x += 20) {
        let clear = true;
        for (let dx = -10; dx <= 110 && clear; dx += 6) {
          const el = document.elementFromPoint(x + dx, y);
          clear = el?.closest('.tl-row') === row && !el.closest('.bar');
        }
        if (clear) return { x, y };
      }
    }
    return null;
  });
  check(!!empty, 'create-delete: no empty space on a row to drag across');
  await page.mouse.move(empty.x, empty.y);
  await page.mouse.down();
  await page.mouse.move(empty.x + 80, empty.y, { steps: 8 });
  await page.mouse.up();
  check(await tick(page, 1), 'create-delete: a drag on empty space does not tick step 1');
  await page.keyboard.press('Escape');
  await settled(page);
  const cut = await bar(page, 'Cut panels');
  await page.mouse.click(cut.x, cut.y);
  await page.keyboard.press('Delete');
  check(await tick(page, 2), 'create-delete: Delete does not tick step 2');
  // The chrome's toast says what was deleted.
  await page.waitForSelector('#demo-toasts [data-slot=toast], #demo-toasts li', { timeout: 5000 }).catch(() => fail('create-delete: no toast after Delete'));
  await page.keyboard.press('Control+z');
  check(await tick(page, 3), 'create-delete: Ctrl+Z does not tick step 3');
  check(!!(await bar(page, 'Cut panels')), 'create-delete: Cut panels did not come back');
  check((await page.textContent('#demo-done')).trim() === '3 of 3 done', 'create-delete: the count does not say 3 of 3 done');
  await shot(page, 'create-delete-done');

  // Reset: the demo built again, nothing done.
  await page.click('#demo-reset');
  await page.waitForFunction(() => document.querySelectorAll('#demo-steps [data-done="true"]').length === 0);
  await page.waitForSelector('[data-demo-box] .bar');
  check(!(await done(page, 1)) && !!(await bar(page, 'Cut panels')), 'Reset: the demo is not built again with no step done');
  check(since(mark).length === 0, 'create-delete: errors: ' + since(mark).join(' | '));
});

await step('Look (bar-styles)', async () => {
  await open(page, 'bar-styles');
  await page.click('[data-control="bars"] [data-value="Solid"]');
  check(await tick(page, 1), 'bar-styles: the Solid option does not tick its step');
  check((await page.getAttribute('[data-control="bars"] [data-value="Solid"]', 'aria-checked')) === 'true', 'bar-styles: Solid is not shown as picked');
});

await step('Links (link-drag)', async () => {
  await open(page, 'link-drag');
  const design = await bar(page, 'Design');
  await page.mouse.move(design.x, design.y, { steps: 2 });
  await page.waitForFunction((id) => document.querySelector('.tl-link-handle.open')?.dataset.id === id, design.id, { timeout: 5000 });
  const handle = await page.evaluate(() => { const h = document.querySelector('.tl-link-handle.open').getBoundingClientRect(); return { x: h.left + h.width / 2, y: h.top + h.height / 2 }; });
  const build = await bar(page, 'Build');
  await page.mouse.move(handle.x, handle.y);
  await page.mouse.down();
  await page.mouse.move(build.x, build.y, { steps: 10 });
  await page.mouse.up();
  check(await tick(page, 1), 'link-drag: dragging the dot of Design onto Build does not tick its step');
});

await step('Rich events (time-ranges)', async () => {
  await open(page, 'time-ranges');
  await page.click('[data-control="warning"]');
  check(await tick(page, 1), 'time-ranges: the Warning switch does not tick its step');
  check((await page.getAttribute('[data-control="warning"]', 'aria-checked')) === 'false', 'time-ranges: the Warning switch still shows on');
});

await step('Engine (levelling)', async () => {
  await open(page, 'levelling');
  await page.click('#demo-controls [data-control="level"]');
  check(await tick(page, 1), 'levelling: Level does not tick its step');
});

await step('Grid (columns)', async () => {
  await open(page, 'columns');
  await page.click('[data-demo-box] .tl-col-head[data-col="role"] .tl-sort');
  const sorted = await tick(page, 1);
  await page.click('[data-demo-box] .tl-col-head[data-col="role"] .tl-sort');
  check(sorted && await tick(page, 2), 'columns: clicking the Role header twice does not tick sort and descending');
});

await step('Navigation (zoom)', async () => {
  await open(page, 'zoom');
  await page.click('[data-control="preset"] [data-value="Months"]');
  check(await tick(page, 2), 'zoom: the Months preset does not tick its step');
  // The chrome's toolbar follows the same timeline.
  await page.waitForFunction(() => document.querySelector('[data-scheduler=zoom-menu]')?.textContent.trim() === 'Months', null, { timeout: 5000 })
    .catch(() => fail('zoom: the toolbar does not name the Months preset'));
});

await step('Rules (deadlines)', async () => {
  await open(page, 'deadlines');
  await page.click('#demo-controls [data-control="trim-s-deadline-a-day-later"]');
  check(await tick(page, 3), 'deadlines: the button that moves Trim\'s deadline does not tick its step');
});

await step('Work (effort-driven)', async () => {
  await open(page, 'effort-driven');
  await page.click('[data-control="jon-helps"]');
  check(await tick(page, 1), 'effort-driven: the Jon helps switch does not tick step 1 (16 h in 8 h)');
  check((await page.getAttribute('[data-control="jon-helps"]', 'aria-checked')) === 'true', 'effort-driven: the Jon helps switch does not show on');
});

await step('Calendar (calendar-week)', async () => {
  const mark = errors.length;
  await open(page, 'calendar-week');
  const before = await page.textContent('#demo-toolbar [data-scheduler=cal-title]');
  await page.click('#demo-toolbar [data-scheduler=cal-next]');
  check(await tick(page, 1), 'calendar-week: the toolbar\'s Next does not tick step 1');
  await page.waitForFunction((t) => document.querySelector('#demo-toolbar [data-scheduler=cal-title]')?.textContent !== t, before, { timeout: 5000 })
    .catch(() => fail(`calendar-week: Next leaves the title at “${before}”`));
  // A click on an event selects it (the timeline's own selection).
  const ev = await page.evaluate(() => { const e = document.querySelector('[data-demo-box] .cal-block'); e?.scrollIntoView({ block: 'center' }); const r = e?.getBoundingClientRect(); return r ? { x: r.left + r.width / 2, y: r.top + Math.min(10, r.height / 2) } : null; });
  check(!!ev, 'calendar-week: no event to click in the week after Next');
  if (ev) await page.mouse.click(ev.x, ev.y);
  check(await tick(page, 2), 'calendar-week: a click on an event does not tick step 2');
  check(since(mark).length === 0, 'calendar-week: errors: ' + since(mark).join(' | '));
});

// ---- the chrome's menu, and a demo's own popup instead of it -------------------------------------------
await step('chrome menu', async () => {
  await open(page, 'rename');
  check(await rightClick(page, 'Consult: Ana', '[data-scheduler=menu][role=menu]'), 'chrome menu: a right-click on a bar opens no Blaizio menu');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-scheduler=menu][role=menu]', { state: 'detached', timeout: 5000 }).catch(() => {});
});

await step('own popup (hooks)', async () => {
  await open(page, 'hooks');
  check(await rightClick(page, 'Knee surgery list', '[data-demo-popup][role=menu]'), 'hooks: a right-click on a bar opens no popup of the demo\'s own');
  check(!(await page.$('[data-scheduler=menu][role=menu]')), 'hooks: Blaizio\'s menu opened over the demo\'s own');
  check(await tick(page, 1), 'hooks: the right-click does not tick its step');
  await shot(page, 'hooks-popup');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-demo-popup]', { state: 'detached' });
});

// ---- Previous and Next -----------------------------------------------------------------------------------
await step('previous and next', async () => {
  const mark = errors.length;
  await open(page, 'create-delete');
  check(!(await page.$('#demo-prev')), 'the first demo has a Previous link');
  await page.evaluate(() => { window.__sameDocument = true; });
  await page.click('#demo-next');
  await page.waitForSelector('[data-demo-page="rename"] [data-demo-box] .bar');
  check(new URL(page.url()).pathname === '/scheduler/demos/rename', 'Next: the address is ' + page.url());
  await page.click('#demo-prev');
  await page.waitForSelector('[data-demo-page="create-delete"] [data-demo-box] .bar');
  check(await page.evaluate(() => window.__sameDocument === true), 'Previous and Next reload the page instead of routing');
  await open(page, catalog.at(-1).id);
  check(!(await page.$('#demo-next')), 'the last demo has a Next link');
  check(since(mark).length === 0, 'previous and next: errors: ' + since(mark).join(' | '));
});

// ---- dark mode -------------------------------------------------------------------------------------------
await step('dark', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 }, colorScheme: 'dark' });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await open(p, 'dependency-modes');
  const look = await p.evaluate(() => {
    // Any CSS colour (the theme's are oklch) to a relative luminance, through a canvas.
    const ctx = Object.assign(document.createElement('canvas'), { width: 1, height: 1 }).getContext('2d');
    const lum = (c) => { ctx.clearRect(0, 0, 1, 1); ctx.fillStyle = c; ctx.fillRect(0, 0, 1, 1); const [r, g, b] = ctx.getImageData(0, 0, 1, 1).data; return (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255; };
    const v = document.querySelector('[data-demo-box] .tl-viewport');
    return {
      dark: document.documentElement.classList.contains('dark'),
      box: lum(getComputedStyle(document.querySelector('[data-demo-box]')).backgroundColor),
      text: lum(getComputedStyle(document.querySelector('main h1')).color),
    };
  });
  check(look.dark && look.box < 0.2 && look.text > 0.7, `dark: the page or the box is not dark (${JSON.stringify(look)})`);
  await shot(p, 'dark');
  await p.close();
});

// ---- a phone ---------------------------------------------------------------------------------------------
await step('phone', async () => {
  const p = await browser.newPage({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  for (const id of ['create-delete', 'filter']) {
    await open(p, id);
    const m = await p.evaluate(() => ({
      overflow: document.documentElement.scrollWidth - window.innerWidth,
      picker: !!document.querySelector('#demo-picker')?.offsetParent,
      rail: !!document.querySelector('[data-demo-rail]')?.offsetParent,
    }));
    check(m.overflow <= 0, `phone (${id}): the page scrolls sideways by ${m.overflow}px`);
    check(m.picker && !m.rail, `phone (${id}): the rail is not a select (picker shown ${m.picker}, rail shown ${m.rail})`);
    if (id === 'create-delete') await shot(p, 'phone', true);
  }
  // The select goes to another demo.
  await p.click('#demo-picker');
  await p.click('[role=option][data-value="zoom"], [role=option]:has-text("Continuous zoom")');
  await p.waitForSelector('[data-demo-page="zoom"] [data-demo-box] .bar');
  await p.goto(base + '/scheduler/demos');
  await p.waitForSelector('[data-demo-card]');
  const overflow = await p.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  check(overflow <= 0, `phone (index): the page scrolls sideways by ${overflow}px`);
  await p.close();
});

// ---- phones, by touch: every demo on an iPhone and a Pixel, and one step per group played with a finger ----
// The middle of the part of a named bar that is on screen (inside the timeline's body, right of the grid).
const barOnScreen = (p, name) => p.evaluate((name) => {
  const b = [...document.querySelectorAll('[data-demo-box] .bar')].find((b) => b.getAttribute('aria-label') === name);
  const v = document.querySelector('[data-demo-box] .tl-viewport');
  if (!b || !v) return null;
  b.scrollIntoView({ block: 'nearest', inline: 'nearest', behavior: 'instant' });
  const r = b.getBoundingClientRect(), vr = v.getBoundingClientRect();
  const lo = Math.max(vr.left, (v.querySelector('.tl-labels')?.getBoundingClientRect().right ?? vr.left) + 2), hi = Math.min(vr.right, innerWidth) - 2;
  const l = Math.max(r.left, lo), rr = Math.min(r.right, hi);
  return rr - l < 12 ? null : { x: Math.round((l + rr) / 2), y: Math.round(r.top + r.height / 2) };
}, name);
// From the middle of the demo's first list item to the middle of the first row's time (right of the names), both on
// screen: the list is brought to the top of the screen, the timeline sits under it.
const listToRow = (p) => p.evaluate(() => {
  const item = document.querySelector('[data-demo-items] [data-drag-key]');
  item.closest('section').scrollIntoView({ block: 'start', behavior: 'instant' });
  const v = document.querySelector('[data-demo-box] .tl-viewport').getBoundingClientRect();
  const row = document.querySelector('[data-demo-box] .tl-labels > .tl-row-label').getBoundingClientRect();
  const names = document.querySelector('[data-demo-box] .tl-labels').getBoundingClientRect();
  const r = item.getBoundingClientRect();
  return {
    from: { x: Math.round(r.left + Math.min(r.width / 2, 40)), y: Math.round(r.top + r.height / 2) },
    to: { x: Math.round((names.right + Math.min(v.right, innerWidth)) / 2), y: Math.round(row.top + row.height / 2) },
  };
});
// One step per group (DemoCatalog's constant names), played by touch: [group, demo, step, what to do].
const touchPlays = [
  ['Editing', 'create-delete', 2, async (p, t) => { await t.press(await barOnScreen(p, 'Cut panels')); await t.tapOn('[data-scheduler=menu] [data-scheduler=delete]'); }],
  ['Look', 'bar-styles', 1, async (p, t) => t.tapOn('[data-control="bars"] [data-value="Solid"]')],
  ['Links', 'critical-path', 1, async (p, t) => t.tapOn('[data-control="critical-path"]')],
  ['Rules', 'deadlines', 3, async (p, t) => t.tapOn('#demo-controls [data-control="trim-s-deadline-a-day-later"]')],
  ['RichEvents', 'time-ranges', 1, async (p, t) => t.tapOn('[data-control="warning"]')],
  ['Work', 'effort-driven', 1, async (p, t) => t.tapOn('[data-control="jon-helps"]')],
  ['Engine', 'levelling', 1, async (p, t) => t.tapOn('#demo-controls [data-control="level"]')],
  ['Grid', 'layouts', 1, async (p, t) => t.tapOn('#demo-controls [data-value="Pack"]')],
  ['Navigation', 'zoom', 2, async (p, t) => t.tapOn('[data-control="preset"] [data-value="Months"]')],
  ['Touch', 'multi-select-mode', 1, async (p, t) => { await t.press(await barOnScreen(p, await p.$eval('[data-demo-box] .bar', (b) => b.getAttribute('aria-label')))); }],
  ['Callbacks', 'click-hover', 1, async (p, t) => t.tap(await barOnScreen(p, await p.$eval('[data-demo-box] .bar', (b) => b.getAttribute('aria-label'))))],
  ['Limits', 'edit-flags', 1, async (p, t) => t.tap(await barOnScreen(p, 'Audit'))],
  ['Sources', 'several-sources', 1, async (p, t) => t.tapOn('#demo-controls [data-control="deliveries"]')],
  ['ExternalDrag', 'drag-from-list', 1, async (p, t) => { const { from, to } = await listToRow(p); await t.press(from, [[to.x, to.y]]); }],
  ['ImportExport', 'export-csv', 1, async (p, t) => t.tapOn('#demo-controls [data-control="what"] [data-value="Rows as shown"]')],
  ['Repeating', 'weekly-pattern', 2, async (p, t) => t.tapOn('#demo-controls [data-control="days"] [data-value="Tue and Thu"]')],
  ['TimeAndLanguage', 'first-day-and-clock', 1, async (p, t) => t.tapOn('#demo-controls [data-control="week-starts"] [data-value="Sunday"]')],
  // The calendar toolbar's Next (Blaizio's chrome over the scheduler's calendar) goes on a month.
  ['Calendars', 'calendar-month', 1, async (p, t) => t.tapOn('#demo-toolbar [data-scheduler=cal-next]')],
  // 0.9.0: Ask (a Blaizio button over QuickAsk) answers in the Blaizio result rows; a tap on a row selects its event.
  ['Assistant', 'assistant-ask', 2, async (p, t) => {
    await t.tapOn('#demo-controls [data-control="ask"]');
    await p.waitForSelector('#demo-results button[data-result]');
    await p.$eval('#demo-results', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await still(p);
    await t.tapOn('#demo-results button[data-result]');
  }],
  // 0.9.0: the next thing up opens its sheet inside the phone screen.
  ['MySchedule', 'my-day', 1, async (p, t) => { await boxInView(p); await t.tapOn('[data-demo-box] .my-next-main'); }],
];
// 0.8.0 part 2: a step of each of the eight newer calendar demos, by touch through Blaizio's calendar chrome.
const calendarCell = (p, sel) => p.evaluate((sel) => {
  const c = [...document.querySelectorAll(sel)].find((e) => { const r = e.getBoundingClientRect(); return r.width > 10 && r.top > 80 && r.bottom < innerHeight - 20; });
  if (!c) return null;
  c.setAttribute('data-test-cell', '');
  return true;
}, sel);
const blockAcross = (p, box, target) => p.evaluate(([box, target]) => {
  const g = document.querySelector(`${box} .cal-grid`), sc = document.querySelector(`${box} .cal-scroll`).getBoundingClientRect();
  const b = [...document.querySelectorAll(`${box} .cal-block`)].find((x) => { const r = x.getBoundingClientRect(); return r.height >= 30 && r.top > Math.max(sc.top, 60) + 30 && r.bottom < Math.min(sc.bottom, innerHeight) - 30 && x.dataset.id; });
  if (!b) return null;
  const r = b.getBoundingClientRect(), w = +g.dataset.colW || r.width;
  const from = { x: Math.round(r.left + r.width / 2), y: Math.round(r.top + Math.min(14, r.height / 3)) };
  if (target === 'column') {
    const rtl = getComputedStyle(g).direction === 'rtl';
    let x = from.x + (rtl ? -w : w);
    if (x > sc.right - 8 || x < sc.left + 40) x = from.x - (rtl ? -w : w);
    return { from, to: { x: Math.round(x), y: from.y } };
  }
  return { from, to: { x: from.x, y: from.y + 48 } };
}, [box, target]);
// The demo's calendar brought on screen first (on a phone the page's words come before it), then at rest.
const boxInView = async (p) => {
  await p.$eval('[data-demo-box]', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
  await still(p);
};
const calendarTouchPlays = [
  ['calendar-list', 2, async (p, t) => t.tapOn('#demo-toolbar [data-scheduler=cal-next]')],
  ['calendar-year', 3, async (p, t) => { if (await calendarCell(p, '[data-demo-box] .cal-yday:not(.outside)')) await t.tapOn('[data-test-cell]'); }],
  ['calendar-resources', 1, async (p, t) => { await boxInView(p); const d = await blockAcross(p, '[data-demo-box]', 'column'); if (d) await t.press(d.from, [[d.to.x, d.to.y]]); }],
  ['calendar-days', 1, async (p, t) => t.tapOn('#demo-toolbar [data-scheduler=cal-next]')],
  ['calendar-weeks', 2, async (p, t) => { await boxInView(p); if (await calendarCell(p, '[data-demo-box] .cal-cell[data-day]:has(.cal-dot, .cal-bar)')) await t.tapOn('[data-test-cell]'); }],
  ['calendar-sync', 2, async (p, t) => {
    for (let i = 0; i < 3 && !(await done(p, 2)); i++) await t.tapOn('#demo-toolbar [data-scheduler=cal-previous]');
  }],
  ['calendar-print', 1, async (p, t) => t.tapOn('#demo-controls [data-control="print"] [data-value="Week"]')],
  // A block held in the calendar and carried onto a row of the timeline under it (stacked on a phone): the page is scrolled
  // so that the calendar's lower hours and the timeline's first rows are both on screen.
  ['calendar-timeline-drag', 2, async (p, t) => {
    const d = await p.evaluate(() => {
      const box = document.querySelector('[data-demo-box]');
      window.scrollBy({ top: box.getBoundingClientRect().bottom - 330, behavior: 'instant' });
      const sc = box.querySelector('.cal-scroll').getBoundingClientRect();
      const b = [...box.querySelectorAll('.cal-block')].find((x) => { const r = x.getBoundingClientRect(); return r.height >= 24 && r.top > Math.max(sc.top, 70) && r.bottom < Math.min(sc.bottom, 320); });
      const v = document.querySelector('[data-demo-box2] .tl-viewport')?.getBoundingClientRect();
      const row = [...document.querySelectorAll('[data-demo-box2] .tl-row')].find((r) => { const q = r.getBoundingClientRect(); return q.top > (v?.top ?? 0) + 30 && q.bottom < innerHeight - 20; })?.getBoundingClientRect();
      const names = document.querySelector('[data-demo-box2] .tl-labels')?.getBoundingClientRect();
      if (!b || !v || !row) return null;
      const r = b.getBoundingClientRect();
      return { from: { x: Math.round(r.left + r.width / 2), y: Math.round(r.top + Math.min(12, r.height / 3)) }, to: { x: Math.round(((names?.right ?? v.left) + Math.min(v.right, innerWidth)) / 2), y: Math.round(row.top + row.height / 2) } };
    });
    if (d) await t.press(d.from, [[d.from.x, d.from.y + 40], [d.to.x, d.to.y]]);
  }],
];
for (const phone of PHONES) {
  await step(`phone pass (${phone})`, async () => {
    const context = await browser.newContext({ ...devices[phone], reducedMotion: 'reduce' });
    const p = await context.newPage();
    watch(p);
    const t = await touchOn(context, p);
    const bad = [];
    for (const demo of catalog) {
      const mark = errors.length;
      await open(p, demo.id);
      const w = await sideways(p);
      const m = await p.evaluate(() => {
        const v = document.querySelector('[data-demo-box] .tl-viewport, [data-demo-box] .cal-viewport, [data-demo-box] .my-root')?.getBoundingClientRect();
        const steps = [...document.querySelectorAll('#demo-steps [data-step-touch]')];
        return {
          timeline: !!v && v.width > 100 && v.height > 60 && v.left >= -0.5 && v.right <= document.documentElement.clientWidth + 0.5,
          touchWords: steps.length,
          touchShown: steps.filter((e) => getComputedStyle(e).display !== 'none').length,
          // What a finger can hit: the control, or its ::after hit area; a switch keeps its own size.
          small: [...document.querySelectorAll('#demo-controls :is(button, [role=switch], [role=radio], [data-slot=select-trigger], input:not([type=checkbox]):not([type=radio])), #demo-reset, #demo-picker, main a[aria-label^=Previous], main a[aria-label^=Next], #demo-toolbar[data-slot=scheduler-calendar-toolbar] :is(button, [data-slot=select-trigger])')]
            .filter((e) => e.getClientRects().length && getComputedStyle(e).visibility !== 'hidden')
            .filter((e) => {
              const r = e.getBoundingClientRect(), a = getComputedStyle(e, '::after');
              const hit = a.content !== 'none' && a.position === 'absolute';
              const w = Math.max(r.width, hit ? parseFloat(a.width) || 0 : 0), h = Math.max(r.height, hit ? parseFloat(a.height) || 0 : 0);
              return w < 43.5 || h < 43.5 || (e.getAttribute('role') === 'switch' && r.height > 30);
            })
            .map((e) => `${e.id || e.dataset.control || e.getAttribute('role') || e.tagName.toLowerCase()} ${Math.round(e.getBoundingClientRect().width)}x${Math.round(e.getBoundingClientRect().height)}`),
        };
      });
      const what = [];
      if (since(mark).length) what.push('errors: ' + since(mark).join(' | '));
      if (w.over > 0) what.push(`the page scrolls ${w.over} px sideways (${w.who})`);
      if (!noTimeline.has(demo.id) && !m.timeline) what.push(isCalendar(demo.id) ? 'the calendar is not on screen whole' : isMy(demo.id) ? 'the My schedule screen is not on screen whole' : 'the timeline is not on screen whole');
      if (m.small.length) what.push(`controls a finger can miss (under 44 px, or a stretched switch): ${m.small.join(', ')}`);
      if (m.touchShown !== m.touchWords) what.push(`${m.touchShown} of ${m.touchWords} steps show their touch words`);
      if (what.length) bad.push(`${demo.id}: ${what.join('; ')}`);
    }
    check(bad.length === 0, `${phone}: ${bad.length} of ${catalog.length} demos:\n  ${bad.join('\n  ')}`);
    const groups = new Set(touchPlays.map((x) => x[0]));
    check(groups.size === GROUPS && catalog.every((d) => groups.has(d.group)), `${phone}: the touch plays cover ${groups.size} groups of ${GROUPS}`);
    for (const [group, id, n, play] of touchPlays) {
      const mark = errors.length;
      await open(p, id);
      await play(p, t);
      check(await tick(p, n), `${phone} ${group} (${id}): step ${n} does not tick by touch`);
      check(since(mark).length === 0, `${phone} ${group} (${id}): errors: ` + since(mark).join(' | '));
      if (id === 'create-delete' && phone === PHONES[0]) await shot(p, 'phone-touch-delete');
    }
    for (const [id, n, play] of calendarTouchPlays) {
      const mark = errors.length;
      await open(p, id);
      await play(p, t);
      check(await tick(p, n), `${phone} ${id}: step ${n} does not tick by touch`);
      check(since(mark).length === 0, `${phone} ${id}: errors: ` + since(mark).join(' | '));
      if (phone === PHONES[0]) await shot(p, `phone-${id}`);
    }
    await context.close();
  });
}

if (errors.length) fail('console errors:\n' + [...new Set(errors)].join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'scheduler-demos: failed' : `scheduler-demos: ok (${catalog.length} demos)`);
