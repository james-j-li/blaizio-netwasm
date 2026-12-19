// Drives the picker families in the published gallery (Input Time, Input Date, Color Picker, Input
// Color) in Chromium, fails on any console error, and screenshots them in light and dark.
// Needs those sections in samples/Gallery/Sections/All.cs.
// Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/pickers.mjs artifacts/gallery [screenshots-dir]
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
const text = (sel) => page.locator(sel).innerText();
const expectText = async (sel, want, what) => {
  try {
    await page.waitForFunction(([s, w]) => document.querySelector(s)?.textContent === w, [sel, want], { timeout: 2000 });
  } catch {
    fail(`${what}: expected "${want}", got "${await text(sel)}"`);
  }
};
const focusedLabel = () => page.evaluate(() => document.activeElement?.getAttribute('aria-label') ?? '');
const section = (title) => page.locator(`[data-section="${title}"]`);

await page.goto(url);
await page.waitForSelector('[data-section]');
await page.waitForSelector('#color-picker [data-slot=color-area-thumb]');

const shoot = async (name) => {
  if (!shots) return;
  for (const title of ['Input Time', 'Input Date', 'Color Picker', 'Input Color']) {
    const s = section(title);
    await s.scrollIntoViewIfNeeded();
    await s.screenshot({ path: join(shots, `pickers-${title.toLowerCase().replace(' ', '-')}-${name}.png`) });
  }
};
await shoot('light');

// ---- Input Time --------------------------------------------------------------------------------
// The 12-hour face: typing hops segment to segment; arrows step; P / A and the toggle flip the meridiem.
const hour12 = page.locator('#time-12 input[aria-label=Hour]');
await hour12.click();
if ((await focusedLabel()) !== 'Hour') fail('hour segment did not take focus');
await page.keyboard.type('7');
if ((await focusedLabel()) !== 'Minute') fail(`typing 7 did not hop to the minute (focus on "${await focusedLabel()}")`);
await page.keyboard.type('05');
// The field was at 14:30, so the typed 7 is 7 PM.
await expectText('#time-echo', 'Time: 19:05', '12-hour typing');
await page.keyboard.press('ArrowUp');
await expectText('#time-echo', 'Time: 19:06', 'minute ArrowUp');
const meridiem = page.locator('#time-12 button[aria-label="AM or PM"]');
await meridiem.focus();
await page.keyboard.press('a');
await expectText('#time-echo', 'Time: 07:06', 'meridiem A');
if ((await meridiem.innerText()).trim() !== 'AM') fail('meridiem did not read AM');
await meridiem.click();
await expectText('#time-echo', 'Time: 19:06', 'meridiem click');
// The native face follows the same value.
if ((await page.locator('#time-native').inputValue()) !== '19:06') fail(`native time shows "${await page.locator('#time-native').inputValue()}"`);
await page.locator('#time-native').fill('18:45');
await expectText('#time-echo', 'Time: 18:45', 'native time input');
if ((await page.locator('#time-12 input[aria-label=Hour]').inputValue()) !== '06') fail('12-hour face did not follow the native one');
// A letter does not stay in a segment; a quarter-hour step wraps on its grid.
const stepMinute = page.locator('#time-step input[aria-label=Minute]');
await stepMinute.click();
await page.keyboard.type('x');
if ((await stepMinute.inputValue()) !== '') fail(`a letter stayed in a segment: "${await stepMinute.inputValue()}"`);
await page.keyboard.press('ArrowDown');
if ((await stepMinute.inputValue()) !== '45') fail(`ArrowDown on an empty quarter-hour segment gave "${await stepMinute.inputValue()}"`);

// ---- Input Date --------------------------------------------------------------------------------
const day = page.locator('#date-calendar input[aria-label=Day]');
await day.click();
await page.keyboard.type('4');
if ((await focusedLabel()) !== 'Month') fail('day 4 did not hop to the month');
await page.keyboard.type('02');
if ((await focusedLabel()) !== 'Year') fail('month did not hop to the year');
await page.keyboard.type('2024');
await expectText('#date-echo', 'Date: 2024-02-04', 'date typing');
if ((await page.locator('#date-iso input[aria-label=Day]').inputValue()) !== '04') fail('ISO field did not follow');
// The calendar popup: opens on the month, a pick fills the field and closes it, focus goes back.
// The popup is fixed-position: put the field near the top so all of it is on screen.
await page.locator('#date-calendar').evaluate((e) => e.scrollIntoView({ block: 'start' }));
await page.mouse.wheel(0, -80);
const calButton = page.locator('#date-calendar').locator('xpath=..').locator('button[aria-label="Open calendar"]');
await calButton.click();
await page.waitForSelector('[data-slot=popover-content][aria-label=Calendar]');
if (!(await page.locator('[data-slot=popover-content] [data-slot=calendar]').innerText()).includes('February 2024')) fail('calendar did not open on the field\'s month');
if (shots) await page.screenshot({ path: join(shots, 'pickers-input-date-popup.png') });
await page.locator('[data-slot=popover-content] [data-slot=calendar-day-button]:not([data-outside])').getByText('29', { exact: true }).click();
await expectText('#date-echo', 'Date: 2024-02-29', 'calendar pick');
await page.waitForSelector('[data-slot=popover-content]', { state: 'detached' });
if ((await calButton.getAttribute('aria-expanded')) !== 'false') fail('calendar popup did not close');
// Escape closes it too.
await calButton.click();
await page.waitForSelector('[data-slot=popover-content][aria-label=Calendar]');
await page.keyboard.press('Escape');
await page.waitForSelector('[data-slot=popover-content]', { state: 'detached' });

// ---- Color Picker ------------------------------------------------------------------------------
const picker = '#color-picker';
// A swatch applies its color and marks itself pressed.
await page.click(`${picker} [data-slot=color-swatch][aria-label="#10b981"]`);
await expectText('#color-picker-echo', '#10b981', 'swatch');
if ((await page.locator(`${picker} [data-slot=color-swatch][aria-label="#10b981"]`).getAttribute('aria-pressed')) !== 'true') fail('swatch not pressed');
// Hue slider keys.
const hue = page.locator(`${picker} [data-color-slider=hue] [role=slider]`);
const hueBefore = Number(await hue.getAttribute('aria-valuenow'));
await hue.focus();
await page.keyboard.press('ArrowRight');
await page.waitForFunction(([s, v]) => Number(document.querySelector(s).getAttribute('aria-valuenow')) > v,
  [`${picker} [data-color-slider=hue] [role=slider]`, hueBefore], { timeout: 2000 }).catch(() => fail('hue ArrowRight'));
// The area: a click near the top-right corner (inside its rounding) is full saturation and brightness.
const area = await page.locator(`${picker} [data-slot=color-area]`).boundingBox();
await page.mouse.click(area.x + area.width - 5, area.y + 5);
await page.waitForFunction(() => /Saturation (9[5-9]|100)%, Brightness (9[5-9]|100)%/.test(
  document.querySelector('#color-picker [data-slot=color-area-thumb]').getAttribute('aria-valuetext')), null, { timeout: 2000 })
  .catch(async () => fail('area click: ' + await page.locator(`${picker} [data-slot=color-area-thumb]`).getAttribute('aria-valuetext')));
// The text field takes any format.
const field = page.locator(`${picker} input[data-slot=color-input]`);
await field.fill('rgb(255 0 0)');
await field.press('Enter');
await expectText('#color-picker-echo', '#ff0000', 'text input');
// The format dropdown converts the value; channel fields appear.
await page.click(`${picker} [data-slot=color-format] [role=combobox]`);
await page.click('[role=option]:has-text("HSL") >> nth=0');
await expectText('#color-picker-echo', 'hsl(0 100% 50%)', 'format switch');
if ((await page.locator(`${picker} [data-slot=color-channel]`).count()) !== 3) fail('HSL did not show three channel fields');
const sat = page.locator(`${picker} [data-slot=color-channel] [role=spinbutton]`).nth(1);
// Click first: BzInputNumber re-texts the field on focus, which would undo fill's select-all.
await sat.click();
await sat.fill('40');
await sat.press('Tab');
await expectText('#color-picker-echo', 'hsl(0 40% 50%)', 'channel edit');
// Opacity.
const opacity = page.locator(`${picker} [data-slot=color-opacity] [role=spinbutton]`);
await opacity.click();
await opacity.fill('50');
await opacity.press('Tab');
await expectText('#color-picker-echo', 'hsl(0 40% 50% / 0.5)', 'opacity field');
// Saved: add, then remove.
await page.click(`${picker} [data-slot=color-saved-add]`);
if ((await page.locator(`${picker} [data-slot=color-saved-remove]`).count()) !== 1) fail('save did not add a swatch');
// Gradient surface.
const grad = '#color-picker-gradient';
if ((await page.locator(`${grad} [data-slot=color-mode-tab][aria-checked=true]`).innerText()).trim() !== 'Gradient') fail('a gradient Value did not select the Gradient surface');
if ((await page.locator(`${grad} [data-slot=color-gradient-thumb]`).count()) !== 2) fail('gradient does not have two stops');
await page.click(`${grad} [data-slot=color-gradient-add]`);
if ((await page.locator(`${grad} [data-slot=color-gradient-thumb]`).count()) !== 3) fail('add stop did not add a thumb');
await page.locator(`${grad} [data-slot=color-gradient-thumb][data-active]`).press('Delete');
if ((await page.locator(`${grad} [data-slot=color-gradient-thumb]`).count()) !== 2) fail('Delete did not remove the stop');
await page.locator(`${grad} [data-slot=color-gradient-thumb] >> nth=1`).focus();
await page.click(`${grad} [data-slot=color-mode-tab]:has-text("Solid")`);
await page.click(`${grad} [data-slot=color-mode-tab]:has-text("Gradient")`);
if (!(await page.locator('#color-picker-gradient-preview').getAttribute('style')).includes('linear-gradient(90deg')) fail('gradient preview lost its paint');

// Image surface: choose a picture (no remote fetch), grade it, rotate it, reset it.
const imgPicker = '#color-picker-image';
const foreign = [];
page.on('request', (r) => { const u = new URL(r.url()); if (!['127.0.0.1', 'localhost'].includes(u.hostname) && !['data:', 'blob:'].includes(u.protocol)) foreign.push(r.url()); });
await page.locator(imgPicker).scrollIntoViewIfNeeded();
if ((await page.locator(`${imgPicker} [data-slot=color-mode-tab]:has-text("Image")`).count()) !== 1) fail('image picker has no Image tab');
await page.click(`${imgPicker} [data-slot=color-mode-tab]:has-text("Image")`);
await page.waitForSelector(`${imgPicker} [data-slot=color-image-frame]`);
await expectText('#color-picker-image-echo', 'no picture yet', 'image before a pick');
// A 4x2 PNG, two red pixels then two blue, made here so nothing is fetched.
const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAQAAAACCAIAAADwyuo0AAAAE0lEQVR4nGP4z8AARGDiPwMyBwBnsgf5Q2OaZwAAAABJRU5ErkJggg==', 'base64');
await page.locator(`${imgPicker} input[type=file]`).setInputFiles({ name: 'swatch.png', mimeType: 'image/png', buffer: png });
await expectText('#color-picker-image-echo', 'Fill, none', 'image picked');
const previewStyle = () => page.locator('#color-picker-image-preview').getAttribute('style');
if (!(await previewStyle()).includes('url(')) fail('image preview has no url() paint');
const exposure = page.locator(`${imgPicker} [data-slot=color-image-adjustments] [role=slider] >> nth=0`);
await exposure.focus();
for (let i = 0; i < 10; i++) await page.keyboard.press('ArrowRight');
await expectText('#color-picker-image-echo', 'Fill, brightness(1.1)', 'exposure by keyboard');
const temperature = page.locator(`${imgPicker} [data-slot=color-image-adjustments] [role=slider] >> nth=3`);
await temperature.focus();
await page.keyboard.press('ArrowRight');
try {
  await page.waitForFunction((s) => /url\(#[^)]+\)/.test(document.querySelector(s)?.textContent ?? ''), '#color-picker-image-echo', { timeout: 2000 });
} catch { fail(`temperature did not add the SVG filter: ${await text('#color-picker-image-echo')}`); }
if ((await page.locator(`${imgPicker} svg filter feColorMatrix`).count()) !== 1) fail('no SVG filter rendered for temperature');
await page.click(`${imgPicker} [data-slot=color-image-reset]`);
await expectText('#color-picker-image-echo', 'Fill, none', 'image reset');
// The fit select, live once there is a picture.
await page.click(`${imgPicker} [data-slot=color-image] [data-slot=select-trigger]`);
await page.click('[data-slot=select-item]:has-text("Tile")');
await expectText('#color-picker-image-echo', 'Tile, none', 'image fit');
if (!(await previewStyle()).includes('repeat')) fail('a tiled picture does not repeat');
const beforeRotate = await previewStyle();
await page.click(`${imgPicker} [data-slot=color-image-rotate]`);
try {
  await page.waitForFunction(([s, before]) => document.querySelector(s)?.getAttribute('style') !== before, ['#color-picker-image-preview', beforeRotate], { timeout: 3000 });
} catch { fail('rotate did not change the picture'); }
if (foreign.length) fail('the image surface fetched from elsewhere: ' + foreign.join(', '));
if (shots) await page.locator(imgPicker).screenshot({ path: join(shots, 'pickers-color-image-light.png') });

// ---- Input Color -------------------------------------------------------------------------------
const ic = page.locator('#input-color-field');
await ic.fill('zz');
await ic.press('Enter');
if ((await ic.getAttribute('aria-invalid')) !== 'true') fail('invalid color not flagged');
await ic.fill('f00');
await ic.press('Enter');
await expectText('#input-color-echo', 'Color: #ff0000', 'input color typed');
await page.locator('#input-color').evaluate((e) => e.scrollIntoView({ block: 'start' }));
await page.mouse.wheel(0, -80);
const icButton = page.locator('#input-color button[aria-label="Open color picker"]');
await icButton.click();
await page.waitForSelector('[data-slot=popover-content][aria-label="Color picker"]');
if (shots) await page.screenshot({ path: join(shots, 'pickers-input-color-popup.png') });
await page.click('[data-slot=popover-content] [data-slot=color-swatch][aria-label="#8b5cf6"]');
await expectText('#input-color-echo', 'Color: #8b5cf6', 'input color popup swatch');
if ((await ic.inputValue()).toLowerCase() !== '#8b5cf6') fail('field did not follow the popup');
if ((await icButton.getAttribute('aria-expanded')) !== 'true') fail('popup closed after a pick');
await page.keyboard.press('Escape');
await page.waitForSelector('[data-slot=popover-content]', { state: 'detached' });

if (shots) {
  await page.click('#theme');
  await shoot('dark');
  await page.click('#theme');
}

// The Image surface on a phone: 360 px wide, touch. Nothing wider than the screen, 44 px targets, a tap on
// the reset button works, and the grade sliders take a drag.
{
  const phone = await browser.newContext({ viewport: { width: 360, height: 780 }, isMobile: true, hasTouch: true, deviceScaleFactor: 2 });
  const p = await phone.newPage();
  p.on('pageerror', (e) => errors.push(String(e)));
  await p.goto(url);
  await p.waitForSelector('#color-picker-image [data-slot=color-mode-tab]');
  await p.locator('#color-picker-image').scrollIntoViewIfNeeded();
  await p.locator('#color-picker-image [data-slot=color-mode-tab]:has-text("Image")').tap();
  await p.waitForSelector('#color-picker-image [data-slot=color-image-frame]');
  const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAQAAAACCAIAAADwyuo0AAAAE0lEQVR4nGP4z8AARGDiPwMyBwBnsgf5Q2OaZwAAAABJRU5ErkJggg==', 'base64');
  await p.locator('#color-picker-image input[type=file]').setInputFiles({ name: 'swatch.png', mimeType: 'image/png', buffer: png });
  try {
    await p.waitForFunction(() => document.querySelector('#color-picker-image-echo')?.textContent === 'Fill, none', null, { timeout: 3000 });
  } catch { fail('phone: picture not taken'); }
  const width = await p.evaluate(() => document.documentElement.scrollWidth);
  if (width > 360) fail(`phone: the page is ${width}px wide`);
  for (const slot of ['color-image-reset', 'color-image-rotate', 'color-mode-tab']) {
    const box = await p.locator(`#color-picker-image [data-slot=${slot}] >> nth=0`).boundingBox();
    if (!box || box.width < 44 || box.height < 44) fail(`phone: ${slot} is ${box?.width}x${box?.height}, under 44px`);
  }
  const fitBox = await p.locator('#color-picker-image [data-slot=color-image] [data-slot=select-trigger]').boundingBox();
  if (!fitBox || fitBox.height < 44) fail(`phone: the fit select is ${fitBox?.height}px tall`);
  // Drag the exposure slider's track with a touch: a pointer drag from the middle to the right end.
  const track = p.locator('#color-picker-image [data-slot=color-image-adjustments] [data-slot=slider] >> nth=0');
  await track.scrollIntoViewIfNeeded();
  const t = await track.boundingBox();
  const cdp = await phone.newCDPSession(p);
  const touch = (type, x) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x, y: t.y + t.height / 2 }] });
  await touch('touchStart', t.x + t.width / 2);
  for (let i = 1; i <= 5; i++) await touch('touchMove', t.x + t.width / 2 + (t.width / 2 - 2) * i / 5);
  await touch('touchEnd');
  try {
    await p.waitForFunction(() => /brightness\(/.test(document.querySelector('#color-picker-image-echo')?.textContent ?? ''), null, { timeout: 3000 });
  } catch { fail(`phone: a touch drag on exposure did nothing: ${await p.locator('#color-picker-image-echo').innerText()}`); }
  // The drag's last value reaches the picker a moment after the finger lifts; a person cannot tap sooner.
  await p.waitForTimeout(300);
  await p.locator('#color-picker-image [data-slot=color-image-reset]').tap();
  try {
    await p.waitForFunction(() => document.querySelector('#color-picker-image-echo')?.textContent === 'Fill, none', null, { timeout: 2000 });
  } catch { fail(`phone: reset by tap did nothing: ${await p.locator('#color-picker-image-echo').innerText()}`); }
  if (shots) await p.locator('#color-picker-image').screenshot({ path: join(shots, 'pickers-color-image-phone.png') });
  await phone.close();
}

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'pickers: failed' : 'pickers: ok');
