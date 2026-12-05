// Port of Blaizio.Base/Components/Attachment (BaseAttachmentDropzone, AttachmentRejection). Blazor's
// InputFile and IBrowserFile become a plain <input type=file> and BzFile: NetWasm.UI's change event
// carries no FileList, so ts/attachmentFiles.ts (a BlaizioNw addition) reports the files' details and
// reads one on request (BzFile.ReadAllBytesAsync, whole-file, base64 over the bridge). Left out:
// IBrowserFile.OpenReadStream (a streaming read) and RequiresInteractivity (static rendering).
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>Why <see cref="BaseAttachmentDropzone"/> refused a selected or dropped file.</summary>
public enum AttachmentRejectionReason
{
    /// <summary>The file's extension/content type doesn't match the dropzone's <c>Accept</c> list.</summary>
    UnsupportedType,

    /// <summary>The file is larger than <c>MaxFileSize</c>.</summary>
    TooLarge,

    /// <summary>The selection exceeded <c>MaxFiles</c> (or more than one file on a single-file dropzone).</summary>
    TooMany,
}

/// <summary>One refused file with the reason, reported via <c>OnFilesRejected</c>.</summary>
/// <param name="File">The offending file (name/size/type still readable).</param>
/// <param name="Reason">Why it was refused.</param>
public sealed record AttachmentRejection(BzFile File, AttachmentRejectionReason Reason);

/// <summary>A file the user picked or dropped (the port of Blazor's <c>IBrowserFile</c>).</summary>
public sealed class BzFile
{
    private readonly Func<BzFile, long, Task<byte[]>> _read;

    internal BzFile(int id, string name, long size, string contentType, DateTimeOffset lastModified, Func<BzFile, long, Task<byte[]>> read)
    {
        Id = id;
        Name = name;
        Size = size;
        ContentType = contentType;
        LastModified = lastModified;
        _read = read;
    }

    internal int Id { get; }

    /// <summary>The file's name, without a path.</summary>
    public string Name { get; }

    /// <summary>The size in bytes.</summary>
    public long Size { get; }

    /// <summary>The MIME type the browser reports (may be empty).</summary>
    public string ContentType { get; }

    public DateTimeOffset LastModified { get; }

    /// <summary>
    /// Reads the whole file. Throws <see cref="System.IO.IOException"/> when it is larger than
    /// <paramref name="maxAllowedSize"/> (512,000 bytes by default, like IBrowserFile) or cannot be read.
    /// </summary>
    public Task<byte[]> ReadAllBytesAsync(long maxAllowedSize = 512000) => _read(this, maxAllowedSize);
}

/// <summary>
/// Headless file dropzone: a native file input stretched invisibly across the whole zone does the real
/// work - click opens the picker, the keyboard focuses/activates it, and browsers accept OS file drops
/// onto a file input natively. The wrapper only tracks the drag (a dragenter/dragleave depth counter)
/// and emits <c>data-dragging</c>; selections are validated (Accept / MaxFileSize / MaxFiles / Multiple)
/// and split into <see cref="OnFilesAccepted"/> and <see cref="OnFilesRejected"/>. Content inside the
/// zone sits UNDER the input, so keep the prompt decorative (icon + text).
/// </summary>
public sealed class BaseAttachmentDropzone : Component
{
    private readonly Signal<int> _dragDepth = new(0);
    private readonly Dictionary<int, TaskCompletionSource<string?>> _reads = new();
    private IBzScriptHandle? _script;

    /// <summary>Allow selecting more than one file. Defaults to true.</summary>
    public bool Multiple { get; set; } = true;

    /// <summary>Native <c>accept</c> list (e.g. <c>"image/*,.pdf"</c>). Filters the picker AND validates drops.</summary>
    public string? Accept { get; set; }

    /// <summary>Per-file size ceiling in bytes. Larger files are rejected with <c>TooLarge</c>.</summary>
    public long? MaxFileSize { get; set; }

    /// <summary>Max files per selection; the excess is rejected with <c>TooMany</c>.</summary>
    public int? MaxFiles { get; set; }

    /// <summary>Disables the zone (emits <c>data-disabled</c>). May be live.</summary>
    public Prop<bool> Disabled { get; set; }

    /// <summary>Accessible name for the invisible file input. Defaults to "Upload files".</summary>
    public string AriaLabel { get; set; } = "Upload files";

    /// <summary>Raised with the files that passed validation (never empty).</summary>
    public Action<IReadOnlyList<BzFile>>? OnFilesAccepted { get; set; }

    /// <summary>Raised with the files that failed validation and why (never empty).</summary>
    public Action<IReadOnlyList<AttachmentRejection>>? OnFilesRejected { get; set; }

    /// <summary>The zone's content - the prompt. Rendered under the invisible input, so keep it decorative.</summary>
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var disabled = Disabled;
        // preventDefault is deliberately NOT used anywhere: cancelling drop/dragover on an ancestor
        // would also cancel the input's native "receive the files" default action.
        var input = Input(
            Attr("type", "file"),
            Multiple ? Attr("multiple", "") : Spread(),
            string.IsNullOrEmpty(Accept) ? Spread() : Attr("accept", Accept),
            Attr("disabled", () => disabled.Value ? "" : null),
            Attr("aria-label", AriaLabel),
            Attr("data-slot", "attachment-dropzone-input"),
            Style("position:absolute;inset:0;width:100%;height:100%;opacity:0;cursor:pointer"));
        var zone = Div(
            Attr("data-slot", "attachment-dropzone"),
            Attr("data-dragging", () => _dragDepth.Value > 0 && !disabled.Value ? "" : null),
            Attr("data-disabled", () => disabled.Value ? "" : null),
            // The input is position:absolute - the zone must be its containing block.
            Style("position:relative"),
            Splat(Attributes),
            // Depth counter: dragenter/dragleave also fire when the drag crosses child elements.
            On("dragenter", () => _dragDepth.Value = _dragDepth.Peek() + 1),
            On("dragleave", () => _dragDepth.Value = Math.Max(0, _dragDepth.Peek() - 1)),
            On("dragend", () => _dragDepth.Value = 0),
            On("drop", () => _dragDepth.Value = 0),
            ChildContent is null ? Spread() : ChildContent,
            input);

        var scripts = BzScripts.Current;
        OnMount(() => _script = scripts.Create("attachmentFiles", "createFileInput", new BzArgs()
            .Element(input)
            .Ref(new BzCallbacks(OnScriptCall))));
        OnCleanup(() =>
        {
            _script?.Dispose();
            _script = null;
            foreach (var read in _reads.Values)
            {
                read.TrySetResult(null);
            }

            _reads.Clear();
        });
        return zone;
    }

    private void OnScriptCall(string method, BzJsonValue args)
    {
        if (method == "OnFiles")
        {
            var files = new List<BzFile>();
            foreach (var f in args[0].Items)
            {
                files.Add(new BzFile(
                    f["id"].AsInt(),
                    f["name"].AsString() ?? "",
                    (long)f["size"].AsNumber(),
                    f["type"].AsString() ?? "",
                    DateTimeOffset.FromUnixTimeMilliseconds((long)f["lastModified"].AsNumber()),
                    ReadAsync));
            }

            HandleChange(files);
        }
        else if (method == "OnFileData" && _reads.TryGetValue(args[0].AsInt(), out var pending))
        {
            _reads.Remove(args[0].AsInt());
            pending.TrySetResult(args[1].AsString());
        }
    }

    private async Task<byte[]> ReadAsync(BzFile file, long maxAllowedSize)
    {
        if (file.Size > maxAllowedSize)
        {
            throw new System.IO.IOException($"Supplied file with size {file.Size} bytes exceeds the maximum of {maxAllowedSize} bytes.");
        }

        if (_script is null)
        {
            throw new System.IO.IOException("The dropzone that received this file is gone.");
        }

        if (!_reads.TryGetValue(file.Id, out var pending))
        {
            pending = new TaskCompletionSource<string?>();
            _reads[file.Id] = pending;
            _script.Invoke("read", new BzArgs().Number(file.Id).Number(maxAllowedSize));
        }

        var base64 = await pending.Task.ConfigureAwait(false);
        return base64 is null ? throw new System.IO.IOException($"Could not read {file.Name}.") : Convert.FromBase64String(base64);
    }

    internal void HandleChange(IReadOnlyList<BzFile> files)
    {
        _dragDepth.Value = 0;
        if (files.Count == 0)
        {
            return;
        }

        var limit = Multiple ? (MaxFiles ?? int.MaxValue) : 1;
        var accepted = new List<BzFile>();
        var rejected = new List<AttachmentRejection>();
        foreach (var file in files)
        {
            if (accepted.Count >= limit)
            {
                rejected.Add(new AttachmentRejection(file, AttachmentRejectionReason.TooMany));
            }
            else if (MaxFileSize is { } max && file.Size > max)
            {
                rejected.Add(new AttachmentRejection(file, AttachmentRejectionReason.TooLarge));
            }
            else if (!Matches(file))
            {
                rejected.Add(new AttachmentRejection(file, AttachmentRejectionReason.UnsupportedType));
            }
            else
            {
                accepted.Add(file);
            }
        }

        if (accepted.Count > 0)
        {
            OnFilesAccepted?.Invoke(accepted);
        }

        if (rejected.Count > 0)
        {
            OnFilesRejected?.Invoke(rejected);
        }
    }

    /// <summary>Mirrors the <c>accept</c> attribute's matching rules: <c>.ext</c>, <c>type/*</c>, or exact MIME.</summary>
    private bool Matches(BzFile file)
    {
        if (string.IsNullOrWhiteSpace(Accept))
        {
            return true;
        }

        foreach (var raw in Accept!.Split(','))
        {
            var pattern = raw.Trim();
            if (pattern.Length == 0)
            {
                continue;
            }

            if (pattern[0] == '.')
            {
                if (file.Name.EndsWith(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            else if (pattern.EndsWith("/*", StringComparison.Ordinal))
            {
                if (file.ContentType.StartsWith(pattern.Substring(0, pattern.Length - 1), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            else if (string.Equals(file.ContentType, pattern, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
