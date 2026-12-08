// Browser checks for the AI building blocks (Chat, Prompt input, Thinking, Agent run, Tool call):
// typing, Enter and Shift+Enter, the growing prompt, a file attached through the real file input, a
// streamed reply with Stop, an error and Retry, and an agent's reply with tool calls, a view, an
// approval (approved, rejected, stopped) and its run summary. Usage (from the repo root, after publishing the gallery):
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

// ---- Agent run ---------------------------------------------------------------------------------
// The scripted agent: a tool call, a chart view, an approval the person answers, usage.
if (await has('Agent run')) {
  const c = '#agent-demo';
  await page.$eval(c, (e) => e.scrollIntoView({ block: 'center' }));
  await page.click(`${c} [data-slot=chat-suggestions] button >> nth=0`);
  await page.waitForSelector(`${c} [data-slot=tool-call][data-name=query_metrics][data-status=running]`, { timeout: 8000 });
  check((await page.textContent(`${c} [data-slot=tool-call-status]`)).trim() === 'Running', 'agent: running tool status');
  await page.waitForSelector(`${c} [data-slot=tool-call][data-name=query_metrics][data-status=done]`, { timeout: 8000 });
  await page.waitForSelector(`${c} [data-slot=approval][data-state=waiting]`, { timeout: 15000 });
  check((await page.$(`${c} [data-slot=chat-view][data-kind=signups] [data-slot=chat-view-body] svg`)) !== null, 'agent: the registered view did not draw');
  check((await page.$(`${c} [data-role=assistant][data-state=streaming]`)) !== null, 'agent: the reply should wait (streaming) on the approval');
  check((await page.$(`${c} [data-slot=prompt-input-stop]`)) !== null, 'agent: Stop missing while waiting');
  await shot('agent-approval', c);

  // Expand the view into a sheet, then close it.
  await page.click(`${c} [data-slot=chat-view-expand]`);
  await page.waitForSelector('[data-slot=chat-view-sheet] [data-slot=chat-view-sheet-body] svg');
  await page.keyboard.press('Escape');
  await page.waitForSelector('[data-slot=chat-view-sheet]', { state: 'detached' });

  await page.click(`${c} [data-slot=approval-approve]`);
  await page.waitForSelector(`${c} [data-slot=approval][data-state=approved]`);
  await page.waitForSelector(`${c} [data-role=assistant][data-state=done]`, { timeout: 15000 });
  check((await page.$$(`${c} [data-slot=tool-call][data-status=done]`)).length === 2, 'agent: two finished tool calls');
  const texts = await page.$$eval(`${c} [data-role=assistant] [data-slot=streaming-text]`, (es) => es.map((e) => e.textContent));
  check(texts.length === 3 && texts[2].includes("team's inbox"), 'agent: text parts ' + JSON.stringify(texts));
  const summary = await page.textContent(`${c} [data-slot=run-summary]`);
  check(/in · .* out/.test(summary) && summary.includes('2 tools') && summary.includes('$'), 'agent: run summary ' + summary);
  check((await page.$eval(`${c} [data-slot=run-summary]`, (e) => e.tagName)) === 'DIV', 'agent: the Summary line should not be a button');

  // A tool call opens to its arguments and result.
  await page.click(`${c} [data-slot=tool-call][data-name=query_metrics] [data-slot=tool-call-trigger]`);
  await page.waitForSelector(`${c} [data-slot=tool-call][data-name=query_metrics] [data-slot=tool-call-result] [data-slot=code-block-content]`);
  check((await page.textContent(`${c} [data-slot=tool-call][data-name=query_metrics] [data-slot=tool-call-arguments]`)).includes('last_7_days'), 'agent: tool arguments');
  await shot('agent', c);

  // Reject, after New chat: the agent does not send.
  await page.click('#agent-new');
  await page.click(`${c} [data-slot=chat-suggestions] button >> nth=0`);
  await page.waitForSelector(`${c} [data-slot=approval-reject]`, { timeout: 15000 });
  await page.click(`${c} [data-slot=approval-reject]`);
  await page.waitForSelector(`${c} [data-role=assistant][data-state=done]`, { timeout: 8000 });
  check((await page.$(`${c} [data-slot=tool-call][data-name=send_email]`)) === null, 'agent: sent after a Reject');
  check((await page.$(`${c} [data-slot=approval][data-state=rejected]`)) !== null, 'agent: rejected outcome line');

  // Stop while the approval waits: it is cancelled.
  await page.click('#agent-new');
  await page.click(`${c} [data-slot=chat-suggestions] button >> nth=0`);
  await page.waitForSelector(`${c} [data-slot=approval-approve]`, { timeout: 15000 });
  await page.click(`${c} [data-slot=prompt-input-stop]`);
  await page.waitForSelector(`${c} [data-slot=approval][data-state=cancelled]`);
  await page.waitForSelector(`${c} [data-role=assistant][data-state=stopped]`);
}

// ---- Tool call (standalone) --------------------------------------------------------------------
if (await has('Tool call')) {
  await page.$eval('#tool-running', (e) => e.scrollIntoView({ block: 'center' }));
  check((await attr('#tool-running', 'data-status')) === 'running', 'tool call: running');
  check((await attr('#tool-failed', 'data-status')) === 'error', 'tool call: error');
  check((await page.$('#tool-done [data-slot=tool-call-detail]')) !== null, 'tool call: DefaultOpen');
  await shot('tool-call', '[data-section="Tool call"]');
  await page.click('#tool-finish');
  await page.waitForSelector('#tool-running[data-status=done]');
  check((await page.textContent('#tool-running [data-slot=tool-call-duration]')).trim().length > 0, 'tool call: no duration once done');
  await page.click('#approval-demo [data-slot=approval-reject]');
  await page.waitForSelector('[data-slot=approval][data-state=rejected]');
  check((await page.textContent('#approval-answer')) === 'Rejected.', 'approval: answer');
}

if (errors.length) fail('console errors:\n' + errors.join('\n'));
await browser.close();
server.close();
console.log(process.exitCode ? 'ai: failed' : 'ai: ok');
