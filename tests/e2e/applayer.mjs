// Browser checks for the app layer (the components beyond upstream: app shell, palette, nav tabs,
// stat card, status, banner, description list, stepper, timeline, segmented control, filter bar,
// notification center, theme presets): what unit tests cannot see - keyboard focus, the dropdown
// sub-menus, the preset reaching <html>, layout in light and dark. Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/applayer.mjs artifacts/gallery [screenshots-dir]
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
const context = await browser.newContext({ viewport: { width: 1100, height: 850 } });
const page = await context.newPage();
const errors = [];
page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', (e) => errors.push(String(e)));
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const text = (sel) => page.locator(sel).first().innerText();
const attr = (sel, name) => page.locator(sel).first().getAttribute(name);
const expect = async (what, actual, wanted) => {
  const value = await actual;
  if (value !== wanted) fail(`${what}: got ${JSON.stringify(value)}, wanted ${JSON.stringify(wanted)}`);
};
const until = async (what, fn) => {
  try { await page.waitForFunction(fn, null, { timeout: 4000 }); } catch { fail(what); }
};

await page.goto(url);
await page.waitForSelector('[data-section="App Shell"]');

// App shell: rows switch the page, Ctrl+B collapses to the icon rail and back.
await page.click('[data-testid=shell-row-inbox]');
await expect('shell row became current', attr('[data-testid=shell-row-inbox]', 'aria-current'), 'page');
await expect('top bar follows the row', text('#shell-active'), 'Inbox');
await page.click('#app-shell-demo [data-slot=top-bar] [data-sidebar=trigger]');
await until('the shell did not collapse to icons', () => document.querySelector('#app-shell-demo [data-slot=sidebar]')?.dataset.state === 'collapsed');
await page.click('#app-shell-demo [data-slot=top-bar] [data-sidebar=trigger]');
await until('the shell did not expand again', () => document.querySelector('#app-shell-demo [data-slot=sidebar]')?.dataset.state === 'expanded');

// Nav tabs inside the page header switch locally.
await page.click('#app-shell-demo [data-slot=nav-tab] >> text=Insights');
await until('page header tabs did not switch', () => document.querySelector('#app-shell-demo')?.textContent.includes('Tab: insights'));

// Command palette: opens from the trigger, filters, Enter runs the highlighted command.
await page.click('#palette-trigger');
await page.waitForFunction(() => document.activeElement?.matches('[data-slot=command-palette] input'));
await page.waitForSelector('[data-slot=command-palette] [data-slot=palette-item][data-selected]');
await page.keyboard.type('invite');
await until('the palette did not filter', () => [...document.querySelectorAll('[data-slot=command-palette] [data-slot=palette-item]')].filter((e) => !e.hidden).length === 1);
await until('the match is not highlighted', () => document.querySelector('[data-slot=command-palette] [data-slot=palette-item][data-selected]')?.textContent.includes('Invite'));
await page.keyboard.press('Enter');
await expect('palette ran the command', text('#palette-last'), 'Invite teammate');
await page.click('#palette-trigger');
await until('recent group missing on reopen', () => document.querySelector('[data-slot=palette-recent]')?.textContent.includes('Invite teammate'));
await page.keyboard.press('Escape');
await page.click('#shortcuts-trigger');
await until('shortcuts sheet did not open', () => document.querySelectorAll('[data-slot=shortcuts-dialog] li').length === 6);
await page.keyboard.press('Escape');

// Segmented control: arrows move the choice and the focus, Home / End jump.
await page.click('#segmented-view [data-value=list]');
await page.keyboard.press('ArrowRight');
await expect('arrow moved the view', text('#segmented-value'), 'board · 7d');
await until('focus did not follow the arrow', () => document.activeElement?.dataset.value === 'board');
await page.keyboard.press('End');
await expect('End jumped to the last', text('#segmented-value'), 'timeline · 7d');

// Stepper: Continue and Back move the current step; a done step is a button that goes back.
await page.click('#stepper-next');
await expect('stepper advanced', page.locator('#stepper [data-slot=stepper-step]').nth(2).getAttribute('data-state'), 'current');
await page.click('#stepper [data-slot=stepper-step]:first-child button');
await expect('stepper went back to the first step', page.locator('#stepper [data-slot=stepper-step]').first().getAttribute('data-state'), 'current');

// Filter bar: Filter > Owner > Ada adds a chip and narrows the list; Clear empties it.
await expect('starts with one chip', page.locator('#filter-bar [data-slot=filter-chip]').count(), 1);
await page.click('#filter-bar [data-slot=filter-add]');
await page.hover('[data-filter-field=owner]');
await page.click('[data-filter-option=Grace]');
await page.keyboard.press('Escape');
await until('owner chip missing', () => document.querySelectorAll('#filter-bar [data-slot=filter-chip]').length === 2);
await expect('list narrowed to Grace in progress', page.locator('#filter-results li').count(), 1);
await page.click('#filter-bar [data-slot=filter-clear]');
await expect('cleared list shows every issue', page.locator('#filter-results li').count(), 4);

// Notification center: a new one raises the count, opening one marks it read.
await expect('unread count', text('#notifications [data-slot=notification-count]'), '2');
await page.click('#notify');
await expect('count after a new notification', text('#notifications [data-slot=notification-count]'), '3');
await page.click('#notifications [data-slot=notification-trigger]');
await page.click('[data-slot=notification-mark-all]');
await expect('all read', page.locator('#notifications [data-slot=notification-count]').count(), 0);
await page.keyboard.press('Escape');

// Banner: dismissing takes it away.
await page.click('#banner-primary [data-slot=banner-close]');
await expect('banner dismissed', page.locator('#banner-primary').count(), 0);

// Theme presets: Nova Calm puts preset-calm on <html> and is remembered; Nova takes it off.
const primaryBefore = await page.evaluate(() => getComputedStyle(document.documentElement).getPropertyValue('--background').trim());
await page.click('#preset-switcher [data-value=calm]');
await until('preset-calm not on <html>', () => document.documentElement.classList.contains('preset-calm'));
await expect('preset remembered', page.evaluate(() => localStorage.getItem('blaizio-preset')), 'calm');
const primaryAfter = await page.evaluate(() => getComputedStyle(document.documentElement).getPropertyValue('--background').trim());
if (primaryBefore === primaryAfter) fail('Nova Calm did not change --background');

if (shots) {
  for (const theme of ['light', 'dark']) {
    await page.evaluate((t) => document.documentElement.classList.toggle('dark', t === 'dark'), theme);
    for (const section of ['App Shell', 'Stat Card', 'Status', 'Timeline', 'Stepper', 'Theme Presets']) {
      await page.locator(`[data-section="${section}"]`).screenshot({ path: `${shots}/applayer-${section.replace(/\s+/g, '-').toLowerCase()}-calm-${theme}.png` });
    }
  }
}

await page.click('#preset-switcher [data-value=nova]');
await until('preset-calm still on <html>', () => !document.documentElement.classList.contains('preset-calm'));

if (errors.length) fail('console errors:\n  ' + errors.join('\n  '));
await browser.close();
server.close();
if (!process.exitCode) console.log('applayer: all checks passed');
