// The website's example app (/examples/dashboard): the app shell built from BlaizioNw - routed
// sidebar, breadcrumb, Ctrl/Cmd+K palette, "?" shortcuts, Ctrl/Cmd+B, settings tabs as routes, the
// Nova Calm preset - on a desktop and on a phone. Usage (from the repo root):
//   dotnet publish site -c Debug -o artifacts/site && cp artifacts/site/index.html artifacts/site/404.html
//   node tests/e2e/example.mjs artifacts/site [screenshots-dir]
// SITE_BASE=/blaizio-netwasm serves it under that path, as site.mjs does.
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
const watch = (page) => {
  page.on('console', (m) => {
    if (m.type() !== 'error') return;
    const at = m.location();
    errors.push(`${m.text()}${at?.url ? ` (${at.url}:${at.lineNumber}:${at.columnNumber})` : ''}`);
  });
  page.on('pageerror', (e) => errors.push(`${e.message}\n    ${(e.stack ?? '').split('\n').slice(1, 4).join('\n    ')}`));
  // A script that fails to parse has no stack: the protocol still knows its URL and line.
  page.context().newCDPSession(page).then(async (cdp) => {
    cdp.on('Runtime.exceptionThrown', ({ exceptionDetails: d }) => {
      if (/SyntaxError/.test(d.exception?.description ?? d.text)) {
        console.log(`syntax error at ${d.url || '(inline)'}:${d.lineNumber}:${d.columnNumber}: ${(d.exception?.description ?? d.text).split('\n')[0]}`);
      }
    });
    await cdp.send('Runtime.enable');
  }).catch(() => {});
};
// What was on screen when a step failed: the path, open layers and the focused element, so a CI log
// says why a click or a wait timed out.
const state = (page) => page.evaluate(() => {
  const d = (e) => e ? `${e.tagName.toLowerCase()}${e.id ? '#' + e.id : ''}${e.dataset?.slot ? `[data-slot=${e.dataset.slot}]` : ''}` : 'none';
  const open = [...document.querySelectorAll('[role=dialog], [role=menu], [data-state=open]')].slice(0, 8).map(d).join(', ');
  return `path=${location.pathname} html.class="${document.documentElement.className}" focus=${d(document.activeElement)} open=[${open}]`;
}).catch((e) => `(no state: ${e.message.split('\n')[0]})`);
// The first line of a Playwright error becomes the FAIL line (an annotation in CI); the rest, the
// call log of what it tried and waited for, is printed under it so the log says why it timed out.
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
let current;
const step = async (name, run, page = current) => {
  try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}\n    ${await state(page)}${detail(e)}`); }
};
const shot = async (page, name) => { if (shots) await page.screenshot({ path: join(shots, `example-${name}.png`) }); };
const path = (page) => new URL(page.url()).pathname.slice(prefix.length);
const row = (label) => `[data-slot=sidebar] [data-sidebar=menu-button]:has-text("${label}")`;

// ---- desktop --------------------------------------------------------------------------------------
const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
watch(page);
current = page;

await step('overview loads with the shell', async () => {
  await page.goto(`${base}/examples/dashboard`);
  await page.waitForSelector('#dashboard-stats [data-slot=stat-card]');
  if ((await page.locator('#dashboard-stats [data-slot=stat-card]').count()) !== 4) fail('overview: not 4 stat cards');
  if ((await page.locator(row('Overview')).getAttribute('aria-current')) !== 'page') fail('overview row not current');
  if ((await page.locator('[data-slot=site-header], header.sticky.top-0.z-40').count()) !== 0) fail('the site header shows inside the example');
  await shot(page, 'overview-light');
});

await step('overview: the schedule card', async () => {
  // Built after the first paint (a skeleton first), read-only, navigation and zoom only. In the prerendered page its
  // bars are in the HTML (InitialViewport): wait for the app's, once the page has measured the timeline.
  await page.waitForSelector('#dashboard-schedule .tl-viewport:not([data-initial]) .bar', { timeout: 20000 });
  await page.$eval('#dashboard-schedule', (e) => e.scrollIntoView({ block: 'center' }));
  const tools = await page.$$eval('#dashboard-schedule [data-slot=scheduler-toolbar] [data-scheduler]', (els) => [...new Set(els.map((e) => e.dataset.scheduler))]);
  for (const part of ['today', 'earlier', 'later', 'zoom-menu']) if (!tools.includes(part)) fail('schedule card: no ' + part);
  for (const part of ['find', 'filter', 'view', 'undo', 'level']) if (tools.includes(part)) fail('schedule card: shows ' + part);
  if ((await page.$eval('#dashboard-schedule .tl-body', (b) => b.dataset.readonly)) !== 'true') fail('schedule card: not read-only');
  if (await page.$('#dashboard-schedule .tl-minimap-row:not(.off)')) fail('schedule card: shows a minimap');
  const href = await page.getAttribute('#dashboard-schedule a[data-dashboard=open-scheduler]', 'href');
  if (!href?.endsWith('/scheduler')) fail('schedule card: Open scheduler goes to ' + href);
  await shot(page, 'overview-schedule');
});

await step('sidebar navigates and the trail follows', async () => {
  await page.click(row('Issues'));
  await page.waitForSelector('#issue-list');
  if (path(page) !== '/examples/dashboard/issues') fail(`issues path: ${path(page)}`);
  if ((await page.locator(row('Issues')).getAttribute('aria-current')) !== 'page') fail('issues row not current');
  if ((await page.locator(row('Overview')).getAttribute('aria-current')) !== null) fail('overview row still current');
  const crumb = await page.locator('[data-slot=top-bar] [aria-current=page]').first().innerText();
  if (crumb !== 'Issues') fail(`trail: ${crumb}`);
});

await step('issues filter and switch to the board', async () => {
  await page.fill('#issues-filters input', 'safari');
  await page.waitForFunction(() => document.querySelectorAll('#issue-list li').length === 1);
  await page.fill('#issues-filters input', '');
  await page.click('#issues-filters [role=radio][aria-label=Board]');
  await page.waitForSelector('#issue-board');
  await shot(page, 'issues-board-light');
});

await step('Ctrl+K opens the palette and Enter goes to Billing', async () => {
  await page.locator('main').first().click({ position: { x: 600, y: 600 } });
  await page.keyboard.press('Control+k');
  // The dialog moves focus into its field once it has rendered: wait for that, or the first keys
  // land on the page behind it.
  await page.waitForFunction(() => document.activeElement?.matches('[data-slot=command-palette] input'));
  // The list's keyboard script is ready once it has highlighted the first row.
  await page.waitForSelector('[data-slot=command-palette] [data-slot=palette-item][data-selected]');
  await page.keyboard.type('billing');
  await page.waitForSelector('[data-slot=command-palette] [data-slot=palette-item][data-selected]:has-text("Billing")');
  await page.keyboard.press('Enter');
  await page.waitForSelector('#upgrade-flow');
  if (path(page) !== '/examples/dashboard/settings/billing') fail(`billing path: ${path(page)}`);
  if ((await page.locator('#settings-tabs [data-slot=nav-tab]:has-text("Billing")').getAttribute('aria-current')) !== 'page') fail('billing tab not current');
  if ((await page.locator(row('Settings')).getAttribute('aria-current')) !== 'page') fail('settings row not current on a sub-page');
});

await step('settings tabs are routes', async () => {
  await page.click('#settings-tabs [data-slot=nav-tab]:has-text("Members")');
  await page.waitForURL(/settings\/members$/);
  await page.goBack();
  await page.waitForSelector('#upgrade-flow');
});

await step('? opens the shortcuts sheet', async () => {
  await page.locator('main').first().click({ position: { x: 600, y: 600 } });
  await page.keyboard.press('Shift+?');
  await page.waitForSelector('[data-slot=shortcuts-dialog]');
  await page.keyboard.press('Escape');
});

await step('Ctrl+B collapses the sidebar to icons', async () => {
  await page.keyboard.press('Control+b');
  await page.waitForFunction(() => document.querySelector('[data-slot=sidebar][data-state]')?.dataset.state === 'collapsed');
  await shot(page, 'collapsed-light');
  await page.keyboard.press('Control+b');
  await page.waitForFunction(() => document.querySelector('[data-slot=sidebar][data-state]')?.dataset.state === 'expanded');
});

await step('Nova Calm, light and dark', async () => {
  await page.click(row('Overview'));
  await page.waitForSelector('#dashboard-stats');
  await page.click('[data-slot=preset-switcher] [data-value=calm]');
  await page.waitForFunction(() => document.documentElement.classList.contains('preset-calm'));
  await shot(page, 'overview-calm-light');
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  await page.waitForTimeout(150);
  await shot(page, 'overview-calm-dark');
  await page.click('[data-slot=preset-switcher] [data-value=nova]');
  await page.waitForFunction(() => !document.documentElement.classList.contains('preset-calm'));
  await shot(page, 'overview-dark');
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
});

await step('a deep link opens the page directly', async () => {
  await page.goto(`${base}/examples/dashboard/projects`);
  await page.waitForSelector('#project-grid');
  if ((await page.locator(row('Projects')).getAttribute('aria-current')) !== 'page') fail('projects row not current on a deep link');
});

// ---- phone ----------------------------------------------------------------------------------------
const phone = await browser.newPage({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
watch(phone);
current = phone;
await step('phone: bottom bar instead of the sidebar', async () => {
  await phone.goto(`${base}/examples/dashboard`);
  await phone.waitForSelector('[data-slot=bottom-nav]');
  // Nothing may push the page wider than the phone: a sideways scroll also moves the fixed bottom bar.
  const wide = await phone.evaluate(() => {
    const w = document.documentElement.clientWidth;
    if (document.documentElement.scrollWidth <= w) return null;
    const d = (el) => `${el.tagName.toLowerCase()}${el.id ? '#' + el.id : ''}${el.dataset?.slot ? `[data-slot=${el.dataset.slot}]` : ''}.${[...el.classList].slice(0, 4).join('.')}`;
    // The outermost elements that reach past the edge, not each of their children.
    const over = [...document.body.querySelectorAll('*')].filter((el) => el.getBoundingClientRect().right > w + 1);
    const top = over.filter((el) => !over.includes(el.parentElement)).slice(0, 4);
    return `scrollWidth ${document.documentElement.scrollWidth} > ${w}: ${top.map((el) => `${d(el)} (${Math.round(el.getBoundingClientRect().right)})`).join(', ')}`;
  });
  if (wide) fail(`phone: the page scrolls sideways, ${wide}`);
  if (!(await phone.locator('[data-slot=bottom-nav]').isVisible())) fail('bottom nav hidden on a phone');
  await phone.click('[data-slot=bottom-nav-item]:has-text("Activity")');
  await phone.waitForURL(/\/activity$/);
  if ((await phone.locator('[data-slot=bottom-nav-item]:has-text("Activity")').getAttribute('aria-current')) !== 'page') fail('bottom nav item not current');
  await shot(phone, 'phone-activity-light');
  await phone.click('[data-slot=top-bar] [data-sidebar=trigger]');
  await phone.waitForSelector('[data-mobile=true][data-slot=sidebar]');
  await shot(phone, 'phone-menu-light');
});

if (errors.length) fail('console errors:\n  ' + errors.join('\n  '));
await browser.close();
server.close();
if (!process.exitCode) console.log('example: all checks passed');
