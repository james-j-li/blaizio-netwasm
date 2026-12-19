// Loaded (node --import) into every prerender process (NetWasm.UI's prerender.mjs runs each route in a child
// Node process, which inherits NODE_OPTIONS). The app runs there against NetWasm.UI's in-memory DOM, with no
// `window` and a stub `document`. BlaizioNw's own modules are guarded (src/BlaizioNw.Browser/bridge.mjs), but
// the scheduler's timeline.mjs (external/netwasm-scheduler, Scheduling.Timeline) reads
// Element.prototype.getBoundingClientRect when its module loads, which throws "Element is not defined" and
// fails every route, because all modules are bundled into one page module. Until that module guards it
// upstream, a bare Element class is defined here. Nothing else is: `window` stays undefined, so every module
// that checks for a page still sees none, and NetWasm.UI's own `document` stub is left alone.
if (typeof globalThis.Element === 'undefined') {
  globalThis.Element = class Element {
    getBoundingClientRect() {
      return { x: 0, y: 0, top: 0, left: 0, right: 0, bottom: 0, width: 0, height: 0 };
    }
  };
}

const self = JSON.stringify(import.meta.url);
if (!(process.env.NODE_OPTIONS ?? '').includes(self)) {
  process.env.NODE_OPTIONS = `${process.env.NODE_OPTIONS ?? ''} --import ${self}`.trim();
}
