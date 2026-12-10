// "My schedule" (BlaizioNw.Scheduler.MySchedule: BzMySchedule and the planner's BzSchedulerRequests) on the website's
// /scheduler/my page. On a wide screen, in its phone-sized frame: the tabs (Today, Week, Month, Requests) at the bottom;
// next up and its reminder toast; an event opened from the agenda, started and done, and the planner's timeline shows it;
// a note saved; the bell's changes acknowledged until it is empty; a swap asked, then approved in the inbox (its count
// drops, the event leaves the person); time off asked (waiting), then approved (the days are off); another person;
// dark and Nova Calm. On an iPhone 13 and a Pixel 7 by real touch: the app fills the screen, 44 px targets, an event
// sheet by tap with Start and Done, the note above the keyboard, weeks swiped, pull to refresh, no sideways scroll (a
// failure names the element). At 360 px in German, Japanese and Arabic: no word clipped, Arabic mirrored. The clock is pinned.
// Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/scheduler-my.mjs artifacts/site [screenshots-dir]
import { createServer } from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';
import { pinClock } from './lib/fixed-clock.mjs';
import { touchOn, PHONES, devices, sideways, still, inView } from './lib/phone.mjs';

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
let passed = 0;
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
const shot = async (page, name) => { if (shots) await page.screenshot({ path: join(shots, `scheduler-my-${name}.png`) }); };
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
const step = async (name, run) => {
  if (process.env.ONLY && !name.includes(process.env.ONLY)) return;
  const before = process.exitCode;
  try { await run(); if (process.exitCode === before) passed++; } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}${detail(e)} @${(e.stack.match(/scheduler-my.mjs:(\d+)/g) ?? []).join(',')}`); }
};
const frames = (p) => p.evaluate(() => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r))));

const APP = '#my-phone [data-my-shell=root]';
const SHEET = (part) => `${APP} [data-my-shell-sheet=${part}]`;
const PLANNER = '#my-planner';
const INBOX = '#my-inbox';
const tabOf = (p) => p.getAttribute(APP, 'data-tab');
const bellCount = async (p) => Number(await p.getAttribute(`${APP} [data-my-shell=bell]`, 'data-count'));
const inboxCount = async (p) => Number(await p.getAttribute(`${INBOX} [data-requests=count]`, 'data-count'));
const open = async (p, query = '') => {
  await p.goto(base + '/scheduler/my' + query);
  await p.waitForSelector(`${APP} .my-root`);
  await p.waitForSelector(`${APP} .my-item`);
  await p.waitForSelector(`${PLANNER} .bar`);
  await still(p);
};
const wide = async () => {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const p = await context.newPage();
  watch(p);
  return { context, p };
};
// The first of the person's events today that is not done (its id and name).
const notDone = (p) => p.$$eval(`${APP} .my-today .my-item:not(.done):not(.past)`, (items) => items.map((i) => ({ id: i.dataset.id, name: i.querySelector('.my-name')?.textContent ?? '' }))[0] ?? null);
const percentOnPlanner = (p, id) => p.evaluate(([sel, id]) => {
  const bar = document.querySelector(`${sel} .bar[data-id="${id}"]`);
  const done = bar?.querySelector('.bar-done');
  return bar ? (done ? parseFloat(done.style.width) : 0) : null;
}, [PLANNER, id]);

// ---- a wide screen: the phone frame --------------------------------------------------------------------------------------

await step('desktop: a phone-sized frame; the tabs at its foot; Today, Week, Month and Requests', async () => {
  const { context, p } = await wide();
  await open(p);
  const f = await p.$eval('#my-phone', (e) => e.getBoundingClientRect().width);
  check(f >= 300 && f <= 410, `the frame is ${f}px wide`);
  const g = await p.evaluate((app) => {
    const nav = document.querySelector(app + ' .bz-my-nav').getBoundingClientRect(), main = document.querySelector(app + ' [data-my-shell=main]').getBoundingClientRect();
    return { navTop: nav.top, mainBottom: main.bottom, rows: new Set([...document.querySelectorAll(app + ' [data-my-shell-tab]')].map((t) => Math.round(t.getBoundingClientRect().top))).size };
  }, APP);
  check(g.navTop >= g.mainBottom - 1 && g.rows === 1, `the tabs are not one row at the foot (${JSON.stringify(g)})`);
  check(await tabOf(p) === 'today', 'the app does not start on Today');
  check(await p.$(`${APP} .my-next-main`) !== null, 'no "next up"');
  for (const t of ['week', 'month', 'requests', 'today']) {
    await p.click(`${APP} [data-my-shell-tab=${t}]`);
    await p.waitForFunction(([app, t]) => document.querySelector(app).dataset.tab === t, [APP, t]);
    check((await p.getAttribute(`${APP} [data-my-shell-tab=${t}]`, 'aria-selected')) === 'true', `${t}: not aria-selected`);
    if (t !== 'requests') await p.waitForFunction(([app, t]) => document.querySelector(app + ' .my-root')?.dataset.tab === t, [APP, t]);
    else await p.waitForSelector(`${APP} [data-my-shell=requests]`);
    await shot(p, 'desktop-' + t);
  }
  // The reminder: the 11:00 session starts in a few minutes.
  const toast = await p.waitForSelector('[data-bz-toast]:has-text("starts in")', { timeout: 15000 }).catch(() => null);
  check(!!toast, 'no reminder toast for the next session');
  const side = await sideways(p);
  check(side.over <= 0, `the page scrolls sideways ${side.over}px: ${side.who}`);
  await context.close();
});

await step('desktop: an event opened from the agenda; Start, then Done; the planner\'s bar fills; a note is kept', async () => {
  const { context, p } = await wide();
  await open(p);
  const e = await notDone(p);
  check(!!e, 'nothing left to do today');
  await p.click(`${APP} .my-item[data-id="${e.id}"]`);
  await p.waitForSelector(SHEET('event'));
  check((await p.textContent(`${SHEET('event')} .bz-my-sheet-title`)).trim() === e.name, 'the sheet is for another event');
  await p.waitForFunction((s) => document.activeElement?.closest(s), SHEET('event'));
  // (The planner draws the bar a moment after its rows settle on a slow runner: wait for it before reading it.)
  await p.waitForSelector(`${PLANNER} .bar[data-id="${e.id}"]`, { timeout: 10000 }).catch(() => {});
  const before = await percentOnPlanner(p, e.id);
  check(before === 0, `the planner's bar is ${before}% done before Start`);
  await p.click(`${SHEET('event')} [data-my-shell=start]`);
  await p.waitForFunction((s) => /^[1-9]\d*%$/.test(document.querySelector(s + ' [data-my-shell=percent]').textContent.trim()), SHEET('event'));
  await p.waitForFunction(([sel, id]) => parseFloat(document.querySelector(`${sel} .bar[data-id="${id}"] .bar-done`)?.style.width ?? '0') > 0, [PLANNER, e.id]);
  await p.click(`${SHEET('event')} [data-my-shell=done]`);
  await p.waitForFunction((s) => document.querySelector(s + ' [data-my-shell=percent]').textContent.trim() === '100%', SHEET('event'));
  await p.waitForFunction(([sel, id]) => parseFloat(document.querySelector(`${sel} .bar[data-id="${id}"] .bar-done`)?.style.width ?? '0') >= 99, [PLANNER, e.id]);
  check(await p.$eval(`${SHEET('event')} [data-my-shell=done]`, (b) => b.disabled), 'Done is still enabled at 100%');
  await p.fill(`${SHEET('event')} [data-my-shell=note]`, 'Room 4 instead');
  await p.click(`${SHEET('event')} [data-my-shell=save-note]`);
  await p.waitForSelector('[data-bz-toast]:has-text("Note saved")');
  await shot(p, 'desktop-event');
  await p.keyboard.press('Escape');
  await p.waitForSelector(SHEET('event'), { state: 'detached' });
  await p.waitForSelector(`${APP} .my-item[data-id="${e.id}"].done`);
  await p.click(`${APP} .my-item[data-id="${e.id}"]`);
  await p.waitForSelector(SHEET('event'));
  check((await p.inputValue(`${SHEET('event')} [data-my-shell=note]`)) === 'Room 4 instead', 'the note was not kept');
  await context.close();
});

await step('desktop: the bell counts the changes; Got it on each empties it', async () => {
  const { context, p } = await wide();
  await open(p);
  const n = await bellCount(p);
  check(n >= 1, `the bell counts ${n} changes`);
  check(/change/.test(await p.getAttribute(`${APP} [data-my-shell=bell]`, 'aria-label')), 'the bell is not labelled with its count');
  await p.click(`${APP} [data-my-shell=bell]`);
  await p.waitForSelector(SHEET('bell'));
  check((await p.$$(`${SHEET('bell')} [data-my-shell=change]`)).length === n, 'the bell lists another number of changes');
  await shot(p, 'desktop-bell');
  for (let i = n; i > 0; i--) {
    await p.click(`${SHEET('bell')} [data-my-shell=ack-change] >> nth=0`);
    await p.waitForFunction(([app, i]) => Number(document.querySelector(app + ' [data-my-shell=bell]').dataset.count) === i - 1, [APP, i]);
  }
  check(await bellCount(p) === 0, 'the bell is not empty');
  check(await p.$eval(`${APP} .bz-my-bell-count`, (e) => e.hidden), 'the bell still shows a count');
  await context.close();
});

await step('desktop: a swap asked, approved in the inbox: the count drops and the event goes to the other person', async () => {
  const { context, p } = await wide();
  await open(p);
  check(await inboxCount(p) === 0, 'the inbox starts with requests');
  const e = await notDone(p);
  await p.click(`${APP} .my-item[data-id="${e.id}"]`);
  await p.waitForSelector(SHEET('event'));
  await p.selectOption(`${SHEET('event')} [data-my-shell=swap-with]`, '1');
  await p.fill(`${SHEET('event')} [data-my-shell=swap-note]`, 'Dentist at 11');
  await p.click(`${SHEET('event')} [data-my-shell=send-swap]`);
  await p.waitForSelector(`${SHEET('event')} [data-my-shell=swap-state] [data-state=pending]`);
  await p.waitForFunction((s) => Number(document.querySelector(s + ' [data-requests=count]').dataset.count) === 1, INBOX);
  check(/Dentist at 11/.test(await p.textContent(`${INBOX} [data-my-request]`)), 'the inbox does not show the note');
  await shot(p, 'desktop-swap-asked');
  await p.click(`${INBOX} [data-requests=approve]`);
  await p.waitForFunction((s) => Number(document.querySelector(s + ' [data-requests=count]').dataset.count) === 0, INBOX);
  await p.waitForSelector(`${INBOX} [data-my-request][data-state=approved]`);
  await p.waitForSelector(`${SHEET('event')} [data-my-shell=swap-state] [data-state=approved]`);
  await p.click(`${SHEET('event')} [data-my-shell=close]`);
  await p.waitForSelector(SHEET('event'), { state: 'detached' });
  await p.waitForSelector(`${APP} .my-item[data-id="${e.id}"]`, { state: 'detached' });
  // On the planner's timeline, it is Leo's now (once the bar has glided to his row).
  const rowOf = (id) => p.evaluate(([sel, id]) => {
    const bar = document.querySelector(`${sel} .bar[data-id="${id}"]`);
    if (!bar) return null;
    const y = bar.getBoundingClientRect().top + bar.getBoundingClientRect().height / 2;
    return [...document.querySelectorAll(sel + ' .tl-row-label')].find((l) => { const r = l.getBoundingClientRect(); return y >= r.top && y < r.bottom; })?.querySelector('.tl-row-name')?.textContent ?? '';
  }, [PLANNER, id]);
  await p.waitForFunction(([sel, id]) => {
    const bar = document.querySelector(`${sel} .bar[data-id="${id}"]`);
    return !bar || !bar.getAnimations().some((a) => a.playState === 'running');
  }, [PLANNER, e.id]);
  const row = await rowOf(e.id);
  check(row === null || row === 'Leo Park', `the event is on ${row}'s row`);
  await p.click(`${APP} [data-my-shell-tab=requests]`);
  await p.waitForSelector(`${APP} [data-my-request][data-state=approved]`);
  await shot(p, 'desktop-swap-approved');
  await context.close();
});

await step('desktop: time off asked (waiting), approved: the days are off', async () => {
  const { context, p } = await wide();
  await open(p);
  await p.click(`${APP} [data-my-shell-tab=requests]`);
  await p.waitForSelector(`${APP} [data-my-shell=no-requests]`);
  await p.click(`${APP} [data-my-shell=ask-time-off]`);
  await p.waitForSelector(SHEET('time-off'));
  await p.waitForFunction(() => document.activeElement?.dataset.myShell === 'off-first');
  const first = await p.inputValue(`${SHEET('time-off')} [data-my-shell=off-first]`);
  await p.fill(`${SHEET('time-off')} [data-my-shell=off-reason]`, 'Family visit');
  await shot(p, 'desktop-time-off');
  await p.click(`${SHEET('time-off')} [data-my-shell=send-off]`);
  await p.waitForSelector(SHEET('time-off'), { state: 'detached' });
  await p.waitForSelector(`${APP} [data-my-request][data-kind=time-off][data-state=pending]`);
  check(await inboxCount(p) === 1, 'the inbox does not count the time off');
  check((await p.textContent(`${APP} [data-my-shell-tab=requests]`)).includes('1'), 'the Requests tab does not count what waits');
  // Waiting: the day is marked pending in the week.
  await p.click(`${APP} [data-my-shell-tab=week]`);
  await p.click(`${APP} [data-my-action=next-week]`);
  await p.waitForSelector(`${APP} .my-chipday[data-day="${first}"].pending`);
  await p.click(`${INBOX} [data-requests=approve]`);
  await p.waitForSelector(`${APP} .my-chipday[data-day="${first}"].off`);
  check(await inboxCount(p) === 0, 'the inbox still counts it');
  await shot(p, 'desktop-time-off-approved');
  await context.close();
});

await step('desktop: a decline; another person; dark and Nova Calm', async () => {
  const { context, p } = await wide();
  await open(p);
  const e = await notDone(p);
  await p.click(`${APP} .my-item[data-id="${e.id}"]`);
  await p.waitForSelector(SHEET('event'));
  await p.click(`${SHEET('event')} [data-my-shell=send-swap]`);
  await p.waitForSelector(`${INBOX} [data-requests=give-to]`);
  await p.click(`${INBOX} [data-requests=decline]`);
  await p.waitForSelector(`${INBOX} [data-my-request][data-state=declined]`);
  // Declined: it can be asked again.
  await p.waitForSelector(`${SHEET('event')} [data-my-shell=send-swap]`);
  await p.keyboard.press('Escape');
  await p.click('#my-person-2');
  await p.waitForFunction((app) => document.querySelector(app + ' [data-my-shell=name]')?.textContent === 'Sam Ortiz', APP);
  check((await p.getAttribute('#my-person-2', 'aria-pressed')) === 'true', 'the switcher does not show who');
  const seen = {};
  for (const cls of [[], ['dark'], ['preset-calm'], ['preset-calm', 'dark']]) {
    await p.evaluate((cls) => { document.documentElement.classList.remove('dark', 'preset-calm'); for (const c of cls) document.documentElement.classList.add(c); }, cls);
    await frames(p);
    await still(p); // the colours' transitions end before they are read and shot
    seen[cls.join('+') || 'nova'] = await p.$eval(APP, (e) => ({ bg: getComputedStyle(e).backgroundColor, tab: getComputedStyle(e.querySelector('.bz-my-tab.active .bz-my-tab-icon')).backgroundColor }));
    await shot(p, 'theme-' + (cls.join('-') || 'nova'));
  }
  check(seen.nova.bg !== seen.dark.bg, `dark: the app's surface did not change (${seen.nova.bg})`);
  check(seen.nova.tab !== seen['preset-calm'].tab, 'calm: the active tab did not change colour');
  check(seen['preset-calm'].bg !== seen['preset-calm+dark'].bg, 'calm dark: the surface is calm light\'s');
  await p.evaluate(() => document.documentElement.classList.remove('dark', 'preset-calm'));
  await context.close();
});

// ---- phones, by real touch ------------------------------------------------------------------------------------------------

for (const device of PHONES) {
  const tag = device.split(' ')[0].toLowerCase();
  const phone = async () => {
    const context = await browser.newContext({ ...devices[device], reducedMotion: 'reduce' });
    const p = await context.newPage();
    watch(p);
    return { context, p, t: await touchOn(context, p) };
  };
  // The app right under the site's sticky header (57 px), as a phone shows it.
  const toApp = (p) => p.$eval('#my-phone', (e) => window.scrollTo({ top: e.getBoundingClientRect().top + scrollY - 57, behavior: 'instant' }));
  const noSideways = async (p, when) => {
    const side = await sideways(p);
    check(side.over <= 0, `${device}, ${when}: the page scrolls sideways ${side.over}px: ${side.who}`);
  };
  const small = (p, scope) => p.$$eval(`${scope} button, ${scope} input, ${scope} select, ${scope} textarea, ${scope} [role=slider]`, (els) => els
    .filter((e) => e.offsetParent !== null && e.getBoundingClientRect().width > 0 && getComputedStyle(e).pointerEvents !== 'none' && getComputedStyle(e).opacity !== '0' && !e.closest('.my-strip, .my-month-grid, .my-grid'))
    .filter((e) => {
      const r = e.getBoundingClientRect();
      const after = getComputedStyle(e, '::after');
      const hit = after.content !== 'none' && after.position === 'absolute' ? Math.min(parseFloat(after.height) || 0, parseFloat(after.width) || 0) : 0;
      return Math.max(r.height, hit) < 43.5 && e.getAttribute('role') !== 'slider';
    })
    .map((e) => `${e.dataset.myShell ?? e.dataset.myShellTab ?? e.dataset.myAction ?? e.className.toString().slice(0, 20)} ${Math.round(e.getBoundingClientRect().height)}px`));

  await step(`${device}: the app fills the screen; tabs by tap; 44 px targets; pull to refresh`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    await toApp(p);
    await still(p);
    const r = await p.$eval('#my-phone', (e) => { const b = e.getBoundingClientRect(); return { w: b.width, h: b.height, iw: innerWidth, ih: innerHeight }; });
    check(Math.abs(r.w - r.iw) <= 1 && r.h >= r.ih - 80, `${device}: the app is ${r.w}x${r.h} on a ${r.iw}x${r.ih} screen`);
    const s = await small(p, APP);
    check(s.length === 0, `${device}: touch targets under 44 px: ${s.slice(0, 6).join(', ')}`);
    await noSideways(p, 'today');
    await shot(p, `${tag}-today`);
    for (const tab of ['week', 'month', 'requests', 'today']) {
      await t.tapOn(`${APP} [data-my-shell-tab=${tab}]`);
      await p.waitForFunction(([app, tab]) => document.querySelector(app).dataset.tab === tab, [APP, tab]);
      await noSideways(p, tab);
      if (tab === 'week') await shot(p, `${tag}-week`);
    }
    // Pull to refresh: a drag down from the top of the page (the taps scrolled each tab to the middle of the screen).
    await toApp(p);
    await still(p);
    const at = await p.$eval(`${APP} .my-page`, (e) => { e.scrollTop = 0; const r = e.getBoundingClientRect(); return { x: Math.round(r.left + r.width / 2), y: Math.round(r.top + 30) }; });
    await t.swipe(at, { x: at.x, y: at.y + 160 }, 16);
    await p.waitForSelector('[data-bz-toast]:has-text("Up to date")');
    await context.close();
  });

  await step(`${device}: an event by tap: Start, Done; the note above the keyboard`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    await toApp(p);
    const e = await notDone(p);
    await t.tapOn(`${APP} .my-item[data-id="${e.id}"]`);
    await p.waitForSelector(SHEET('event'));
    await still(p);
    const s = await small(p, SHEET('event'));
    check(s.length === 0, `${device}: touch targets under 44 px in the sheet: ${s.slice(0, 6).join(', ')}`);
    await shot(p, `${tag}-event`);
    await t.tapOn(`${SHEET('event')} [data-my-shell=start]`);
    await p.waitForFunction((s) => document.querySelector(s + ' [data-my-shell=percent]').textContent.trim() !== '0%', SHEET('event'));
    await t.tapOn(`${SHEET('event')} [data-my-shell=done]`);
    await p.waitForFunction((s) => document.querySelector(s + ' [data-my-shell=percent]').textContent.trim() === '100%', SHEET('event'));
    await t.tapOn(`${SHEET('event')} [data-my-shell=note]`);
    await p.waitForFunction(() => document.activeElement?.dataset.myShell === 'note');
    const size = p.viewportSize();
    await p.setViewportSize({ width: size.width, height: Math.round(size.height * 0.55) });
    await p.waitForFunction((h) => Math.abs((window.visualViewport?.height ?? innerHeight) - h) < 2, Math.round(size.height * 0.55));
    await frames(p);
    await still(p);
    await p.keyboard.type('Running late');
    check(await inView(p, `${SHEET('event')} [data-my-shell=note]`), `${device}: the note is under the keyboard`);
    await p.$eval(`${SHEET('event')} [data-my-shell=save-note]`, (b) => b.scrollIntoView({ block: 'nearest' }));
    check(await inView(p, `${SHEET('event')} [data-my-shell=save-note]`), `${device}: Save is under the keyboard`);
    await t.tapOn(`${SHEET('event')} [data-my-shell=save-note]`);
    await p.waitForSelector('[data-bz-toast]:has-text("Note saved")');
    await noSideways(p, 'keyboard up');
    await shot(p, `${tag}-keyboard`);
    await p.setViewportSize(size);
    await t.tapOn(`${SHEET('event')} [data-my-shell=close]`);
    await p.waitForSelector(SHEET('event'), { state: 'detached' });
    await context.close();
  });

  await step(`${device}: weeks swiped on the strip; time off by touch`, async () => {
    const { context, p, t } = await phone();
    await open(p, '?tab=week');
    await toApp(p);
    await p.waitForSelector(`${APP} .my-strip`);
    const title0 = await p.textContent(`${APP} .my-nav-title`);
    const s = await t.at(`${APP} .my-strip`);
    await t.swipe({ x: s.x + 110, y: s.y }, { x: s.x - 110, y: s.y });
    await p.waitForFunction(([app, t0]) => document.querySelector(app + ' .my-nav-title').textContent !== t0, [APP, title0]);
    await noSideways(p, 'swiped');
    // The quick swipe leaves a fling behind; a tap while it runs only stops it (as on a phone), so the finger lifts a moment.
    await p.waitForTimeout(600);
    await t.tapOn(`${APP} [data-my-shell-tab=requests]`);
    await t.tapOn(`${APP} [data-my-shell=ask-time-off]`);
    await p.waitForSelector(SHEET('time-off'));
    await still(p);
    const sm = await small(p, SHEET('time-off'));
    check(sm.length === 0, `${device}: touch targets under 44 px in time off: ${sm.slice(0, 6).join(', ')}`);
    await t.tapOn(`${SHEET('time-off')} [data-my-shell=send-off]`);
    await p.waitForSelector(`${APP} [data-my-request][data-kind=time-off][data-state=pending]`);
    await noSideways(p, 'requests');
    await shot(p, `${tag}-requests`);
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
    await p.$eval('#my-phone', (e) => window.scrollTo({ top: e.getBoundingClientRect().top + scrollY - 57, behavior: 'instant' }));
    await p.waitForFunction(([app, l]) => document.querySelector(app)?.getAttribute('lang')?.startsWith(l), [APP, lang]);
    const clip = async (when) => {
      const clipped = await p.$$eval(`${APP} .bz-my-tab-text, ${APP} .bz-my-name, ${APP} .bz-my-date, ${APP} button, ${APP} .bz-my-label, ${APP} .bz-my-sheet-title, ${APP} .bz-my-request p`, (els) => els
        .filter((e) => e.offsetParent !== null && e.textContent.trim() && !e.closest('.my-strip, .my-month-grid, .my-grid'))
        .filter((e) => { const r = e.getBoundingClientRect(); return e.scrollWidth > e.clientWidth + 1 || r.left < -0.5 || r.right > innerWidth + 0.5; })
        .map((e) => `${e.dataset.myShell ?? e.dataset.myShellTab ?? e.className.toString().slice(0, 20)} "${e.textContent.trim().slice(0, 30)}" ${e.scrollWidth}>${e.clientWidth}`));
      check(clipped.length === 0, `${lang}, ${when}: clipped at 360 px: ${clipped.slice(0, 6).join('; ')}`);
      const side = await sideways(p);
      check(side.over <= 0, `${lang}, ${when}: the page scrolls sideways ${side.over}px at 360: ${side.who}`);
    };
    await clip('today');
    await shot(p, `360-${lang}-today`);
    const word = (await p.textContent(`${APP} [data-my-shell-tab=requests]`)).trim();
    check(!/^Requests/.test(word), `${lang}: Requests is not translated`);
    await p.click(`${APP} .my-item >> nth=0`);
    await p.waitForSelector(SHEET('event'));
    await still(p);
    await clip('event');
    await shot(p, `360-${lang}-event`);
    if (lang === 'ar') {
      check(await p.$eval(APP, (e) => getComputedStyle(e).direction) === 'rtl', 'ar: the app is not right to left');
      const [a, b] = await p.$$eval(`${APP} [data-my-shell-tab]`, (t) => t.slice(0, 2).map((e) => e.getBoundingClientRect().left));
      check(b < a, `ar: the tabs run left to right (${Math.round(a)}, ${Math.round(b)})`);
      const [close, title] = await Promise.all([`${SHEET('event')} [data-my-shell=close]`, `${SHEET('event')} .bz-my-sheet-title`].map((s) => p.$eval(s, (e) => e.getBoundingClientRect().left)));
      check(close < title, 'ar: Close is not at the left of the sheet');
    }
    await context.close();
  });
}

check(errors.length === 0, 'console errors:\n' + errors.slice(0, 8).join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? `scheduler-my: failed (${passed} steps passed)` : `scheduler-my: ok (${passed} steps)`);
