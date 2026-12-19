// /scheduler on a phone, by touch (tests/e2e/scheduler.mjs runs these, once per phone in PHONES). Not a check
// itself: CI runs tests/e2e/*.mjs only. Every gesture is real touch (CDP Input.dispatchTouchEvent, lib/phone.mjs);
// every wait is for a state, never for a time.
import { touchOn, devices, still, sideways, inView } from './phone.mjs';

/**
 * The phone checks for one device. `t` gives the harness: { browser, base, step, check, fail, watch, shot, since, errors }.
 */
export async function phoneChecks(device, h) {
  const { browser, base, step, check, watch, shot } = h;
  const tag = device.replace(/\s+/g, '-').toLowerCase();
  const context = await browser.newContext({ ...devices[device], reducedMotion: 'reduce' });
  const p = await context.newPage();
  watch(p);
  const t = await touchOn(context, p);

  const open = async (query = '?group=0') => {
    // A sheet closed by the step before gives its history entry back 400 ms later (history.back()),
    // which would cancel this navigation (net::ERR_ABORTED): let that happen first.
    await p.waitForFunction(() => !history.state?.bzSheet, null, { timeout: 2000 }).catch(() => {});
    await p.goto(base + '/scheduler' + query);
    await p.waitForSelector('#scheduler-demo .bar');
    await p.waitForSelector('[data-slot=scheduler-toolbar] [data-scheduler=more]');
    await settled();
  };
  // The timeline at rest: its scroll stopped and no bar gliding.
  const settled = () => p.waitForFunction(() => {
    const v = document.querySelector('#scheduler-demo .tl-viewport');
    const at = v.scrollLeft + ':' + v.scrollTop, was = window.__tlAt;
    window.__tlAt = at;
    window.__tlStill = at === was ? (window.__tlStill ?? 0) + 1 : 0;
    return window.__tlStill >= 3 && !v.getAnimations({ subtree: true }).some((a) => a.playState === 'running' && a.effect?.target?.classList?.contains('bar'));
  }, null, { polling: 100 });
  // The timeline in the middle of the screen, then the middle of the on-screen part of a bar (right of the names,
  // under the header, clear of the bottom where a sheet or the selection bar would sit).
  const someBar = async (skip = []) => {
    await p.$eval('#scheduler-demo .tl-viewport', (v) => v.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await settled();
    return p.evaluate((skip) => {
      const v = document.querySelector('#scheduler-demo .tl-viewport');
      const vr = v.getBoundingClientRect();
      const lo = v.querySelector('.tl-labels').getBoundingClientRect().right + 4, hi = Math.min(vr.right, innerWidth) - 4;
      // Not the legend's locked one: nothing can be done to it from the timeline.
      for (const b of v.querySelectorAll('.bar:not(.milestone):not(.locked)')) {
        if (skip.includes(b.dataset.id)) continue;
        const r = b.getBoundingClientRect();
        const l = Math.max(r.left, lo), rr = Math.min(r.right, hi);
        if (rr - l >= 40 && r.top > vr.top + 60 && r.bottom < Math.min(innerHeight - 100, vr.bottom) - 10) return { id: b.dataset.id, x: Math.round((l + rr) / 2), y: Math.round(r.top + r.height / 2) };
      }
      return null;
    }, skip);
  };
  const undoLabel = () => p.getAttribute('#scheduler-undo', 'aria-label');
  const openSheet = (part) => p.waitForSelector(`[data-scheduler-sheet][data-scheduler=${part}][data-state=open]`).then(() => still(p));
  const gone = (part) => p.waitForSelector(`[data-scheduler=${part}]`, { state: 'detached' });

  await step(`${device}: the page fits, the toolbar is one row that scrolls`, async () => {
    await open();
    const w = await sideways(p);
    check(w.over <= 0, `${device}: the page scrolls ${w.over} px sideways (${w.who})`);
    await p.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
    const m = await p.evaluate(() => {
      const row = document.querySelector('[data-scheduler=toolbar-row]');
      const tops = new Set([...row.children].filter((c) => c.offsetParent).map((c) => Math.round(c.getBoundingClientRect().top / 8)));
      const coarse = matchMedia('(pointer: coarse)').matches;
      const small = [...document.querySelectorAll('[data-slot=scheduler-toolbar] button')].filter((b) => b.offsetParent && b.getBoundingClientRect().height < 43.5).map((b) => b.dataset.scheduler ?? b.id);
      const vis = (sel) => { const e = document.querySelector(sel); const r = e?.getBoundingClientRect(); return !!r && r.width > 0 && r.left >= 0 && r.right <= innerWidth; };
      return { rows: tops.size, scrolls: row.scrollWidth > row.clientWidth, coarse, small, undo: vis('#scheduler-undo'), redo: vis('#scheduler-redo'), more: vis('[data-scheduler=more]') };
    });
    check(m.rows === 1, `${device}: the toolbar is ${m.rows} rows`);
    check(m.coarse && m.small.length === 0, `${device}: toolbar controls under 44 px: ${m.small.join(', ')}`);
    check(m.undo && m.redo && m.more, `${device}: Undo ${m.undo}, Redo ${m.redo}, More ${m.more} on screen`);
    // A swipe along the row scrolls it; the page stays put.
    const row = await t.at('[data-scheduler=toolbar-row]');
    const page0 = await p.evaluate(() => [scrollX, scrollY].join());
    await t.swipe({ x: row.x + 40, y: row.y }, { x: row.x - 140, y: row.y });
    await p.waitForFunction(() => document.querySelector('[data-scheduler=toolbar-row]').scrollLeft > 0, null, { timeout: 3000 }).catch(() => {});
    const after = await p.evaluate(() => ({ row: document.querySelector('[data-scheduler=toolbar-row]').scrollLeft, page: [scrollX, scrollY].join() }));
    check(!m.scrolls || after.row > 0, `${device}: a swipe does not scroll the toolbar`);
    check(after.page === page0, `${device}: a swipe on the toolbar scrolled the page (${page0} to ${after.page})`);
    await shot(p, `phone-${tag}-page`);
  });

  await step(`${device}: tap a bar, edit it in the sheet, Save is one undo`, async () => {
    await open();
    const before = await undoLabel();
    const bar = await someBar();
    check(bar, `${device}: no bar on screen to tap`);
    if (!bar) return;
    await t.tap(bar);
    await p.waitForSelector(`#scheduler-demo .bar.selected[data-id="${bar.id}"]`);
    await t.tap(bar); // a second tap on the selected bar asks for the editor
    await openSheet('editor-surface');
    check(await p.$('[data-scheduler=editor-surface].bz-scheduler-editor-sheet'), `${device}: the editor is not a sheet`);
    check(!(await p.evaluate(() => document.activeElement?.matches('input, textarea'))), `${device}: a field took the focus (the keyboard would cover the sheet)`);
    for (const tab of ['general', 'schedule', 'resources', 'links']) {
      await t.tapOn(`[data-scheduler=editor-tab-${tab}]`);
      await p.waitForSelector(`[data-scheduler=editor-tab-${tab}][aria-selected=true]`);
      await still(p);
      check(await inView(p, '[data-scheduler=editor-save]'), `${device}: Save is out of view on the ${tab} tab`);
      await shot(p, `phone-${tag}-editor-${tab}`);
    }
    // A change: the priority, one step up, by its + button.
    await t.tapOn('[data-scheduler=editor-tab-schedule]');
    const was = await p.inputValue('[data-scheduler=editor-priority]');
    await p.$eval('[data-scheduler=editor-priority]', (input) => {
      let el = input.parentElement;
      while (el && !el.querySelector('button[aria-label="Increase"]')) el = el.parentElement;
      el.querySelector('button[aria-label="Increase"]').dataset.phoneTarget = 'priority-up';
    });
    await t.tapOn('[data-phone-target=priority-up]');
    await p.waitForFunction((w) => document.querySelector('[data-scheduler=editor-priority]').value !== w, was);
    const size = await p.$eval('[data-scheduler=editor-priority]', (e) => parseFloat(getComputedStyle(e).fontSize));
    check(size >= 16, `${device}: an editor field is ${size} px (iOS zooms the page under 16)`);
    check(await inView(p, '[data-scheduler=editor-save]'), `${device}: Save is out of view after a change`);
    await t.tapOn('[data-scheduler=editor-save]');
    await gone('editor-surface');
    const after = await undoLabel();
    check(after !== before && /^Undo “Edit /.test(after), `${device}: Save is not one undo step: ${after}`);
  });

  await step(`${device}: a long press opens the menu sheet; Select several, the selection bar, Done`, async () => {
    await open();
    const bar = await someBar();
    await t.press(bar);
    await openSheet('menu');
    const items = await p.$$eval('[data-scheduler=menu] .bz-scheduler-sheet-item', (b) => b.map((x) => x.dataset.scheduler));
    const dupes = items.filter((x, i) => items.indexOf(x) !== i);
    check(dupes.length === 0, `${device}: menu items twice: ${dupes}`);
    for (const part of ['edit', 'rename', 'select-several', 'copy', 'delete']) check(items.includes(part), `${device}: the menu has no ${part}: ${items}`);
    check(items.includes('pin') || items.includes('unpin'), `${device}: the menu has neither Pin here nor Unpin`);
    const small = await p.$$eval('[data-scheduler=menu] .bz-scheduler-sheet-item', (b) => b.filter((x) => x.getBoundingClientRect().height < 43.5).length);
    check(small === 0, `${device}: ${small} menu rows under 44 px`);
    await shot(p, `phone-${tag}-menu`);
    await t.tapOn('[data-scheduler=menu] [data-scheduler=select-several]');
    await gone('menu');
    await p.waitForSelector('[data-scheduler=selection-bar]:not([hidden])');
    await still(p);
    check(await inView(p, '[data-scheduler=selection-bar]'), `${device}: the selection bar is not on screen`);
    const barBox = await p.$eval('[data-scheduler=selection-bar]', (b) => b.getBoundingClientRect().toJSON());
    check(barBox.bottom <= (await p.evaluate(() => innerHeight)) - 8, `${device}: the selection bar sits on the screen's edge`);
    // A tap on another bar adds it.
    const other = await someBar([bar.id]);
    if (other) {
      await t.tap(other);
      await p.waitForFunction(() => /^2 selected/.test(document.querySelector('[data-scheduler=selection-count]').textContent));
    }
    await shot(p, `phone-${tag}-selection-bar`);
    await t.tapOn('[data-scheduler=selection-done]');
    await p.waitForSelector('[data-scheduler=selection-bar][hidden]', { state: 'attached' });
  });

  await step(`${device}: the link editor sheet`, async () => {
    // The legend's start-to-start pair, tapped: the timeline shows its second event, selected, with the line between
    // the two (rows next to each other); a double tap on the line asks for the link editor.
    await open('');
    await p.$eval('#scheduler-legend', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await t.tapOn('#scheduler-legend [data-showcase=start-to-start]');
    await p.waitForSelector('#scheduler-demo .bar.selected');
    await p.$eval('#scheduler-demo .tl-viewport', (v) => v.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await settled();
    const line = await p.evaluate(() => {
      const d = [...document.querySelectorAll('#scheduler-demo .tl-dep.selected')].map((x) => x.getAttribute('d') ?? '').join(' ');
      const body = document.querySelector('#scheduler-demo .tl-body').getBoundingClientRect();
      const vp = document.querySelector('#scheduler-demo .tl-viewport').getBoundingClientRect();
      const lo = document.querySelector('#scheduler-demo .tl-labels').getBoundingClientRect().right;
      // Above the summary row and the minimap, which lie over the bottom of the rows.
      const foot = document.querySelector('#scheduler-demo .tl-foot:not(.off)')?.getBoundingClientRect();
      const bottom = Math.min(vp.bottom, innerHeight, foot && foot.height > 0 ? foot.top : Infinity);
      const bars = [...document.querySelectorAll('#scheduler-demo .bar')].map((b) => b.getBoundingClientRect());
      const free = (x, y) => x > lo + 12 && x < Math.min(vp.right, innerWidth) - 12 && y > vp.top + 60 && y < bottom - 16
        && !bars.some((q) => x > q.left - 8 && x < q.right + 8 && y > q.top - 6 && y < q.bottom + 6);
      let cur = null;
      for (const m of d.matchAll(/([MLQ])([-\d.]+),([-\d.]+)(?: ([-\d.]+),([-\d.]+))?/g)) {
        const q = m[1] === 'Q' ? { x: +m[4], y: +m[5] } : { x: +m[2], y: +m[3] };
        if (m[1] === 'L' && cur) {
          const len = Math.hypot(q.x - cur.x, q.y - cur.y);
          for (let s = 0; s <= len; s += 2) {
            const x = body.left + cur.x + (q.x - cur.x) * (s / len), y = body.top + cur.y + (q.y - cur.y) * (s / len);
            if (free(x, y)) return { x: Math.round(x), y: Math.round(y) };
          }
        }
        cur = q;
      }
      return null;
    });
    check(line, `${device}: the start-to-start line is not on screen to tap`);
    if (!line) return;
    await t.tap(line);
    await t.tap(line);
    await openSheet('link-surface');
    check(await p.$('[data-scheduler=link-surface].bz-scheduler-link-sheet'), `${device}: the link editor is not a sheet`);
    check(await inView(p, '[data-scheduler=link-save]'), `${device}: the link editor's Save is out of view`);
    await shot(p, `phone-${tag}-link`);
    await t.tapOn('[data-scheduler=sheet-close]');
    await gone('link-surface');
  });

  await step(`${device}: the conflict sheet applies a fix`, async () => {
    await open();
    await p.$eval('#scheduler-demo .tl-viewport', (v) => v.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await settled();
    // Two bars on one row, the first clear of the second: held, then dragged onto it.
    const findPair = () => p.evaluate(() => {
      const v = document.querySelector('#scheduler-demo .tl-viewport');
      const vr = v.getBoundingClientRect();
      const lo = v.querySelector('.tl-labels').getBoundingClientRect().right + 6, hi = Math.min(vr.right, innerWidth) - 6;
      const bars = [...v.querySelectorAll('.bar:not(.milestone)')].map((b) => ({ id: b.dataset.id, ok: !b.classList.contains('conflict') && !b.classList.contains('locked'), row: (b.dataset.tip ?? '').split('\n')[1], q: b.getBoundingClientRect() }))
        .filter(({ q }) => q.top > vr.top + 60 && q.bottom < Math.min(vr.bottom - 60, innerHeight - 120));
      // Dropped with its start just inside the second, as a mouse drops it in scheduler.mjs; the finger stays on screen.
      for (const a of bars) {
        if (!a.ok || a.q.right - 20 < lo || a.q.right > hi) continue;
        const ax = Math.round(Math.max(a.q.left, lo) + 8);
        for (const b of bars) {
          const to = Math.round(ax + b.q.left + 6 - a.q.left);
          if (b !== a && b.row && b.row === a.row && b.q.left > a.q.right + 4 && to < hi - 4) {
            return { a: { id: a.id, x: ax, y: Math.round(a.q.top + a.q.height / 2) }, bx: to };
          }
        }
      }
      return null;
    });
    // Rows further down, a screen at a time (set up by code: the gesture under test is the drag).
    let pair = await findPair();
    for (let i = 0; i < 12 && !pair; i++) {
      await p.$eval('#scheduler-demo .tl-viewport', (v) => { v.scrollTop += Math.round(v.clientHeight * 0.6); });
      await settled();
      pair = await findPair();
    }
    check(pair, `${device}: no two bars on one row to overlap`);
    if (!pair) return;
    const before = await undoLabel();
    await t.press(pair.a, [[pair.bx, pair.a.y]]);
    await openSheet('conflict-surface');
    check(await p.$('[data-scheduler=conflict-surface].bz-scheduler-conflict-sheet[role=alertdialog]'), `${device}: the conflict question is not a sheet`);
    check(await inView(p, '[data-scheduler=conflict-apply]'), `${device}: Apply is out of view`);
    await shot(p, `phone-${tag}-conflict`);
    // The first fix (level), by a tap on its radio, then Apply.
    await t.tapOn('[data-scheduler=conflict-radio]');
    await p.waitForSelector('[data-scheduler=conflict-radio][aria-checked=true]');
    await t.tapOn('[data-scheduler=conflict-apply]');
    await gone('conflict-surface');
    const after = await undoLabel();
    check(after !== before && /^Undo “Move .+ \(level .+\)”/.test(after), `${device}: the fix is not one undo step with the move: ${after}`);
    await p.waitForSelector('[data-bz-toast]:has-text("Levelled ")');
  });

  await step(`${device}: Level options from More, as a sheet`, async () => {
    await open();
    await p.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await t.tapOn('[data-scheduler=more]');
    await openSheet('more-panel');
    await shot(p, `phone-${tag}-more`);
    await t.tapOn('[data-scheduler=more-level]');
    await gone('more-panel');
    await openSheet('level-panel');
    check(await inView(p, '[data-scheduler=level-run]'), `${device}: Level is out of view in its sheet`);
    await shot(p, `phone-${tag}-level`);
    await t.tapOn('[data-scheduler=level-run]');
    await gone('level-panel');
    await p.waitForSelector('[data-bz-toast]:has-text("Levelled")');
  });

  await step(`${device}: View from More: Hide weekends`, async () => {
    await open();
    await p.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
    const weekendDays = () => p.$$eval('#scheduler-demo .tl-header *', (e) => e.map((x) => x.textContent).join(' ').match(/\b(Sat|Sun)\b/g)?.length ?? 0);
    await t.tapOn('[data-scheduler=more]');
    await openSheet('more-panel');
    await t.tapOn('[data-scheduler=more-view]');
    await gone('more-panel');
    await openSheet('view-panel');
    check((await p.getAttribute('[data-scheduler=hide-weekends]', 'aria-checked')) === 'false', `${device}: Hide weekends is on at first`);
    check((await p.getAttribute('[data-scheduler=working-hours]', 'aria-checked')) === 'false', `${device}: Working hours only is on at first`);
    await t.tapOn('[data-scheduler=hide-weekends]');
    await p.waitForSelector('[data-scheduler=hide-weekends][aria-checked=true]');
    await shot(p, `phone-${tag}-view`);
    await t.tapOn('[data-scheduler=sheet-close]');
    await gone('view-panel');
    await settled();
    check((await weekendDays()) === 0, `${device}: Hide weekends left Saturday or Sunday in the header`);
  });

  await step(`${device}: the row menu sheet; Back, the backdrop and a swipe each close a sheet`, async () => {
    await open();
    await p.$eval('#scheduler-demo .tl-viewport', (v) => v.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await settled();
    const label = await p.$eval('#scheduler-demo .tl-viewport', (v) => {
      const top = v.getBoundingClientRect().top + 60;
      const r = [...v.querySelectorAll('.tl-labels > .tl-row-label')].map((x) => x.getBoundingClientRect()).find((q) => q.top > top && q.bottom < innerHeight - 120);
      return r && { x: Math.round(r.left + Math.min(40, r.width / 2)), y: Math.round(r.top + Math.min(14, r.height / 2)) };
    });
    check(label, `${device}: no row name on screen`);
    if (!label) return;
    const url = p.url(), state0 = await p.evaluate(() => JSON.stringify(history.state));
    // A long press on a row's name: the row menu as a sheet of 44 px rows. Back closes it and stays on the page.
    await t.press(label);
    await openSheet('row-menu');
    const rows = await p.$$eval('[data-scheduler=row-menu] button[data-scheduler^=row-]', (b) => b.map((x) => x.getBoundingClientRect().height));
    check(rows.length > 0 && rows.every((h) => h >= 43.5), `${device}: row menu rows: ${rows}`);
    await shot(p, `phone-${tag}-row-menu`);
    await p.goBack();
    await gone('row-menu');
    check(p.url() === url, `${device}: Back left the page (${p.url()})`);
    // A tap on the backdrop, above the sheet.
    await t.press(label);
    await openSheet('row-menu');
    const top = await p.$eval('[data-scheduler=row-menu]', (e) => e.getBoundingClientRect().top);
    check(top > 60, `${device}: the row menu sheet leaves no backdrop to tap (top ${top})`);
    await t.tap({ x: 40, y: Math.round(top / 2) });
    await gone('row-menu');
    // A swipe down from the handle.
    await t.press(label);
    await openSheet('row-menu');
    const handle = await t.at('[data-scheduler=row-menu] [data-drawer-handle]');
    const h = p.viewportSize().height;
    await t.swipe(handle, { x: handle.x, y: Math.min(h - 4, handle.y + 300) });
    await gone('row-menu');
    // The last sheet gives its history entry back once no other sheet opens in its place.
    const back = await p.waitForFunction((s0) => JSON.stringify(history.state) === s0, state0, { timeout: 5000 }).then(() => true, () => false);
    check(back, `${device}: a sheet's history entry was left behind`);
    check(p.url() === url, `${device}: closing sheets left the page (${p.url()})`);
  });

  await step(`${device}: Export from More: the chooser, the spreadsheet sheet, Import as a sheet`, async () => {
    await open();
    await p.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await t.tapOn('[data-scheduler=more]');
    await openSheet('more-panel');
    await t.tapOn('[data-scheduler=more-export]');
    await gone('more-panel');
    await openSheet('export-menu');
    const rows = await p.$$eval('[data-scheduler=export-menu] button[data-scheduler^=export-], [data-scheduler=export-menu] button[data-scheduler^=import-]', (b) => b.map((x) => [x.dataset.scheduler, x.getBoundingClientRect().height]));
    check(rows.length >= 5 && rows.every(([, h]) => h >= 43.5), `${device}: Export chooser rows: ${JSON.stringify(rows)}`);
    await shot(p, `phone-${tag}-export-menu`);
    await t.tapOn('[data-scheduler=export-menu] [data-scheduler=export-csv]');
    await gone('export-menu');
    await openSheet('export-surface');
    check(await inView(p, '[data-scheduler=export-download]'), `${device}: Download is out of view in the spreadsheet sheet`);
    await shot(p, `phone-${tag}-export-csv`);
    await t.tapOn('[data-scheduler=export-cancel]');
    await gone('export-surface');
    await t.tapOn('[data-scheduler=more]');
    await openSheet('more-panel');
    await t.tapOn('[data-scheduler=more-export]');
    await openSheet('export-menu');
    await t.tapOn('[data-scheduler=export-menu] [data-scheduler=import-ics]');
    await openSheet('export-surface');
    const size = await p.$eval('[data-scheduler=import-text]', (e) => parseFloat(getComputedStyle(e).fontSize));
    check(size >= 16, `${device}: the calendar text box is ${size} px (iOS zooms the page under 16)`);
    check(await inView(p, '[data-scheduler=import-add]'), `${device}: Add is out of view in the import sheet`);
    await shot(p, `phone-${tag}-import`);
    await t.tapOn('[data-scheduler=export-cancel]');
    await gone('export-surface');
    const w = await sideways(p);
    check(w.over <= 0, `${device}: the page scrolls ${w.over} px sideways after Export (${w.who})`);
  });

  await step(`${device}: Unplanned as a drawer: open it, carry a job onto its crew by long press, Undo`, async () => {
    await open();
    check(await p.isVisible('[data-scheduler=backlog-open]'), `${device}: no Unplanned button over the timeline`);
    check(!(await p.isVisible('[data-scheduler=backlog] .bz-scheduler-backlog-body')), `${device}: the drawer is open at first`);
    await t.tapOn('[data-scheduler=backlog-open]');
    await p.waitForSelector('[data-scheduler=backlog][data-open=true]');
    await still(p);
    // The chart's first rows are in view above the drawer (where a job is carried to).
    const above = await p.evaluate(() => {
      const row = document.querySelector('#scheduler-demo .tl-labels > .tl-row-label').getBoundingClientRect();
      const drawer = document.querySelector('[data-scheduler=backlog] .bz-scheduler-backlog-body').getBoundingClientRect();
      return { row: Math.round(row.bottom), drawer: Math.round(drawer.top), top: Math.round(row.top) };
    });
    check(above.top >= 0 && above.row <= above.drawer, `${device}: the first row is not in view above the drawer (row ${above.top}-${above.row}, drawer at ${above.drawer})`);
    const tall = await p.$$eval('[data-scheduler=backlog] .bz-scheduler-backlog-item', (b) => b.slice(0, 4).map((x) => x.getBoundingClientRect().height));
    check(tall.every((h) => h >= 43.5), `${device}: drawer rows under 44 px: ${tall}`);
    await shot(p, `phone-${tag}-unplanned`);
    // "Fit safety guard" is an Assembly job: carried by long press onto the first row (Assembly 001) on a weekday.
    const from = await t.at('[data-scheduler=backlog] [data-drag-key=fit-guard]');
    const to = await p.evaluate(() => {
      const v = document.querySelector('#scheduler-demo .tl-viewport');
      const label = v.querySelector('.tl-labels > .tl-row-label').getBoundingClientRect();
      return { x: Math.round(label.right + 30), y: Math.round(label.top + label.height / 2) };
    });
    await t.press(from, [[from.x, from.y - 40], [to.x, to.y]]);
    const placed = await p.waitForSelector('#scheduler-demo .bar[aria-label^="Fit safety guard"]', { timeout: 5000 }).then(() => true, () => false);
    const refused = await p.textContent('[data-scheduler=backlog-said]');
    check(placed, `${device}: the long-press carry did not plan the job (${refused})`);
    if (placed) {
      check(!(await p.$('[data-scheduler=backlog] [data-drag-key=fit-guard]')), `${device}: a planned job is still in the list`);
      // The drawer shut (it covers the toolbar), then Undo.
      await t.tapOn('[data-scheduler=backlog-close]');
      await p.waitForSelector('[data-scheduler=backlog][data-open=false]', { state: 'attached' });
      await still(p);
      await t.tapOn('#scheduler-undo');
      await p.waitForSelector('[data-scheduler=backlog] [data-drag-key=fit-guard]', { state: 'attached' });
    }
  });

  await step(`${device}: a repeating event: Edit series in the menu sheet, its rule, which ones as a sheet`, async () => {
    await open();
    await t.tapOn('[data-showcase=repeats]');
    await settled();
    const walk = '#scheduler-demo .bar[aria-label^="Safety walk"]';
    await p.waitForSelector(walk);
    // The walk's on-screen part (right of the names), the timeline in the middle of the screen.
    const walkAt = async () => {
      await p.$eval('#scheduler-demo .tl-viewport', (v) => v.scrollIntoView({ block: 'center', behavior: 'instant' }));
      await settled();
      return p.$eval(walk, (b) => {
        const v = b.closest('.tl-viewport');
        const lo = v.querySelector('.tl-labels').getBoundingClientRect().right + 4, hi = Math.min(v.getBoundingClientRect().right, innerWidth) - 4;
        const r = b.getBoundingClientRect();
        const l = Math.max(r.left, lo), rr = Math.min(r.right, hi);
        return { x: Math.round(l + Math.min(14, (rr - l) / 2)), y: Math.round(r.top + r.height / 2), w: rr - l };
      });
    };
    const at = await walkAt();
    check(at.w > 10, `${device}: the safety walk is not on screen (${at.w}px)`);
    await t.press(at);
    await openSheet('menu');
    await t.tapOn('[data-scheduler=menu] [data-scheduler=edit-series]');
    await gone('menu');
    await openSheet('editor-surface');
    await t.tapOn('[data-scheduler=editor-tab-schedule]');
    await p.waitForSelector('[data-scheduler=repeat-summary]');
    const days = await p.$$eval('[data-scheduler=repeat-day]', (b) => b.map((x) => x.getBoundingClientRect().height));
    check(days.length === 7 && days.every((h) => h >= 43.5), `${device}: repeat day toggles: ${days}`);
    await p.$eval('[data-scheduler=repeat-summary]', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await shot(p, `phone-${tag}-repeat`);
    await t.tapOn('[data-scheduler=editor-cancel]');
    await gone('editor-surface');
    // A move of one occurrence asks which ones, as a sheet.
    const bar = await walkAt();
    await t.press(bar, [[bar.x + 60, bar.y]]);
    await openSheet('recurring-surface');
    const choices = await p.$$eval('[data-scheduler=recurring-surface] .bz-scheduler-recurring-choice', (b) => b.map((x) => x.getBoundingClientRect().height));
    check(choices.length >= 2 && choices.every((h) => h >= 43.5), `${device}: which-ones choices: ${choices}`);
    await shot(p, `phone-${tag}-recurring`);
    await t.tapOn('[data-scheduler=recurring-surface] [data-scheduler=recurring-cancel]');
    await gone('recurring-surface');
  });

  await step(`${device}: View: language and time zone pickers in the sheet`, async () => {
    await open();
    await p.$eval('#scheduler-toolbar', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await t.tapOn('[data-scheduler=more]');
    await openSheet('more-panel');
    await t.tapOn('[data-scheduler=more-view]');
    await gone('more-panel');
    await openSheet('view-panel');
    await p.$eval('[data-scheduler=view-zone]', (e) => e.scrollIntoView({ block: 'center', behavior: 'instant' }));
    await t.tapOn('[data-scheduler=view-zone]');
    await p.waitForSelector('[data-scheduler=view-zone-list] [data-group=common]');
    await still(p);
    const size = await p.$eval('[data-scheduler=view-zone-search]', (e) => parseFloat(getComputedStyle(e).fontSize));
    check(size >= 16, `${device}: the zone search is ${size} px (iOS zooms the page under 16)`);
    const rows = await p.$$eval('[data-scheduler=view-zone-list] [data-zone]', (b) => b.slice(0, 6).map((x) => x.getBoundingClientRect().height));
    check(rows.every((h) => h >= 43.5), `${device}: zone rows under 44 px: ${rows}`);
    await shot(p, `phone-${tag}-view-zone`);
    await t.tapOn('[data-scheduler=view-zone-list] [data-zone="Asia/Tokyo"]');
    await p.waitForFunction(() => document.querySelector('[data-scheduler=view-zone]').textContent.includes('Tokyo'));
    await t.tapOn('[data-scheduler=sheet-close]');
    await gone('view-panel');
    const w = await sideways(p);
    check(w.over <= 0, `${device}: the page scrolls ${w.over} px sideways (${w.who})`);
  });

  await step(`${device}: landscape: the sheet still fits`, async () => {
    await open();
    const bar = await someBar();
    await t.tap(bar);
    await p.waitForSelector(`#scheduler-demo .bar.selected[data-id="${bar.id}"]`);
    await t.tap(bar);
    await openSheet('editor-surface');
    const { width, height } = p.viewportSize();
    await p.setViewportSize({ width: height, height: width });
    await p.waitForFunction((w) => innerWidth === w, height);
    await still(p);
    const box = await p.$eval('[data-scheduler=editor-surface]', (e) => e.getBoundingClientRect().toJSON());
    const screen = await p.evaluate(() => ({ w: innerWidth, h: innerHeight }));
    check(box.top >= 0 && box.bottom <= screen.h + 0.5 && box.right <= screen.w + 0.5, `${device}: in landscape the sheet runs off the screen (${JSON.stringify(box)})`);
    check(await inView(p, '[data-scheduler=editor-save]'), `${device}: in landscape Save is out of view`);
    await shot(p, `phone-${tag}-landscape`);
    await t.tapOn('[data-scheduler=editor-cancel]');
    await gone('editor-surface');
    await p.setViewportSize({ width, height });
  });

  await context.close();
}
