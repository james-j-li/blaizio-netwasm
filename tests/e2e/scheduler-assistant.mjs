// "Ask the schedule" (BlaizioNw.Scheduler.Assistant, BzSchedulerAssistant) on the website's /scheduler/assistant page, and its
// Ask button on /scheduler and /scheduler/calendar. On a wide screen: the panel opens by the Ask button and by Ctrl+/,
// closes by Escape and gives the focus back; a suggestion chip answers with an event list and a row selects its bar;
// "late tasks", "conflicts this week" and "free two hours for Ana and Ben this week" each render their card; "Show only
// these" filters the chart and clears; a move request shows the approval card and the ghosts, Reject clears them, Accept
// applies it with one Undo (the toast's); the scripted demo model shows its thinking, its tool calls and a summary;
// unreadable text answers with suggestions; the up arrow brings the last question back; the panel's width is dragged and
// remembered; dark and Nova Calm. On an iPhone 13 and a Pixel 7 by real touch: a bottom sheet, 44 px targets, a row tap
// selects the bar, the prompt stays above the keyboard, no sideways scroll (a failure names the element). At 360 px in
// German, Japanese and Arabic: no word clipped, the English-only note, Arabic mirrored. The clock is pinned.
// Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/scheduler-assistant.mjs artifacts/site [screenshots-dir]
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
const shot = async (page, name) => { if (shots) await page.screenshot({ path: join(shots, `scheduler-assistant-${name}.png`) }); };
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
const step = async (name, run) => {
  if (process.env.ONLY && !name.includes(process.env.ONLY)) return;
  const before = process.exitCode;
  try { await run(); if (process.exitCode === before) passed++; } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}${detail(e)} @${(e.stack.match(/scheduler-assistant.mjs:(\d+)/g) ?? []).join(',')}`); }
};

const DEMO = '#assist-demo';
const PANEL = '[data-scheduler=assistant-panel]';
const SIDE = `${DEMO} ${PANEL}`;
const SHEET = '[data-scheduler-sheet][data-scheduler=assistant-sheet]';
const INPUT = (scope) => `${scope} [data-scheduler=ask-input] textarea`;
const lastCard = (scope, kind) => `${scope} [data-scheduler=ask-card][data-kind=${kind}]`;
const frames = (p) => p.evaluate(() => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r))));
const visibleBars = (p) => p.$$eval(`${DEMO} .tl-viewport .bar`, (b) => b.filter((x) => getComputedStyle(x).display !== 'none' && getComputedStyle(x).visibility !== 'hidden' && x.getBoundingClientRect().width > 0).length);
const cards = (p, scope, kind) => p.$$eval(`${scope} [data-scheduler=ask-card]${kind ? `[data-kind=${kind}]` : ''}`, (c) => c.length);
// The panel is done answering: no message streaming, the prompt not busy.
const idle = (p, scope) => p.waitForFunction((s) => {
  const panel = document.querySelector(s);
  if (!panel) return false;
  return !panel.querySelector('[data-role=assistant][data-state=streaming], [data-role=assistant][data-state=pending]') && !panel.querySelector('[data-slot=prompt-input-stop]');
}, scope, { timeout: 10000 });
// Asks a question in the prompt (typed, then Enter) and waits for a new card of that kind.
const ask = async (p, scope, text, kind) => {
  const before = await cards(p, scope, kind);
  await p.fill(INPUT(scope), text);
  await p.press(INPUT(scope), 'Enter');
  await p.waitForFunction(([s, k, n]) => document.querySelectorAll(`${s} [data-scheduler=ask-card][data-kind=${k}]`).length > n, [scope, kind, before], { timeout: 10000 });
  await idle(p, scope);
};
// The timeline at rest: its scroll stopped (the page scrolls it to this week once it is drawn).
const settled = (p) => p.waitForFunction(() => {
  const v = document.querySelector('#assist-demo .tl-viewport');
  const at = v.scrollLeft + ':' + v.scrollTop, was = window.__tlAt;
  window.__tlAt = at;
  window.__tlStill = at === was ? (window.__tlStill ?? 0) + 1 : 0;
  return window.__tlStill >= 3;
}, null, { polling: 100 });
const open = async (p, query = '') => {
  await p.goto(base + '/scheduler/assistant' + query);
  await p.waitForSelector(`${DEMO} .bar:has-text("Design review")`);
  await p.waitForSelector('#assist-toolbar [data-scheduler=ask]');
  await p.$eval(DEMO, (e) => window.scrollTo({ top: e.getBoundingClientRect().top + scrollY - 120, behavior: 'instant' }));
  await settled(p);
  await still(p);
};
const wide = async () => {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const p = await context.newPage();
  watch(p);
  return { context, p };
};

// ---- a wide screen -----------------------------------------------------------------------------------------------------

await step('desktop: open by the Ask button and by Ctrl+/; Escape closes and gives the focus back', async () => {
  const { context, p } = await wide();
  await open(p, '?open=0');
  check(!(await p.$(SIDE)), 'the panel is open with ?open=0');
  check((await p.getAttribute('#assist-toolbar [data-scheduler=ask]', 'aria-expanded')) === 'false', 'Ask is not aria-expanded=false');
  await p.click('#assist-toolbar [data-scheduler=ask]');
  await p.waitForSelector(SIDE);
  await p.waitForFunction(() => document.activeElement?.closest('[data-scheduler=ask-input]'));
  check((await p.getAttribute('#assist-toolbar [data-scheduler=ask]', 'aria-expanded')) === 'true', 'Ask is not aria-expanded=true');
  const m = await p.evaluate(([side, demo]) => {
    const panel = document.querySelector(side).getBoundingClientRect(), box = document.querySelector(demo).getBoundingClientRect();
    const tl = document.querySelector(demo + ' .tl-viewport').getBoundingClientRect();
    return { w: panel.width, right: Math.abs(panel.right - box.right), tlRight: tl.right, left: panel.left, label: document.querySelector(side).getAttribute('aria-labelledby') };
  }, [SIDE, DEMO]);
  check(m.w >= 320 && m.w <= 640, `the panel is ${m.w}px wide`);
  check(m.right < 2, 'the panel is not at the right of the chart');
  check(m.tlRight <= m.left + 1, `the timeline runs under the panel (${m.tlRight} > ${m.left})`);
  check(!!m.label && !!(await p.$('#' + m.label)), 'the panel is not labelled by its title');
  check(await p.$eval(`${SIDE} [data-scheduler=ask-welcome]`, (e) => e.textContent.length > 20), 'no welcome text');
  check(await p.$$eval(`${SIDE} [data-scheduler=ask-chips] [data-scheduler=ask-chip]`, (c) => c.length >= 5), 'fewer than five suggestion chips');
  check(/QuickAsk|rules|AI/i.test(await p.textContent(`${SIDE} [data-scheduler=ask-footer]`)), 'the footer does not say it reads by rules');
  await shot(p, 'desktop-open');
  await p.keyboard.press('Escape');
  await p.waitForSelector(SIDE, { state: 'detached' });
  await p.waitForFunction(() => document.activeElement?.dataset.scheduler === 'ask');
  // The shortcut, from the page (not from a field).
  await p.click('h1');
  await p.keyboard.press('Control+/');
  await p.waitForSelector(SIDE);
  await p.waitForFunction(() => document.activeElement?.closest('[data-scheduler=ask-input]'));
  await p.keyboard.press('Control+/');
  await p.waitForSelector(SIDE, { state: 'detached' });
  await context.close();
});

await step('desktop: a chip answers with an event list; a row selects and reveals its bar; Select all; the live region speaks', async () => {
  const { context, p } = await wide();
  await open(p);
  await p.waitForSelector(SIDE);
  const chip = await p.$$eval(`${SIDE} [data-scheduler=ask-chips] [data-scheduler=ask-chip]`, (c) => c.findIndex((x) => /^What is .+ doing/.test(x.textContent.trim())));
  check(chip >= 0, 'no "What is … doing" chip');
  await p.click(`${SIDE} [data-scheduler=ask-chips] [data-scheduler=ask-chip] >> nth=${chip}`);
  await p.waitForSelector(lastCard(SIDE, 'events'));
  await idle(p, SIDE);
  const rows = await p.$$eval(`${SIDE} [data-kind=events] [data-scheduler=ask-row]`, (r) => r.map((x) => ({ id: x.dataset.id, text: x.textContent })));
  check(rows.length >= 2, `the event list has ${rows.length} rows`);
  check(rows.every((r) => /\d/.test(r.text)), 'a row has no time');
  check((await p.textContent(`${SIDE} [data-scheduler=ask-live]`)).trim().length > 0, 'the live region says nothing');
  // The user's question is in the transcript, the chips move under it.
  check(await p.$(`${SIDE} [data-role=user]`) !== null, 'the question is not in the transcript');
  check(await p.$(`${SIDE} [data-scheduler=ask-chips-row]`) !== null, 'no chip row above the prompt');
  await p.click(`${SIDE} [data-kind=events] [data-scheduler=ask-row] >> nth=1`);
  await p.waitForSelector(`${DEMO} .bar.selected[data-id="${rows[1].id}"]`);
  check((await p.getAttribute(`${SIDE} [data-kind=events] [data-scheduler=ask-row] >> nth=1`, 'aria-pressed')) === 'true', 'the row is not pressed');
  await still(p);
  const seen = await p.$eval(`${DEMO} .bar.selected`, (b) => {
    const r = b.getBoundingClientRect(), v = b.closest('.tl-viewport').getBoundingClientRect();
    return r.right > v.left && r.left < v.right && r.bottom > v.top && r.top < v.bottom;
  });
  check(seen, 'the selected bar is not scrolled into view');
  await p.click(`${SIDE} [data-kind=events] [data-scheduler=ask-select-all]`);
  await p.waitForFunction((n) => document.querySelectorAll('#assist-demo .bar.selected').length === n, rows.length);
  await shot(p, 'desktop-events');
  await context.close();
});

await step('desktop: "late tasks", "conflicts this week" and "free two hours for Ana and Ben this week" render their cards', async () => {
  const { context, p } = await wide();
  await open(p);
  await p.waitForSelector(SIDE);
  await ask(p, SIDE, 'late tasks', 'events');
  const late = await p.$$eval(`${SIDE} [data-kind=events] [data-scheduler=ask-row]`, (r) => r.length);
  check(late >= 1, 'no late task listed');
  await ask(p, SIDE, 'conflicts this week', 'conflicts');
  const groups = await p.$$eval(`${SIDE} [data-kind=conflicts] [data-scheduler=ask-conflict-group]`, (g) => g.map((x) => x.querySelectorAll('[data-scheduler=ask-conflict]').length));
  check(groups.length >= 1 && groups.reduce((a, b) => a + b, 0) >= 2, `conflicts: ${JSON.stringify(groups)}`);
  check(await p.$(`${SIDE} [data-kind=conflicts] [data-scheduler=ask-conflict-fix]`) !== null, 'no "Propose a fix"');
  // Show: its events selected.
  await p.click(`${SIDE} [data-kind=conflicts] [data-scheduler=ask-conflict-show] >> nth=0`);
  await p.waitForFunction(() => document.querySelectorAll('#assist-demo .bar.selected').length >= 2);
  await shot(p, 'desktop-conflicts');
  await ask(p, SIDE, 'free two hours for Ana and Ben this week', 'free');
  const slots = await p.$$eval(`${SIDE} [data-kind=free] [data-scheduler=ask-slot]`, (s) => s.map((x) => x.textContent));
  check(slots.length >= 1 && slots.every((s) => /\d/.test(s)), `free slots: ${slots.length}`);
  await ask(p, SIDE, 'who is overloaded this month', 'load');
  const load = await p.$$eval(`${SIDE} [data-kind=load] [data-scheduler=ask-load-row]`, (r) => r.map((x) => ({ over: x.dataset.over, bar: !!x.querySelector('[role=progressbar], [data-slot=progress]') })));
  check(load.length >= 2 && load.every((l) => l.bar), `load rows: ${JSON.stringify(load)}`);
  await shot(p, 'desktop-free-load');
  // The up arrow in the empty prompt brings back the last question.
  await p.fill(INPUT(SIDE), '');
  await p.press(INPUT(SIDE), 'ArrowUp');
  check((await p.inputValue(INPUT(SIDE))) === 'who is overloaded this month', `ArrowUp gave "${await p.inputValue(INPUT(SIDE))}"`);
  await p.press(INPUT(SIDE), 'ArrowUp');
  check((await p.inputValue(INPUT(SIDE))) === 'free two hours for Ana and Ben this week', 'a second ArrowUp does not go further back');
  await p.fill(INPUT(SIDE), '');
  // Clear: the welcome again.
  await p.click(`${SIDE} [data-scheduler=ask-clear]`);
  await p.waitForSelector(`${SIDE} [data-scheduler=ask-welcome]`);
  await context.close();
});

await step('desktop: "Show only these" filters the chart; the chip under the toolbar clears it', async () => {
  const { context, p } = await wide();
  await open(p);
  await p.waitForSelector(SIDE);
  const all = await visibleBars(p);
  await ask(p, SIDE, 'late tasks', 'events');
  const n = await p.$$eval(`${SIDE} [data-kind=events] [data-scheduler=ask-row]`, (r) => r.length);
  await p.click(`${SIDE} [data-kind=events] [data-scheduler=ask-show-only]`);
  await p.waitForSelector(`[data-scheduler=ask-filter-strip]:not([hidden])`);
  await p.waitForFunction(([n]) => {
    const b = [...document.querySelectorAll('#assist-demo .tl-viewport .bar')].filter((x) => getComputedStyle(x).display !== 'none' && x.getBoundingClientRect().width > 0 && getComputedStyle(x).opacity > 0.5);
    return b.length <= n;
  }, [n]).catch(() => {});
  const only = await p.$$eval(`${DEMO} .tl-viewport .bar`, (b) => b.filter((x) => getComputedStyle(x).display !== 'none' && x.getBoundingClientRect().width > 0 && getComputedStyle(x).opacity > 0.5).length);
  check(only <= n && only < all, `Show only these: ${only} bars of ${all} still show (${n} listed)`);
  check(/\d/.test(await p.textContent(`[data-scheduler=ask-filter-strip]`)), 'the filter chip does not count');
  await shot(p, 'desktop-show-only');
  await p.click(`[data-scheduler=ask-filter-strip] [data-scheduler=ask-show-all]`);
  await p.waitForSelector(`[data-scheduler=ask-filter-strip][hidden]`, { state: 'attached' });
  await p.waitForFunction((all) => [...document.querySelectorAll('#assist-demo .tl-viewport .bar')].filter((x) => getComputedStyle(x).display !== 'none' && x.getBoundingClientRect().width > 0 && getComputedStyle(x).opacity > 0.5).length >= all, all);
  await context.close();
});

// A move of an event on screen, to a day still on screen (QuickAsk reads "Move <event> to <day> <time>").
const MOVE = { text: 'Move Design review to Thursday 10:00', name: 'Design review' };
// A bar's place on the chart itself (its scroll left out: a preview may bring its ghosts into view).
const barBox = (p, name) => p.$$eval(`${DEMO} .tl-viewport .bar`, (b, n) => {
  const x = b.find((e) => e.textContent.includes(n) && !e.classList.contains('asst-ghost'));
  if (!x) return null;
  const r = x.getBoundingClientRect(), v = x.closest('.tl-viewport');
  const o = v.getBoundingClientRect();
  return { id: x.dataset.id, left: Math.round(r.left - o.left + v.scrollLeft), top: Math.round(r.top - o.top + v.scrollTop) };
}, name);
const moved = (p, name, before) => p.waitForFunction(([n, l, t]) => {
  const x = [...document.querySelectorAll('#assist-demo .tl-viewport .bar')].find((e) => e.textContent.includes(n) && !e.classList.contains('asst-ghost'));
  if (!x) return false;
  const r = x.getBoundingClientRect(), v = x.closest('.tl-viewport'), o = v.getBoundingClientRect();
  return Math.abs(Math.round(r.left - o.left + v.scrollLeft) - l) > 1 || Math.abs(Math.round(r.top - o.top + v.scrollTop) - t) > 1;
}, [name, before.left, before.top]);
const back = (p, name, before) => p.waitForFunction(([n, l, t]) => {
  const x = [...document.querySelectorAll('#assist-demo .tl-viewport .bar')].find((e) => e.textContent.includes(n) && !e.classList.contains('asst-ghost'));
  if (!x) return false;
  const r = x.getBoundingClientRect(), v = x.closest('.tl-viewport'), o = v.getBoundingClientRect();
  return Math.abs(Math.round(r.left - o.left + v.scrollLeft) - l) <= 1 && Math.abs(Math.round(r.top - o.top + v.scrollTop) - t) <= 1;
}, [name, before.left, before.top]);

await step('desktop: a move shows the approval card and the ghosts; Reject clears them; Accept applies it with one Undo', async () => {
  const { context, p } = await wide();
  await open(p);
  await p.waitForSelector(SIDE);
  const { text, name } = MOVE;
  check(await p.$$eval(`${SIDE} [data-scheduler=ask-chip]`, (c) => c.some((x) => /^Move .+ to .+ 10:00$/.test(x.textContent.trim()))), 'no "Move … to … 10:00" chip');
  const before = await barBox(p, name);
  check(!!before, `no bar named ${name}`);
  const undo0 = await p.getAttribute('#assist-undo', 'aria-label').catch(() => null);
  await ask(p, SIDE, text, 'proposal');
  await p.waitForSelector(`${SIDE} [data-kind=proposal] [data-scheduler=ask-approval]`);
  await p.waitForSelector(`${DEMO} .asst-ghost`);
  check((await p.$$eval(`${SIDE} [data-kind=proposal] [data-scheduler=ask-change]`, (c) => c.length)) >= 1, 'the proposal lists no change');
  const ba = await p.$eval(`${SIDE} [data-kind=proposal] [data-scheduler=ask-change]`, (c) => [c.querySelector('.bz-assist-before')?.textContent ?? '', c.querySelector('.bz-assist-after')?.textContent ?? '']);
  check(/\d/.test(ba[0]) && /\d/.test(ba[1]) && ba[0] !== ba[1], `the change has no before and after (${ba.join(' / ')})`);
  await shot(p, 'desktop-proposal');
  // Reject: the ghosts go, nothing moved.
  await p.click(`${SIDE} [data-kind=proposal] [data-scheduler=ask-approval] [data-slot=approval-reject]`);
  await p.waitForSelector(`${DEMO} .asst-ghost`, { state: 'detached' });
  await p.waitForSelector(`${SIDE} [data-kind=proposal] [data-slot=approval-approve]`, { state: 'detached' });
  const still1 = await barBox(p, name);
  check(still1.left === before.left && still1.top === before.top, 'Reject moved the bar');
  // Again, and Accept.
  await ask(p, SIDE, text, 'proposal');
  await p.waitForSelector(`${DEMO} .asst-ghost`);
  await p.click(`${SIDE} [data-kind=proposal] [data-scheduler=ask-approval] [data-slot=approval-approve] >> nth=-1`);
  await p.waitForSelector(`${DEMO} .asst-ghost`, { state: 'detached' });
  await moved(p, name, before);
  const toast = await p.waitForSelector('[data-bz-toast]:has([data-action])');
  check(/Undo/.test(await toast.textContent()), 'the toast offers no Undo');
  const undo1 = await p.getAttribute('#assist-undo', 'aria-label');
  check(undo1 !== undo0, 'Accept made no undo step');
  await shot(p, 'desktop-accepted');
  await p.click('[data-bz-toast] [data-action]');
  await back(p, name, before);
  const undo2 = await p.getAttribute('#assist-undo', 'aria-label');
  check(undo2 === undo0, `one Undo did not take it all back (${undo0} / ${undo2})`);
  await context.close();
});

await step('desktop: a conflict\'s "Propose a fix" asks for approval; a free slot\'s "Use this slot" with a selected event', async () => {
  const { context, p } = await wide();
  await open(p);
  await p.waitForSelector(SIDE);
  await ask(p, SIDE, 'conflicts this week', 'conflicts');
  const n = await cards(p, SIDE, 'proposal');
  await p.click(`${SIDE} [data-kind=conflicts] [data-scheduler=ask-conflict-fix] >> nth=0`);
  await p.waitForFunction(([s, n]) => document.querySelectorAll(`${s} [data-scheduler=ask-card][data-kind=proposal], ${s} [data-scheduler=ask-card][data-kind=error]`).length > n, [SIDE, n]);
  await idle(p, SIDE);
  const kind = await p.$eval(`${SIDE} [data-scheduler=ask-card]:last-of-type, ${SIDE} [data-scheduler=ask-card] >> nth=-1`, (c) => c.dataset.kind).catch(async () => p.$$eval(`${SIDE} [data-scheduler=ask-card]`, (c) => c.at(-1).dataset.kind));
  check(kind === 'proposal', `Propose a fix answered with ${kind}`);
  await p.click(`${SIDE} [data-kind=proposal] [data-scheduler=ask-approval] [data-slot=approval-reject] >> nth=-1`);
  await p.waitForSelector(`${DEMO} .asst-ghost`, { state: 'detached' });
  // Use this slot: with an event selected, it proposes moving it there.
  const bar = await p.$eval(`${DEMO} .tl-viewport .bar:not(.milestone)`, (b) => b.dataset.id);
  await p.click(`${DEMO} .tl-viewport .bar[data-id="${bar}"]`);
  await p.waitForSelector(`${DEMO} .bar.selected[data-id="${bar}"]`);
  await ask(p, SIDE, 'free two hours for Ana and Ben this week', 'free');
  const use = await p.$(`${SIDE} [data-kind=free] [data-scheduler=ask-use-slot]`);
  check(!!use, 'no "Use this slot" with an event selected');
  if (use) {
    const m = await cards(p, SIDE, 'proposal');
    await use.click();
    await p.waitForFunction(([s, n]) => document.querySelectorAll(`${s} [data-scheduler=ask-card][data-kind=proposal]`).length > n, [SIDE, m]);
    await p.waitForSelector(`${DEMO} .asst-ghost`);
    await p.click(`${SIDE} [data-kind=proposal] [data-scheduler=ask-approval] [data-slot=approval-reject] >> nth=-1`);
    await p.waitForSelector(`${DEMO} .asst-ghost`, { state: 'detached' });
  }
  await context.close();
});

await step('desktop: unreadable text answers with suggestions; a suggestion asks it', async () => {
  const { context, p } = await wide();
  await open(p);
  await p.waitForSelector(SIDE);
  await ask(p, SIDE, 'blorp zizzle quux', 'suggestions');
  const chips = await p.$$eval(`${SIDE} [data-kind=suggestions] [data-scheduler=ask-chip]`, (c) => c.length);
  check(chips >= 3, `only ${chips} suggestions`);
  const n = await cards(p, SIDE);
  await p.click(`${SIDE} [data-kind=suggestions] [data-scheduler=ask-chip] >> nth=0`);
  await p.waitForFunction(([s, n]) => document.querySelectorAll(`${s} [data-scheduler=ask-card]`).length > n, [SIDE, n]);
  await shot(p, 'desktop-suggestions');
  await context.close();
});

await step('desktop: the scripted demo model shows its thinking, its tool calls and a summary', async () => {
  const { context, p } = await wide();
  await open(p, '?model=demo');
  await p.waitForSelector(SIDE);
  check(/script/i.test(await p.textContent(`${SIDE} [data-scheduler=ask-footer]`)), 'the footer does not say it is a script');
  check(/script/i.test(await p.textContent('#assist-settings')), 'the switch does not say it is a script');
  await p.fill(INPUT(SIDE), 'What needs my attention this week?');
  await p.press(INPUT(SIDE), 'Enter');
  // While it runs: the thinking line.
  await p.waitForSelector(`${SIDE} [data-scheduler=ask-reasoning], ${SIDE} [data-scheduler=ask-thinking]`);
  await idle(p, SIDE);
  await p.waitForFunction((s) => document.querySelectorAll(`${s} [data-scheduler=ask-tool]`).length >= 2, SIDE);
  const tools = await p.$$eval(`${SIDE} [data-scheduler=ask-tool]`, (t) => t.map((x) => x.textContent));
  check(tools.length >= 2 && tools.length <= 3, `${tools.length} tool calls`);
  check(tools.some((t) => /list_conflicts|conflict/i.test(t)), 'no conflicts tool call');
  const summary = await p.$$eval(`${SIDE} [data-role=assistant] [data-scheduler=ask-text]`, (t) => t.map((x) => x.textContent.trim()).filter(Boolean));
  check(summary.length >= 1 && summary.at(-1).length > 30, 'no summary');
  check(await cards(p, SIDE) >= 2, 'the model\'s tool results are not cards');
  // A collapsed tool call opens to its arguments and result.
  await shot(p, 'desktop-model');
  // Its proposal waits for a person: an approval card and ghosts.
  if (await p.$(`${SIDE} [data-kind=proposal] [data-scheduler=ask-approval]`)) {
    await p.waitForSelector(`${DEMO} .asst-ghost`);
    await p.click(`${SIDE} [data-kind=proposal] [data-scheduler=ask-approval] [data-slot=approval-reject] >> nth=-1`);
    await p.waitForSelector(`${DEMO} .asst-ghost`, { state: 'detached' });
  }
  // Switched off: QuickAsk again.
  await p.click('#assist-demo-model');
  await p.waitForFunction((s) => !/script/i.test(document.querySelector(`${s} [data-scheduler=ask-footer]`)?.textContent ?? 'script'), SIDE);
  await context.close();
});

await step('desktop: the panel\'s width drags, by keys too, and is remembered', async () => {
  const { context, p } = await wide();
  await open(p);
  await p.waitForSelector(SIDE);
  const w0 = await p.$eval(SIDE, (e) => e.getBoundingClientRect().width);
  const h = await p.$eval(`${SIDE} [data-scheduler=ask-resize]`, (e) => { const r = e.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; });
  await p.mouse.move(h.x, h.y);
  await p.mouse.down();
  for (let i = 1; i <= 8; i++) await p.mouse.move(h.x - i * 10, h.y);
  await p.mouse.up();
  await p.waitForFunction(([s, w]) => document.querySelector(s).getBoundingClientRect().width > w + 60, [SIDE, w0]);
  const w1 = await p.$eval(SIDE, (e) => e.getBoundingClientRect().width);
  await p.focus(`${SIDE} [data-scheduler=ask-resize]`);
  await p.keyboard.press('ArrowRight');
  await p.waitForFunction(([s, w]) => document.querySelector(s).getBoundingClientRect().width < w - 4, [SIDE, w1]);
  const w2 = Math.round(await p.$eval(SIDE, (e) => e.getBoundingClientRect().width));
  check(Number(await p.getAttribute(`${SIDE} [data-scheduler=ask-resize]`, 'aria-valuenow')) === w2, 'aria-valuenow does not follow the width');
  await open(p);
  await p.waitForSelector(SIDE);
  const w3 = Math.round(await p.$eval(SIDE, (e) => e.getBoundingClientRect().width));
  check(Math.abs(w3 - w2) <= 1, `the width is not remembered (${w2} then ${w3})`);
  await context.close();
});

await step('desktop: dark and Nova Calm restyle the panel and the proposal colour', async () => {
  const { context, p } = await wide();
  await open(p);
  await p.waitForSelector(SIDE);
  const seen = {};
  for (const cls of [[], ['dark'], ['preset-calm'], ['preset-calm', 'dark']]) {
    await p.evaluate((cls) => { document.documentElement.classList.remove('dark', 'preset-calm'); for (const c of cls) document.documentElement.classList.add(c); }, cls);
    await frames(p);
    await still(p); // the colours' transitions end before they are read and shot
    seen[cls.join('+') || 'nova'] = await p.$eval(SIDE, (e) => ({ bg: getComputedStyle(e).backgroundColor, proposal: getComputedStyle(e).getPropertyValue('--tl-proposal').trim(), chip: getComputedStyle(e.querySelector('[data-scheduler=ask-chip]')).borderRadius }));
    await shot(p, 'theme-' + (cls.join('-') || 'nova'));
  }
  check(seen.nova.bg !== seen.dark.bg, `dark: the panel's surface did not change (${seen.nova.bg})`);
  check(!!seen.nova.proposal, 'no --tl-proposal on the panel');
  check(seen.nova.proposal !== seen.dark.proposal, 'dark: --tl-proposal did not change');
  check(seen.nova.proposal !== seen['preset-calm'].proposal, 'calm: --tl-proposal did not change');
  check(seen['preset-calm'].proposal !== seen['preset-calm+dark'].proposal, 'calm dark: --tl-proposal is calm light\'s');
  await p.evaluate(() => document.documentElement.classList.remove('dark', 'preset-calm'));
  await context.close();
});

await step('desktop: /scheduler and /scheduler/calendar have Ask; it answers there', async () => {
  const { context, p } = await wide();
  await p.goto(base + '/scheduler?group=0');
  // The app's timeline, not the prerendered one: its bars are in the HTML before the app starts (InitialViewport), and
  // the viewport loses data-initial once the page has measured it.
  await p.waitForSelector('#scheduler-demo .tl-viewport:not([data-initial]) .bar');
  await p.click('#scheduler-toolbar [data-scheduler=ask]');
  await p.waitForSelector(`#scheduler-demo ${PANEL}`);
  await p.click(`#scheduler-demo ${PANEL} [data-scheduler=ask-chip] >> nth=0`);
  await p.waitForSelector(`#scheduler-demo ${PANEL} [data-scheduler=ask-card]`);
  await idle(p, `#scheduler-demo ${PANEL}`);
  await shot(p, 'scheduler-page');
  await p.goto(base + '/scheduler/calendar');
  await p.waitForSelector('#calendar-ask [data-scheduler=ask]');
  await p.click('#calendar-ask [data-scheduler=ask]');
  await p.waitForSelector(PANEL);
  await p.click(`${PANEL} [data-scheduler=ask-chip] >> nth=0`);
  await p.waitForSelector(`${PANEL} [data-scheduler=ask-card]`);
  await idle(p, PANEL);
  const side = await sideways(p);
  check(side.over <= 0, `calendar: the page scrolls sideways ${side.over}px: ${side.who}`);
  await shot(p, 'calendar-page');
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
  const sheetOpen = (p) => p.waitForSelector(`${SHEET}[data-state=open] ${PANEL}`).then(() => still(p));
  const noSideways = async (p, when) => {
    const side = await sideways(p);
    check(side.over <= 0, `${device}, ${when}: the page scrolls sideways ${side.over}px: ${side.who}`);
  };
  const small = (p) => p.$$eval(`${SHEET} button, ${SHEET} textarea`, (els) => els
    // Shown and pressable (a hidden "scroll to the end" button, faded out with no pointer events, is not a target).
    .filter((e) => e.offsetParent !== null && e.getBoundingClientRect().width > 0 && getComputedStyle(e).pointerEvents !== 'none' && getComputedStyle(e).opacity !== '0')
    .filter((e) => e.getBoundingClientRect().height < 43.5)
    .map((e) => `${e.dataset.scheduler ?? e.dataset.slot ?? e.tagName} "${e.textContent.trim().slice(0, 20)}" ${Math.round(e.getBoundingClientRect().height)}px`));

  await step(`${device}: Ask opens a bottom sheet; a chip answers; a row tap selects the bar; 44 px targets`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    check(!(await p.$(SIDE)), `${device}: the side panel shows on a phone`);
    await noSideways(p, 'page');
    await t.tapOn('#assist-toolbar [data-scheduler=ask]');
    await sheetOpen(p);
    const r = await p.$eval(`${SHEET} ${PANEL}`, (e) => { const b = e.getBoundingClientRect(); return { w: b.width, bottom: b.bottom }; });
    check(r.w >= (await p.evaluate(() => innerWidth)) - 40, `${device}: the sheet is ${r.w}px wide`);
    const s0 = await small(p);
    check(s0.length === 0, `${device}: touch targets under 44 px: ${s0.slice(0, 6).join(', ')}`);
    await shot(p, `${tag}-sheet`);
    await t.tapOn(`${SHEET} [data-scheduler=ask-chips] [data-scheduler=ask-chip]`);
    await p.waitForSelector(`${SHEET} [data-scheduler=ask-card]`);
    await idle(p, SHEET);
    await still(p);
    const kind = await p.$eval(`${SHEET} [data-scheduler=ask-card]`, (c) => c.dataset.kind);
    check(kind === 'events', `${device}: the first chip answered with ${kind}`);
    const s1 = await small(p);
    check(s1.length === 0, `${device}: touch targets under 44 px in the answer: ${s1.slice(0, 6).join(', ')}`);
    await noSideways(p, 'answer');
    await shot(p, `${tag}-answer`);
    const id = await p.$eval(`${SHEET} [data-scheduler=ask-row]`, (r) => r.dataset.id);
    await t.tapOn(`${SHEET} [data-scheduler=ask-row]`);
    await p.waitForSelector(`${DEMO} .bar.selected[data-id="${id}"]`, { state: 'attached' });
    await context.close();
  });

  await step(`${device}: the prompt stays above the keyboard; a typed question answers`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    await t.tapOn('#assist-toolbar [data-scheduler=ask]');
    await sheetOpen(p);
    await t.tapOn(INPUT(SHEET));
    await p.waitForFunction(() => document.activeElement?.tagName === 'TEXTAREA');
    const size = p.viewportSize();
    await p.setViewportSize({ width: size.width, height: Math.round(size.height * 0.55) });
    await p.waitForFunction((h) => Math.abs((window.visualViewport?.height ?? innerHeight) - h) < 2, Math.round(size.height * 0.55));
    await frames(p);
    await still(p);
    check(await inView(p, INPUT(SHEET)), `${device}: the prompt is under the keyboard`);
    check(await inView(p, `${SHEET} [data-slot=prompt-input-send]`), `${device}: Send is under the keyboard`);
    await p.keyboard.type('late tasks');
    await t.tapOn(`${SHEET} [data-slot=prompt-input-send]`);
    await p.waitForSelector(`${SHEET} [data-scheduler=ask-card][data-kind=events]`);
    await idle(p, SHEET);
    await still(p);
    check(await inView(p, INPUT(SHEET)), `${device}: the prompt is under the keyboard after an answer`);
    await noSideways(p, 'keyboard up');
    await shot(p, `${tag}-keyboard`);
    await p.setViewportSize(size);
    await context.close();
  });

  await step(`${device}: a move by touch: approval card, ghosts, Accept, the toast's Undo`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    await t.tapOn('#assist-toolbar [data-scheduler=ask]');
    await sheetOpen(p);
    const { text, name } = MOVE;
    const before = await barBox(p, name);
    check(!!before, `${device}: no bar named ${name}`);
    await t.tapOn(INPUT(SHEET));
    await p.keyboard.type(text);
    await t.tapOn(`${SHEET} [data-slot=prompt-input-send]`);
    await p.waitForSelector(`${SHEET} [data-kind=proposal] [data-scheduler=ask-approval]`);
    await idle(p, SHEET);
    await p.waitForSelector(`${DEMO} .asst-ghost`, { state: 'attached' });
    await still(p);
    const s = await small(p);
    check(s.length === 0, `${device}: touch targets under 44 px on the proposal: ${s.slice(0, 6).join(', ')}`);
    await noSideways(p, 'proposal');
    await shot(p, `${tag}-proposal`);
    await t.tapOn(`${SHEET} [data-kind=proposal] [data-scheduler=ask-approval] [data-slot=approval-approve]`);
    await p.waitForSelector(`${DEMO} .asst-ghost`, { state: 'detached' });
    // Applied (the bar may have left the phone's narrow chart): the toast says so, with Undo.
    const toast = await p.waitForSelector('[data-bz-toast]:has([data-action])');
    check(/Design review/.test(await toast.textContent()), `${device}: the toast does not name the change`);
    await t.tapOn('[data-bz-toast] [data-action]');
    await back(p, name, before);
    await context.close();
  });
}

// ---- 360 px in German, Japanese and Arabic -------------------------------------------------------------------------------

for (const lang of ['de', 'ja', 'ar']) {
  await step(`360 px, ${lang}: no word clipped, the English-only note${lang === 'ar' ? ', mirrored' : ''}`, async () => {
    const context = await browser.newContext({ ...devices['Pixel 7'], viewport: { width: 360, height: 760 }, reducedMotion: 'reduce' });
    const p = await context.newPage();
    watch(p);
    await open(p, '?lang=' + lang);
    const label = (await p.textContent('#assist-toolbar [data-scheduler=ask]')).trim();
    await p.click('#assist-toolbar [data-scheduler=ask]');
    await p.waitForSelector(`${SHEET}[data-state=open] ${PANEL}`);
    await still(p);
    await p.waitForFunction((l) => document.querySelector('[data-scheduler=assistant-panel]')?.getAttribute('lang')?.startsWith(l), lang);
    check(await p.$(`${SHEET} [data-scheduler=ask-english]`) !== null, `${lang}: no note that questions are read in English`);
    const title = (await p.textContent(`${SHEET} [data-scheduler=ask-welcome]`)).trim();
    check(!/Ask about the schedule/i.test(title), `${lang}: the welcome is not translated`);
    const clip = async (when) => {
      const clipped = await p.$$eval(`${SHEET} button, ${SHEET} p, ${SHEET} h2, ${SHEET} [data-scheduler=ask-card] span, ${SHEET} [data-scheduler=ask-card] li`, (els) => els
        .filter((e) => e.offsetParent !== null && e.textContent.trim() && !e.closest('.bz-assist-chips:not(.bz-assist-chips-wrap)'))
        .filter((e) => getComputedStyle(e).textOverflow !== 'ellipsis' || e.dataset.scheduler === 'ask-chip')
        .filter((e) => { const r = e.getBoundingClientRect(); return (e.scrollWidth > e.clientWidth + 1 && getComputedStyle(e).overflowX !== 'auto') || r.left < -0.5 || r.right > innerWidth + 0.5; })
        .map((e) => `${e.dataset.scheduler ?? e.tagName} "${e.textContent.trim().slice(0, 30)}" ${e.scrollWidth}>${e.clientWidth}`));
      check(clipped.length === 0, `${lang}, ${when}: clipped at 360 px: ${clipped.slice(0, 6).join('; ')}`);
      const side = await sideways(p);
      check(side.over <= 0, `${lang}, ${when}: the page scrolls sideways ${side.over}px at 360: ${side.who}`);
    };
    await clip('welcome');
    await shot(p, `360-${lang}-welcome`);
    await p.click(`${SHEET} [data-scheduler=ask-chips] [data-scheduler=ask-chip] >> nth=2`);
    await p.waitForSelector(`${SHEET} [data-scheduler=ask-card]`);
    await idle(p, SHEET);
    await still(p);
    await clip('answer');
    await shot(p, `360-${lang}-answer`);
    if (lang === 'ar') {
      const dir = await p.$eval(`${SHEET} ${PANEL}`, (e) => getComputedStyle(e).direction);
      check(dir === 'rtl', `ar: the panel is ${dir}`);
      const ask = await p.$eval('#assist-toolbar [data-scheduler=ask]', (e) => getComputedStyle(e).direction);
      check(ask === 'rtl', `ar: the toolbar is ${ask}`);
      const send = await p.$eval(`${SHEET} [data-slot=prompt-input-send]`, (e) => { const r = e.getBoundingClientRect(); return r.left + r.width / 2; });
      const field = await p.$eval(INPUT(SHEET), (e) => { const r = e.getBoundingClientRect(); return r.left + r.width / 2; });
      check(send < field, `ar: Send is not on the left of the prompt (${Math.round(send)} vs ${Math.round(field)})`);
    }
    check(label.length > 0 && (lang === 'de' ? label !== 'Ask' : true), `${lang}: Ask is not translated ("${label}")`);
    await context.close();
  });
}

check(errors.length === 0, 'console errors:\n' + errors.slice(0, 8).join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? `scheduler-assistant: failed (${passed} steps passed)` : `scheduler-assistant: ok (${passed} steps)`);
