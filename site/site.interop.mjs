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
