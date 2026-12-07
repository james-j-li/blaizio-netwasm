// The website (site/): landing, the components index, a component page with its Preview and Code
// tabs, search (Ctrl+K) and the phone menu. Usage (from the repo root):
//   dotnet publish site -c Debug -o artifacts/site
//   node tests/e2e/site.mjs artifacts/site [screenshots-dir]
// Unknown paths are answered with 404.html (or index.html), as GitHub Pages does.
// SITE_BASE=/blaizio-netwasm serves it under that path, with <base href> rewritten as the Pages
// workflow does, to prove nothing assumes the site is at the root.
import { createServer } from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const root = process.argv[2] ?? 'artifacts/site';
const shots = process.argv[3];
const prefix = (process.env.SITE_BASE ?? '').replace(/\/$/, '');
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml', '.txt': 'text/plain' };

const exists = async (p) => { try { return (await stat(p)).isFile(); } catch { return false; } };
const server = createServer(async (req, res) => {
  let path = decodeURIComponent(new URL(req.url, 'http://x').pathname);
  if (prefix) {
    if (path !== prefix && !path.startsWith(prefix + '/')) { res.writeHead(404).end(); return; }
    path = path.slice(prefix.length) || '/';
  }
  if (path.endsWith('/')) path += 'index.html';
  let file = join(root, path);
  if (!(await exists(file)) && !extname(path) && (await exists(file + '.html'))) file += '.html';
  if (!(await exists(file))) {
    if (extname(path)) { res.writeHead(404).end(); return; }
    file = (await exists(join(root, '404.html'))) ? join(root, '404.html') : join(root, 'index.html');
  }
  let body = await readFile(file);
  if (prefix && extname(file) === '.html') body = body.toString().replace('<base href="/" />', `<base href="${prefix}/" />`);
  res.writeHead(200, { 'content-type': types[extname(file)] ?? 'application/octet-stream' }).end(body);
}).listen(0);
const base = `http://127.0.0.1:${server.address().port}${prefix}`;

const browser = await chromium.launch();
const errors = [];
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const check = (ok, msg) => { if (!ok) fail(msg); };
const watch = (page) => {
  // With where it came from, so a CI log points at the script.
  page.on('console', (m) => {
    if (m.type() !== 'error') return;
    const at = m.location();
    errors.push(`${m.text()}${at?.url ? ` (${at.url}:${at.lineNumber}:${at.columnNumber})` : ''}`);
  });
  page.on('pageerror', (e) => errors.push(`${e.message} ${(e.stack ?? '').split('\n')[1]?.trim() ?? ''}`));
};
const shot = async (page, name, full = false) => { if (shots) await page.screenshot({ path: join(shots, `site-${name}.png`), fullPage: full }); };
const both = async (page, name, full = false) => {
  if (!shots) return;
  await shot(page, name + '-light', full);
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  await page.waitForTimeout(150);
  await shot(page, name + '-dark', full);
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
};
const step = async (name, run) => { try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}`); } };

// ---- desktop --------------------------------------------------------------------------------------
const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
watch(page);

await step('landing', async () => {
  await page.goto(base + '/');
  await page.waitForSelector('#showcase [data-slot=card]');
  check((await page.title()).startsWith('BlaizioNw'), 'landing: title');
  check((await page.$$('#showcase [data-slot=card]')).length >= 6, 'landing: showcase cards');
  await both(page, 'landing', true);

  // The showcase is live: the switch flips, the sign-up button answers, the tabs switch.
  const sw = page.locator('#showcase [role=switch]').first();
  const before = await sw.getAttribute('aria-checked');
  await sw.click();
  check((await sw.getAttribute('aria-checked')) !== before, 'landing: switch did not flip');
  await page.fill('#signup-name', 'Ada');
  await page.click('#showcase button:has-text("Create account")');
  await page.waitForSelector('#showcase button:has-text("Welcome, Ada!")');
  await page.click('#showcase [role=tab]:has-text("Sync")');
  await page.waitForSelector('#showcase [role=progressbar]');
});

await step('index', async () => {
  await page.click('#cta-components');
  await page.waitForSelector('#components-grid [data-component]');
  check(new URL(page.url()).pathname === prefix + '/components', 'cta: did not go to /components');
  const total = (await page.$$('#components-grid [data-component]')).length;
  check(total >= 77, `index: ${total} cards`);
  const filter = page.locator('#components-filter input, input#components-filter').first();
  await filter.fill('date');
  await page.waitForFunction(() => document.querySelectorAll('#components-grid [data-component]').length < 10);
  const dated = await page.$$eval('#components-grid [data-component]', (els) => els.map((e) => e.dataset.component));
  check(dated.includes('input-date'), 'index: filter lost input-date: ' + dated);
  await filter.fill('');
  await page.click('[data-category=Overlays]');
  await page.waitForFunction(() => document.querySelectorAll('#components-grid [data-component]').length < 20);
  check((await page.$$eval('#components-grid [data-component]', (els) => els.map((e) => e.dataset.component))).includes('dialog'), 'index: Overlays lost dialog');
  await page.waitForTimeout(250); // the chips' colour transition
  await shot(page, 'index');
});

await step('component page', async () => {
  await page.click('#components-grid [data-component=dialog]');
  await page.waitForSelector('#main h1:has-text("Dialog")');
  check((await page.title()).startsWith('Dialog'), 'dialog page: title');
  check((await page.getAttribute('aside a[aria-current=page]', 'href'))?.endsWith('/components/dialog'), 'dialog page: sidebar not marking the page');
  // The live preview works...
  await page.click('#open-dialog');
  await page.waitForSelector('[role=dialog][data-state=open]');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[role=dialog]', { state: 'detached' });
  // ...and Code loads the real source.
  await page.click('#demo-0 [role=tab]:has-text("Code")');
  await page.waitForFunction(() => document.querySelector('#demo-0 [data-slot=code-block-content]')?.textContent.includes('internal static class DialogSection'));
  // Numbered lines are a grid (number | code); a site utility once out-ranked that and ran them together.
  check((await page.$eval('#demo-0 .bz-code-block-line', (e) => getComputedStyle(e).display)) === 'grid', 'code: line numbers not in their own column');
  await both(page, 'dialog-code');
  await page.click('#demo-0 [role=tab]:has-text("Preview")');
  await page.click('#main a:has-text("Next")');
  await page.waitForSelector('#main h1:has-text("Direction")');
});

await step('search', async () => {
  await page.keyboard.press('Control+k');
  await page.waitForSelector('[role=dialog] input[role=combobox]');
  await page.keyboard.type('color pick');
  // Enter picks the highlighted row; the palette's script is loaded on first open, so wait for the
  // highlight (as a user would see it) before pressing it.
  await page.waitForSelector('[role=dialog] [role=option][data-value="Color Picker"][aria-selected=true]');
  await page.keyboard.press('Enter');
  await page.waitForSelector('#main h1:has-text("Color Picker")');
  check(new URL(page.url()).pathname === prefix + '/components/color-picker', 'search: wrong page ' + page.url());
});

await step('deep links', async () => {
  await page.goto(base + '/components/table');
  await page.waitForSelector('#main h1:has-text("Table")');
  check((await page.$$('#main [id^=demo-][role], #main [id^=demo-]')).length >= 2, 'table page: expected two demos');
  await page.goto(base + '/nope');
  await page.waitForSelector('h1:has-text("This page does not exist")');
});

await step('scheduler', async () => {
  // Reached from the landing page's family section, as a reader would.
  await page.goto(base + '/');
  await page.click('main a:has-text("Try it live")');
  await page.waitForSelector('#scheduler-demo .bar');
  check(new URL(page.url()).pathname === prefix + '/scheduler', 'scheduler: wrong page ' + page.url());
  check((await page.title()).startsWith('Scheduler'), 'scheduler: title');
  check((await page.getAttribute('header nav a[href$="scheduler"]', 'class'))?.includes('text-foreground'), 'scheduler: nav not marking the page');
  // It takes the site's theme: its surface and accent are the theme's own tokens.
  const theme = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const s = getComputedStyle(v), root = getComputedStyle(document.documentElement);
    const probe = document.createElement('div');
    probe.style.background = root.getPropertyValue('--background');
    document.body.append(probe);
    const bg = getComputedStyle(probe).backgroundColor;
    probe.remove();
    return { surface: s.backgroundColor, bg, accent: s.getPropertyValue('--tl-accent').trim() };
  });
  check(theme.surface === theme.bg, `scheduler: surface ${theme.surface} is not the theme's ${theme.bg}`);
  check(theme.accent.length > 0, 'scheduler: --tl-accent empty');
  await page.waitForTimeout(200);
  await both(page, 'scheduler');

  // Drag a bar one day to the right: the edit lands, and Undo names it.
  check(await page.isDisabled('#scheduler-undo'), 'scheduler: undo enabled before any edit');
  const vp = await page.$eval('#scheduler-demo .tl-viewport', (v) => { const r = v.getBoundingClientRect(); return { l: r.left + 230, r: r.right - 160, t: r.top + 60, b: r.bottom - 20 }; });
  const boxes = await page.$$eval('#scheduler-demo .bar', (bars) => bars.map((b) => { const r = b.getBoundingClientRect(); return { x: r.left, y: r.top, w: r.width, h: r.height }; }));
  const bar = boxes.find((b) => b.x > vp.l && b.x + b.w < vp.r && b.y > vp.t && b.y + b.h < vp.b && b.w > 30);
  check(bar, 'scheduler: no bar fully on screen to drag');
  const x = bar.x + Math.min(12, bar.w / 3), y = bar.y + bar.h / 2;
  await page.mouse.move(x, y);
  await page.mouse.down();
  for (let i = 1; i <= 8; i++) await page.mouse.move(x + i * 12, y);
  await page.mouse.up();
  await page.waitForFunction(() => !document.querySelector('#scheduler-undo').disabled);
  check((await page.getAttribute('#scheduler-undo', 'title'))?.includes('Move'), 'scheduler: undo does not name the move');

  // Level, then undo it.
  await page.click('#scheduler-level');
  await page.waitForFunction(() => /Levelled|Nothing overlaps/.test(document.querySelector('#scheduler-status').textContent));
  check((await page.textContent('#scheduler-status')).includes('· 0 overlapping'), 'scheduler: overlaps left after Level');
  await page.click('#scheduler-undo');
  await page.waitForFunction(() => !document.querySelector('#scheduler-status').textContent.includes('· 0 overlapping'));

  // Weeks zoom is drawn on the canvas.
  await page.click('[data-zoom=Weeks]');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-overview')?.style.display === 'block');
  await page.waitForTimeout(150);
  await both(page, 'scheduler-weeks');

  // Leaving the page detaches it: another page's keys are its own.
  await page.click('header nav a[href$="components"]');
  await page.waitForSelector('#components-grid');
});

// ---- phone ----------------------------------------------------------------------------------------
const phone = await browser.newPage({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
watch(phone);
await step('phone', async () => {
  await phone.goto(base + '/components/button');
  await phone.waitForSelector('#main h1:has-text("Button")');
  check(!(await phone.isVisible('aside')), 'phone: sidebar should be hidden');
  await phone.click('#site-menu');
  await phone.waitForSelector('[role=dialog] nav[aria-label=Components]');
  await phone.waitForTimeout(500); // the sheet's slide-in
  await shot(phone, 'phone-menu');
  await phone.click('[role=dialog] a:has-text("Tabs")');
  await phone.waitForSelector('#main h1:has-text("Tabs")');
  await phone.waitForSelector('[role=dialog]', { state: 'detached' });
  await phone.goto(base + '/');
  await phone.waitForSelector('#showcase [data-slot=card]');
  await shot(phone, 'phone-landing', true);
});

if (errors.length) fail('console errors:\n' + [...new Set(errors)].join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'site: failed' : 'site: ok');
