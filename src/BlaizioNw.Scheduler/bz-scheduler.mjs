// The scheduler chrome's few browser needs (BlaizioNw.Scheduler, SchedulerJs.cs): a bottom sheet that stays above
// the on-screen keyboard (visualViewport) and closes on the Back gesture.

// The sheets on screen, last opened last: Back closes the top one.
const open = [];
// Whether the history has an entry of ours on top (pushed when the first sheet opened). The entry carries this page's
// own token, so an entry another page (or an earlier load of this one) left behind is never taken for ours.
let entry = false;
const token = Math.random().toString(36).slice(2);
const ours = () => history.state?.bzSheet === token;
let leaving = 0;

/**
 * How much of the bottom of the layout viewport (innerHeight) the visual viewport leaves out (the on-screen keyboard,
 * mostly): the sheet's bottom offset, and the room it has above that, in whole pixels.
 */
export function keyboardRoom(innerHeight, viewportHeight, viewportTop) {
  return { below: Math.max(0, Math.round(innerHeight - viewportHeight - viewportTop)), room: Math.max(0, Math.round(viewportHeight)) };
}

/** Starts following the keyboard for the sheet around marker, and makes Back close it (onBack). */
export function sheetAttach(marker, onBack) {
  const sheet = marker.closest('[data-slot=drawer-content]');
  if (!sheet) return;
  const vv = window.visualViewport;
  // What covers the bottom of the layout viewport (the keyboard, mostly): the sheet sits above it and fits in what is left.
  const fit = () => {
    if (!vv) return;
    const { below, room } = keyboardRoom(window.innerHeight, vv.height, vv.offsetTop);
    sheet.style.setProperty('--bz-sheet-keyboard', below + 'px');
    sheet.style.setProperty('--bz-sheet-room', room + 'px');
  };
  fit();
  vv?.addEventListener('resize', fit);
  vv?.addEventListener('scroll', fit);
  const item = { marker, onBack, stop: () => { vv?.removeEventListener('resize', fit); vv?.removeEventListener('scroll', fit); } };
  open.push(item);
  clearTimeout(leaving);
  if (!entry || !ours()) {
    try {
      history.pushState(Object.assign({}, history.state, { bzSheet: token }), '');
      entry = true;
    } catch {
      entry = false;
    }
  }
}

/** Stops following for the sheet around marker (it closed); once no sheet is left, takes its history entry back. */
export function sheetDetach(marker) {
  const i = open.findIndex((s) => s.marker === marker);
  if (i < 0) return;
  open[i].stop();
  open.splice(i, 1);
  // Later: a sheet that opens right after (a menu item that opens the editor) keeps the entry.
  clearTimeout(leaving);
  leaving = setTimeout(() => {
    if (open.length === 0 && entry && ours()) {
      entry = false;
      history.back();
    }
  }, 400);
}

/** Scrolls the page so that element's top sits inset pixels below the top of the screen (under a sticky header). */
export function revealTop(element, inset) {
  const top = element.getBoundingClientRect().top - inset;
  if (Math.abs(top) > 1) window.scrollBy({ top, behavior: 'instant' });
}

/** Scrolls the timeline's scroll box back to its top: its rows from the first, the time where it is. */
export function scrollRowsTop(element) {
  if (element.scrollTop) element.scrollTop = 0;
}

globalThis.addEventListener?.('popstate', () => {
  if (!entry || ours()) return;
  entry = false;
  const top = open.at(-1);
  if (top) top.onBack();
});
