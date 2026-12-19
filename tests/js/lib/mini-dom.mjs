// A small DOM for the browser modules' unit tests in Node (no jsdom): elements, text, fragments, attributes, dataset,
// the inline styles the rich text reader looks at, tables, innerHTML out, and a tolerant HTML parser in (DOMParser).
// It is not a browser: it builds the trees the tests describe, so the code under test is checked on what it does
// with a tree, hostile or not. install() puts document, Node and DOMParser on globalThis.

const VOID = new Set(['AREA', 'BASE', 'BR', 'COL', 'EMBED', 'HR', 'IMG', 'INPUT', 'LINK', 'META', 'SOURCE', 'TRACK', 'WBR']);
const RAW = new Set(['SCRIPT', 'STYLE', 'TEXTAREA', 'TITLE']);
const esc = (s, attr) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/\u00a0/g, '&nbsp;')
  .replace(/"/g, attr ? '&quot;' : '"');
const kebab = (k) => 'data-' + k.replace(/[A-Z]/g, (c) => '-' + c.toLowerCase());

class MiniNode {
  constructor(type) { this.nodeType = type; this.childNodes = []; this.parentNode = null; }
  get firstChild() { return this.childNodes[0] ?? null; }
  get children() { return this.childNodes.filter((n) => n.nodeType === 1); }
  appendChild(n) {
    if (n.nodeType === 11) { for (const c of [...n.childNodes]) this.appendChild(c); return n; }
    n.parentNode?.childNodes.splice(n.parentNode.childNodes.indexOf(n), 1);
    n.parentNode = this;
    this.childNodes.push(n);
    return n;
  }
  replaceChildren(...nodes) { for (const c of this.childNodes) c.parentNode = null; this.childNodes = []; for (const n of nodes) this.appendChild(n); }
  get textContent() { return this.childNodes.map((c) => c.textContent).join(''); }
  set textContent(v) { this.replaceChildren(new MiniText(String(v))); }
  get innerHTML() { return this.childNodes.map((c) => c.outerHTML).join(''); }
  querySelector(sel) {
    for (const c of this.children) {
      if (c.tagName === sel.toUpperCase()) return c;
      const d = c.querySelector(sel);
      if (d) return d;
    }
    return null;
  }
}

class MiniText extends MiniNode {
  constructor(text) { super(3); this.nodeValue = text; }
  get textContent() { return this.nodeValue; }
  get outerHTML() { return esc(this.nodeValue, false); }
}

class MiniFragment extends MiniNode { constructor() { super(11); } }

class MiniElement extends MiniNode {
  constructor(tag) {
    super(1);
    this.tagName = tag.toUpperCase();
    this.attrs = new Map();
    this.dataset = new Proxy({}, {
      get: (_, k) => (typeof k === 'string' ? this.getAttribute(kebab(k)) ?? undefined : undefined),
      set: (_, k, v) => { this.setAttribute(kebab(k), String(v)); return true; },
      deleteProperty: (_, k) => { this.removeAttribute(kebab(k)); return true; },
    });
  }
  getAttribute(n) { return this.attrs.has(n.toLowerCase()) ? this.attrs.get(n.toLowerCase()) : null; }
  setAttribute(n, v) { this.attrs.set(n.toLowerCase(), String(v)); }
  hasAttribute(n) { return this.attrs.has(n.toLowerCase()); }
  removeAttribute(n) { this.attrs.delete(n.toLowerCase()); }
  get alt() { return this.getAttribute('alt') ?? ''; }
  set alt(v) { this.setAttribute('alt', v); }
  get title() { return this.getAttribute('title') ?? ''; }
  set title(v) { this.setAttribute('title', v); }
  get start() { return Number(this.getAttribute('start') ?? 1) || 1; }
  set start(v) { this.setAttribute('start', v); }
  // The inline style, read from the attribute: just the properties the code under test reads.
  get style() {
    const st = {};
    for (const decl of (this.getAttribute('style') ?? '').split(';')) {
      const k = decl.indexOf(':');
      if (k < 0) continue;
      const name = decl.slice(0, k).trim().toLowerCase().replace(/-([a-z])/g, (_, c) => c.toUpperCase());
      st[name] = decl.slice(k + 1).trim();
    }
    return new Proxy(st, { get: (o, k) => o[k] ?? '' });
  }
  get outerHTML() {
    const tag = this.tagName.toLowerCase();
    const attrs = [...this.attrs].map(([k, v]) => ` ${k}="${esc(v, true)}"`).join('');
    return VOID.has(this.tagName) ? `<${tag}${attrs}>` : `<${tag}${attrs}>${this.innerHTML}</${tag}>`;
  }
  // Tables: enough for the reader (rows, cells) and the writer (createTHead, createTBody, insertRow, insertCell).
  get rows() {
    const out = [];
    const walk = (n) => { for (const c of n.children) { if (c.tagName === 'TR') out.push(c); else if (c.tagName !== 'TABLE') walk(c); } };
    walk(this);
    return out;
  }
  get cells() { return this.children.filter((c) => c.tagName === 'TD' || c.tagName === 'TH'); }
  createTHead() { return this.appendChild(new MiniElement('thead')); }
  createTBody() { return this.appendChild(new MiniElement('tbody')); }
  insertRow() { return this.appendChild(new MiniElement('tr')); }
  insertCell() { return this.appendChild(new MiniElement('td')); }
}

const ENTITIES = { amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", nbsp: '\u00a0' };
const decode = (s) => s.replace(/&(#x[0-9a-f]+|#\d+|[a-z]+);/gi, (m, e) => e[0] === '#'
  ? String.fromCodePoint(e[1] === 'x' || e[1] === 'X' ? parseInt(e.slice(2), 16) : Number(e.slice(1)))
  : ENTITIES[e.toLowerCase()] ?? m);

/** Parses HTML tolerantly into a <body>: unclosed tags close with their parent, stray end tags are ignored. */
export function parseHtml(html) {
  const body = new MiniElement('body');
  const stack = [body];
  const top = () => stack[stack.length - 1];
  const re = /<!--[\s\S]*?(?:-->|$)|<!(?:[^>]*)>|<\/([a-zA-Z][\w-]*)\s*>|<([a-zA-Z][\w-]*)((?:\s+[^\s=>/]+(?:\s*=\s*(?:"[^"]*"|'[^']*'|[^\s>]+))?)*)\s*\/?>/g;
  let at = 0;
  let m;
  while ((m = re.exec(html))) {
    if (m.index > at) top().appendChild(new MiniText(decode(html.slice(at, m.index))));
    at = re.lastIndex;
    if (m[1]) {
      const tag = m[1].toUpperCase();
      const k = stack.findLastIndex((e) => e.tagName === tag);
      if (k > 0) stack.length = k;
    } else if (m[2]) {
      const e = new MiniElement(m[2]);
      for (const a of m[3].matchAll(/([^\s=>/]+)(?:\s*=\s*("[^"]*"|'[^']*'|[^\s>]+))?/g)) {
        const v = a[2] ?? '';
        e.setAttribute(a[1], decode(/^["']/.test(v) ? v.slice(1, -1) : v));
      }
      top().appendChild(e);
      if (RAW.has(e.tagName)) {
        const end = html.toLowerCase().indexOf(`</${m[2].toLowerCase()}`, at);
        const stop = end < 0 ? html.length : end;
        e.appendChild(new MiniText(html.slice(at, stop)));
        at = re.lastIndex = end < 0 ? html.length : html.indexOf('>', end) + 1;
      } else if (!VOID.has(e.tagName)) {
        stack.push(e);
      }
    }
  }
  if (at < html.length) top().appendChild(new MiniText(decode(html.slice(at))));
  return body;
}

export function install() {
  globalThis.Node = { ELEMENT_NODE: 1, TEXT_NODE: 3, DOCUMENT_FRAGMENT_NODE: 11 };
  globalThis.document = {
    createElement: (t) => new MiniElement(t),
    createTextNode: (s) => new MiniText(s),
    createDocumentFragment: () => new MiniFragment(),
  };
  globalThis.DOMParser = class { parseFromString(html) { return { body: parseHtml(html) }; } };
}
