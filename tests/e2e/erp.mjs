// The website's ERP example (/examples/erp): every page renders inside one shell with no console errors,
// the scripted assistant runs each workflow to its end (an approval opens the mail composer, the blocked
// prompt shows its guardrail, Stop stops), mail, notes and what's new work (a note's edit survives a route
// change, a phone goes list, thread, Back),
// nested routes (settings tabs, an invoice) keep that shell, the statistics page's chips filter the grid and
// its figures follow, 100,000 postings are made within a time budget, and on 390 and 360 px phones every page
// has the bottom bar and no sideways scroll. Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site && cp artifacts/site/index.html artifacts/site/404.html
//   node tests/e2e/erp.mjs artifacts/site [screenshots-dir]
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
const erp = `${base}/examples/erp`;

// Every page of the example and an element that only it has. Nested routes are in the list too.
const PAGES = [
  ['', '#erp-kpis [data-slot=stat-card]'],
  ['/ledger', '#erp-ledger-grid [role=grid]'],
  ['/invoices', '#erp-invoices table'],
  ['/invoices/INV-2600001', '#erp-invoice-lines'],
  ['/pnl', '#erp-pnl-month'],
  ['/balance', '#erp-balance'],
  ['/cashflow', '#erp-forecast'],
  ['/stats', '#erp-stats-cards'],
  ['/budget', '#erp-budget-grid [role=grid]'],
  ['/settings', '#erp-name'],
  ['/settings/accounting', '#erp-settings-tabs'],
  ['/settings/notifications', '#erp-settings-tabs'],
  ['/more', '#erp-more a'],
  ['/mail', '#erp-mailbox [data-slot=mail-row]'],
  ['/mail/t1', '#erp-mailbox [data-slot=mail-thread-subject]'],
  ['/notes', '#erp-notes-list a'],
  ['/notes/board-pack', '#erp-note-editor [data-slot=rich-text-content]'],
  ['/whats-new', '#erp-release-notes [data-slot=release-note]'],
];

// How long 100,000 postings may take to make. They take well under a second on a laptop; CI runners are slower.
const BUDGET_100K_MS = 4000;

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
};
const state = (page) => page.evaluate(() => {
  const d = (e) => e ? `${e.tagName.toLowerCase()}${e.id ? '#' + e.id : ''}${e.dataset?.slot ? `[data-slot=${e.dataset.slot}]` : ''}` : 'none';
  return `path=${location.pathname} html.class="${document.documentElement.className}" focus=${d(document.activeElement)}`;
}).catch((e) => `(no state: ${e.message.split('\n')[0]})`);
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
let current;
const step = async (name, run, page = current) => {
  try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}\n    ${await state(page)}${detail(e)}`); }
};
const shot = async (page, name, full = false) => {
  if (!shots) return;
  await page.waitForTimeout(900); // the charts' draw-in animation
  await page.screenshot({ path: join(shots, `erp-${name}.png`), fullPage: full });
};
const path = (page) => new URL(page.url()).pathname.slice(prefix.length);
const row = (label) => `[data-slot=sidebar] [data-sidebar=menu-button]:has-text("${label}")`;
// Nothing may push the page wider than the phone: a sideways scroll also moves the fixed bottom bar.
const sideways = (page) => page.evaluate(() => {
  const w = document.documentElement.clientWidth;
  if (document.documentElement.scrollWidth <= w) return null;
  const d = (el) => `${el.tagName.toLowerCase()}${el.id ? '#' + el.id : ''}${el.dataset?.slot ? `[data-slot=${el.dataset.slot}]` : ''}.${[...el.classList].slice(0, 4).join('.')}`;
  const over = [...document.body.querySelectorAll('*')].filter((el) => el.getBoundingClientRect().right > w + 1);
  const top = over.filter((el) => !over.includes(el.parentElement)).slice(0, 4);
  return `scrollWidth ${document.documentElement.scrollWidth} > ${w}: ${top.map((el) => `${d(el)} (${Math.round(el.getBoundingClientRect().right)})`).join(', ')}`;
});
const count = (page) => page.$eval('#erp-stats-cards', (e) => Number(e.dataset.count));

// ---- desktop --------------------------------------------------------------------------------------
const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
watch(page);
current = page;

for (const [sub, selector] of PAGES) {
  await step(`desktop ${sub || '/'} renders in the shell`, async () => {
    await page.goto(erp + sub);
    await page.waitForSelector(selector, { timeout: 20000 });
    if (!(await page.locator('#erp-example [data-slot=sidebar]').count())) fail(`${sub}: no sidebar`);
    if ((await page.locator('header.sticky.top-0.z-40').count()) !== 0) fail(`${sub}: the site header shows inside the example`);
    if (await page.locator('text=Page not found').count()) fail(`${sub}: not found`);
    // Each page explains itself: a header description and, on the chart pages, captions.
    const words = await page.$eval('[data-slot=page-header], main', (e) => e.innerText.split(/\s+/).length).catch(() => 0);
    if (words < 30) fail(`${sub}: only ${words} words of text`);
  });
}

await step('overview: six figures, the charts and the close', async () => {
  await page.goto(erp);
  await page.waitForSelector('#erp-kpis [data-slot=stat-card]');
  if ((await page.locator('#erp-kpis [data-slot=stat-card]').count()) !== 6) fail('overview: not 6 stat cards');
  if ((await page.locator(row('Overview')).getAttribute('aria-current')) !== 'page') fail('overview row not current');
  for (const id of ['#erp-revenue-chart svg', '#erp-cost-mix svg', '#erp-close [data-slot=timeline]', '#erp-close [role=progressbar]']) {
    if (!(await page.locator(id).count())) fail('overview: no ' + id);
  }
  await shot(page, 'overview-light');
});

await step('nested routes keep the shell', async () => {
  await page.evaluate(() => { window.__erpShell = document.querySelector('#erp-example [data-slot=sidebar]'); });
  await page.click(row('Settings'));
  await page.waitForSelector('#erp-settings-tabs');
  await page.click('#erp-settings-tabs [data-slot=nav-tab]:has-text("Accounting")');
  await page.waitForURL(/settings\/accounting$/);
  if ((await page.locator(row('Settings')).getAttribute('aria-current')) !== 'page') fail('settings row not current on a sub-page');
  await page.click(row('Invoices'));
  await page.waitForSelector('#erp-invoices table tbody tr');
  await page.click('#erp-invoices tbody tr a');
  await page.waitForSelector('#erp-invoice-lines');
  if (!/\/examples\/erp\/invoices\/INV-\d+$/.test(path(page))) fail('invoice path: ' + path(page));
  if ((await page.locator(row('Invoices')).getAttribute('aria-current')) !== 'page') fail('invoices row not current on an invoice');
  const same = await page.evaluate(() => window.__erpShell === document.querySelector('#erp-example [data-slot=sidebar]') && window.__erpShell?.isConnected);
  if (!same) fail('the shell was built again between nested routes');
  const crumb = await page.locator('[data-slot=top-bar] [aria-current=page]').first().innerText();
  if (crumb !== 'Invoices') fail(`trail on an invoice: ${crumb}`);
  await shot(page, 'invoice-light');
});

await step('P&L tabs switch the period', async () => {
  await page.click(row('Profit and loss'));
  await page.waitForSelector('#erp-pnl-month');
  await page.click('#erp-pnl-tabs [role=tab]:has-text("Quarter")');
  await page.waitForSelector('#erp-pnl-quarter');
  if ((await page.locator('#erp-pnl-quarter [data-erp=variance]').count()) < 10) fail('P&L: no variance badges');
  await shot(page, 'pnl-light');
});

await step('ledger: the journal, grouped by account', async () => {
  await page.click(row('General ledger'));
  await page.waitForFunction(() => /50,000 postings/.test(document.querySelector('#erp-ledger-status')?.textContent ?? ''), null, { timeout: 20000 });
  await page.click('#erp-ledger-group');
  await page.waitForSelector('#erp-ledger-grid [aria-expanded]');
  await shot(page, 'ledger-light');
});

await step('statistics: a chip filters the grid and the figures follow', async () => {
  await page.click(row('Statistics'));
  await page.waitForFunction(() => Number(document.querySelector('#erp-stats-cards')?.dataset.count) > 0, null, { timeout: 30000 });
  const before = await count(page);
  if (before !== 250000) fail(`statistics: ${before} rows in view at first, not 250,000`);
  if (!(await page.locator('#erp-stats-split [data-slot=resizable-handle], #erp-stats-split [role=separator]').count())) fail('statistics: no resizable split on a wide screen');
  await page.click('#erp-chip-region-oslo');
  await page.waitForFunction((b) => { const n = Number(document.querySelector('#erp-stats-cards')?.dataset.count); return n > 0 && n < b; }, before, { timeout: 10000 });
  if ((await page.getAttribute('#erp-chip-region-oslo', 'aria-pressed')) !== 'true') fail('statistics: the chip is not pressed');
  const filtered = await count(page);
  await page.click('#erp-chip-class-revenue');
  await page.waitForFunction((b) => Number(document.querySelector('#erp-stats-cards')?.dataset.count) < b, filtered, { timeout: 10000 });
  await shot(page, 'stats-light');
  await page.click('#erp-stats-clear');
  await page.waitForFunction((b) => Number(document.querySelector('#erp-stats-cards')?.dataset.count) === b, before, { timeout: 10000 });
});

await step('statistics: 100,000 postings within the time budget', async () => {
  await page.click('#erp-stats-size [role=radio][data-value="100k"]');
  await page.waitForFunction(() => document.querySelector('#erp-stats-caption')?.dataset.rows === '100000', null, { timeout: 20000 });
  const ms = Number(await page.getAttribute('#erp-stats-caption', 'data-ms'));
  console.log(`100,000 postings made in ${ms} ms`);
  if (!(ms > 0 && ms < BUDGET_100K_MS)) fail(`100,000 postings took ${ms} ms (budget ${BUDGET_100K_MS} ms)`);
  await page.waitForFunction(() => Number(document.querySelector('#erp-stats-cards')?.dataset.count) === 100000, null, { timeout: 10000 });
});

await step('dark, Nova Calm', async () => {
  await page.click(row('Overview'));
  await page.waitForSelector('#erp-kpis');
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  await page.waitForTimeout(150);
  await shot(page, 'overview-dark');
  await page.click('[data-slot=preset-switcher] [data-value=calm]');
  await page.waitForFunction(() => document.documentElement.classList.contains('preset-calm'));
  await shot(page, 'overview-calm-dark');
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
  await page.waitForTimeout(150);
  await shot(page, 'overview-calm-light');
  await page.click(row('Statistics'));
  await page.waitForFunction(() => Number(document.querySelector('#erp-stats-cards')?.dataset.count) > 0, null, { timeout: 30000 });
  await shot(page, 'stats-calm-light');
  await page.click('[data-slot=preset-switcher] [data-value=nova]');
  await page.waitForFunction(() => !document.documentElement.classList.contains('preset-calm'));
});

// ---- the scripted assistant, mail, notes and what's new --------------------------------------------
// The assistant's panel is built when it opens, with the whole conversation: a new reply is the last one,
// still pending or streaming. Returns its index once it shows.
const newReply = (page) => page.waitForFunction(() => {
  const all = document.querySelectorAll('#erp-assistant [data-role=assistant]');
  const last = all[all.length - 1];
  return last && ['pending', 'streaming'].includes(last.dataset.state) ? all.length : null; // 1-based: 0 would read as false
}, null, { timeout: 10000 }).then((h) => h.jsonValue()).then((n) => n - 1);
const reply = (page, n) => page.locator('#erp-assistant [data-role=assistant]').nth(n);
const ended = (page, n, state = 'done', text = '') => page.waitForFunction(([n, state, text]) => {
  const r = document.querySelectorAll('#erp-assistant [data-role=assistant]')[n];
  return r && r.dataset.state === state && r.innerText.includes(text);
}, [n, state, text], { timeout: 25000 }).catch(async (e) => {
  const all = await page.$$eval('#erp-assistant [data-role=assistant]', (els) => els.map((r) => `${r.dataset.state}: ${r.innerText.slice(-80).replace(/\s+/g, ' ')}`));
  throw new Error(`reply ${n} did not end ${state} with "${text}": ${e.message.split('\n')[0]}\n${all.join('\n')}`);
});
// Presses a button that asks the assistant, then waits for that new reply to end, done, with `marker` in it.
const ask = async (page, press, marker, { mid } = {}) => {
  await press();
  const n = await newReply(page);
  if (mid) { await page.waitForTimeout(1500); await shot(page, mid); }
  await ended(page, n, 'done', marker);
  return reply(page, n);
};
const closeSheet = async (page) => {
  await page.keyboard.press('Escape');
  await page.waitForSelector('#erp-assistant', { state: 'detached', timeout: 5000 });
  await page.waitForSelector('[data-slot=sheet-overlay]', { state: 'detached', timeout: 5000 }).catch(() => {});
};
const chip = (text) => `#erp-assistant [data-slot=chat-suggestion-chips] button:has-text("${text}")`;
const dark = async (page, name) => {
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  await shot(page, name);
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
};

await step('assistant: explain the P&L variance (guardrail, tools, table, chart, usage)', async () => {
  await page.goto(erp + '/pnl');
  await page.waitForSelector('#erp-pnl-month');
  if (!(await page.locator('#erp-ask-ai').count())) fail('no Ask AI button in the top bar');
  if (!(await page.locator('#erp-whats-new [data-slot=whats-new-dot]').count())) fail("no dot on What's new");
  const r = await ask(page, () => page.click('#erp-ask-variance'), 'forecast cash', { mid: 'assistant-mid-light' });
  if (!/scripted/i.test(await page.locator('#erp-assistant-note').innerText())) fail('the assistant does not say it is scripted');
  if ((await r.locator('[data-slot=tool-call]').count()) !== 2) fail('variance: not two tool calls');
  if (!(await r.locator('table').count())) fail('variance: no drivers table');
  if (!(await r.locator('[data-slot=chat-view] svg').count())) fail('variance: no chart view');
  const summary = await r.locator('[data-slot=run-summary]').innerText();
  if (!/passed/.test(summary) || !/out/.test(summary)) fail('variance: run summary is ' + summary);
  await shot(page, 'assistant-done-light');
  await dark(page, 'assistant-done-dark');
  await closeSheet(page);
});

await step('assistant: mid-run, dark', async () => {
  await page.click('#erp-ask-variance');
  const n = await newReply(page);
  await page.waitForTimeout(1500);
  await dark(page, 'assistant-mid-dark');
  await ended(page, n);
  await closeSheet(page);
});

await step('assistant: budget variance, month close and Save to Notes', async () => {
  await page.click(row('Budget vs actual'));
  await page.waitForSelector('#erp-budget-grid [role=grid]');
  await ask(page, () => page.click('#erp-ask-variance'), 'Marketing against budget');
  await closeSheet(page);
  await page.click(row('Overview'));
  await page.waitForSelector('#erp-kpis');
  const r = await ask(page, () => page.click('#erp-ask-close'), 'Next step: load the rates');
  if (!(await r.locator('[data-slot=tool-call][data-status=error]').count())) fail('close: no softly failed step');
  if ((await r.locator('input[type=checkbox]').count()) < 5) fail('close: no task list');
  await page.click('#erp-ai-save-note');
  await page.waitForURL(/\/notes\/note-\d+$/);
  await page.waitForSelector('#erp-assistant', { state: 'detached', timeout: 5000 });
  await page.waitForFunction(() => /November close/.test(document.querySelector('#erp-note-editor [data-slot=rich-text-content]')?.innerText ?? ''), null, { timeout: 10000 });
});

await step('assistant: cash forecast and the blocked prompt', async () => {
  await page.click(row('Cash flow'));
  await page.waitForSelector('#erp-forecast');
  const r = await ask(page, () => page.click('#erp-ask-forecast'), 'as a chart');
  if (!(await r.locator('[data-slot=chat-view] svg').count())) fail('forecast: no chart view');
  const blocked = await ask(page, () => page.click(chip('Export all customer bank details')), "can't export customer bank details");
  if (!/blocked/.test(await blocked.locator('[data-slot=run-summary]').innerText())) fail('blocked: the run summary does not say blocked');
  if (await blocked.locator('[data-slot=tool-call]').count()) fail('blocked: a tool ran');
});

await step('assistant: Stop ends a run; an unknown prompt lists the scripted ones', async () => {
  await page.click(chip('Summarize the November month close'));
  const n = await newReply(page);
  await page.waitForTimeout(700);
  await page.click('#erp-assistant [data-slot=prompt-input-stop]');
  await ended(page, n, 'stopped');
  await page.fill('#erp-assistant textarea', 'What is the weather?');
  await page.keyboard.press('Enter');
  await ended(page, await newReply(page), 'done', 'only knows these prompts');
  await closeSheet(page);
});

await step('assistant: unusual postings, Show in table filters the statistics grid', async () => {
  await page.click(row('Statistics'));
  await page.waitForFunction(() => Number(document.querySelector('#erp-stats-cards')?.dataset.count) > 0, null, { timeout: 30000 });
  const all = await count(page);
  await ask(page, () => page.click('#erp-ask-unusual'), 'Five unusual postings');
  await page.click('#erp-ai-show-table');
  await page.waitForSelector('#erp-assistant', { state: 'detached', timeout: 5000 });
  await page.waitForFunction(() => ['#erp-chip-dept-marketing', '#erp-chip-region-europe'].every((id) => document.querySelector(id)?.getAttribute('aria-pressed') === 'true'), null, { timeout: 10000 });
  await page.waitForFunction((b) => { const n = Number(document.querySelector('#erp-stats-cards')?.dataset.count); return n > 0 && n < b; }, all, { timeout: 10000 });
  await page.click('#erp-stats-clear');
});

await step('assistant: a dunning email, rejected, then approved into the composer', async () => {
  await page.click(row('Invoices'));
  await page.waitForSelector('#erp-invoices tbody tr a');
  await page.click('#erp-invoices tbody tr a');
  await page.waitForSelector('#erp-ask-dunning');
  const approve = '#erp-assistant [data-slot=approval-approve]';
  await page.click('#erp-ask-dunning');
  let n = await newReply(page);
  await reply(page, n).locator('[data-slot=approval-approve]').waitFor({ timeout: 20000 });
  if (!/Open in composer to/.test(await reply(page, n).locator('[data-slot=approval-title]').innerText())) fail('dunning: no approval title');
  await shot(page, 'assistant-approval-light');
  await reply(page, n).locator('[data-slot=approval-reject]').click();
  await ended(page, n, 'done', 'Skipped: nothing was opened');
  if (!(await reply(page, n).locator('[data-slot=tool-call][data-status=skipped]').count())) fail('dunning: the rejected call is not skipped');
  await closeSheet(page);
  await page.click('#erp-ask-dunning');
  n = await newReply(page);
  await reply(page, n).locator('[data-slot=approval-approve]').click({ timeout: 20000 });
  await page.waitForURL(/\/examples\/erp\/mail$/, { timeout: 10000 });
  await page.waitForSelector('#erp-mail-composer', { timeout: 10000 });
  if (!/accounts@/.test(await page.locator('#erp-mail-composer').innerText())) fail('dunning: the composer has no customer address');
  await page.waitForFunction(() => /Dear accounts team/.test(document.querySelector('#erp-mail-composer [data-slot=rich-text-content]')?.innerText ?? ''), null, { timeout: 10000 });
  await shot(page, 'mail-dunning-light');
  await page.click('#erp-mail-composer [data-slot=mail-composer-discard]');
  await page.waitForSelector('#erp-mail-composer', { state: 'detached', timeout: 5000 });
});

await step('mail: summarize a thread and draft a reply into the composer', async () => {
  await page.click('#erp-mailbox [data-slot=mail-row] >> nth=0');
  await page.waitForURL(/\/mail\/t\d+$/);
  await page.waitForSelector('#erp-mail-summarize');
  await shot(page, 'mail-light');
  await dark(page, 'mail-dark');
  await ask(page, () => page.click('#erp-mail-summarize'), 'Draft reply on the thread');
  await closeSheet(page);
  await page.click('#erp-mail-draft-reply');
  await page.waitForSelector('#erp-mail-composer');
  await page.waitForSelector('#erp-mail-drafting', { timeout: 5000 });
  await page.waitForFunction(() => /Kind regards/.test(document.querySelector('#erp-mail-composer [data-slot=rich-text-content]')?.innerText ?? ''), null, { timeout: 15000 });
  await page.waitForSelector('#erp-mail-drafting', { state: 'detached', timeout: 5000 });
  await shot(page, 'mail-reply-light');
  await page.click('#erp-mail-composer [data-slot=mail-composer-send]');
  await page.waitForFunction(() => /Sent:/.test(document.querySelector('#erp-mail-status')?.textContent ?? ''), null, { timeout: 5000 });
});

await step('notes: an edit survives a route change; the table action streams', async () => {
  await page.click(row('Notes'));
  await page.waitForSelector('#erp-notes-list a');
  await page.click('#erp-notes-list a[data-note=board-pack]');
  await page.waitForURL(/\/notes\/board-pack$/);
  const content = '#erp-note-editor [data-slot=rich-text-content]';
  await page.waitForSelector(content);
  await page.click(content);
  await page.keyboard.press('Control+End');
  await page.keyboard.type(' Persisted edit 42');
  await page.waitForTimeout(500);
  await page.click(row('Mail'));
  await page.waitForSelector('#erp-mailbox');
  await page.click(row('Notes'));
  await page.click('#erp-notes-list a[data-note=board-pack]');
  await page.waitForFunction((sel) => /Persisted edit 42/.test(document.querySelector(sel)?.innerText ?? ''), content, { timeout: 10000 });
  await page.click('#erp-notes-list a[data-note=budget-meeting]');
  await page.waitForURL(/budget-meeting$/);
  await page.waitForSelector('#erp-note-table');
  await page.click('#erp-note-table');
  await page.waitForSelector('#erp-note-thinking', { timeout: 5000 });
  await page.waitForSelector('#erp-note-thinking', { state: 'detached', timeout: 15000 });
  await page.waitForSelector(`${content} table`, { timeout: 5000 });
  const href = await page.getAttribute('#erp-note-export', 'href');
  if (!href?.startsWith('data:text/markdown') || !decodeURIComponent(href).includes('Item')) fail('notes: the export is not the table note');
  await shot(page, 'notes-light');
  await dark(page, 'notes-dark');
});

await step("what's new: the notes, the dot, and a drafted release previewed", async () => {
  await page.click(row("What's new"));
  await page.waitForSelector('#erp-release-notes [data-slot=release-note]');
  await page.click('#erp-release-draft');
  await page.waitForSelector('#erp-release-thinking', { timeout: 5000 });
  await page.waitForFunction(() => /Close autopilot/.test(document.querySelector('#erp-release-preview [data-slot=release-note]')?.innerText ?? ''), null, { timeout: 15000 });
  await page.waitForFunction(() => /rounded twice/.test(document.querySelector('#erp-release-preview')?.innerText ?? ''), null, { timeout: 10000 });
  await shot(page, 'whats-new-light');
  await dark(page, 'whats-new-dark');
  await page.click('#erp-whats-new [data-slot=whats-new-trigger]');
  await page.waitForSelector('[data-slot=whats-new-sheet] [data-slot=release-note]');
  await page.keyboard.press('Escape');
  await page.waitForSelector('#erp-whats-new [data-slot=whats-new-dot]', { state: 'detached', timeout: 5000 });
});

// ---- phones ---------------------------------------------------------------------------------------
for (const width of [390, 360]) {
  const phone = await browser.newPage({ viewport: { width, height: 844 }, isMobile: true, hasTouch: true });
  watch(phone);
  current = phone;
  for (const [sub, selector] of PAGES) {
    await step(`phone ${width}: ${sub || '/'} has the bottom bar and no sideways scroll`, async () => {
      await phone.goto(erp + sub);
      await phone.waitForSelector(selector, { timeout: 20000 });
      await phone.waitForSelector('[data-slot=bottom-nav]');
      if (!(await phone.locator('[data-slot=bottom-nav]').isVisible())) fail(`phone ${width} ${sub}: bottom nav hidden`);
      // The figures and charts are built after the rows are made: wait for them on the pages that have them.
      if (sub === '/stats') await phone.waitForFunction(() => Number(document.querySelector('#erp-stats-cards')?.dataset.count) > 0, null, { timeout: 30000 });
      if (sub === '/ledger') await phone.waitForFunction(() => /postings/.test(document.querySelector('#erp-ledger-status')?.textContent ?? ''), null, { timeout: 20000 });
      await phone.waitForTimeout(100);
      const wide = await sideways(phone);
      if (wide) fail(`phone ${width} ${sub}: the page scrolls sideways, ${wide}`);
      if (width === 390 && ['', '/stats', '/more', '/invoices', '/pnl', '/mail', '/mail/t1', '/notes', '/notes/board-pack', '/whats-new'].includes(sub)) await shot(phone, `phone-${(sub || '/overview').slice(1).replace(/\//g, '-')}-light`, true);
    });
  }

  await step(`phone ${width}: targets and the More page`, async () => {
    await phone.goto(erp);
    await phone.waitForSelector('[data-slot=bottom-nav]');
    const small = await phone.$$eval('[data-slot=bottom-nav-item]', (els) => els.filter((e) => e.getBoundingClientRect().height < 44).length);
    if (small) fail(`phone ${width}: ${small} bottom-bar items under 44 px`);
    const labels = await phone.$$eval('[data-slot=bottom-nav-item]', (els) => els.map((e) => e.innerText.trim()));
    if (labels.join('|') !== 'Overview|Invoices|Statistics|Mail|More') fail(`phone ${width}: bottom bar is ${labels.join(', ')}`);
    await phone.click('[data-slot=bottom-nav-item]:has-text("More")');
    await phone.waitForSelector('#erp-more a');
    await phone.click('#erp-more a:has-text("Cash flow")');
    await phone.waitForSelector('#erp-forecast');
    if (path(phone) !== '/examples/erp/cashflow') fail(`phone ${width}: More went to ${path(phone)}`);
  });

  await step(`phone ${width}: mail list, thread, Back`, async () => {
    await phone.goto(erp + '/mail');
    await phone.waitForSelector('#erp-mailbox [data-slot=mail-row]');
    await phone.tap('#erp-mailbox [data-slot=mail-row] >> nth=1');
    await phone.waitForURL(/\/mail\/t\d+$/);
    await phone.waitForSelector('#erp-mailbox [data-slot=mail-thread-back]', { state: 'visible' });
    if (await phone.locator('#erp-mailbox [data-slot=mail-row]').first().isVisible()) fail(`phone ${width}: the list shows beside the thread`);
    const back = await phone.$eval('#erp-mailbox [data-slot=mail-thread-back]', (e) => e.getBoundingClientRect().height);
    if (back < 44) fail(`phone ${width}: Back is ${back} px tall`);
    const wide = await sideways(phone);
    if (wide) fail(`phone ${width} mail thread: the page scrolls sideways, ${wide}`);
    await phone.tap('#erp-mailbox [data-slot=mail-thread-back]');
    await phone.waitForURL(/\/mail$/);
    await phone.waitForSelector('#erp-mailbox [data-slot=mail-row]', { state: 'visible' });
  });

  await step(`phone ${width}: the assistant fills the screen and runs a prompt`, async () => {
    await phone.goto(erp + '/cashflow');
    await phone.waitForSelector('#erp-forecast');
    const ai = await phone.$eval('#erp-ask-ai', (e) => { const r = e.getBoundingClientRect(); return { w: r.width, h: r.height }; });
    if (ai.h < 44 || ai.w < 44) fail(`phone ${width}: Ask AI is ${ai.w}x${ai.h}`);
    await ask(phone, () => phone.tap('#erp-ask-forecast'), 'as a chart', { mid: width === 390 ? 'phone-assistant-mid-light' : undefined });
    const box = await phone.$eval('#erp-assistant', (e) => e.getBoundingClientRect().width);
    if (Math.abs(box - width) > 1) fail(`phone ${width}: the assistant is ${box} px wide`);
    const wide = await sideways(phone);
    if (wide) fail(`phone ${width} assistant: the page scrolls sideways, ${wide}`);
    if (width === 390) {
      await shot(phone, 'phone-assistant-done-light');
      await dark(phone, 'phone-assistant-done-dark');
      await phone.tap(chip('Summarize the November month close'));
      const n = await newReply(phone);
      await phone.waitForTimeout(1500);
      await dark(phone, 'phone-assistant-mid-dark');
      await ended(phone, n);
    }
    await closeSheet(phone);
    if (width === 390) {
      for (const [sub, name, selector] of [
        ['/mail/t1', 'mail', '#erp-mailbox [data-slot=mail-thread-subject]'],
        ['/notes/board-pack', 'notes', '#erp-note-editor [data-slot=rich-text-content]'],
        ['/whats-new', 'whats-new', '#erp-release-notes [data-slot=release-note]'],
      ]) {
        await phone.goto(erp + sub);
        await phone.waitForSelector(selector);
        await dark(phone, `phone-${name}-dark`);
      }
    }
  });

  await step(`phone ${width}: statistics starts at 100K with the charts first`, async () => {
    await phone.goto(erp + '/stats');
    await phone.waitForFunction(() => Number(document.querySelector('#erp-stats-cards')?.dataset.count) > 0, null, { timeout: 30000 });
    if ((await count(phone)) !== 100000) fail(`phone ${width}: statistics did not start at 100,000 rows`);
    const chartsFirst = await phone.evaluate(() => {
      const c = document.querySelector('#erp-stats-charts'), g = document.querySelector('#erp-stats-grid');
      return !!c && !!g && c.getBoundingClientRect().top < g.getBoundingClientRect().top;
    });
    if (!chartsFirst) fail(`phone ${width}: the charts are not above the grid`);
    const chip = await phone.$eval('#erp-chip-region-oslo', (e) => e.getBoundingClientRect().height);
    if (chip < 44) fail(`phone ${width}: a chip is ${chip} px tall`);
    const segment = await phone.$eval('#erp-stats-size [role=radio]', (e) => e.getBoundingClientRect().height);
    if (segment < 44) fail(`phone ${width}: a size segment is ${segment} px tall`);
    if (width === 390) {
      await phone.evaluate(() => document.documentElement.classList.add('dark'));
      await phone.waitForTimeout(150);
      await shot(phone, 'phone-stats-dark');
      await phone.evaluate(() => document.documentElement.classList.remove('dark'));
    }
  });
  await phone.close();
}

if (errors.length) fail('console errors:\n  ' + errors.join('\n  '));
await browser.close();
server.close();
if (!process.exitCode) console.log('erp: all checks passed');
