// [JSImport] module "site.interop" (see SiteJs.cs). Plain values in, plain values out.

// Promise<string> -> Task<string>. Paths are relative to <base href>, so the site works under a sub-path.
export async function fetchText(path) {
  const response = await fetch(new URL(path, document.baseURI));
  if (!response.ok) throw new Error(`${response.status} ${response.statusText}`);
  return await response.text();
}

export function setTitle(title) {
  document.title = title;
}

// For bench/plot.mjs: a mark on the page's performance timeline.
export function mark(name) {
  performance.mark(name);
}

// A query-string parameter of the current URL, or "" (for /grid/bench/{n}?cols=100).
export function query(name) {
  return new URLSearchParams(location.search).get(name) ?? '';
}

// For bench/grid.mjs: globalThis.bzBench.filter(json) hands the harness's filter specs to the page's C#.
export function benchHooks(fn) {
  globalThis.bzBench = { filter: (json) => fn(json) };
  return { dispose() { delete globalThis.bzBench; } };
}

// After the next frame, focuses the first element matching the selector (a scheduler demo's popup).
export function focusSoon(selector) {
  requestAnimationFrame(() => document.querySelector(selector)?.focus());
}

// After the next frame, scrolls a scrolling box so that the element in it matching itemSelector is in
// its middle when it is out of view (the current demo in the scheduler demos' rail), without
// scrolling the page.
export function centerInBox(boxSelector, itemSelector) {
  requestAnimationFrame(() => {
    const box = document.querySelector(boxSelector), item = box?.querySelector(itemSelector);
    if (!box || !item) return;
    const b = box.getBoundingClientRect(), r = item.getBoundingClientRect();
    if (r.top >= b.top && r.bottom <= b.bottom) return;   // already in view
    box.scrollTop += r.top - b.top - (b.height - r.height) / 2;
  });
}
