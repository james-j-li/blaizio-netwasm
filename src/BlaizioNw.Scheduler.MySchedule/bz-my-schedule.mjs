// BzMySchedule's browser side: pull to refresh on the open page (a drag down from its top, by touch), the room the
// on-screen keyboard leaves (--bz-my-room, from visualViewport) for the sheets, a calendar file download, and the focus.
const shells = new Map();

export function attach(marker, key, send) {
  const root = marker.closest('.bz-my');
  if (!root) return;
  detach(key);
  const pull = root.querySelector('.bz-my-pull');
  let y0 = -1, dy = 0, page = null;
  const scroller = (t) => {
    for (let e = t; e && e !== root; e = e.parentElement) {
      if (e.scrollHeight > e.clientHeight + 1 && /(auto|scroll)/.test(getComputedStyle(e).overflowY)) return e;
    }
    return null;
  };
  const start = (e) => {
    if (e.touches.length !== 1 || e.target.closest('.bz-my-sheet, .bz-my-nav, .bz-my-bar, input, textarea, select')) { y0 = -1; return; }
    page = scroller(e.target);
    y0 = page && page.scrollTop > 0 ? -1 : e.touches[0].clientY;
    dy = 0;
  };
  const move = (e) => {
    if (y0 < 0) return;
    dy = e.touches[0].clientY - y0;
    if (dy <= 0) { root.style.removeProperty('--bz-my-pull'); return; }
    root.style.setProperty('--bz-my-pull', Math.min(dy, 120) + 'px');
    root.toggleAttribute('data-pulling', dy > 8);
    root.toggleAttribute('data-pull-ready', dy >= 72);
  };
  const end = () => {
    if (y0 >= 0 && dy >= 72) send('refresh');
    y0 = -1; dy = 0;
    root.style.removeProperty('--bz-my-pull');
    root.removeAttribute('data-pulling');
    root.removeAttribute('data-pull-ready');
  };
  root.addEventListener('touchstart', start, { passive: true });
  root.addEventListener('touchmove', move, { passive: true });
  root.addEventListener('touchend', end, { passive: true });
  root.addEventListener('touchcancel', end, { passive: true });
  // The keyboard: the part of the shell above it.
  const vv = window.visualViewport;
  const room = () => {
    const r = root.getBoundingClientRect();
    const bottom = vv ? vv.offsetTop + vv.height : innerHeight;
    root.style.setProperty('--bz-my-room', Math.max(160, Math.min(r.bottom, bottom) - Math.max(r.top, vv ? vv.offsetTop : 0)) + 'px');
    // The keyboard came up (or went) with a field focused in a sheet: keep that field in sight.
    const f = document.activeElement;
    if (f && root.contains(f) && f.closest('.bz-my-sheet') && f.matches('input, textarea, select'))
      requestAnimationFrame(() => f.scrollIntoView({ block: 'nearest' }));
  };
  room();
  vv?.addEventListener('resize', room);
  vv?.addEventListener('scroll', room);
  addEventListener('resize', room);
  // A field focused in a sheet stays in sight above the keyboard.
  const focus = (e) => {
    if (!e.target.closest?.('.bz-my-sheet') || !e.target.matches('input, textarea, select')) return;
    requestAnimationFrame(() => requestAnimationFrame(() => { room(); e.target.scrollIntoView({ block: 'nearest' }); }));
  };
  root.addEventListener('focusin', focus);
  shells.set(key, () => {
    root.removeEventListener('touchstart', start);
    root.removeEventListener('touchmove', move);
    root.removeEventListener('touchend', end);
    root.removeEventListener('touchcancel', end);
    root.removeEventListener('focusin', focus);
    vv?.removeEventListener('resize', room);
    vv?.removeEventListener('scroll', room);
    removeEventListener('resize', room);
  });
}

export function detach(key) {
  shells.get(key)?.();
  shells.delete(key);
}

export function download(name, type, text) {
  const url = URL.createObjectURL(new Blob([text], { type }));
  const a = document.createElement('a');
  a.href = url;
  a.download = name;
  a.style.display = 'none';
  document.body.append(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

// The first match inside the shell (after the next frame, once it is drawn) takes the focus.
export function focusIn(marker, selector) {
  const root = marker.closest('.bz-my');
  requestAnimationFrame(() => requestAnimationFrame(() => root?.querySelector(selector)?.focus({ preventScroll: false })));
}
