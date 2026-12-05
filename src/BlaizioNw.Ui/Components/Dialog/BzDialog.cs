using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Styled dialog root. Same state API as <see cref="BaseDialog"/>.</summary>
public sealed class BzDialog : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public bool Modal { get; set; } = true;

    public bool PreventDismiss { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialog
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        Modal = Modal,
        PreventDismiss = PreventDismiss,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>Opens the dialog: a <see cref="BzButton"/> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzDialogTrigger : Component
{
    public ButtonVariant Variant { get; set; } = ButtonVariant.Default;

    public ButtonSize Size { get; set; } = ButtonSize.Default;

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var (variant, size, child) = (Variant, Size, ChildContent);
        return new BaseDialogTrigger
        {
            Attributes = [Attr("data-slot", "dialog-trigger"), Splat(Attributes)],
            RenderAs = RenderAs ?? new Slot<BzRenderProps>(p =>
                new BzButton { Variant = variant, Size = size, Attributes = p.Attributes, ChildContent = child }),
        }.Render();
    }
}

/// <summary>The dimmed backdrop.</summary>
public sealed class BzDialogOverlay : Component
{
    public bool DismissOnOutsideClick { get; set; } = true;

    public bool Inline { get; set; }

    protected override Node Build() => new BaseDialogOverlay
    {
        DismissOnOutsideClick = DismissOnOutsideClick,
        Inline = Inline,
        Attributes = [Attr("data-slot", "dialog-overlay"), Class("bz-dialog-overlay fixed inset-0 isolate z-50"), Splat(Attributes)],
    }.Render();
}

/// <summary>
/// The window and its backdrop, centred, with a close button in the corner unless
/// <see cref="ShowCloseButton"/> is off (hidden anyway while the dialog is locked).
/// </summary>
public sealed class BzDialogContent : Component
{
    public bool ShowCloseButton { get; set; } = true;

    /// <summary>The corner close button's name for screen readers.</summary>
    public string CloseLabel { get; set; } = "Close";

    public bool DismissOnOutsideClick { get; set; } = true;

    public bool Inline { get; set; }

    /// <summary>Extra classes for the backdrop.</summary>
    public string? OverlayClass { get; set; }

    public Slot? ChildContent { get; set; }

    // Centred with inset-0 and m-auto rather than a translate: a transform would make the window the
    // containing block of fixed descendants, trapping a nested dialog's overlay inside it.
    internal const string BaseClasses = "bz-dialog-content fixed inset-0 z-50 m-auto h-fit w-full outline-none";

    protected override Node Build()
    {
        var dialog = DialogContext.Current;
        var child = ChildContent;
        var showClose = ShowCloseButton && !dialog.PreventDismiss;
        var closeLabel = CloseLabel;
        return Contents.Of([], new Slot(() => new Content[]
        {
            new BzDialogOverlay
            {
                DismissOnOutsideClick = DismissOnOutsideClick,
                Inline = Inline,
                Attributes = OverlayClass is null ? [] : [Class(OverlayClass)],
            },
            new BaseDialogContent
            {
                Inline = Inline,
                Attributes = [Attr("data-slot", "dialog-content"), Class(BaseClasses), Splat(Attributes)],
                ChildContent = new Slot(() => new Content[]
                {
                    child is null ? Spread() : child,
                    showClose
                        ? new BaseDialogClose
                        {
                            Attributes = [Attr("data-slot", "dialog-close")],
                            RenderAs = new Slot<BzRenderProps>(p => new BzButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ButtonSize.IconSm,
                                Attributes = [Class("bz-dialog-close"), Splat(p.Attributes)],
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzIcon { Icon = BzGlyphs.X },
                                    Span(Class("sr-only"), Text(closeLabel)),
                                }),
                            }),
                        }
                        : Spread(),
                }),
            },
        }));
    }
}

/// <summary>Title and description, stacked.</summary>
public sealed class BzDialogHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Div(Attr("data-slot", "dialog-header"), Primitive.Splat(Attributes, "bz-dialog-header flex flex-col"), ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The actions row, with an outline Close button first when <see cref="ShowCloseButton"/> is on.</summary>
public sealed class BzDialogFooter : Component
{
    public bool ShowCloseButton { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "dialog-footer"),
        Primitive.Splat(Attributes, "bz-dialog-footer flex flex-col-reverse gap-2 sm:flex-row sm:justify-end"),
        ChildContent is null ? Spread() : ChildContent,
        ShowCloseButton
            ? new BzDialogClose { ChildContent = new Slot(() => "Close") }
            : Spread());
}

public sealed class BzDialogTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialogTitle
    {
        Attributes = [Attr("data-slot", "dialog-title"), Class("bz-dialog-title bz-font-heading"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

public sealed class BzDialogDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialogDescription
    {
        Attributes = [Attr("data-slot", "dialog-description"), Class("bz-dialog-description"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>Closes the dialog: an outline <see cref="BzButton"/> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzDialogClose : Component
{
    public ButtonVariant Variant { get; set; } = ButtonVariant.Outline;

    public ButtonSize Size { get; set; } = ButtonSize.Default;

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var (variant, size, child) = (Variant, Size, ChildContent);
        return new BaseDialogClose
        {
            Attributes = [Splat(Attributes)],
            RenderAs = RenderAs ?? new Slot<BzRenderProps>(p =>
                new BzButton { Variant = variant, Size = size, Attributes = p.Attributes, ChildContent = child }),
        }.Render();
    }
}
