// The scheduler chrome's browser half (src/BlaizioNw.Scheduler/bz-scheduler.mjs): the room a bottom sheet has above the
// on-screen keyboard, and Back closing the top sheet through one shared history entry.
// Run from the repo root: node --test tests/js/*.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';

// A browser's few parts the module touches: the history, popstate, timers, visualViewport.
const listeners = {};
const states = [null];
globalThis.window = globalThis;
globalThis.innerHeight = 800;
globalThis.addEventListener = (type, fn) => { (listeners[type] ??= []).push(fn); };
globalThis.history = {
  get state() { return states.at(-1); },
  pushState(state) { states.push(state); },
  back() { states.pop(); for (const fn of listeners.popstate ?? []) fn(); },
};
const { keyboardRoom, sheetAttach, sheetDetach } = await import('../../src/BlaizioNw.Scheduler/bz-scheduler.mjs');

const sheet = () => {
  const props = {};
  const content = { style: { setProperty: (k, v) => { props[k] = v; } }, props };
  return { marker: { closest: () => content }, content };
};

test('the keyboard room: what the visual viewport leaves out at the bottom', () => {
  assert.deepEqual(keyboardRoom(800, 800, 0), { below: 0, room: 800 });
  assert.deepEqual(keyboardRoom(800, 460, 0), { below: 340, room: 460 });
  assert.deepEqual(keyboardRoom(800, 460, 40.4), { below: 300, room: 460 });
  // Pinch-zoomed past the bottom: never negative.
  assert.deepEqual(keyboardRoom(800, 900, 0), { below: 0, room: 900 });
});

test('Back closes the top sheet, and one history entry serves sheets opened one after another', async () => {
  const a = sheet(), b = sheet();
  const closed = [];
  sheetAttach(a.marker, () => closed.push('a'));
  assert.equal(states.length, 2, 'the first sheet pushes one entry');
  sheetAttach(b.marker, () => closed.push('b'));
  assert.equal(states.length, 2, 'a second sheet shares it');
  history.back();
  assert.deepEqual(closed, ['b'], 'Back closes the top sheet only');
  sheetDetach(b.marker);
  sheetDetach(a.marker);
  assert.equal(states.length, 1);
});

test('a sheet closed by its own button takes its history entry back', async () => {
  const a = sheet();
  sheetAttach(a.marker, () => assert.fail('Back was not pressed'));
  assert.equal(states.length, 2);
  sheetDetach(a.marker);
  // Later (a sheet opened right after keeps the entry): wait for the module's own timer.
  await new Promise((r) => setTimeout(r, 450));
  assert.equal(states.length, 1, 'the entry is taken back');
});
