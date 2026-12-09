// The rich text editor's surface (BzRichTextEditor). New here, not in upstream Blaizio.
//
// The contenteditable element belongs to this module; C# owns the document as Markdown and is the only
// Markdown implementation. In: C# parses Markdown and sends the tree as MdJson (setDoc, insertDoc); the
// DOM is built with createElement and textContent only. Out: after an edit (debounced, flushed on blur,
// compositionend and flush()) the DOM is read back tolerantly, without rewriting it, and sent as MdJson
// (OnChange), which C# writes as Markdown.
//
// Formatting goes through document.execCommand, so the browser keeps its own undo stack and IME
// composition works; one exec() runs every command. Markdown typed as you go becomes formatting
// ("# ", "- ", "1. ", "> ", "[ ] ", "```", "---", **x**, *x*, `x`, ~~x~~), never while composing.
// Pasted HTML is cleaned to the editor's schema; pasted text that looks like Markdown goes to C# to be
// parsed, and comes back through insertDoc.
//
// Callbacks: OnChange(json), OnState(state), OnLinkRequest(href | null), OnPasteMarkdown(text).

import { getPlatform, invokeDotNet } from './core';
import type { DotNetObjectReference } from './core';

type Inline =
  | string
  | { t: 'b' | 'i' | 's'; c: Inline[] }
  | { t: 'code'; x: string }
  | { t: 'a'; href: string; title?: string; c: Inline[] }
  | { t: 'img'; src: string; alt: string; title?: string }
  | { t: 'br' };

interface Item { k: boolean | null; b: Block[] }

type Block =
  | { t: 'h'; l: number; c: Inline[] }
  | { t: 'p'; c: Inline[] }
  | { t: 'ul' | 'ol'; s: number; tight: boolean; i: Item[] }
  | { t: 'code'; lang: string | null; x: string }
  | { t: 'quote'; b: Block[] }
  | { t: 'table'; a: string[]; h: Inline[][]; r: Inline[][][] }
  | { t: 'hr' }
  | { t: 'raw'; x: string };

interface Options {
  readOnly?: boolean;
  placeholder?: string | null;
}

export interface RichTextState {
  bold: boolean;
  italic: boolean;
  strike: boolean;
  code: boolean;
  block: string;
  link: string | null;
  canUndo: boolean;
  canRedo: boolean;
}

const INLINE = new Set([
  'B', 'STRONG', 'I', 'EM', 'S', 'STRIKE', 'DEL', 'CODE', 'A', 'IMG', 'BR', 'SPAN', 'U', 'FONT', 'SUB', 'SUP',
  'MARK', 'SMALL', 'ABBR', 'KBD', 'Q', 'CITE', 'LABEL', 'TIME', 'VAR', 'SAMP', 'INS', 'BIG', 'TT',
]);
const SKIP = new Set(['SCRIPT', 'STYLE', 'TEMPLATE', 'INPUT', 'BUTTON', 'SELECT', 'TEXTAREA', 'IFRAME', 'OBJECT', 'SVG', 'NOSCRIPT', 'META', 'LINK', 'HEAD', 'TITLE']);
const ZWSP = /​/g;

/** The URLs a link or image may point at: http(s), mailto, tel, or no scheme. */
export function isSafeUrl(url: string): boolean {
  // eslint-disable-next-line no-control-regex
  const u = url.replace(/[\u0000-\u0020\u007f]/g, '');
  const m = /^([a-z][a-z0-9+.-]*):/i.exec(u);
  if (!m) return true;
  return ['http', 'https', 'mailto', 'tel'].includes(m[1].toLowerCase());
}

// ---- DOM -> MdJson -----------------------------------------------------------------------------------

function cleanText(s: string): string {
  return s.replace(ZWSP, '').replace(/ /g, ' ');
}

function pushText(out: Inline[], s: string): void {
  if (!s) return;
  const last = out[out.length - 1];
  if (typeof last === 'string') out[out.length - 1] = last + s;
  else out.push(s);
}

function styleOf(el: HTMLElement): { b: boolean; i: boolean; s: boolean } {
  const st = el.style;
  const w = st.fontWeight;
  return {
    b: w === 'bold' || w === 'bolder' || (Number(w) >= 600),
    i: st.fontStyle === 'italic',
    s: (st.textDecoration || st.textDecorationLine || '').includes('line-through'),
  };
}

function readInlines(nodes: ArrayLike<Node>, out: Inline[] = []): Inline[] {
  for (let k = 0; k < nodes.length; k++) {
    const n = nodes[k];
    if (n.nodeType === Node.TEXT_NODE) {
      pushText(out, cleanText(n.nodeValue ?? ''));
      continue;
    }
    if (n.nodeType !== Node.ELEMENT_NODE) continue;
    const e = n as HTMLElement;
    const tag = e.tagName;
    if (SKIP.has(tag)) continue;
    switch (tag) {
      case 'BR':
        // A trailing <br> only holds an empty line open.
        if (!isTrailingBreak(nodes, k)) out.push({ t: 'br' });
        break;
      case 'B':
      case 'STRONG':
        if (e.style.fontWeight === 'normal') readInlines(e.childNodes, out);
        else wrap(out, 'b', readInlines(e.childNodes));
        break;
      case 'I':
      case 'EM':
        wrap(out, 'i', readInlines(e.childNodes));
        break;
      case 'S':
      case 'STRIKE':
      case 'DEL':
        wrap(out, 's', readInlines(e.childNodes));
        break;
      case 'CODE': {
        const x = cleanText(e.textContent ?? '');
        if (x) out.push({ t: 'code', x });
        break;
      }
      case 'A': {
        const href = e.getAttribute('href') ?? e.dataset.href ?? '';
        const title = e.getAttribute('title');
        const c = readInlines(e.childNodes);
        // A pasted javascript: link is just its text (the editor's own unsafe links keep data-href).
        if (e.hasAttribute('href') && !isSafeUrl(href)) {
          out.push(...c);
          break;
        }
        if (c.length) out.push(title ? { t: 'a', href, title, c } : { t: 'a', href, c });
        break;
      }
      case 'IMG': {
        const img = e as HTMLImageElement;
        const src = img.getAttribute('src') ?? img.dataset.src ?? '';
        const title = img.getAttribute('title');
        out.push(title ? { t: 'img', src, alt: img.alt, title } : { t: 'img', src, alt: img.alt });
        break;
      }
      default: {
        // Spans and anything unknown: their content, with bold, italic and strike from inline styles.
        const st = styleOf(e);
        let c = readInlines(e.childNodes);
        if (st.s) c = [{ t: 's', c }];
        if (st.i) c = [{ t: 'i', c }];
        if (st.b) c = [{ t: 'b', c }];
        for (const x of c) typeof x === 'string' ? pushText(out, x) : out.push(x);
      }
    }
  }
  return out;
}

function isTrailingBreak(nodes: ArrayLike<Node>, k: number): boolean {
  for (let j = k + 1; j < nodes.length; j++) {
    const n = nodes[j];
    if (n.nodeType === Node.TEXT_NODE && cleanText(n.nodeValue ?? '') === '') continue;
    return false;
  }
  return true;
}

function wrap(out: Inline[], t: 'b' | 'i' | 's', c: Inline[]): void {
  if (c.length === 0) return;
  // Bold that is only whitespace is just the whitespace.
  if (c.every((x) => typeof x === 'string' && x.trim() === '')) {
    for (const x of c) pushText(out, x as string);
    return;
  }
  out.push({ t, c });
}

function isBlockElement(n: Node): boolean {
  return n.nodeType === Node.ELEMENT_NODE && !INLINE.has((n as Element).tagName) && !SKIP.has((n as Element).tagName);
}

function readBlocks(parent: Node): Block[] {
  const out: Block[] = [];
  let run: Node[] = [];
  const flush = () => {
    if (!run.length) return;
    const c = readInlines(run);
    run = [];
    if (c.length && !(c.length === 1 && typeof c[0] === 'string' && c[0].trim() === '')) out.push({ t: 'p', c });
  };
  for (const n of Array.from(parent.childNodes)) {
    if (!isBlockElement(n)) {
      if (n.nodeType === Node.TEXT_NODE || n.nodeType === Node.ELEMENT_NODE) run.push(n);
      continue;
    }
    flush();
    const e = n as HTMLElement;
    const tag = e.tagName;
    if (/^H[1-6]$/.test(tag)) {
      out.push({ t: 'h', l: Number(tag[1]), c: readInlines(e.childNodes) });
    } else if (tag === 'P') {
      out.push({ t: 'p', c: readInlines(e.childNodes) });
    } else if (tag === 'UL' || tag === 'OL') {
      out.push(readList(e));
    } else if (tag === 'PRE') {
      out.push({ t: 'code', lang: e.dataset.lang || e.querySelector('code')?.getAttribute('data-lang') || null, x: preText(e) });
    } else if (tag === 'BLOCKQUOTE') {
      out.push({ t: 'quote', b: readBlocks(e) });
    } else if (tag === 'TABLE') {
      out.push(readTable(e as HTMLTableElement));
    } else if (tag === 'HR') {
      out.push({ t: 'hr' });
    } else if (e.hasAttribute('data-md-raw')) {
      out.push({ t: 'raw', x: cleanText(e.textContent ?? '') });
    } else if (tag === 'LI') {
      // A stray item outside a list.
      out.push(...readBlocks(e));
    } else if (Array.from(e.childNodes).some(isBlockElement)) {
      out.push(...readBlocks(e));
    } else {
      // A <div> line, as browsers make for a new paragraph.
      out.push({ t: 'p', c: readInlines(e.childNodes) });
    }
  }
  flush();
  return out;
}

function readList(e: HTMLElement): Block {
  const items: Item[] = [];
  for (const li of Array.from(e.children)) {
    if (li.tagName === 'UL' || li.tagName === 'OL') {
      // A nested list straight in a list (what some browsers make on indent): it belongs to the item before.
      const prev = items[items.length - 1];
      if (prev) prev.b.push(readList(li as HTMLElement));
      else items.push({ k: null, b: [readList(li as HTMLElement)] });
      continue;
    }
    if (li.tagName !== 'LI') continue;
    const task = (li as HTMLElement).dataset.task;
    items.push({ k: task === 'checked' ? true : task === 'unchecked' ? false : null, b: readBlocks(li) });
  }
  const ordered = e.tagName === 'OL';
  return { t: ordered ? 'ol' : 'ul', s: ordered ? (e as HTMLOListElement).start || 1 : 1, tight: !e.hasAttribute('data-loose'), i: items };
}

function preText(e: HTMLElement): string {
  let s = '';
  const walk = (n: Node) => {
    for (const c of Array.from(n.childNodes)) {
      if (c.nodeType === Node.TEXT_NODE) s += c.nodeValue ?? '';
      else if ((c as Element).tagName === 'BR') s += '\n';
      else if ((c as Element).tagName === 'DIV' || (c as Element).tagName === 'P') {
        if (s && !s.endsWith('\n')) s += '\n';
        walk(c);
      } else walk(c);
    }
  };
  walk(e);
  return cleanText(s).replace(/\n$/, '');
}

function readTable(t: HTMLTableElement): Block {
  const rows = Array.from(t.rows);
  if (!rows.length) return { t: 'table', a: [], h: [], r: [] };
  const header = Array.from(rows[0].cells);
  const a = header.map((c) => c.dataset.align ?? (c.style.textAlign === 'center' ? 'c' : c.style.textAlign === 'right' ? 'r' : ''));
  return {
    t: 'table',
    a,
    h: header.map((c) => readInlines(c.childNodes)),
    r: rows.slice(1).map((r) => Array.from(r.cells).map((c) => readInlines(c.childNodes))),
  };
}

export function readDoc(el: HTMLElement): Block[] {
  return readBlocks(el);
}

// ---- MdJson -> DOM -----------------------------------------------------------------------------------

function h<K extends keyof HTMLElementTagNameMap>(tag: K): HTMLElementTagNameMap[K] {
  return document.createElement(tag);
}

function appendInlines(parent: Node, inlines: Inline[] | undefined): void {
  for (const x of inlines ?? []) {
    if (typeof x === 'string') {
      parent.appendChild(document.createTextNode(x));
      continue;
    }
    switch (x.t) {
      case 'b': { const e = h('strong'); appendInlines(e, x.c); parent.appendChild(e); break; }
      case 'i': { const e = h('em'); appendInlines(e, x.c); parent.appendChild(e); break; }
      case 's': { const e = h('s'); appendInlines(e, x.c); parent.appendChild(e); break; }
      case 'code': { const e = h('code'); e.textContent = x.x; parent.appendChild(e); break; }
      case 'br': parent.appendChild(h('br')); break;
      case 'a': {
        const e = h('a');
        if (isSafeUrl(x.href)) e.setAttribute('href', x.href);
        else e.dataset.href = x.href;
        if (x.title) e.title = x.title;
        appendInlines(e, x.c);
        parent.appendChild(e);
        break;
      }
      case 'img': {
        const e = h('img');
        if (isSafeUrl(x.src)) e.setAttribute('src', x.src);
        else e.dataset.src = x.src;
        e.alt = x.alt ?? '';
        if (x.title) e.title = x.title;
        parent.appendChild(e);
        break;
      }
    }
  }
}

function blockNode(b: Block): HTMLElement {
  switch (b.t) {
    case 'h': {
      const e = document.createElement('h' + Math.min(6, Math.max(1, b.l)));
      appendInlines(e, b.c);
      if (!e.firstChild) e.appendChild(h('br'));
      return e;
    }
    case 'ul':
    case 'ol': {
      const e = h(b.t);
      if (b.t === 'ol' && b.s !== 1) (e as HTMLOListElement).start = b.s;
      if (!b.tight) e.setAttribute('data-loose', '');
      for (const item of b.i ?? []) {
        const li = h('li');
        if (item.k !== null && item.k !== undefined) li.dataset.task = item.k ? 'checked' : 'unchecked';
        const blocks = item.b ?? [];
        let start = 0;
        // A tight item's first paragraph is the item's own text, as the browser's list commands make it.
        if (b.tight && blocks[0]?.t === 'p') {
          appendInlines(li, blocks[0].c);
          start = 1;
        }
        for (let k = start; k < blocks.length; k++) li.appendChild(blockNode(blocks[k]));
        if (!li.firstChild) li.appendChild(h('br'));
        e.appendChild(li);
      }
      return e;
    }
    case 'code': {
      const e = h('pre');
      if (b.lang) e.dataset.lang = b.lang;
      e.textContent = b.x ?? '';
      if (!b.x) e.appendChild(h('br'));
      return e;
    }
    case 'quote': {
      const e = h('blockquote');
      for (const c of b.b ?? []) e.appendChild(blockNode(c));
      if (!e.firstChild) e.appendChild(blockNode({ t: 'p', c: [] }));
      return e;
    }
    case 'table': {
      const e = h('table');
      const head = e.createTHead().insertRow();
      (b.h ?? []).forEach((cell, i) => {
        const th = h('th');
        const a = b.a?.[i];
        if (a) th.dataset.align = a;
        appendInlines(th, cell);
        if (!th.firstChild) th.appendChild(h('br'));
        head.appendChild(th);
      });
      const body = e.createTBody();
      for (const row of b.r ?? []) {
        const tr = body.insertRow();
        (b.h ?? []).forEach((_, i) => {
          const td = tr.insertCell();
          const a = b.a?.[i];
          if (a) td.dataset.align = a;
          appendInlines(td, row[i]);
          if (!td.firstChild) td.appendChild(h('br'));
        });
      }
      return e;
    }
    case 'hr':
      return h('hr');
    case 'raw': {
      const e = h('div');
      e.setAttribute('data-md-raw', '');
      e.textContent = b.x ?? '';
      return e;
    }
    default: {
      const e = h('p');
      appendInlines(e, (b as { c?: Inline[] }).c);
      if (!e.firstChild) e.appendChild(h('br'));
      return e;
    }
  }
}

function fragmentOf(blocks: Block[]): DocumentFragment {
  const f = document.createDocumentFragment();
  for (const b of blocks) f.appendChild(blockNode(b));
  return f;
}

function htmlOf(node: Node): string {
  const box = h('div');
  box.appendChild(node);
  return box.innerHTML;
}

function parseJson(json: string): Block[] {
  try {
    const v = JSON.parse(json);
    return Array.isArray(v) ? v : [];
  } catch {
    return [];
  }
}

// ---- pasted HTML -------------------------------------------------------------------------------------

/** Pasted HTML rebuilt with the editor's elements only: no styles, scripts, classes or unsafe URLs. */
export function sanitizeHtml(html: string): string {
  const doc = new DOMParser().parseFromString(html, 'text/html');
  const blocks = readBlocks(doc.body);
  return htmlOf(fragmentOf(blocks));
}

function looksLikeMarkdown(text: string): boolean {
  return /(^|\n)\s{0,3}(#{1,6}\s|[-*+]\s+\S|\d+[.)]\s+\S|>\s|```|~~~|\|.*\|)/.test(text)
    || /\*\*[^*\n]+\*\*|__[^_\n]+__|`[^`\n]+`|\[[^\]\n]+\]\([^)\s]+\)|~~[^~\n]+~~/.test(text);
}

// ---- the editor --------------------------------------------------------------------------------------

const BLOCK_SELECTOR = 'p,h1,h2,h3,h4,h5,h6,li,pre,blockquote,div,td,th';

class RichText {
  private last = '';
  private timer = 0;
  private composing = false;
  private readOnly: boolean;
  private range: Range | null = null;
  private lastState = '';
  private stateFrame = 0;
  private newlines = 0;
  private programmatic = false;
  private readonly mac = getPlatform() === 'mac';

  constructor(
    private readonly el: HTMLElement,
    private readonly toolbar: HTMLElement | null,
    private readonly ref: DotNetObjectReference,
    options: Options,
  ) {
    this.readOnly = !!options.readOnly;
    el.setAttribute('role', 'textbox');
    el.setAttribute('aria-multiline', 'true');
    el.setAttribute('autocapitalize', 'sentences');
    el.setAttribute('spellcheck', 'true');
    if (options.placeholder) el.dataset.placeholder = options.placeholder;
    this.applyReadOnly();
    el.addEventListener('input', this.onInput);
    el.addEventListener('keydown', this.onKeyDown);
    el.addEventListener('paste', this.onPaste);
    el.addEventListener('compositionstart', this.onCompositionStart);
    el.addEventListener('compositionend', this.onCompositionEnd);
    el.addEventListener('focus', this.onFocus);
    el.addEventListener('blur', this.onBlur);
    el.addEventListener('click', this.onClick);
    document.addEventListener('selectionchange', this.onSelectionChange);
    toolbar?.addEventListener('pointerdown', this.keepSelection);
    toolbar?.addEventListener('mousedown', this.keepSelection);
  }

  // ---- C# -> editor ----

  setDoc(json: string): void {
    this.el.replaceChildren(fragmentOf(parseJson(json)));
    this.ensureParagraph();
    this.last = JSON.stringify(readDoc(this.el));
    this.updateEmpty();
    this.reportState();
  }

  insertDoc(json: string): void {
    this.restore();
    this.insertBlocks(parseJson(json));
    this.changed();
  }

  // Blocks at the caret, as one undo step; one paragraph goes in as inline content.
  private insertBlocks(blocks: Block[]): void {
    if (!blocks.length) return;
    if (blocks.length === 1 && blocks[0].t === 'p') {
      const f = document.createDocumentFragment();
      appendInlines(f, (blocks[0] as { c: Inline[] }).c);
      document.execCommand('insertHTML', false, htmlOf(f));
      return;
    }
    // Chrome nests blocks pasted into a heading inside it: leave the heading for a paragraph first
    // (an empty heading becomes one; at the end of a full one, a new paragraph starts).
    const block = this.currentBlock();
    if (block && /^H[1-6]$/.test(block.tagName)) {
      if ((block.textContent ?? '').replace(ZWSP, '').trim()) document.execCommand('insertParagraph');
      document.execCommand('formatBlock', false, 'p');
    }
    document.execCommand('insertHTML', false, htmlOf(fragmentOf(blocks)));
  }

  /** Types text at the end (or the caret, when the editor has focus): an AI draft streaming in, undoably. */
  insertText(text: string): void {
    if (this.readOnly) return;
    const sel = getSelection();
    if (document.activeElement !== this.el || !sel || !sel.rangeCount || !this.el.contains(sel.anchorNode)) {
      this.el.focus({ preventScroll: true });
      this.caretToEnd();
    }
    this.programmatic = true;
    try {
      for (const ch of text.replace(/\r/g, '').split(/(\n)/)) {
        if (ch === '\n') {
          this.newlines++;
          continue;
        }
        if (!ch) continue;
        this.breaks();
        document.execCommand('insertText', false, ch);
      }
    } finally {
      this.programmatic = false;
    }
    this.changed();
  }

  // Newlines held back between pieces: two make a paragraph, one a line break.
  private breaks(): void {
    if (this.newlines >= 2) document.execCommand('insertParagraph');
    else if (this.newlines === 1) document.execCommand('insertLineBreak');
    this.newlines = 0;
  }

  exec(cmd: string, arg?: string | null): void {
    if (this.readOnly && cmd !== 'undo' && cmd !== 'redo') return;
    this.restore();
    const block = this.currentBlock();
    const tag = block?.tagName ?? 'P';
    switch (cmd) {
      case 'bold': document.execCommand('bold'); break;
      case 'italic': document.execCommand('italic'); break;
      case 'strike': document.execCommand('strikeThrough'); break;
      case 'code': this.toggleCode(); break;
      case 'link': this.link(arg ?? null); break;
      case 'unlink': this.link(null); break;
      case 'h1': case 'h2': case 'h3':
        document.execCommand('formatBlock', false, tag.toLowerCase() === cmd ? 'p' : cmd);
        break;
      case 'p': document.execCommand('formatBlock', false, 'p'); break;
      case 'quote':
        if (this.closest('blockquote')) document.execCommand('outdent');
        else document.execCommand('formatBlock', false, 'blockquote');
        break;
      case 'codeblock':
        document.execCommand('formatBlock', false, this.closest('pre') ? 'p' : 'pre');
        break;
      case 'ul': this.list('ul'); this.clearTask(); break;
      case 'ol': this.list('ol'); this.clearTask(); break;
      case 'task': this.toggleTask(); break;
      case 'indent': document.execCommand('indent'); break;
      case 'outdent': document.execCommand('outdent'); break;
      case 'table':
        document.execCommand('insertHTML', false,
          '<table><thead><tr><th>Column</th><th>Column</th></tr></thead><tbody><tr><td><br></td><td><br></td></tr></tbody></table><p><br></p>');
        break;
      case 'rule': document.execCommand('insertHTML', false, '<hr><p><br></p>'); break;
      case 'undo': document.execCommand('undo'); break;
      case 'redo': document.execCommand('redo'); break;
    }
    this.changed();
  }

  flush(): void {
    if (this.timer) {
      clearTimeout(this.timer);
      this.timer = 0;
    }
    this.breaks();
    this.emit();
  }

  focus(): void {
    this.el.focus({ preventScroll: false });
    if (this.range) this.restore();
    else this.caretToEnd();
  }

  setReadOnly(value: boolean): void {
    this.readOnly = value;
    this.applyReadOnly();
  }

  dispose(): void {
    if (this.timer) clearTimeout(this.timer);
    if (this.stateFrame) cancelAnimationFrame(this.stateFrame);
    const el = this.el;
    el.removeEventListener('input', this.onInput);
    el.removeEventListener('keydown', this.onKeyDown);
    el.removeEventListener('paste', this.onPaste);
    el.removeEventListener('compositionstart', this.onCompositionStart);
    el.removeEventListener('compositionend', this.onCompositionEnd);
    el.removeEventListener('focus', this.onFocus);
    el.removeEventListener('blur', this.onBlur);
    el.removeEventListener('click', this.onClick);
    document.removeEventListener('selectionchange', this.onSelectionChange);
    this.toolbar?.removeEventListener('pointerdown', this.keepSelection);
    this.toolbar?.removeEventListener('mousedown', this.keepSelection);
  }

  // ---- editor -> C# ----

  private changed(): void {
    this.ensureParagraph();
    this.updateEmpty();
    this.schedule();
    this.reportState();
  }

  private schedule(): void {
    if (this.timer) clearTimeout(this.timer);
    this.timer = window.setTimeout(() => {
      this.timer = 0;
      if (!this.composing) this.emit();
    }, 150);
  }

  private emit(): void {
    const json = JSON.stringify(readDoc(this.el));
    if (json === this.last) return;
    this.last = json;
    void invokeDotNet(this.ref, 'OnChange', json);
  }

  private reportState(): void {
    if (this.stateFrame) return;
    this.stateFrame = requestAnimationFrame(() => {
      this.stateFrame = 0;
      const state = this.state();
      const key = JSON.stringify(state);
      if (key === this.lastState) return;
      this.lastState = key;
      void invokeDotNet(this.ref, 'OnState', state);
    });
  }

  private state(): RichTextState {
    const inside = this.selectionInside();
    const q = (c: string) => { try { return inside && document.queryCommandState(c); } catch { return false; } };
    const block = this.currentBlock();
    const code = this.closest('code');
    let name = 'p';
    if (block) {
      const li = block.closest('li');
      if (li && this.el.contains(li)) name = li.dataset.task ? 'task' : li.parentElement?.tagName === 'OL' ? 'ol' : 'ul';
      else if (block.closest('pre')) name = 'pre';
      else if (/^H[1-6]$/.test(block.tagName)) name = block.tagName.toLowerCase();
      else if (block.closest('blockquote')) name = 'quote';
    }
    return {
      bold: q('bold'),
      italic: q('italic'),
      strike: q('strikeThrough'),
      code: !!code && !code.closest('pre'),
      block: name,
      link: this.closest('a')?.getAttribute('href') ?? null,
      canUndo: (() => { try { return document.queryCommandEnabled('undo'); } catch { return false; } })(),
      canRedo: (() => { try { return document.queryCommandEnabled('redo'); } catch { return false; } })(),
    };
  }

  // ---- events ----

  private onInput = (e: Event) => {
    const ie = e as InputEvent;
    if (!this.composing && !ie.isComposing && !this.programmatic && ie.inputType === 'insertText' && ie.data) {
      this.inputRules(ie.data);
    }
    this.changed();
  };

  private onCompositionStart = () => { this.composing = true; };

  private onCompositionEnd = () => {
    this.composing = false;
    this.flush();
  };

  private onFocus = () => {
    try {
      document.execCommand('defaultParagraphSeparator', false, 'p');
      document.execCommand('styleWithCSS', false, 'false');
    } catch { /* older engines */ }
    this.reportState();
  };

  private onBlur = () => this.flush();

  private keepSelection = (e: Event) => {
    const target = e.target as HTMLElement;
    // Buttons keep the caret (and the phone's keyboard) in the text; inputs and selects need focus.
    if (target.closest('button,[role=button]') && !target.closest('input,select,textarea')) e.preventDefault();
  };

  private onSelectionChange = () => {
    if (!this.selectionInside()) return;
    const sel = getSelection()!;
    this.range = sel.getRangeAt(0).cloneRange();
    this.reportState();
  };

  private onClick = (e: MouseEvent) => {
    // A task item's box is its ::before: a press left of the text toggles it.
    const li = (e.target as HTMLElement).closest('li[data-task]') as HTMLElement | null;
    if (!li || this.readOnly || !this.el.contains(li)) return;
    const r = li.getBoundingClientRect();
    const rtl = getComputedStyle(li).direction === 'rtl';
    const x = rtl ? r.right - e.clientX : e.clientX - r.left;
    if (x < 0 || x > 28) return;
    e.preventDefault();
    li.dataset.task = li.dataset.task === 'checked' ? 'unchecked' : 'checked';
    this.changed();
  };

  private onKeyDown = (e: KeyboardEvent) => {
    if (e.isComposing || e.keyCode === 229) return;
    const mod = this.mac ? e.metaKey : e.ctrlKey;
    const key = e.key.toLowerCase();
    const run = (cmd: string) => {
      e.preventDefault();
      this.exec(cmd);
    };
    if (mod && e.altKey && !e.shiftKey && /^Digit[0-3]$/.test(e.code)) {
      const n = e.code.slice(5);
      run(n === '0' ? 'p' : 'h' + n);
      return;
    }
    if (mod && e.shiftKey && !e.altKey) {
      if (key === 'x') return run('strike');
      if (e.code === 'Digit7') return run('ol');
      if (e.code === 'Digit8') return run('ul');
      if (e.code === 'Digit9') return run('task');
      return;
    }
    if (mod && !e.altKey) {
      if (key === 'b') return run('bold');
      if (key === 'i') return run('italic');
      if (key === 'e') return run('code');
      if (key === 'k') {
        e.preventDefault();
        void invokeDotNet(this.ref, 'OnLinkRequest', this.closest('a')?.getAttribute('href') ?? null);
        return;
      }
      return;
    }
    if (this.readOnly) return;
    if (e.key === 'Tab' && !mod && !e.altKey && this.closest('li')) {
      e.preventDefault();
      document.execCommand(e.shiftKey ? 'outdent' : 'indent');
      this.changed();
      return;
    }
    if (e.key === 'Enter' && !e.shiftKey && !mod) {
      const pre = this.closest('pre');
      if (pre) {
        e.preventDefault();
        const text = preText(pre);
        if (this.caretAtEndOf(pre) && (text.endsWith('\n') || text === '')) {
          // Enter on an empty last line leaves the code block.
          if (text.endsWith('\n')) document.execCommand('delete');
          const p = h('p');
          p.appendChild(h('br'));
          pre.after(p);
          this.caretInto(p);
        } else {
          document.execCommand('insertText', false, '\n');
        }
        this.changed();
      }
    }
  };

  private onPaste = (e: ClipboardEvent) => {
    if (this.readOnly || !e.clipboardData) return;
    const html = e.clipboardData.getData('text/html');
    const text = e.clipboardData.getData('text/plain');
    if (this.closest('pre') && text) {
      e.preventDefault();
      document.execCommand('insertText', false, text);
      return;
    }
    if (html) {
      e.preventDefault();
      this.insertBlocks(readBlocks(new DOMParser().parseFromString(html, 'text/html').body));
      this.changed();
      return;
    }
    if (text && looksLikeMarkdown(text)) {
      e.preventDefault();
      void invokeDotNet(this.ref, 'OnPasteMarkdown', text);
      return;
    }
    if (text) {
      e.preventDefault();
      document.execCommand('insertText', false, text);
    }
  };

  // ---- Markdown as you type ----

  private inputRules(data: string): void {
    const sel = getSelection();
    if (!sel || !sel.isCollapsed || !sel.anchorNode) return;
    const block = this.currentBlock();
    if (!block) return;
    const before = this.textBefore(block);
    const tag = block.tagName;
    const plain = tag === 'P' || tag === 'DIV';
    if (data === ' ') {
      const blockRule: [RegExp, () => void][] = [
        [/^#{1,3} $/, () => document.execCommand('formatBlock', false, 'h' + (before.length - 1))],
        [/^[-*+] $/, () => this.list('ul')],
        [/^1[.)] $/, () => this.list('ol')],
        [/^> $/, () => document.execCommand('formatBlock', false, 'blockquote')],
        [/^\[[ xX]?\] $/, () => this.makeTask(/x/i.test(before))],
      ];
      for (const [re, apply] of blockRule) {
        if (!re.test(before)) continue;
        // "[ ] " also works at the start of a list item.
        if (!plain && !(tag === 'LI' && re.source.startsWith('^\\['))) return;
        this.deleteBefore(block, before.length);
        apply();
        return;
      }
    }
    if (plain && data === '`' && before === '```') {
      this.deleteBefore(block, 3);
      document.execCommand('formatBlock', false, 'pre');
      return;
    }
    if (plain && data === '-' && before === '---' && (block.textContent ?? '').trim() === '---') {
      this.deleteBefore(block, 3);
      document.execCommand('insertHTML', false, '<hr><p><br></p>');
      return;
    }
    if (tag === 'PRE' || this.closest('code')) return;
    if ('*_`~'.includes(data)) this.inlineRule();
  }

  private inlineRule(): void {
    const sel = getSelection()!;
    const node = sel.anchorNode;
    if (!node || node.nodeType !== Node.TEXT_NODE) return;
    const text = (node.nodeValue ?? '').slice(0, sel.anchorOffset);
    const rules: [RegExp, string][] = [
      [/\*\*([^*\s](?:[^*]*[^*\s])?)\*\*$/, 'strong'],
      [/__([^_\s](?:[^_]*[^_\s])?)__$/, 'strong'],
      [/~~([^~\s](?:[^~]*[^~\s])?)~~$/, 's'],
      [/`([^`]+)`$/, 'code'],
      [/(?:^|[^*])\*([^*\s](?:[^*]*[^*\s])?)\*$/, 'em'],
      [/(?:^|[^_\w])_([^_\s](?:[^_]*[^_\s])?)_$/, 'em'],
    ];
    for (const [re, tag] of rules) {
      const m = re.exec(text);
      if (!m) continue;
      const inner = m[1];
      const whole = m[0];
      // The match may start with the character before an opening '*' or '_'.
      const lead = tag === 'em' && whole.length > inner.length + 2 ? 1 : 0;
      const start = sel.anchorOffset - whole.length + lead;
      const range = document.createRange();
      range.setStart(node, start);
      range.setEnd(node, sel.anchorOffset);
      sel.removeAllRanges();
      sel.addRange(range);
      const e = h(tag as 'strong');
      e.textContent = inner;
      // After code, a zero-width space puts the caret outside it; bold and the rest are switched off.
      document.execCommand('insertHTML', false, htmlOf(e) + (tag === 'code' ? '​' : ''));
      if (tag === 'strong' && document.queryCommandState('bold')) document.execCommand('bold');
      if (tag === 'em' && document.queryCommandState('italic')) document.execCommand('italic');
      if (tag === 's' && document.queryCommandState('strikeThrough')) document.execCommand('strikeThrough');
      return;
    }
  }

  // ---- helpers ----

  private applyReadOnly(): void {
    this.el.contentEditable = this.readOnly ? 'false' : 'true';
    if (this.readOnly) this.el.setAttribute('aria-readonly', 'true');
    else this.el.removeAttribute('aria-readonly');
  }

  private ensureParagraph(): void {
    const el = this.el;
    // Never leave the root without a block: typing would land in a bare text node.
    if (!el.firstElementChild || (el.childNodes.length === 1 && el.firstChild?.nodeName === 'BR')) {
      el.replaceChildren(blockNode({ t: 'p', c: [] }));
    }
  }

  private updateEmpty(): void {
    const t = (this.el.textContent ?? '').replace(ZWSP, '');
    const only = this.el.children.length <= 1 && (!this.el.firstElementChild || this.el.firstElementChild.tagName === 'P');
    if (!t && only) this.el.setAttribute('data-empty', '');
    else this.el.removeAttribute('data-empty');
  }

  private selectionInside(): boolean {
    const sel = getSelection();
    return !!sel && sel.rangeCount > 0 && !!sel.anchorNode && this.el.contains(sel.anchorNode);
  }

  private restore(): void {
    if (document.activeElement !== this.el) this.el.focus({ preventScroll: true });
    const sel = getSelection();
    if (!sel) return;
    if (this.selectionInside()) return;
    if (this.range && this.el.contains(this.range.startContainer)) {
      sel.removeAllRanges();
      sel.addRange(this.range);
    } else {
      this.caretToEnd();
    }
  }

  private caretToEnd(): void {
    const sel = getSelection();
    if (!sel) return;
    let target: Node = this.el;
    while (target.lastChild && target.lastChild.nodeType === Node.ELEMENT_NODE && (target.lastChild as Element).tagName !== 'BR' && (target.lastChild as Element).tagName !== 'HR') {
      target = target.lastChild;
    }
    const r = document.createRange();
    r.selectNodeContents(target);
    r.collapse(false);
    sel.removeAllRanges();
    sel.addRange(r);
  }

  private caretInto(el: HTMLElement): void {
    const sel = getSelection();
    if (!sel) return;
    const r = document.createRange();
    r.setStart(el, 0);
    r.collapse(true);
    sel.removeAllRanges();
    sel.addRange(r);
  }

  private caretAtEndOf(el: HTMLElement): boolean {
    const sel = getSelection();
    if (!sel || !sel.rangeCount) return false;
    const r = document.createRange();
    r.selectNodeContents(el);
    r.setStart(sel.getRangeAt(0).endContainer, sel.getRangeAt(0).endOffset);
    return r.toString().replace(/\n$/, '') === '';
  }

  private closest(selector: string): HTMLElement | null {
    const sel = getSelection();
    let n: Node | null = sel && sel.rangeCount ? sel.anchorNode : null;
    if (n && n.nodeType !== Node.ELEMENT_NODE) n = n.parentNode;
    const e = (n as Element | null)?.closest(selector) as HTMLElement | null;
    return e && this.el.contains(e) && e !== this.el ? e : null;
  }

  private currentBlock(): HTMLElement | null {
    return this.closest(BLOCK_SELECTOR);
  }

  private textBefore(block: HTMLElement): string {
    const sel = getSelection()!;
    const r = document.createRange();
    r.setStart(block, 0);
    r.setEnd(sel.anchorNode!, sel.anchorOffset);
    return r.toString().replace(ZWSP, '');
  }

  // Deletes the `count` characters before the caret (a Markdown marker just typed), undoably.
  private deleteBefore(block: HTMLElement, count: number): void {
    const sel = getSelection()!;
    const end = { node: sel.anchorNode!, offset: sel.anchorOffset };
    const r = document.createRange();
    r.setStart(block, 0);
    r.setEnd(end.node, end.offset);
    if (r.toString().length === count) {
      sel.removeAllRanges();
      sel.addRange(r);
      document.execCommand('delete');
    } else {
      for (let k = 0; k < count; k++) document.execCommand('delete');
    }
  }

  private toggleCode(): void {
    const code = this.closest('code');
    if (code && !code.closest('pre')) {
      // Back to plain text: select the code and put its text in its place.
      const sel = getSelection()!;
      const r = document.createRange();
      r.selectNode(code);
      sel.removeAllRanges();
      sel.addRange(r);
      const text = code.textContent ?? '';
      document.execCommand('insertHTML', false, htmlOf(document.createTextNode(text)));
      return;
    }
    const sel = getSelection();
    const text = sel && !sel.isCollapsed ? sel.toString() : '';
    const e = h('code');
    e.textContent = text || '​';
    document.execCommand('insertHTML', false, htmlOf(e) + (text ? '​' : ''));
  }

  private link(href: string | null): void {
    const a = this.closest('a');
    const sel = getSelection()!;
    if (a) {
      const r = document.createRange();
      r.selectNodeContents(a);
      sel.removeAllRanges();
      sel.addRange(r);
    }
    if (!href) {
      document.execCommand('unlink');
      return;
    }
    if (!isSafeUrl(href)) return;
    if (sel.isCollapsed) {
      const e = h('a');
      e.setAttribute('href', href);
      e.textContent = href;
      document.execCommand('insertHTML', false, htmlOf(e));
    } else {
      document.execCommand('createLink', false, href);
    }
  }

  // Chrome's insertUnorderedList nests the new list inside the paragraph it starts from
  // (<p><ul>...</ul></p>), and Enter on its last, empty item then nests a paragraph too. So blocks
  // become a list through insertHTML (one undo step, a clean top-level list); inside a list the
  // native command switches its kind or takes the items out of it.
  private list(kind: 'ul' | 'ol'): void {
    const sel = getSelection();
    if (!sel || !sel.rangeCount) return;
    const li = this.closest('li');
    if (li && this.el.contains(li)) {
      const off = li.parentElement?.tagName === kind.toUpperCase();
      document.execCommand(kind === 'ul' ? 'insertUnorderedList' : 'insertOrderedList');
      // Taken out of the list, the items are bare lines; make them paragraphs again.
      if (off && !this.closest('li')) document.execCommand('formatBlock', false, 'p');
      return;
    }
    const range = sel.getRangeAt(0);
    const blockAt = (node: Node): HTMLElement | null => {
      const e = (node.nodeType === Node.ELEMENT_NODE ? node : node.parentElement) as HTMLElement | null;
      const b = e?.closest(BLOCK_SELECTOR) as HTMLElement | null;
      return b && this.el.contains(b) && b !== this.el ? b : null;
    };
    const first = blockAt(range.startContainer);
    if (!first || /^(PRE|TD|TH)$/.test(first.tagName)) return;
    let last = blockAt(range.endContainer) ?? first;
    if (last.parentElement !== first.parentElement) last = first;
    const blocks: HTMLElement[] = [];
    for (let n: Element | null = first; n; n = n.nextElementSibling) {
      blocks.push(n as HTMLElement);
      if (n === last) break;
    }
    const items = blocks
      .map((b) => `<li>${(b.textContent ?? '').replace(ZWSP, '') || b.querySelector('img') ? b.innerHTML : '<br>'}</li>`)
      .join('');
    const r = document.createRange();
    r.setStartBefore(first);
    r.setEndAfter(blocks[blocks.length - 1]);
    sel.removeAllRanges();
    sel.addRange(r);
    document.execCommand('insertHTML', false, `<${kind}>${items}</${kind}>`);
  }

  private makeTask(checked: boolean): void {
    if (!this.closest('li')) this.list('ul');
    const li = this.closest('li');
    if (li) li.dataset.task = checked ? 'checked' : 'unchecked';
  }

  private toggleTask(): void {
    const li = this.closest('li');
    if (li && li.dataset.task) {
      delete li.dataset.task;
      return;
    }
    if (!li || li.parentElement?.tagName !== 'UL') this.list('ul');
    const now = this.closest('li');
    if (now) now.dataset.task = 'unchecked';
  }

  private clearTask(): void {
    const li = this.closest('li');
    if (li) delete li.dataset.task;
  }
}

export function createRichText(el: HTMLElement, toolbar: HTMLElement | null, ref: DotNetObjectReference, options: Options): RichText {
  return new RichText(el, toolbar, ref, options ?? {});
}
