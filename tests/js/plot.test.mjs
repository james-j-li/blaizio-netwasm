// The pure parts of BzPlot's surface (src/BlaizioNw.Plot.Browser/plot.mjs): ticks, labels, view limits.
// Run from the repo root: node --test tests/js/*.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { niceStep, numberTicks, formatNumber, timeTicks, clampRange } from '../../src/BlaizioNw.Plot.Browser/plot.mjs';

test('tick steps are 1, 2 or 5 times a power of ten', () => {
  assert.equal(niceStep(100, 10), 10);
  assert.equal(niceStep(100, 5), 20);
  assert.equal(niceStep(1, 3), 0.2);
  assert.equal(niceStep(1, 2), 0.5);
  assert.equal(niceStep(7e6, 7), 1e6);
  assert.equal(niceStep(0, 5), 1);
});

test('number ticks cover the range at whole steps, with a clean zero', () => {
  assert.deepEqual(numberTicks(-0.3, 1.05, 5).ticks, [-0.2, 0, 0.2, 0.4, 0.6, 0.8, 1]);
  const { ticks } = numberTicks(-1e-17, 10, 5);
  assert.equal(ticks[0], 0);
  assert.ok(Object.is(ticks[0], 0));
});

test('numbers are written to the step, with k, M and G past ten thousand', () => {
  assert.equal(formatNumber(0, 0.1), '0');
  assert.equal(formatNumber(0.30000000000000004, 0.1), '0.3');
  assert.equal(formatNumber(15000, 5000), '15k');
  assert.equal(formatNumber(2500000, 500000), '2.5M');
  assert.equal(formatNumber(3e9, 1e9), '3G');
  assert.equal(formatNumber(-40, 20), '-40');
});

test('time ticks fall on whole units in UTC, and their labels name the unit', () => {
  const start = Date.UTC(2026, 0, 1);
  const hours = timeTicks(start + 30 * 60e3, start + 6 * 3600e3, 6);
  assert.equal(hours.step, 3600e3);
  assert.equal(hours.labels[0], '01:00');
  const days = timeTicks(start, start + 6 * 86400e3, 6);
  assert.deepEqual(days.labels.slice(0, 2), ['Jan 1', 'Jan 2']);
  const months = timeTicks(start, Date.UTC(2026, 11, 31), 6);
  assert.deepEqual(months.labels, ['2026', 'Mar', 'May', 'Jul', 'Sep', 'Nov']);
  const years = timeTicks(Date.UTC(2000, 5, 1), Date.UTC(2030, 0, 1), 6);
  assert.deepEqual(years.labels, ['2005', '2010', '2015', '2020', '2025', '2030']);
  const ms = timeTicks(start + 100, start + 1100, 5);
  assert.equal(ms.step, 200);
  assert.equal(ms.labels[ms.ticks.indexOf(start + 1000)], '00:00:01');
});

test('a view keeps its span within limits and stays on the data', () => {
  const [n0, n1] = clampRange(10, 10 + 1e-12, 0, 100, 1e-6, 150); // widened to the smallest span about its centre
  assert.ok(Math.abs(n1 - n0 - 1e-6) < 1e-12 && Math.abs((n0 + n1) / 2 - 10) < 1e-9);
  assert.deepEqual(clampRange(-450, 550, 0, 100, 1e-6, 150), [-25, 125]); // narrowed to the largest about its centre
  const [a, b] = clampRange(1000, 1010, 0, 100, 1e-6, 150);
  assert.equal(b - a, 10);
  assert.ok(a <= 100 - 1, 'at least a tenth of the view is on the data');
});

test('computed colours are read without a canvas: rgb(), rgba() and oklch()', async () => {
  const { parseColor, oklchToRgb } = await import('../../src/BlaizioNw.Plot.Browser/plot.mjs');
  assert.deepEqual(parseColor('rgb(255, 0, 51)'), [1, 0, 0.2, 1]);
  assert.deepEqual(parseColor('rgba(0, 0, 0, 0.5)'), [0, 0, 0, 0.5]);
  const near = (a, b) => a.every((v, i) => Math.abs(v - b[i]) < 0.004);
  assert.ok(near(oklchToRgb(1, 0, 0), [1, 1, 1]));
  assert.ok(near(oklchToRgb(0, 0, 0), [0, 0, 0]));
  // oklch(62.8% 0.2577 29.23) is sRGB red.
  assert.ok(near(parseColor('oklch(0.628 0.2577 29.23)').slice(0, 3), [1, 0, 0]));
  assert.ok(near(parseColor('oklch(62.8% 0.2577 29.23 / 0.5)'), [1, 0, 0, 0.5]));
  assert.equal(parseColor('color(display-p3 1 0 0)'), null);
});
