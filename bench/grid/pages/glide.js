// Glide Data Grid (React 18, drawn on a canvas). The library draws and scrolls; sorting and filtering
// are not part of it, so this page does them on the data, as an application would, on a header click
// (onHeaderClicked) and through filter(). Bundled by build.mjs into dist/glide.js (and dist/glide.css).
import React from 'react';
import { createRoot } from 'react-dom/client';
import { DataEditor, GridCellKind } from '@glideapps/glide-data-grid';
import '@glideapps/glide-data-grid/dist/index.css';
import { data, adapter, ROW, COL } from './common.js';

const { rows, columns } = data();
const gridColumns = columns.map(([id, title]) => ({ id, title, width: COL }));
const fields = columns.map(([f]) => f);
const all = Int32Array.from(rows, (_, i) => i);
let view = all, drawn = all, sortField = null, specs = [], visible = { y: 0, height: 0 };
let rerender = () => {};

function applyView() {
  let idx = all;
  if (sortField) {
    const f = sortField;
    idx = Int32Array.from(all).sort((a, b) => { const x = rows[a][f], y = rows[b][f]; return x < y ? -1 : x > y ? 1 : a - b; });
  }
  for (const s of specs) {
    const v = s.op === 'contains' ? String(s.value).toLowerCase() : Number(s.value);
    idx = idx.filter(s.op === 'contains' ? (i) => String(rows[i][s.field]).toLowerCase().includes(v) : (i) => rows[i][s.field] > v);
  }
  view = idx;
  rerender();
}

// Glide asks for cells while it draws, so `drawn` is the order the canvas shows.
const getCellContent = ([col, row]) => {
  drawn = view;
  const v = rows[view[row]]?.[fields[col]];
  const text = v == null ? '' : String(v);
  return { kind: GridCellKind.Text, data: text, displayData: text, allowOverlay: false };
};

function App() {
  const [, setTick] = React.useState(0);
  rerender = () => setTick((t) => t + 1);
  return React.createElement(DataEditor, {
    columns: gridColumns, rows: view.length, getCellContent, width: 1200, height: 600, rowHeight: ROW, headerHeight: ROW,
    rowMarkers: 'none', smoothScrollX: true, smoothScrollY: true,
    onHeaderClicked: (col) => { sortField = fields[col]; applyView(); },
    onVisibleRegionChanged: (r) => { visible = r; },
  });
}

createRoot(document.getElementById('grid')).render(React.createElement(App));
const scroller = () => document.querySelector('#grid .dvn-scroller');
const canvas = () => document.querySelector('#grid canvas[data-testid="data-grid-canvas"]') ?? document.querySelector('#grid canvas');
adapter({
  has: () => !!canvas() && visible.height > 0,
  scroller,
  sortClick: (field) => {
    // A pointer press and release over the header, on whatever is there (Glide's scroller lies over
    // the canvas and hit-tests the position).
    const r = canvas().getBoundingClientRect();
    const x = r.left + fields.indexOf(field) * COL + 30 - scroller().scrollLeft, y = r.top + ROW / 2;
    const el = document.elementFromPoint(x, y);
    const o = { bubbles: true, cancelable: true, composed: true, clientX: x, clientY: y, button: 0, buttons: 1, pointerId: 1, isPrimary: true, pointerType: 'mouse', view: window };
    el.dispatchEvent(new PointerEvent('pointerdown', o));
    el.dispatchEvent(new MouseEvent('mousedown', o));
    el.dispatchEvent(new PointerEvent('pointerup', { ...o, buttons: 0 }));
    el.dispatchEvent(new MouseEvent('mouseup', { ...o, buttons: 0 }));
    el.dispatchEvent(new MouseEvent('click', { ...o, buttons: 0 }));
  },
  filter: (s) => { specs = s; applyView(); },
  // Canvas: the ids of the rows Glide reports as visible, in the order it last drew.
  visibleIds: () => Array.from(drawn.subarray(visible.y, visible.y + visible.height), (i) => rows[i].id),
  rowCount: () => drawn.length,
});
