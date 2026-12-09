// Real touch on an emulated phone, for the browser checks (not a check itself: CI runs tests/e2e/*.mjs only).
// Touch goes through CDP's Input.dispatchTouchEvent, so the page sees pointer events with pointerType "touch",
// as the scheduler's own phone run does (external/netwasm-scheduler/bench/demos.mjs). A long press holds for
// its delay: that wait is the gesture itself, not a guess at when something has settled.
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
export const { devices } = require('playwright');

/** The two phones every phone check runs on. */
export const PHONES = ['iPhone 13', 'Pixel 7'];

/** Touch helpers for one page. */
export async function touchOn(context, page) {
  const cdp = await context.newCDPSession(page);
  const send = (type, touchPoints) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints });
  const frame = () => page.evaluate(() => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r))));
  const t = {
    /** A tap: down and up, then two frames for the page to answer. */
    async tap({ x, y }) {
      await send('touchStart', [{ x, y, id: 1 }]);
      await page.waitForTimeout(40); // a finger rests a moment
      await send('touchEnd', []);
      await frame();
    },
    /** A long press (held past the timeline's delay), and while still down, a drag along path. */
    async press({ x, y }, path = [], hold = 650) {
      await send('touchStart', [{ x, y, id: 1 }]);
      await page.waitForTimeout(hold);
      let cx = x, cy = y;
      for (const [tx, ty] of path) {
        for (let i = 1; i <= 10; i++) { await send('touchMove', [{ x: cx + ((tx - cx) * i) / 10, y: cy + ((ty - cy) * i) / 10, id: 1 }]); await frame(); }
        cx = tx; cy = ty;
      }
      await send('touchEnd', []);
      await frame();
    },
    /** A swipe: a quick drag with no hold (it scrolls). */
    async swipe({ x, y }, { x: tx, y: ty }, steps = 10) {
      await send('touchStart', [{ x, y, id: 1 }]);
      for (let i = 1; i <= steps; i++) { await send('touchMove', [{ x: x + ((tx - x) * i) / steps, y: y + ((ty - y) * i) / steps, id: 1 }]); await frame(); }
      await send('touchEnd', []);
      await frame();
    },
    /** The middle of the first element that matches, scrolled to the middle of the screen first (null if none). */
    async at(selector) {
      return page.evaluate((sel) => {
        const el = document.querySelector(sel);
        if (!el) return null;
        el.scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'instant' });
        const r = el.getBoundingClientRect();
        return { x: Math.round(r.left + r.width / 2), y: Math.round(r.top + r.height / 2) };
      }, selector);
    },
    /** Taps the middle of the first element that matches, once nothing moves (a sheet still sliding in would move it). */
    async tapOn(selector) {
      await page.waitForSelector(selector, { state: 'attached' });
      await still(page);
      const p = await t.at(selector);
      if (!p) throw new Error('nothing to tap: ' + selector);
      await t.tap(p);
    },
    frame,
  };
  return t;
}

/** Waits until nothing animates (a sheet sliding in, a bar gliding), at most five seconds. */
// (Endless ones, a spinner or a pulse, never stop, and scroll-driven ones run as long as they are on the page:
// neither counts.)
export const still = (page) => page.waitForFunction(
  () => document.getAnimations().every((a) => a.playState !== 'running' || a.effect?.getComputedTiming().iterations === Infinity || !(a.timeline instanceof DocumentTimeline)),
  null,
  { timeout: 5000 },
).catch(() => {});

/**
 * How far the page scrolls sideways, and if it does, the first elements that reach past the right edge (the
 * timeline's own scroll box, code blocks and fixed layers excepted), for a failure to name.
 */
export const sideways = (page) => page.evaluate(() => {
  const edge = document.documentElement.clientWidth;
  const over = document.documentElement.scrollWidth - innerWidth;
  if (over <= 0) return { over, who: '' };
  const who = [...document.querySelectorAll('body *')]
    .filter((e) => { const r = e.getBoundingClientRect(); return r.width > 0 && r.right > edge + 0.5 && !e.closest('.tl-viewport, pre, [data-slot=code-block]'); })
    .slice(0, 4)
    .map((e) => `${e.tagName.toLowerCase()}${e.id ? '#' + e.id : ''}${e.dataset.scheduler ? '[' + e.dataset.scheduler + ']' : ''}${e.dataset.slot ? '{' + e.dataset.slot + '}' : ''}.${String(e.className.baseVal ?? e.className).slice(0, 40)} right ${e.getBoundingClientRect().right.toFixed(1)}`);
  return { over, who: `inner ${innerWidth}, client ${edge}: ${who.join('; ')}` };
});

/** Whether the element's box is wholly inside the visual viewport (the part of the page on screen). */
export const inView = (page, selector) => page.evaluate((sel) => {
  const el = document.querySelector(sel);
  if (!el) return false;
  const r = el.getBoundingClientRect();
  const vv = window.visualViewport;
  const top = vv ? vv.offsetTop : 0, h = vv ? vv.height : innerHeight, w = vv ? vv.width : innerWidth;
  return r.width > 0 && r.height > 0 && r.top >= top - 0.5 && r.bottom <= top + h + 0.5 && r.left >= -0.5 && r.right <= w + 0.5;
}, selector);
