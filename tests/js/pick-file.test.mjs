// The scheduler's file picker (pickFile in src/BlaizioNw.Scheduler.Data/bz-scheduler-data.mjs, and its copy in
// site/site.interop.mjs): the hidden <input> it adds leaves <body> however the picker closes.
// Run from the repo root: node --test tests/js/*.test.mjs
import { test, beforeEach, afterEach, mock } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

// Just enough of a page: <body> keeps a list of children, an input is an EventTarget.
class FakeInput extends EventTarget {
  constructor() { super(); this.files = null; this.clicked = false; }
  click() { this.clicked = true; }
  remove() { const k = body.children.indexOf(this); if (k >= 0) body.children.splice(k, 1); }
}
const body = { children: [], append(e) { this.children.push(e); } };

beforeEach(() => {
  body.children.length = 0;
  globalThis.document = { body, createElement: () => new FakeInput() };
  globalThis.window = new EventTarget();
  mock.timers.enable({ apis: ['setTimeout'] });
});
afterEach(() => {
  mock.timers.reset();
  delete globalThis.document;
  delete globalThis.window;
});

const { pickFile } = await import('../../src/BlaizioNw.Scheduler.Data/bz-scheduler-data.mjs');

test('a picked file is read and the input removed', async () => {
  const got = [];
  pickFile('.ics', (name, text) => got.push([name, text]));
  const input = body.children[0];
  assert.equal(input.accept, '.ics');
  assert.equal(input.hidden, true);
  assert.ok(input.clicked);
  input.files = [{ name: 'a.ics', text: () => Promise.resolve('BEGIN:VCALENDAR') }];
  input.dispatchEvent(new Event('change'));
  assert.equal(body.children.length, 0);
  await new Promise((r) => setImmediate(r));
  assert.deepEqual(got, [['a.ics', 'BEGIN:VCALENDAR']]);
});

test('a cancelled picker removes the input', () => {
  pickFile('.ics', () => assert.fail('nothing was picked'));
  body.children[0].dispatchEvent(new Event('cancel'));
  assert.equal(body.children.length, 0);
});

test('without a cancel event, focus coming back with nothing picked removes the input', () => {
  pickFile('.ics', () => assert.fail('nothing was picked'));
  window.dispatchEvent(new Event('focus'));
  assert.equal(body.children.length, 1, 'not at once: change may follow the focus');
  mock.timers.tick(3000);
  assert.equal(body.children.length, 0);
});

test('a change after the focus fallback still delivers the file', async () => {
  const got = [];
  pickFile('.ics', (name) => got.push(name));
  const input = body.children[0];
  window.dispatchEvent(new Event('focus'));
  mock.timers.tick(3000);
  input.files = [{ name: 'late.ics', text: () => Promise.resolve('') }];
  input.dispatchEvent(new Event('change'));
  await new Promise((r) => setImmediate(r));
  assert.deepEqual(got, ['late.ics']);
});

test("the site's copy of pickFile is the same code", () => {
  const fn = (path) => {
    const s = readFileSync(new URL(path, import.meta.url), 'utf8');
    const a = s.indexOf('export function pickFile(');
    return s.slice(a, s.indexOf('\n}\n', a));
  };
  assert.equal(fn('../../site/site.interop.mjs'), fn('../../src/BlaizioNw.Scheduler.Data/bz-scheduler-data.mjs'));
});
