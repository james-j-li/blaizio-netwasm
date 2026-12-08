// Browser checks for the AI building blocks (Chat, Prompt input, Thinking): typing, Enter and
// Shift+Enter, the growing prompt, a file attached through the real file input, and a streamed reply
// with Stop, an error and Retry. Usage (from the repo root, after publishing the gallery):
//   node tests/e2e/ai.mjs artifacts/gallery [screenshots-dir]
// Each family's checks run only when its section is on the page.
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const root = process.argv[2] ?? 'artifacts/gallery';
const shots = process.argv[3];
const types = { '.html': 'text/html', '.mjs': 'text/javascript', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json', '.svg': 'image/svg+xml' };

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
const page = await browser.newPage({ viewport: { width: 1100, height: 900 } });
const errors = [];
page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
page.on('pageerror', (e) => errors.push(String(e)));
const fail = (msg) => { console.error('FAIL', msg); process.exitCode = 1; };
const check = (cond, msg) => { if (!cond) fail(msg); };
const has = async (title) => (await page.$(`[data-section="${title}"]`)) !== null;
const shot = async (name, el) => {
  if (!shots) return;
  for (const theme of ['light', 'dark']) {
    if (theme === 'dark') await page.click('#theme');
    const target = el ? await page.$(el) : page;
    await target.screenshot({ path: join(shots, `ai-${name}-${theme}.png`) });
    if (theme === 'dark') await page.click('#theme');
  }
};
const attr = (sel, name) => page.getAttribute(sel, name);

await page.goto(url);
await page.waitForSelector('[data-section]');

// ---- Prompt input ------------------------------------------------------------------------------
if (await has('Prompt input')) {
  const p = '#prompt-input';
  const field = `${p} textarea[data-slot=prompt-input-field]`;
  await page.$eval(p, (e) => e.scrollIntoView({ block: 'center' }));
  check((await page.$(`${p} [data-slot=prompt-input-send][disabled]`)) !== null, 'prompt input: Send enabled while empty');
  await page.click(field);
  await page.keyboard.type('First line');
  const oneLine = await page.$eval(field, (e) => e.getBoundingClientRect().height);
  await page.keyboard.press('Shift+Enter');
  await page.keyboard.type('second line');
  check((await page.$eval(field, (e) => e.value)) === 'First line\nsecond line', 'prompt input: Shift+Enter did not start a new line');
  check((await page.$eval(field, (e) => e.getBoundingClientRect().height)) > oneLine, 'prompt input: the field did not grow');
  await page.setInputFiles(`${p} [data-slot=prompt-input-attach] input[type=file]`, { name: 'notes.txt', mimeType: 'text/plain', buffer: Buffer.from('hello') });
  await page.waitForSelector(`${p} [data-slot=prompt-input-attachments] [data-name="notes.txt"]`);
  await page.click(field);
  await page.keyboard.press('Enter');
  await page.waitForFunction(() => document.querySelector('#prompt-sent').textContent.includes('with 1 file'));
  check((await page.textContent('#prompt-sent')).includes('First line\nsecond line'), 'prompt input: sent text');
  check((await page.$eval(field, (e) => e.value)) === '', 'prompt input: not emptied after sending');
  check((await page.$(`${p} [data-slot=prompt-input-attachments]`)) === null, 'prompt input: attachments kept after sending');
  await page.waitForSelector(`${p} [data-slot=prompt-input-stop]`);
  await shot('prompt-input', '[data-section="Prompt input"]');
  await page.click(`${p} [data-slot=prompt-input-stop]`);
  await page.waitForSelector(`${p} [data-slot=prompt-input-send]`);
  check((await page.textContent('#prompt-sent')) === 'Stopped.', 'prompt input: Stop');
}

// ---- Thinking ----------------------------------------------------------------------------------
if (await has('Thinking')) {
  check((await attr('#thinking', 'role')) === 'status', 'thinking: not a status');
  await page.$eval('#reasoning', (e) => e.scrollIntoView({ block: 'center' }));
  await page.click('#reasoning [data-slot=collapsible-trigger]');
  await page.waitForSelector('#reasoning .bz-reasoning-content');
  await page.click('#streaming-start');
  await page.waitForSelector('#streaming-text [data-slot=streaming-caret]');
  await page.waitForSelector('#streaming-text:not([aria-busy])', { timeout: 8000 });
  check((await page.textContent('#streaming-text')).startsWith('Signals update only'), 'thinking: streamed text');
  await shot('thinking', '[data-section="Thinking"]');
}

// ---- Chat --------------------------------------------------------------------------------------
if (await has('Chat')) {
  const c = '#chat-demo';
  await page.$eval(c, (e) => e.scrollIntoView({ block: 'center' }));
  await page.waitForSelector(`${c} [data-slot=chat-suggestions] button`);
  await shot('chat-empty', c);
  await page.click(`${c} [data-slot=chat-suggestions] button >> nth=0`);
  await page.waitForSelector(`${c} [data-role=user]`);
  await page.waitForSelector(`${c} [data-role=assistant] [data-slot=thinking]`);
  await page.waitForSelector(`${c} [data-role=assistant][data-state=done]`, { timeout: 15000 });
  check((await page.textContent(`${c} [data-role=assistant] [data-slot=streaming-text]`)).includes('BzChat renders a ChatSession'), 'chat: reply text');
  check((await page.$(`${c} [data-role=assistant] [data-slot=reasoning]`)) !== null, 'chat: no reasoning');
  check((await page.$(`${c} [data-role=assistant] [aria-label="Copy reply"]`)) !== null, 'chat: no Copy');
  await shot('chat', c);

  // Stop part-way: the reply keeps what arrived.
  const field = `${c} textarea[data-slot=prompt-input-field]`;
  await page.click(field);
  await page.keyboard.type('Tell me more');
  await page.keyboard.press('Enter');
  await page.waitForSelector(`${c} [data-role=assistant][data-state=streaming]`, { timeout: 8000 });
  await page.click(`${c} [data-slot=prompt-input-stop]`);
  await page.waitForSelector(`${c} [data-role=assistant][data-state=stopped]`);
  await page.waitForSelector(`${c} [data-slot=prompt-input-send]`);

  // An error, then Retry: the failed reply is replaced, not added to.
  await page.click(field);
  await page.keyboard.type('Please fail');
  await page.keyboard.press('Enter');
  await page.waitForSelector(`${c} [data-role=assistant][data-state=error] [data-slot=chat-error]`, { timeout: 8000 });
  const turns = (await page.$$(`${c} [data-role=assistant]`)).length;
  await page.click(`${c} [data-role=assistant][data-state=error] [data-slot=chat-retry]`);
  await page.waitForSelector(`${c} [data-role=assistant][data-state=pending]`);
  check((await page.$$(`${c} [data-role=assistant]`)).length === turns, 'chat: Retry added a turn instead of replacing it');
  await page.waitForSelector(`${c} [data-role=assistant][data-state=error]`, { timeout: 8000 });

  // New chat goes back to the welcome.
  await page.click('#chat-new');
  await page.waitForSelector(`${c} [data-slot=chat-empty]`);
}

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'ai: failed' : 'ai: ok');
