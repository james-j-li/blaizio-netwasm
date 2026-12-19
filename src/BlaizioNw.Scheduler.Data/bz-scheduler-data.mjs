// BlaizioNw.Scheduler.Data's browser half: the file picker of "Import a calendar file".

/** Opens the browser's file picker; done(name, text) once a file is picked (nothing when the picker is closed). */
export function pickFile(accept, done) {
  const input = document.createElement("input");
  input.type = "file";
  input.accept = accept;
  input.hidden = true;
  // The input leaves <body> when the picker closes, picked or not: on change, on cancel (every
  // current browser), or, where there is no cancel event, a while after the page gets focus back
  // with nothing picked. A change after that still delivers the file: the listener is on the input.
  let timer = 0;
  const remove = () => {
    clearTimeout(timer);
    window.removeEventListener("focus", onFocus);
    input.remove();
  };
  const onFocus = () => {
    timer = setTimeout(() => { if (!input.files?.length) remove(); }, 3000);
  };
  input.addEventListener("change", () => {
    const file = input.files?.[0];
    remove();
    if (file) file.text().then((text) => done(file.name, text), () => {});
  });
  input.addEventListener("cancel", remove);
  window.addEventListener("focus", onFocus, { once: true });
  document.body.append(input);
  input.click();
}
