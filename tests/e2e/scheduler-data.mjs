// The website's /scheduler/data page: BlaizioNw.Scheduler.Data's sources part over three sources that answer
// like a slow server (site/Pages/SchedulerDataPage.cs). The loading line under the toolbar while a stretch is
// fetched, the failure toast with its reason and Retry, the Sources popover (a row per source with its colour,
// status, Load again and a switch; Load all again), Save with the count of unsaved changes (Saving, Saved, the
// JSON it sent), a save that fails (its toast, Retry), and on an iPhone 13 and a Pixel 7 by real touch: the
// Sources sheet from More, 44 px targets, Save, and no sideways scroll.
// Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/scheduler-data.mjs artifacts/site [screenshots-dir]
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
const shot = async (page, name) => { if (shots) await page.screenshot({ path: join(shots, `scheduler-data-${name}.png`) }); };
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
const step = async (name, run) => { if (process.env.ONLY && !name.includes(process.env.ONLY)) return; try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}${detail(e)} @${(e.stack.match(/scheduler-data.mjs:(\d+)/g) ?? []).join(',')}`); } };

const failToast = '[data-bz-toast]:has-text("Supplier deliveries did not load")';
const status = (p) => p.textContent('#data-status');
const sourceStatus = (p, id) => p.textContent(`[data-scheduler=sources-panel] [data-source=${id}] .bz-scheduler-hint`);
// A job's bar on screen: click it, then ArrowRight moves it on (one unsaved change).
const moveAJob = async (p) => {
  const bar = await p.waitForSelector('#data-demo .bar[aria-label^="Survey"], #data-demo .bar[aria-label^="Install"], #data-demo .bar[aria-label^="Repair"]');
  await bar.click();
  await p.keyboard.press('ArrowRight');
};

await step('desktop: loading line, failure toast and Retry, Sources, Save', async () => {
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await p.goto(base + '/scheduler/data?delay=900');
  // While the first stretch is fetched, the line under the toolbar runs; it goes once all have answered.
  await p.waitForSelector('[data-scheduler=loading]:not([hidden])', { timeout: 10000 });
  check((await p.getAttribute('[data-scheduler=loading]', 'role')) === 'progressbar', 'loading: not a progressbar');
  await shot(p, 'loading');
  await p.waitForSelector('#data-demo .bar');
  await p.waitForSelector('[data-scheduler=loading][hidden]', { state: 'attached' });
  // The supplier failed: a toast names it and why, with Retry.
  const toast = await p.waitForSelector(failToast);
  check((await toast.textContent()).includes('503'), 'failure toast: no reason');
  check(await toast.$('[data-action]'), 'failure toast: no Retry');
  await shot(p, 'failed');

  // Sources: one row per source, with its colour and what it holds; the supplier's says it failed.
  await p.click('#data-toolbar [data-scheduler=sources]');
  await p.waitForSelector('[data-scheduler=sources-panel] [data-source=supplier]');
  const rows = await p.$$eval('[data-scheduler=sources-panel] [data-source]', (r) => r.map((e) => e.dataset.source + ':' + e.querySelector('.bz-scheduler-dot').dataset.colour));
  check(rows.join() === 'jobs:1,maintenance:6,supplier:3', 'sources: rows ' + rows);
  check(/^\d[\d,]* events loaded$/.test((await sourceStatus(p, 'jobs')).trim()), 'sources: jobs status ' + await sourceStatus(p, 'jobs'));
  check((await sourceStatus(p, 'supplier')).includes('did not load'), 'sources: supplier status ' + await sourceStatus(p, 'supplier'));
  await shot(p, 'sources');
  // Load again on the supplier: it answers this time, the toast goes, the deliveries come.
  await p.click('[data-scheduler=sources-panel] [data-source=supplier] [data-scheduler=refetch]');
  await p.waitForSelector(failToast, { state: 'detached' });
  await p.waitForFunction(() => /events loaded$/.test(document.querySelector('[data-scheduler=sources-panel] [data-source=supplier] .bz-scheduler-hint')?.textContent.trim() ?? ''));
  await p.waitForSelector('#data-demo .bar[aria-label^="Delivery"]');
  // The switch: maintenance off takes its tool checks away; on brings them back.
  await p.waitForSelector('#data-demo .bar[aria-label^="Tool check"]');
  await p.click('[data-scheduler=sources-panel] [data-source=maintenance] [data-scheduler=source-switch]');
  await p.waitForFunction(() => !document.querySelector('#data-demo .bar[aria-label^="Tool check"]'));
  check((await sourceStatus(p, 'maintenance')).trim() === 'Off', 'sources: maintenance status when off');
  await p.click('[data-scheduler=sources-panel] [data-source=maintenance] [data-scheduler=source-switch]');
  await p.waitForSelector('#data-demo .bar[aria-label^="Tool check"]');
  await p.click('[data-scheduler=sources-panel] [data-scheduler=refetch-all]');
  await p.waitForSelector('[data-scheduler=loading][hidden]', { state: 'attached' });
  await p.keyboard.press('Escape');
  await p.waitForSelector('[data-scheduler=sources-panel]', { state: 'detached' });

  // Save: nothing to save at first.
  check(await p.isDisabled('#data-toolbar [data-scheduler=save]'), 'save: enabled with nothing to save');
  check(!(await p.isVisible('#data-toolbar [data-scheduler=pending]')), 'save: count shown with nothing to save');
  // A move: one unsaved change, counted on the button.
  await moveAJob(p);
  await p.waitForSelector('#data-toolbar [data-scheduler=pending]:not([hidden])');
  check((await p.textContent('#data-toolbar [data-scheduler=pending]')).trim() === '1', 'save: count after one move');
  check((await status(p)).startsWith('1 unsaved'), 'save: status ' + await status(p));
  check((await p.getAttribute('#data-toolbar [data-scheduler=save]', 'aria-label')).includes('1 unsaved'), 'save: its name');
  await shot(p, 'unsaved');
  await p.click('#data-toolbar [data-scheduler=save]');
  await p.waitForSelector('#data-toolbar [data-scheduler=save][data-state=saved]');
  check((await p.textContent('#data-sent')).includes('job-'), 'save: what it sent ' + await p.textContent('#data-sent'));
  check((await status(p)).startsWith('0 unsaved'), 'save: status after ' + await status(p));
  check(await p.isDisabled('#data-toolbar [data-scheduler=save]'), 'save: enabled after saving');

  // A save that fails: Failed, a toast with the reason and Retry; then Retry (the switch off) saves.
  await p.click('#data-save-fails');
  await moveAJob(p);
  await p.waitForSelector('#data-toolbar [data-scheduler=pending]:not([hidden])');
  await p.click('#data-toolbar [data-scheduler=save]');
  await p.waitForSelector('#data-toolbar [data-scheduler=save][data-state=failed]');
  const saveToast = await p.waitForSelector('[data-bz-toast]:has-text("Could not save")');
  check((await saveToast.textContent()).includes('409'), 'failed save: no reason in its toast');
  check((await p.textContent('#data-toolbar [data-scheduler=save]')).includes('Retry'), 'failed save: the button does not say Retry');
  await shot(p, 'save-failed');
  await p.click('#data-save-fails');
  await p.click('#data-toolbar [data-scheduler=save]');
  await p.waitForSelector('#data-toolbar [data-scheduler=save][data-state=saved]');
  check(!(await p.isVisible('#data-toolbar [data-scheduler=pending]')), 'retry save: count still shown');
  await p.close();
});

await step('the popover and the sheet show the same switches', async () => {
  // The popover (wide) and the sheet (narrow, from More) are two lists of the same sources: a switch turned in one
  // is turned in the other, also after the window changes width.
  const p = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  watch(p);
  await p.emulateMedia({ reducedMotion: 'reduce' });
  await p.goto(base + '/scheduler/data?delay=0');
  await p.waitForSelector('#data-demo .bar[aria-label^="Tool check"]');
  const sw = (where) => `${where} [data-source=maintenance] [data-scheduler=source-switch]`;
  const popover = '.bz-scheduler-sources[data-scheduler=sources-panel]';
  const sheet = '.bz-scheduler-sources-sheet[data-scheduler=sources-panel]';
  await p.click('#data-toolbar [data-scheduler=sources]');
  await p.click(sw(popover));
  await p.waitForFunction(() => !document.querySelector('#data-demo .bar[aria-label^="Tool check"]'));
  await p.keyboard.press('Escape');
  await p.waitForSelector(popover, { state: 'detached' });

  await p.setViewportSize({ width: 390, height: 844 });
  await p.click('#data-toolbar [data-scheduler=more]');
  await p.click('[data-scheduler=more-sources]');
  await p.waitForSelector(sw(sheet));
  check((await p.getAttribute(sw(sheet), 'aria-checked')) === 'false', 'sheet: maintenance still on after the popover turned it off');
  check((await p.textContent(`${sheet} [data-source=maintenance] .bz-scheduler-hint`)).trim() === 'Off', 'sheet: maintenance status');
  await p.click(sw(sheet));
  await p.waitForSelector('#data-demo .bar[aria-label^="Tool check"]');
  await p.click(`${sheet} [data-scheduler=sheet-close]`);
  await p.waitForSelector(sheet, { state: 'detached' });

  await p.setViewportSize({ width: 1440, height: 900 });
  await p.click('#data-toolbar [data-scheduler=sources]');
  await p.waitForSelector(sw(popover));
  check((await p.getAttribute(sw(popover), 'aria-checked')) === 'true', 'popover: maintenance still off after the sheet turned it on');
  await p.close();
});

for (const device of PHONES) {
  await step(`${device}: the Sources sheet from More, Retry and Save by touch`, async () => {
    const tag = device.replace(/\s+/g, '-').toLowerCase();
    const context = await browser.newContext({ ...devices[device], reducedMotion: 'reduce' });
    const p = await context.newPage();
    watch(p);
    const t = await touchOn(context, p);
    await p.goto(base + '/scheduler/data?delay=300');
    await p.waitForSelector('#data-demo .bar');
    await p.waitForSelector(failToast);
    const side = await sideways(p);
    check(side.over <= 0, `${device}: the page scrolls sideways ${side.over}px: ${side.who}`);
    // Sources sits in More on a phone; its sheet has rows a thumb can use (the sheet's own close is shared by every
    // sheet, and Back, the backdrop and a swipe close it too).
    check(!(await p.isVisible('#data-toolbar [data-scheduler=sources]')), `${device}: Sources popover button shown on a phone`);
    await t.tapOn('#data-toolbar [data-scheduler=more]');
    await t.tapOn('[data-scheduler=more-sources]');
    await p.waitForSelector('[role=dialog][data-scheduler=sources-panel] [data-source=supplier]');
    await still(p);
    const small = await p.$$eval('[role=dialog][data-scheduler=sources-panel] button, [role=dialog][data-scheduler=sources-panel] [role=switch]', (b) => b
      .filter((e) => e.getBoundingClientRect().width > 0 && e.dataset.scheduler !== 'sheet-close')
      // A switch keeps its look: its hit area (::after) is what grows to 44 px.
      .filter((e) => { const r = e.getBoundingClientRect(), a = getComputedStyle(e, '::after'); const w = Math.max(r.width, parseFloat(a.width) || 0), h = Math.max(r.height, parseFloat(a.height) || 0); return w < 43.5 || h < 43.5; })
      .map((e) => `${e.dataset.scheduler ?? e.tagName} ${e.getBoundingClientRect().width.toFixed(0)}x${e.getBoundingClientRect().height.toFixed(0)}`));
    check(small.length === 0, `${device}: small targets in the Sources sheet: ${small}`);
    if (shots) await p.screenshot({ path: join(shots, `scheduler-data-${tag}-sources.png`) });
    await t.tapOn('[role=dialog][data-scheduler=sources-panel] [data-source=supplier] [data-scheduler=refetch]');
    await p.waitForSelector(failToast, { state: 'detached' });
    await t.tapOn('[data-scheduler=sheet-close]');
    await p.waitForSelector('[role=dialog][data-scheduler=sources-panel]', { state: 'detached' });
    // Save stays on the toolbar (not in More).
    await p.waitForSelector('#data-demo .bar[aria-label^="Delivery"]');
    check(await p.isVisible('#data-toolbar [data-scheduler=save]'), `${device}: no Save on the toolbar`);
    await context.close();
  });
}

check(errors.length === 0, 'console errors:\n' + errors.slice(0, 8).join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'scheduler-data: failed' : 'scheduler-data: ok');
