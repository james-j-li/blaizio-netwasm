// Opens the published gallery in Chromium and fails on any console error, then exercises the
// dialog. Usage (from the repo root):
//   dotnet publish samples/Gallery -c Debug -o artifacts/gallery
//   node tests/e2e/smoke.mjs artifacts/gallery [screenshots-dir]
// Needs the playwright package and a Chromium it can launch.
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

await page.goto(url);
await page.waitForSelector('[data-section]');
if (shots) await page.screenshot({ path: join(shots, 'smoke-gallery.png'), fullPage: true });

// Dialog: opens, takes focus, closes on Escape and gives focus back.
await page.click('#open-dialog');
await page.waitForSelector('[role=dialog][data-state=open]');
if (!(await page.evaluate(() => document.querySelector('[role=dialog]').contains(document.activeElement)))) fail('dialog did not take focus');
if (shots) await page.screenshot({ path: join(shots, 'smoke-dialog.png') });
await page.keyboard.press('Escape');
await page.waitForSelector('[role=dialog]', { state: 'detached' });
if ((await page.evaluate(() => document.activeElement.id)) !== 'open-dialog') fail('focus did not return to the trigger');

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'smoke: failed' : 'smoke: ok');
