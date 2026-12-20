// Smoke check for samples/Ssr (CI runs it after building the sample; not part of tests/e2e, which runs
// against the gallery and the site). Start the server first:
//   dotnet run --project samples/Ssr/Ssr.Server --urls http://127.0.0.1:5190
//   node samples/Ssr/smoke.mjs http://127.0.0.1:5190
// Checks: the page's HTML has the server-rendered content before any script runs (JavaScript off); after
// hydration a button works and the dialog opens; the orders page hydrates from the data sent with the
// page (no /api/orders request) and shows the grid; the schedule page (BlaizioNw.Scheduler's chrome around the
// timeline, and the calendar) has that request's team's bars in its HTML, opened on today, hydration keeps every
// one of them with no warning, a drag works after the start, and ten requests at once each get their own team.
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const origin = process.argv[2] ?? 'http://127.0.0.1:5190';
let failed = 0;
const check = (ok, what) => { console.log(`${ok ? 'PASS' : 'FAIL'} ${what}`); if (!ok) failed++; };

const browser = await chromium.launch();
try {
  // 1. Without JavaScript: only the server's HTML.
  const noJs = await browser.newContext({ javaScriptEnabled: false });
  const raw = await noJs.newPage();
  await raw.goto(origin + '/');
  check((await raw.locator('#title').textContent()) === 'Rendered on the server', 'home: server HTML has the heading without JavaScript');
  check((await raw.locator('#count').textContent())?.includes('Clicked 0 times'), 'home: server HTML has the button');
  await raw.goto(origin + '/orders');
  check(await raw.locator('#orders [role=grid], #orders [role=treegrid]').count() > 0, 'orders: server HTML has the grid');
  await noJs.close();

  // 2. With JavaScript: hydrate, then interact.
  const context = await browser.newContext();
  const page = await context.newPage();
  const warnings = [];
  page.on('console', (m) => { if (m.type() === 'warning' || m.type() === 'error') warnings.push(m.text()); });
  await page.goto(origin + '/');
  await page.waitForFunction(() => document.documentElement.dataset.ready === 'true', null, { timeout: 60_000 });
  await page.locator('#count').click();
  await page.waitForFunction(() => document.querySelector('#count')?.textContent?.includes('Clicked 1 times'), null, { timeout: 10_000 }).catch(() => {});
  check((await page.locator('#count').textContent())?.includes('Clicked 1 times'), 'home: the button works after hydration');
  await page.locator('#open-dialog').click();
  check(await page.locator('[role=dialog]').isVisible({ timeout: 5_000 }).catch(() => false), 'home: the dialog opens after hydration');

  const api = [];
  page.on('request', (r) => { if (r.url().includes('/api/orders')) api.push(r.url()); });
  await page.goto(origin + '/orders');
  await page.waitForFunction(() => document.documentElement.dataset.ready === 'true', null, { timeout: 60_000 });
  await page.waitForTimeout(500);
  check(await page.locator('#orders').isVisible(), 'orders: the grid is shown after hydration');
  check(api.length === 0, `orders: hydration used the data sent with the page (${api.length} API requests)`);
  console.log(`console warnings/errors: ${warnings.length}${warnings.length ? '\n  ' + warnings.slice(0, 5).join('\n  ') : ''}`);
  await context.close();

  // 3. The schedule: the request's own bars in the server's HTML, in the timeline's visible box (it opens on today).
  const plain = await browser.newContext({ javaScriptEnabled: false, viewport: { width: 1280, height: 900 } });
  const html = await plain.newPage();
  await html.goto(origin + '/schedule?team=2');
  check((await html.locator('#title').textContent())?.startsWith('Team 2:'), 'schedule: server HTML names the team');
  const htmlBars = await html.locator('#timeline .tl-body .bar').count();
  check(htmlBars > 0, `schedule: server HTML has the timeline's bars (${htmlBars})`);
  const names = await html.locator('#timeline .tl-labels').textContent();
  check(names.includes('Ada B') && !names.includes('Ada A'), 'schedule: server HTML has team 2\'s crew only');
  const inBox = await html.$eval('#timeline .tl-viewport', (v) => {
    const r = v.getBoundingClientRect(), l = v.querySelector('.tl-labels').getBoundingClientRect(), h = v.querySelector('.tl-header').getBoundingClientRect();
    return [...v.querySelectorAll('.tl-body .bar')].filter((b) => { const q = b.getBoundingClientRect(); return q.right > l.right && q.left < r.right && q.bottom > h.bottom && q.top < r.bottom; }).length;
  });
  check(inBox > 0, `schedule: bars in the timeline's visible box before any script (${inBox})`);
  check(await html.locator('#calendar .cal-ev').count() > 0, 'schedule: server HTML has the week calendar\'s events');
  check(await html.locator('[data-slot=scheduler-toolbar]').count() === 1, 'schedule: server HTML has the chrome\'s toolbar');
  await plain.close();

  // 4. Hydrated: every bar of the HTML kept, no warning, the API not asked, then a drag moves a bar (an undo step).
  const live = await browser.newContext({ viewport: { width: 1280, height: 900 } });
  await live.addInitScript(() => document.addEventListener('DOMContentLoaded', () => {
    globalThis.__htmlBars = [...document.querySelectorAll('#timeline .tl-body .bar')];
  }));
  const sp = await live.newPage();
  const said = [];
  const asked = [];
  sp.on('console', (m) => { if (m.type() === 'warning' || m.type() === 'error') said.push(m.text()); });
  sp.on('request', (r) => { if (r.url().includes('/api/schedule')) asked.push(r.url()); });
  await sp.goto(origin + '/schedule?team=2');
  await sp.waitForFunction(() => document.documentElement.dataset.ready === 'true', null, { timeout: 60_000 });
  await sp.waitForSelector('#timeline .tl-viewport:not([data-initial])', { timeout: 30_000 });
  await sp.waitForTimeout(500);
  const kept = await sp.evaluate(() => globalThis.__htmlBars.filter((b) => b.isConnected).length);
  check(kept === htmlBars, `schedule: hydration kept ${kept} of the HTML's ${htmlBars} bars`);
  check(said.length === 0, `schedule: no console warning or error (${said.length}${said.length ? ': ' + said.slice(0, 3).join(' | ') : ''})`);
  check(asked.length === 0, `schedule: hydration used the data sent with the page (${asked.length} API requests)`);
  const bar = await sp.$eval('#timeline .tl-viewport', (v) => {
    const l = v.querySelector('.tl-labels').getBoundingClientRect(), r = v.getBoundingClientRect(), h = v.querySelector('.tl-header').getBoundingClientRect();
    const b = [...v.querySelectorAll('.tl-body .bar')].map((e) => ({ e, q: e.getBoundingClientRect() }))
      .find(({ q }) => q.width > 40 && q.left > l.right + 10 && q.right < r.right - 80 && q.top > h.bottom + 4 && q.bottom < r.bottom - 20);
    return b && { x: b.q.left + 14, y: b.q.top + b.q.height / 2 };
  });
  check(!!bar, 'schedule: a bar to drag');
  if (bar) {
    await sp.mouse.move(bar.x, bar.y);
    await sp.mouse.down();
    for (let i = 1; i <= 8; i++) await sp.mouse.move(bar.x + i * 12, bar.y);
    await sp.mouse.up();
    const moved = await sp.waitForFunction(() => /^Undo “Move /.test(document.querySelector('#schedule-undo')?.getAttribute('aria-label') ?? ''), null, { timeout: 10_000 }).then(() => true, () => false);
    check(moved, 'schedule: a drag after hydration moves the bar (Undo names the move)');
  }
  await live.close();

  // 5. Ten requests at once, each for its own team: each page has its team's crew, title and ids from 1.
  const teams = Array.from({ length: 10 }, (_, i) => String(i + 1));
  const pages = await Promise.all(teams.map((t) => fetch(`${origin}/schedule?team=${t}`).then((r) => r.text())));
  const mixed = pages.filter((text, i) => {
    const letter = String.fromCharCode(65 + i);
    const crew = [...text.matchAll(/(?:Ada|Ben|Cleo|Dan|Eva|Finn|Gus|Hana|Ivo|Jun) ([A-J])/g)].map((x) => x[1]);
    return !text.includes(`Team ${teams[i]}:`) || crew.length === 0 || crew.some((c) => c !== letter) || !/data-tl="1"/.test(text) || /data-tl="[02-9]/.test(text);
  });
  check(mixed.length === 0, `schedule: ten concurrent requests each rendered their own team (${10 - mixed.length} of 10)`);

  // 6. The same page rendered in the browser only (the comparison for the benchmark) still works.
  const csr = await browser.newContext();
  const cp = await csr.newPage();
  await cp.goto(origin + '/schedule/csr?team=3');
  await cp.waitForSelector('#timeline .tl-body .bar', { timeout: 60_000 });
  check((await cp.locator('#title').textContent())?.startsWith('Team 3:'), 'schedule/csr: the client-only page renders the team');
  await csr.close();
} finally {
  await browser.close();
}
console.log(failed ? `ssr: ${failed} failed` : 'ssr: ok');
process.exit(failed ? 1 : 0);
