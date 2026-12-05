using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class AttachmentTests
{
    private const string Files =
        """[[{"id":1,"name":"photo.png","size":2000,"type":"image/png","lastModified":0},""" +
        """{"id":2,"name":"notes.txt","size":10,"type":"text/plain","lastModified":0},""" +
        """{"id":3,"name":"huge.jpg","size":9000000,"type":"image/jpeg","lastModified":0},""" +
        """{"id":4,"name":"scan.PDF","size":50,"type":"","lastModified":0}]]""";

    private static (TestRenderer r, FakeScripts scripts, List<BzFile> accepted, List<AttachmentRejection> rejected) Render(
        string? accept = "image/*,.pdf", int? maxFiles = null, bool multiple = true)
    {
        var scripts = new FakeScripts();
        var accepted = new List<BzFile>();
        var rejected = new List<AttachmentRejection>();
        var app = new BzAttachmentDropzone
        {
            Accept = accept,
            MaxFileSize = 1_000_000,
            MaxFiles = maxFiles,
            Multiple = multiple,
            OnFilesAccepted = accepted.AddRange,
            OnFilesRejected = rejected.AddRange,
            ChildContent = new Slot(() => "Drop files here"),
        };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts, accepted, rejected);
    }

    [Fact]
    public void A_file_input_stretched_over_the_zone()
    {
        var (r, _, _, _) = Render();
        using (r)
        {
            var zone = r.Find("[data-slot=attachment-dropzone]");
            Assert.Contains("bz-attachment-dropzone", zone.GetAttribute("class"));
            var input = r.Find("input[data-slot=attachment-dropzone-input]");
            Assert.Equal("file", input.GetAttribute("type"));
            Assert.Equal("image/*,.pdf", input.GetAttribute("accept"));
            Assert.NotNull(input.GetAttribute("multiple"));
            Assert.Equal("Upload files", input.GetAttribute("aria-label"));
        }
    }

    [Fact]
    public void Dragging_is_tracked_across_children()
    {
        var (r, _, _, _) = Render();
        using (r)
        {
            var zone = r.Find("[data-slot=attachment-dropzone]");
            r.Dispatch(zone, new DomEvent("dragenter"));
            r.Dispatch(zone, new DomEvent("dragenter"));
            r.Dispatch(zone, new DomEvent("dragleave"));
            Assert.NotNull(zone.GetAttribute("data-dragging"));
            r.Dispatch(zone, new DomEvent("dragleave"));
            Assert.Null(zone.GetAttribute("data-dragging"));
            r.Dispatch(zone, new DomEvent("dragenter"));
            r.Dispatch(zone, new DomEvent("drop"));
            Assert.Null(zone.GetAttribute("data-dragging"));
        }
    }

    [Fact]
    public void A_selection_is_split_by_type_size_and_count()
    {
        var (r, scripts, accepted, rejected) = Render(maxFiles: 1);
        using (r)
        {
            scripts.Find("attachmentFiles.createFileInput").Callback("OnFiles", Files);
            Assert.Equal(["photo.png"], accepted.Select(f => f.Name));
            Assert.Equal(2000, accepted[0].Size);
            Assert.Equal(
                [("notes.txt", AttachmentRejectionReason.TooMany), ("huge.jpg", AttachmentRejectionReason.TooMany), ("scan.PDF", AttachmentRejectionReason.TooMany)],
                rejected.Select(x => (x.File.Name, x.Reason)));
        }

        (r, scripts, accepted, rejected) = Render();
        using (r)
        {
            scripts.Find("attachmentFiles.createFileInput").Callback("OnFiles", Files);
            Assert.Equal(["photo.png", "scan.PDF"], accepted.Select(f => f.Name));
            Assert.Equal(
                [("notes.txt", AttachmentRejectionReason.UnsupportedType), ("huge.jpg", AttachmentRejectionReason.TooLarge)],
                rejected.Select(x => (x.File.Name, x.Reason)));
        }
    }

    [Fact]
    public async Task Reading_a_file_asks_the_script_and_decodes_its_answer()
    {
        var (r, scripts, accepted, _) = Render(accept: null);
        using (r)
        {
            var script = scripts.Find("attachmentFiles.createFileInput");
            script.Callback("OnFiles", Files);
            var read = accepted.Single(f => f.Name == "notes.txt").ReadAllBytesAsync();
            Assert.Equal(["read"], script.Invoked);
            script.Callback("OnFileData", """[2,"aGVsbG8="]""");
            Assert.Equal("hello"u8.ToArray(), await read);

            await Assert.ThrowsAsync<IOException>(() => accepted.Single(f => f.Name == "photo.png").ReadAllBytesAsync(maxAllowedSize: 100));
        }
    }

    [Fact]
    public void An_attachment_card_flows_its_state_to_data_attributes()
    {
        var state = new Signal<AttachmentState>(AttachmentState.Uploading);
        var app = new BzAttachment
        {
            State = state,
            Size = AttachmentSize.Sm,
            ChildContent = new Slot(() => new Content[]
            {
                new BzAttachmentMedia { Variant = AttachmentMediaVariant.Image },
                new BzAttachmentContent { ChildContent = new Slot(() => new BzAttachmentTitle { ChildContent = new Slot(() => "a.png") }) },
                new BzAttachmentTrigger { Attributes = [Html.Attr("aria-label", "Open")] },
            }),
        };
        using var r = TestRenderer.Render(app);
        var card = r.Find("[data-slot=attachment]");
        Assert.Equal("uploading", card.GetAttribute("data-state"));
        Assert.Equal("sm", card.GetAttribute("data-size"));
        Assert.Equal("horizontal", card.GetAttribute("data-orientation"));
        Assert.Contains("group/attachment", card.GetAttribute("class"));
        Assert.Equal("image", r.Find("[data-slot=attachment-media]").GetAttribute("data-variant"));
        Assert.Equal("a.png", r.Find("[data-slot=attachment-title]").Text);
        Assert.Equal("button", r.Find("button[data-slot=attachment-trigger]").GetAttribute("type"));
        state.Value = AttachmentState.Done;
        Scheduler.Flush();
        Assert.Equal("done", card.GetAttribute("data-state"));
    }
}
