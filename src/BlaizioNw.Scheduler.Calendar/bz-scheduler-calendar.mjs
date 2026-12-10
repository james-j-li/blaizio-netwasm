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
  // A finger's second tap on the selected event asks for the editor, as on the timeline (a mouse double-clicks).
  let tap = null;
  root.addEventListener('pointerdown', (e) => {
    const ev = e.pointerType === 'mouse' ? null : e.target.closest?.('.cal-ev.selected');
    tap = ev && !e.target.closest('.cal-edge') ? { id: +ev.dataset.id, x: e.clientX, y: e.clientY, at: e.timeStamp } : null;
  }, true);
  root.addEventListener('pointercancel', () => { tap = null; }, true);
  root.addEventListener('pointerup', (e) => {
    const t = tap;
    tap = null;
    if (!t || e.pointerType === 'mouse' || e.timeStamp - t.at > 400 || Math.hypot(e.clientX - t.x, e.clientY - t.y) > 10) return;
    if (+e.target.closest?.('.cal-ev')?.dataset.id !== t.id) return;
    // After the calendar's own answer to the tap (which selects the event again).
    requestAnimationFrame(() => { root.__bzCalEdit = t.id; root.dispatchEvent(new CustomEvent('bz-cal-edit')); });
  });
}

/** The event a finger tapped again, once (or -1). */
export function takeEdit(root) {
  const id = root.__bzCalEdit ?? -1;
  root.__bzCalEdit = -1;
  return id;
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
