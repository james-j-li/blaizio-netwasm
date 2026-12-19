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
// The first line of a Playwright error becomes the FAIL line (an annotation in CI); the rest, the
// call log of what it tried and waited for, is printed under it so the log says why it timed out.
const detail = (e) => (e?.message ?? String(e)).split('\n').slice(1).filter((l) => l.trim()).map((l) => '\n    ' + l).join('');
const step = async (name, run) => { try { await run(); } catch (e) { fail(`${name}: ${e.message.split('\n')[0]}${detail(e)} @${(e.stack.match(/site.mjs:(\d+)/g) ?? []).join(',')}`); } };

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
  // The timeline animates unless the system asks for reduced motion, which a CI runner may: say which.
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  // Reached from the landing page's family section, as a reader would.
  await page.goto(base + '/');
  await page.click('main a:has-text("Try it live")');
  // The app's timeline, not the prerendered one: its bars are in the HTML before the app starts (InitialViewport), and
  // the viewport loses data-initial once the page has measured it.
  await page.waitForSelector('#scheduler-demo .tl-viewport:not([data-initial]) .bar');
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
  // The timeline in the middle of the window (the page above it may be taller than the window).
  await page.$eval('#scheduler-demo', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
  await page.waitForFunction(() => { const r = document.querySelector('#scheduler-demo').getBoundingClientRect(); return r.top >= 0 && r.bottom <= innerHeight; });
  // Right of the resource grid, under the header, above the summary row and the minimap.
  const vp = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const r = v.getBoundingClientRect(), grid = v.querySelector('.tl-labels').getBoundingClientRect(), foot = v.querySelector('.tl-foot').getBoundingClientRect();
    return { l: grid.right + 10, r: r.right - 160, t: Math.max(r.top, 0) + 60, b: Math.min((foot.height > 0 ? foot.top : r.bottom), innerHeight) - 20 };
  });
  // This week may open on a holiday and a weekend with no work: scroll later until a bar fits.
  const barBoxes = () => page.$$eval('#scheduler-demo .bar', (bars) => bars.map((b) => { const r = b.getBoundingClientRect(); return { x: r.left, y: r.top, w: r.width, h: r.height }; }));
  const fits = (b) => b.x > vp.l && b.x + b.w < vp.r && b.y > vp.t && b.y + b.h < vp.b && b.w > 30;
  // The bars have stopped moving: the same place for three frames in a row (a wheel scroll may glide).
  const barsStill = () => page.evaluate(() => new Promise((done) => {
    let last = '', same = 0;
    const tick = () => {
      const now = [...document.querySelectorAll('#scheduler-demo .bar')].slice(0, 5).map((b) => b.getBoundingClientRect().left).join();
      same = now === last ? same + 1 : 0; last = now;
      if (same >= 3) done(); else requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
  }));
  await barsStill();
  let bar = (await barBoxes()).find(fits);
  for (let i = 0; !bar && i < 12; i++) {
    const before = await page.$eval('#scheduler-demo .bar', (b) => b.getBoundingClientRect().left);
    await page.mouse.move((vp.l + vp.r) / 2, (vp.t + vp.b) / 2);
    await page.mouse.wheel(300, 0);
    await page.waitForFunction((x) => document.querySelector('#scheduler-demo .bar')?.getBoundingClientRect().left !== x, before);
    await barsStill();
    bar = (await barBoxes()).find(fits);
  }
  check(bar, `scheduler: no bar fully on screen to drag (vp ${JSON.stringify(vp)})`);
  const x = bar.x + Math.min(12, bar.w / 3), y = bar.y + bar.h / 2;
  check(await page.evaluate(([px, py]) => !!document.elementFromPoint(px, py)?.closest('#scheduler-demo .bar'), [x, y]), 'scheduler: the drag would not start on a bar');
  await page.mouse.move(x, y);
  await page.mouse.down();
  for (let i = 1; i <= 8; i++) await page.mouse.move(x + i * 12, y);
  await page.mouse.up();
  await page.waitForFunction(() => !document.querySelector('#scheduler-undo').disabled);
  const undoLabel = await page.getAttribute('#scheduler-undo', 'aria-label');
  check(undoLabel?.includes('Move'), `scheduler: undo does not name the move (${undoLabel})`);
  // A drop that overlaps another event asks what to do (it opens a moment after the drop): keep it as it is.
  await page.evaluate(() => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(r, 0)))));
  if (await page.$('[data-scheduler=conflict-surface]')) {
    await page.keyboard.press('Escape');
    await page.waitForSelector('[data-scheduler=conflict-surface]', { state: 'detached' });
  }

  // Level, then undo it.
  await page.click('#scheduler-level');
  await page.waitForFunction(() => /Levelled|Nothing overlaps/.test(document.querySelector('#scheduler-status').textContent));
  check((await page.textContent('#scheduler-status')).includes('· 0 overlapping'), 'scheduler: overlaps left after Level');
  await page.click('#scheduler-undo');
  await page.waitForFunction(() => !document.querySelector('#scheduler-status').textContent.includes('· 0 overlapping'));

  // The version, from the component itself.
  check(/v\d+\.\d+\.\d+/.test(await page.textContent('#main')), 'scheduler: no version shown');

  // Find scrolls to a job, selects it and pulses it; the keyboard moves it; Ctrl+Z takes that back.
  await page.fill('#scheduler-find', 'Job 250 ');
  await page.press('#scheduler-find', 'Enter');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .bar.selected')?.getAttribute('aria-label')?.startsWith('Job 250 '));
  await page.waitForSelector('#scheduler-demo .bar.tl-pulse', { timeout: 5000 }).catch(() => fail('scheduler: find did not pulse the event'));
  await page.focus('#scheduler-demo .tl-viewport');
  await page.keyboard.press('Shift+ArrowRight');
  await page.waitForFunction(() => /Move Job 250 /.test(document.querySelector('#scheduler-undo').getAttribute('aria-label')));
  await page.keyboard.press('Control+z');
  await page.waitForFunction(() => !/Move Job 250 /.test(document.querySelector('#scheduler-undo').getAttribute('aria-label')));

  // A card on hover, in both themes. First let the glide back and the smooth scroll after the key
  // move finish: a scroll closes the card, and moves the bar away from where the mouse goes.
  await page.waitForTimeout(600);
  await page.waitForFunction(() => {
    const v = document.querySelector('#scheduler-demo .tl-viewport');
    const at = `${v.scrollLeft},${v.scrollTop}`;
    const still = window.__schedulerScroll === at;
    window.__schedulerScroll = at;
    return still && v.getAnimations({ subtree: true }).every((a) => a.playState !== 'running');
  }, null, { polling: 250, timeout: 10000 });
  const hover = await page.$eval('#scheduler-demo .tl-viewport', (v) => {
    const r = v.getBoundingClientRect(), grid = v.querySelector('.tl-labels').getBoundingClientRect(), foot = v.querySelector('.tl-foot').getBoundingClientRect();
    const bottom = foot.height > 0 ? foot.top : r.bottom;
    const b = [...v.querySelectorAll('.bar')].map((b) => ({ b, r: b.getBoundingClientRect() }))
      .find(({ r: q }) => q.width > 40 && q.left > grid.right + 20 && q.right < r.right - 40 && q.top > r.top + 60 && q.bottom < bottom - 100);
    return b && { x: b.r.left + 16, y: b.r.top + 12, name: b.b.getAttribute('aria-label') };
  });
  check(hover, 'scheduler: no bar to hover');
  await page.mouse.move(hover.x, hover.y, { steps: 3 });
  await page.waitForSelector('#scheduler-demo .tl-card.open', { timeout: 5000 }).catch(() => fail('scheduler: no hover card'));
  check((await page.textContent('#scheduler-demo .tl-card')).startsWith(hover.name), 'scheduler: the hover card does not name the bar');
  await page.waitForTimeout(250);
  await both(page, 'scheduler-card');
  await page.mouse.move(5, 5);

  // Weeks zoom (from the zoom menu) is drawn on the canvas.
  await page.click('[data-scheduler=zoom-menu]');
  await page.click('[data-scheduler=zoom-list] [data-scheduler=preset-weeks]');
  await page.waitForFunction(() => document.querySelector('#scheduler-demo .tl-overview')?.style.display === 'block');
  await page.waitForTimeout(150);
  await both(page, 'scheduler-weeks');

  // Leaving the page detaches it: another page's keys are its own.
  await page.click('header nav a[href$="components"]');
  await page.waitForSelector('#components-grid');
});

await step('plot', async () => {
  await page.goto(base + '/');
  await page.click('main a[href$="plot"]:has-text("Try it live")');
  await page.waitForSelector('#plot-ts [data-backend]');
  check(new URL(page.url()).pathname === prefix + '/plot', 'plot: wrong page ' + page.url());
  check((await page.title()).startsWith('Plot'), 'plot: title');
  check((await page.getAttribute('#plot-ts [data-backend]', 'data-backend')) === 'webgl2', 'plot: not drawing with WebGL2');
  await page.waitForFunction(() => /vertices drawn/.test(document.querySelector('#plot-ts-status').textContent));
  check((await page.textContent('#plot-ts-title')).startsWith('1M points'), 'plot: not a million points');

  // The surface for a chart, by the chart's id (plot.mjs keeps them in globalThis.bzPlot for this).
  const surface = (id) => `[...globalThis.bzPlot.surfaces.values()].find((s) => s.host.closest('#${id}'))`;
  const view = (id) => page.evaluate(`(() => { const s = ${surface(id)}; return { ...s.view, drawn: s.series.map((x) => x && { ...x.draw }), colors: s.colors }; })()`);
  // Wait for a view to stop easing (frames are slow in a headless browser without a GPU).
  const settle = (id) => page.waitForFunction(`(() => { const s = ${surface(id)}; return s && !s.target && !s.yTarget && !s.dirty; })()`, null, { timeout: 15000 });
  const stage = await page.$eval('#plot-ts [data-slot=plot-stage]', (e) => { const r = e.getBoundingClientRect(); return { x: r.left, y: r.top, w: r.width, h: r.height }; });

  // All of it at first, drawn from a coarse level: two series of 500,000 points in a few thousand vertices.
  const all = await view('plot-ts');
  check(all.drawn[0].level >= 3 && all.drawn[0].count < 20000, `plot: drew level ${all.drawn[0].level}, ${all.drawn[0].count} vertices at full view`);

  // Hover: the tooltip has both sensors' values.
  await page.mouse.move(stage.x + stage.w / 2, stage.y + stage.h / 3);
  await page.waitForSelector('#plot-ts [data-slot=plot-tooltip]');
  check((await page.$$('#plot-ts .bz-plot-tooltip-row')).length === 2, 'plot: tooltip rows');

  // The wheel zooms in around the pointer, down to the points themselves (level 0).
  for (let i = 0; i < 40; i++) { await page.mouse.wheel(0, -200); await page.waitForTimeout(16); }
  await settle('plot-ts');
  const zoomed = await view('plot-ts');
  check(zoomed.x1 - zoomed.x0 < (all.x1 - all.x0) / 1000, `plot: wheel zoomed to ${zoomed.x1 - zoomed.x0} of ${all.x1 - all.x0}`);
  check(zoomed.drawn[0].level === 0, `plot: level ${zoomed.drawn[0].level} after zooming in`);

  // A drag pans by the distance dragged.
  const before = zoomed.x0;
  await page.mouse.move(stage.x + stage.w / 2, stage.y + stage.h / 2);
  await page.mouse.down();
  for (let i = 1; i <= 10; i++) await page.mouse.move(stage.x + stage.w / 2 - i * 20, stage.y + stage.h / 2);
  await page.mouse.up();
  await page.waitForTimeout(100);
  check((await view('plot-ts')).x0 > before, 'plot: dragging left did not pan right');

  // A double click shows everything again.
  await page.mouse.dblclick(stage.x + stage.w / 2, stage.y + stage.h / 2);
  await page.waitForTimeout(100);
  await settle('plot-ts');
  const reset = await view('plot-ts');
  check(Math.abs(reset.x0 - all.x0) < 1 && Math.abs(reset.x1 - all.x1) < 1, `plot: double click did not reset: ${reset.x0}..${reset.x1}, not ${all.x0}..${all.x1}`);

  // The legend hides a series.
  await page.click('#plot-ts [data-slot=plot-legend-item]:has-text("Sensor B")');
  check((await page.getAttribute('#plot-ts [data-slot=plot-legend-item]:has-text("Sensor B")', 'aria-pressed')) === 'false', 'plot: legend');
  await page.waitForTimeout(100);
  check((await view('plot-ts')).drawn[1].count === 0, 'plot: a hidden series still draws');
  await page.click('#plot-ts [data-slot=plot-legend-item]:has-text("Sensor B")');

  // The scatter takes a million points.
  await page.click('#plot-scatter-1m');
  await page.waitForFunction(() => document.querySelector('#plot-scatter-title').textContent.startsWith('1M'));
  await page.waitForFunction(() => /1,000,000 vertices/.test(document.querySelector('#plot-scatter-status').textContent));

  // Live: points keep arriving until paused.
  const received = async () => Number((await page.textContent('#plot-live-received')).replace(/\D/g, ''));
  const r0 = await received();
  await page.waitForTimeout(400);
  check((await received()) > r0, 'plot: live data is not arriving');
  await page.click('#plot-live-pause');
  await page.waitForTimeout(100);
  const r1 = await received();
  await page.waitForTimeout(300);
  check((await received()) === r1, 'plot: live data kept arriving after pause');
  await page.click('#plot-live-pause');

  // It takes the theme: dark mode changes the colours the canvas draws with.
  const light = (await view('plot-ts')).colors.bg;
  await page.evaluate(() => document.documentElement.classList.add('dark'));
  await page.waitForTimeout(150);
  check((await view('plot-ts')).colors.bg !== light, 'plot: the canvas did not follow the theme');
  await page.evaluate(() => document.documentElement.classList.remove('dark'));
  await page.waitForTimeout(150);
  await page.evaluate(() => window.scrollTo(0, 0));
  await both(page, 'plot');

  // Leaving the page tears the surfaces down.
  await page.click('header nav a[href$="components"]');
  await page.waitForSelector('#components-grid');
  check((await page.evaluate(() => globalThis.bzPlot.surfaces.size)) === 0, 'plot: surfaces left after leaving the page');
});

await step('data grid', async () => {
  // The nav link, the page title and a live grid; tests/e2e/grid.mjs covers the grid itself.
  await page.goto(base + '/');
  await page.waitForSelector('#showcase [data-slot=card]');
  await page.click('header nav a[href$="/grid"]');
  await page.waitForSelector('#grid-hero [role=grid] [role=gridcell]');
  check(new URL(page.url()).pathname === prefix + '/grid', 'data grid: wrong page ' + page.url());
  check((await page.title()).startsWith('Data Grid'), 'data grid: title');
  await page.click('header nav a[href$="components"]');
  await page.waitForSelector('#components-grid');
  check((await page.evaluate(() => globalThis.bzGrid?.surfaces?.size ?? 0)) === 0, 'data grid: surfaces left after leaving the page');
});

await step('header widths', async () => {
  // The header fits from a tablet to a desktop: no sideways scroll of the page.
  for (const width of [768, 1024, 1440]) {
    await page.setViewportSize({ width, height: 900 });
    await page.goto(base + '/');
    await page.waitForSelector('#showcase [data-slot=card]');
    const over = await page.evaluate(() => document.documentElement.scrollWidth - innerWidth);
    check(over <= 0, `header widths: the page scrolls ${over} px sideways at ${width} px`);
    if (shots) await page.screenshot({ path: join(shots, `site-header-${width}.png`), clip: { x: 0, y: 0, width, height: 64 } });
  }
  await page.setViewportSize({ width: 1440, height: 900 });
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
  check(await phone.isVisible('[role=dialog] a[href$="/grid"]:has-text("Data Grid")'), 'phone: no Data Grid in the menu');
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
