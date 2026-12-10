// BlaizioNw.Scheduler.Data's browser half: the file picker of "Import a calendar file".

/** Opens the browser's file picker; done(name, text) once a file is picked (nothing when the picker is closed). */
export function pickFile(accept, done) {
  const input = document.createElement("input");
  input.type = "file";
  input.accept = accept;
  input.hidden = true;
  input.addEventListener("change", () => {
    const file = input.files?.[0];
    input.remove();
    if (file) file.text().then((text) => done(file.name, text), () => {});
  });
  document.body.append(input);
  input.click();
}
