// The pages from Pawtrace (external/pawtrace), the family's AI agent UI kit: /components/agent-flow and
// /components/ask-your-data, with ?fast=1 so the scripted agents' waits are short. Both pages from the
// index, the sidebar and search; the refund run with its approval lighting up the flow; a data prompt
// with a chart and a table, Expand opened and closed; on phones (390x844 and 360x740, touch) the
// Chat | Flow switch inside the site's shell, before and after the approval, the details sheet, no
// scroll trap and no sideways scroll; Nova and Nova Calm, light and dark. Usage (from the repo root):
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

async function open(path, viewport, options = {}, preset = null) {
  const context = await browser.newContext({ viewport, deviceScaleFactor: 1, ...options });
  if (preset) await context.addInitScript((p) => localStorage.setItem('blaizio-preset', p), preset);
  const page = await context.newPage();
  const errors = [];
  page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
  page.on('pageerror', (e) => errors.push(String(e)));
  if (path) {
    await page.goto(base + path);
    await page.waitForSelector('#pawtrace-demo [data-slot=agent-workspace][data-layout]');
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
  check(ai.includes('agent-flow') && ai.includes('ask-your-data'), `index: AI lacks the Pawtrace pages: ${ai}`);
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
  check(found.some((t) => t.startsWith('Agent Flow')) && found.some((t) => t.startsWith('Ask Your Data')), `search "pawtrace": ${found.join(' | ')}`);
  await page.keyboard.press('Control+A');
  await page.keyboard.type('agent flow');
  await page.waitForTimeout(200);
  await page.keyboard.press('Enter');
  await page.waitForSelector('#main h1:has-text("Agent Flow")');

  // The landing page: the AI category lists them and says where they come from; the family has Pawtrace.
  await page.goto(base + '/');
  await page.waitForSelector('#showcase [data-slot=card]');
  check(await page.$('#main a[href$="/components/agent-flow"]') !== null, 'landing: no link to Agent Flow');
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
