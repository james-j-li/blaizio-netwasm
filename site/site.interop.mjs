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
