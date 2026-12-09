// BlaizioNw.Scheduler.Zones' browser half: the zones the browser knows, and a zone's offset from UTC now.

/** Every IANA zone the browser knows, one per line (a short list where Intl.supportedValuesOf is missing). */
export function allZones() {
  try {
    return Intl.supportedValuesOf("timeZone").join("\n");
  } catch {
    return "";
  }
}

const formats = new Map();

/** The zone's offset from UTC now, in minutes (0 for a zone the browser does not know). */
export function offsetNow(zone) {
  try {
    let f = formats.get(zone);
    if (!f) {
      f = new Intl.DateTimeFormat("en-US", { timeZone: zone, timeZoneName: "longOffset" });
      formats.set(zone, f);
    }
    const name = f.formatToParts(new Date()).find((p) => p.type === "timeZoneName")?.value ?? "GMT";
    const m = /GMT([+-])(\d{1,2})(?::(\d{2}))?/.exec(name);
    if (!m) return 0;
    return (m[1] === "-" ? -1 : 1) * (Number(m[2]) * 60 + Number(m[3] ?? 0));
  } catch {
    return 0;
  }
}
