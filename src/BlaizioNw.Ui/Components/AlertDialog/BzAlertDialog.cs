// Port of Blaizio.Ui/Components/AlertDialog, on BaseDialog as upstream. Left out: the obsolete
// DismissOnOutsideClick root parameter, and ZIndex/OnExitComplete/OverlayLayer (set by
// BzDialogProvider for imperatively stacked dialogs, which is not ported).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum AlertDialogSize { Default, Sm }

/// <summary>
/// A modal confirmation on the dialog machinery, always modal. The backdrop ignores presses: the user
/// chooses <see cref="BzAlertDialogAction"/> or <see cref="BzAlertDialogCancel"/> (Escape still closes,
/// unless <see cref="PreventDismiss"/>).
/// </summary>
public sealed class BzAlertDialog : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Escape no longer closes it either: only the action buttons do.</summary>
    public bool PreventDismiss { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialog
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        Modal = true,
        PreventDismiss = PreventDismiss,
        ChildContent = ChildContent,
        Attributes = Attributes,
    }.Render();
}

/// <summary>Opens the alert: a <see cref="BzButton"/> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzAlertDialogTrigger : Component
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
            Attributes = [Attr("data-slot", "alert-dialog-trigger"), Splat(Attributes)],
            RenderAs = RenderAs ?? new Slot<BzRenderProps>(p =>
                new BzButton { Variant = variant, Size = size, Attributes = p.Attributes, ChildContent = child }),
        }.Render();
    }
}

/// <summary>
/// The backdrop (which ignores presses) and the centred <c>role="alertdialog"</c> surface. No close
/// button: compose a header and a footer with Cancel and Action inside.
/// </summary>
public sealed class BzAlertDialogContent : Component
{
    public AlertDialogSize Size { get; set; } = AlertDialogSize.Default;

    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-alert-dialog-content group/alert-dialog-content fixed inset-0 z-50 m-auto grid h-fit w-full outline-none";

    protected override Node Build()
    {
        var inline = Inline;
        var attributes = Attributes;
        var size = Size;
        var child = ChildContent;
        return Contents.Of([], new Slot(() => new Content[]
        {
            new BaseDialogOverlay
            {
                DismissOnOutsideClick = false,
                Inline = inline,
                Attributes = [Attr("data-slot", "alert-dialog-overlay"), Class("bz-alert-dialog-overlay fixed inset-0 z-50")],
            },
            new BaseDialogContent
            {
                Role = "alertdialog",
                Inline = inline,
                Attributes =
                [
                    Attr("data-slot", "alert-dialog-content"),
                    Attr("data-size", size == AlertDialogSize.Sm ? "sm" : "default"),
                    Class(BaseClasses),
                    Splat(attributes),
                ],
                ChildContent = child,
            },
        }));
    }
}

/// <summary>Centres the title and description (left-aligned at the default size from <c>sm</c> up).</summary>
public sealed class BzAlertDialogHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Div(Attr("data-slot", "alert-dialog-header"), Primitive.Splat(Attributes, "bz-alert-dialog-header"), ChildContent is null ? Spread() : ChildContent);
}

/// <summary>An optional icon or illustration tile above the title.</summary>
public sealed class BzAlertDialogMedia : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Div(Attr("data-slot", "alert-dialog-media"), Primitive.Splat(Attributes, "bz-alert-dialog-media"), ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The action row. Put Cancel before Action, so focus lands on Cancel when the alert opens.</summary>
public sealed class BzAlertDialogFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "alert-dialog-footer"),
        Primitive.Splat(Attributes,
            "bz-alert-dialog-footer flex flex-col-reverse gap-2 " +
            "group-data-[size=sm]/alert-dialog-content:grid group-data-[size=sm]/alert-dialog-content:grid-cols-2 " +
            "sm:flex-row sm:justify-end"),
        ChildContent is null ? Spread() : ChildContent);
}

public sealed class BzAlertDialogTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialogTitle
    {
        Attributes = [Attr("data-slot", "alert-dialog-title"), Class("bz-alert-dialog-title bz-font-heading"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

public sealed class BzAlertDialogDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialogDescription
    {
        Attributes = [Attr("data-slot", "alert-dialog-description"), Class("bz-alert-dialog-description"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>The confirming button: runs <see cref="OnClick"/>, then closes the alert.</summary>
public sealed class BzAlertDialogAction : Component
{
    public ButtonVariant Variant { get; set; } = ButtonVariant.Default;

    public ButtonSize Size { get; set; } = ButtonSize.Default;

    public Action? OnClick { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => AlertDialogButton.Render(DialogContext.Current, "alert-dialog-action", "bz-alert-dialog-action", Variant, Size, OnClick, Attributes, ChildContent);
}

/// <summary>The dismissing button: runs <see cref="OnClick"/> if set, then closes the alert.</summary>
public sealed class BzAlertDialogCancel : Component
{
    public ButtonVariant Variant { get; set; } = ButtonVariant.Outline;

    public ButtonSize Size { get; set; } = ButtonSize.Default;

    public Action? OnClick { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => AlertDialogButton.Render(DialogContext.Current, "alert-dialog-cancel", "bz-alert-dialog-cancel", Variant, Size, OnClick, Attributes, ChildContent);
}

internal static class AlertDialogButton
{
    public static Node Render(DialogContext dialog, string slot, string hook, ButtonVariant variant, ButtonSize size, Action? onClick, Content[] attributes, Slot? child) =>
        new BzButton
        {
            Variant = variant,
            Size = size,
            Attributes = [Attr("data-slot", slot), Class(hook), Splat(attributes)],
            OnClick = () =>
            {
                onClick?.Invoke();
                dialog.SetOpen(false);
            },
            ChildContent = child,
        }.Render();
}
