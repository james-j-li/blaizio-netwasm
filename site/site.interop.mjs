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
  // No location while prerendering in Node: the page renders its defaults, and the browser reads the query when it hydrates.
  return typeof location === 'undefined' ? '' : new URLSearchParams(location.search).get(name) ?? '';
}

// A search result that opens another site (Pawtrace's live demos): a click on the result's own link has
// opened it in a new tab already (the link's default action), so true and nothing more; Enter (a click
// on the option itself, from the command list) has not, so a new tab here, still in that user gesture.
export function openExternal(url) {
  const target = globalThis.event?.target;
  if (target instanceof Element && target.closest('a[href]')) return true;
  window.open(url, '_blank', 'noopener');
  return false;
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

// Scheduler demos (0.7.0 part 2): a demo's file picker (DemoFile) and download (DemoDownload). pickFile is
// the same as src/BlaizioNw.Scheduler.Data/bz-scheduler-data.mjs (tests/js/pick-file.test.mjs checks it).
export function pickFile(accept, done) {
  const input = document.createElement("input");
  input.type = "file";
  input.accept = accept;
  input.hidden = true;
  // The input leaves <body> when the picker closes, picked or not: on change, on cancel (every
  // current browser), or, where there is no cancel event, a while after the page gets focus back
  // with nothing picked. A change after that still delivers the file: the listener is on the input.
  let timer = 0;
  const remove = () => {
    clearTimeout(timer);
    window.removeEventListener("focus", onFocus);
    input.remove();
  };
  const onFocus = () => {
    timer = setTimeout(() => { if (!input.files?.length) remove(); }, 3000);
  };
  input.addEventListener("change", () => {
    const file = input.files?.[0];
    remove();
    if (file) file.text().then((text) => done(file.name, text), () => {});
  });
  input.addEventListener("cancel", remove);
  window.addEventListener("focus", onFocus, { once: true });
  document.body.append(input);
  input.click();
}

export function download(fileName, mediaType, text) {
  const url = URL.createObjectURL(new Blob([text], { type: mediaType }));
  const a = document.createElement("a");
  a.href = url;
  a.download = fileName;
  a.hidden = true;
  document.body.append(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

// The page's path, in the browser or while the publish prerenders it.
export function pathName() {
  return globalThis.__nwuiPrerenderHost?.currentPath?.() ?? globalThis.location?.pathname ?? "/";
}
