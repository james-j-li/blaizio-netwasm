// The scheduler chrome's calendar (BlaizioNw.Scheduler.Calendar, CalendarChromeJs.cs): what it needs of the browser
// around the scheduler's own calendar.

/**
 * Follows a calendar's wrapper: the keys the calendar handles itself (Ctrl+Z, Y, C, X, V, A in its grid) go no further,
 * so that a timeline elsewhere on the page (which listens on the window) does not act on them a second time; and where
 * the pointer last let go, for the quick form beside a drawn range.
 */
export function attach(root) {
  root.__bzCalPointer = null;
  root.addEventListener('keydown', (e) => {
    if ((e.ctrlKey || e.metaKey) && !e.altKey && /^[zyxcva]$/i.test(e.key) && e.target.closest?.('.cal-grid, .cal-month')) e.stopPropagation();
  });
  root.addEventListener('pointerup', (e) => { root.__bzCalPointer = [e.clientX, e.clientY]; }, true);
}

/** "left,top,width,height" of where the pointer last let go inside root (or root's middle). */
export function anchor(root) {
  const p = root.__bzCalPointer;
  if (p) return `${Math.round(p[0])},${Math.round(p[1])},1,1`;
  const r = root.getBoundingClientRect();
  return `${Math.round(r.left + r.width / 2)},${Math.round(r.top + r.height / 3)},1,1`;
}

/** Puts the focus on the calendar's grid or month (without scrolling the page). */
export function focus(root) {
  const target = root.querySelector('.cal-grid, .cal-month') ?? root;
  target.focus({ preventScroll: true });
}
