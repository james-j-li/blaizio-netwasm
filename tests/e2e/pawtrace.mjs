// The pages from Pawtrace (external/pawtrace), the family's AI agent UI kit: /components/agent-flow,
// /components/ask-your-data and /components/ai-usage, with ?fast=1 so the scripted agents' waits are
// short. The pages from the index, the sidebar and search; the refund run with its approval lighting up
// the flow; a data prompt with a chart and a table, Expand opened and closed; on phones (390x844 and
// 360x740, touch) the Chat | Flow switch inside the site's shell, before and after the approval, the
// details sheet, no scroll trap and no sideways scroll; Nova and Nova Calm, light and dark. AI usage:
// the dashboard ready with its figures and charts, a range and a filter, a run opened and closed, a run
// made on Agent Flow at the top of the list; on phones (390x844 and 360x640, touch) one column, 44px
// controls, the filters, the run sheet, the page scrolling past the dashboard, no sideways scroll; its
// colours in Nova and Nova Calm, light and dark. Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/pawtrace.mjs artifacts/site [screenshots-dir]
import { createServer } from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const root = process.argv[2] ?? 'artifacts/site';
const shots = process.argv[3];
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml', '.txt': 'text/plain' };

const exists = async (p) => { try { return (await stat(p)).isFile(); } catch { return false; } };
const server = createServer(async (req, res) => {
  const path = decodeURIComponent(new URL(req.url, 'http://x').pathname);
  let file = join(root, path.endsWith('/') ? path + 'index.html' : path);
  if (!(await exists(file))) {
    if (extname(path)) { res.writeHead(404).end(); return; }
    file = (await exists(join(root, '404.html'))) ? join(root, '404.html') : join(root, 'index.html');
  }
  res.writeHead(200, { 'content-type': types[extname(file)] ?? 'application/octet-stream' }).end(await readFile(file));
}).listen(0);
const base = `http://127.0.0.1:${server.address().port}`;

const browser = await chromium.launch();
let passed = 0, failed = 0;
const fail = (msg) => { console.error('FAIL', msg); failed++; process.exitCode = 1; };
const check = (ok, msg) => { if (ok) passed++; else fail(msg); };
const step = async (name, run) => {
  try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]} @${(e.stack.match(/pawtrace.mjs:(\d+)/g) ?? []).join(',')}`); }
};

const flowState = (page) => page.getAttribute('[data-slot=agent-flow]', 'data-state');
const nodeState = (page, id) => page.getAttribute(`[data-slot=flow-node][data-node="${id}"]`, 'data-state');
const statusText = (page) => page.evaluate(() => document.querySelector('[data-slot=flow-status-text]')?.textContent ?? '');
const finished = (page) => page.waitForSelector('[data-slot=agent-flow][data-state=finished]', { timeout: 20000, state: 'attached' });
const overflow = (page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
const overlays = (page) => page.evaluate(() => ({
  left: document.querySelectorAll('[data-slot=flow-detail-sheet], [data-drawer-overlay], [data-slot=dialog-overlay], .pt-view-dialog, .pt-view-sheet').length,
  body: document.body.style.overflow,
  locked: document.body.hasAttribute('data-scroll-locked'),
}));
const closed = (page) => page.waitForFunction(
  () => !document.querySelector('[data-slot=flow-detail-sheet], [data-drawer-overlay], [data-slot=dialog-overlay], .pt-view-dialog, .pt-view-sheet'),
  null, { timeout: 5000 }).catch(() => {});
const box = (page, selector) => page.$eval(selector, (e) => {
  const r = e.getBoundingClientRect();
  return { top: r.top, bottom: r.bottom, left: r.left, right: r.right, width: r.width, height: r.height };
});
const views = (page) => page.$$eval('[data-slot=pt-view]', (els) => els.map((e) => `${e.dataset.kind}:${e.dataset.state}`));

// The demo's own controls a finger must hit, on a touch screen: at least 44x44 CSS px.
const touchScope = [
  '#pawtrace-demo [data-slot=workspace-switch] [role=radio]',
  '#pawtrace-demo [data-slot=workspace-status]',
  '#pawtrace-demo [data-slot=quick-prompts] button',
  '#pawtrace-demo #chat-new',
  '#pawtrace-demo [data-slot=chat-suggestions] button',
  '#pawtrace-demo [data-slot=debugger-tabs] [role=tab]',
  '#pawtrace-demo [data-slot=approval] button',
  '[data-slot=flow-detail-sheet] :is(button, a, [role=button])',
].join(', ');
const smallTargets = (page) => page.$$eval(touchScope, (els) => els
  .filter((e) => {
    const r = e.getBoundingClientRect();
    return r.width > 0 && r.height > 0 && getComputedStyle(e).visibility !== 'hidden' && (r.width < 43.5 || r.height < 43.5);
  })
  .map((e) => `${e.getAttribute('data-slot') ?? e.id ?? e.tagName.toLowerCase()}[${(e.getAttribute('aria-label') ?? e.textContent).trim().slice(0, 24)}] ${Math.round(e.getBoundingClientRect().width)}x${Math.round(e.getBoundingClientRect().height)}`));

// The demo is ready: the agent workspace, or the usage dashboard with its figures.
const DEMO_READY = '#pawtrace-demo :is([data-slot=agent-workspace][data-layout], [data-slot=ai-usage])';

async function open(path, viewport, options = {}, preset = null) {
  const context = await browser.newContext({ viewport, deviceScaleFactor: 1, ...options });
  if (preset) await context.addInitScript((p) => localStorage.setItem('blaizio-preset', p), preset);
  const page = await context.newPage();
  const errors = [];
  page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
  page.on('pageerror', (e) => errors.push(String(e)));
  if (path) {
    await page.goto(base + path);
    await page.waitForSelector(DEMO_READY);
  }
  return { page, context, errors };
}

// ---- the pages in the site: index, sidebar, search, landing ----------------------------------------
await step('catalog', async () => {
  const { page, context, errors } = await open(null, { width: 1440, height: 900 });
  await page.goto(base + '/components');
  await page.waitForSelector('#components-grid [data-component]');
  await page.click('[data-category=AI]');
  await page.waitForFunction(() => document.querySelectorAll('#components-grid [data-component]').length < 12);
  const ai = await page.$$eval('#components-grid [data-component]', (els) => els.map((e) => e.dataset.component));
  check(ai.includes('agent-flow') && ai.includes('ask-your-data') && ai.includes('ai-usage'), `index: AI lacks the Pawtrace pages: ${ai}`);
  check((await page.textContent('#components-grid [data-component=ai-usage]')).includes('from Pawtrace'), 'index: the AI Usage card does not say it is from Pawtrace');
  check((await page.textContent('#components-grid [data-component=agent-flow]')).includes('from Pawtrace'), 'index: the card does not say it is from Pawtrace');
  await page.click('#components-grid [data-component=agent-flow]');
  await page.waitForSelector('#main h1:has-text("Agent Flow")');
  check(new URL(page.url()).pathname === '/components/agent-flow', `index: went to ${page.url()}`);
  check((await page.title()).startsWith('Agent Flow'), 'agent flow: title');
  check((await page.getAttribute('aside a[aria-current=page]', 'href'))?.endsWith('/components/agent-flow'), 'agent flow: the sidebar does not mark the page');
  check(await page.$('aside a[href$="/components/ask-your-data"] [data-kit=Pawtrace]') !== null, 'sidebar: no Pawtrace marker');
  check((await page.$$('#main h1')).length === 1, 'agent flow: not one h1 (the demo\'s heading must be an h2)');
  check(await page.$('#main a[href="https://github.com/james-j-li/Pawtrace"]') !== null, 'agent flow: no link to the Pawtrace repository');
  check(await page.$('#main a[href="https://james-j-li.github.io/Pawtrace/"]') !== null, 'agent flow: no link to Pawtrace\'s site');
  check((await page.textContent('#pawtrace-code')).includes('PtAgentWorkspace'), 'agent flow: the code sample');
  await page.waitForSelector('#pawtrace-demo [data-slot=chat-suggestions] button');

  // From the sidebar to the other page.
  await page.click('aside a[href$="/components/ask-your-data"]');
  await page.waitForSelector('#main h1:has-text("Ask Your Data")');
  await page.waitForSelector('#pawtrace-demo [data-dataset=cold_room]');
  check((await page.textContent('#pawtrace-code')).includes('ChartSpec'), 'ask your data: the code sample');

  // Search (Ctrl/Cmd+K) finds both, by name and by "Pawtrace".
  await page.click('#site-search');
  await page.waitForSelector('[role=dialog] [cmdk-input], [role=dialog] input');
  await page.keyboard.type('pawtrace');
  await page.waitForTimeout(200);
  const found = await page.$$eval('[role=dialog] [role=option]', (els) => els.map((e) => e.textContent));
  check(found.some((t) => t.startsWith('Agent Flow')) && found.some((t) => t.startsWith('Ask Your Data')) && found.some((t) => t.startsWith('AI Usage')), `search "pawtrace": ${found.join(' | ')}`);
  await page.keyboard.press('Control+A');
  await page.keyboard.type('agent flow');
  await page.waitForTimeout(200);
  await page.keyboard.press('Enter');
  await page.waitForSelector('#main h1:has-text("Agent Flow")');

  // The landing page: the AI category lists them and says where they come from; the family has Pawtrace.
  await page.goto(base + '/');
  await page.waitForSelector('#showcase [data-slot=card]');
  check(await page.$('#main a[href$="/components/agent-flow"]') !== null, 'landing: no link to Agent Flow');
  check(await page.$('#main a[href$="/components/ai-usage"]') !== null, 'landing: no link to AI Usage');
  check(/Agent Flow, AI Usage and Ask Your Data come from/.test(await page.textContent('[data-slot=category-kit][data-kit=Pawtrace]')), `landing: the AI category's kit line says ${await page.textContent('[data-slot=category-kit][data-kit=Pawtrace]')}`);
  check((await page.textContent('[data-slot=category-kit][data-kit=Pawtrace]'))?.includes('Pawtrace'), 'landing: the AI category does not mention Pawtrace');
  check(await page.$('#main h3:has-text("Pawtrace")') !== null, 'landing: no Pawtrace in the family');
  check(errors.length === 0, `catalog console errors: ${errors.join(' | ')}`);
  await context.close();
});

// ---- desktop: the refund run with its approval ------------------------------------------------------
await step('agent flow desktop', async () => {
  const { page, context, errors } = await open('/components/agent-flow?fast=1', { width: 1440, height: 900 });
  check(await page.getAttribute('#pawtrace-demo [data-slot=agent-workspace]', 'data-layout') === 'split', 'desktop: chat and flow are not side by side');
  const demo = await box(page, '#pawtrace-demo');
  check(demo.height >= 600 && demo.height <= 900 - 56, `desktop: the demo is ${demo.height}px tall`);
  const chat = await box(page, '#pawtrace-demo [data-slot=workspace-chat]');
  check(chat.width >= 340, `desktop: the chat is ${Math.round(chat.width)}px wide`);
  const clipped = await page.$$eval('#pawtrace-demo [data-slot=chat-suggestions] button', (els) => els.filter((e) => e.scrollWidth > e.clientWidth + 1).length);
  check(clipped === 0, `desktop: ${clipped} suggestions cut`);
  check((await statusText(page)).includes('no run yet'), 'desktop: blueprint status');

  await page.click('#pawtrace-demo [data-slot=chat-suggestions] button >> nth=0');
  await page.waitForSelector('#pawtrace-demo [data-slot=approval] button', { timeout: 20000 });
  await page.waitForFunction(() => document.querySelector('[data-slot=flow-status-text]')?.textContent === 'Waiting for approval');
  check(await nodeState(page, 'tool:issue_refund') === 'active', 'approval: the gated tool is not active');
  check(await nodeState(page, 'tool:lookup_customer') === 'done', 'approval: lookup_customer not lit');
  check(await nodeState(page, 'guard:PII filter') === 'done', 'approval: the input guardrail not lit');
  await page.click('#pawtrace-demo [data-slot=approval] button >> text=Approve');
  await finished(page);
  check(/^Done in /.test(await statusText(page)), `run: status "${await statusText(page)}"`);
  for (const id of ['tool:lookup_customer', 'tool:query_orders', 'tool:issue_refund', 'sub:Billing specialist']) {
    check(await nodeState(page, id) === 'done', `run: ${id} not done`);
  }
  check(await nodeState(page, 'tool:track_shipment') === 'idle', 'run: an unused tool lit');
  // The waterfall, and the page does not scroll sideways.
  await page.click('#pawtrace-demo [data-tab=waterfall]');
  await page.waitForSelector('#pawtrace-demo [data-slot=waterfall-row]');
  check((await page.$$('#pawtrace-demo [data-slot=waterfall-row]')).length >= 10, 'run: waterfall rows');
  await page.click('#pawtrace-demo [data-tab=flow]');
  check(await overflow(page) <= 0, 'desktop: the page scrolls sideways');
  check(errors.length === 0, `agent flow desktop console errors: ${errors.join(' | ')}`);
  await context.close();
});

// ---- desktop: a data prompt, a chart and a table, Expand ---------------------------------------------
await step('ask your data desktop', async () => {
  const { page, context, errors } = await open('/components/ask-your-data?fast=1', { width: 1440, height: 900 });
  const clipped = await page.$$eval('#pawtrace-demo [data-slot=chat-suggestions] button', (els) => els.filter((e) => e.scrollWidth > e.clientWidth + 1).length);
  check(clipped === 0, `data: ${clipped} suggestions cut`);
  await page.click('#pawtrace-demo [data-slot=chat-suggestions] button:has-text("Compare revenue")');
  await page.waitForFunction(() => {
    const v = [...document.querySelectorAll('[data-slot=pt-view]')].map((e) => `${e.dataset.kind}:${e.dataset.state}`);
    return v.includes('chart:ready') && v.includes('table:ready');
  }, null, { timeout: 30000 });
  const chart = await page.$eval('[data-slot=pt-view][data-kind=chart] [data-slot=pt-chart]', (e) => ({
    marks: e.querySelectorAll('svg rect, svg path').length,
    canvas: e.querySelectorAll('canvas').length,
    w: e.getBoundingClientRect().width,
    h: e.getBoundingClientRect().height,
  }));
  check((chart.marks > 3 || chart.canvas > 0) && chart.w > 200 && chart.h > 100, `data: the chart is empty or small ${JSON.stringify(chart)}`);
  const rows = await page.$$eval('[data-slot=pt-view][data-kind=table] [data-slot=grid-row]', (els) => els.length);
  check(rows > 3, `data: the table has ${rows} rows`);

  // Expand, then close (its button, then Escape): nothing left behind.
  for (const how of ['button', 'escape']) {
    await page.click('[data-slot=pt-view][data-kind=chart] >> nth=-1 >> [data-slot=pt-view-expand]');
    await page.waitForSelector('[data-slot=pt-view-large-body]');
    await page.waitForTimeout(400);
    if (how === 'button') await page.click('[data-slot=pt-view-large-close], .pt-view-dialog [data-slot=dialog-close]');
    else await page.keyboard.press('Escape');
    await closed(page);
    const left = await overlays(page);
    check(left.left === 0 && left.body !== 'hidden' && !left.locked, `data: closing Expand (${how}) left ${JSON.stringify(left)}`);
  }
  // Then the page still answers: a quick prompt runs the timeline.
  await page.click('#pawtrace-demo [data-slot=quick-prompts] [data-scenario=timeline]');
  await page.waitForFunction(() => [...document.querySelectorAll('[data-slot=pt-view]')].some((e) => e.dataset.kind === 'timeline' && e.dataset.state === 'ready'), null, { timeout: 30000 });
  check(await overflow(page) <= 0, 'data desktop: the page scrolls sideways');
  check(errors.length === 0, `ask your data desktop console errors: ${errors.join(' | ')}`);
  await context.close();
});

// ---- phones: the panes inside the site's shell -------------------------------------------------------
for (const viewport of [{ width: 390, height: 844 }, { width: 360, height: 740 }]) {
  const at = `${viewport.width}x${viewport.height}`;
  await step(`agent flow ${at}`, async () => {
    const { page, context, errors } = await open('/components/agent-flow?fast=1', viewport, { isMobile: true, hasTouch: true });
    check(await page.getAttribute('#pawtrace-demo [data-slot=agent-workspace]', 'data-layout') === 'panes', `${at}: no Chat | Flow switch`);
    await page.$eval('#pawtrace-demo', (e) => e.scrollIntoView({ block: 'end' }));
    await page.waitForTimeout(200);
    const demo = await box(page, '#pawtrace-demo');
    check(demo.left >= -0.5 && demo.right <= viewport.width + 0.5, `${at}: the demo is wider than the screen ${JSON.stringify(demo)}`);
    check(demo.height < viewport.height, `${at}: the demo (${demo.height}px) is not shorter than the screen`);
    const noOverflow = async (when) => { const o = await overflow(page); check(o <= 0, `${at}: the page scrolls ${o}px sideways (${when})`); };
    const pane = (name) => page.isVisible(`#pawtrace-demo [data-slot=workspace-${name}][data-active=true]`);
    const switchTo = async (name) => {
      await page.tap(`#pawtrace-demo [data-slot=workspace-switch] [data-value=${name}]`);
      await page.waitForSelector(`#pawtrace-demo [data-slot=workspace-${name}][data-active=true]`, { timeout: 5000 }).catch(() => {});
      check(await pane(name), `${at}: ${name} did not show`);
    };
    const sheet = async (when) => {
      await page.$eval('[data-slot=flow-node][data-node="tool:issue_refund"]', (e) => e.scrollIntoView({ block: 'center' }));
      await page.tap('[data-slot=flow-node][data-node="tool:issue_refund"]');
      await page.waitForSelector('[data-slot=flow-detail-sheet-close]');
      await page.waitForTimeout(600);
      await noOverflow(`details open, ${when}`);
      const small = await smallTargets(page);
      check(small.length === 0, `${at}: touch targets under 44px with the sheet open (${when}): ${small.join(', ')}`);
      await page.tap('[data-slot=flow-detail-sheet-close]');
      await closed(page);
      const left = await overlays(page);
      check(left.left === 0 && left.body !== 'hidden' && !left.locked, `${at}: closing the sheet (${when}) left ${JSON.stringify(left)}`);
      // Another tap works: the switch answers.
      await switchTo('chat');
      await switchTo('flow');
    };

    // Start the refund from the chat; it waits for the approval.
    await page.tap('#pawtrace-demo [data-slot=chat-suggestions] button >> nth=0');
    await page.waitForSelector('#pawtrace-demo [data-slot=approval] button', { timeout: 20000 });
    await page.waitForTimeout(300);
    const small = await smallTargets(page);
    check(small.length === 0, `${at}: touch targets under 44px: ${small.join(', ')}`);
    await noOverflow('approval waits');
    if (shots) await page.screenshot({ path: join(shots, `pawtrace-phone-${viewport.width}-approval-chat.png`) });

    // Pending: Chat -> Flow -> Chat, then the details sheet, then back and approve.
    await switchTo('flow');
    check((await statusText(page)) === 'Waiting for approval', `${at}: the flow does not wait for the approval`);
    if (shots) await page.screenshot({ path: join(shots, `pawtrace-phone-${viewport.width}-approval-flow.png`) });
    await switchTo('chat');
    check(await page.isVisible('#pawtrace-demo [data-slot=approval] button >> text=Approve'), `${at}: back in the chat, no Approve`);
    await switchTo('flow');
    await sheet('pending');
    await noOverflow('flow pending');
    await switchTo('chat');
    await page.tap('#pawtrace-demo [data-slot=approval] button >> text=Approve');
    await finished(page);

    // Finished: through the status pill to the flow, back, the sheet again.
    await page.waitForFunction(() => /^Done in /.test(document.querySelector('[data-slot=workspace-status-text]')?.textContent ?? ''), null, { timeout: 10000 });
    await page.tap('#pawtrace-demo [data-slot=workspace-status]');
    await page.waitForSelector('#pawtrace-demo [data-slot=workspace-flow][data-active=true]');
    check(await nodeState(page, 'tool:issue_refund') === 'done', `${at}: finished, the refund is not done`);
    await switchTo('chat');
    await switchTo('flow');
    await sheet('finished');

    // No scroll trap: the flow pane scrolls under a finger, and a swipe on the pane switch scrolls the page.
    const cdp = await context.newCDPSession(page);
    const swipe = async (x, y, dy) => {
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y }] });
      for (let i = 1; i <= 8; i++) {
        await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x, y: y + (dy * i) / 8 }] });
        await page.waitForTimeout(16);
      }
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
      await page.waitForTimeout(400);
    };
    const flowPane = '#pawtrace-demo [data-slot=workspace-flow][data-active=true]';
    await page.$eval(flowPane, (e) => { e.style.scrollBehavior = 'auto'; e.scrollTop = 0; });
    const fp = await box(page, flowPane);
    const scrollable = await page.$eval(flowPane, (e) => e.scrollHeight > e.clientHeight + 10);
    if (scrollable) {
      await swipe(viewport.width / 2, Math.min(fp.bottom - 40, fp.top + 300), -200);
      check(await page.$eval(flowPane, (e) => e.scrollTop) > 0, `${at}: the flow pane did not scroll under a finger`);
    }
    const bar = await box(page, '#pawtrace-demo [data-slot=workspace-bar]');
    const y0 = await page.evaluate(() => window.scrollY);
    await swipe(20, bar.top + bar.height / 2, 200);
    const y1 = await page.evaluate(() => window.scrollY);
    check(y1 < y0, `${at}: a swipe on the pane switch did not scroll the page (${y0} -> ${y1})`);
    await noOverflow('end');
    if (shots) await page.screenshot({ path: join(shots, `pawtrace-phone-${viewport.width}-finished.png`) });
    check(errors.length === 0, `${at} console errors: ${errors.join(' | ')}`);
    await context.close();
  });

  await step(`ask your data ${at}`, async () => {
    const { page, context, errors } = await open('/components/ask-your-data?fast=1', viewport, { isMobile: true, hasTouch: true });
    await page.$eval('#pawtrace-demo', (e) => e.scrollIntoView({ block: 'end' }));
    await page.tap('#pawtrace-demo [data-slot=chat-suggestions] button:has-text("Compare revenue")');
    await page.waitForFunction(() => {
      const v = [...document.querySelectorAll('[data-slot=pt-view]')].map((e) => `${e.dataset.kind}:${e.dataset.state}`);
      return v.includes('chart:ready') && v.includes('table:ready');
    }, null, { timeout: 30000 });
    check(await overflow(page) <= 0, `${at} data: the page scrolls sideways`);
    // Expand as a bottom sheet; its close button, then another tap works.
    await page.$eval('[data-slot=pt-view][data-kind=table]', (e) => e.scrollIntoView({ block: 'center' }));
    await page.tap('[data-slot=pt-view][data-kind=table] >> [data-slot=pt-view-expand]');
    await page.waitForSelector('[data-slot=pt-view-large-body]');
    await page.waitForTimeout(500);
    check(await page.$('.pt-view-sheet') !== null, `${at} data: Expand is not a sheet`);
    await page.tap('[data-slot=pt-view-large-close]');
    await closed(page);
    const left = await overlays(page);
    check(left.left === 0 && left.body !== 'hidden' && !left.locked, `${at} data: closing Expand left ${JSON.stringify(left)}`);
    check(new URL(page.url()).pathname === '/components/ask-your-data', `${at} data: closing Expand went to ${page.url()}`);
    await page.tap('#pawtrace-demo [data-slot=workspace-switch] [data-value=flow]');
    await page.waitForSelector('#pawtrace-demo [data-slot=workspace-flow][data-active=true]');
    await page.tap('#pawtrace-demo [data-slot=workspace-switch] [data-value=chat]');
    await page.waitForSelector('#pawtrace-demo [data-slot=workspace-chat][data-active=true]');
    check(errors.length === 0, `${at} data console errors: ${errors.join(' | ')}`);
    await context.close();
  });
}


// ---- AI usage: the dashboard over 100,000 runs made in the browser -----------------------------------
const ROW = '[data-slot=usage-grid] [data-slot=grid-row][aria-rowindex]';
const kpi = (page, key) => page.$eval(`[data-kpi=${key}] [data-slot=pt-stat-value]`, (e) => e.textContent.trim());
const settled = (page) => page.waitForFunction(() => !document.querySelector('[data-slot=usage-updating]') &&
  document.querySelector('[data-slot=usage-runs]')?.dataset.state === 'ready', null, { timeout: 15000 }).catch(() => {});
const usageOverlays = (page) => page.evaluate(() => ({
  left: document.querySelectorAll('[data-drawer-overlay], [data-slot=dialog-overlay], [data-slot=usage-run-dialog], [data-slot=usage-run-sheet]').length,
  body: document.body.style.overflow,
  locked: document.body.hasAttribute('data-scroll-locked'),
}));
const usageClosed = (page) => page.waitForFunction(
  () => !document.querySelector('[data-drawer-overlay], [data-slot=dialog-overlay], [data-slot=usage-run-dialog], [data-slot=usage-run-sheet]'),
  null, { timeout: 5000 }).catch(() => {});
const pageText = (page) => page.textContent('[data-slot=usage-page]');
const press = (page, touch, sel) => (touch ? page.tap(sel) : page.click(sel));

// The dashboard's figures and charts are drawn and its run list is ready.
async function usageReady(page, at) {
  await page.waitForSelector('#pawtrace-demo [data-slot=usage-kpis] [data-kpi=runs]', { timeout: 60000 });
  await page.waitForSelector('[data-chart=tokens] [data-slot=pt-chart] :is(svg, canvas)', { timeout: 15000 });
  await settled(page);
  check(await page.getAttribute('#pawtrace-demo [data-slot=ai-usage]', 'data-state') === 'ready', `${at}: the dashboard is ${await page.getAttribute('#pawtrace-demo [data-slot=ai-usage]', 'data-state')}`);
  const values = await page.$$eval('[data-kpi] [data-slot=pt-stat-value]', (els) => els.map((e) => e.textContent.trim()));
  check(values.length === 8 && values.every((v) => /\d/.test(v)), `${at}: the figures are ${values}`);
  const charts = await page.$$eval('[data-chart] [data-slot=pt-chart]', (els) => els.map((e) => ({
    shapes: e.querySelectorAll('svg path, svg rect').length + e.querySelectorAll('canvas').length,
    w: Math.round(e.getBoundingClientRect().width),
    h: Math.round(e.getBoundingClientRect().height),
  })));
  check(charts.length === 5 && charts.every((c) => c.shapes >= 3 && c.w > 250 && c.h > 150), `${at}: charts ${JSON.stringify(charts)}`);
  const note = await page.textContent('#pawtrace-demo [data-slot=demo-note]');
  check(/made in your browser in [\d,]+ ms/.test(note), `${at}: the note says ${note}`);
}

// Opens the first run (a grid row on a desktop, a card on a phone) and closes it; nothing is left.
async function usageRun(page, at, touch) {
  const opener = touch ? '[data-slot=usage-run-card] >> nth=0' : '[data-slot=usage-grid] [data-slot=usage-grid-open] >> nth=0';
  const surface = touch ? '[data-slot=usage-run-sheet]' : '[data-slot=usage-run-dialog]';
  await page.locator(opener).scrollIntoViewIfNeeded();
  await press(page, touch, opener);
  await page.waitForSelector(`${surface} [data-slot=usage-run-facts]`, { timeout: 5000 });
  await page.waitForSelector(`${surface} [data-slot=waterfall-row]`, { timeout: 10000 }).catch(() => {});
  const rows = await page.$$eval(`${surface} [data-slot=waterfall-row]`, (els) => els.length);
  check(rows >= 3, `${at}: the run's waterfall has ${rows} steps`);
  await page.waitForTimeout(450);
  check(await overflow(page) <= 0, `${at}: the page scrolls sideways with the run open`);
  if (touch) {
    const b = await box(page, '[data-slot=usage-run-close]');
    check(b.width >= 43.5 && b.height >= 43.5, `${at}: the sheet's close button is ${b.width}x${b.height}`);
    await page.tap('[data-slot=usage-run-close]');
  } else {
    await page.keyboard.press('Escape');
  }
  await usageClosed(page);
  const left = await usageOverlays(page);
  check(left.left === 0 && left.body !== 'hidden' && !left.locked, `${at}: closing the run left ${JSON.stringify(left)}`);
  check(new URL(page.url()).pathname === '/components/ai-usage', `${at}: closing the run went to ${page.url()}`);
  // Another press works: the next page of runs, and back.
  await page.locator('[data-slot=usage-next]').scrollIntoViewIfNeeded();
  await press(page, touch, '[data-slot=usage-next]');
  await page.waitForFunction(() => document.querySelector('[data-slot=usage-page]')?.textContent.startsWith('26–'), null, { timeout: 5000 }).catch(() => {});
  check((await pageText(page)).startsWith('26–50'), `${at}: after closing the run, Next went to ${await pageText(page)}`);
  await press(page, touch, '[data-slot=usage-prev]');
  await page.waitForFunction(() => document.querySelector('[data-slot=usage-page]')?.textContent.startsWith('1–'), null, { timeout: 5000 }).catch(() => {});
}

// A new range changes the figures and the tokens chart.
async function usageRange(page, at, touch) {
  const runs7 = await kpi(page, 'runs');
  const points7 = await page.getAttribute('[data-chart=tokens] [data-slot=pt-chart]', 'data-points');
  await page.locator('[data-slot=usage-range] [data-value="30d"]').scrollIntoViewIfNeeded();
  await press(page, touch, '[data-slot=usage-range] [data-value="30d"]');
  await page.waitForFunction((r) => document.querySelector('[data-kpi=runs] [data-slot=pt-stat-value]')?.textContent.trim() !== r, runs7, { timeout: 10000 }).catch(() => {});
  await settled(page);
  const runs30 = await kpi(page, 'runs');
  check(runs30 !== runs7, `${at}: 30 days shows ${runs30} runs, as 7 days`);
  const points30 = await page.getAttribute('[data-chart=tokens] [data-slot=pt-chart]', 'data-points');
  check(points30 !== points7 && /30 rows · daily/.test(await page.textContent('[data-chart=tokens] [data-slot=pt-view-meta]')),
    `${at}: the tokens chart did not change to 30 days (${points7} -> ${points30})`);
  return runs30;
}

// A filter: one model, then cleared.
async function usageFilter(page, at, touch, runs) {
  if (touch) {
    check(!(await page.isVisible('[data-slot=usage-filter-model]')), `${at}: the filters show before the button is pressed`);
    await page.tap('[data-slot=usage-filters-toggle]');
    await page.waitForSelector('[data-slot=usage-filter-model]', { state: 'visible' });
  }
  await press(page, touch, '[data-slot=usage-filter-model]');
  await page.waitForSelector('[role=option]:has-text("demo-model-small")', { timeout: 5000 });
  await press(page, touch, '[role=option]:has-text("demo-model-small")');
  await page.waitForTimeout(300);
  await settled(page);
  check(await kpi(page, 'runs') !== runs, `${at}: the model filter left ${await kpi(page, 'runs')} runs`);
  check(await overflow(page) <= 0, `${at}: the page scrolls sideways with a filter set`);
  await press(page, touch, '[data-slot=usage-clear-filters]');
  await page.waitForFunction((r) => document.querySelector('[data-kpi=runs] [data-slot=pt-stat-value]')?.textContent.trim() === r, runs, { timeout: 10000 }).catch(() => {});
  check(await kpi(page, 'runs') === runs, `${at}: clearing the filters shows ${await kpi(page, 'runs')} runs, not ${runs}`);
  if (touch) await page.tap('[data-slot=usage-filters-toggle]');
}

await step('ai usage desktop', async () => {
  const { page, context, errors } = await open('/components/ai-usage', { width: 1440, height: 900 });
  const at = 'usage 1440';
  check((await page.title()).startsWith('AI Usage'), `${at}: title ${await page.title()}`);
  check((await page.$$('#main h1')).length === 1, `${at}: not one h1 (the dashboard's heading must be an h2)`);
  check((await page.textContent('#main [data-slot=kit-badge]')).includes('From Pawtrace'), `${at}: no From Pawtrace badge`);
  check(await page.$('#pawtrace-demo a[href="https://github.com/james-j-li/Pawtrace/blob/main/docs/usage.md"]') !== null, `${at}: no link to the usage guide`);
  const code = await page.textContent('#pawtrace-code');
  check(code.includes('PtAiUsage') && code.includes('IChatRunStore') && code.includes('PtRunRecorder.Attach'), `${at}: the code sample`);
  await usageReady(page, at);
  const kpiCols = await page.$$eval('[data-kpi]', (els) => new Set(els.map((e) => Math.round(e.getBoundingClientRect().left))).size);
  check(kpiCols === 4, `${at}: the figures are in ${kpiCols} columns`);
  const chartCols = await page.$$eval('[data-chart]', (els) => new Set(els.map((e) => Math.round(e.getBoundingClientRect().left))).size);
  check(chartCols === 2, `${at}: the charts are in ${chartCols} columns`);
  const rows = await page.$$eval(ROW, (els) => els.length);
  check(rows >= 10 && rows <= 25, `${at}: the grid draws ${rows} rows`);
  // The dashboard stays in the content column, beside the sidebar.
  const demo = await box(page, '#pawtrace-demo');
  const aside = await box(page, 'aside');
  check(demo.left >= aside.right && demo.right <= 1440, `${at}: the dashboard is not in the content column ${JSON.stringify(demo)}`);
  const runs30 = await usageRange(page, at, false);
  await usageFilter(page, at, false, runs30);
  await usageRun(page, at, false);
  check(await overflow(page) <= 0, `${at}: the page scrolls sideways`);
  check(errors.length === 0, `${at} console errors: ${errors.join(' | ')}`);
  await context.close();
});

// The site's demos record into one store: a run made on Agent Flow is the newest on AI Usage.
await step('ai usage records the other demos', async () => {
  const { page, context, errors } = await open('/components/agent-flow?fast=1', { width: 1440, height: 900 });
  await page.click('#pawtrace-demo [data-slot=chat-suggestions] button:has-text("Where is my parcel")');
  await finished(page);
  await page.click('aside a[href$="/components/ai-usage"]');
  await page.waitForSelector('#main h1:has-text("AI Usage")');
  await usageReady(page, 'flow -> usage');
  const top = await page.$eval(ROW, (e) => e.textContent);
  check(top.includes('Where is my parcel') && top.includes('Support agent'), `flow -> usage: the newest run is ${top}`);
  check(errors.length === 0, `flow -> usage console errors: ${errors.join(' | ')}`);
  await context.close();
});

for (const viewport of [{ width: 390, height: 844 }, { width: 360, height: 640 }]) {
  const at = `usage ${viewport.width}x${viewport.height}`;
  await step(at, async () => {
    const { page, context, errors } = await open('/components/ai-usage', viewport, { isMobile: true, hasTouch: true });
    await usageReady(page, at);
    const kpiCols = await page.$$eval('[data-kpi]', (els) => new Set(els.map((e) => Math.round(e.getBoundingClientRect().left))).size);
    check(kpiCols === 2, `${at}: the figures are in ${kpiCols} columns`);
    const chartCols = await page.$$eval('[data-chart]', (els) => new Set(els.map((e) => Math.round(e.getBoundingClientRect().left))).size);
    check(chartCols === 1, `${at}: the charts are in ${chartCols} columns`);
    const cards = await page.$$eval('[data-slot=usage-run-card]', (els) => els.length);
    check(cards === 25, `${at}: ${cards} run cards`);
    check(!(await page.isVisible('[data-slot=usage-grid]')), `${at}: the grid shows on a phone`);
    const noOverflow = async (when) => {
      const o = await overflow(page);
      check(o <= 0, `${at}: the page scrolls ${o}px sideways (${when})`);
      const wide = await page.$$eval('#main *', (els) => els.filter((e) => {
        const r = e.getBoundingClientRect();
        return r.width > 0 && r.right > window.innerWidth + 0.5 && !e.closest('[data-slot=usage-grid], .bz-grid-root, [data-slot=usage-export-grid], pre, [data-slot=code-block-content]');
      }).map((e) => `${e.tagName.toLowerCase()}.${e.getAttribute('data-slot') ?? ''}`));
      check(wide.length === 0, `${at}: ${wide.length} elements pass the right edge (${when}): ${wide.slice(0, 5).join(', ')}`);
    };
    await noOverflow('ready');
    const small = await page.$$eval('#pawtrace-demo :is(button, [role=combobox], input, a)', (els) => els
      .filter((e) => !e.closest('[data-slot=usage-export-grid], [data-slot=usage-grid]'))
      .map((e) => ({ r: e.getBoundingClientRect(), n: e.dataset.slot || e.getAttribute('aria-label') || e.textContent.trim().slice(0, 20) }))
      .filter((x) => x.r.width > 0 && x.r.height > 0 && (x.r.height < 43.5 || x.r.width < 43.5))
      .map((x) => `${x.n} ${Math.round(x.r.width)}x${Math.round(x.r.height)}`));
    check(small.length === 0, `${at}: controls under 44px: ${small.slice(0, 6).join(', ')}`);
    const cut = await page.$$eval('[data-slot=usage-range] button', (els) => els.filter((e) => e.scrollWidth > e.clientWidth + 0.5).map((e) => e.textContent.trim()));
    check(cut.length === 0, `${at}: range buttons cut: ${cut.join(', ')}`);
    if (shots && viewport.width === 390) await page.screenshot({ path: join(shots, 'pawtrace-usage-phone-390.png') });

    const runs30 = await usageRange(page, at, true);
    await usageFilter(page, at, true, runs30);
    await noOverflow('after the filters');
    await usageRun(page, at, true);

    // The page scrolls past the dashboard: a swipe on a chart moves the page, and the end of the page
    // (things to try, the neighbours) is reached.
    const cdp = await context.newCDPSession(page);
    const swipe = async (x, y, dy) => {
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y }] });
      for (let i = 1; i <= 8; i++) {
        await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x, y: y + (dy * i) / 8 }] });
        await page.waitForTimeout(16);
      }
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
      await page.waitForTimeout(400);
    };
    await page.$eval('[data-chart=runs]', (e) => e.scrollIntoView({ block: 'center' }));
    await page.waitForTimeout(300);
    const chart = await box(page, '[data-chart=runs] [data-slot=pt-chart]');
    const y0 = await page.evaluate(() => window.scrollY);
    await swipe(viewport.width / 2, chart.top + chart.height / 2, -200);
    const y1 = await page.evaluate(() => window.scrollY);
    check(y1 > y0 + 50, `${at}: a swipe on a chart did not scroll the page (${y0} -> ${y1})`);
    await page.evaluate(() => window.scrollTo(0, document.documentElement.scrollHeight));
    await page.waitForTimeout(300);
    const end = await box(page, '#pawtrace-try');
    const dash = await box(page, '#pawtrace-demo');
    check(dash.bottom < end.top && end.top < viewport.height, `${at}: things to try is not reached past the dashboard ${JSON.stringify({ dash: dash.bottom, end: end.top })}`);
    await noOverflow('end');
    check(errors.length === 0, `${at} console errors: ${errors.join(' | ')}`);
    await context.close();
  });
}

// Its colours follow Nova and Nova Calm, light and dark: the cards and the chart tokens.
for (const preset of ['nova', 'calm']) {
  await step(`usage themes ${preset}`, async () => {
    const { page, context, errors } = await open('/components/ai-usage', { width: 1440, height: 900 }, { colorScheme: 'light' }, preset);
    await usageReady(page, `usage ${preset}`);
    const colours = () => page.evaluate(() => {
      // The figure's card: the nearest box with a background of its own.
      let card = document.querySelector('[data-kpi=runs] [data-slot=pt-stat-value]');
      while (card.parentElement && getComputedStyle(card).backgroundColor === 'rgba(0, 0, 0, 0)') card = card.parentElement;
      const probe = document.createElement('span');
      probe.style.color = 'var(--chart-1)';
      document.body.append(probe);
      const token = getComputedStyle(probe).color;
      probe.remove();
      const fills = [...document.querySelectorAll('[data-chart=runs] svg :is(rect, path)[fill]')].map((e) => getComputedStyle(e).fill);
      return { card: getComputedStyle(card).backgroundColor, slot: card.dataset.slot ?? card.tagName, text: getComputedStyle(card).color, chart: fills.includes(token) };
    });
    const light = await colours();
    await page.click('header button[aria-label*="theme" i], header [data-slot=theme-toggle], header .bz-theme-toggle');
    await page.waitForFunction(() => document.documentElement.classList.contains('dark'));
    await page.waitForTimeout(300);
    const dark = await colours();
    check(light.chart && dark.chart, `usage ${preset}: the runs chart is not in --chart-1 ${JSON.stringify({ light, dark })}`);
    check(light.slot !== 'BODY' && light.card !== dark.card && light.text !== dark.text, `usage ${preset}: the cards did not follow dark mode ${JSON.stringify({ light, dark })}`);
    check(errors.length === 0, `usage ${preset} console errors: ${errors.join(' | ')}`);
    await context.close();
  });
}

// ---- themes: Nova and Nova Calm, light and dark ------------------------------------------------------
for (const preset of ['nova', 'calm']) {
  await step(`themes ${preset}`, async () => {
    const { page, context, errors } = await open('/components/agent-flow?fast=1', { width: 1440, height: 900 }, { colorScheme: 'light' }, preset);
    check(await page.evaluate(() => document.documentElement.classList.contains('preset-calm')) === (preset === 'calm'), `${preset}: the preset class`);
    const colours = () => page.evaluate(() => {
      const card = document.querySelector('[data-slot=flow-node][data-node=agent]');
      return { node: getComputedStyle(card).backgroundColor, text: getComputedStyle(card).color, page: getComputedStyle(document.body).backgroundColor };
    });
    await page.waitForSelector('[data-slot=flow-node][data-node=agent]');
    const light = await colours();
    // The site's own theme switch, in the header.
    await page.click('header button[aria-label*="theme" i], header [data-slot=theme-toggle], header .bz-theme-toggle');
    await page.waitForFunction(() => document.documentElement.classList.contains('dark'));
    await page.waitForTimeout(200);
    const dark = await colours();
    check(light.node !== dark.node && light.text !== dark.text, `${preset}: the flow did not follow dark mode ${JSON.stringify({ light, dark })}`);
    check(light.page !== dark.page, `${preset}: the page did not follow dark mode`);
    check(errors.length === 0, `${preset} console errors: ${errors.join(' | ')}`);
    await context.close();
  });
}

await browser.close();
server.close();
console.log(`${passed} checks passed, ${failed} failed`);
