// Exercises the disclosure families in the published gallery: open/close, keyboard, roving focus,
// slider keys and drag, resize handle keys, scroll area bars. Fails on any console error.
// Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/disclosure.mjs artifacts/gallery [screenshots-dir]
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
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const check = (cond, msg) => { if (!cond) fail(msg); };
const attr = (sel, name) => page.getAttribute(sel, name);
const active = () => page.evaluate(() => document.activeElement?.id || document.activeElement?.textContent?.trim());
const activeText = () => page.evaluate(() => document.activeElement?.textContent?.trim());
const settle = () => page.waitForTimeout(150);

await page.goto(url);
await page.waitForSelector('[data-section]');

// Collapsible: kept content is findable while closed, opens and closes again.
check((await attr('#collapsible-content', 'hidden')) === 'until-found', 'collapsible content not hidden until-found');
await page.click('#collapsible-trigger');
await settle();
check((await attr('#collapsible-trigger', 'aria-expanded')) === 'true', 'collapsible did not open');
check(await page.isVisible('#collapsible-content'), 'collapsible content not visible');
await page.click('#collapsible-trigger');
await page.waitForSelector('#collapsible-content[hidden]', { state: 'attached', timeout: 3000 }).catch(() => fail('collapsible did not hide after closing'));

// Accordion: Enter on a trigger opens it and closes the other (single).
await page.focus('#accordion-returns');
await page.keyboard.press('Enter');
await settle();
check((await attr('#accordion-returns', 'aria-expanded')) === 'true', 'accordion item did not open with Enter');
check((await attr('#accordion-shipping', 'aria-expanded')) === 'false', 'accordion single mode kept two open');
await page.waitForFunction(() => document.querySelectorAll('#accordion [role=region]').length === 1, null, { timeout: 3000 }).catch(() => fail('closed accordion region stayed'));

// Tabs: arrows move focus (manual activation), skipping the disabled tab; Enter selects.
await page.click('#tabs [role=tab]:nth-child(1)');
await page.keyboard.press('ArrowRight');
check((await activeText()) === 'Password', 'ArrowRight did not move to the next tab');
check((await page.textContent('#tabs [role=tabpanel]')).includes('name'), 'manual tabs selected on focus');
await page.keyboard.press('ArrowRight');
check((await activeText()) === 'Account', 'roving focus did not skip the disabled tab and loop');
await page.keyboard.press('ArrowLeft');
await page.keyboard.press('Enter');
await settle();
check((await page.textContent('#tabs [role=tabpanel]')).includes('password'), 'Enter did not select the tab');
const tabStops = await page.$$eval('#tabs [role=tab]', (t) => t.filter((e) => e.tabIndex === 0 && !e.disabled).length);
check(tabStops === 1, `tablist has ${tabStops} tab stops`);

// Toggle group: Space presses; arrows rove.
await page.focus('#toggle-group button:nth-child(1)');
await page.keyboard.press('Space');
check((await attr('#toggle-group button:nth-child(1)', 'aria-pressed')) === 'true', 'Space did not press the toggle');
await page.keyboard.press('ArrowRight');
check((await active()) === 'I', 'toggle group arrows did not move focus');

// Toolbar: one tab stop, arrows cross into the nested group, buttons click.
await page.focus('#toolbar [data-bz-roving-item]');
await page.keyboard.press('ArrowRight');
check((await active()) === 'Italic', 'toolbar arrows did not reach the second item');
await page.keyboard.press('ArrowRight');
check((await active()) === 'Undo', 'toolbar arrows did not cross the separator');
await page.keyboard.press('Enter');
check((await page.textContent('#toolbar-clicks')).includes('1'), 'toolbar button did not click');

// A scrolling toolbar that outgrows its box shows chevrons that scroll it.
check((await attr('#toolbar-scroll', 'data-overflowing')) === 'true', 'scroll toolbar does not overflow');
await page.click('#toolbar-scroll [aria-label="Scroll forward"]');
await page.waitForTimeout(500);
check((await attr('#toolbar-scroll', 'data-can-scroll-prev')) === 'true', 'forward chevron did not scroll');

// Checkbox, switch, radio.
await page.focus('#checkbox');
await page.keyboard.press('Space');
check((await page.textContent('#checkbox-state')) === 'checked', 'Space did not check the indeterminate checkbox');
await page.click('#switch');
check((await page.textContent('#switch-state')) === 'on', 'switch did not flip');
await page.focus('#radio-free');
await page.keyboard.press('ArrowDown');
check((await page.textContent('#radio-state')) === 'pro', 'ArrowDown did not select the next radio');
check((await active()) === 'radio-pro', 'focus did not follow the radio selection');

// Progress.
await page.click('#progress-more');
check((await attr('#progress', 'aria-valuenow')) === '60', 'progress did not advance');

// Slider: keys step, End jumps, pointer drag moves.
const thumb = '#slider [role=slider]';
await page.focus(thumb);
await page.keyboard.press('ArrowRight');
check((await attr(thumb, 'aria-valuenow')) === '41', 'ArrowRight did not step the slider');
await page.keyboard.press('End');
check((await attr(thumb, 'aria-valuenow')) === '100', 'End did not move the slider to max');
await page.keyboard.press('PageDown');
check((await attr(thumb, 'aria-valuenow')) === '90', 'PageDown did not move the slider by the large step (10 steps)');
await page.keyboard.press('Home');
check((await attr(thumb, 'aria-valuenow')) === '0', 'Home did not move the slider to min');
await page.keyboard.press('PageUp');
check((await attr(thumb, 'aria-valuenow')) === '10', 'PageUp did not move the slider by the large step');
const track = await page.locator('#slider [data-bz-slider-track]').boundingBox();
await page.mouse.click(track.x + track.width * 0.25, track.y + track.height / 2);
await settle();
const dragged = Number(await attr(thumb, 'aria-valuenow'));
check(dragged > 15 && dragged < 35, `click on the track gave ${dragged}`);
const lo = '#slider-range [role=slider]:nth-of-type(1)';
await page.focus('#slider-range [aria-label=Maximum]');
await page.keyboard.press('Home');
const hi = Number(await attr('#slider-range [aria-label=Maximum]', 'aria-valuenow'));
check(hi === 30, `range thumbs came closer than the gap (${hi})`);

// Resizable: arrows resize, the layout is reported, Home collapses.
await page.focus('#resize-handle');
await page.keyboard.press('ArrowRight');
check((await attr('#resize-handle', 'aria-valuenow')) === '40', 'ArrowRight did not resize');
check((await page.textContent('#resizable-layout')) === '40 / 60', 'layout not reported');
const side = await page.locator('#panel-side').boundingBox();
const group = await page.locator('#resizable').boundingBox();
check(Math.abs(side.width / group.width - 0.4) < 0.03, `panel is ${side.width / group.width} of the group`);
const handle = await page.locator('#resize-handle').boundingBox();
await page.mouse.move(handle.x + handle.width / 2, handle.y + handle.height / 2);
await page.mouse.down();
await page.mouse.move(handle.x - group.width * 0.1, handle.y + handle.height / 2, { steps: 5 });
await page.mouse.up();
await settle();
const afterDrag = Number(await attr('#resize-handle', 'aria-valuenow'));
check(afterDrag >= 28 && afterDrag <= 32, `drag left the handle at ${afterDrag}`);
await page.keyboard.press('Home');
check((await attr('#panel-side', 'data-collapsed')) === 'true', 'Home did not collapse the side panel');

// Scroll area: the viewport scrolls and the vertical bar shows.
await page.hover('#scroll-area');
await page.mouse.wheel(0, 200);
await page.waitForTimeout(300);
check(await page.evaluate(() => document.querySelector('#scroll-area [data-slot=scroll-area-viewport]').scrollTop > 0), 'scroll area did not scroll');
check((await attr('#scroll-area [data-orientation=vertical]', 'data-state')) === 'visible', 'scroll area bar not shown');

if (shots) {
  for (const theme of ['light', 'dark']) {
    if (theme === 'dark') await page.click('#theme');
    await page.screenshot({ path: join(shots, `disclosure-${theme}.png`), fullPage: true });
  }
}

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'disclosure: failed' : 'disclosure: ok');
