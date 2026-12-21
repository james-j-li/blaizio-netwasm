// The bridge between BlaizioNw's C# components and Blaizio's TypeScript modules (wwwroot/dist).
//
// Blaizio's modules were written for Blazor: a factory takes DOM elements, options and a
// DotNetObjectReference, and calls back with ref.invokeMethodAsync(method, ...args). This module
// gives them exactly that shape, so they run unchanged:
//   - C# sends the arguments as JSON, where {"$bzEl": i} is the i-th element handle passed alongside
//     and {"$bzRef": id} is a C# callback object (IBzCallbacks) registered under id;
//   - a callback is one JSON message to the single C# dispatcher, which answers a call whose result
//     the script awaits by calling resolve() before it returns.
//   - a call whose result C# awaits (callAsync, invokeAsync) answers with one message to the same
//     dispatcher, {"result": id, "value": ...}, once the function returned (or its promise settled);
//     a failure answers null, so C# never waits forever;
//   - up to three elements travel as arguments; a call with more stages them first (stageElement).
// Modules load on first use; calls on a handle made while its module is still loading are queued.

// Without a real page (prerendering runs the app in Node, where `document` is a stub with only
// `title` and `baseURI`, and there is no `window`), Blaizio's modules are not loaded: a handle does
// nothing and a call whose result C# awaits answers null. The app hydrates in the browser, where
// OnMount runs again and the modules start.
const hasDom = typeof window !== 'undefined' && typeof document !== 'undefined' && typeof document.createElement === 'function';

const modules = new Map();
const moduleBase = new URL('_content/BlaizioNw.Browser/wwwroot/dist/', typeof document !== 'undefined' ? document.baseURI : 'http://localhost/');

function load(name) {
  if (!hasDom) return Promise.reject(new Error('no DOM'));
  let p = modules.get(name);
  if (!p) {
    p = import(new URL(name + '.js', moduleBase).href);
    modules.set(name, p);
    p.catch(() => modules.delete(name));
  }
  return p;
}

// ---- callbacks into C# ---------------------------------------------------------------------------

let dispatcher = null;
const pending = new Map();
// Calls C# answers later (an awaited callback, BzCallbacks.WithAsyncResult): their promise stays
// pending past the dispatch until resolve() comes.
const deferred = new Set();
let nextCall = 1;

/** Registers the C# dispatcher. One per app. */
export function onDispatch(fn) {
  dispatcher = fn;
  return { dispose() { if (dispatcher === fn) dispatcher = null; } };
}

/** C# will answer this call later, with resolve(): keep its promise pending. */
export function defer(call) {
  if (pending.has(call)) deferred.add(call);
}

/** C# answering a callback whose result the script awaits. */
export function resolve(call, json) {
  const done = pending.get(call);
  if (!done) return;
  pending.delete(call);
  done(json == null || json === '' ? undefined : JSON.parse(json));
}

function dotNetRef(id) {
  return {
    invokeMethodAsync(method, ...args) {
      // The same rejection Blazor gives for a disposed reference: Blaizio's core.ts swallows it.
      if (!dispatcher) return Promise.reject(new Error('There is no tracked object with id ' + id));
      const call = nextCall++;
      let result;
      const promise = new Promise((r) => { result = r; });
      pending.set(call, result);
      try {
        dispatcher(JSON.stringify({ id, call, method, args }));
      } finally {
        // A void callback: C# did not resolve, so there is nothing to wait for.
        if (!deferred.delete(call) && pending.delete(call)) result(undefined);
      }
      return promise;
    },
    dispose() {},
  };
}

// ---- results to C# -------------------------------------------------------------------------------

// Always on a later microtask, never inside the C# call that asked: C# gets its Task back first.
function answer(result, value) {
  if (!result) return;
  queueMicrotask(() => deliver(result, value));
}

function deliver(result, value) {
  if (!dispatcher) return;
  let json;
  try {
    json = JSON.stringify({ result, value: value === undefined ? null : value });
  } catch {
    json = JSON.stringify({ result, value: null });   // not JSON (a DOM node, a cycle)
  }
  dispatcher(json);
}

function settle(result, run, module, fn) {
  let value;
  try {
    value = run();
  } catch (e) {
    report(module, fn, e);
    answer(result, null);
    return;
  }
  Promise.resolve(value).then(
    (v) => answer(result, v),
    (e) => { report(module, fn, e); answer(result, null); },
  );
}

// ---- elements beyond three -----------------------------------------------------------------------

let staged = [];

/** Stages one element for the next call: C# does this when a call has more than three. */
export function stageElement(el) {
  staged.push(el);
}

function elementsOf(e0, e1, e2) {
  if (staged.length === 0) return [e0, e1, e2];
  const out = staged;
  staged = [];
  return out;
}

function revive(value, elements) {
  if (Array.isArray(value)) return value.map((v) => revive(v, elements));
  if (value && typeof value === 'object') {
    if ('$bzEl' in value) return elements[value.$bzEl];
    if ('$bzRef' in value) return dotNetRef(value.$bzRef);
    const out = {};
    for (const key of Object.keys(value)) out[key] = revive(value[key], elements);
    return out;
  }
  return value;
}

// ---- handles -------------------------------------------------------------------------------------

const handles = new Map();
let nextHandle = 1;

function report(module, fn, e) {
  if (!hasDom) return;
  console.error(`BlaizioNw: ${module}.${fn} failed`, e);
}

/** Calls module[fn](...args) and keeps what it returns under a new handle id. */
export function create(module, fn, json, e0, e1, e2) {
  const id = nextHandle++;
  const entry = { obj: null, queue: [], disposed: false };
  handles.set(id, entry);
  const args = revive(JSON.parse(json), elementsOf(e0, e1, e2));
  load(module)
    .then((m) => {
      if (entry.disposed) return;
      entry.obj = m[fn](...args);
      const queue = entry.queue;
      entry.queue = null;
      for (const [method, a, result] of queue) run(entry, method, a, result);
    })
    .catch((e) => {
      report(module, fn, e);
      const queue = entry.queue ?? [];
      entry.queue = null;
      for (const [, , result] of queue) answer(result, null);
    });
  return id;
}

function run(entry, method, args, result) {
  if (!result) {
    entry.obj?.[method]?.(...args);
    return;
  }
  settle(result, () => entry.obj?.[method]?.(...args), 'handle', method);
}

/** Calls a method on a handle's object, or queues it until the object exists. */
export function invoke(id, method, json, e0, e1, e2) {
  invokeAsync(id, method, json, e0, e1, e2, 0);
}

/** invoke, answering C# under `result` with what the method returned. */
export function invokeAsync(id, method, json, e0, e1, e2, result) {
  const args = revive(JSON.parse(json), elementsOf(e0, e1, e2));
  const entry = handles.get(id);
  if (!entry) {
    answer(result, null);
    return;
  }
  if (entry.queue) entry.queue.push([method, args, result]);
  else run(entry, method, args, result);
}

/** Disposes a handle's object (now, or as soon as it exists). */
export function dispose(id) {
  const entry = handles.get(id);
  if (!entry) return;
  handles.delete(id);
  entry.disposed = true;
  for (const [, , result] of entry.queue ?? []) answer(result, null);
  entry.queue = null;
  const obj = entry.obj;
  if (!obj) return;
  if (typeof obj.dispose === 'function') obj.dispose();
  else if (typeof obj.restore === 'function') obj.restore();
}

/** Calls module[fn](...args) and forgets it. */
export function call(module, fn, json, e0, e1, e2) {
  const args = revive(JSON.parse(json), elementsOf(e0, e1, e2));
  load(module)
    .then((m) => m[fn](...args))
    .catch((e) => report(module, fn, e));
}

/** Calls module[fn](...args) and answers C# under `result` with what it returned. */
export function callAsync(module, fn, json, e0, e1, e2, result) {
  const args = revive(JSON.parse(json), elementsOf(e0, e1, e2));
  load(module)
    .then((m) => settle(result, () => m[fn](...args), module, fn))
    .catch((e) => { report(module, fn, e); answer(result, null); });
}

// ---- synchronous readings (BrowserThemeState, BrowserReadingsJs) ----------------------------------
// Guarded, so they answer a default where there is no page instead of failing.

/** Whether there is a page (false while prerendering in Node). */
export function hasPage() {
  return hasDom;
}

/** "preference,resolved" for the theme: the stored choice and the dark class on <html>; null without a page. */
export function themeState() {
  if (!hasDom) return null;
  let stored = null;
  try { stored = globalThis.localStorage?.getItem('blaizio-theme') ?? null; } catch { stored = null; }
  const theme = stored === 'light' || stored === 'dark' ? stored : 'system';
  return theme + ',' + (document.documentElement.classList.contains('dark') ? 'dark' : 'light');
}

/** matchMedia(query).matches, or false without a page. */
export function matchesMedia(query) {
  return typeof globalThis.matchMedia === 'function' ? globalThis.matchMedia(query).matches : false;
}

/** document.cookie, or "" without a page. */
export function cookies() {
  return typeof document !== 'undefined' && typeof document.cookie === 'string' ? document.cookie : '';
}

/** Starts loading modules ahead of their first use, so a first open does not wait for the network. */
export function preload(names) {
  for (const name of names.split(',')) if (name) load(name).catch(() => {});
}
