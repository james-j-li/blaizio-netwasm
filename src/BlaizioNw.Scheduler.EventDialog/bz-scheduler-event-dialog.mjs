// The full event editor (BlaizioNw.Scheduler.EventDialog, EventDialogJs.cs): what it needs of the browser. Its keys
// (Ctrl or Cmd+Enter saves, Escape asks to close), the focus given back to where it was when it closes, and on a phone the
// height of what the on-screen keyboard leaves, so that its header and Save bar stay on screen and the field typed in is
// scrolled into the room left.

const opened = new WeakMap();

/** Follows the dialog's root from when it opens. */
export function attach(root, save, escape) {
  const before = document.activeElement;
  const vv = window.visualViewport;
  const fit = () => {
    if (!vv) return;
    root.style.setProperty('--bz-ed-vh', Math.round(vv.height) + 'px');
    root.style.setProperty('--bz-ed-top', Math.round(vv.offsetTop) + 'px');
    const f = document.activeElement;
    if (f && root.contains(f) && f.matches('input, textarea, [contenteditable=true]')) {
      requestAnimationFrame(() => f.scrollIntoView({ block: 'nearest', inline: 'nearest' }));
    }
  };
  const resize = () => fit();
  vv?.addEventListener('resize', resize);
  vv?.addEventListener('scroll', resize);
  window.addEventListener('resize', resize);
  fit();
  const keys = (e) => {
    if (e.key === 'Enter' && (e.ctrlKey || e.metaKey) && !e.altKey) {
      e.preventDefault();
      e.stopPropagation();
      save();
      return;
    }
    if (e.key !== 'Escape' || e.defaultPrevented) return;
    // A list, a calendar or a menu open from a field closes first.
    const t = e.target;
    if (t?.closest?.('[aria-expanded=true]') || t?.getAttribute?.('aria-expanded') === 'true') return;
    if (document.querySelector('[data-slot=select-content][data-open], [data-slot=combobox-content][data-open], [data-slot=popover-content][data-open]')) return;
    e.preventDefault();
    e.stopPropagation();
    escape();
  };
  root.addEventListener('keydown', keys, true);
  // The focused field stays in view as the body scrolls under a keyboard.
  const focusin = () => fit();
  root.addEventListener('focusin', focusin);
  opened.set(root, () => {
    vv?.removeEventListener('resize', resize);
    vv?.removeEventListener('scroll', resize);
    window.removeEventListener('resize', resize);
    root.removeEventListener('keydown', keys, true);
    root.removeEventListener('focusin', focusin);
    return before;
  });
}

/** Stops following; gives the focus back to what had it when the dialog opened (when it is still on the page). */
export function detach(root, restore) {
  const stop = opened.get(root);
  if (!stop) return;
  opened.delete(root);
  const before = stop();
  if (restore && before && before.isConnected && typeof before.focus === 'function') {
    setTimeout(() => { if (before.isConnected) before.focus({ preventScroll: true }); }, 30);
  }
}

/** Focuses the field named `name` (data-ed-field) inside root, scrolling it into view. */
export function focusField(root, name) {
  const host = root.querySelector(`[data-ed-field="${name}"]`);
  const target = host?.matches('input, textarea, button, [tabindex]') ? host : host?.querySelector('input, textarea, [contenteditable=true], button, [role=switch], [role=combobox], [tabindex="0"]');
  if (!target) return false;
  target.scrollIntoView({ block: 'center', inline: 'nearest' });
  target.focus({ preventScroll: true });
  return true;
}

/** Moves the focus to the first control of the section shown (after a section was chosen). */
export function focusSection(root) {
  const panel = root.querySelector('[data-ed-panel]');
  panel?.scrollTo?.({ top: 0 });
}

/** Focuses the first element inside root matching `selector`. */
export function focusSelector(root, selector) {
  const el = root.querySelector(selector);
  el?.focus?.({ preventScroll: false });
}
