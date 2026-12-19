// BzPlot's drawing surface (BlaizioNw.Plot.Browser). C# owns the data and decides, at each view,
// which level of detail and which vertices to draw; this module owns everything that runs per frame:
// the GPU buffers and the draw calls (WebGL2, or Canvas 2D where WebGL2 is missing), the axes, the
// gestures and the easing of the view. It tells C# about a new view once per frame at most ("v"),
// and C# answers inside that call (setDraw, fitY), so a frame never draws stale ranges.

// False where there is no page: publish-time prerendering runs the app in Node, with no window
// and a stub document. C# then makes a surface that does nothing; the browser makes the real one
// when the app hydrates.
export const hasPage = () => typeof window !== 'undefined' && typeof document !== 'undefined' && typeof document.createElement === 'function';

const surfaces = new Map();
let nextId = 1;

// For tests and benchmarks: the live surfaces, by id. Setting globalThis.bzPlot.prefer to 'canvas2d'
// before a plot is created draws it without WebGL.
globalThis.bzPlot = Object.assign(globalThis.bzPlot ?? {}, { surfaces });

// ---- pure helpers (exported for tests) ----------------------------------------------------------

/** A tick step of 1, 2 or 5 times a power of ten, near `range / count`. */
export function niceStep(range, count) {
  const raw = range / Math.max(1, count);
  if (!(raw > 0) || !isFinite(raw)) return 1;
  const p = Math.pow(10, Math.floor(Math.log10(raw)));
  const f = raw / p;
  return (f < 1.5 ? 1 : f < 3.5 ? 2 : f < 7.5 ? 5 : 10) * p;
}

/** Number ticks in [min, max], about `count` of them. */
export function numberTicks(min, max, count) {
  const step = niceStep(max - min, count);
  const k0 = Math.ceil(min / step - 1e-9);
  const ticks = [];
  for (let k = k0; k * step <= max + step * 1e-9 && ticks.length < 1000; k++) {
    // k * step, without the float noise (0.6000000000000001) that would reach the labels.
    ticks.push(k === 0 ? 0 : parseFloat((k * step).toPrecision(12)));
  }
  return { step, ticks };
}

/** A number written for a tick `step` apart from its neighbours: 1.5k, 2.25M, 0.004. */
export function formatNumber(v, step) {
  if (v === 0) return '0';
  const a = Math.max(Math.abs(v), Math.abs(step));
  if (a >= 1e4) {
    const [u, suffix] = a >= 1e12 ? [1e12, 'T'] : a >= 1e9 ? [1e9, 'G'] : a >= 1e6 ? [1e6, 'M'] : [1e3, 'k'];
    const d = Math.max(0, Math.min(6, -Math.floor(Math.log10(step / u) + 1e-9)));
    return (v / u).toFixed(d) + suffix;
  }
  const d = Math.max(0, Math.min(10, -Math.floor(Math.log10(step) + 1e-9)));
  return v.toFixed(d);
}

const SEC = 1000, MIN = 60 * SEC, HOUR = 60 * MIN, DAY = 24 * HOUR;
const TIME_STEPS = [
  1, 2, 5, 10, 20, 50, 100, 200, 500,
  SEC, 2 * SEC, 5 * SEC, 10 * SEC, 15 * SEC, 30 * SEC,
  MIN, 2 * MIN, 5 * MIN, 10 * MIN, 15 * MIN, 30 * MIN,
  HOUR, 2 * HOUR, 3 * HOUR, 6 * HOUR, 12 * HOUR,
  DAY, 2 * DAY, 7 * DAY, 14 * DAY,
];
const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const pad2 = (n) => String(n).padStart(2, '0');

/**
 * Time ticks (Unix ms, UTC) in [min, max], about `count` of them: whole milliseconds up to weeks, then
 * calendar months and years. Each tick has its label.
 */
export function timeTicks(min, max, count) {
  const want = (max - min) / Math.max(1, count);
  const ticks = [];
  let step = TIME_STEPS.find((s) => s >= want);
  if (step !== undefined) {
    // Days and weeks start at midnight UTC; smaller steps are multiples of themselves.
    const first = Math.ceil(min / step) * step;
    for (let t = first, i = 0; t <= max && i < 1000; i++, t = first + i * step) ticks.push(t);
    return { step, ticks, labels: ticks.map((t) => timeLabel(t, step)) };
  }
  // Months: 1, 2, 3, 6; then years: 1, 2, 5, 10...
  const months = [1, 2, 3, 6].find((m) => m * 30.44 * DAY >= want);
  if (months !== undefined) {
    const d = new Date(min);
    let y = d.getUTCFullYear(), m = Math.ceil(d.getUTCMonth() / months) * months;
    for (let i = 0; i < 1000; i++) {
      const t = Date.UTC(y + Math.floor(m / 12), m % 12, 1);
      if (t > max) break;
      if (t >= min) ticks.push(t);
      m += months;
    }
    return { step: months * 30.44 * DAY, ticks, labels: ticks.map((t) => timeLabel(t, months * 30 * DAY)) };
  }
  const years = Math.max(1, niceStep(want / (365.25 * DAY), 1));
  const y0 = Math.ceil(new Date(min).getUTCFullYear() / years) * years;
  for (let y = y0, i = 0; i < 1000; i++, y += years) {
    const t = Date.UTC(y, 0, 1);
    if (t > max) break;
    if (t >= min) ticks.push(t);
  }
  return { step: years * 365.25 * DAY, ticks, labels: ticks.map((t) => String(new Date(t).getUTCFullYear())) };
}

function timeLabel(t, step) {
  const d = new Date(t);
  if (step >= 360 * DAY) return String(d.getUTCFullYear());
  if (step >= 28 * DAY) return d.getUTCMonth() === 0 ? String(d.getUTCFullYear()) : MONTHS[d.getUTCMonth()];
  if (step >= DAY) return `${MONTHS[d.getUTCMonth()]} ${d.getUTCDate()}`;
  const hm = `${pad2(d.getUTCHours())}:${pad2(d.getUTCMinutes())}`;
  if (step >= MIN) return hm === '00:00' ? `${MONTHS[d.getUTCMonth()]} ${d.getUTCDate()}` : hm;
  if (step >= SEC || d.getUTCMilliseconds() === 0) return `${hm}:${pad2(d.getUTCSeconds())}`;
  return `${pad2(d.getUTCSeconds())}.${String(d.getUTCMilliseconds()).padStart(3, '0')}`;
}

/** Keeps a view's span between `minSpan` and `maxSpan` and its range overlapping [lo, hi]. */
export function clampRange(a, b, lo, hi, minSpan, maxSpan) {
  let w = b - a;
  if (w < minSpan) { const c = (a + b) / 2; a = c - minSpan / 2; b = c + minSpan / 2; w = minSpan; }
  if (w > maxSpan) { const c = (a + b) / 2; a = c - maxSpan / 2; b = c + maxSpan / 2; w = maxSpan; }
  // At least a tenth of the view stays on the data.
  const margin = w * 0.9;
  if (b < lo + w - margin) { b = lo + w - margin; a = b - w; }
  if (a > hi - w + margin) { a = hi - w + margin; b = a + w; }
  return [a, b];
}

// ---- colours ---------------------------------------------------------------------------------------

/** oklch (L 0..1, C, h degrees) to sRGB in 0..1, clamped. */
export function oklchToRgb(l, c, h) {
  const a = c * Math.cos((h * Math.PI) / 180), b = c * Math.sin((h * Math.PI) / 180);
  const l_ = (l + 0.3963377774 * a + 0.2158037573 * b) ** 3;
  const m_ = (l - 0.1055613458 * a - 0.0638541728 * b) ** 3;
  const s_ = (l - 0.0894841775 * a - 1.291485548 * b) ** 3;
  const lin = [
    4.0767416621 * l_ - 3.3077115913 * m_ + 0.2309699292 * s_,
    -1.2684380046 * l_ + 2.6097574011 * m_ - 0.3413193965 * s_,
    -0.0041960863 * l_ - 0.7034186147 * m_ + 1.707614701 * s_,
  ];
  return lin.map((v) => Math.min(1, Math.max(0, v <= 0.0031308 ? 12.92 * v : 1.055 * Math.pow(v, 1 / 2.4) - 0.055)));
}

/** A computed CSS colour (rgb(), rgba() or oklch(), as browsers write them) as [r, g, b, a] in 0..1; null for others. */
export function parseColor(value) {
  const m = /^(rgba?|oklch)\(\s*([^)]*)\)$/i.exec(value.trim());
  if (!m) return null;
  const parts = m[2].split(/[\s,/]+/).filter(Boolean);
  const num = (p, scale) => (p.endsWith('%') ? (parseFloat(p) / 100) * scale : parseFloat(p));
  const alpha = parts.length > 3 ? num(parts[3], 1) : 1;
  if (m[1].toLowerCase() === 'oklch') {
    const [r, g, b] = oklchToRgb(num(parts[0], 1), num(parts[1], 0.4), parts[2] === 'none' ? 0 : parseFloat(parts[2]));
    return [r, g, b, alpha];
  }
  return [num(parts[0], 255) / 255, num(parts[1], 255) / 255, num(parts[2], 255) / 255, alpha];
}

let probeCtx = null;
/**
 * Any CSS colour the page understands (var() resolved by `el`) as [r, g, b, a] in 0..1. The usual
 * computed forms are parsed; anything else is painted on a 1×1 canvas and read back (slower).
 */
function rgba(color, el) {
  let value = color;
  if (color.includes('var(') || !parseColor(color)) {
    el.style.color = color;
    value = getComputedStyle(el).color;
  }
  const parsed = parseColor(value);
  if (parsed && parsed.every((v) => Number.isFinite(v))) return parsed;
  if (!probeCtx) {
    const c = document.createElement('canvas');
    c.width = c.height = 1;
    probeCtx = c.getContext('2d', { willReadFrequently: true });
  }
  probeCtx.clearRect(0, 0, 1, 1);
  probeCtx.fillStyle = '#000';
  probeCtx.fillStyle = value;
  probeCtx.fillRect(0, 0, 1, 1);
  const d = probeCtx.getImageData(0, 0, 1, 1).data;
  return [d[0] / 255, d[1] / 255, d[2] / 255, d[3] / 255];
}
const css = ([r, g, b, a], alpha = 1) => `rgba(${Math.round(r * 255)},${Math.round(g * 255)},${Math.round(b * 255)},${a * alpha})`;

// ---- WebGL2 ---------------------------------------------------------------------------------------

const LINE_VS = `#version 300 es
in vec2 a_p0;
in vec2 a_p1;
uniform vec2 u_off;
uniform vec2 u_scale;
uniform vec2 u_size;
uniform float u_width;
out float v_d;
void main() {
  vec2 p0 = (a_p0 + u_off) * u_scale;
  vec2 p1 = (a_p1 + u_off) * u_scale;
  vec2 d = p1 - p0;
  float len = length(d);
  vec2 dir = len > 1e-4 ? d / len : vec2(1.0, 0.0);
  vec2 n = vec2(-dir.y, dir.x);
  float hw = u_width * 0.5 + 1.0;
  // A triangle strip of 4: (start, -), (start, +), (end, -), (end, +).
  int c = gl_VertexID;
  float t = c >= 2 ? 1.0 : 0.0;
  float s = (c == 1 || c == 3) ? 1.0 : -1.0;
  vec2 p = (t < 0.5 ? p0 - dir * u_width * 0.5 : p1 + dir * u_width * 0.5) + n * s * hw;
  v_d = s * hw;
  gl_Position = vec4(p / u_size * 2.0 - 1.0, 0.0, 1.0);
}`;
const LINE_FS = `#version 300 es
precision highp float;
uniform vec4 u_color;
uniform float u_width;
in float v_d;
out vec4 o;
void main() {
  float a = clamp(u_width * 0.5 + 0.5 - abs(v_d), 0.0, 1.0);
  o = vec4(u_color.rgb, 1.0) * u_color.a * a;
}`;
const AREA_VS = `#version 300 es
in vec2 a_p0;
in vec2 a_p1;
uniform vec2 u_off;
uniform vec2 u_scale;
uniform vec2 u_size;
uniform float u_base;
out float v_t;
void main() {
  vec2 p0 = (a_p0 + u_off) * u_scale;
  vec2 p1 = (a_p1 + u_off) * u_scale;
  float b = (u_base + u_off.y) * u_scale.y;
  // A triangle strip of 4: (x0, base), (x0, y0), (x1, base), (x1, y1).
  int c = gl_VertexID;
  vec2 p = c == 0 ? vec2(p0.x, b) : c == 1 ? p0 : c == 2 ? vec2(p1.x, b) : p1;
  v_t = clamp(abs(p.y - b) / u_size.y, 0.0, 1.0);
  gl_Position = vec4(p / u_size * 2.0 - 1.0, 0.0, 1.0);
}`;
const AREA_FS = `#version 300 es
precision highp float;
uniform vec4 u_color;
in float v_t;
out vec4 o;
void main() {
  float a = mix(0.04, 0.32, v_t);
  o = vec4(u_color.rgb, 1.0) * a;
}`;
const BAR_VS = `#version 300 es
in vec2 a_p0;
uniform vec2 u_off;
uniform vec2 u_scale;
uniform vec2 u_size;
uniform float u_base;
uniform float u_barPx;
void main() {
  vec2 p = (a_p0 + u_off) * u_scale;
  float b = (u_base + u_off.y) * u_scale.y;
  int c = gl_VertexID;
  float x = c >= 2 ? p.x + u_barPx * 0.5 : p.x - u_barPx * 0.5;
  float y = (c == 1 || c == 3) ? p.y : b;
  gl_Position = vec4(vec2(x, y) / u_size * 2.0 - 1.0, 0.0, 1.0);
}`;
const BAR_FS = `#version 300 es
precision highp float;
uniform vec4 u_color;
out vec4 o;
void main() { o = vec4(u_color.rgb, 1.0) * u_color.a * 0.85; }`;
const POINT_VS = `#version 300 es
in vec2 a_p0;
in float a_g;
uniform vec2 u_off;
uniform vec2 u_scale;
uniform vec2 u_size;
uniform float u_point;
uniform uint u_hidden;
uniform vec4 u_colors[16];
out vec4 v_color;
void main() {
  vec2 p = (a_p0 + u_off) * u_scale;
  uint g = uint(a_g);
  bool hidden = g < 32u && ((u_hidden >> g) & 1u) == 1u;
  gl_Position = hidden ? vec4(2.0, 2.0, 2.0, 1.0) : vec4(p / u_size * 2.0 - 1.0, 0.0, 1.0);
  gl_PointSize = hidden ? 0.0 : u_point + 1.0;
  v_color = u_colors[int(g) & 15];
}`;
const POINT_FS = `#version 300 es
precision highp float;
uniform float u_point;
in vec4 v_color;
out vec4 o;
void main() {
  float r = length(gl_PointCoord * 2.0 - 1.0) * (u_point + 1.0) * 0.5;
  float a = clamp(u_point * 0.5 + 0.5 - r, 0.0, 1.0);
  o = vec4(v_color.rgb, 1.0) * v_color.a * 0.8 * a;
}`;

const GRID_VS = `#version 300 es
in vec2 a_p0;
uniform vec2 u_size;
void main() { gl_Position = vec4(a_p0.x / u_size.x * 2.0 - 1.0, 1.0 - a_p0.y / u_size.y * 2.0, 0.0, 1.0); }`;
const GRID_FS = `#version 300 es
precision highp float;
uniform vec4 u_color;
out vec4 o;
void main() { o = vec4(u_color.rgb, 1.0) * u_color.a; }`;

function program(gl, vs, fs) {
  const p = gl.createProgram();
  for (const [type, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
    const s = gl.createShader(type);
    gl.shaderSource(s, src);
    gl.compileShader(s);
    if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error('BzPlot shader: ' + gl.getShaderInfoLog(s));
    gl.attachShader(p, s);
  }
  gl.linkProgram(p);
  if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error('BzPlot program: ' + gl.getProgramInfoLog(p));
  const u = {};
  const n = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS);
  for (let i = 0; i < n; i++) {
    const name = gl.getActiveUniform(p, i).name.replace(/\[0\]$/, '');
    u[name] = gl.getUniformLocation(p, name);
  }
  return { p, u, a0: gl.getAttribLocation(p, 'a_p0'), a1: gl.getAttribLocation(p, 'a_p1'), ag: gl.getAttribLocation(p, 'a_g') };
}

/** Vertex storage and draw calls on WebGL2. */
class GlBackend {
  /** The context starts in start(): until then stores only keep their counts, and draws draw nothing. */
  constructor(canvas) {
    this.canvas = canvas;
    this.gl = null;
    this.kind = 'webgl2';
  }

  get ready() { return this.gl !== null; }

  start() {
    const canvas = this.canvas;
    const gl = canvas.getContext('webgl2', { antialias: false, alpha: true, premultipliedAlpha: true, preserveDrawingBuffer: false, powerPreference: 'high-performance' });
    if (!gl) throw new Error('no webgl2');
    // Programs are compiled on first use: a page of line charts never compiles the scatter one.
    const sources = { line: [LINE_VS, LINE_FS], area: [AREA_VS, AREA_FS], bar: [BAR_VS, BAR_FS], point: [POINT_VS, POINT_FS], gridProgram: [GRID_VS, GRID_FS] };
    for (const [name, [vs, fs]] of Object.entries(sources)) {
      let compiled = null;
      Object.defineProperty(this, name, { get: () => (compiled ??= program(gl, vs, fs)) });
    }
    this.gridProgram; // the grid draws in every chart: compile it now, so a broken context falls back at once
    this.gridBuffer = gl.createBuffer();
    this.vao = gl.createVertexArray();
    gl.enable(gl.BLEND);
    gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
    this.gl = gl;
  }

  /**
   * A growable buffer: `count` items of `bytes` each, keeping the first `keep`. With nothing to keep,
   * the buffer is made on the first write: a big level that no view has drawn yet (C# uploads those a
   * chunk at a time, when drawn) costs no GPU memory, and allocating it would hold up the first frame.
   */
  reserve(store, count, keep, bytes) {
    if (store.buf && store.capacity >= count) {
      store.count = count;
      return;
    }
    if (store.buf && keep > 0) this.grow(store, count, keep, bytes);
    else this.release(store);
    store.count = count;
  }

  grow(store, count, keep, bytes) {
    const gl = this.gl;
    const capacity = Math.max(count, Math.floor(store.capacity * 1.5) || 0, 1024);
    const buf = gl.createBuffer();
    gl.bindBuffer(gl.COPY_WRITE_BUFFER, buf);
    gl.bufferData(gl.COPY_WRITE_BUFFER, capacity * bytes, gl.DYNAMIC_DRAW);
    if (store.buf && keep > 0) {
      gl.bindBuffer(gl.COPY_READ_BUFFER, store.buf);
      gl.copyBufferSubData(gl.COPY_READ_BUFFER, gl.COPY_WRITE_BUFFER, 0, 0, Math.min(keep, store.count) * bytes);
    }
    if (store.buf) gl.deleteBuffer(store.buf);
    store.buf = buf;
    store.capacity = capacity;
  }

  write(store, from, data, bytes) {
    const gl = this.gl;
    if (!gl) return; // not started: the Canvas 2D copy has it, and start() replays it
    if (!store.buf) this.grow(store, store.count, 0, bytes);
    gl.bindBuffer(gl.ARRAY_BUFFER, store.buf);
    gl.bufferSubData(gl.ARRAY_BUFFER, from * bytes, data);
  }

  release(store) {
    if (store.buf) this.gl.deleteBuffer(store.buf);
    store.buf = null;
    store.capacity = store.count = 0;
  }

  begin(width, height, clip) {
    const gl = this.gl;
    gl.viewport(0, 0, width, height);
    gl.disable(gl.SCISSOR_TEST);
    gl.clearColor(0, 0, 0, 0);
    gl.clear(gl.COLOR_BUFFER_BIT);
    gl.bindVertexArray(this.vao);
  }

  /** Grid lines: (x0, y0, x1, y1) in device px from the top left, in one colour. */
  grid(lines, color, width, height) {
    const gl = this.gl, p = this.gridProgram;
    if (lines.length === 0) return;
    gl.disable(gl.SCISSOR_TEST);
    gl.viewport(0, 0, width, height);
    gl.useProgram(p.p);
    gl.uniform2f(p.u.u_size, width, height);
    gl.uniform4fv(p.u.u_color, color);
    gl.bindBuffer(gl.ARRAY_BUFFER, this.gridBuffer);
    gl.bufferData(gl.ARRAY_BUFFER, lines, gl.STREAM_DRAW);
    gl.enableVertexAttribArray(p.a0);
    gl.vertexAttribPointer(p.a0, 2, gl.FLOAT, false, 8, 0);
    gl.vertexAttribDivisor(p.a0, 0);
    gl.drawArrays(gl.LINES, 0, lines.length / 2);
    gl.disableVertexAttribArray(p.a0);
  }

  /** Draws one series' vertices [first, first + count) of `store` in the rect r (device px, y up). */
  draw(s, store, groups, first, count, r, view, dpr) {
    const gl = this.gl;
    if (count <= 0 || !store.buf) return 0;
    gl.enable(gl.SCISSOR_TEST);
    gl.viewport(r.x, r.y, r.w, r.h);
    gl.scissor(r.x, r.y, r.w, r.h);
    const sx = r.w / (view.x1 - view.x0), sy = r.h / (view.y1 - view.y0);
    const off = [s.origin - view.x0, -view.y0];
    const use = (prog) => {
      gl.useProgram(prog.p);
      gl.uniform2f(prog.u.u_off, off[0], off[1]);
      gl.uniform2f(prog.u.u_scale, sx, sy);
      gl.uniform2f(prog.u.u_size, r.w, r.h);
      return prog;
    };
    const pair = (prog) => {
      gl.bindBuffer(gl.ARRAY_BUFFER, store.buf);
      gl.enableVertexAttribArray(prog.a0);
      gl.vertexAttribPointer(prog.a0, 2, gl.FLOAT, false, 8, first * 8);
      gl.vertexAttribDivisor(prog.a0, 1);
      if (prog.a1 >= 0) {
        gl.enableVertexAttribArray(prog.a1);
        gl.vertexAttribPointer(prog.a1, 2, gl.FLOAT, false, 8, first * 8 + 8);
        gl.vertexAttribDivisor(prog.a1, 1);
      }
    };
    const unpair = (prog) => {
      gl.disableVertexAttribArray(prog.a0);
      if (prog.a1 >= 0) gl.disableVertexAttribArray(prog.a1);
    };
    const color = s.rgba[0];
    let drawn = 0;
    if (s.kind === 'area' && count > 1) {
      const p = use(this.area);
      gl.uniform1f(p.u.u_base, s.baseline);
      gl.uniform4fv(p.u.u_color, color);
      pair(p);
      gl.drawArraysInstanced(gl.TRIANGLE_STRIP, 0, 4, count - 1);
      unpair(p);
      drawn += count;
    }
    if ((s.kind === 'line' || s.kind === 'area') && count > 1) {
      const p = use(this.line);
      gl.uniform1f(p.u.u_width, s.lineWidth * dpr);
      gl.uniform4fv(p.u.u_color, color);
      pair(p);
      gl.drawArraysInstanced(gl.TRIANGLE_STRIP, 0, 4, count - 1);
      unpair(p);
      drawn += count;
    } else if (s.kind === 'bar') {
      const p = use(this.bar);
      gl.uniform1f(p.u.u_base, s.baseline);
      gl.uniform4fv(p.u.u_color, color);
      // Bars share the width: 80% of the space per bar, at least one device pixel.
      const span = s.barSpan ?? 1;
      gl.uniform1f(p.u.u_barPx, Math.max(1, Math.min(64 * dpr, span * sx * 0.8)));
      pair(p);
      gl.drawArraysInstanced(gl.TRIANGLE_STRIP, 0, 4, count);
      unpair(p);
      drawn += count;
    } else if (s.kind === 'scatter') {
      const p = use(this.point);
      gl.uniform1f(p.u.u_point, s.pointSize * dpr);
      gl.uniform1ui(p.u.u_hidden, s.hiddenGroups >>> 0);
      const colors = new Float32Array(64);
      for (let i = 0; i < 16; i++) colors.set(s.rgba[i % s.rgba.length], i * 4);
      gl.uniform4fv(p.u.u_colors, colors);
      gl.bindBuffer(gl.ARRAY_BUFFER, store.buf);
      gl.enableVertexAttribArray(p.a0);
      gl.vertexAttribPointer(p.a0, 2, gl.FLOAT, false, 8, first * 8);
      gl.vertexAttribDivisor(p.a0, 0);
      if (groups.buf) {
        gl.bindBuffer(gl.ARRAY_BUFFER, groups.buf);
        gl.enableVertexAttribArray(p.ag);
        gl.vertexAttribPointer(p.ag, 1, gl.UNSIGNED_BYTE, false, 1, first);
      } else {
        gl.disableVertexAttribArray(p.ag);
        gl.vertexAttrib1f(p.ag, 0);
      }
      gl.drawArrays(gl.POINTS, 0, count);
      gl.disableVertexAttribArray(p.a0);
      if (groups.buf) gl.disableVertexAttribArray(p.ag);
      drawn += count;
    }
    return drawn;
  }

  destroy() {
    this.gl?.getExtension('WEBGL_lose_context')?.loseContext();
  }
}

/** The same on a 2D canvas, for browsers without WebGL2: slower, but it draws. */
class CanvasBackend {
  constructor(canvas) {
    this.ctx = canvas.getContext('2d');
    this.kind = 'canvas2d';
  }

  get ready() { return true; }

  /** As GlBackend.reserve: with nothing to keep, the array is made on the first write. */
  reserve(store, count, keep, bytes) {
    if (store.data && store.capacity >= count) {
      store.count = count;
      return;
    }
    if (store.data && keep > 0) this.grow(store, count, keep, bytes);
    else this.release(store);
    store.count = count;
  }

  grow(store, count, keep, bytes) {
    const Type = bytes === 1 ? Uint8Array : Float32Array;
    const per = bytes === 1 ? 1 : 2;
    const capacity = Math.max(count, Math.floor(store.capacity * 1.5) || 0, 1024);
    const data = new Type(capacity * per);
    if (store.data && keep > 0) data.set(store.data.subarray(0, Math.min(keep, store.count) * per));
    store.data = data;
    store.capacity = capacity;
  }

  write(store, from, data, bytes) {
    if (!store.data) this.grow(store, store.count, 0, bytes);
    store.data.set(data, from * (bytes === 1 ? 1 : 2));
  }

  release(store) {
    store.data = null;
    store.capacity = store.count = 0;
  }

  begin(width, height) {
    this.ctx.setTransform(1, 0, 0, 1, 0, 0);
    this.ctx.clearRect(0, 0, width, height);
    this.height = height;
  }

  grid(lines, color) {
    const ctx = this.ctx;
    ctx.strokeStyle = css(color);
    ctx.lineWidth = 1;
    ctx.beginPath();
    for (let i = 0; i + 3 < lines.length; i += 4) {
      ctx.moveTo(lines[i], lines[i + 1]);
      ctx.lineTo(lines[i + 2], lines[i + 3]);
    }
    ctx.stroke();
  }

  draw(s, store, groups, first, count, r, view, dpr) {
    if (count <= 0 || !store.data) return 0;
    const ctx = this.ctx, d = store.data;
    const sx = r.w / (view.x1 - view.x0), sy = r.h / (view.y1 - view.y0);
    const ox = s.origin - view.x0;
    // Device pixels, y down: the rect's top in canvas terms is height - (r.y + r.h).
    const top = this.height - r.y - r.h;
    const X = (i) => r.x + (d[i * 2] + ox) * sx;
    const Y = (i) => top + r.h - (d[i * 2 + 1] - view.y0) * sy;
    ctx.save();
    ctx.beginPath();
    ctx.rect(r.x, top, r.w, r.h);
    ctx.clip();
    const color = css(s.rgba[0]);
    if (s.kind === 'scatter') {
      const size = s.pointSize * dpr;
      for (let i = first; i < first + count; i++) {
        const g = groups.data ? groups.data[i] : 0;
        if (g < 32 && (s.hiddenGroups >>> g) & 1) continue;
        ctx.fillStyle = css(s.rgba[g % s.rgba.length], 0.8);
        ctx.fillRect(X(i) - size / 2, Y(i) - size / 2, size, size);
      }
    } else if (s.kind === 'bar') {
      const w = Math.max(1, Math.min(64 * dpr, (s.barSpan ?? 1) * sx * 0.8));
      const base = top + r.h - (s.baseline - view.y0) * sy;
      ctx.fillStyle = css(s.rgba[0], 0.85);
      for (let i = first; i < first + count; i++) ctx.fillRect(X(i) - w / 2, Math.min(base, Y(i)), w, Math.abs(Y(i) - base));
    } else {
      ctx.beginPath();
      ctx.moveTo(X(first), Y(first));
      for (let i = first + 1; i < first + count; i++) ctx.lineTo(X(i), Y(i));
      if (s.kind === 'area') {
        const base = top + r.h - (s.baseline - view.y0) * sy;
        ctx.save();
        ctx.lineTo(X(first + count - 1), base);
        ctx.lineTo(X(first), base);
        ctx.closePath();
        ctx.fillStyle = css(s.rgba[0], 0.18);
        ctx.fill();
        ctx.restore();
        ctx.beginPath();
        ctx.moveTo(X(first), Y(first));
        for (let i = first + 1; i < first + count; i++) ctx.lineTo(X(i), Y(i));
      }
      ctx.strokeStyle = color;
      ctx.lineWidth = s.lineWidth * dpr;
      // Round joins cost the most to raster; the frames before WebGL takes over use plain ones.
      ctx.lineJoin = this.quick ? 'miter' : 'round';
      ctx.stroke();
    }
    ctx.restore();
    return count;
  }

  destroy() {}
}

// ---- the surface ----------------------------------------------------------------------------------

const NAV_HEIGHT = 44;
const NAV_GAP = 10;

class Surface {
  constructor(host) {
    this.id = nextId++;
    this.host = host;
    this.stage = host.parentElement ?? host;
    this.send = null;
    this.config = { x: { kind: 'number' }, y: { kind: 'number' }, zoomBoth: false, navigator: false };
    this.series = [];
    this.view = { x0: 0, x1: 1, y0: 0, y1: 1 };
    this.target = null; // { x0, x1, y0, y1, tau } while easing
    this.yTarget = null;
    this.extent = null;
    this.markers = [];
    this.pointer = null; // { px, py } in stage CSS px while hovering
    this.box = null; // box zoom rectangle while dragging
    this.drag = null;
    this.touches = new Map();
    this.dirty = true;
    this.sentKey = '';
    this.frame = 0;
    this.stats = { frames: 0, since: performance.now(), cpu: 0, vertices: 0, gaps: 0, gapMs: 0 };

    this.probe = document.createElement('span');
    this.probe.style.display = 'none';
    this.glCanvas = document.createElement('canvas');
    this.front = document.createElement('canvas');
    host.replaceChildren(this.glCanvas, this.front, this.probe);
    try {
      if (globalThis.bzPlot.prefer === 'canvas2d') throw new Error('no webgl2');
      this.backend = new GlBackend(this.glCanvas);
      // WebGL starts after the first frame, which Canvas 2D draws (see below); without that, now.
      if (globalThis.bzPlot.warm === false) this.backend.start();
    } catch (e) {
      // A canvas that got a WebGL context cannot give a 2D one: draw on a fresh canvas.
      if (String(e?.message) !== 'no webgl2') console.warn('BzPlot: WebGL2 failed, drawing with Canvas 2D.', e);
      const fresh = document.createElement('canvas');
      this.glCanvas.replaceWith(fresh);
      this.glCanvas = fresh;
      this.backend = new CanvasBackend(fresh);
    }
    host.dataset.backend = this.backend.kind;
    this.frontCtx = this.front.getContext('2d');
    if (this.backend.kind === 'webgl2' && !this.backend.ready) {
      // A WebGL canvas is slow to show its first frame: making the context, compiling the shaders for
      // the GPU on first use and setting up the canvas's first present (without a GPU, 60 to 150 ms).
      // So the first frames draw with Canvas 2D, WebGL starts after the first one, and once a fence
      // says its work is done, the WebGL canvas takes over.
      // Those frames draw on the axes' canvas, under the axes: one canvas to show, not two.
      this.glCanvas.style.visibility = 'hidden';
      this.warm = { backend: Object.assign(new CanvasBackend(this.front), { quick: true }), sync: null, since: performance.now() };
    }

    this.resize();
    // A ResizeObserver reports once on observe, right after the first draw and before it is painted:
    // resizing then (to the same size) would clear that frame, so only a real change redraws.
    this.observer = new ResizeObserver(() => { if (this.resize()) this.invalidate(); });
    this.observer.observe(host);
    this.themeObserver = new MutationObserver(() => { this.recolor(); this.invalidate(); });
    this.themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: ['class', 'style', 'data-theme'] });
    this.listen();
    this.recolor();
    this.invalidate();
  }

  // -- from C# --

  configure(json) {
    this.config = Object.assign(this.config, JSON.parse(json));
    this.layout();
    this.invalidate();
  }

  setSeries(slot, json) {
    const prev = this.series[slot];
    const s = Object.assign(prev ?? { levels: [], groups: {}, draw: { level: 0, first: 0, count: 0 } }, JSON.parse(json));
    s.rgba = s.colors.map((c) => rgba(c, this.probe));
    this.series[slot] = s;
    this.invalidate();
  }

  removeSeries(slot) {
    const s = this.series[slot];
    if (!s) return;
    for (const l of s.levels) if (l) this.backend.release(l);
    this.backend.release(s.groups);
    this.series[slot] = undefined;
    while (this.series.length && !this.series[this.series.length - 1]) this.series.pop();
    this.invalidate();
  }

  reserve(slot, level, vertices, keep) {
    const s = this.series[slot];
    const store = (s.levels[level] ??= { buf: null, data: null, capacity: 0, count: 0 });
    this.backend.reserve(store, vertices, keep, 8);
    this.filled = false;
    if (level === 0 && s.grouped) this.backend.reserve(s.groups, vertices, keep, 1);
    if (this.warm) {
      this.warm.backend.reserve((store.warm ??= { data: null, capacity: 0, count: 0 }), vertices, keep, 8);
      if (level === 0 && s.grouped) this.warm.backend.reserve((s.groups.warm ??= { data: null, capacity: 0, count: 0 }), vertices, keep, 1);
    }
    // A full upload (nothing kept at level 0) starts the levels over; the ones it reserves count.
    s.levelCount = level === 0 && keep === 0 ? 1 : Math.max(s.levelCount ?? 1, level + 1);
  }

  write(slot, level, from, xy) {
    // xy is a view of .NET's memory: used here and never kept.
    const store = this.series[slot].levels[level];
    this.backend.write(store, from, xy, 8);
    if (this.warm) this.warm.backend.write(store.warm, from, xy, 8);
    this.invalidate();
  }

  writeGroups(slot, from, groups) {
    const s = this.series[slot];
    this.backend.write(s.groups, from, groups, 1);
    if (this.warm) this.warm.backend.write(s.groups.warm, from, groups, 1);
    this.invalidate();
  }

  setDraw(slot, level, first, count) {
    const s = this.series[slot];
    if (!s) return;
    const d = s.draw;
    if (d.level !== level || d.first !== first || d.count !== count) {
      d.level = level; d.first = first; d.count = count;
      this.dirty = true;
    }
  }

  setExtent(x0, x1, y0, y1) {
    this.extent = { x0, x1, y0, y1 };
    // Bars: the x span per bar from the extent and the first level's count (an average spacing).
    for (const s of this.series) if (s && s.kind === 'bar') s.barSpan = (x1 - x0) / Math.max(1, (s.levels[0]?.count ?? 1) - 1);
    this.invalidate();
  }

  setView(x0, x1, y0, y1, ms) {
    const v = this.clampView({ x0, x1, y0, y1 });
    if (ms > 0 && this.drawnOnce) {
      this.target = { ...v, tau: ms / 3 };
      this.yTarget = null;
    } else {
      this.view = v;
      this.target = null;
      this.yTarget = null;
    }
    this.invalidate();
  }

  fitY(y0, y1, ms) {
    if (this.target) {
      this.target.y0 = y0; this.target.y1 = y1;
    } else if (ms > 0 && this.drawnOnce) {
      if (!this.yTarget || this.yTarget.y0 !== y0 || this.yTarget.y1 !== y1) this.yTarget = { y0, y1, tau: ms / 3 };
    } else {
      this.view.y0 = y0; this.view.y1 = y1;
    }
    this.invalidate();
  }

  /** C# has work for idle moments: send it 'w' in tasks of their own after the first frame, until it says it is done. */
  setBackgroundWork(pending) {
    this.background = pending;
    if (pending && this.drawnOnce) this.scheduleBackground();
  }

  scheduleBackground() {
    if (this.backgroundPending || !this.background || this.destroyed) return;
    this.backgroundPending = true;
    setTimeout(() => {
      this.backgroundPending = false;
      if (!this.background || this.destroyed || !this.send) return;
      this.send('w');
      this.scheduleBackground();
    }, 0);
  }

  setMarkers(xySlot) {
    this.markers = [];
    for (let i = 0; i + 2 < xySlot.length; i += 3) this.markers.push({ x: xySlot[i], y: xySlot[i + 1], slot: xySlot[i + 2] });
    this.dirty = true;
    this.schedule();
  }

  destroy() {
    cancelAnimationFrame(this.raf);
    clearTimeout(this.reportTimer);
    this.observer.disconnect();
    this.themeObserver.disconnect();
    this.unlisten?.();
    this.destroyed = true;
    this.endWarm();
    for (const s of this.series) if (s) { for (const l of s.levels) if (l) this.backend.release(l); this.backend.release(s.groups); }
    this.backend.destroy();
    this.host.replaceChildren();
    surfaces.delete(this.id);
  }

  // -- layout --

  /** Sizes the canvases to the host; false when nothing changed. */
  resize() {
    const r = this.host.getBoundingClientRect();
    const dpr = Math.min(3, window.devicePixelRatio || 1);
    const width = Math.max(1, Math.round(r.width)), height = Math.max(1, Math.round(r.height));
    if (width === this.width && height === this.height && dpr === this.dpr) return false;
    this.dpr = dpr;
    this.width = width;
    this.height = height;
    for (const c of [this.glCanvas, this.front]) {
      // Setting a canvas's size, even to the same value, clears it: only when it changes.
      c.width = Math.round(width * dpr);
      c.height = Math.round(height * dpr);
      c.style.width = width + 'px';
      c.style.height = height + 'px';
    }
    this.layout();
    return true;
  }

  layout() {
    const nav = this.config.navigator ? NAV_HEIGHT + NAV_GAP : 0;
    const left = this.axisWidth ?? 48;
    const bottom = 26 + (this.config.x.label ? 16 : 0);
    const top = 10;
    const right = 14;
    this.plot = { x: left, y: top, w: Math.max(10, this.width - left - right), h: Math.max(10, this.height - top - bottom - nav) };
    this.nav = this.config.navigator ? { x: left, y: this.height - NAV_HEIGHT - 2, w: this.plot.w, h: NAV_HEIGHT } : null;
  }

  recolor() {
    const style = getComputedStyle(this.stage);
    const pick = (name, fallback) => style.getPropertyValue(name).trim() || fallback;
    this.colors = {
      axis: pick('--muted-foreground', '#6b7280'),
      grid: pick('--border', '#e5e7eb'),
      text: pick('--foreground', '#111827'),
      bg: pick('--background', '#ffffff'),
      gridRgba: rgba(pick('--border', '#e5e7eb'), this.probe),
      ring: pick('--ring', pick('--primary', '#6366f1')),
      font: style.fontFamily || 'system-ui, sans-serif',
    };
    for (const s of this.series) if (s) s.rgba = s.colors.map((c) => rgba(c, this.probe));
  }

  // -- the view --

  clampView(v) {
    const e = this.extent;
    if (!e) return v;
    const ew = Math.max(e.x1 - e.x0, 1e-12), eh = Math.max(e.y1 - e.y0, 1e-12);
    const [x0, x1] = clampRange(v.x0, v.x1, e.x0, e.x1, ew * 1e-7, ew * 1.5);
    let [y0, y1] = [v.y0, v.y1];
    if (this.config.zoomBoth) [y0, y1] = clampRange(v.y0, v.y1, e.y0, e.y1, eh * 1e-7, eh * 1.5);
    return { x0, x1, y0, y1 };
  }

  /** Moves the view by a gesture (no easing): `axes` 'x', 'y' or 'xy'. */
  move(next, axes) {
    this.view = this.clampView(next);
    this.target = null;
    if (axes.includes('y')) this.yTarget = null;
    this.interacted(axes);
    this.invalidate();
  }

  interacted(axes) {
    const key = 'i,' + axes;
    if (this.lastInteraction !== key || performance.now() - this.lastInteractionAt > 250) {
      this.lastInteraction = key;
      this.lastInteractionAt = performance.now();
      this.send?.(key);
    }
  }

  /** Zooms the target view by `factor` around the data point (cx, cy). */
  zoomAt(factor, cx, cy, axes) {
    const base = this.target ?? this.view;
    const v = { ...base };
    if (axes.includes('x')) { v.x0 = cx - (cx - base.x0) * factor; v.x1 = cx + (base.x1 - cx) * factor; }
    if (axes.includes('y')) { v.y0 = cy - (cy - base.y0) * factor; v.y1 = cy + (base.y1 - cy) * factor; }
    const c = this.clampView(v);
    this.target = { ...c, tau: 55 };
    if (!axes.includes('y')) { this.target.y0 = (this.yTarget ?? base).y0; this.target.y1 = (this.yTarget ?? base).y1; }
    this.interacted(axes);
    this.invalidate();
  }

  toData(px, py) {
    const p = this.plot, v = this.view;
    return [v.x0 + ((px - p.x) / p.w) * (v.x1 - v.x0), v.y1 - ((py - p.y) / p.h) * (v.y1 - v.y0)];
  }

  zone(px, py) {
    const p = this.plot;
    if (this.nav && py >= this.nav.y - 4 && px >= this.nav.x && px <= this.nav.x + this.nav.w) return 'nav';
    if (px >= p.x && px <= p.x + p.w && py >= p.y && py <= p.y + p.h) return 'plot';
    if (px < p.x && py >= p.y && py <= p.y + p.h) return 'y';
    if (py > p.y + p.h && px >= p.x && px <= p.x + p.w) return 'x';
    return null;
  }

  // -- gestures --

  listen() {
    const el = this.stage;
    const local = (e) => { const r = this.host.getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top]; };
    const on = (type, fn, opts) => { el.addEventListener(type, fn, opts); return () => el.removeEventListener(type, fn, opts); };
    const offs = [];

    offs.push(on('wheel', (e) => {
      const [px, py] = local(e);
      const zone = this.zone(px, py);
      if (!zone || zone === 'nav') return;
      e.preventDefault();
      const [cx, cy] = this.toData(px, py);
      const dy = e.deltaMode === 1 ? e.deltaY * 16 : e.deltaMode === 2 ? e.deltaY * 400 : e.deltaY;
      const dx = e.deltaMode === 1 ? e.deltaX * 16 : e.deltaX;
      if (Math.abs(dx) > Math.abs(dy) && zone !== 'y') {
        // A sideways swipe pans.
        const base = this.target ?? this.view;
        const shift = (dx / this.plot.w) * (base.x1 - base.x0);
        const c = this.clampView({ ...base, x0: base.x0 + shift, x1: base.x1 + shift });
        this.target = { ...c, tau: 40 };
        this.interacted('x');
        this.invalidate();
        return;
      }
      const factor = Math.exp(Math.max(-1, Math.min(1, dy * 0.0025)));
      const axes = zone === 'y' ? 'y' : zone === 'x' ? 'x' : this.config.zoomBoth || e.ctrlKey && e.shiftKey ? 'xy' : e.altKey ? 'y' : 'x';
      this.zoomAt(factor, cx, cy, axes);
    }, { passive: false }));

    offs.push(on('pointerdown', (e) => {
      const [px, py] = local(e);
      const zone = this.zone(px, py);
      if (!zone || e.button > 0) return;
      el.setPointerCapture?.(e.pointerId);
      this.touches.set(e.pointerId, [px, py]);
      if (this.touches.size === 2) {
        // Two fingers: pinch from here.
        const [[ax, ay], [bx, by]] = [...this.touches.values()];
        this.drag = { kind: 'pinch', dist: Math.hypot(bx - ax, by - ay), mid: this.toData((ax + bx) / 2, (ay + by) / 2), view: { ...this.view } };
        return;
      }
      if (zone === 'nav') {
        const v = this.view, n = this.nav, e2 = this.extent;
        if (!e2) return;
        const toX = (x) => e2.x0 + ((x - n.x) / n.w) * (e2.x1 - e2.x0);
        const bx0 = n.x + ((v.x0 - e2.x0) / (e2.x1 - e2.x0)) * n.w, bx1 = n.x + ((v.x1 - e2.x0) / (e2.x1 - e2.x0)) * n.w;
        const edge = Math.abs(px - bx0) < 6 ? 'l' : Math.abs(px - bx1) < 6 ? 'r' : px > bx0 && px < bx1 ? 'move' : 'jump';
        if (edge === 'jump') {
          const w = v.x1 - v.x0, c = toX(px);
          this.move({ ...v, x0: c - w / 2, x1: c + w / 2 }, 'x');
        }
        this.drag = { kind: 'nav', edge: edge === 'jump' ? 'move' : edge, startX: px, view: { ...this.view }, toX };
        return;
      }
      this.drag = { kind: e.shiftKey ? 'box' : 'pan', zone, startX: px, startY: py, view: { ...this.view }, moved: false };
      this.box = null;
      this.pointer = null;
      this.send?.('l');
    }));

    offs.push(on('pointermove', (e) => {
      const [px, py] = local(e);
      if (this.touches.has(e.pointerId)) this.touches.set(e.pointerId, [px, py]);
      const d = this.drag;
      if (!d) {
        if (e.pointerType === 'touch') return;
        this.pointer = this.zone(px, py) === 'plot' ? { px, py } : null;
        this.hoverDirty = true;
        this.dirty = true;
        this.schedule();
        return;
      }
      if (d.kind === 'pinch' && this.touches.size >= 2) {
        const [[ax, ay], [bx, by]] = [...this.touches.values()];
        const f = d.dist / Math.max(10, Math.hypot(bx - ax, by - ay));
        const [cx, cy] = d.mid, v = d.view;
        const axes = this.config.zoomBoth ? 'xy' : 'x';
        const next = { ...v, x0: cx - (cx - v.x0) * f, x1: cx + (v.x1 - cx) * f };
        if (axes === 'xy') { next.y0 = cy - (cy - v.y0) * f; next.y1 = cy + (v.y1 - cy) * f; }
        this.move(next, axes);
        return;
      }
      if (d.kind === 'nav') {
        const dx = d.toX(px) - d.toX(d.startX), v = d.view;
        if (d.edge === 'move') this.move({ ...this.view, x0: v.x0 + dx, x1: v.x1 + dx }, 'x');
        else if (d.edge === 'l') this.move({ ...this.view, x0: Math.min(v.x0 + dx, v.x1 - (v.x1 - v.x0) * 0.001) }, 'x');
        else this.move({ ...this.view, x1: Math.max(v.x1 + dx, v.x0 + (v.x1 - v.x0) * 0.001) }, 'x');
        return;
      }
      if (Math.abs(px - d.startX) + Math.abs(py - d.startY) > 3) d.moved = true;
      if (!d.moved) return;
      if (d.kind === 'box') {
        const p = this.plot, both = this.config.zoomBoth;
        const x0 = Math.max(p.x, Math.min(d.startX, px)), x1 = Math.min(p.x + p.w, Math.max(d.startX, px));
        const y0 = both ? Math.max(p.y, Math.min(d.startY, py)) : p.y, y1 = both ? Math.min(p.y + p.h, Math.max(d.startY, py)) : p.y + p.h;
        this.box = { x0, x1, y0, y1 };
        this.dirty = true;
        this.schedule();
        return;
      }
      const v = d.view, p = this.plot;
      const dx = ((px - d.startX) / p.w) * (v.x1 - v.x0), dy = ((py - d.startY) / p.h) * (v.y1 - v.y0);
      const axes = d.zone === 'y' ? 'y' : d.zone === 'x' ? 'x' : this.config.zoomBoth ? 'xy' : 'x';
      const next = { ...this.view };
      if (axes.includes('x')) { next.x0 = v.x0 - dx; next.x1 = v.x1 - dx; }
      if (axes.includes('y')) { next.y0 = v.y0 + dy; next.y1 = v.y1 + dy; }
      this.move(next, axes);
    }));

    const end = (e) => {
      this.touches.delete(e.pointerId);
      const d = this.drag;
      if (!d) return;
      if (d.kind === 'pinch' && this.touches.size > 0) return;
      this.drag = null;
      if (d.kind === 'box' && this.box) {
        const b = this.box;
        this.box = null;
        if (b.x1 - b.x0 > 4) {
          const [x0, y1] = this.toData(b.x0, b.y0), [x1, y0] = this.toData(b.x1, b.y1);
          const both = this.config.zoomBoth;
          this.target = { ...this.clampView({ x0, x1, y0: both ? y0 : this.view.y0, y1: both ? y1 : this.view.y1 }), tau: 70 };
          this.interacted(both ? 'xy' : 'x');
        }
        this.invalidate();
      }
    };
    offs.push(on('pointerup', end));
    offs.push(on('pointercancel', end));
    offs.push(on('pointerleave', () => {
      if (this.drag) return;
      this.pointer = null;
      this.hoverDirty = true;
      this.dirty = true;
      this.schedule();
    }));
    offs.push(on('dblclick', (e) => {
      const [px, py] = local(e);
      if (this.zone(px, py)) this.send?.('r');
    }));
    offs.push(on('keydown', (e) => {
      const v = this.target ?? this.view, w = v.x1 - v.x0;
      const c = (v.x0 + v.x1) / 2, cy = (v.y0 + v.y1) / 2;
      const axes = this.config.zoomBoth ? 'xy' : 'x';
      let handled = true;
      switch (e.key) {
        case 'ArrowLeft': this.target = { ...this.clampView({ ...v, x0: v.x0 - w * 0.15, x1: v.x1 - w * 0.15 }), tau: 50 }; this.interacted('x'); break;
        case 'ArrowRight': this.target = { ...this.clampView({ ...v, x0: v.x0 + w * 0.15, x1: v.x1 + w * 0.15 }), tau: 50 }; this.interacted('x'); break;
        case '+': case '=': this.zoomAt(1 / 1.5, c, cy, axes); break;
        case '-': case '_': this.zoomAt(1.5, c, cy, axes); break;
        case '0': case 'Home': this.send?.('r'); break;
        default: handled = false;
      }
      if (handled) { e.preventDefault(); this.invalidate(); }
    }));
    this.unlisten = () => offs.forEach((off) => off());
  }

  // -- frames --

  invalidate() {
    this.dirty = true;
    this.schedule();
  }

  schedule() {
    if (!this.raf) this.raf = requestAnimationFrame((t) => this.tick(t));
  }

  tick(now) {
    this.raf = 0;
    const dt = this.lastTick ? Math.min(64, now - this.lastTick) : 16;
    this.lastTick = now;
    let animating = false;

    // Ease toward the target view.
    if (this.target) {
      const t = this.target, k = 1 - Math.exp(-dt / t.tau);
      const v = this.view;
      for (const key of ['x0', 'x1', 'y0', 'y1']) v[key] += (t[key] - v[key]) * k;
      const done = Math.abs(t.x0 - v.x0) + Math.abs(t.x1 - v.x1) < (t.x1 - t.x0) * 1e-4 && Math.abs(t.y0 - v.y0) + Math.abs(t.y1 - v.y1) < Math.abs(t.y1 - t.y0) * 1e-4;
      if (done) { Object.assign(v, { x0: t.x0, x1: t.x1, y0: t.y0, y1: t.y1 }); this.target = null; } else animating = true;
      this.dirty = true;
    } else if (this.yTarget) {
      const t = this.yTarget, k = 1 - Math.exp(-dt / t.tau), v = this.view;
      v.y0 += (t.y0 - v.y0) * k; v.y1 += (t.y1 - v.y1) * k;
      if (Math.abs(t.y0 - v.y0) + Math.abs(t.y1 - v.y1) < Math.abs(t.y1 - t.y0) * 1e-4) { v.y0 = t.y0; v.y1 = t.y1; this.yTarget = null; } else animating = true;
      this.dirty = true;
    }

    // Tell C# about a new view (it answers with what to draw and, maybe, a y to fit).
    const v = this.view, p = this.plot;
    const key = `${v.x0},${v.x1},${v.y0},${v.y1},${p.w},${p.h}`;
    if (key !== this.sentKey && this.send) {
      this.sentKey = key;
      this.send(`v,${v.x0},${v.x1},${v.y0},${v.y1},${p.w},${p.h},${this.width},${this.height}`);
      if (this.yTarget || this.target) animating = true;
    }
    if (this.hoverDirty && this.send) {
      this.hoverDirty = false;
      if (this.pointer) {
        const [x, y] = this.toData(this.pointer.px, this.pointer.py);
        this.send(`h,${x},${y},${this.pointer.px},${this.pointer.py}`);
      } else {
        this.send('l');
      }
    }

    if (this.dirty) {
      this.dirty = false;
      const t0 = performance.now();
      const vertices = this.draw();
      if (!this.drawnOnce) {
        // For benchmarks: the first draw, and the next frame (by when it has been painted).
        performance.mark('bzplot:first-draw');
        requestAnimationFrame(() => performance.mark('bzplot:first-frame'));
      }
      // After the first frame is on screen (not before: it must not wait for this).
      if (!this.warm) { if (this.drawnOnce) this.scheduleFill(); else requestAnimationFrame(() => this.scheduleFill()); }
      if (!this.drawnOnce) requestAnimationFrame(() => this.scheduleBackground());
      this.drawnOnce = true;
      const s = this.stats;
      s.frames++;
      s.cpu += performance.now() - t0;
      s.vertices = vertices;
      // Frames per second from the gaps between consecutive frames, not counting idle time.
      if (this.lastDraw && now - this.lastDraw < 100) { s.gaps++; s.gapMs += now - this.lastDraw; }
      this.lastDraw = now;
    }
    this.report(now);
    if (this.warm) { this.pollWarm(); animating = true; }
    if (animating || this.dirty) this.schedule();
  }

  report(now) {
    const s = this.stats;
    const elapsed = now - s.since;
    if (elapsed < 500) {
      // Report sooner after drawing stops, so the numbers describe the last burst of frames.
      if (s.frames > 0 && !this.target && !this.yTarget && !this.drag) {
        clearTimeout(this.reportTimer);
        this.reportTimer = setTimeout(() => this.report(performance.now()), 520 - elapsed);
      }
      return;
    }
    if (s.frames > 0 && this.send) {
      const fps = s.gaps > 0 ? (s.gaps * 1000) / s.gapMs : 0;
      this.send(`s,${fps.toFixed(1)},${(s.cpu / s.frames).toFixed(2)},${s.vertices}`);
    }
    s.frames = 0;
    s.cpu = 0;
    s.gaps = 0;
    s.gapMs = 0;
    s.since = now;
  }

  // -- drawing --

  draw() {
    const v = this.view;
    if (!(v.x1 > v.x0) || !(v.y1 > v.y0)) return 0;
    const ticks = this.ticks();
    const warm = this.warm;
    if (warm) {
      // Canvas 2D strokes every vertex on the CPU: past a few hundred thousand, show WebGL as it is.
      let total = 0;
      for (const s of this.series) if (s?.visible) total += s.draw.count;
      if (warm.ready || total > 200_000 || performance.now() - warm.since > 3000) {
        if (!this.backend.ready) this.startGl();
        this.endWarm();
      }
    }
    let vertices = this.drawWith(this.backend, (store) => store, ticks);
    if (this.warm) {
      vertices = Math.max(vertices, this.drawWith(this.warm.backend, (store) => store?.warm, ticks));
      const gl = this.backend.gl;
      if (gl && !this.warm.sync) { this.warm.sync = gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0); gl.flush(); }
      // Start WebGL once this frame is on screen.
      if (!gl && !this.warm.starting) { this.warm.starting = true; requestAnimationFrame(() => setTimeout(() => { if (this.warm) { this.startGl(); this.invalidate(); } })); }
    }
    // While warming, the data is already on the axes' canvas: draw the axes over it, not over a clear one.
    this.drawAxes(ticks, !this.warm);
    return vertices;
  }

  /** Whether the GL work so far is done (then the next draw shows WebGL). Polled each frame while warming. */
  pollWarm() {
    const w = this.warm, gl = this.backend.gl;
    if (!w?.sync || w.ready) return;
    if (gl.getSyncParameter(w.sync, gl.SYNC_STATUS) === gl.SIGNALED) { w.ready = true; this.dirty = true; }
  }

  /**
   * Starts WebGL and gives it what has been written so far, from the Canvas 2D copies. If WebGL fails,
   * the Canvas 2D canvas becomes the chart's for good.
   */
  startGl() {
    const gl = this.backend;
    try {
      gl.start();
    } catch (e) {
      if (String(e?.message) !== 'no webgl2') console.warn('BzPlot: WebGL2 failed, drawing with Canvas 2D.', e);
      // A canvas that tried for a WebGL context cannot give a 2D one: draw on a fresh canvas.
      this.warm = null;
      const fresh = document.createElement('canvas');
      fresh.style.cssText = this.glCanvas.style.cssText;
      fresh.style.visibility = '';
      fresh.width = this.glCanvas.width;
      fresh.height = this.glCanvas.height;
      this.glCanvas.replaceWith(fresh);
      this.glCanvas = fresh;
      this.backend = new CanvasBackend(fresh);
      this.host.dataset.backend = this.backend.kind;
      for (const s of this.series) {
        if (!s) continue;
        for (const store of [...s.levels, s.groups]) if (store?.warm) { Object.assign(store, store.warm); store.warm = null; }
      }
      return;
    }
    for (const s of this.series) {
      if (!s) continue;
      for (const store of [...s.levels, s.groups]) {
        const copy = store?.warm;
        if (!copy?.data || !(store.count > 0)) continue;
        const bytes = store === s.groups ? 1 : 8;
        gl.write(store, 0, copy.data.subarray(0, store.count * (bytes === 1 ? 1 : 2)), bytes);
      }
    }
  }

  /** Shows the WebGL canvas and drops the Canvas 2D one (in the same task as a GL draw, so they swap in one paint). */
  endWarm() {
    const w = this.warm;
    if (!w) return;
    this.warm = null;
    if (w.sync) this.backend.gl.deleteSync(w.sync);
    this.glCanvas.style.visibility = '';
    for (const s of this.series) if (s) { for (const l of s.levels) if (l) l.warm = null; s.groups.warm = null; }
  }

  /**
   * Right after the first frame, makes the GPU buffers that no view has needed yet (see
   * GlBackend.reserve), one per task: zooming in then only uploads a chunk or two of vertices,
   * rather than also waiting for tens of megabytes of buffer to be made mid-gesture.
   */
  scheduleFill() {
    if (this.filled || this.fillPending || this.destroyed || !this.backend.gl) return;
    this.fillPending = true;
    setTimeout(() => {
      this.fillPending = false;
      if (this.destroyed) return;
      for (const s of this.series) {
        if (!s) continue;
        for (const store of [...s.levels, s.groups]) {
          if (store && !store.buf && store.count > 0) {
            this.backend.grow(store, store.count, 0, store === s.groups ? 1 : 8);
            this.scheduleFill();
            return;
          }
        }
      }
      this.filled = true;
    }, 0);
  }

  drawWith(b, pick, ticks) {
    if (!b.ready) return 0;
    const dpr = this.dpr, p = this.plot, v = this.view;
    const W = this.glCanvas.width, H = this.glCanvas.height;
    const rect = (r) => ({ x: Math.round(r.x * dpr), y: Math.round(H - (r.y + r.h) * dpr), w: Math.max(1, Math.round(r.w * dpr)), h: Math.max(1, Math.round(r.h * dpr)) });
    b.begin(W, H);
    b.grid(this.gridLines(ticks), this.colors.gridRgba, W, H);
    let vertices = 0;
    const pr = rect(p);
    for (const s of this.series) {
      if (!s || !s.visible) continue;
      const d = s.draw, store = pick(s.levels[d.level]);
      if (!store) continue;
      const count = Math.min(d.count, store.count - d.first);
      vertices += b.draw(s, store, pick(s.groups) ?? {}, d.first, count, pr, v, dpr);
    }
    if (this.nav && this.extent) {
      const nr = rect(this.nav), e = this.extent;
      for (const s of this.series) {
        if (!s || !s.visible || s.kind === 'scatter') continue;
        // The coarsest level that still has a few vertices per pixel.
        let level = (s.levelCount ?? 1) - 1;
        while (level > 0 && (s.levels[level]?.count ?? 0) < this.nav.w * dpr * 2) level--;
        const store = pick(s.levels[level]);
        if (store) b.draw({ ...s, kind: s.kind === 'bar' ? 'area' : s.kind, lineWidth: 1 }, store, pick(s.groups) ?? {}, 0, store.count, nr, e, dpr);
      }
    }
    return vertices;
  }

  /** The ticks of both axes at the current view; widens the left margin when y's labels need it. */
  ticks() {
    const p = this.plot, v = this.view, cfg = this.config, front = this.frontCtx;
    front.font = `11px ${this.colors.font}`;
    const yt = cfg.y.kind === 'time' ? timeTicks(v.y0, v.y1, Math.max(2, p.h / 48)) : numberTicks(v.y0, v.y1, Math.max(2, p.h / 48));
    yt.labels ??= yt.ticks.map((t) => formatNumber(t, yt.step));
    const widest = yt.labels.reduce((m, l) => Math.max(m, front.measureText(l).width), 0);
    const want = Math.ceil(Math.max(36, widest + 14 + (cfg.y.label ? 16 : 0)));
    if (Math.abs(want - (this.axisWidth ?? 48)) > 6 || want > (this.axisWidth ?? 48)) {
      this.axisWidth = want;
      this.layout();
      this.sentKey = '';
      this.dirty = true;
      this.schedule();
    }
    const xt = cfg.x.kind === 'time' ? timeTicks(v.x0, v.x1, Math.max(2, p.w / 110)) : numberTicks(v.x0, v.x1, Math.max(2, p.w / 90));
    xt.labels ??= xt.ticks.map((t) => formatNumber(t, xt.step));
    const px = this.plot;
    yt.at = yt.ticks.map((t) => Math.round(px.y + px.h - ((t - v.y0) / (v.y1 - v.y0)) * px.h) + 0.5);
    xt.at = xt.ticks.map((t) => Math.round(px.x + ((t - v.x0) / (v.x1 - v.x0)) * px.w) + 0.5);
    return { x: xt, y: yt };
  }

  /** The grid behind the series, and the navigator's frame, as device-pixel lines. */
  gridLines(ticks) {
    const p = this.plot, d = this.dpr, out = [];
    const line = (x0, y0, x1, y1) => out.push(x0 * d, y0 * d, x1 * d, y1 * d);
    for (const y of ticks.y.at) if (y >= p.y - 1 && y <= p.y + p.h + 1) line(p.x, y, p.x + p.w, y);
    for (const x of ticks.x.at) if (x >= p.x - 1 && x <= p.x + p.w + 1) line(x, p.y, x, p.y + p.h);
    line(p.x, p.y + p.h + 0.5, p.x + p.w, p.y + p.h + 0.5);
    const n = this.nav;
    if (n) {
      line(n.x + 0.5, n.y + 0.5, n.x + n.w - 0.5, n.y + 0.5);
      line(n.x + n.w - 0.5, n.y + 0.5, n.x + n.w - 0.5, n.y + n.h - 0.5);
      line(n.x + n.w - 0.5, n.y + n.h - 0.5, n.x + 0.5, n.y + n.h - 0.5);
      line(n.x + 0.5, n.y + n.h - 0.5, n.x + 0.5, n.y + 0.5);
    }
    return new Float32Array(out);
  }

  drawAxes(ticks, clear = true) {
    const dpr = this.dpr, p = this.plot, v = this.view, c = this.colors, cfg = this.config;
    const front = this.frontCtx;
    front.setTransform(1, 0, 0, 1, 0, 0);
    if (clear) front.clearRect(0, 0, this.front.width, this.front.height);
    front.setTransform(dpr, 0, 0, dpr, 0, 0);
    front.font = `11px ${c.font}`;
    front.fillStyle = c.axis;
    front.textAlign = 'right';
    front.textBaseline = 'middle';
    ticks.y.at.forEach((y, i) => {
      if (y >= p.y - 1 && y <= p.y + p.h + 1) front.fillText(ticks.y.labels[i], p.x - 8, y);
    });
    front.textAlign = 'center';
    front.textBaseline = 'top';
    ticks.x.at.forEach((x, i) => {
      if (x >= p.x - 1 && x <= p.x + p.w + 1) front.fillText(ticks.x.labels[i], x, p.y + p.h + 7);
    });

    if (cfg.x.label) {
      front.textAlign = 'center';
      front.fillText(cfg.x.label, p.x + p.w / 2, p.y + p.h + 23);
    }
    if (cfg.y.label) {
      front.save();
      front.translate(10, p.y + p.h / 2);
      front.rotate(-Math.PI / 2);
      front.textAlign = 'center';
      front.textBaseline = 'middle';
      front.fillText(cfg.y.label, 0, 0);
      front.restore();
    }

    // The crosshair and the hovered points.
    if (this.pointer && !this.drag) {
      front.strokeStyle = c.axis;
      front.globalAlpha = 0.45;
      front.setLineDash([3, 3]);
      front.beginPath();
      const x = Math.round(this.pointer.px) + 0.5;
      front.moveTo(x, p.y);
      front.lineTo(x, p.y + p.h);
      if (cfg.zoomBoth) {
        const y = Math.round(this.pointer.py) + 0.5;
        front.moveTo(p.x, y);
        front.lineTo(p.x + p.w, y);
      }
      front.stroke();
      front.setLineDash([]);
      front.globalAlpha = 1;
    }
    for (const m of this.markers) {
      const s = this.series[m.slot];
      if (!s) continue;
      const x = p.x + ((m.x - v.x0) / (v.x1 - v.x0)) * p.w, y = p.y + p.h - ((m.y - v.y0) / (v.y1 - v.y0)) * p.h;
      if (x < p.x - 4 || x > p.x + p.w + 4 || y < p.y - 4 || y > p.y + p.h + 4) continue;
      front.beginPath();
      front.arc(x, y, 4.5, 0, Math.PI * 2);
      front.fillStyle = c.bg;
      front.fill();
      front.lineWidth = 2;
      front.strokeStyle = css(s.rgba[0]);
      front.stroke();
    }

    if (this.box) {
      const b = this.box;
      front.fillStyle = c.ring;
      front.globalAlpha = 0.12;
      front.fillRect(b.x0, b.y0, b.x1 - b.x0, b.y1 - b.y0);
      front.globalAlpha = 0.8;
      front.strokeStyle = c.ring;
      front.lineWidth = 1;
      front.strokeRect(b.x0 + 0.5, b.y0 + 0.5, b.x1 - b.x0 - 1, b.y1 - b.y0 - 1);
      front.globalAlpha = 1;
    }

    if (this.nav && this.extent) {
      const n = this.nav, e = this.extent;
      const bx0 = Math.max(n.x, n.x + ((v.x0 - e.x0) / (e.x1 - e.x0)) * n.w);
      const bx1 = Math.min(n.x + n.w, n.x + ((v.x1 - e.x0) / (e.x1 - e.x0)) * n.w);
      front.fillStyle = c.bg;
      front.globalAlpha = 0.6;
      front.fillRect(n.x, n.y, Math.max(0, bx0 - n.x), n.h);
      front.fillRect(bx1, n.y, Math.max(0, n.x + n.w - bx1), n.h);
      front.globalAlpha = 1;
      front.strokeStyle = c.ring;
      front.lineWidth = 1.5;
      front.strokeRect(bx0 + 0.75, n.y + 0.75, Math.max(2, bx1 - bx0 - 1.5), n.h - 1.5);
      front.fillStyle = c.ring;
      for (const x of [bx0, bx1]) front.fillRect(x - 1.5, n.y + n.h / 2 - 7, 3, 14);
    }
  }
}

// ---- the imports ----------------------------------------------------------------------------------

export function create(host) {
  performance.mark('bzplot:create');
  const s = new Surface(host);
  performance.mark('bzplot:created');
  surfaces.set(s.id, s);
  return s.id;
}

export function listen(id, fn) {
  const s = surfaces.get(id);
  if (s) { s.send = fn; s.invalidate(); }
  return { dispose() { if (s) s.send = null; } };
}

const at = (id) => surfaces.get(id);
export function configure(id, json) { at(id)?.configure(json); }
export function setSeries(id, slot, json) { at(id)?.setSeries(slot, json); }
export function removeSeries(id, slot) { at(id)?.removeSeries(slot); }
export function reserve(id, slot, level, vertices, keep) { at(id)?.reserve(slot, level, vertices, keep); }
export function write(id, slot, level, from, xy) { at(id)?.write(slot, level, from, xy); }
export function writeGroups(id, slot, from, groups) { at(id)?.writeGroups(slot, from, groups); }
export function setDraw(id, slot, level, first, count) { at(id)?.setDraw(slot, level, first, count); }
export function setExtent(id, x0, x1, y0, y1) { at(id)?.setExtent(x0, x1, y0, y1); }
export function setView(id, x0, x1, y0, y1, ms) { at(id)?.setView(x0, x1, y0, y1, ms); }
export function fitY(id, y0, y1, ms) { at(id)?.fitY(y0, y1, ms); }
export function setMarkers(id, xySlot) { at(id)?.setMarkers(xySlot); }
export function setBackgroundWork(id, pending) { at(id)?.setBackgroundWork(pending !== 0); }
export function destroy(id) { at(id)?.destroy(); }
