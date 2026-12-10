// BlaizioNw.Scheduler.Assistant's browser half: the Ask shortcut (Ctrl+/ or ⌘/), the panel's resize handle (a pointer drag
// or the arrow keys, its width kept in localStorage), and scrolling an answer into view.

const bound = new Map();

/** Calls send("toggle") on Ctrl+/ (⌘/ on a Mac) anywhere on the page, until unbind(key). */
export function bind(key, send) {
  unbind(key);
  const onKey = (e) => {
    if ((e.ctrlKey || e.metaKey) && !e.altKey && (e.key === '/' || e.code === 'Slash')) {
      e.preventDefault();
      e.stopPropagation();
      send('toggle');
    }
  };
  window.addEventListener('keydown', onKey, true);
  bound.set(key, () => window.removeEventListener('keydown', onKey, true));
}

export function unbind(key) {
  bound.get(key)?.();
  bound.delete(key);
}

const clamp = (w, min, max) => Math.round(Math.max(min, Math.min(max, w, window.innerWidth * 0.6)));

/** The width kept for the panel, or 0. */
export function storedWidth(storageKey) {
  try {
    const v = Number(localStorage.getItem(storageKey));
    return Number.isFinite(v) && v > 0 ? v : 0;
  } catch {
    return 0;
  }
}

/**
 * The handle on the panel's inner edge: a drag (mouse, pen or finger) or the arrow keys (16 px; Shift 64 px) set the panel's
 * width between min and max; the width is kept under storageKey and sent as "width:NNN" when the drag ends.
 */
export function resizer(marker, storageKey, min, max, send) {
  const handle = marker.closest('[data-scheduler=ask-resize]');
  const panel = handle?.closest('[data-scheduler=assistant-panel]');
  if (!handle || !panel || handle.__bzResize) return;
  handle.__bzResize = true;
  const rtl = () => getComputedStyle(panel).direction === 'rtl';
  const set = (w, save) => {
    const width = clamp(w, min, max);
    panel.style.setProperty('--bz-assist-w', width + 'px');
    handle.setAttribute('aria-valuenow', String(width));
    if (save) {
      try { localStorage.setItem(storageKey, String(width)); } catch { /* private mode */ }
      send('width:' + width);
    }
  };
  handle.addEventListener('pointerdown', (e) => {
    if (e.button !== 0) return;
    e.preventDefault();
    const start = e.clientX, from = panel.getBoundingClientRect().width;
    handle.setPointerCapture(e.pointerId);
    handle.dataset.dragging = 'true';
    const move = (m) => set(from + (rtl() ? m.clientX - start : start - m.clientX), false);
    const up = () => {
      handle.removeEventListener('pointermove', move);
      handle.removeEventListener('pointerup', up);
      handle.removeEventListener('pointercancel', up);
      delete handle.dataset.dragging;
      set(panel.getBoundingClientRect().width, true);
    };
    handle.addEventListener('pointermove', move);
    handle.addEventListener('pointerup', up);
    handle.addEventListener('pointercancel', up);
  });
  handle.addEventListener('keydown', (e) => {
    if (e.key !== 'ArrowLeft' && e.key !== 'ArrowRight') return;
    e.preventDefault();
    const step = e.shiftKey ? 64 : 16;
    const wider = (e.key === 'ArrowLeft') !== rtl();
    set(panel.getBoundingClientRect().width + (wider ? step : -step), true);
  });
}

/** Scrolls the element into view inside its scroller (the newest answer), without moving the page. */
export function reveal(element) {
  try {
    element.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
  } catch {
    /* gone */
  }
}
