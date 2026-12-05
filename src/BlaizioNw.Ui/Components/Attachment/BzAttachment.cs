// Port of Blaizio.Ui/Components/Attachment (BzAttachment, BzAttachmentAction, BzAttachmentActions,
// BzAttachmentContent, BzAttachmentDescription, BzAttachmentDropzone, BzAttachmentGroup,
// BzAttachmentMedia, BzAttachmentTitle, BzAttachmentTrigger and the AttachmentMediaVariant /
// AttachmentSize / AttachmentState enums). The look lives in blaizio.css (the bz-attachment-* rules).
// The [Description] names become ToAttribute() switches; IBrowserFile is BzFile (see BaseAttachmentDropzone).
using System;
using System.Collections.Generic;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>What a <see cref="BzAttachmentMedia"/> slot holds, flowed to the style sheet via <c>data-variant</c>.</summary>
public enum AttachmentMediaVariant
{
    /// <summary>A file-type icon on a muted tile (the default).</summary>
    Icon,

    /// <summary>An image preview - the child <c>&lt;img&gt;</c> fills the tile.</summary>
    Image,
}

/// <summary>Density of a <see cref="BzAttachment"/> card, flowed to the style sheet via <c>data-size</c>.</summary>
public enum AttachmentSize
{
    Default,
    Sm,

    /// <summary>Minimal - a chip-like row.</summary>
    Xs,
}

/// <summary>Upload lifecycle of a <see cref="BzAttachment"/>, flowed to the style sheet via <c>data-state</c>.</summary>
public enum AttachmentState
{
    Idle,
    Uploading,
    Processing,
    Error,
    Done,
}

/// <summary>The <c>data-*</c> values of the attachment enums.</summary>
public static class AttachmentEnumExtensions
{
    public static string ToAttribute(this AttachmentMediaVariant variant) => variant == AttachmentMediaVariant.Image ? "image" : "icon";

    public static string ToAttribute(this AttachmentSize size) => size switch
    {
        AttachmentSize.Sm => "sm",
        AttachmentSize.Xs => "xs",
        _ => "default",
    };

    public static string ToAttribute(this AttachmentState state) => state switch
    {
        AttachmentState.Uploading => "uploading",
        AttachmentState.Processing => "processing",
        AttachmentState.Error => "error",
        AttachmentState.Done => "done",
        _ => "idle",
    };
}

/// <summary>
/// Styled Attachment - a file card. Compose with <see cref="BzAttachmentMedia"/> /
/// <see cref="BzAttachmentContent"/> (Title + Description) / <see cref="BzAttachmentActions"/> and
/// optionally a <see cref="BzAttachmentTrigger"/> overlay; put several in a <see cref="BzAttachmentGroup"/>.
/// </summary>
public sealed class BzAttachment : Component
{
    /// <summary>Upload lifecycle. May be live.</summary>
    public Prop<AttachmentState> State { get; set; }

    public AttachmentSize Size { get; set; } = AttachmentSize.Default;

    /// <summary>Row (horizontal, the default) or a stacked card (vertical - e.g. image previews).</summary>
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = State;
        return Div(
            Attr("data-slot", "attachment"),
            Attr("data-state", () => state.Value.ToAttribute()),
            Attr("data-size", Size.ToAttribute()),
            Attr("data-orientation", Orientation.ToAttribute()),
            Primitive.Splat(Attributes, "bz-attachment group/attachment"),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>One action on the card (remove, download, retry, ...) - a ghost icon button. Give it an aria-label.</summary>
public sealed class BzAttachmentAction : Component
{
    public ButtonSize Size { get; set; } = ButtonSize.IconXs;

    public Prop<bool> Disabled { get; set; }

    /// <summary>Raised on click; not raised while <see cref="Disabled"/>.</summary>
    public Action? OnClick { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BzButton
    {
        Variant = ButtonVariant.Ghost,
        Size = Size,
        Disabled = Disabled,
        OnClick = OnClick,
        Attributes = [Class("bz-attachment-action"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>Container for action buttons; sits above the trigger overlay so they stay clickable.</summary>
public sealed class BzAttachmentActions : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => AttachmentPart.Render("attachment-actions", "bz-attachment-actions", Attributes, ChildContent);
}

/// <summary>Wraps the title and description; <c>min-w-0</c> is what lets them truncate in a row.</summary>
public sealed class BzAttachmentContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => AttachmentPart.Render("attachment-content", "bz-attachment-content", Attributes, ChildContent);
}

/// <summary>Metadata under the title - type, size, upload status. Turns destructive in the error state.</summary>
public sealed class BzAttachmentDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => AttachmentPart.Render("attachment-description", "bz-attachment-description", Attributes, ChildContent);
}

/// <summary>The file name. Truncates.</summary>
public sealed class BzAttachmentTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => AttachmentPart.Render("attachment-title", "bz-attachment-title", Attributes, ChildContent);
}

/// <summary>A horizontally scrollable row of attachments (chat composers, upload trays).</summary>
public sealed class BzAttachmentGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => AttachmentPart.Render("attachment-group", "bz-attachment-group scrollbar-thin", Attributes, ChildContent);
}

/// <summary>The leading tile: a file-type icon on a muted square, or an image preview filling it.</summary>
public sealed class BzAttachmentMedia : Component
{
    public AttachmentMediaVariant Variant { get; set; } = AttachmentMediaVariant.Icon;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "attachment-media"),
        Attr("data-variant", Variant.ToAttribute()),
        Primitive.Splat(Attributes, "bz-attachment-media"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>
/// Full-card overlay button - makes the whole attachment clickable while the actions stay clickable
/// above it. Invisible, so give it an aria-label / sr-only text. Use RenderAs for an anchor.
/// </summary>
public sealed class BzAttachmentTrigger : Component
{
    public Slot? ChildContent { get; set; }

    /// <summary>Render the overlay onto your own element (e.g. an <c>&lt;a&gt;</c>) instead of a button.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Action? OnClick { get; set; }

    protected override Node Build()
    {
        var click = OnClick;
        Content[] attributes =
        [
            Attr("data-slot", "attachment-trigger"),
            click is null ? Spread() : Html.OnClick(click),
            RenderAs is null ? Attr("type", "button") : Spread(),
            Primitive.Splat(Attributes, "bz-attachment-trigger"),
        ];
        return Primitive.Render("button", attributes, ChildContent, RenderAs);
    }
}

/// <summary>
/// Styled file dropzone - wraps <see cref="BaseAttachmentDropzone"/> (a native file input stretched over
/// the zone). The dashed surface highlights while a drag hovers (data-dragging). Keep the prompt decorative.
/// </summary>
public sealed class BzAttachmentDropzone : Component
{
    internal const string BaseClasses = "bz-attachment-dropzone";

    public bool Multiple { get; set; } = true;

    public string? Accept { get; set; }

    public long? MaxFileSize { get; set; }

    public int? MaxFiles { get; set; }

    public Prop<bool> Disabled { get; set; }

    public string AriaLabel { get; set; } = "Upload files";

    public Action<IReadOnlyList<BzFile>>? OnFilesAccepted { get; set; }

    public Action<IReadOnlyList<AttachmentRejection>>? OnFilesRejected { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseAttachmentDropzone
    {
        Multiple = Multiple,
        Accept = Accept,
        MaxFileSize = MaxFileSize,
        MaxFiles = MaxFiles,
        Disabled = Disabled,
        AriaLabel = AriaLabel,
        OnFilesAccepted = OnFilesAccepted,
        OnFilesRejected = OnFilesRejected,
        Attributes = [Class(BaseClasses), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

internal static class AttachmentPart
{
    public static Node Render(string slot, string baseClass, Content[] attributes, Slot? child) => Div(
        Attr("data-slot", slot),
        Primitive.Splat(attributes, baseClass),
        child is null ? Spread() : child);
}
