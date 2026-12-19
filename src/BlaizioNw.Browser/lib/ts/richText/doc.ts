// The rich text editor's document (richText.ts): MdJson <-> DOM, and the cleaning of pasted HTML. Pure functions over
// the DOM, with no imports, so tests/js/rich-text.test.mjs runs them in Node against a small DOM of its own.
//
// Reading (DOM -> MdJson) is tolerant: whatever a browser or a pasted page made becomes the editor's schema; scripts,
// styles and form controls are dropped, and a link or image with an unsafe URL loses it. Writing (MdJson -> DOM) uses
// createElement and textContent only, never HTML strings, and parks what must not run or load: an unsafe URL is kept in
// data-href / data-src instead of href / src, and so is a remote image when the blocks were pasted (a mail's tracking
// pixel would load the moment it is pasted).

export type Inline =
  | string
  | { t: 'b' | 'i' | 's'; c: Inline[] }
  | { t: 'code'; x: string }
  | { t: 'a'; href: string; title?: string; c: Inline[] }
  | { t: 'img'; src: string; alt: string; title?: string }
  | { t: 'br' };

export interface Item { k: boolean | null; b: Block[] }

export type Block =
  | { t: 'h'; l: number; c: Inline[] }
  | { t: 'p'; c: Inline[] }
  | { t: 'ul' | 'ol'; s: number; tight: boolean; i: Item[] }
  | { t: 'code'; lang: string | null; x: string }
  | { t: 'quote'; b: Block[] }
  | { t: 'table'; a: string[]; h: Inline[][]; r: Inline[][][] }
  | { t: 'hr' }
  | { t: 'raw'; x: string };

const INLINE = new Set([
  'B', 'STRONG', 'I', 'EM', 'S', 'STRIKE', 'DEL', 'CODE', 'A', 'IMG', 'BR', 'SPAN', 'U', 'FONT', 'SUB', 'SUP',
  'MARK', 'SMALL', 'ABBR', 'KBD', 'Q', 'CITE', 'LABEL', 'TIME', 'VAR', 'SAMP', 'INS', 'BIG', 'TT',
]);
const SKIP = new Set(['SCRIPT', 'STYLE', 'TEMPLATE', 'INPUT', 'BUTTON', 'SELECT', 'TEXTAREA', 'IFRAME', 'OBJECT', 'SVG', 'NOSCRIPT', 'META', 'LINK', 'HEAD', 'TITLE']);
export const ZWSP = /​/g;

/** The URLs a link or image may point at: http(s), mailto, tel, or no scheme. */
export function isSafeUrl(url: string): boolean {
  // eslint-disable-next-line no-control-regex
  const u = url.replace(/[\u0000-\u0020\u007f]/g, '');
  const m = /^([a-z][a-z0-9+.-]*):/i.exec(u);
  if (!m) return true;
  return ['http', 'https', 'mailto', 'tel'].includes(m[1].toLowerCase());
}

/** Whether a URL leaves the page's own site: http(s), or protocol-relative (//host, and \\host, which browsers read alike). */
export function isRemoteUrl(url: string): boolean {
  // eslint-disable-next-line no-control-regex
  const u = url.replace(/[\u0000-\u0020\u007f]/g, '');
  return /^(https?:|[\\/]{2})/i.test(u);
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

export function readBlocks(parent: Node): Block[] {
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

export function preText(e: HTMLElement): string {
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

export function h<K extends keyof HTMLElementTagNameMap>(tag: K): HTMLElementTagNameMap[K] {
  return document.createElement(tag);
}

/**
 * Appends inline content. With park, a remote image keeps its URL in data-src and does not load: the blocks were pasted,
 * and a pasted mail's images would tell its sender when and where it was read.
 */
export function appendInlines(parent: Node, inlines: Inline[] | undefined, park = false): void {
  for (const x of inlines ?? []) {
    if (typeof x === 'string') {
      parent.appendChild(document.createTextNode(x));
      continue;
    }
    switch (x.t) {
      case 'b': { const e = h('strong'); appendInlines(e, x.c, park); parent.appendChild(e); break; }
      case 'i': { const e = h('em'); appendInlines(e, x.c, park); parent.appendChild(e); break; }
      case 's': { const e = h('s'); appendInlines(e, x.c, park); parent.appendChild(e); break; }
      case 'code': { const e = h('code'); e.textContent = x.x; parent.appendChild(e); break; }
      case 'br': parent.appendChild(h('br')); break;
      case 'a': {
        const e = h('a');
        if (isSafeUrl(x.href)) e.setAttribute('href', x.href);
        else e.dataset.href = x.href;
        if (x.title) e.title = x.title;
        appendInlines(e, x.c, park);
        parent.appendChild(e);
        break;
      }
      case 'img': {
        const e = h('img');
        if (isSafeUrl(x.src) && !(park && isRemoteUrl(x.src))) e.setAttribute('src', x.src);
        else e.dataset.src = x.src;
        e.alt = x.alt ?? '';
        if (x.title) e.title = x.title;
        parent.appendChild(e);
        break;
      }
    }
  }
}

export function blockNode(b: Block, park = false): HTMLElement {
  switch (b.t) {
    case 'h': {
      const e = document.createElement('h' + Math.min(6, Math.max(1, b.l)));
      appendInlines(e, b.c, park);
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
          appendInlines(li, blocks[0].c, park);
          start = 1;
        }
        for (let k = start; k < blocks.length; k++) li.appendChild(blockNode(blocks[k], park));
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
      for (const c of b.b ?? []) e.appendChild(blockNode(c, park));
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
        appendInlines(th, cell, park);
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
          appendInlines(td, row[i], park);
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
      appendInlines(e, (b as { c?: Inline[] }).c, park);
      if (!e.firstChild) e.appendChild(h('br'));
      return e;
    }
  }
}

export function fragmentOf(blocks: Block[], park = false): DocumentFragment {
  const f = document.createDocumentFragment();
  for (const b of blocks) f.appendChild(blockNode(b, park));
  return f;
}

export function htmlOf(node: Node): string {
  const box = h('div');
  box.appendChild(node);
  return box.innerHTML;
}

export function parseJson(json: string): Block[] {
  try {
    const v = JSON.parse(json);
    return Array.isArray(v) ? v : [];
  } catch {
    return [];
  }
}

// ---- pasted HTML -------------------------------------------------------------------------------------

/** Pasted HTML rebuilt with the editor's elements only: no styles, scripts, classes or unsafe URLs, and remote images parked. */
export function sanitizeHtml(html: string): string {
  const doc = new DOMParser().parseFromString(html, 'text/html');
  const blocks = readBlocks(doc.body);
  return htmlOf(fragmentOf(blocks, true));
}

export function looksLikeMarkdown(text: string): boolean {
  return /(^|\n)\s{0,3}(#{1,6}\s|[-*+]\s+\S|\d+[.)]\s+\S|>\s|```|~~~|\|.*\|)/.test(text)
    || /\*\*[^*\n]+\*\*|__[^_\n]+__|`[^`\n]+`|\[[^\]\n]+\]\([^)\s]+\)|~~[^~\n]+~~/.test(text);
}
