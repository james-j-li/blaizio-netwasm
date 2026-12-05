// Port of Blaizio.Ui/Components/Sheet, on BaseDialog as upstream. Left out: the obsolete
// DismissOnOutsideClick root parameter, and ZIndex/OnExitComplete/OverlayLayer (set by
// BzDialogProvider for imperatively stacked sheets, which is not ported).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>A dialog that slides in from an edge. Same state API as <see cref="BaseDialog"/>.</summary>
public sealed class BzSheet : Component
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

/// <summary>Opens the sheet: a <see cref="BzButton"/> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzSheetTrigger : Component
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
            Attributes = [Attr("data-slot", "sheet-trigger"), Splat(Attributes)],
            RenderAs = RenderAs ?? new Slot<BzRenderProps>(p =>
                new BzButton { Variant = variant, Size = size, Attributes = p.Attributes, ChildContent = child }),
        }.Render();
    }
}

/// <summary>
/// The panel and its backdrop: a dialog window docked to <see cref="Side"/> (start and end are the
/// logical edges, mirrored under RTL) that slides in and out, with a close button in the corner
/// unless <see cref="ShowCloseButton"/> is off (hidden anyway while the sheet is locked).
/// </summary>
public sealed class BzSheetContent : Component
{
    public PanelSide Side { get; set; } = PanelSide.End;

    public bool ShowCloseButton { get; set; } = true;

    /// <summary>The corner close button's name for screen readers.</summary>
    public string CloseLabel { get; set; } = "Close";

    /// <summary>A press on the backdrop closes the sheet. Defaults to <see langword="true"/>.</summary>
    public bool DismissOnOutsideClick { get; set; } = true;

    public bool Inline { get; set; }

    /// <summary>Extra classes for the backdrop.</summary>
    public string? OverlayClass { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-sheet-content fixed z-50 flex flex-col gap-4 outline-none transition ease-in-out " +
        "data-open:animate-in data-closed:animate-out data-open:duration-500 data-closed:duration-300";

    internal static string SideClasses(PanelSide side) => side switch
    {
        PanelSide.End => "inset-y-0 end-0 h-full w-3/4 border-s sm:max-w-sm " +
            "ltr:data-open:slide-in-from-right ltr:data-closed:slide-out-to-right " +
            "rtl:data-open:slide-in-from-left rtl:data-closed:slide-out-to-left",
        PanelSide.Start => "inset-y-0 start-0 h-full w-3/4 border-e sm:max-w-sm " +
            "ltr:data-open:slide-in-from-left ltr:data-closed:slide-out-to-left " +
            "rtl:data-open:slide-in-from-right rtl:data-closed:slide-out-to-right",
        PanelSide.Top => "inset-x-0 top-0 h-auto border-b data-open:slide-in-from-top data-closed:slide-out-to-top",
        PanelSide.Bottom => "inset-x-0 bottom-0 h-auto border-t data-open:slide-in-from-bottom data-closed:slide-out-to-bottom",
        _ => "",
    };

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
                Attributes =
                [
                    Attr("data-slot", "sheet-content"),
                    Attr("data-side", BzButton.Kebab(Side)),
                    Class(Tw.Merge(BaseClasses, SideClasses(Side))),
                    Splat(Attributes),
                ],
                ChildContent = new Slot(() => new Content[]
                {
                    child is null ? Spread() : child,
                    showClose
                        ? new BaseDialogClose
                        {
                            Attributes = [Attr("data-slot", "sheet-close")],
                            RenderAs = new Slot<BzRenderProps>(p => new BzButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ButtonSize.IconSm,
                                Attributes = [Class("bz-sheet-close"), Splat(p.Attributes)],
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

/// <summary>Stacks the title and description at the top of the panel.</summary>
public sealed class BzSheetHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Div(Attr("data-slot", "sheet-header"), Primitive.Splat(Attributes, "bz-sheet-header flex flex-col"), ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The action row, pinned to the bottom of the panel.</summary>
public sealed class BzSheetFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Div(Attr("data-slot", "sheet-footer"), Primitive.Splat(Attributes, "bz-sheet-footer mt-auto flex flex-col gap-2"), ChildContent is null ? Spread() : ChildContent);
}

public sealed class BzSheetTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialogTitle
    {
        Attributes = [Attr("data-slot", "sheet-title"), Class("bz-sheet-title bz-font-heading"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

public sealed class BzSheetDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialogDescription
    {
        Attributes = [Attr("data-slot", "sheet-description"), Class("bz-sheet-description"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>Closes the sheet: an outline <see cref="BzButton"/> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzSheetClose : Component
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
            Attributes = [Attr("data-slot", "sheet-close"), Splat(Attributes)],
            RenderAs = RenderAs ?? new Slot<BzRenderProps>(p =>
                new BzButton { Variant = variant, Size = size, Attributes = p.Attributes, ChildContent = child }),
        }.Render();
    }
}
