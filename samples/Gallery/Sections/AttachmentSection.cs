using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class AttachmentSection
{
    public const string Title = "Attachment";

    // Tabler Icons (MIT) the section draws with.
    private static readonly Icon CloudUpload = new("""<path d="M7 18a4.6 4.4 0 0 1 0 -9a5 4.5 0 0 1 11 2h1a3.5 3.5 0 0 1 0 7h-1" /><path d="M9 15l3 -3l3 3" /><path d="M12 12l0 9" />""", IconKind.Outline);
    private static readonly Icon FileText = new("""<path d="M14 3v4a1 1 0 0 0 1 1h4" /><path d="M17 21h-10a2 2 0 0 1 -2 -2v-14a2 2 0 0 1 2 -2h7l5 5v11a2 2 0 0 1 -2 2" /><path d="M9 9l1 0" /><path d="M9 13l6 0" /><path d="M9 17l6 0" />""", IconKind.Outline);

    private sealed record Item(string Name, string Detail, AttachmentState State);

    private static string Size(long bytes) => bytes < 1024 ? bytes + " B" : bytes < 1048576 ? (bytes / 1024) + " KB" : (bytes / 1048576) + " MB";

    public static Node Build()
    {
        var items = new Signal<IReadOnlyList<Item>>(new[]
        {
            new Item("quarterly-report.pdf", "PDF · 2 MB", AttachmentState.Done),
            new Item("design-notes.md", "Uploading…", AttachmentState.Uploading),
            new Item("archive.zip", "Upload failed", AttachmentState.Error),
        });
        var rejected = new Signal<string>("");

        Node Card(Item item) => new BzAttachment
        {
            State = item.State,
            Attributes = [Attr("data-name", item.Name)],
            ChildContent = new Slot(() => new Content[]
            {
                new BzAttachmentMedia { ChildContent = new Slot(() => new BzIcon { Icon = FileText }) },
                new BzAttachmentContent
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzAttachmentTitle { ChildContent = new Slot(() => item.Name) },
                        new BzAttachmentDescription { ChildContent = new Slot(() => item.Detail) },
                    }),
                },
                new BzAttachmentActions
                {
                    ChildContent = new Slot(() => new BzAttachmentAction
                    {
                        Attributes = [Attr("aria-label", "Remove " + item.Name)],
                        OnClick = () => items.Value = items.Peek().Where(i => i != item).ToArray(),
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                    }),
                },
            }),
        }.Render();

        return Div(Style("display:flex;flex-direction:column;gap:1rem;max-width:40rem"),
            new BzAttachmentDropzone
            {
                Accept = "image/*,.pdf,.txt,.md",
                MaxFileSize = 5_000_000,
                Attributes = [Id("attachment-dropzone")],
                OnFilesAccepted = files =>
                {
                    rejected.Value = "";
                    items.Value = items.Peek().Concat(files.Select(f => new Item(f.Name, Size(f.Size), AttachmentState.Idle))).ToArray();
                },
                OnFilesRejected = files => rejected.Value = string.Join(", ", files.Select(f => f.File.Name + ": " + f.Reason)),
                ChildContent = new Slot(() => new Content[]
                {
                    new BzIcon { Icon = CloudUpload },
                    P("Drop files here or click to browse"),
                    P(Style("font-size:.75rem;opacity:.7"), "Images, PDF, text - up to 5 MB"),
                }),
            },
            P(Id("attachment-rejected"), Style("font-size:.75rem;color:var(--destructive)"), Text(() => rejected.Value)),
            new BzAttachmentGroup
            {
                Attributes = [Id("attachment-group")],
                ChildContent = new Slot(() => Each(() => items.Value, i => i.Name, Card)),
            });
    }
}
