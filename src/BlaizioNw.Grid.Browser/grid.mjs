// BzDataGrid's per-frame half (BlaizioNw.Grid.Browser). C# owns the data, the pipeline, the
// selection and the pooled DOM; this module owns what runs per frame: scroll listening and the
// quantized window ("w" messages only when it changes), scroll-space scaling past the browser's
// height limit, column resize and reorder drags, range drags with edge auto-scroll, key capture,
// FLIP after a sort or filter, the clipboard, downloads, and tinted theme colours resolved once.

// False where there is no page: publish-time prerendering runs the app in Node, with no window
// and a stub document. C# then makes a surface that does nothing; the browser makes the real one
// when the app hydrates.
export const hasPage = () => typeof window !== 'undefined' && typeof document !== 'undefined' && typeof document.createElement === 'function';

const surfaces = new Map();
let nextId = 1;

// For tests and benchmarks: the live surfaces, by id (viewport, rowCount, window).
globalThis.bzGrid = Object.assign(globalThis.bzGrid ?? {}, { surfaces });

// ---- pure helpers (exported for tests; GridWindowMath.cs implements the same) ----------------------

/** Rows to render, [start, end): chunks of `chunk` rows plus one chunk of margin on each side. */
export function rowWindow(top, height, rowH, count, chunk = 8) {
  if (count <= 0 || rowH <= 0) return [0, 0];
  top = Math.max(0, top);
  let first = Math.floor(top / rowH);
  let last = Math.floor((top + Math.max(1, height) - 1) / rowH);
  first = Math.min(first, count - 1);
  last = Math.max(first, Math.min(last, count - 1));
  const c0 = Math.floor(first / chunk), c1 = Math.floor(last / chunk);
  return [Math.max(0, (c0 - 1) * chunk), Math.min(count, (c1 + 2) * chunk)];
}

/** The most rows rowWindow can return for this viewport: the row pool's size. */
export function poolRows(height, rowH, chunk = 8) {
  const visible = Math.ceil(Math.max(1, height) / rowH) + 1;
  const span = Math.floor((visible - 1 + chunk - 1) / chunk);
  return (span + 3) * chunk;
}

/** The largest i with prefix[i] <= x, clamped to [0, prefix.length - 2]: the column containing x. */
export function lowerBound(prefix, x) {
  let lo = 0, hi = prefix.length - 2;
  if (hi < 0) return 0;
  while (lo < hi) {
    const mid = (lo + hi + 1) >> 1;
    if (prefix[mid] <= x) lo = mid; else hi = mid - 1;
  }
  return lo;
}

/** The quantized pixel range a column window covers. */
export function pixelWindow(left, width, chunkPx = 240) {
  left = Math.max(0, left);
  const q0 = Math.floor(left / chunkPx) - 1;
  const q1 = Math.floor((left + Math.max(1, width) - 1) / chunkPx) + 1;
  return [Math.max(0, q0 * chunkPx), (q1 + 1) * chunkPx];
}

/** Centre columns to render, [start, end); prefix[i] is column i's left edge, the last entry the total. */
export function colWindow(prefix, left, width, chunkPx = 240) {
  const n = prefix.length - 1;
  if (n <= 0) return [0, 0];
  const [px0, px1] = pixelWindow(left, width, chunkPx);
  const start = lowerBound(prefix, px0);
  let end = start;
  while (end < n && prefix[end] < px1) end++;
  return [start, Math.max(start + 1, end)];
}

/** The most columns colWindow can return for this width. */
export function poolCols(prefix, width, chunkPx = 240) {
  const n = prefix.length - 1;
  if (n <= 0) return 0;
  let max = 1;
  const chunks = Math.ceil(prefix[n] / chunkPx) + 1;
  // For a window starting in chunk q, the widest is the one whose left edge is at the chunk's end.
  for (let q = 0; q <= chunks; q++) {
    const [s, e] = colWindow(prefix, q * chunkPx + chunkPx - 1, width, chunkPx);
    max = Math.max(max, e - s);
  }
  return max;
}

/** The scrollable height for `contentH` of rows, and the factor from scroll position to content position. */
export function scaleFor(contentH, viewH, cap = 8_000_000) {
  if (contentH <= cap || cap <= viewH) return { height: contentH, k: 1 };
  return { height: cap, k: (contentH - viewH) / (cap - viewH) };
}

/** Left edges (and the total, last) after column `col` takes `width`. */
export function resizeOffsets(widths, col, width) {
  const prefix = new Array(widths.length + 1);
  prefix[0] = 0;
  for (let i = 0; i < widths.length; i++) prefix[i + 1] = prefix[i] + (i === col ? width : widths[i]);
  return prefix;
}

/**
 * What to animate after a reorder: for each row now shown (`after`: [{ src, top }]), the distance it
 * moved from where `before` (Map src -> top) had it, or `enter` when it was not shown. Rows that moved
 * further than `maxDy` (or not at all) are left alone.
 */
export function flipPlan(before, after, maxDy) {
  const plan = [];
  for (let i = 0; i < after.length; i++) {
    const { src, top } = after[i];
    const old = before.get(src);
    if (old === undefined) plan.push({ i, enter: true });
    else {
      const dy = old - top;
      if (dy !== 0 && Math.abs(dy) <= maxDy) plan.push({ i, dy });
    }
  }
  return plan;
}

/** Pixels per frame to scroll while dragging `dist` px inside (positive) or past (negative) an edge zone. */
export function autoScrollSpeed(dist, zone = 40, max = 28) {
  if (dist >= zone) return 0;
  const t = Math.min(1, (zone - dist) / (zone * 2));
  return Math.max(1, Math.round(max * t));
}

const reduceMotion = () => globalThis.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false;

// ---- the surface ------------------------------------------------------------------------------------

class Surface {
  constructor(id, root, viewport) {
    this.id = id;
    this.root = root;
    this.viewport = viewport;
    this.canvas = viewport.querySelector('[data-slot=grid-canvas]');
    this.layer = viewport.querySelector('[data-slot=grid-layer]');
    this.rowsEl = viewport.querySelector('[data-slot=grid-rows]');
    this.head = viewport.querySelector('[data-slot=grid-head]');
    this.send = null;
    this.cfg = { rowChunk: 8, colChunk: 240, cap: 8_000_000, animate: true, colOffset: 0 };
    this.count = 0;
    this.rowH = 36;
    this.widths = new Float64Array(0);
    this.prefix = [0];
    this.leftW = 0;
    this.rightW = 0;
    this.k = 1;
    this.base = 0;
    this.headH = 0;
    this.vw = 0;
    this.vh = 0;
    this.window = { rowStart: 0, rowEnd: 0, colStart: 0, colEnd: 0 };
    this.sent = '';
    this.before = null;
    this.firstFrame = false;
    // What C# spends answering window changes (the cost of a chunk crossing), for the benchmark page.
    this.windowCost = { n: 0, sum: 0, max: 0 };
    this.frames = { on: false, count: 0, sum: 0, last: 0, since: 0, idle: 0 };
    this.listen();
    this.measure();
    this.retheme();
  }

  get rowCount() { return this.count; }

  // ---- geometry ----

  measure() {
    this.headH = this.head ? this.head.offsetHeight : 0;
    this.vw = this.viewport.clientWidth;
    this.vh = Math.max(1, this.viewport.clientHeight - this.headH);
    this.size();
  }

  size() {
    const { height, k } = scaleFor(this.count * this.rowH, this.vh, this.cfg.cap);
    this.k = k;
    const total = this.leftW + this.prefix[this.prefix.length - 1] + this.rightW;
    this.layer.style.height = height + 'px';
    this.canvas.style.width = total + 'px';
    this.root.toggleAttribute('data-scaled', k !== 1);
    this.place();
  }

  /** The rows layer: rows sit at (row - base) * rowH inside it. */
  place() {
    const st = this.viewport.scrollTop;
    const y = this.k === 1 ? this.base * this.rowH : this.base * this.rowH - st * this.k + st;
    this.rowsEl.style.transform = `translateY(${y}px)`;
  }

  update() {
    const st = this.viewport.scrollTop, sl = this.viewport.scrollLeft;
    const vTop = st * this.k;
    const [rs, re] = rowWindow(vTop, this.vh, this.rowH, this.count, this.cfg.rowChunk);
    const centreW = Math.max(1, this.vw - this.leftW - this.rightW);
    const [cs, ce] = colWindow(this.prefix, sl, centreW, this.cfg.colChunk);
    if (this.k !== 1) this.place();
    this.root.toggleAttribute('data-scroll-left', sl > 0);
    this.root.toggleAttribute('data-scroll-right', sl + this.vw < this.viewport.scrollWidth - 1);
    const key = `${rs},${re},${cs},${ce},${Math.round(this.vw)},${Math.round(this.vh)}`;
    if (key !== this.sent && this.send) {
      this.sent = key;
      this.window = { rowStart: rs, rowEnd: re, colStart: cs, colEnd: ce };
      const t0 = performance.now();
      this.send('w,' + key);
      const ms = performance.now() - t0;
      const c = this.windowCost;
      c.n++; c.sum += ms; if (ms > c.max) c.max = ms;
      if (!this.firstFrame && this.count > 0) {
        this.firstFrame = true;
        requestAnimationFrame(() => requestAnimationFrame(() => performance.mark('bzgrid:first-frame')));
      }
    }
  }

  configure(json) {
    Object.assign(this.cfg, JSON.parse(json));
    this.update();
  }

  setRows(count, rowH) {
    if (count === this.count && rowH === this.rowH) return;
    this.count = count;
    this.rowH = rowH;
    this.size();
    this.update();
  }

  setColumns(widths, left, right) {
    const w = widths.slice();
    this.widths = w;
    const prefix = new Array(w.length + 1);
    prefix[0] = 0;
    for (let i = 0; i < w.length; i++) prefix[i + 1] = prefix[i] + w[i];
    this.prefix = prefix;
    this.leftW = left;
    this.rightW = right;
    this.size();
    this.update();
  }

  setOrigin(rowStart) {
    this.base = rowStart;
    this.place();
  }

  scrollTo(row, col) {
    const vp = this.viewport;
    if (row >= 0) {
      const top = row * this.rowH, bottom = top + this.rowH;
      const vTop = vp.scrollTop * this.k;
      let next = vTop;
      if (top < vTop) next = top;
      else if (bottom > vTop + this.vh) next = bottom - this.vh;
      if (next !== vTop) vp.scrollTop = next / this.k;
    }
    if (col >= 0 && col < this.prefix.length - 1) {
      const x0 = this.prefix[col], x1 = this.prefix[col + 1];
      const w = Math.max(1, this.vw - this.leftW - this.rightW);
      if (x0 < vp.scrollLeft) vp.scrollLeft = x0;
      else if (x1 > vp.scrollLeft + w) vp.scrollLeft = Math.min(x0, x1 - w);
    }
    queueMicrotask(() => this.update());
  }

  // ---- motion ----

  flipBefore() {
    if (!this.cfg.animate || reduceMotion()) { this.before = null; return; }
    const before = new Map();
    for (const el of this.rowsEl.children) {
      const src = el.getAttribute('data-src');
      if (src !== null && el.style.display !== 'none') before.set(src, el.getBoundingClientRect().top);
    }
    this.before = before;
  }

  flipAfter(ms) {
    const before = this.before;
    this.before = null;
    if (!before) return;
    requestAnimationFrame(() => {
      if (reduceMotion()) return;
      const rows = [], after = [];
      for (const el of this.rowsEl.children) {
        const src = el.getAttribute('data-src');
        if (src === null || el.style.display === 'none') continue;
        rows.push(el);
        after.push({ src, top: el.getBoundingClientRect().top });
      }
      const plan = flipPlan(before, after, this.vh * 1.5);
      for (const step of plan) {
        const el = rows[step.i];
        if (step.enter) {
          el.animate([{ opacity: 0 }, { opacity: 1 }], { duration: ms, easing: 'ease-out' });
        } else {
          el.animate([{ transform: `translateY(${step.dy}px)` }, { transform: 'none' }],
            { duration: ms, easing: 'cubic-bezier(.2,.8,.2,1)' });
        }
      }
    });
  }

  // ---- theme ----

  /** Tinted colours, resolved to plain colours once per theme change (no color-mix per cell). */
  retheme() {
    const probe = document.createElement('span');
    probe.style.display = 'none';
    this.root.appendChild(probe);
    const mix = (a, pct, b) => {
      probe.style.color = `color-mix(in oklab, ${a} ${pct}%, ${b})`;
      const v = getComputedStyle(probe).color;
      return v && v !== '' ? v : null;
    };
    const set = (name, value) => { if (value) this.root.style.setProperty(name, value); };
    set('--bz-grid-sel', mix('var(--primary)', 10, 'var(--background)'));
    set('--bz-grid-sel-odd', mix('var(--primary)', 13, 'var(--background)'));
    set('--bz-grid-hover', mix('var(--foreground)', 4, 'var(--background)'));
    set('--bz-grid-odd', mix('var(--foreground)', 2, 'var(--background)'));
    set('--bz-grid-range', mix('var(--primary)', 14, 'transparent'));
    set('--bz-grid-head-bg', mix('var(--foreground)', 3, 'var(--background)'));
    set('--bz-grid-group-bg', mix('var(--foreground)', 5, 'var(--background)'));
    set('--bz-grid-pos', mix('var(--success, #16a34a)', 100, 'var(--background)'));
    set('--bz-grid-neg', mix('var(--destructive, #dc2626)', 100, 'var(--background)'));
    set('--bz-grid-pos-bg', mix('var(--success, #16a34a)', 14, 'var(--background)'));
    set('--bz-grid-neg-bg', mix('var(--destructive, #dc2626)', 14, 'var(--background)'));
    set('--bz-grid-warn-bg', mix('var(--warning, #d97706)', 18, 'var(--background)'));
    set('--bz-grid-info-bg', mix('var(--info, #2563eb)', 14, 'var(--background)'));
    set('--bz-grid-bar', mix('var(--primary)', 22, 'var(--background)'));
    probe.remove();
  }

  // ---- input ----

  listen() {
    const vp = this.viewport, root = this.root;
    this.onScroll = () => { this.update(); this.tick(); };
    vp.addEventListener('scroll', this.onScroll, { passive: true });
    this.resizeObserver = new ResizeObserver(() => { this.measure(); this.update(); });
    this.resizeObserver.observe(vp);
    if (this.head) this.resizeObserver.observe(this.head);
    this.themeObserver = new MutationObserver(() => this.retheme());
    this.themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: ['class', 'style', 'data-theme'] });

    this.onKey = (e) => this.key(e);
    root.addEventListener('keydown', this.onKey);
    this.onDown = (e) => this.down(e);
    vp.addEventListener('pointerdown', this.onDown);
    this.onDbl = (e) => this.dbl(e);
    vp.addEventListener('dblclick', this.onDbl);
    this.onMenu = (e) => this.context(e);
    vp.addEventListener('contextmenu', this.onMenu);

    // A grid menu, popover or editor that closes drops the focus on <body> (its trigger is a pooled,
    // tabindex=-1 header button): the grid takes it back, so the keyboard keeps working. Only for the
    // grid that opened it, and not when the user clicked somewhere else on the page.
    this.onUiIn = (e) => { if (root.contains(e.target)) gridWithUi = this; };
    document.addEventListener('focusin', this.onUiIn, true);
    this.onPageDown = (e) => { if (!e.target.closest?.('[data-grid-ui]') && !root.contains(e.target)) this.clickedAway = performance.now(); };
    document.addEventListener('pointerdown', this.onPageDown, true);
    this.onUiOut = (e) => {
      if (gridWithUi !== this || !e.target.closest?.('[data-grid-ui]') || e.relatedTarget) return;
      requestAnimationFrame(() => requestAnimationFrame(() => {
        const a = document.activeElement;
        if (root.isConnected && (!a || a === document.body) && performance.now() - (this.clickedAway ?? -1e9) > 400) root.focus({ preventScroll: true });
      }));
    };
    document.addEventListener('focusout', this.onUiOut, true);
  }

  emit(msg) { this.send?.(msg); }

  mods(e) { return (e.shiftKey ? 1 : 0) | (e.ctrlKey || e.metaKey ? 2 : 0) | (e.altKey ? 4 : 0); }

  key(e) {
    const t = e.target;
    const editor = t.closest?.('[data-slot=grid-editor]');
    const key = e.key, mods = this.mods(e);
    if (editor) {
      if (key === 'Enter' || key === 'Escape' || key === 'Tab') {
        e.preventDefault();
        e.stopPropagation();
        this.emit(`k,${mods},${key}`);
        this.refocus();
      }
      return;
    }
    if (t !== this.root && (t.closest?.('[data-grid-ui]') || t.closest?.('button,input,select,textarea,a'))) return;
    if (!handledKey(key, mods)) return;
    e.preventDefault();
    e.stopPropagation();
    this.emit(`k,${mods},${key}`);
    this.refocus();
  }

  /** After the editor or a menu goes away, the grid keeps the focus. */
  refocus() {
    queueMicrotask(() => {
      const a = document.activeElement;
      if (!a || a === document.body || (!this.root.contains(a) && !a.closest?.('[data-grid-ui]'))) this.root.focus({ preventScroll: true });
    });
  }

  where(target) {
    const cell = target.closest?.('[role=gridcell]');
    const rowEl = target.closest?.('[role=row]');
    const row = rowEl ? Number(rowEl.getAttribute('aria-rowindex')) - 2 : -1;
    const ci = cell ? Number(cell.getAttribute('aria-colindex')) - 1 - this.cfg.colOffset : -1;
    return { cell, rowEl, row, col: ci };
  }

  down(e) {
    const t = e.target;
    if (t.closest('[data-grid-ui]')) return;
    if (e.button !== 0 && e.button !== 2) return;
    const resize = t.closest('[data-resize]');
    const hcell = t.closest('[role=columnheader]');
    if (resize && hcell) { e.preventDefault(); this.resizeDrag(e, hcell); return; }
    if (hcell) {
      if (e.button !== 0) return;
      // Header extras (histograms, summary bars) are for looking at, not for sorting.
      if (t.closest('.bz-grid-hextra')) return;
      if (hcell.hasAttribute('data-check')) { this.emit('p,x,-1,-1,0'); return; }
      this.headerPress(e, hcell);
      return;
    }
    const { cell, rowEl, row, col } = this.where(t);
    if (!rowEl || row < 0) return;
    this.root.focus({ preventScroll: true });
    if (t.closest('[data-toggle]')) { e.preventDefault(); this.emit(`p,g,${row},0,0`); return; }
    if (!cell) return;
    if (cell.hasAttribute('data-check')) { e.preventDefault(); this.emit(`p,x,${row},-1,${this.mods(e)}`); return; }
    if (e.button === 2) return;
    e.preventDefault();
    if (e.pointerType === 'touch') {
      const x = e.clientX, y = e.clientY;
      const up = (u) => {
        vpOff();
        if (Math.abs(u.clientX - x) < 8 && Math.abs(u.clientY - y) < 8) this.emit(`p,d,${row},${col},${this.mods(u)}`);
      };
      const vpOff = () => { window.removeEventListener('pointerup', up); };
      window.addEventListener('pointerup', up, { once: true });
      return;
    }
    this.emit(`p,d,${row},${col},${this.mods(e)}`);
    if (e.shiftKey) return;
    this.rangeDrag(e, row, col);
  }

  rangeDrag(e, row, col) {
    let last = `${row},${col}`;
    let px = e.clientX, py = e.clientY;
    let raf = 0;
    const vp = this.viewport;
    const probe = () => {
      const el = document.elementFromPoint(px, py);
      if (!el) return;
      const { cell, row: r, col: c } = this.where(el);
      if (!cell || r < 0 || c < 0) return;
      const k = `${r},${c}`;
      if (k !== last) { last = k; this.emit(`d,${r},${c}`); }
    };
    const loop = () => {
      raf = 0;
      const rect = vp.getBoundingClientRect();
      const top = rect.top + this.headH, bottom = rect.top + vp.clientHeight;
      const left = rect.left + this.leftW, right = rect.left + vp.clientWidth - this.rightW;
      let dy = 0, dx = 0;
      if (py < top + 40) dy = -autoScrollSpeed(py - top);
      else if (py > bottom - 40) dy = autoScrollSpeed(bottom - py);
      if (px < left + 40 && vp.scrollLeft > 0) dx = -autoScrollSpeed(px - left);
      else if (px > right - 40) dx = autoScrollSpeed(right - px);
      if (dx || dy) {
        vp.scrollTop += dy;
        vp.scrollLeft += dx;
        this.update();
        // Probe inside the rows area so the cell under the edge counts.
        const save = [px, py];
        px = Math.min(Math.max(px, left + 2), right - 2);
        py = Math.min(Math.max(py, top + 2), bottom - 2);
        probe();
        [px, py] = save;
        raf = requestAnimationFrame(loop);
      }
    };
    const move = (m) => {
      px = m.clientX; py = m.clientY;
      probe();
      if (!raf) raf = requestAnimationFrame(loop);
    };
    const up = () => {
      window.removeEventListener('pointermove', move);
      window.removeEventListener('pointerup', up);
      window.removeEventListener('pointercancel', up);
      if (raf) cancelAnimationFrame(raf);
    };
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up);
    window.addEventListener('pointercancel', up);
  }

  headerIndex(hcell) { return Number(hcell.getAttribute('aria-colindex')) - 1 - this.cfg.colOffset; }

  headerPress(e, hcell) {
    const from = this.headerIndex(hcell);
    const x0 = e.clientX, y0 = e.clientY;
    const movable = hcell.classList.contains('is-movable') && e.pointerType !== 'touch';
    let dragging = false, marker = null, target = -1;
    const cells = () => [...this.head.querySelectorAll('[role=columnheader]:not([data-check])')]
      .map((el) => ({ el, i: this.headerIndex(el), r: el.getBoundingClientRect() }))
      .sort((a, b) => a.i - b.i);
    const move = (m) => {
      if (!dragging) {
        if (!movable || Math.abs(m.clientX - x0) < 6) return;
        dragging = true;
        hcell.setAttribute('data-dragging', '');
        marker = document.createElement('div');
        marker.className = 'bz-grid-drop';
        this.root.appendChild(marker);
      }
      const list = cells();
      if (!list.length) return;
      let best = list[list.length - 1].i + 1, bx = list[list.length - 1].r.right;
      for (const c of list) {
        if (m.clientX < c.r.left + c.r.width / 2) { best = c.i; bx = c.r.left; break; }
      }
      target = best;
      const root = this.root.getBoundingClientRect();
      marker.style.transform = `translateX(${bx - root.left - 1}px)`;
      marker.style.height = this.head.offsetHeight + 'px';
    };
    const up = (u) => {
      window.removeEventListener('pointermove', move);
      window.removeEventListener('pointerup', up);
      window.removeEventListener('pointercancel', up);
      hcell.removeAttribute('data-dragging');
      marker?.remove();
      this.root.focus({ preventScroll: true });
      if (u.type === 'pointercancel') return;
      if (!dragging) {
        if (Math.abs(u.clientX - x0) < 6 && Math.abs(u.clientY - y0) < 6) this.emit(`p,h,-1,${from},${this.mods(u)}`);
        return;
      }
      if (target < 0) return;
      const to = target > from ? target - 1 : target;
      if (to !== from) this.emit(`m,${from},${to}`);
    };
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up);
    window.addEventListener('pointercancel', up);
  }

  resizeDrag(e, hcell) {
    const col = this.headerIndex(hcell);
    const startW = hcell.getBoundingClientRect().width;
    const startStyle = hcell.style.width;
    const x0 = e.clientX;
    const guide = document.createElement('div');
    guide.className = 'bz-grid-guide';
    this.root.appendChild(guide);
    let w = startW;
    const place = () => {
      const r = hcell.getBoundingClientRect(), root = this.root.getBoundingClientRect();
      guide.style.transform = `translateX(${r.left + w - root.left - 1}px)`;
    };
    place();
    this.root.setAttribute('data-resizing', '');
    const move = (m) => {
      w = Math.max(40, Math.min(1200, startW + (m.clientX - x0)));
      hcell.style.width = w + 'px';
      place();
    };
    const up = (u) => {
      window.removeEventListener('pointermove', move);
      window.removeEventListener('pointerup', up);
      window.removeEventListener('pointercancel', up);
      guide.remove();
      this.root.removeAttribute('data-resizing');
      hcell.style.width = startStyle;
      if (u.type !== 'pointercancel' && Math.abs(w - startW) >= 1) this.emit(`r,${col},${Math.round(w)}`);
    };
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up);
    window.addEventListener('pointercancel', up);
  }

  dbl(e) {
    const t = e.target;
    if (t.closest('[data-grid-ui]')) return;
    const hcell = t.closest('[role=columnheader]');
    if (hcell && t.closest('[data-resize]')) { this.emit(`p,a,-1,${this.headerIndex(hcell)},0`); return; }
    const { cell, row, col } = this.where(t);
    if (!cell || row < 0 || col < 0 || cell.hasAttribute('data-check')) return;
    this.emit(`p,c,${row},${col},${this.mods(e)}`);
  }

  context(e) {
    const t = e.target;
    if (t.closest('[data-grid-ui]')) return;
    const { cell, row, col } = this.where(t);
    if (!cell || row < 0 || col < 0) return;
    e.preventDefault();
    const r = this.root.getBoundingClientRect();
    this.emit(`p,m,${row},${col},${this.mods(e)},${Math.round(e.clientX - r.left)},${Math.round(e.clientY - r.top)}`);
  }

  // ---- frame statistics while scrolling ----

  tick() {
    const f = this.frames;
    f.idle = performance.now();
    if (f.on) return;
    f.on = true;
    f.count = 0; f.sum = 0; f.last = performance.now(); f.since = f.last;
    const frame = (now) => {
      f.count++;
      f.sum += now - f.last;
      f.last = now;
      if (now - f.since >= 500 && f.count > 0) {
        this.emit(`s,${(f.count * 1000 / (now - f.since)).toFixed(1)},${(f.sum / f.count).toFixed(2)}`);
        f.count = 0; f.sum = 0; f.since = now;
      }
      if (now - f.idle > 400) { f.on = false; return; }
      requestAnimationFrame(frame);
    };
    requestAnimationFrame(frame);
  }

  // ---- clipboard, downloads, autosize ----

  copy(text) {
    const fallback = () => {
      const ta = document.createElement('textarea');
      ta.value = text;
      ta.setAttribute('readonly', '');
      ta.style.position = 'fixed';
      ta.style.opacity = '0';
      document.body.appendChild(ta);
      ta.select();
      try { document.execCommand('copy'); } catch { /* nothing to do */ }
      ta.remove();
      this.root.focus({ preventScroll: true });
    };
    if (navigator.clipboard?.writeText) navigator.clipboard.writeText(text).catch(fallback);
    else fallback();
    globalThis.bzGrid.lastCopied = text;
  }

  downloadBegin(name, mime) { this.download = { name, mime, parts: [] }; }
  downloadChunk(text) { this.download?.parts.push(text); }
  downloadEnd() {
    const d = this.download;
    this.download = null;
    if (!d) return;
    const blob = new Blob(['﻿', ...d.parts], { type: d.mime });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = d.name;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
    globalThis.bzGrid.lastDownload = { name: d.name, size: blob.size };
  }

  measureColumn(col) {
    const index = col + 1 + this.cfg.colOffset;
    const els = this.root.querySelectorAll(`[aria-colindex="${index}"]`);
    const ctx = (measureCtx ??= document.createElement('canvas').getContext('2d'));
    let max = 0;
    for (const el of els) {
      const header = el.getAttribute('role') === 'columnheader';
      const text = header ? el.querySelector('.bz-grid-htitle')?.textContent ?? '' : el.textContent ?? '';
      const style = getComputedStyle(header ? el.querySelector('.bz-grid-htitle') ?? el : el.querySelector('.bz-grid-v') ?? el);
      ctx.font = `${style.fontWeight} ${style.fontSize} ${style.fontFamily}`;
      const w = ctx.measureText(text).width + (header ? 64 : 26);
      if (w > max) max = w;
    }
    if (max > 0) this.emit(`a,${col},${Math.ceil(max)}`);
  }

  destroy() {
    const vp = this.viewport;
    vp.removeEventListener('scroll', this.onScroll);
    vp.removeEventListener('pointerdown', this.onDown);
    vp.removeEventListener('dblclick', this.onDbl);
    vp.removeEventListener('contextmenu', this.onMenu);
    this.root.removeEventListener('keydown', this.onKey);
    document.removeEventListener('focusin', this.onUiIn, true);
    document.removeEventListener('pointerdown', this.onPageDown, true);
    document.removeEventListener('focusout', this.onUiOut, true);
    if (gridWithUi === this) gridWithUi = null;
    this.resizeObserver.disconnect();
    this.themeObserver.disconnect();
  }
}

let measureCtx = null;
/** The grid whose header, menu or editor had the focus last (menus are portaled outside its root). */
let gridWithUi = null;

const NAV = new Set(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End', 'PageUp', 'PageDown',
  'Enter', 'F2', 'Delete', 'Backspace', 'Escape', ' ', 'ContextMenu']);

/** Keys the grid takes (and the browser's default is prevented for). */
export function handledKey(key, mods) {
  if (NAV.has(key)) return true;
  const ctrl = (mods & 2) !== 0, alt = (mods & 4) !== 0;
  if (ctrl && !alt) return 'aAcCzZyY'.includes(key) && key.length === 1;
  return !ctrl && !alt && key.length === 1;
}

// ---- exports for GridJs.cs ------------------------------------------------------------------------

export function create(root, viewport) {
  const id = nextId++;
  surfaces.set(id, new Surface(id, root, viewport));
  return id;
}

export function listen(id, fn) {
  const s = surfaces.get(id);
  if (s) { s.send = fn; s.measure(); s.update(); }
  return { dispose() { if (s) s.send = null; } };
}

const at = (id) => surfaces.get(id);
export function configure(id, json) { at(id)?.configure(json); }
export function setRows(id, count, rowHeight) { at(id)?.setRows(count, rowHeight); }
export function setColumns(id, widths, left, right) { at(id)?.setColumns(widths, left, right); }
export function setOrigin(id, rowStart, colStart) { at(id)?.setOrigin(rowStart, colStart); }
export function scrollTo(id, row, col) { at(id)?.scrollTo(row, col); }
export function flipBefore(id) { at(id)?.flipBefore(); }
export function flipAfter(id, ms) { at(id)?.flipAfter(ms); }
export function copy(id, text) { at(id)?.copy(text); }
export function downloadBegin(id, name, mime) { at(id)?.downloadBegin(name, mime); }
export function downloadChunk(id, text) { at(id)?.downloadChunk(text); }
export function downloadEnd(id) { at(id)?.downloadEnd(); }
export function focus(id) { at(id)?.root.focus({ preventScroll: true }); }
export function measure(id, col) { at(id)?.measureColumn(col); }
export function destroy(id) { at(id)?.destroy(); surfaces.delete(id); }
