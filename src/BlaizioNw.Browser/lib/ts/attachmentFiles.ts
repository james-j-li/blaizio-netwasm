// BlaizioNw addition (not in upstream Blaizio, where Blazor's InputFile does this): NetWasm.UI's
// change event carries no FileList, so BaseAttachmentDropzone's file input reports its files through
// this module and reads one on request.
//   OnFiles(files)           [{ id, name, size, type, lastModified }] for each selection or drop
//   OnFileData(id, base64)   a read() result; null when the file is unknown, too large or unreadable
import { invokeDotNet } from './core';
import type { DotNetObjectReference } from './core';

export function createFileInput(input: HTMLInputElement, ref: DotNetObjectReference) {
  const files = new Map<number, File>();
  let next = 1;
  const onChange = (): void => {
    const list = Array.from(input.files ?? []).map((f) => {
      const id = next++;
      files.set(id, f);
      return { id, name: f.name, size: f.size, type: f.type, lastModified: f.lastModified };
    });
    void invokeDotNet(ref, 'OnFiles', list);
  };
  input.addEventListener('change', onChange);
  return {
    read(id: number, maxBytes: number): void {
      const file = files.get(id);
      if (!file || file.size > maxBytes) {
        void invokeDotNet(ref, 'OnFileData', id, null);
        return;
      }
      const reader = new FileReader();
      reader.onload = () => {
        const url = reader.result as string;
        void invokeDotNet(ref, 'OnFileData', id, url.slice(url.indexOf(',') + 1));
      };
      reader.onerror = () => void invokeDotNet(ref, 'OnFileData', id, null);
      reader.readAsDataURL(file);
    },
    dispose(): void {
      input.removeEventListener('change', onChange);
      files.clear();
    },
  };
}
