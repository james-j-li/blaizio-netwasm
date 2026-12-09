// Pawtrace's demos in the site: links out to Pawtrace's own site, nothing of Pawtrace built in. Agent Flow,
// Ask Your Data and AI Usage in the components index, the sidebar, the phone menu, search (a click and
// Enter) and the landing page, each a real <a target=_blank rel=noopener> to the live demo, marked as
// external; their light pages (/components/agent-flow, ...) with one h1, the picture, "Open the live
// demo" opening a new tab (the request to Pawtrace's site is answered here, no network needed) and no
// tab opened by itself; phones (390x844, 360x640, touch): 44px targets, no sideways scroll; Nova and
// Nova Calm, light and dark; no console errors; and no Pawtrace assembly in the published site.
// Usage (from the repo root):
//   dotnet publish site -c Release -o artifacts/site
//   node tests/e2e/pawtrace.mjs artifacts/site [screenshots-dir]
import { createServer } from 'node:http';
import { readFile, readdir, stat } from 'node:fs/promises';
import { extname, join, relative } from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const root = process.argv[2] ?? 'artifacts/site';
const shots = process.argv[3];
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml', '.txt': 'text/plain', '.webp': 'image/webp' };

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

const site = 'https://james-j-li.github.io/Pawtrace/';
const demos = [
  { slug: 'agent-flow', label: 'Agent Flow', live: site + 'flow', code: 'PtAgentWorkspace', guide: site + 'how-it-works' },
  { slug: 'ask-your-data', label: 'Ask Your Data', live: site + 'data', code: 'ChartSpec', guide: 'https://github.com/james-j-li/Pawtrace/blob/main/docs/views.md' },
  { slug: 'ai-usage', label: 'AI Usage', live: site + 'usage', code: 'PtAiUsage', guide: 'https://github.com/james-j-li/Pawtrace/blob/main/docs/usage.md' },
];

const browser = await chromium.launch();
let passed = 0, failed = 0;
const fail = (msg) => { console.error('FAIL', msg); failed++; process.exitCode = 1; };
const check = (ok, msg) => { if (ok) passed++; else fail(msg); };
const step = async (name, run) => {
  try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]} @${(e.stack.match(/pawtrace.mjs:(\d+)/g) ?? []).join(',')}`); }
};
const shot = async (page, name, options = {}) => { if (shots) await page.screenshot({ path: join(shots, `pawtrace-${name}.png`), ...options }); };

const overflow = (page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// A link out, as every list must render it: href, a new tab, noopener, the glyph and the words for a
// screen reader.
const linkOut = (page, selector) => page.$eval(selector, (a) => ({
  tag: a.tagName, href: a.getAttribute('href'), target: a.getAttribute('target'), rel: a.getAttribute('rel') ?? '',
  icon: a.querySelector('[data-external-icon]') !== null || a.closest('[role=option]')?.querySelector('[data-external-icon]') != null,
  sr: a.textContent.includes('opens in a new tab'),
}));
const checkLinkOut = async (page, selector, live, where) => {
  const l = await linkOut(page, selector);
  check(l.tag === 'A' && l.href === live && l.target === '_blank' && /\bnoopener\b/.test(l.rel), `${where}: not a link out to ${live}: ${JSON.stringify(l)}`);
  check(l.icon, `${where}: no external-link glyph`);
  check(l.sr, `${where}: no "opens in a new tab" for screen readers`);
};

async function open(path, viewport, options = {}, preset = null) {
  const context = await browser.newContext({ viewport, deviceScaleFactor: shots ? 2 : 1, ...options });
  if (preset) await context.addInitScript((p) => localStorage.setItem('blaizio-preset', p), preset);
  // Pawtrace's site is answered here: a popup loads this instead of the network.
  const requested = [];
  await context.route('https://james-j-li.github.io/**', (route) => {
    requested.push(route.request().url());
    return route.fulfill({ status: 200, contentType: 'text/html', body: '<!doctype html><title>Pawtrace (stub)</title><p>stub</p>' });
  });
  const page = await context.newPage();
  const errors = [];
  page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
  page.on('pageerror', (e) => errors.push(String(e)));
  if (path) {
    await page.goto(base + path);
    await page.waitForSelector('#main');
  }
  return { page, context, errors, requested };
}

// Does `act` open exactly one new tab, at `url`? The page itself stays where it is.
async function opensTab(context, page, act, url, where) {
  const before = page.url();
  const popups = [];
  const onPage = (p) => popups.push(p);
  context.on('page', onPage);
  await act();
  const deadline = Date.now() + 5000;
  while (popups.length === 0 && Date.now() < deadline) await page.waitForTimeout(50);
  await page.waitForTimeout(400); // a second tab, if one were coming
  context.off('page', onPage);
  check(popups.length === 1, `${where}: opened ${popups.length} tabs, not 1`);
  if (popups[0]) {
    await popups[0].waitForLoadState('domcontentloaded').catch(() => {});
    check(popups[0].url() === url, `${where}: the new tab is at ${popups[0].url()}, not ${url}`);
    for (const p of popups) await p.close();
  }
  check(page.url() === before, `${where}: the page itself went to ${page.url()}`);
}

// ---- the published site holds nothing of Pawtrace's code ------------------------------------------
await step('published', async () => {
  const files = [];
  const walk = async (dir) => {
    for (const e of await readdir(dir, { withFileTypes: true })) {
      const p = join(dir, e.name);
      if (e.isDirectory()) await walk(p); else files.push(p);
    }
  };
  await walk(root);
  const named = files.map((f) => relative(root, f)).filter((f) => /pawtrace/i.test(f) && !/^img[\\/]pawtrace[\\/][a-z-]+\.webp$/.test(f));
  check(named.length === 0, `published: files named after Pawtrace: ${named.join(', ')}`);
  // Type names only Pawtrace's assemblies have (the code samples on the light pages are text, and name
  // none of these).
  const markers = ['Pawtrace.Demos', 'SupportAgentDemo', 'DataAnalystDemo', 'AiUsageDemo', 'PtAgentFlow', 'PtRunInspector', 'pawtrace.source.css'];
  for (const f of files.filter((f) => /\.(wasm|dll|json|mjs|js|css|html)$/.test(f))) {
    const bytes = await readFile(f);
    const ascii = bytes.toString('latin1');
    const utf16 = bytes.toString('utf16le');
    const hit = markers.filter((m) => ascii.includes(m) || utf16.includes(m));
    check(hit.length === 0, `published: ${relative(root, f)} has ${hit.join(', ')}`);
  }
  const wasm = files.find((f) => f.endsWith('BlaizioNw.Site.wasm'));
  if (wasm) console.log(`BlaizioNw.Site.wasm: ${(await stat(wasm)).size.toLocaleString('en-US')} bytes`);
});

// ---- the components index ----------------------------------------------------------------------------
await step('index', async () => {
  const { page, context, errors } = await open('/components', { width: 1440, height: 900 });
  await page.waitForSelector('#components-grid [data-component]');
  await page.click('[data-category=AI]');
  await page.waitForFunction(() => document.querySelectorAll('#components-grid [data-component]').length < 20);
  const ai = await page.$$eval('#components-grid [data-component]', (els) => els.map((e) => e.dataset.component));
  for (const d of demos) {
    check(ai.includes(d.slug), `index: AI lacks ${d.slug}: ${ai}`);
    const card = `#components-grid [data-component=${d.slug}]`;
    await checkLinkOut(page, card, d.live, `index ${d.slug}`);
    check((await page.textContent(card)).includes('from Pawtrace'), `index ${d.slug}: the card does not say it is from Pawtrace`);
  }
  await shot(page, 'index-ai');
  await opensTab(context, page, () => page.click('#components-grid [data-component=agent-flow]'), demos[0].live, 'index click');
  check(errors.length === 0, `index console errors: ${errors.join(' | ')}`);
  await context.close();
});

// ---- the light pages, with the sidebar and the neighbours --------------------------------------------
for (const d of demos) {
  await step(`page ${d.slug}`, async () => {
    const { page, context, errors, requested } = await open(`/components/${d.slug}`, { width: 1440, height: 900 }, { colorScheme: 'light' });
    await page.waitForSelector('#pawtrace-open');
    check((await page.title()).startsWith(d.label), `${d.slug}: title ${await page.title()}`);
    check((await page.$$('h1')).length === 1 && (await page.textContent('#main h1')) === d.label, `${d.slug}: not one h1 "${d.label}"`);
    check((await page.textContent('[data-slot=kit-badge]'))?.includes('From Pawtrace'), `${d.slug}: no "From Pawtrace" badge`);
    check((await page.textContent('[data-slot=pawtrace-intro]')).includes('new tab'), `${d.slug}: the intro`);
    await page.waitForFunction(() => { const i = document.querySelector('[data-slot=pawtrace-preview] img'); return i && i.complete && i.naturalWidth > 0; }, null, { timeout: 5000 });
    const img = await page.$eval('[data-slot=pawtrace-preview] img', (i) => ({ alt: i.alt, w: i.getAttribute('width'), h: i.getAttribute('height'), nw: i.naturalWidth, nh: i.naturalHeight, ratio: i.getBoundingClientRect().width / i.getBoundingClientRect().height }));
    check(img.alt.length > 60, `${d.slug}: the picture's alt text is too thin: "${img.alt}"`);
    check(Number(img.w) === img.nw && Number(img.h) === img.nh, `${d.slug}: width/height ${img.w}x${img.h} vs the file's ${img.nw}x${img.nh}`);
    check(Math.abs(img.ratio - img.nw / img.nh) < 0.02, `${d.slug}: the picture is stretched (${img.ratio})`);
    await checkLinkOut(page, '#pawtrace-open', d.live, `${d.slug} button`);
    check((await page.textContent('#pawtrace-open')).includes('Open the live demo'), `${d.slug}: the button's words`);
    await checkLinkOut(page, '#pawtrace-guide', d.guide, `${d.slug} guide`);
    check((await page.$$('#pawtrace-try ~ ul li')).length === 3, `${d.slug}: things to try`);
    check((await page.textContent('#pawtrace-code')).includes(d.code), `${d.slug}: the code sample`);
    // Nothing opens by itself, and the page stays put.
    await page.waitForTimeout(800);
    check(context.pages().length === 1 && requested.length === 0, `${d.slug}: opened ${context.pages().length - 1} tabs / ${requested.length} requests on load`);
    check(new URL(page.url()).pathname === `/components/${d.slug}`, `${d.slug}: went to ${page.url()}`);
    // The sidebar: all three, links out, marked as Pawtrace's; this one tinted, without aria-current.
    for (const o of demos) {
      const sel = `aside a[data-component=${o.slug}]`;
      await checkLinkOut(page, sel, o.live, `sidebar ${o.slug} on ${d.slug}`);
      check(await page.$(`${sel} [data-kit=Pawtrace]`) !== null, `sidebar ${o.slug}: no Pawtrace marker`);
      check(await page.getAttribute(sel, 'aria-current') === null, `sidebar ${o.slug}: aria-current on a link out`);
    }
    // The neighbours: a link out when the neighbour is a Pawtrace demo.
    for (const n of await page.$$eval('[data-neighbour]', (els) => els.map((e) => e.dataset.neighbour))) {
      const o = demos.find((x) => x.slug === n);
      if (o) await checkLinkOut(page, `[data-neighbour=${n}]`, o.live, `${d.slug} neighbour ${n}`);
    }
    await shot(page, `${d.slug}-nova-light`);
    await opensTab(context, page, () => page.click('#pawtrace-open'), d.live, `${d.slug} button click`);
    await opensTab(context, page, () => page.click(`aside a[data-component=${d.slug}]`), d.live, `${d.slug} sidebar click`);
    check(errors.length === 0, `${d.slug} console errors: ${errors.join(' | ')}`);
    await context.close();
  });
}

// ---- search: a click on a result, and Enter ------------------------------------------------------------
await step('search', async () => {
  const { page, context, errors } = await open('/components', { width: 1440, height: 900 });
  await page.waitForSelector('#components-grid [data-component]');
  const search = async (text) => {
    await page.click('#site-search');
    await page.waitForSelector('[role=dialog] input');
    await page.keyboard.type(text);
    await page.waitForTimeout(200);
  };
  await search('pawtrace');
  const found = await page.$$eval('[role=dialog] [role=option]:not([hidden])', (els) => els.map((e) => e.textContent));
  for (const d of demos) {
    check(found.some((t) => t.startsWith(d.label)), `search "pawtrace" lacks ${d.label}: ${found.join(' | ')}`);
    await checkLinkOut(page, `[role=dialog] [role=option] a[data-component=${d.slug}]`, d.live, `search ${d.slug}`);
  }
  await shot(page, 'search');
  await opensTab(context, page, () => page.click('[role=dialog] [role=option] a[data-component=ask-your-data]'), demos[1].live, 'search click');
  await page.waitForFunction(() => !document.querySelector('[role=dialog] input'), null, { timeout: 3000 }).catch(() => fail('search click: the dialog stayed open'));
  await search('ai usage');
  await opensTab(context, page, () => page.keyboard.press('Enter'), demos[2].live, 'search Enter');
  await page.waitForFunction(() => !document.querySelector('[role=dialog] input'), null, { timeout: 3000 }).catch(() => fail('search Enter: the dialog stayed open'));
  // A BlaizioNw component still opens in the page.
  await search('accordion');
  await page.keyboard.press('Enter');
  await page.waitForSelector('#main h1:has-text("Accordion")');
  check(context.pages().length === 1, 'search: a component opened a tab');
  check(errors.length === 0, `search console errors: ${errors.join(' | ')}`);
  await context.close();
});

// ---- the landing page --------------------------------------------------------------------------------
await step('landing', async () => {
  const { page, context, errors } = await open('/', { width: 1440, height: 900 });
  await page.waitForSelector('#showcase [data-slot=card]');
  for (const d of demos) await checkLinkOut(page, `#main a[data-component=${d.slug}]`, d.live, `landing ${d.slug}`);
  const kit = await page.textContent('[data-slot=category-kit][data-kit=Pawtrace]');
  check(demos.every((d) => kit?.includes(d.label)) && kit.includes('new tab'), `landing: the AI category's note: ${kit}`);
  await checkLinkOut(page, '#main a[data-family=Pawtrace]', site, 'landing family');
  check(await page.$('#main a[href$="/components/agent-flow"]') === null, 'landing: a link to the light page instead of the demo');
  await opensTab(context, page, () => page.click('#main a[data-component=ai-usage]'), demos[2].live, 'landing click');
  check(errors.length === 0, `landing console errors: ${errors.join(' | ')}`);
  await context.close();
});

// ---- phones: touch, 44px targets, no sideways scroll -------------------------------------------------
for (const viewport of [{ width: 390, height: 844 }, { width: 360, height: 640 }]) {
  const at = `${viewport.width}x${viewport.height}`;
  await step(`phone ${at}`, async () => {
    const { page, context, errors } = await open(null, viewport, { isMobile: true, hasTouch: true, colorScheme: 'light' });
    for (const d of demos) {
      await page.goto(base + `/components/${d.slug}`);
      await page.waitForSelector('#pawtrace-open');
      await page.waitForFunction(() => document.querySelector('[data-slot=pawtrace-preview] img')?.complete);
      check(await overflow(page) <= 0, `${at} ${d.slug}: the page scrolls sideways by ${await overflow(page)}px`);
      const fig = await page.$eval('[data-slot=pawtrace-preview]', (e) => e.getBoundingClientRect().right);
      check(fig <= viewport.width - 8, `${at} ${d.slug}: the picture runs to ${fig}`);
      for (const sel of ['#pawtrace-open', '#pawtrace-guide']) {
        const r = await page.$eval(sel, (e) => e.getBoundingClientRect().toJSON());
        check(r.height >= 43.5 && r.width >= 43.5 && r.right <= viewport.width, `${at} ${d.slug}: ${sel} is ${Math.round(r.width)}x${Math.round(r.height)} at ${Math.round(r.right)}`);
      }
      if (d.slug === 'agent-flow') await shot(page, `phone-${at}`);
      if (d.slug === 'agent-flow' && viewport.width === 390) await shot(page, `phone-${at}-full`, { fullPage: true });
    }
    await opensTab(context, page, () => page.tap('#pawtrace-open'), demos[2].live, `${at} tap`);
    // The phone menu lists them as links out, 44px tall.
    await page.tap('#site-menu');
    await page.waitForSelector('[role=dialog] nav[aria-label=Components]');
    for (const d of demos) {
      const sel = `[role=dialog] a[data-component=${d.slug}]`;
      await checkLinkOut(page, sel, d.live, `${at} menu ${d.slug}`);
      const r = await page.$eval(sel, (e) => e.getBoundingClientRect().toJSON());
      check(r.height >= 43.5, `${at} menu ${d.slug}: ${Math.round(r.height)}px tall`);
    }
    await page.$eval('[role=dialog] a[data-component=agent-flow]', (e) => e.scrollIntoView({ block: 'center' }));
    await page.waitForTimeout(300);
    if (viewport.width === 390) await shot(page, `phone-menu-${at}`);
    await opensTab(context, page, () => page.tap('[role=dialog] a[data-component=agent-flow]'), demos[0].live, `${at} menu tap`);
    // The landing page's AI category: links out, no sideways scroll.
    await page.goto(base + '/');
    await page.waitForSelector('#main a[data-component=agent-flow]');
    check(await overflow(page) <= 0, `${at} landing: the page scrolls sideways`);
    check(errors.length === 0, `${at} console errors: ${errors.join(' | ')}`);
    await context.close();
  });
}

// ---- themes: Nova and Nova Calm, light and dark --------------------------------------------------------
for (const preset of ['nova', 'calm']) {
  await step(`themes ${preset}`, async () => {
    const { page, context, errors } = await open('/components/ask-your-data', { width: 1440, height: 900 }, { colorScheme: 'light' }, preset);
    await page.waitForSelector('#pawtrace-open');
    await page.waitForFunction(() => document.querySelector('[data-slot=pawtrace-preview] img')?.complete);
    check(await page.evaluate(() => document.documentElement.classList.contains('preset-calm')) === (preset === 'calm'), `${preset}: the preset class`);
    const colours = () => page.evaluate(() => ({
      button: getComputedStyle(document.querySelector('#pawtrace-open')).backgroundColor,
      border: getComputedStyle(document.querySelector('[data-slot=pawtrace-preview]')).borderTopColor,
      page: getComputedStyle(document.body).backgroundColor,
    }));
    const light = await colours();
    if (preset === 'calm') await shot(page, 'ask-your-data-calm-light');
    await page.click('header button[aria-label*="theme" i], header [data-slot=theme-toggle], header .bz-theme-toggle');
    await page.waitForFunction(() => document.documentElement.classList.contains('dark'));
    await page.waitForTimeout(250);
    const dark = await colours();
    check(light.page !== dark.page && light.border !== dark.border, `${preset}: the page did not follow dark mode ${JSON.stringify({ light, dark })}`);
    await shot(page, `ask-your-data-${preset}-dark`);
    check(errors.length === 0, `${preset} console errors: ${errors.join(' | ')}`);
    await context.close();
  });
}

await browser.close();
server.close();
console.log(`${passed} checks passed, ${failed} failed`);
