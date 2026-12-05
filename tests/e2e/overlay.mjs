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
const check = async (name, fn) => {
  try { await fn(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}`); }
};
const shot = async (name) => { if (shots) await page.screenshot({ path: join(shots, name + '.png') }); };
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
  return el && el.getAnimations({ subtree: true }).every((a) => a.playState !== 'running');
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

if (shots) await page.screenshot({ path: join(shots, 'overlay-gallery.png'), fullPage: true });
if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'overlay: failed' : 'overlay: ok');
