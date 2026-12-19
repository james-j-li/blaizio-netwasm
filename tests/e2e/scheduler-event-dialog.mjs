// The full event editor (BlaizioNw.Scheduler.EventDialog) on the website's /scheduler/event-dialog page, and behind "More
// options" on /scheduler and /scheduler/calendar. On a wide screen: opened from a bar's menu, from the quick editor's More
// options and from New; the name, the time (and the line that says what moved), the percent; a second person and a free
// time; a link that moves the bar; the checklist driving the percent; a custom field; a weekly repeat; Save (Ctrl+Enter) as
// ONE undo step; Cancel with changes asks; a problem blocks Save and is announced; Duplicate; a template saved and used;
// the rail by keyboard; focus kept in and given back; dark and Nova Calm. On an iPhone 13 and a Pixel 7 by real touch: a
// full-height sheet whose Save bar stays above the keyboard, 44 px targets, no sideways scroll (a failure names the
// element). At 360 px in German, Japanese and Arabic: no word clipped, Arabic mirrored. The clock is pinned.
// Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/scheduler-event-dialog.mjs artifacts/site [screenshots-dir]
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
const shot = async (page, name) => { if (shots) await page.screenshot({ path: join(shots, `scheduler-event-dialog-${name}.png`) }); };
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
const step = async (name, run) => {
  if (process.env.ONLY && !name.includes(process.env.ONLY)) return;
  const before = process.exitCode;
  try { await run(); if (process.exitCode === before) passed++; } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}${detail(e)} @${(e.stack.match(/scheduler-event-dialog.mjs:(\d+)/g) ?? []).join(',')}`); }
};

const DEMO = '#event-dialog-demo';
const DLG = '[data-scheduler=event-dialog]';
const SECTIONS = ['details', 'time', 'people', 'rules', 'links', 'checklist', 'notes', 'activity', 'fields'];
const bar = (name) => `${DEMO} .bar:has-text("${name}")`;
const frames = (p) => p.evaluate(() => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r))));
const toTop = (p, sel) => p.$eval(sel, (e) => window.scrollTo({ top: e.getBoundingClientRect().top + scrollY - 64, behavior: 'instant' }));
const open = async (p, query = '') => {
  await p.goto(base + '/scheduler/event-dialog' + query);
  // The app's timeline, not the prerendered one: its bars are in the HTML before the app starts (InitialViewport), and
  // the viewport loses data-initial once the page has measured it. Then its scroll to today (smooth) at rest, so a
  // bar's place read now is still its place.
  await p.waitForSelector(`${DEMO} .tl-viewport:not([data-initial]) .bar`);
  await toTop(p, '#event-dialog-new');
  await still(p);
  await p.waitForFunction((sel) => {
    const at = document.querySelector(sel).scrollLeft, was = window.__edAt;
    window.__edAt = at;
    window.__edStill = at === was ? (window.__edStill ?? 0) + 1 : 0;
    return window.__edStill >= 3;
  }, `${DEMO} .tl-viewport`, { polling: 100 });
};
const dialogOpen = async (p) => { await p.waitForSelector(`${DLG} [data-ed=root]`); await still(p); };
const dialogClosed = (p) => p.waitForSelector(DLG, { state: 'detached', timeout: 5000 });
const tab = async (p, s) => { await p.click(`${DLG} [data-ed-tab=${s}]`); await p.waitForSelector(`${DLG} [data-ed-section=${s}]`); };
const value = (p, sel) => p.$eval(sel, (e) => e.value);
const barCount = (p, name) => p.$$eval(`${DEMO} .bar`, (b, n) => b.filter((x) => x.textContent.includes(n)).length, name);
// From the bar's menu: right-click, then "Open in the full editor".
const fromMenu = async (p, name) => {
  await p.waitForSelector(bar(name));
  await p.$eval(bar(name), (e) => e.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' }));
  await still(p);
  await p.click(bar(name), { button: 'right' });
  await p.waitForSelector('[data-scheduler=menu] [data-scheduler=full-editor]');
  await p.click('[data-scheduler=menu] [data-scheduler=full-editor]');
  await dialogOpen(p);
};
const choose = async (p, trigger, val) => {
  await p.click(trigger);
  await p.waitForSelector(`[data-slot=select-content] [data-value="${val}"]`);
  await p.click(`[data-slot=select-content] [data-value="${val}"]`);
  await p.waitForSelector('[data-slot=select-content]', { state: 'detached' }).catch(() => {});
};
const pick = async (p, input, typed, list) => {
  await p.click(input);
  await p.fill(input, typed);
  await p.waitForSelector(`${list} [role=option]:has-text("${typed}")`);
  await p.click(`${list} [role=option]:has-text("${typed}")`);
};

// ---- a wide screen -----------------------------------------------------------------------------------------------------

const wide = async () => {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const p = await context.newPage();
  watch(p);
  return { context, p };
};

await step('desktop: every section, from a bar\'s menu; name, time, percent, people, a free time, checklist, field, repeat; Save is one undo step', async () => {
  const { context, p } = await wide();
  await open(p);
  await fromMenu(p, 'Prototype');
  check((await value(p, `${DLG} [data-ed-field=name]`)) === 'Prototype', 'the name field does not hold Prototype');
  check(await p.$eval(DLG, (e) => getComputedStyle(e).position === 'fixed' && e.getBoundingClientRect().width >= 900), 'the dialog is not wide');
  // Every section, with a screenshot of each.
  for (const s of SECTIONS) {
    await tab(p, s);
    await still(p);
    await shot(p, 'desktop-' + s);
  }

  // Details: the name, then the percent (number and slider are one value).
  await tab(p, 'details');
  await p.fill(`${DLG} [data-ed-field=name]`, 'Prototype v2');
  await p.waitForFunction(() => document.querySelector('[data-ed=title]')?.textContent.includes('Prototype v2'));

  // Checklist: "Ticking sets percent done", then two of three ticked: 67%.
  await tab(p, 'checklist');
  await p.click(`${DLG} [data-ed-field=checklist-drives]`);
  const boxes = await p.$$(`${DLG} [data-ed=item-done]`);
  check(boxes.length === 3, `the checklist has ${boxes.length} items`);
  await boxes[0].click();
  await boxes[1].click();
  await p.waitForFunction(() => /2\D+3/.test(document.querySelector('[data-ed=checklist-progress]')?.textContent ?? ''));
  await tab(p, 'details');
  check((await value(p, `${DLG} [data-ed-field=percent]`)) === '67', `ticks did not set the percent (${await value(p, `${DLG} [data-ed-field=percent]`)})`);
  await p.fill(`${DLG} [data-ed-field=percent]`, '70');
  await p.press(`${DLG} [data-ed-field=percent]`, 'Tab');

  // Time: 30 working hours from Wednesday 09:00 run over the weekend and Monday's holiday: the editor says why.
  await tab(p, 'time');
  await p.fill(`${DLG} [data-ed-field=duration]`, '30');
  await p.press(`${DLG} [data-ed-field=duration]`, 'Tab');
  await p.waitForSelector(`${DLG} [data-ed=explanation]:not([hidden])`);
  const why = await p.textContent(`${DLG} [data-ed=explanation]`);
  check(/not a working day/.test(why), `the time change does not say why: "${why.trim()}"`);
  check((await value(p, `${DLG} [data-ed-field=effort]`)) === '30', 'effort does not follow the duration');
  await shot(p, 'desktop-time-explained');

  // People: Dara too, at full time; then a free time for both.
  await tab(p, 'people');
  await pick(p, `${DLG} [data-ed=add-person]`, 'Dara', '[data-ed=person-options]');
  await p.waitForSelector(`${DLG} [data-ed-person="3"]`);
  check((await p.$$(`${DLG} [data-ed-person]`)).length === 2, 'Dara was not added');
  const hints = await p.$$eval(`${DLG} [data-ed=load-hint]`, (h) => h.map((e) => e.textContent.trim()));
  check(hints.length === 2 && hints.every((h) => h.length > 0), `no load hint per person: ${hints}`);
  await p.click(`${DLG} [data-ed=find-free]`);
  await p.waitForSelector(`${DLG} [data-ed=use-slot]`);
  const slot = await p.$eval(`${DLG} [data-ed-slot]`, (e) => e.dataset.edSlot);
  await p.click(`${DLG} [data-ed=use-slot]`);
  await p.waitForSelector(`${DLG} [data-ed=use-slot]`, { state: 'detached' });
  await shot(p, 'desktop-people-added');

  // More fields: a budget and a ticket.
  await tab(p, 'fields');
  await p.fill(`${DLG} [data-ed-field=field-budget]`, '5200');
  await p.fill(`${DLG} [data-ed-field=field-ticket]`, 'OPS-77');

  // A weekly repeat (the Repeat section from BlaizioNw.Scheduler.Repeat, in Time).
  await tab(p, 'time');
  await choose(p, `${DLG} [data-scheduler=repeat-kind]`, 'Weekly');
  await p.waitForSelector(`${DLG} [data-scheduler=repeat-summary]`);
  const summary = (await p.textContent(`${DLG} [data-scheduler=repeat-summary]`)).trim();
  check(/week/i.test(summary), `the repeat summary says "${summary}"`);

  // Ctrl+Enter saves: one step on the plan.
  const undoBefore = await p.getAttribute('#event-dialog-undo', 'aria-label').catch(() => null);
  await p.keyboard.press('Control+Enter');
  await dialogClosed(p);
  await p.waitForSelector(bar('Prototype v2'));
  const undoLabel = await p.evaluate(() => document.querySelector('#event-dialog-undo')?.getAttribute('aria-label') ?? document.querySelector('#event-dialog-undo')?.title ?? '');
  check(undoLabel !== undoBefore, 'Undo does not name the save');
  // One Undo takes all of it back.
  await p.click('#event-dialog-undo');
  await p.waitForSelector(bar('Prototype v2'), { state: 'detached' });
  await p.waitForSelector(bar('Prototype'));
  await fromMenu(p, 'Prototype');
  check((await value(p, `${DLG} [data-ed-field=name]`)) === 'Prototype', 'Undo did not restore the name');
  check((await value(p, `${DLG} [data-ed-field=percent]`)) === '0', `Undo did not restore the percent (${await value(p, `${DLG} [data-ed-field=percent]`)})`);
  await tab(p, 'people');
  check((await p.$$(`${DLG} [data-ed-person]`)).length === 1, 'Undo did not take Dara off');
  await tab(p, 'checklist');
  check((await p.$$(`${DLG} [data-ed=item-done][data-state=checked], ${DLG} [data-ed=item-done][aria-checked=true]`)).length === 0, 'Undo did not untick the checklist');
  await tab(p, 'fields');
  check((await value(p, `${DLG} [data-ed-field=field-budget]`)) !== '5200', 'Undo did not restore the budget');
  await tab(p, 'time');
  check((await value(p, `${DLG} [data-ed-field=duration]`)) === '12', `Undo did not restore the duration (${await value(p, `${DLG} [data-ed-field=duration]`)})`);
  check(slot.length > 0, 'no free time listed');
  await p.click(`${DLG} [data-ed=cancel]`);
  await dialogClosed(p);
  // Redo puts it all back.
  await p.click('#event-dialog-redo');
  await p.waitForSelector(bar('Prototype v2'));
  await context.close();
});

await step('desktop: a link moves the bar', async () => {
  const { context, p } = await wide();
  await open(p);
  const x0 = await p.$eval(bar('Vendor call'), (e) => e.getBoundingClientRect().left);
  await fromMenu(p, 'Vendor call');
  await tab(p, 'links');
  await pick(p, `${DLG} [data-ed=add-pred]`, 'Accessibility audit', '[data-ed=pred-options]');
  await p.waitForSelector(`${DLG} [data-ed-link]`);
  await shot(p, 'desktop-links-added');
  await p.click(`${DLG} [data-ed=save]`);
  await dialogClosed(p);
  await p.waitForFunction(([sel, x]) => { const b = document.querySelector(sel); return b && b.getBoundingClientRect().left > x + 20; }, [`${DEMO} .bar[data-id]:has-text("Vendor call")`.replace(':has-text("Vendor call")', ''), x0]).catch(() => {});
  const x1 = await p.$eval(bar('Vendor call'), (e) => e.getBoundingClientRect().left);
  check(x1 > x0 + 20, `the bar did not move after the link (${Math.round(x0)} → ${Math.round(x1)})`);
  // A link back from Accessibility audit to Vendor call would make a loop: it says so.
  await fromMenu(p, 'Accessibility audit');
  await tab(p, 'links');
  await pick(p, `${DLG} [data-ed=add-pred]`, 'Vendor call', '[data-ed=pred-options]');
  await p.waitForSelector(`${DLG} [data-ed=link-cycle]:not([hidden])`);
  await p.click(`${DLG} [data-ed=save]`);
  await p.waitForSelector(`${DLG} [data-ed=summary]:not([hidden])`);
  check(await p.$(DLG), 'Save closed the editor with a loop');
  await p.click(`${DLG} [data-ed=cancel]`);
  await p.waitForSelector(`${DLG} [data-ed=ask]`, { state: 'visible' });
  await p.click(`${DLG} [data-ed=discard]`);
  await dialogClosed(p);
  await context.close();
});

await step('desktop: New; a problem blocks Save and is announced; focus stays in and goes back', async () => {
  const { context, p } = await wide();
  await open(p);
  await shot(p, 'page');
  await p.click('#event-dialog-new');
  await dialogOpen(p);
  await p.waitForFunction(() => document.activeElement?.dataset.edField === 'name');
  check(await p.$eval(`${DLG} [data-ed=root]`, (e) => e.dataset.edNew === 'true'), 'New does not open a new event');
  // Save with no name: the summary (an alert), the field's message, a dot on Details; the editor stays.
  await p.click(`${DLG} [data-ed=save]`);
  await p.waitForSelector(`${DLG} [data-ed=summary]:not([hidden])`);
  check((await p.getAttribute(`${DLG} [data-ed=summary]`, 'role')) === 'alert', 'the summary is not announced (role=alert)');
  check(/name/i.test(await p.textContent(`${DLG} [data-ed=summary]`)), 'the summary does not name the problem');
  await p.waitForSelector(`${DLG} [data-ed-error-of=name]:not([hidden])`);
  check((await p.getAttribute(`${DLG} [data-ed-field=name]`, 'aria-invalid')) === 'true', 'the name is not aria-invalid');
  check(await p.$(`${DLG} [data-ed-tab=details][data-mark=error]`), 'Details has no mark');
  await shot(p, 'desktop-invalid');
  // A host's own check (the ticket's form) blocks it too, and the summary takes the focus to the field.
  await p.fill(`${DLG} [data-ed-field=name]`, 'Release notes');
  await tab(p, 'fields');
  await p.fill(`${DLG} [data-ed-field=field-ticket]`, 'abc');
  await p.click(`${DLG} [data-ed=save]`);
  await p.waitForSelector(`${DLG} [data-ed-error=field-ticket]`);
  await tab(p, 'details');
  await p.click(`${DLG} [data-ed-error=field-ticket]`);
  await p.waitForFunction(() => document.activeElement?.dataset.edField === 'field-ticket');
  await p.fill(`${DLG} [data-ed-field=field-ticket]`, 'OPS-12');
  // Tab stays in the dialog.
  for (let i = 0; i < 40; i++) await p.keyboard.press('Tab');
  check(await p.evaluate(() => !!document.activeElement?.closest('[data-scheduler=event-dialog]')), 'Tab left the dialog');
  // The rail by keyboard.
  await p.focus(`${DLG} [data-ed-tab=fields]`);
  await p.keyboard.press('Home');
  await p.waitForFunction(() => document.activeElement?.dataset.edTab === 'details' && document.activeElement.getAttribute('aria-selected') === 'true');
  await p.keyboard.press('ArrowDown');
  await p.waitForFunction(() => document.activeElement?.dataset.edTab === 'time' && document.activeElement.getAttribute('aria-selected') === 'true');
  await p.click(`${DLG} [data-ed=save]`);
  await dialogClosed(p);
  await p.waitForSelector(bar('Release notes'));
  await p.waitForFunction(() => document.activeElement?.id === 'event-dialog-new');
  await context.close();
});

await step('desktop: Cancel and Escape with changes ask; without, they close', async () => {
  const { context, p } = await wide();
  await open(p);
  await fromMenu(p, 'Sketches');
  await p.keyboard.press('Escape');
  await dialogClosed(p);
  await fromMenu(p, 'Sketches');
  await p.fill(`${DLG} [data-ed-field=name]`, 'Sketches changed');
  await p.keyboard.press('Escape');
  await p.waitForSelector(`${DLG} [data-ed=ask]`, { state: 'visible' });
  await shot(p, 'desktop-discard');
  await p.click(`${DLG} [data-ed=keep-editing]`);
  await p.waitForSelector(`${DLG} [data-ed=ask]`, { state: 'hidden' });
  await p.click(`${DLG} [data-ed=cancel]`);
  await p.waitForSelector(`${DLG} [data-ed=ask]`, { state: 'visible' });
  await p.click(`${DLG} [data-ed=discard]`);
  await dialogClosed(p);
  check(await barCount(p, 'Sketches changed') === 0, 'Discard saved the change');
  await context.close();
});

await step('desktop: Duplicate; a template saved and used', async () => {
  const { context, p } = await wide();
  await open(p);
  await fromMenu(p, 'User research');
  await p.click(`${DLG} [data-ed=more-actions]`);
  await p.click(`${DLG} [data-ed=save-template]`);
  await p.waitForSelector(`${DLG} [data-ed=template-ask]`, { state: 'visible' });
  await p.fill(`${DLG} [data-ed=template-name]`, 'Research round');
  await p.click(`${DLG} [data-ed=template-save]`);
  await p.waitForSelector('[data-bz-toast]:has-text("Research round")');
  await p.click(`${DLG} [data-ed=more-actions]`);
  await shot(p, 'desktop-more-actions');
  await p.click(`${DLG} [data-ed=duplicate]`);
  await p.waitForSelector('[data-bz-toast]:has-text("User research")');
  await dialogOpen(p);
  await p.waitForFunction(() => document.querySelector('[data-ed-field=name]')?.value === 'User research');
  check(await barCount(p, 'User research') === 2, `Duplicate made ${await barCount(p, 'User research')} bars`);
  await p.click(`${DLG} [data-ed=cancel]`);
  await dialogClosed(p);
  // New from template: the saved one, with its details.
  await p.click('[data-event-dialog=template]');
  await p.waitForSelector('[data-template="Research round"]');
  check(await p.$('[data-template="Client workshop"]'), 'the host\'s templates are not offered');
  await p.click('[data-template="Research round"]');
  await dialogOpen(p);
  check((await value(p, `${DLG} [data-ed-field=name]`)) === 'User research', 'the template did not fill the name');
  await tab(p, 'checklist');
  check((await p.$$(`${DLG} [data-ed=item-done]`)).length === 4, 'the template did not bring its checklist');
  await p.click(`${DLG} [data-ed=save]`);
  await dialogClosed(p);
  await p.waitForFunction(() => [...document.querySelectorAll('#event-dialog-demo .bar')].filter((b) => b.textContent.includes('User research')).length === 3);
  await context.close();
});

await step('desktop: More options in the quick editor on /scheduler and /scheduler/calendar', async () => {
  const { context, p } = await wide();
  await p.goto(base + '/scheduler');
  // The app's timeline, not the prerendered one: its bars are in the HTML before the app starts (InitialViewport), and
  // the viewport loses data-initial once the page has measured it.
  await p.waitForSelector('#scheduler-demo .tl-viewport:not([data-initial]) .bar');
  await toTop(p, '#scheduler-demo');
  await still(p);
  // The timeline at rest (it scrolls to today and bars glide in), then a bar wholly on screen, pressed where it is now.
  await p.waitForFunction(() => {
    const v = document.querySelector('#scheduler-demo .tl-viewport');
    const at = v.scrollLeft + ':' + v.scrollTop, was = window.__edAt;
    window.__edAt = at;
    window.__edStill = at === was ? (window.__edStill ?? 0) + 1 : 0;
    return window.__edStill >= 3 && !v.getAnimations({ subtree: true }).some((a) => a.playState === 'running' && a.effect?.target?.classList?.contains('bar'));
  }, null, { polling: 100 });
  const hit = await p.evaluate(() => {
    const v = document.querySelector('#scheduler-demo .tl-viewport').getBoundingClientRect();
    const b = [...document.querySelectorAll('#scheduler-demo .bar:not(.locked)')].find((x) => { const r = x.getBoundingClientRect(); return r.width > 40 && r.left > v.left + 20 && r.right < v.right - 60 && r.top > v.top + 40 && r.bottom < Math.min(v.bottom, innerHeight) - 40; });
    const r = b?.getBoundingClientRect();
    return b && { id: b.dataset.id, x: r.left + 14, y: r.top + r.height / 2 };
  });
  check(hit, '/scheduler: no bar on screen');
  await p.mouse.click(hit.x, hit.y);
  await p.waitForSelector(`#scheduler-demo .bar.selected[data-id="${hit.id}"]`);
  await p.keyboard.press('Shift+Enter');
  await p.waitForSelector('[data-scheduler=editor-more-options]');
  const name = await value(p, '[data-scheduler=editor-name]');
  await p.click('[data-scheduler=editor-more-options]');
  await dialogOpen(p);
  check((await value(p, `${DLG} [data-ed-field=name]`)) === name, `More options opened ${await value(p, `${DLG} [data-ed-field=name]`)} for ${name}`);
  check(await p.$(`${DLG} [data-ed-section] , ${DLG} [data-ed-tab=time]`), 'no Time section');
  await p.click(`${DLG} [data-ed=close]`);
  await dialogClosed(p);

  await p.goto(base + '/scheduler/calendar');
  await p.waitForSelector('#calendar-demo .cal-ev');
  await toTop(p, '#calendar-demo');
  await still(p);
  const ev = await p.evaluate(() => [...document.querySelectorAll('#calendar-demo .cal-block')].find((e) => { const r = e.getBoundingClientRect(); return r.height > 30 && r.top > 100 && r.bottom < innerHeight - 20; })?.dataset.id);
  await p.dblclick(`#calendar-demo .cal-block[data-id="${ev}"]`);
  await p.waitForSelector('[data-scheduler=editor-more-options]');
  await p.click('[data-scheduler=editor-more-options]');
  await dialogOpen(p);
  await shot(p, 'calendar-more-options');
  await p.click(`${DLG} [data-ed=close]`);
  await dialogClosed(p);
  await context.close();
});

await step('desktop: dark and Nova Calm', async () => {
  const { context, p } = await wide();
  await open(p);
  await fromMenu(p, 'User research');
  const seen = {};
  for (const cls of [[], ['dark'], ['preset-calm'], ['preset-calm', 'dark']]) {
    await p.evaluate((cls) => { document.documentElement.classList.remove('dark', 'preset-calm'); for (const c of cls) document.documentElement.classList.add(c); }, cls);
    await frames(p);
    await still(p);
    seen[cls.join('+') || 'nova'] = await p.evaluate(() => ({
      bg: getComputedStyle(document.querySelector('[data-scheduler=event-dialog]')).backgroundColor,
      save: getComputedStyle(document.querySelector('[data-ed=save]')).backgroundColor,
      radius: getComputedStyle(document.querySelector('[data-scheduler=event-dialog]')).borderTopLeftRadius,
      swatch: getComputedStyle(document.querySelector('[data-ed-swatch="2"] .bz-ed-swatch-fill')).backgroundColor,
    }));
    if (cls.length === 1) await shot(p, 'desktop-' + cls[0]);
  }
  check(seen.nova.bg !== seen.dark.bg, `dark: the dialog did not change (${seen.nova.bg})`);
  check(seen.nova.save !== seen['preset-calm'].save || seen.nova.radius !== seen['preset-calm'].radius, 'calm: neither the accent nor the radius changed');
  check(seen['preset-calm'].bg !== seen['preset-calm+dark'].bg, 'calm dark: the dialog is calm light\'s');
  check(!/rgba\(0, 0, 0, 0\)/.test(seen.nova.swatch), 'the colour swatches have no colour (the --tl-step tokens)');
  await context.close();
});

// ---- phones, by real touch ---------------------------------------------------------------------------------------------

for (const device of PHONES) {
  const tag = device === 'iPhone 13' ? 'iphone' : 'pixel';
  const phone = async () => {
    const context = await browser.newContext({ ...devices[device], reducedMotion: 'reduce' });
    const p = await context.newPage();
    watch(p);
    const t = await touchOn(context, p);
    return { context, p, t };
  };
  const noSideways = async (p, where) => {
    const s = await sideways(p);
    check(s.over <= 0, `${device}, ${where}: the page scrolls sideways ${s.over}px: ${s.who}`);
    const inside = await p.evaluate(() => {
      const d = document.querySelector('[data-scheduler=event-dialog]');
      if (!d) return '';
      const edge = d.getBoundingClientRect().right;
      return [...d.querySelectorAll('*')]
        // Past the edge and seen there: not inside a box of the dialog's that clips it and ends within the edge (the
        // description's toolbar scrolls its own buttons, with arrows).
        .filter((e) => {
          const r = e.getBoundingClientRect();
          if (!(r.width > 0 && r.right > edge + 0.5 && !e.closest('.bz-ed-rail') && getComputedStyle(e).visibility !== 'hidden')) return false;
          for (let a = e.parentElement; a && a !== d; a = a.parentElement) {
            if (getComputedStyle(a).overflowX !== 'visible' && a.getBoundingClientRect().right <= edge + 0.5) return false;
          }
          return true;
        })
        .slice(0, 3)
        .map((e) => `${e.tagName.toLowerCase()}${e.dataset.ed ? '[' + e.dataset.ed + ']' : ''}${e.dataset.edField ? '{' + e.dataset.edField + '}' : ''}.${String(e.className.baseVal ?? e.className).slice(0, 40)} right ${e.getBoundingClientRect().right.toFixed(1)}`)
        .join('; ');
    });
    check(!inside, `${device}, ${where}: past the dialog's edge: ${inside}`);
  };

  await step(`${device}: New by touch: a full-height sheet, every section, 44 px targets, no sideways scroll`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    await t.tapOn('#event-dialog-new');
    await dialogOpen(p);
    const box = await p.$eval(DLG, (e) => { const r = e.getBoundingClientRect(); return { top: r.top, bottom: r.bottom, h: r.height, w: r.width, iw: innerWidth, ih: innerHeight }; });
    check(box.w >= box.iw - 1 && box.h >= box.ih - 2, `${device}: the editor is not full screen (${Math.round(box.w)}x${Math.round(box.h)} of ${box.iw}x${box.ih})`);
    check(await inView(p, `${DLG} [data-ed=save]`) && await inView(p, `${DLG} [data-ed=close]`), `${device}: the header or the Save bar is off screen`);
    for (const s of SECTIONS.filter((x) => x !== 'activity')) {
      await t.tapOn(`${DLG} [data-ed-tab=${s}]`);
      await p.waitForSelector(`${DLG} [data-ed-section=${s}]`);
      await still(p);
      await noSideways(p, s);
      const small = await p.$$eval(`${DLG} [data-ed-section] button:not([hidden]), ${DLG} [data-ed-section] [role=switch], ${DLG} [data-ed-section] input:not([type=hidden]), ${DLG} [data-ed=footer] button, ${DLG} [data-ed-tab]`, (els) => els
        .filter((e) => e.offsetParent !== null && !e.closest('[data-slot=rich-text-toolbar], .bz-rich-text-toolbar, [role=toolbar], [data-slot=input-date], [data-slot=input-time], [data-slot=input-tags], [data-slot=slider]'))
        // The hit area: the element, or the 44 px square a small switch or button carries (::after, as the chrome's sheets).
        .filter((e) => {
          const r = e.getBoundingClientRect();
          const after = getComputedStyle(e, '::after');
          const hit = after.content !== 'none' && after.position === 'absolute' ? Math.min(parseFloat(after.height) || 0, parseFloat(after.width) || 0) : 0;
          return Math.max(r.height, hit) < 43.5 && !(e.type === 'checkbox');
        })
        .map((e) => `${e.dataset.ed ?? e.dataset.edField ?? e.dataset.edTab ?? e.dataset.slot ?? e.tagName} ${Math.round(e.getBoundingClientRect().height)}px`));
      check(small.length === 0, `${device}, ${s}: touch targets under 44 px: ${small.slice(0, 6).join(', ')}`);
      if (tag === 'iphone' || s === 'details') await shot(p, `${tag}-${s}`);
    }
    await context.close();
  });

  await step(`${device}: the keyboard leaves the field and the Save bar on screen; Save by touch`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    await t.tapOn('#event-dialog-new');
    await dialogOpen(p);
    await t.tapOn(`${DLG} [data-ed-field=name]`);
    await p.waitForFunction(() => document.activeElement?.dataset.edField === 'name');
    // The on-screen keyboard: the visual viewport loses its lower part.
    const size = p.viewportSize();
    await p.setViewportSize({ width: size.width, height: Math.round(size.height * 0.55) });
    await p.waitForFunction((h) => Math.abs((window.visualViewport?.height ?? innerHeight) - h) < 2, Math.round(size.height * 0.55));
    await frames(p);
    await still(p);
    await p.keyboard.type('Phone review');
    check(await inView(p, `${DLG} [data-ed=save]`), `${device}: the Save bar is under the keyboard`);
    check(await inView(p, `${DLG} [data-ed-field=name]`), `${device}: the name field is under the keyboard`);
    await t.tapOn(`${DLG} [data-ed-tab=fields]`);
    await p.waitForSelector(`${DLG} [data-ed-section=fields]`);
    await t.tapOn(`${DLG} [data-ed-field=field-ticket]`);
    await p.waitForFunction(() => document.activeElement?.dataset.edField === 'field-ticket');
    await still(p);
    check(await inView(p, `${DLG} [data-ed-field=field-ticket]`), `${device}: the focused field (ticket) is under the keyboard`);
    check(await inView(p, `${DLG} [data-ed=save]`), `${device}: the Save bar is under the keyboard (ticket)`);
    await noSideways(p, 'keyboard up');
    await shot(p, `${tag}-keyboard`);
    await t.tapOn(`${DLG} [data-ed=save]`);
    await dialogClosed(p);
    await p.setViewportSize(size);
    await p.waitForSelector(bar('Phone review'), { state: 'attached' });
    await context.close();
  });

  await step(`${device}: from a bar by touch (More options), a checklist tick, Save, one Undo`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    await p.$eval(bar('Prototype'), (e) => e.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' }));
    await still(p);
    // (tapOn reads a plain CSS selector: the bar by its id.)
    const protoId = await p.$eval(bar('Prototype'), (e) => e.dataset.id);
    await t.tapOn(`${DEMO} .bar[data-id="${protoId}"]`);
    await p.waitForSelector(`${DEMO} .bar.selected:has-text("Prototype")`);
    await t.tapOn(`${DEMO} .bar.selected`);
    await p.waitForSelector('[data-scheduler=editor-more-options]');
    await still(p);
    await t.tapOn('[data-scheduler=editor-more-options]');
    await dialogOpen(p);
    check((await value(p, `${DLG} [data-ed-field=name]`)) === 'Prototype', `${device}: More options opened another event`);
    await t.tapOn(`${DLG} [data-ed-tab=activity]`);
    await p.waitForSelector(`${DLG} [data-ed-section=activity]`);
    await still(p);
    await noSideways(p, 'activity');
    await shot(p, `${tag}-activity`);
    await t.tapOn(`${DLG} [data-ed-tab=checklist]`);
    await p.waitForSelector(`${DLG} [data-ed-section=checklist]`);
    await t.tapOn(`${DLG} [data-ed=item-done]`);
    await p.waitForFunction(() => /1\D+3/.test(document.querySelector('[data-ed=checklist-progress]')?.textContent ?? ''));
    await t.tapOn(`${DLG} [data-ed-tab=details]`);
    await p.waitForSelector(`${DLG} [data-ed-section=details]`);
    await t.tapOn(`${DLG} [data-ed-field=name]`);
    await p.fill(`${DLG} [data-ed-field=name]`, 'Prototype touched');
    await t.tapOn(`${DLG} [data-ed=save]`);
    await dialogClosed(p);
    await p.waitForSelector(bar('Prototype touched'), { state: 'attached' });
    await t.tapOn('#event-dialog-undo');
    await p.waitForSelector(bar('Prototype touched'), { state: 'detached' });
    await noSideways(p, 'after Undo');
    await context.close();
  });

  await step(`${device}: Close with changes asks, by touch`, async () => {
    const { context, p, t } = await phone();
    await open(p);
    await t.tapOn('#event-dialog-new');
    await dialogOpen(p);
    await t.tapOn(`${DLG} [data-ed-field=name]`);
    await p.keyboard.type('Draft');
    await t.tapOn(`${DLG} [data-ed=close]`);
    await p.waitForSelector(`${DLG} [data-ed=ask]`, { state: 'visible' });
    await still(p);
    const b = await p.$eval(`${DLG} [data-ed=discard]`, (e) => e.getBoundingClientRect().height);
    check(b >= 43.5, `${device}: Discard is ${b}px tall`);
    await shot(p, `${tag}-discard`);
    await t.tapOn(`${DLG} [data-ed=discard]`);
    await dialogClosed(p);
    check(await barCount(p, 'Draft') === 0, `${device}: Discard saved it`);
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
    await p.click('#event-dialog-new');
    await dialogOpen(p);
    await p.waitForFunction((l) => document.querySelector('[data-ed=root]')?.getAttribute('lang') === l, lang);
    const save = (await p.textContent(`${DLG} [data-ed=save]`)).trim();
    check(save && save !== 'Save', `${lang}: Save is not translated ("${save}")`);
    for (const s of SECTIONS.filter((x) => x !== 'activity')) {
      await p.click(`${DLG} [data-ed-tab=${s}]`);
      await p.waitForSelector(`${DLG} [data-ed-section=${s}]`);
      await still(p);
      const clipped = await p.$$eval(`${DLG} .bz-ed-tab-text, ${DLG} .bz-ed-label, ${DLG} .bz-ed-card-title, ${DLG} [data-ed=footer] button, ${DLG} .bz-ed-hint, ${DLG} [data-slot=select-value], ${DLG} .bz-ed-group-title`, (els) => els
        .filter((e) => e.offsetParent !== null && e.textContent.trim())
        .filter((e) => { const r = e.getBoundingClientRect(); return e.scrollWidth > e.clientWidth + 1 || (!e.closest('.bz-ed-rail') && (r.left < -0.5 || r.right > innerWidth + 0.5)); })
        .map((e) => `${e.className.toString().slice(0, 24)} "${e.textContent.trim().slice(0, 30)}" ${e.scrollWidth}>${e.clientWidth}`));
      check(clipped.length === 0, `${lang}, ${s}: clipped at 360 px: ${clipped.join('; ')}`);
      const side = await sideways(p);
      check(side.over <= 0, `${lang}, ${s}: the page scrolls sideways ${side.over}px at 360: ${side.who}`);
      if (s === 'details' || s === 'time') await shot(p, `360-${lang}-${s}`);
    }
    if (lang === 'ar') {
      const dir = await p.$eval(`${DLG} [data-ed=root]`, (e) => getComputedStyle(e).direction);
      check(dir === 'rtl', `ar: the editor is ${dir}`);
      const [a, b] = await p.$$eval(`${DLG} [data-ed-tab]`, (t) => t.slice(0, 2).map((e) => e.getBoundingClientRect().left));
      check(b < a, `ar: the sections run left to right (${Math.round(a)}, ${Math.round(b)})`);
      const [close, title] = await Promise.all([`${DLG} [data-ed=close]`, `${DLG} [data-ed=title]`].map((s) => p.$eval(s, (e) => e.getBoundingClientRect().left)));
      check(close < title, 'ar: Close is not at the left');
    }
    await context.close();
  });
}

check(errors.length === 0, 'console errors:\n' + errors.slice(0, 8).join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? `scheduler-event-dialog: failed (${passed} steps passed)` : `scheduler-event-dialog: ok (${passed} steps)`);
