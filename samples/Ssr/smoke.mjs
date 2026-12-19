// Smoke check for samples/Ssr (CI runs it after building the sample; not part of tests/e2e, which runs
// against the gallery and the site). Start the server first:
//   dotnet run --project samples/Ssr/Ssr.Server --urls http://127.0.0.1:5190
//   node samples/Ssr/smoke.mjs http://127.0.0.1:5190
// Checks: the page's HTML has the server-rendered content before any script runs (JavaScript off); after
// hydration a button works and the dialog opens; the orders page hydrates from the data sent with the
// page (no /api/orders request) and shows the grid.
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
} finally {
  await browser.close();
}
console.log(failed ? `ssr: ${failed} failed` : 'ssr: ok');
process.exit(failed ? 1 : 0);
