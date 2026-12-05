// The EyeDropper half of ts/colorArea.ts, for C#: the bridge's handles cannot return a value, and
// these two do. They call the bundled module itself, so the behaviour stays upstream's.
const url = new URL('_content/BlaizioNw.Browser/wwwroot/dist/colorArea.js', document.baseURI).href;

export function supported() {
  return typeof globalThis.EyeDropper === 'function';
}

export async function open() {
  const m = await import(url);
  return (await m.openEyeDropper()) ?? null;
}
