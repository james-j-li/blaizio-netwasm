// Exercises the menu families of the published gallery in Chromium (dropdown menu, context menu,
// menubar, navigation menu, select, combobox, command) and fails on any console error.
// Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/menus.mjs artifacts/gallery [screenshots-dir]
// Needs the playwright package and a Chromium it can launch. A family whose section is not in the
// gallery is skipped.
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
const page = await browser.newPage({ viewport: { width: 1000, height: 800 } });
const errors = [];
page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', (e) => errors.push(String(e)));
let failures = 0;
const fail = (msg) => { console.error('FAIL', msg); failures++; };
const check = (cond, msg) => { if (!cond) fail(msg); };
const has = (sel) => page.$(sel).then((e) => e !== null);
const activeId = () => page.evaluate(() => document.activeElement?.id ?? '');
const activeTest = () => page.evaluate(() => document.activeElement?.getAttribute('data-test') ?? '');
const activeText = () => page.evaluate(() => document.activeElement?.textContent?.trim() ?? '');
const text = (sel) => page.textContent(sel);
const visible = (sel) => page.evaluate((s) => {
  const el = document.querySelector(s);
  if (!el) return false;
  const r = el.getBoundingClientRect();
  return getComputedStyle(el).visibility !== 'hidden' && r.width > 0 && r.height > 0;
}, sel);
const wait = async (sel, opts) => {
  const where = (new Error().stack.split('\n')[2] ?? '').trim();
  try {
    await page.waitForSelector(sel, { timeout: 5000, ...opts });
  } catch {
    throw new Error('timed out waiting for ' + sel + ' ' + JSON.stringify(opts ?? {}) + ' ' + where);
  }
};
const settle = () => page.waitForTimeout(450);
const shot = async (name) => {
  if (!shots) return;
  await page.screenshot({ path: join(shots, name + '.png') });
};
// Screenshots in light, then in dark, of whatever is open.
const shotBoth = async (name) => {
  if (!shots) return;
  await shot(name + '-light');
  await page.evaluate(() => document.documentElement.classList.toggle('dark'));
  await page.waitForTimeout(100);
  await shot(name + '-dark');
  await page.evaluate(() => document.documentElement.classList.toggle('dark'));
};
const section = async (id, run) => {
  if (!(await has(id))) { console.log('skip', id); return; }
  try { await run(); } catch (e) { fail(id + ': ' + e.message); }
  await page.keyboard.press('Escape');
  await page.mouse.click(5, 5);
  await settle();
};

await page.goto(url);
await wait('[data-section]');

await section('[data-test=dd-trigger]', async () => {
  await page.locator('[data-test=dd-trigger]').scrollIntoViewIfNeeded();
  await page.click('[data-test=dd-trigger]');
  await wait('[data-test=dd-content][data-state=open]');
  await settle();
  check(await visible('[data-test=dd-content]'), 'dropdown: content not placed');
  check((await page.getAttribute('[data-test=dd-trigger]', 'aria-expanded')) === 'true', 'dropdown: trigger not expanded');
  await shotBoth('dropdown-menu');
  await page.keyboard.press('ArrowDown');
  check((await activeText()).startsWith('Profile'), 'dropdown: ArrowDown did not reach the first item, at ' + await activeText());
  await page.keyboard.press('Enter');
  await wait('[data-test=dd-content]', { state: 'detached' });
  check((await text('#dd-state')).includes('selected: profile'), 'dropdown: Enter did not select');
  check((await activeTest()) === 'dd-trigger', 'dropdown: focus did not return to the trigger');
  // Keyboard open lands on the first item; the submenu opens with ArrowRight.
  await page.keyboard.press('ArrowDown');
  await wait('[data-test=dd-content][data-state=open]');
  await settle();
  check((await activeText()).startsWith('Profile'), 'dropdown: ArrowDown on the trigger did not focus the first item');
  await page.focus('[data-test=dd-sub-trigger]');
  await page.keyboard.press('ArrowRight');
  await wait('[data-test=dd-sub-content][data-state=open]');
  await settle();
  check(await visible('[data-test=dd-sub-content]'), 'dropdown: submenu not placed');
  check((await activeText()) === 'Email', 'dropdown: submenu did not focus its first item, at ' + await activeText());
  await shot('dropdown-submenu-light');
  await page.keyboard.press('ArrowLeft');
  await wait('[data-test=dd-sub-content]', { state: 'detached' });
  check((await activeTest()) === 'dd-sub-trigger', 'dropdown: ArrowLeft did not return to the sub-trigger');
  // A checkbox item toggles and closes.
  await page.click('[data-slot=dropdown-menu-checkbox-item]');
  await wait('[data-test=dd-content]', { state: 'detached' });
  check((await text('#dd-state')).includes('status bar: off'), 'dropdown: checkbox item did not toggle');
  // Hover opens the submenu, a click in it selects.
  await page.click('[data-test=dd-trigger]');
  await wait('[data-test=dd-content][data-state=open]');
  await page.hover('[data-test=dd-sub-trigger]');
  await wait('[data-test=dd-sub-content][data-state=open]');
  await settle();
  await page.click('[data-test=dd-sub-content] >> text=Message');
  await wait('[data-test=dd-content]', { state: 'detached' });
  check((await text('#dd-state')).includes('selected: message'), 'dropdown: submenu item did not select');
  // An outside press closes.
  await page.click('[data-test=dd-trigger]');
  await wait('[data-test=dd-content][data-state=open]');
  await page.mouse.click(900, 20);
  await wait('[data-test=dd-content]', { state: 'detached' });
});

await section('[data-test=ctx-area]', async () => {
  // Centred, so the menu has room below the cursor: near the viewport's bottom edge it rightly moves
  // up to stay on screen, and this checks placement at the cursor, not collision handling.
  await page.locator('[data-test=ctx-area]').evaluate((e) => e.scrollIntoView({ block: 'center' }));
  const box = await page.locator('[data-test=ctx-area]').boundingBox();
  const x = box.x + 40, y = box.y + 30;
  // A log of what happens after the press (the menu appearing, scrolls, focus moves), for the
  // failure message below.
  await page.evaluate(() => {
    const log = (window.__ctxLog = []);
    const d = (el) => el === document ? 'document' : el ? `${el.tagName?.toLowerCase()}${el.id ? '#' + el.id : ''}${el.dataset?.slot ? `[data-slot=${el.dataset.slot}]` : ''}` : 'none';
    const t0 = performance.now();
    const at = () => Math.round(performance.now() - t0);
    document.addEventListener('scroll', (e) => log.length < 20 && log.push(`${at()}ms scroll ${d(e.target)}`), true);
    document.addEventListener('focusin', (e) => log.length < 20 && log.push(`${at()}ms focus ${d(e.target)}`), true);
    document.addEventListener('contextmenu', (e) => log.push(`${at()}ms contextmenu ${d(e.target)} prevented=${e.defaultPrevented}`));
    new MutationObserver(() => {
      const c = document.querySelector('[data-test=ctx-content]');
      const state = c ? c.getAttribute('data-state') : 'absent';
      if (log.at(-1)?.endsWith('content ' + state)) return;
      if (log.length < 20) log.push(`${at()}ms content ${state}`);
    }).observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['data-state'] });
  });
  await page.mouse.click(x, y, { button: 'right' });
  try {
    await wait('[data-test=ctx-content][data-state=open]');
  } catch (e) {
    // What the right-click landed on, and where the area is now, so a failure says why.
    const why = await page.evaluate(([px, py]) => {
      const d = (el) => el ? `${el.tagName.toLowerCase()}${el.id ? '#' + el.id : ''}${el.dataset?.slot ? `[data-slot=${el.dataset.slot}]` : ''}${el.dataset?.test ? `[data-test=${el.dataset.test}]` : ''}` : 'none';
      const r = document.querySelector('[data-test=ctx-area]').getBoundingClientRect();
      return `log=[${(window.__ctxLog ?? []).join('; ')}] hit=${d(document.elementFromPoint(px, py))} area=(${Math.round(r.x)},${Math.round(r.y)}) scrollY=${Math.round(scrollY)} focus=${d(document.activeElement)}`;
    }, [x, y]);
    throw new Error(`${e.message} (${why}; clicked ${Math.round(x)},${Math.round(y)})`);
  }
  await settle();
  const r = await page.locator('[data-test=ctx-content]').boundingBox();
  check(Math.abs(r.x - x) < 3 && Math.abs(r.y - y) < 3, `context: content not at the cursor (${r.x},${r.y} vs ${x},${y})`);
  await shotBoth('context-menu');
  await page.keyboard.press('ArrowDown');
  check((await activeText()).startsWith('Back'), 'context: ArrowDown did not reach the first item');
  await page.keyboard.press('ArrowDown');
  check((await activeText()) === 'Reload', 'context: ArrowDown did not skip the disabled item, at ' + await activeText());
  await page.keyboard.press('Enter');
  await wait('[data-test=ctx-content]', { state: 'detached' });
  check((await text('#ctx-state')).includes('selected: reload'), 'context: Enter did not select');
  // A log of what happens after the press (the menu appearing, scrolls, focus moves), for the
  // failure message below.
  await page.evaluate(() => {
    const log = (window.__ctxLog = []);
    const d = (el) => el === document ? 'document' : el ? `${el.tagName?.toLowerCase()}${el.id ? '#' + el.id : ''}${el.dataset?.slot ? `[data-slot=${el.dataset.slot}]` : ''}` : 'none';
    const t0 = performance.now();
    const at = () => Math.round(performance.now() - t0);
    document.addEventListener('scroll', (e) => log.length < 20 && log.push(`${at()}ms scroll ${d(e.target)}`), true);
    document.addEventListener('focusin', (e) => log.length < 20 && log.push(`${at()}ms focus ${d(e.target)}`), true);
    document.addEventListener('contextmenu', (e) => log.push(`${at()}ms contextmenu ${d(e.target)} prevented=${e.defaultPrevented}`));
    new MutationObserver(() => {
      const c = document.querySelector('[data-test=ctx-content]');
      const state = c ? c.getAttribute('data-state') : 'absent';
      if (log.at(-1)?.endsWith('content ' + state)) return;
      if (log.length < 20) log.push(`${at()}ms content ${state}`);
    }).observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['data-state'] });
  });
  await page.mouse.click(x, y, { button: 'right' });
  try {
    await wait('[data-test=ctx-content][data-state=open]');
  } catch (e) {
    // What the right-click landed on, and where the area is now, so a failure says why.
    const why = await page.evaluate(([px, py]) => {
      const d = (el) => el ? `${el.tagName.toLowerCase()}${el.id ? '#' + el.id : ''}${el.dataset?.slot ? `[data-slot=${el.dataset.slot}]` : ''}${el.dataset?.test ? `[data-test=${el.dataset.test}]` : ''}` : 'none';
      const r = document.querySelector('[data-test=ctx-area]').getBoundingClientRect();
      return `log=[${(window.__ctxLog ?? []).join('; ')}] hit=${d(document.elementFromPoint(px, py))} area=(${Math.round(r.x)},${Math.round(r.y)}) scrollY=${Math.round(scrollY)} focus=${d(document.activeElement)}`;
    }, [x, y]);
    throw new Error(`${e.message} (${why}; clicked ${Math.round(x)},${Math.round(y)})`);
  }
  await settle();
  // A scroll somewhere else on the page (the gallery's autoplaying carousel rotates on its own)
  // leaves the menu open; it used to close it, so a right-click that landed on a rotation tick
  // never got a menu. A page scroll, which moves the content under the click point, still closes.
  const scrolled = await page.evaluate(() => {
    const vp = document.querySelector('[data-slot=carousel-content]');
    if (!vp) return false;
    vp.scrollBy({ left: 40, behavior: 'instant' });
    return true;
  });
  if (scrolled) {
    await page.waitForTimeout(150);
    check((await page.evaluate(() => document.querySelector('[data-test=ctx-content]')?.getAttribute('data-state'))) === 'open', 'context: a scroll elsewhere on the page closed the menu');
  }
  await page.keyboard.press('Escape');
  await wait('[data-test=ctx-content]', { state: 'detached' });
  // A log of what happens after the press (the menu appearing, scrolls, focus moves), for the
  // failure message below.
  await page.evaluate(() => {
    const log = (window.__ctxLog = []);
    const d = (el) => el === document ? 'document' : el ? `${el.tagName?.toLowerCase()}${el.id ? '#' + el.id : ''}${el.dataset?.slot ? `[data-slot=${el.dataset.slot}]` : ''}` : 'none';
    const t0 = performance.now();
    const at = () => Math.round(performance.now() - t0);
    document.addEventListener('scroll', (e) => log.length < 20 && log.push(`${at()}ms scroll ${d(e.target)}`), true);
    document.addEventListener('focusin', (e) => log.length < 20 && log.push(`${at()}ms focus ${d(e.target)}`), true);
    document.addEventListener('contextmenu', (e) => log.push(`${at()}ms contextmenu ${d(e.target)} prevented=${e.defaultPrevented}`));
    new MutationObserver(() => {
      const c = document.querySelector('[data-test=ctx-content]');
      const state = c ? c.getAttribute('data-state') : 'absent';
      if (log.at(-1)?.endsWith('content ' + state)) return;
      if (log.length < 20) log.push(`${at()}ms content ${state}`);
    }).observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['data-state'] });
  });
  await page.mouse.click(x, y, { button: 'right' });
  try {
    await wait('[data-test=ctx-content][data-state=open]');
  } catch (e) {
    // What the right-click landed on, and where the area is now, so a failure says why.
    const why = await page.evaluate(([px, py]) => {
      const d = (el) => el ? `${el.tagName.toLowerCase()}${el.id ? '#' + el.id : ''}${el.dataset?.slot ? `[data-slot=${el.dataset.slot}]` : ''}${el.dataset?.test ? `[data-test=${el.dataset.test}]` : ''}` : 'none';
      const r = document.querySelector('[data-test=ctx-area]').getBoundingClientRect();
      return `log=[${(window.__ctxLog ?? []).join('; ')}] hit=${d(document.elementFromPoint(px, py))} area=(${Math.round(r.x)},${Math.round(r.y)}) scrollY=${Math.round(scrollY)} focus=${d(document.activeElement)}`;
    }, [x, y]);
    throw new Error(`${e.message} (${why}; clicked ${Math.round(x)},${Math.round(y)})`);
  }
  await settle();
  await page.mouse.wheel(0, 120);
  await wait('[data-test=ctx-content]', { state: 'detached' });
});

await section('#menubar', async () => {
  await page.locator('#menubar').scrollIntoViewIfNeeded();
  await page.click('[data-test=mb-file]');
  await wait('[data-test=mb-file-content][data-state=open]');
  await settle();
  check((await text('#mb-state')).includes('open: file'), 'menubar: value not "file"');
  await shotBoth('menubar');
  await page.hover('[data-test=mb-edit]');
  await wait('[data-test=mb-edit-content][data-state=open]');
  await wait('[data-test=mb-file-content]', { state: 'detached' });
  await settle();
  check((await text('#mb-state')).includes('open: edit'), 'menubar: hover did not switch to edit');
  await page.keyboard.press('Escape');
  await wait('[data-test=mb-edit-content]', { state: 'detached' });
  check((await activeTest()) === 'mb-edit', 'menubar: Escape did not return focus to the trigger, at ' + await activeTest());
  await page.keyboard.press('ArrowLeft');
  check((await activeTest()) === 'mb-file', 'menubar: ArrowLeft did not move to File');
  await page.keyboard.press('ArrowDown');
  await wait('[data-test=mb-file-content][data-state=open]');
  await settle();
  check((await activeText()).startsWith('New Tab'), 'menubar: ArrowDown did not focus the first item');
  await page.keyboard.press('ArrowRight');
  await wait('[data-test=mb-edit-content][data-state=open]');
  await settle();
  check((await activeText()) === 'Undo', 'menubar: ArrowRight did not step to the next menu, at ' + await activeText());
  await page.keyboard.press('Enter');
  await wait('[data-test=mb-edit-content]', { state: 'detached' });
  check((await text('#mb-state')).includes('selected: undo'), 'menubar: Enter did not select');
});

await section('[data-test=sel-trigger]', async () => {
  await page.locator('[data-test=sel-trigger]').scrollIntoViewIfNeeded();
  check((await page.getAttribute('[data-test=sel-trigger]', 'data-placeholder')) === '', 'select: no data-placeholder while empty');
  check((await text('[data-test=sel-trigger]')).includes('Select a fruit'), 'select: placeholder not shown');
  await page.click('[data-test=sel-trigger]');
  await wait('[data-test=sel-content][data-state=open]');
  await settle();
  check(await visible('[data-test=sel-content]'), 'select: listbox not placed');
  await shotBoth('select');
  check((await activeText()) === 'Apple', 'select: opening without a value did not focus the first option, at ' + await activeText());
  await page.keyboard.press('ArrowDown');
  check((await activeText()) === 'Banana', 'select: ArrowDown did not move to Banana, at ' + await activeText());
  await page.keyboard.press('Enter');
  await wait('[data-test=sel-content]', { state: 'hidden' });
  check((await text('#sel-state')).includes('fruit: banana'), 'select: Enter did not select');
  check((await text('[data-test=sel-trigger]')).includes('Banana'), 'select: trigger does not show the label');
  check((await activeTest()) === 'sel-trigger', 'select: focus did not return to the trigger, at ' + await activeTest());
  // Reopening lands on the selected option.
  await page.keyboard.press('ArrowDown');
  await wait('[data-test=sel-content][data-state=open]');
  await settle();
  check((await activeText()) === 'Banana', 'select: reopening did not focus the selected option, at ' + await activeText());
  await page.keyboard.press('Escape');
  await wait('[data-test=sel-content]', { state: 'hidden' });
  // Multiple: toggling keeps it open, the tokens follow.
  await page.click('[data-test=sel-multi-trigger]');
  await wait('[data-test=sel-multi-content][data-state=open]');
  await settle();
  await page.click('[data-test=sel-ham]');
  await page.click('[data-test=sel-cheese]');
  await settle();
  check((await page.getAttribute('[data-test=sel-multi-content]', 'data-state')) === 'open', 'select: multiple closed on a pick');
  check((await text('#sel-state')).includes('toppings: ham,'), 'select: multiple did not toggle, ' + await text('#sel-state'));
  await shotBoth('select-multiple');
  await page.keyboard.press('Escape');
  await wait('[data-test=sel-multi-content]', { state: 'hidden' });
  check((await page.$$('[data-test=sel-multi-trigger] [data-bz-token]')).length === 1, 'select: wrong token count');
  // Item-aligned with scroll buttons.
  await page.click('[data-test=sel-aligned-trigger]');
  await wait('[data-test=sel-aligned-content][data-state=open]');
  await settle();
  check(await visible('[data-test=sel-aligned-content]'), 'select: item-aligned listbox not placed');
  check((await activeText()) === 'Medium', 'select: item-aligned did not focus the selected option, at ' + await activeText());
  await shotBoth('select-item-aligned');
  await page.click('[data-test=sel-l]');
  await wait('[data-test=sel-aligned-content]', { state: 'hidden' });
  check((await text('#sel-state')).includes('size: l'), 'select: item-aligned pick failed');
});

await section('[data-test=cmd-input]', async () => {
  await page.locator('[data-test=cmd]').scrollIntoViewIfNeeded();
  await page.click('[data-test=cmd-input]');
  await page.keyboard.press('ArrowDown');
  const activeOption = () => page.evaluate(() => {
    const id = document.querySelector('[data-test=cmd-input]').getAttribute('aria-activedescendant');
    return id ? document.getElementById(id)?.textContent.trim() : '';
  });
  check((await activeOption()) !== '', 'command: no virtual highlight after ArrowDown');
  check((await activeTest()) === 'cmd-input', 'command: focus left the input');
  await page.keyboard.type('prof');
  await settle();
  const shown = await page.$$eval('[data-test=cmd] [role=option]', (els) => els.filter((e) => e.getBoundingClientRect().height > 0).map((e) => e.textContent.trim()));
  check(shown.length === 1 && shown[0].startsWith('Profile'), 'command: filter shows ' + JSON.stringify(shown));
  check((await page.$$eval('[data-test=cmd] [data-bz-command-group]', (els) => els.filter((e) => e.getBoundingClientRect().height > 0).length)) === 1, 'command: the empty group did not hide');
  check(await page.$eval('[data-test=cmd] [data-bz-command-separator]', (e) => e.getBoundingClientRect().height === 0), 'command: separator shown while filtering');
  check((await activeOption()).startsWith('Profile'), 'command: highlight did not move to the first match, at ' + await activeOption());
  await shotBoth('command');
  await page.keyboard.press('Enter');
  check((await text('#cmd-state')).includes('selected: Profile'), 'command: Enter did not select');
  await page.fill('[data-test=cmd-input]', 'smiley');
  await settle();
  const byKeyword = await page.$$eval('[data-test=cmd] [role=option]', (els) => els.filter((e) => e.getBoundingClientRect().height > 0).map((e) => e.textContent.trim()));
  check(byKeyword.length === 1 && byKeyword[0] === 'Search Emoji', 'command: keyword search shows ' + JSON.stringify(byKeyword));
  await page.fill('[data-test=cmd-input]', 'zzzz');
  await wait('[data-test=cmd-empty]');
  await page.fill('[data-test=cmd-input]', '');
  await wait('[data-test=cmd-empty]', { state: 'detached' });
  check((await page.$$eval('[data-test=cmd] [role=option]', (els) => els.filter((e) => e.getBoundingClientRect().height > 0).length)) === 5, 'command: clearing the search did not bring every item back');
  // The palette in a dialog: the input takes focus, a click selects.
  await page.click('[data-test=cmd-dialog-open]');
  await wait('[role=dialog][data-state=open]');
  await settle();
  check((await activeTest()) === 'cmd-dialog-input', 'command: the dialog did not focus its input, at ' + await activeTest());
  await page.keyboard.type('cal');
  await settle();
  await shotBoth('command-dialog');
  await page.click('[role=dialog] [role=option]:not([hidden]) >> text=Calendar');
  check((await text('#cmd-state')).includes('selected: Calendar'), 'command: click in the dialog did not select');
  await page.keyboard.press('Escape');
  await wait('[role=dialog]', { state: 'detached' });
});

await section('[data-test=nav]', async () => {
  await page.locator('[data-test=nav]').scrollIntoViewIfNeeded();
  // Hover opens after the delay; the arrow shows under the open trigger.
  await page.hover('[data-test=nav-start]');
  await wait('[data-test=nav-start-content]');
  await settle();
  check(await visible('[data-test=nav-start-content]'), 'navigation menu: the hovered panel is not visible');
  check((await page.getAttribute('[data-test=nav] [data-slot=navigation-menu-arrow]', 'data-state')) === 'visible', 'navigation menu: the arrow did not show');
  // The pointer crosses the gap onto the panel: it stays open.
  await page.hover('[data-test=nav-intro]');
  await settle();
  check(await has('[data-test=nav-start-content]'), 'navigation menu: crossing onto the panel closed it');
  await shotBoth('navigation-menu');
  await page.click('[data-test=nav-intro]');
  await wait('[data-test=nav-start-content]', { state: 'detached' });
  check((await text('#nav-state')).includes('chose: intro'), 'navigation menu: the link did not run, ' + await text('#nav-state'));
  // Keyboard: ArrowRight walks the bar, ArrowDown opens and dives in, Escape returns to the trigger.
  await page.mouse.move(0, 0);
  await page.focus('[data-test=nav-start]');
  await page.keyboard.press('ArrowRight');
  check((await activeTest()) === 'nav-components', 'navigation menu: ArrowRight went to ' + await activeTest());
  await page.keyboard.press('ArrowDown');
  await wait('[data-test=nav-components-content]');
  await settle();
  check((await activeTest()) === 'nav-dialog', 'navigation menu: ArrowDown did not dive into the panel, at ' + await activeTest());
  await page.keyboard.press('ArrowDown');
  check((await activeTest()) === 'nav-select', 'navigation menu: ArrowDown in the panel went to ' + await activeTest());
  await page.keyboard.press('Escape');
  await wait('[data-test=nav-components-content]', { state: 'detached' });
  check((await activeTest()) === 'nav-components', 'navigation menu: Escape left focus at ' + await activeTest());
  // A press outside closes.
  await page.click('[data-test=nav-components]');
  await wait('[data-test=nav-components-content]');
  await page.mouse.click(5, 5);
  await wait('[data-test=nav-components-content]', { state: 'detached' });
});

await section('[data-test=navv]', async () => {
  await page.locator('[data-test=navv]').scrollIntoViewIfNeeded();
  await page.mouse.move(0, 0);
  await page.click('[data-test=navv-start]');
  await wait('[data-test=navv] [data-slot=navigation-menu-viewport] [data-test=navv-start-content]');
  await settle();
  const size = () => page.$eval('[data-test=navv] [data-slot=navigation-menu-viewport]', (e) => {
    const r = e.getBoundingClientRect();
    return [Math.round(r.width), Math.round(r.height)];
  });
  const first = await size();
  check(first[0] > 0 && first[1] > 0, 'navigation menu viewport: no size ' + JSON.stringify(first));
  await page.$eval('[data-test=navv] [data-slot=navigation-menu-viewport]', (e) => { e.__kept = true; });
  await page.click('[data-test=navv-components]');
  await wait('[data-test=navv-components-content][data-motion=from-end]');
  await settle();
  check(await page.$eval('[data-test=navv] [data-slot=navigation-menu-viewport]', (e) => e.__kept === true), 'navigation menu viewport: the viewport was rebuilt on a switch');
  const second = await size();
  check(second[0] !== first[0], 'navigation menu viewport: did not morph to the next panel, ' + JSON.stringify([first, second]));
  await shotBoth('navigation-menu-viewport');
  await page.keyboard.press('Escape');
  await page.mouse.click(5, 5);
  await wait('[data-test=navv] [data-slot=navigation-menu-viewport]', { state: 'detached' });
});

await section('[data-test=cb-input]', async () => {
  const input = '[data-test=cb-input]';
  await page.locator(input).scrollIntoViewIfNeeded();
  await page.click(input);
  await wait('[data-test=cb-content][data-state=open]');
  await settle();
  check(await visible('[data-test=cb-content]'), 'combobox: the popup is not visible');
  check((await activeTest()) === 'cb-input', 'combobox: focus left the input on open, at ' + await activeTest());
  const anchorWidth = await page.$eval('[data-slot=input-group][data-bz-combobox-anchor]', (e) => e.getBoundingClientRect().width);
  const popupWidth = await page.$eval('[data-test=cb-content]', (e) => e.getBoundingClientRect().width);
  check(popupWidth >= anchorWidth - 1, 'combobox: popup narrower than its anchor ' + popupWidth + ' < ' + anchorWidth);
  await page.keyboard.type('nu');
  await settle();
  const shown = await page.$$eval('[data-test=cb-content] [role=option]', (els) => els.filter((e) => e.getBoundingClientRect().height > 0).map((e) => e.textContent.trim()));
  check(shown.length === 1 && shown[0] === 'Nuxt.js', 'combobox: filter shows ' + JSON.stringify(shown));
  await page.keyboard.press('ArrowDown');
  const active = await page.evaluate(() => {
    const id = document.querySelector('[data-test=cb-input]').getAttribute('aria-activedescendant');
    return id ? document.getElementById(id)?.textContent.trim() : '';
  });
  check(active === 'Nuxt.js', 'combobox: ArrowDown did not highlight the match, at ' + JSON.stringify(active));
  await shotBoth('combobox');
  await page.keyboard.press('Enter');
  await wait('[data-test=cb-content]', { state: 'detached' });
  check((await text('#cb-state')).includes('value: Nuxt.js'), 'combobox: Enter did not pick, ' + await text('#cb-state'));
  check((await page.inputValue(input)) === 'Nuxt.js', 'combobox: the input does not echo the pick');
  // Clear, then a miss shows the empty state; Escape closes and drops the search.
  await page.click('[data-slot=combobox-clear]');
  check((await text('#cb-state')).includes('value: none'), 'combobox: clear did not drop the value');
  await page.click(input);
  await settle();
  await page.keyboard.type('zzz');
  await wait('[data-test=cb-empty]');
  await page.keyboard.press('Escape');
  await wait('[data-test=cb-content]', { state: 'detached' });
  check((await page.inputValue(input)) === '', 'combobox: Escape left the abandoned search');
  // Multiple: chips; a pick adds one and keeps the popup open; Backspace removes the last.
  await page.click('[data-test=cbm-input]');
  await settle();
  await page.click('[data-bz-combobox-content] [role=option] >> text=Astro');
  check((await text('#cb-state')).includes('values: Remix,Astro'), 'combobox: multiple pick, ' + await text('#cb-state'));
  check((await page.$$('[data-slot=combobox-chip]')).length === 2, 'combobox: no second chip');
  check(await has('[data-bz-combobox-content]'), 'combobox: a multiple pick closed the popup');
  await shotBoth('combobox-multiple');
  await page.keyboard.press('Escape');
  await page.focus('[data-test=cbm-input]');
  await page.keyboard.press('Backspace');
  check((await text('#cb-state')).endsWith('values: Remix'), 'combobox: Backspace did not remove the last chip, ' + await text('#cb-state'));
});

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(failures ? 'menus: failed' : 'menus: ok');
process.exitCode = failures ? 1 : 0;
