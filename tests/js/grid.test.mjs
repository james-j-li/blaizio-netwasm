// The pure parts of BzDataGrid's browser half (src/BlaizioNw.Grid.Browser/grid.mjs): the rendered
// window, scroll scaling, column offsets, the FLIP plan and edge auto-scroll. GridWindowMath.cs
// implements the same window functions; GridTests.cs checks it against the same vectors (VECTORS below).
// Run from the repo root: node --test tests/js/*.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  rowWindow, poolRows, colWindow, poolCols, lowerBound, scaleFor, resizeOffsets, flipPlan, autoScrollSpeed, handledKey,
} from '../../src/BlaizioNw.Grid.Browser/grid.mjs';

// [top, height, rowH, count] -> [start, end]; the same table is in GridTests.cs.
const VECTORS = [
  [[0, 600, 36, 1_000_000], [0, 32]],
  [[100, 600, 36, 1_000_000], [0, 32]],
  [[1000, 600, 36, 1_000_000], [16, 56]],
  [[35_999_400, 600, 36, 1_000_000], [999_968, 1_000_000]],
  [[0, 600, 36, 10], [0, 10]],
  [[0, 0, 36, 0], [0, 0]],
  [[5000, 720, 28, 100_000], [168, 216]],
  [[31_999_000, 568, 32, 1_000_000], [999_960, 1_000_000]],
];

test('the row window matches the shared vectors', () => {
  for (const [[top, h, rh, n], expected] of VECTORS) {
    assert.deepEqual(rowWindow(top, h, rh, n), expected, `rowWindow(${top}, ${h}, ${rh}, ${n})`);
  }
});

function seeded(seed) {
  let s = seed >>> 0;
  return () => {
    s = (s + 0x6d2b79f5) >>> 0;
    let t = s;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

test('the row window holds every visible row, a chunk of margin, and fits the pool', () => {
  const rnd = seeded(1);
  for (let i = 0; i < 2000; i++) {
    const rowH = [28, 32, 36, 44][Math.floor(rnd() * 4)];
    const count = Math.floor(rnd() * 3000);
    const height = 50 + Math.floor(rnd() * 1500);
    const top = Math.floor(rnd() * Math.max(1, count * rowH));
    const [start, end] = rowWindow(top, height, rowH, count);
    if (count === 0) { assert.deepEqual([start, end], [0, 0]); continue; }
    // Brute force: the rows that intersect [top, top + height).
    const first = Math.min(count - 1, Math.floor(top / rowH));
    let last = first;
    while (last + 1 < count && (last + 1) * rowH < top + height) last++;
    assert.ok(start <= first && end > last, `visible ${first}..${last} in ${start}..${end}`);
    assert.ok(start === 0 || first - start >= 8, 'a chunk of margin above');
    assert.ok(end === count || end - 1 - last >= 8, 'a chunk of margin below');
    assert.equal(start % 8, 0);
    assert.ok(end === count || end % 8 === 0);
    assert.ok(end - start <= poolRows(height, rowH), `window ${end - start} > pool ${poolRows(height, rowH)}`);
  }
});

test('a small scroll inside the same chunks keeps the window', () => {
  const a = rowWindow(1000, 600, 36, 100_000);
  const b = rowWindow(1010, 600, 36, 100_000);
  assert.deepEqual(a, b);
});

test('lowerBound finds the column containing x', () => {
  const prefix = [0, 100, 250, 260, 400];
  assert.equal(lowerBound(prefix, -5), 0);
  assert.equal(lowerBound(prefix, 0), 0);
  assert.equal(lowerBound(prefix, 99.9), 0);
  assert.equal(lowerBound(prefix, 100), 1);
  assert.equal(lowerBound(prefix, 255), 2);
  assert.equal(lowerBound(prefix, 399), 3);
  assert.equal(lowerBound(prefix, 10_000), 3);
  assert.equal(lowerBound([0], 5), 0);
});

test('the column window holds every visible column and fits the pool', () => {
  const rnd = seeded(2);
  for (let i = 0; i < 500; i++) {
    const n = 1 + Math.floor(rnd() * 200);
    const widths = Array.from({ length: n }, () => 60 + Math.floor(rnd() * 240));
    const prefix = resizeOffsets(widths, -1, 0);
    const total = prefix[n];
    const width = 100 + Math.floor(rnd() * 1800);
    const left = Math.floor(rnd() * Math.max(1, total - width));
    const [start, end] = colWindow(prefix, left, width);
    for (let c = 0; c < n; c++) {
      const visible = prefix[c + 1] > left && prefix[c] < left + width;
      if (visible) assert.ok(c >= start && c < end, `column ${c} visible but outside ${start}..${end}`);
    }
    assert.ok(end - start <= poolCols(prefix, width), 'fits the pool');
  }
});

test('scroll scaling is the identity under the cap and reaches the last row over it', () => {
  assert.deepEqual(scaleFor(36_000, 600), { height: 36_000, k: 1 });
  for (const rows of [1_000_000, 5_000_000]) {
    const contentH = rows * 36, vh = 600;
    const { height, k } = scaleFor(contentH, vh);
    assert.equal(height, 8_000_000);
    // The largest scroll position shows the last row; a round trip returns the same position.
    const vTop = (height - vh) * k;
    assert.ok(Math.abs(vTop - (contentH - vh)) < 1e-6);
    const [, end] = rowWindow(vTop, vh, 36, rows);
    assert.equal(end, rows);
    for (const v of [0, 123_456, contentH / 2, contentH - vh]) {
      assert.ok(Math.abs((v / k) * k - v) < 1e-6);
    }
  }
});

test('resize offsets move every later column', () => {
  assert.deepEqual(resizeOffsets([100, 50, 80], 1, 70), [0, 100, 170, 250]);
  assert.deepEqual(resizeOffsets([100], 0, 40), [0, 40]);
});

test('the FLIP plan slides moved rows, fades new ones and leaves far or still ones', () => {
  const before = new Map([['1', 0], ['2', 36], ['3', 72], ['9', 5000]]);
  const plan = flipPlan(before, [{ src: '3', top: 0 }, { src: '1', top: 36 }, { src: '4', top: 72 }, { src: '2', top: 36 }, { src: '9', top: 0 }], 1000);
  assert.deepEqual(plan, [{ i: 0, dy: 72 }, { i: 1, dy: -36 }, { i: 2, enter: true }]);
});

test('edge auto-scroll speeds up towards and past the edge', () => {
  assert.equal(autoScrollSpeed(50), 0);
  assert.ok(autoScrollSpeed(30) >= 1);
  assert.ok(autoScrollSpeed(0) > autoScrollSpeed(30));
  assert.ok(autoScrollSpeed(-40) >= autoScrollSpeed(0));
  assert.ok(autoScrollSpeed(-1000) <= 28);
});

test('the keys the grid takes from the browser', () => {
  assert.ok(handledKey('ArrowDown', 0));
  assert.ok(handledKey('a', 0));
  assert.ok(handledKey('c', 2));
  assert.ok(!handledKey('r', 2), 'Ctrl+R stays the browser\'s');
  assert.ok(!handledKey('Tab', 0), 'Tab leaves the grid');
  assert.ok(!handledKey('F5', 0));
});
