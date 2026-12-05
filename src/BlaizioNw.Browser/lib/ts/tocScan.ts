// BlaizioNw addition (not in upstream Blaizio): the bridge (IBzScripts) has no return values, so
// toc.ts's `scan` result reaches C# through a callback instead. Same scan, unchanged:
//   OnHeadings(headings)   the headings under the content, each with an id
import { invokeDotNet } from './core';
import type { DotNetObjectReference } from './core';
import { scan } from './toc';

/** Scans now, and again on `rescan()`; reports each result to `ref.OnHeadings`. */
export function createScan(ref: DotNetObjectReference, contentSelector: string, headingSelector: string) {
  const run = (): void => void invokeDotNet(ref, 'OnHeadings', scan(contentSelector, headingSelector));
  run();
  return { rescan: run, dispose(): void {} };
}
