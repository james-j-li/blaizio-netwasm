// The rich text editor's document module (src/BlaizioNw.Browser/lib/ts/richText/doc.ts, TypeScript that Node runs
// with its types stripped): the URL checks, the reader that turns pasted or edited HTML into MdJson, and the writer
// that builds the DOM back, fed hostile input. The DOM is tests/js/lib/mini-dom.mjs.
// Run from the repo root: node --test tests/js/*.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { install, parseHtml } from './lib/mini-dom.mjs';

install();
const { isSafeUrl, isRemoteUrl, readDoc, sanitizeHtml, fragmentOf, htmlOf, parseJson, looksLikeMarkdown } =
  await import('../../src/BlaizioNw.Browser/lib/ts/richText/doc.ts');

const read = (html) => readDoc(parseHtml(html));

test('isSafeUrl lets through http(s), mailto, tel and scheme-less URLs only', () => {
  for (const u of ['https://example.com', 'HTTP://x', 'mailto:a@b.c', 'tel:+4612345', '/path', 'page.html', '#top', '?q=1', '//cdn.example/x', '']) {
    assert.equal(isSafeUrl(u), true, u);
  }
  for (const u of ['javascript:alert(1)', 'JaVaScRiPt:alert(1)', 'vbscript:msgbox(1)', 'data:text/html,<script>alert(1)</script>',
    'data:image/svg+xml;base64,PHN2Zz4=', 'file:///etc/passwd', 'blob:https://x/1', 'ftp://x', 'chrome://settings']) {
    assert.equal(isSafeUrl(u), false, u);
  }
});

test('isSafeUrl sees through the whitespace and control characters browsers drop', () => {
  for (const u of [' javascript:alert(1)', '\tjavascript:alert(1)', 'java\tscript:alert(1)', 'java\nscript:alert(1)', 'java\rscript:x',
    '\u0000javascript:x', 'javascript\u0000:x', '\u001fjavascript:x', 'jav\u007fascript:x', '  \n data:text/html,x']) {
    assert.equal(isSafeUrl(u), false, JSON.stringify(u));
  }
  // An entity is not decoded by setAttribute: "javascript&colon;" has no scheme, it is a relative path.
  assert.equal(isSafeUrl('javascript&colon;alert(1)'), true);
});

test('isRemoteUrl: http(s) and protocol-relative, however written', () => {
  for (const u of ['http://t.example/p.gif', 'HTTPS://t.example/p.gif', '//t.example/p.gif', '\\\\t.example/p.gif', '/\\t.example/p.gif',
    ' //t.example', '\t\nhttps://t.example', 'http:t.example/p.gif']) {
    assert.equal(isRemoteUrl(u), true, JSON.stringify(u));
  }
  for (const u of ['/img/a.png', 'a.png', './a.png', '#x', 'data:image/png;base64,AA==', 'mailto:a@b.c', '']) {
    assert.equal(isRemoteUrl(u), false, JSON.stringify(u));
  }
});

test('the reader drops scripts, styles, frames and form controls with their content', () => {
  const doc = read('<p>a<script>alert(1)</script><style>p{}</style><iframe src="https://x">f</iframe>b<svg><text>s</text></svg>'
    + '<template><img src=x onerror=alert(1)></template><button>btn</button><textarea>t</textarea><object>o</object><noscript>n</noscript>c</p>');
  assert.deepEqual(doc, [{ t: 'p', c: ['abc'] }]);
});

test('a link with an unsafe URL is only its text', () => {
  assert.deepEqual(read('<p><a href="javascript:alert(1)">click</a></p>'), [{ t: 'p', c: ['click'] }]);
  assert.deepEqual(read('<p><a href=" JAVA&#9;SCRIPT:alert(1)">x</a></p>'), [{ t: 'p', c: ['x'] }]);
  assert.deepEqual(read('<p><a href="data:text/html,hi">x</a></p>'), [{ t: 'p', c: ['x'] }]);
  // A safe one keeps its URL and title, and loses its handlers.
  assert.deepEqual(read('<p><a href="https://e.x/" title="T" onclick="steal()">x</a></p>'), [{ t: 'p', c: [{ t: 'a', href: 'https://e.x/', title: 'T', c: ['x'] }] }]);
});

test('pasted HTML comes out with the editor\'s elements only', () => {
  const out = sanitizeHtml('<div style="color:red" class="x" onmouseover="alert(1)"><p id="p">Hi <b onclick="x()">there</b>'
    + '<img src="javascript:alert(1)" onerror="alert(2)"><a href="vbscript:x" style="x">v</a></p></div>');
  assert.equal(out, '<p>Hi <strong>there</strong><img data-src="javascript:alert(1)" alt="">v</p>');
  assert.doesNotMatch(out, /\son[a-z]+=|\sstyle=|\sclass=|\sid=|\ssrc="javascript/);
});

test('pasted remote images are parked: their URL kept, nothing loaded', () => {
  const out = sanitizeHtml('<p>Hello<img src="https://t.example/open.gif?id=42" width="1" height="1" alt="">'
    + '<img src="//t.example/b.gif"><img src="/local/logo.png" alt="logo"></p>');
  assert.equal(out, '<p>Hello<img data-src="https://t.example/open.gif?id=42" alt=""><img data-src="//t.example/b.gif" alt="">'
    + '<img src="/local/logo.png" alt="logo"></p>');
  // A parked image reads back with its URL, so the Markdown keeps it.
  assert.deepEqual(read(out)[0].c[1], { t: 'img', src: 'https://t.example/open.gif?id=42', alt: '' });
});

test('a document the app sets loads its images; pasted blocks park them', () => {
  const blocks = parseJson(JSON.stringify([{ t: 'p', c: [{ t: 'b', c: [{ t: 'img', src: 'https://e.x/a.png', alt: 'a' }] }] },
    { t: 'quote', b: [{ t: 'p', c: [{ t: 'img', src: 'https://e.x/b.png', alt: 'b' }] }] }]));
  assert.equal(htmlOf(fragmentOf(blocks)), '<p><strong><img src="https://e.x/a.png" alt="a"></strong></p><blockquote><p><img src="https://e.x/b.png" alt="b"></p></blockquote>');
  assert.equal(htmlOf(fragmentOf(blocks, true)), '<p><strong><img data-src="https://e.x/a.png" alt="a"></strong></p><blockquote><p><img data-src="https://e.x/b.png" alt="b"></p></blockquote>');
});

test('the writer builds text as text: markup in the document stays inert', () => {
  const blocks = [{ t: 'p', c: ['<img src=x onerror=alert(1)>', { t: 'code', x: '</code><script>' }] },
    { t: 'code', lang: '"><script>', x: '<b>' }, { t: 'h', l: 99, c: ['big'] }, { t: 'raw', x: '<div>' }];
  assert.equal(htmlOf(fragmentOf(blocks)),
    '<p>&lt;img src=x onerror=alert(1)&gt;<code>&lt;/code&gt;&lt;script&gt;</code></p><pre data-lang="&quot;&gt;&lt;script&gt;">&lt;b&gt;</pre>'
    + '<h6>big</h6><div data-md-raw="">&lt;div&gt;</div>');
  // An unsafe link from the document is parked in data-href, not dropped.
  assert.equal(htmlOf(fragmentOf([{ t: 'p', c: [{ t: 'a', href: 'javascript:x', c: ['l'] }] }])), '<p><a data-href="javascript:x">l</a></p>');
});

test('broken or hostile JSON from C# is an empty document', () => {
  for (const j of ['', 'not json', '{"t":"p"}', 'null', '42', '"x"']) assert.deepEqual(parseJson(j), [], j);
});

test('inline styles: Google Docs\' normal-weight <b> is not bold; a heavy span is', () => {
  assert.deepEqual(read('<b style="font-weight:normal"><p>plain</p></b>'), [{ t: 'p', c: ['plain'] }]);
  assert.deepEqual(read('<p><span style="font-weight: 700; font-style: italic; text-decoration: line-through">x</span></p>'),
    [{ t: 'p', c: [{ t: 'b', c: [{ t: 'i', c: [{ t: 's', c: ['x'] }] }] }] }]);
  assert.deepEqual(read('<p>a<b> </b>b</p>'), [{ t: 'p', c: ['a b'] }]);
});

test('zero-width spaces go and no-break spaces become spaces', () => {
  assert.deepEqual(read('<p>a\u200bb&nbsp;c</p>'), [{ t: 'p', c: ['ab c'] }]);
});

test('lists, tasks, tables and code survive odd shapes', () => {
  // A list nested straight in a list belongs to the item before; a stray <p> in a list is dropped.
  assert.deepEqual(read('<ul><li data-task="checked">done</li><ul><li>nested</li></ul><p>stray</p></ul>'), [{
    t: 'ul', s: 1, tight: true, i: [{
      k: true,
      b: [{ t: 'p', c: ['done'] }, { t: 'ul', s: 1, tight: true, i: [{ k: null, b: [{ t: 'p', c: ['nested'] }] }] }],
    }],
  }]);
  assert.deepEqual(read('<ol start="-5"><li>x</li></ol>')[0].s, -5);
  // A ragged table and one with no rows.
  assert.deepEqual(read('<table><tr><th>a</th><th>b</th></tr><tr><td>1</td></tr><tr><td>1</td><td>2</td><td>3</td></tr></table>'), [{
    t: 'table', a: ['', ''], h: [['a'], ['b']], r: [[['1']], [['1'], ['2'], ['3']]],
  }]);
  assert.deepEqual(read('<table></table>'), [{ t: 'table', a: [], h: [], r: [] }]);
  assert.deepEqual(read('<pre data-lang="js">a<br>b<div>c</div></pre>'), [{ t: 'code', lang: 'js', x: 'a\nb\nc' }]);
});

test('deep nesting and long input do not break the reader', () => {
  const deep = '<span>'.repeat(3000) + 'x' + '</span>'.repeat(3000);
  assert.deepEqual(read('<p>' + deep + '</p>'), [{ t: 'p', c: ['x'] }]);
  const many = '<p>' + 'a<b>b</b>'.repeat(5000) + '</p>';
  assert.equal(read(many)[0].c.length, 10000);
  // Unclosed and stray tags.
  assert.deepEqual(read('<p>a<b>b<i>c</p></b></i></div>d'), [{ t: 'p', c: ['a', { t: 'b', c: ['b', { t: 'i', c: ['c'] }] }] }, { t: 'p', c: ['d'] }]);
});

test('looksLikeMarkdown spots Markdown, not prose', () => {
  for (const t of ['# Title', '- item', '1. one', '> quote', '```\ncode\n```', 'a **bold** word', 'see [x](https://e.x)', '| a | b |']) {
    assert.equal(looksLikeMarkdown(t), true, t);
  }
  for (const t of ['Hello there.', 'Price: 5 * 3 = 15', 'a - b', '']) assert.equal(looksLikeMarkdown(t), false, t);
});
