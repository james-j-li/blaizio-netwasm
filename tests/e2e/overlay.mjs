// Exercises the overlay families in the published gallery (popover, tooltip, hover card, alert
// dialog, sheet, drawer, toast, sidebar, theme switcher): open/close, focus, keyboard, and no
// console errors. Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/overlay.mjs artifacts/gallery [screenshots-dir]
// Needs the playwright package and a Chromium it can launch.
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
const page = await browser.newPage({ viewport: { width: 1000, height: 800 } });
const errors = [];
page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', (e) => errors.push(String(e)));
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const only = process.env.ONLY?.split(',');
const check = async (name, fn) => {
  if (only && !only.includes(name)) return;
  try { await fn(); } catch (e) { fail(`${name}: ${e.message.split("\n")[0]}`); if (process.env.STACK) console.error(e.stack); }
};
const shot = async (name) => { if (shots) await page.screenshot({ path: join(shots, 'overlay-' + name + '.png') }); };
const activeId = () => page.evaluate(() => document.activeElement?.id ?? '');
const inside = (sel) => page.evaluate((s) => !!document.querySelector(s)?.contains(document.activeElement), sel);
const visible = (sel) => page.evaluate((s) => {
  const el = document.querySelector(s);
  if (!el) return false;
  const r = el.getBoundingClientRect();
  return getComputedStyle(el).visibility !== 'hidden' && r.width > 0 && r.height > 0;
}, sel);

// Waits for a surface's entry animation (a zoom moves its edges while it runs).
const settle = (sel) => page.waitForFunction((s) => {
  const el = document.querySelector(s);
  // Endless ones (a loading pulse) never settle, so they do not count.
  return el && el.getAnimations({ subtree: true }).every((a) => a.playState !== 'running' || a.effect?.getComputedTiming().iterations === Infinity);
}, sel);

await page.goto(url);
await page.waitForSelector('[data-section]');
const has = async (title) => (await page.$(`[data-section="${title}"]`)) !== null;

// ---- Popover ----------------------------------------------------------------------------------
if (await has('Popover')) await check('popover', async () => {
  await page.click('#open-popover');
  await page.waitForSelector('#popover-form[data-state=open]');
  await page.waitForFunction(() => getComputedStyle(document.querySelector('#popover-form')).visibility === 'visible');
  if (!(await inside('#popover-form'))) fail('popover did not take focus');
  // Placed below its trigger, which keeps its expanded state.
  await settle('#popover-form');
  const [t, c] = await Promise.all(['#open-popover', '#popover-form'].map((s) => page.$eval(s, (e) => e.getBoundingClientRect().toJSON())));
  if (c.top < t.bottom) fail(`popover not below its trigger (${c.top} < ${t.bottom})`);
  if ((await page.getAttribute('#open-popover', 'aria-expanded')) !== 'true') fail('trigger not expanded');
  // Tab loops inside the panel.
  await page.keyboard.press('Tab');
  await page.keyboard.press('Tab');
  if (!(await inside('#popover-form'))) fail('Tab left the popover');
  await shot('popover');
  await page.keyboard.press('Escape');
  // The exit animation plays on a visible surface (positioning lets go only after it).
  await page.waitForSelector('#popover-form[data-state=closed]');
  if (!(await visible('#popover-form'))) fail('popover hidden during its exit animation');
  await page.waitForSelector('#popover-form', { state: 'detached' });
  if ((await activeId()) !== 'open-popover') fail('focus did not return to the popover trigger');

  // A press outside closes it; a press on the trigger toggles it closed (not closed and reopened).
  await page.click('#open-popover');
  await page.waitForSelector('#popover-form[data-state=open]');
  await page.mouse.click(5, 5);
  await page.waitForSelector('#popover-form', { state: 'detached' });
  await page.click('#open-popover');
  await page.waitForSelector('#popover-form[data-state=open]');
  await page.click('#open-popover');
  await page.waitForSelector('#popover-form', { state: 'detached' });

  // Top side with an arrow: lands above, says so.
  await page.click('#open-popover-arrow');
  await page.waitForSelector('[data-slot=popover-content][data-side=top]');
  await page.waitForFunction(() => getComputedStyle(document.querySelector('[data-slot=popover-content]')).visibility === 'visible');
  await settle('[data-slot=popover-content]');
  const arrow = await page.$eval('[data-slot=popover-arrow]', (e) => e.style.left !== '' || e.style.top !== '');
  if (!arrow) fail('arrow not positioned');
  await shot('popover-arrow');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-slot=popover-content]', { state: 'detached' });

  // Controlled, anchored to the dashed box rather than the button.
  await page.click('#toggle-popover-anchored');
  await page.waitForSelector('#popover-anchored[data-state=open]');
  await page.waitForFunction(() => getComputedStyle(document.querySelector('#popover-anchored')).visibility === 'visible');
  await settle('#popover-anchored');
  const [a, p] = await Promise.all(['#popover-anchor', '#popover-anchored'].map((s) => page.$eval(s, (e) => e.getBoundingClientRect().toJSON())));
  if (Math.abs(a.left - p.left) > 1) fail(`anchored popover not aligned to its anchor (${a.left} vs ${p.left})`);
  if ((await page.textContent('#popover-state')) !== 'open') fail('controlled state not open');
  await page.click('#close-popover-anchored');
  await page.waitForSelector('#popover-anchored', { state: 'detached' });
  if ((await page.textContent('#popover-state')) !== 'closed') fail('controlled state not written back');
});

// ---- Tooltip ----------------------------------------------------------------------------------
if (await has('Tooltip')) await check('tooltip', async () => {
  // Hover: opens after the delay, on the side asked for, describes its trigger, leaves on leave.
  await page.hover('#tooltip-bottom');
  await page.waitForSelector('[data-tip=tooltip-bottom][data-state=open][data-side=bottom]');
  const id = await page.getAttribute('[data-tip=tooltip-bottom]', 'id');
  if ((await page.getAttribute('#tooltip-bottom', 'aria-describedby')) !== id) fail('tooltip does not describe its trigger');
  await settle('[data-tip=tooltip-bottom]');
  const [t, c] = await Promise.all(['#tooltip-bottom', '[data-tip=tooltip-bottom]'].map((s) => page.$eval(s, (e) => e.getBoundingClientRect().toJSON())));
  if (c.top < t.bottom) fail('bottom tooltip is not below its trigger');
  await shot('tooltip');
  // Within the provider's skip window the next one opens at once.
  await page.hover('#tooltip-right');
  await page.waitForSelector('[data-tip=tooltip-right][data-state=open]', { timeout: 150 });
  await page.mouse.move(5, 5);
  await page.waitForSelector('[role=tooltip]', { state: 'detached' });
  // A press dismisses it; keyboard focus opens it at once; Escape closes it.
  await page.click('#tooltip-top');
  await page.waitForTimeout(600);
  if (await page.$('[data-tip=tooltip-top]')) fail('tooltip stayed open after a press');
  await page.mouse.move(5, 5);
  await page.keyboard.press('Tab');
  await page.waitForSelector('[data-tip=tooltip-right][data-state=open]', { timeout: 300 });
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-tip=tooltip-right]', { state: 'detached' });
  // Disabled: never.
  await page.hover('#tooltip-disabled');
  await page.waitForTimeout(600);
  if (await page.$('[role=tooltip]')) fail('a disabled tooltip opened');
  await page.mouse.move(5, 5);
});

// ---- HoverCard --------------------------------------------------------------------------------
if (await has('HoverCard')) await check('hover card', async () => {
  await page.hover('#hover-card-trigger');
  await page.waitForSelector('[data-testid=hover-card][data-state=open]');
  await settle('[data-testid=hover-card]');
  await shot('hover-card');
  // Cross onto the card: it stays, and its link can be used.
  await page.hover('#hover-card-link');
  await page.waitForTimeout(400);
  if (!(await page.$('[data-testid=hover-card]'))) fail('hover card closed while the pointer was on it');
  await page.mouse.move(5, 5);
  await page.waitForSelector('[data-testid=hover-card]', { state: 'detached' });
  // Keyboard focus opens it; Escape dismisses it.
  await page.focus('#hover-card-link-trigger');
  await page.waitForSelector('[data-slot=hover-card-content][data-side=right]');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-slot=hover-card-content]', { state: 'detached' });
});

// ---- AlertDialog ------------------------------------------------------------------------------
if (await has('AlertDialog')) await check('alert dialog', async () => {
  await page.click('#open-alert');
  await page.waitForSelector('[role=alertdialog][data-state=open]');
  await settle('[role=alertdialog]');
  if ((await activeId()) !== 'alert-cancel') fail('focus did not land on Cancel');
  await shot('alert-dialog');
  // The backdrop ignores presses.
  await page.mouse.click(5, 5);
  await page.waitForTimeout(300);
  if (!(await page.$('[role=alertdialog]'))) fail('a press on the backdrop closed the alert');
  // Tab is trapped inside.
  await page.keyboard.press('Tab');
  await page.keyboard.press('Tab');
  if (!(await inside('[role=alertdialog]'))) fail('Tab left the alert');
  await page.click('#alert-action');
  await page.waitForSelector('[role=alertdialog]', { state: 'detached' });
  if ((await page.textContent('#alert-result')) !== 'deleted') fail('the action did not run');
  if ((await activeId()) !== 'open-alert') fail('focus did not return to the alert trigger');
  // Escape still closes it.
  await page.click('#open-alert-sm');
  await page.waitForSelector('[role=alertdialog][data-size=sm]');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[role=alertdialog]', { state: 'detached' });
});

// ---- Sheet ------------------------------------------------------------------------------------
if (await has('Sheet')) await check('sheet', async () => {
  for (const [side, edge] of [['end', 'right'], ['start', 'left'], ['top', 'top'], ['bottom', 'bottom']]) {
    await page.click(`#open-sheet-${side}`);
    const sel = `[data-testid=sheet-${side}]`;
    await page.waitForSelector(`${sel}[data-state=open][data-side=${side}]`);
    await settle(sel);
    const r = await page.$eval(sel, (e) => e.getBoundingClientRect().toJSON());
    const at = { right: Math.abs(r.right - 1000) < 1, left: Math.abs(r.left) < 1, top: Math.abs(r.top) < 1, bottom: Math.abs(r.bottom - 800) < 1 }[edge];
    if (!at) fail(`${side} sheet not docked to the ${edge} edge`);
    if (!(await inside(sel))) fail(`${side} sheet did not take focus`);
    if (side === 'end') await shot('sheet-end');
    if (side === 'bottom') {
      await page.click('[data-testid=sheet-bottom] [data-slot=sheet-close].bz-sheet-close');
    } else if (side === 'top') {
      await page.mouse.click(500, 700);   // the backdrop
    } else {
      await page.keyboard.press('Escape');
    }
    await page.waitForSelector(sel, { state: 'detached' });
  }
});

// ---- Drawer -----------------------------------------------------------------------------------
if (await has('Drawer')) await check('drawer', async () => {
  await page.click('#open-drawer-bottom');
  await page.waitForSelector('[data-testid=drawer-bottom][data-state=open]');
  await settle('[data-testid=drawer-bottom]');
  const r = await page.$eval('[data-testid=drawer-bottom]', (e) => e.getBoundingClientRect().toJSON());
  if (Math.abs(r.bottom - 800) > 1) fail('bottom drawer not docked to the bottom');
  if (!(await page.$('[data-testid=drawer-bottom] [data-slot=drawer-handle]'))) fail('bottom drawer has no handle');
  await shot('drawer');
  // Drag it down by its handle: it follows, and a long drag dismisses it.
  const h = await page.$eval('[data-testid=drawer-bottom] [data-slot=drawer-handle]', (e) => e.getBoundingClientRect().toJSON());
  await page.mouse.move(h.x + h.width / 2, h.y + 2);
  await page.mouse.down();
  for (let i = 1; i <= 10; i++) await page.mouse.move(h.x + h.width / 2, h.y + 2 + i * 30);
  await page.mouse.up();
  await page.waitForSelector('[data-testid=drawer-bottom]', { state: 'detached' });
  if ((await activeId()) !== 'open-drawer-bottom') fail('focus did not return to the drawer trigger');
  // A short drag springs back.
  await page.click('#open-drawer-bottom');
  await page.waitForSelector('[data-testid=drawer-bottom][data-state=open]');
  await settle('[data-testid=drawer-bottom]');
  const h2 = await page.$eval('[data-testid=drawer-bottom] [data-slot=drawer-handle]', (e) => e.getBoundingClientRect().toJSON());
  await page.mouse.move(h2.x + h2.width / 2, h2.y + 2);
  await page.mouse.down();
  // Move slowly and hold before letting go: synthetic moves fire back to back, so a quick 20px
  // drag can read as a fast flick (which rightly dismisses) depending on runner timing.
  for (let i = 1; i <= 4; i++) {
    await page.mouse.move(h2.x + h2.width / 2, h2.y + 2 + i * 5);
    await page.waitForTimeout(30);
  }
  await page.waitForTimeout(200);
  await page.mouse.up();
  await page.waitForTimeout(600);
  if (!(await page.$('[data-testid=drawer-bottom][data-state=open]'))) fail('a short drag closed the drawer');
  await page.click('#close-drawer-bottom');
  await page.waitForSelector('[data-testid=drawer-bottom]', { state: 'detached' });
  // End drawer: Escape.
  await page.click('#open-drawer-end');
  await page.waitForSelector('[data-testid=drawer-end][data-side=end][data-state=open]');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-testid=drawer-end]', { state: 'detached' });
  // Snap points: opens at the half snap; dragging up settles on the full one and writes it back.
  await page.click('#open-drawer-snap');
  await page.waitForSelector('[data-testid=drawer-snap][data-snap]');
  await page.waitForTimeout(700);
  const half = await page.$eval('[data-testid=drawer-snap]', (e) => e.getBoundingClientRect().toJSON());
  if (half.top < 800 - half.height * 0.6) fail(`snap drawer did not open at half (${half.top})`);
  const hs = await page.$eval('[data-testid=drawer-snap] [data-slot=drawer-handle]', (e) => e.getBoundingClientRect().toJSON());
  await page.mouse.move(hs.x + hs.width / 2, hs.y + 2);
  await page.mouse.down();
  await page.mouse.move(hs.x + hs.width / 2, hs.y - half.height / 2, { steps: 8 });
  await page.mouse.up();
  await page.waitForFunction(() => document.querySelector('#drawer-snap-state').textContent === '1');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-testid=drawer-snap]', { state: 'detached' });
  if ((await page.textContent('#drawer-snap-state')) !== '0.5') fail('snap not restored to where it first opened');
});

// ---- Toast ------------------------------------------------------------------------------------
if (await has('Toast')) await check('toast', async () => {
  const count = () => page.evaluate(() => document.querySelectorAll('[data-bz-toast]').length);
  const until = (n, timeout = 3000) => page.waitForFunction((k) => document.querySelectorAll('[data-bz-toast]').length === k, n, { timeout });
  await page.click('#toast-default');
  await page.waitForSelector('[data-bz-toast][data-mounted=true]');
  await page.click('#toast-success');
  await page.click('#toast-error');
  await page.waitForFunction(() => document.querySelectorAll('[data-bz-toast][data-mounted=true]').length === 3);
  // Stacked bottom-right, the newest in front.
  const r = await page.$eval('ol[data-bz-toaster]', (e) => e.getBoundingClientRect().toJSON());
  if (r.right < 900 || r.bottom < 700) fail(`toaster not at bottom-right (${JSON.stringify(r)})`);
  if ((await page.getAttribute('[data-bz-toast][data-front=true]', 'data-bz-toast-type')) !== 'error') fail('newest toast not in front');
  await page.waitForTimeout(400);
  await shot('toast');
  // Hover expands the stack.
  await page.hover('[data-bz-toast][data-front=true]');
  await page.waitForSelector('[data-bz-toast][data-expanded=true]');
  await page.mouse.move(5, 5);
  // Dismiss all: the exit plays, then the engine reports and C# drops them.
  await page.click('#toast-dismiss-all');
  await until(0);
  // Action: runs, then dismisses.
  await page.click('#toast-action');
  await page.waitForSelector('[data-bz-toast] [data-action]');
  await page.click('[data-bz-toast] [data-action]');
  await until(0);
  if ((await page.textContent('#toast-undone')) !== '1') fail('toast action did not run');
  // Loading, then updated in place.
  await page.click('#toast-loading');
  await page.waitForSelector('[data-bz-toast][data-bz-toast-type=loading] .bz-toast-spinner');
  await page.click('#toast-finish');
  await page.waitForSelector('[data-bz-toast][data-bz-toast-type=success][data-bz-toast-revision="1"]');
  if ((await count()) !== 1) fail('update in place added a toast');
  // Another corner opens its own stack.
  await page.click('#toast-top');
  await page.waitForSelector('ol[data-bz-toaster][data-y-position=top] [data-bz-toast]');
  // The close button dismisses; the timers auto-close the rest (4s).
  await page.click('ol[data-y-position=top] [data-close-button]');
  await page.waitForSelector('ol[data-y-position=top]', { state: 'detached', timeout: 3000 });
  await until(0, 8000);
});

// ---- Sidebar ----------------------------------------------------------------------------------
if (await has('Sidebar')) await check('sidebar', async () => {
  const box = (sel) => page.$eval(sel, (e) => e.getBoundingClientRect().toJSON());
  const state = () => page.getAttribute('#sidebar-demo [data-slot=sidebar]', 'data-state');
  await page.$eval('#sidebar-demo', (e) => e.scrollIntoView({ block: 'center' }));
  const demo = await box('#sidebar-demo');
  // Expanded: a 16rem panel on the start edge of the demo, the inset beside it.
  let panel = await box('#sidebar-demo [data-slot=sidebar-container]');
  if (Math.abs(panel.left - demo.left - 1) > 2 || Math.abs(panel.width - 256) > 2) fail(`panel not 16rem at the start (${JSON.stringify(panel)})`);
  const inset = await box('#sidebar-demo [data-slot=sidebar-inset]');
  if (Math.abs(inset.left - panel.right) > 2) fail(`inset not beside the panel (${inset.left} vs ${panel.right})`);
  if (!(await visible('#sidebar-demo [data-sidebar=group-label]'))) fail('group label hidden while expanded');
  // The badge sits on its own row (it keys off the row as its peer).
  const badge = await box('#sidebar-demo [data-sidebar=menu-badge]');
  const inbox = await box('[data-testid=row-inbox]');
  if (badge.top < inbox.top || badge.bottom > inbox.bottom) fail(`badge not on its row (${badge.top}..${badge.bottom} vs ${inbox.top}..${inbox.bottom})`);
  // The separator's mx-2 insets it from both edges; a w-full left beside it overhangs the panel.
  const sep = await box('#sidebar-demo [data-slot=sidebar-separator]');
  if (Math.abs(sep.left - panel.left - 8) > 2 || Math.abs(panel.right - sep.right - 8) > 2) fail(`separator not inset 8px inside the panel (${sep.left}..${sep.right} vs ${panel.left}..${panel.right})`);
  await shot('sidebar');
  // Choosing a row makes it the current page.
  await page.click('[data-testid=row-search]');
  if ((await page.textContent('#sidebar-active')) !== 'Search') fail('row click did not run');
  if ((await page.getAttribute('[data-testid=row-search]', 'aria-current')) !== 'page') fail('active row has no aria-current');
  // The input binds.
  await page.fill('#sidebar-search', 'inbox');
  if ((await page.textContent('#sidebar-query')) !== 'inbox') fail('sidebar input did not bind');
  // Hover tooltips stay off while expanded.
  await page.hover('[data-testid=row-inbox]');
  await page.waitForTimeout(200);
  if (await page.$('[role=tooltip]')) fail('tooltip shown while expanded');
  // The trigger collapses to a 3rem icon rail; labels go, the tooltip comes.
  await page.click('#sidebar-trigger');
  if ((await state()) !== 'collapsed') fail('trigger did not collapse');
  await page.waitForFunction(() => Math.abs(document.querySelector('#sidebar-demo [data-slot=sidebar-container]').getBoundingClientRect().width - 48) < 2);
  await page.waitForFunction(() => getComputedStyle(document.querySelector('#sidebar-demo [data-sidebar=group-label]')).opacity === '0');
  const row = await box('[data-testid=row-inbox]');
  if (Math.abs(row.width - 32) > 2) fail(`collapsed row is not square (${row.width})`);
  await page.hover('[data-testid=row-inbox]');
  await page.waitForSelector('[role=tooltip]');
  await settle('[data-slot=tooltip-content]');
  const tip = await box('[data-slot=tooltip-content]');
  if (tip.left < row.right) fail(`tooltip not to the right of the rail (${tip.left} < ${row.right})`);
  await shot('sidebar-collapsed');
  await page.mouse.move(5, 5);
  await page.waitForSelector('[role=tooltip]', { state: 'detached' });
  // Ctrl+B expands it again; the rail collapses it.
  await page.keyboard.press('Control+b');
  await page.waitForFunction(() => document.querySelector('#sidebar-demo [data-slot=sidebar]').getAttribute('data-state') === 'expanded');
  if ((await page.textContent('#sidebar-state')) !== 'expanded') fail('controlled signal not updated by the hotkey');
  await page.$eval('#sidebar-demo [data-sidebar=rail]', (e) => e.click());
  if ((await state()) !== 'collapsed') fail('rail did not toggle');
  await page.keyboard.press('Control+b');
  // Below the breakpoint the panel becomes a sheet the trigger opens.
  const size = page.viewportSize();
  await page.setViewportSize({ width: 600, height: size.height });
  await page.waitForSelector('#sidebar-demo [data-slot=sidebar-container]', { state: 'detached' });
  await page.$eval('#sidebar-demo', (e) => e.scrollIntoView({ block: 'center' }));
  await page.click('#sidebar-trigger');
  await page.waitForSelector('[data-mobile=true][data-state=open]');
  await settle('[data-mobile=true]');
  const sheet = await box('[data-mobile=true]');
  if (sheet.left > 1 || Math.abs(sheet.width - 288) > 2) fail(`mobile sheet not 18rem at the start (${JSON.stringify(sheet)})`);
  await shot('sidebar-mobile');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-mobile=true]', { state: 'detached' });
  await page.setViewportSize(size);
  await page.waitForSelector('#sidebar-demo [data-slot=sidebar-container]');
  // Dark.
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  await page.$eval('#sidebar-demo', (e) => e.scrollIntoView({ block: 'center' }));
  await page.waitForTimeout(300);
  await shot('sidebar-dark');
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
});

// ---- ThemeSwitcher ----------------------------------------------------------------------------
if (await has('ThemeSwitcher')) await check('theme switcher', async () => {
  const dark = () => page.evaluate(() => document.documentElement.classList.contains('dark'));
  const checked = (sel) => page.$$eval(`${sel} [role=radio][aria-checked=true]`, (b) => b.map((x) => x.getAttribute('aria-label')));
  const shown = (sel) => page.$$eval(`${sel} [data-theme-icon]`, (s) => s.filter((x) => getComputedStyle(x).display !== 'none').map((x) => x.getAttribute('data-theme-icon')));
  // The first reading comes from the page: nothing stored = system, and the OS here is light.
  await page.waitForFunction(() => document.querySelector('#theme-switcher [aria-checked=true]'));
  if ((await checked('#theme-switcher')).join() !== 'System theme') fail('switcher did not start on system');
  if ((await shown('#theme-toggle')).join() !== 'light') fail(`toggle shows ${await shown('#theme-toggle')} on a light page`);
  // Dark from one switcher shows in all of them.
  await page.click('#theme-switcher [aria-label="Dark theme"]');
  await page.waitForFunction(() => document.documentElement.classList.contains('dark'));
  await page.waitForFunction(() => document.querySelector('#theme-switcher-nosystem [aria-label="Dark theme"]').getAttribute('aria-checked') === 'true');
  if ((await shown('#theme-toggle')).join() !== 'dark') fail('toggle did not follow to dark');
  if ((await shown('#theme-cycle')).join() !== 'dark') fail('cycle did not follow to dark');
  if ((await page.evaluate(() => localStorage.getItem('blaizio-theme'))) !== 'dark') fail('dark not persisted');
  if ((await checked('#theme-switcher')).join() !== 'Dark theme') fail(`switcher shows ${await checked('#theme-switcher')} after choosing dark`);
  await page.mouse.move(5, 5);
  await page.waitForTimeout(400);
  await page.$eval('[data-section=ThemeSwitcher]', (e) => e.scrollIntoView());
  await shot('theme-dark');
  // The flip toggle returns to light; the cycle goes light -> dark -> system.
  await page.click('#theme-toggle');
  await page.waitForFunction(() => !document.documentElement.classList.contains('dark'));
  await page.click('#theme-cycle');
  await page.waitForFunction(() => document.documentElement.classList.contains('dark'));
  await page.click('#theme-cycle');
  await page.waitForFunction(() => localStorage.getItem('blaizio-theme') === 'system');
  if (await dark()) fail('system did not resolve to the light OS');
  if ((await checked('#theme-switcher')).join() !== 'System theme') fail('switcher did not follow the cycle to system');
  // The OS flipping while on system moves every control.
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.waitForFunction(() => document.documentElement.classList.contains('dark'));
  await page.waitForFunction(() => getComputedStyle(document.querySelector('#theme-toggle [data-theme-icon=dark]')).display !== 'none');
  await page.emulateMedia({ colorScheme: 'light' });
  await page.waitForFunction(() => !document.documentElement.classList.contains('dark'));
});

// ---- Dark pass: the overlays in dark ----------------------------------------------------------
if (await has('Popover')) await check('dark pass', async () => {
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  const darkBg = async (sel) => {
    const c = await page.$eval(sel, (e) => getComputedStyle(e).backgroundColor);
    const n = c.match(/[\d.]+/g).map(Number);
    const light = c.startsWith('oklch') ? n[0] > 0.5 : n[0] + n[1] + n[2] > 300;
    if (light) fail(`${sel} is light in dark mode (${c})`);
  };
  await page.click('#open-popover');
  await page.waitForSelector('#popover-form[data-state=open]');
  await settle('#popover-form');
  await darkBg('#popover-form');
  await shot('popover-dark');
  await page.keyboard.press('Escape');
  await page.waitForSelector('#popover-form', { state: 'detached' });
  if (await has('Sheet')) {
    await page.click('#open-sheet-end');
    await page.waitForSelector('[data-testid=sheet-end][data-state=open]');
    await settle('[data-testid=sheet-end]');
    await darkBg('[data-testid=sheet-end]');
    await shot('sheet-dark');
    await page.keyboard.press('Escape');
    await page.waitForSelector('[data-testid=sheet-end]', { state: 'detached' });
  }
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
});

if (shots) await page.screenshot({ path: join(shots, 'overlay-gallery.png'), fullPage: true });
if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'overlay: failed' : 'overlay: ok');
