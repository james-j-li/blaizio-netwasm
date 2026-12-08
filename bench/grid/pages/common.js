// What every competitor page shares: the parameters, the data, and the window.bench adapter the harness
// drives. A page builds its grid, then calls adapter({...}) with the few things that differ per library.
import { rows, columns } from '../data.js';

const q = new URLSearchParams(location.search);
export const n = Number(location.pathname.split('/').pop()) || 10000;
export const wide = Number(q.get('cols') ?? 16) || 16;
export const ROW = 32, COL = 150;

export const raf = () => new Promise((r) => requestAnimationFrame(r));

/** The data and the columns, generated before "bench:data" is marked. */
export function data() {
  const r = rows(n, wide);
  const c = columns(wide);
  performance.mark('bench:data');
  return { rows: r, columns: c };
}

/** Resolves on the second frame after `has()` first sees rows, and marks "bench:drawn" there. */
export async function painted(has) {
  for (let i = 0; !has(); i++) {
    if (i > 7200) throw new Error('no rows rendered');
    await raf();
  }
  await raf();
  await raf();
  performance.mark('bench:drawn');
}

/**
 * The ids of the rows visible in the scroll viewport, top first, read from the DOM: `rowSel` finds the
 * row elements and `idOf(row)` reads the id cell of one. A row counts when its middle is inside the box.
 */
export function domVisibleIds(box, rowSel, idOf) {
  const b = box().getBoundingClientRect();
  const out = [];
  for (const el of document.querySelectorAll(rowSel)) {
    const r = el.getBoundingClientRect();
    const mid = (r.top + r.bottom) / 2;
    if (r.height > 0 && mid > b.top && mid < b.bottom) {
      const id = Number(idOf(el));
      if (Number.isFinite(id)) out.push([r.top, id]);
    }
  }
  return out.sort((a, b) => a[0] - b[0]).map((x) => x[1]);
}

/**
 * True when nothing matching `cellSel` is at the centre of the scroll viewport (40 px right of it, so
 * that the point is not on a column boundary when the columns are 150 px wide).
 */
export function blankAtCentre(box, cellSel) {
  const b = box().getBoundingClientRect();
  const el = document.elementFromPoint(b.left + b.width / 2 + 40, b.top + b.height / 2 + 7);
  return !el?.closest(cellSel);
}

/** A pointer click on an element, as a person would make it (down, up, click). */
export function click(el) {
  const r = el.getBoundingClientRect();
  const o = { bubbles: true, cancelable: true, composed: true, clientX: r.left + Math.min(20, r.width / 2), clientY: r.top + r.height / 2, button: 0, view: window };
  el.dispatchEvent(new PointerEvent('pointerdown', { ...o, pointerId: 1, isPrimary: true }));
  el.dispatchEvent(new MouseEvent('mousedown', o));
  el.dispatchEvent(new PointerEvent('pointerup', { ...o, pointerId: 1, isPrimary: true }));
  el.dispatchEvent(new MouseEvent('mouseup', o));
  el.dispatchEvent(new MouseEvent('click', o));
}

/**
 * Sets window.bench. `a` has: has() (rows are on screen), scroller() (the element whose scrollTop and
 * scrollLeft move the grid; or scroll(top, left) and range() when it is not one element), sortClick(field),
 * filter(specs) (specs: [{ field, op: 'contains' | 'gt', value }], all at once, replacing the previous
 * ones), visibleIds(), rowCount() and blank().
 */
export function adapter(a) {
  const scroller = a.scroller;
  const bench = {
    ready: painted(a.has),
    scroll: a.scroll ?? ((top, left) => { const s = scroller(); s.scrollTop = top; s.scrollLeft = left; }),
    range: a.range ?? (() => { const s = scroller(); return { top: s.scrollHeight - s.clientHeight, left: s.scrollWidth - s.clientWidth }; }),
    sortClick: a.sortClick,
    filter: a.filter,
    visibleIds: a.visibleIds,
    rowCount: a.rowCount,
    blank: a.blank ?? (() => false),
    dom: () => document.getElementsByTagName('*').length,
  };
  window.bench = bench;
  return bench;
}
