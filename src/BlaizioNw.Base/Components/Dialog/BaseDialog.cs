using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// What a <see cref="BaseDialog"/> shares with its trigger, overlay, content, title, description and
/// close button: the open state, modality and the ids that wire up ARIA.
/// </summary>
public sealed class DialogContext
{
    internal static readonly Context<DialogContext> Context = new("BlaizioNw.Dialog");

    internal DialogContext(Controllable<bool> state, bool modal, bool preventDismiss, string baseId)
    {
        State = state;
        Modal = modal;
        PreventDismiss = preventDismiss;
        ContentId = baseId + "-content";
        TitleId = baseId + "-title";
        DescriptionId = baseId + "-description";
        TriggerId = baseId + "-trigger";
    }

    public Controllable<bool> State { get; }

    /// <summary>Whether the dialog is open (tracked).</summary>
    public bool Open => State.Value;

    public bool Modal { get; }

    /// <summary>Escape and a press on the backdrop do not close it; an explicit close still does.</summary>
    public bool PreventDismiss { get; }

    public string ContentId { get; }

    public string TitleId { get; }

    public string DescriptionId { get; }

    /// <summary>Marks the trigger, so a press on it is not "outside" the content.</summary>
    public string TriggerId { get; }

    /// <summary>A title is rendered: the content is labelled by it. A dangling aria-labelledby is worse than none.</summary>
    public Signal<bool> HasTitle { get; } = new(false);

    public Signal<bool> HasDescription { get; } = new(false);

    public void SetOpen(bool open) => State.Set(open);

    /// <summary>The dialog this part is inside. Throws outside a <see cref="BaseDialog"/>.</summary>
    public static DialogContext Current => Use(Context);
}

/// <summary>
/// A window overlaid on the page. Renders no box of its own: it owns the open state and shares it
/// with <see cref="BaseDialogTrigger"/>, <see cref="BaseDialogOverlay"/>, <see cref="BaseDialogContent"/>,
/// <see cref="BaseDialogTitle"/>, <see cref="BaseDialogDescription"/> and <see cref="BaseDialogClose"/>.
/// </summary>
public sealed class BaseDialog : Component
{
    /// <summary>Controlled open state (<c>@bind-Open</c>). Leave unset for uncontrolled.</summary>
    public Signal<bool>? Open { get; set; }

    /// <summary>Initial state when uncontrolled.</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Called when the user opens or closes the dialog.</summary>
    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Modal (the default): traps focus, locks page scroll, and the overlay covers the page.</summary>
    public bool Modal { get; set; } = true;

    /// <summary>Locks the dialog: Escape and the backdrop no longer close it.</summary>
    public bool PreventDismiss { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var context = new DialogContext(
            new Controllable<bool>(Open, DefaultOpen, OnOpenChange),
            Modal,
            PreventDismiss,
            UseId("bz-dialog"));
        Provide(DialogContext.Context, context);
        BzScripts.Preload(Modal ? ["focusScope", "dismissableLayer", "scrollLock"] : ["focusScope", "dismissableLayer"]);
        return Contents.Of(Attributes, ChildContent);
    }
}

/// <summary>Opens (or toggles) the dialog.</summary>
public sealed class BaseDialogTrigger : Component
{
    /// <summary>Render your own element with the trigger's attributes.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var dialog = DialogContext.Current;
        Content[] attrs =
        [
            Attr("type", "button"),
            Attr("aria-haspopup", "dialog"),
            Attr("aria-controls", dialog.ContentId),
            Attr("aria-expanded", () => Primitive.Aria(dialog.Open)),
            Attr("data-state", () => Primitive.OpenState(dialog.Open)),
            Attr("data-bz-dialog-trigger", dialog.TriggerId),
            Splat(Attributes),
            OnClick(() => dialog.SetOpen(!dialog.State.Signal.Peek())),
        ];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}

/// <summary>The backdrop of a modal dialog. A press on it closes the dialog unless that is prevented.</summary>
public sealed class BaseDialogOverlay : Component
{
    /// <summary>A press on the backdrop closes the dialog. Defaults to <see langword="true"/>.</summary>
    public bool DismissOnOutsideClick { get; set; } = true;

    /// <summary>Render in place instead of at the end of the body.</summary>
    public bool Inline { get; set; }

    protected override Node Build()
    {
        var dialog = DialogContext.Current;
        var attributes = Attributes;
        var dismiss = DismissOnOutsideClick && !dialog.PreventDismiss;
        Content overlay = When(
            () => dialog.Open && dialog.Modal,
            () =>
            {
                Element el = null!;
                el = Div(
                    Attr("data-bz-dialog-overlay", ""),
                    Attr("aria-hidden", "true"),
                    Splat(attributes),
                    On("pointerdown", e =>
                    {
                        if (dismiss && e.IsTarget(el))
                        {
                            dialog.SetOpen(false);
                        }
                    }));
                return el;
            })
            .AnimateExit();
        return Inline ? Contents.Of([], new Slot(() => overlay)) : Contents.Of([], new Slot(() => Portal("body", overlay)));
    }
}

/// <summary>
/// The window: a <c>role="dialog"</c> surface that keeps focus (trapped when modal), is labelled by
/// its title and described by its description, closes on Escape (as the topmost dismissable layer)
/// and locks page scroll while a modal one is open. It plays the style's exit animation before it
/// leaves (<c>data-state="closed"</c>).
/// </summary>
public sealed class BaseDialogContent : Component
{
    /// <summary>The ARIA role: <c>dialog</c>, or <c>alertdialog</c> for an alert dialog.</summary>
    public string Role { get; set; } = "dialog";

    /// <summary>Render in place instead of at the end of the body.</summary>
    public bool Inline { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var dialog = DialogContext.Current;
        var dir = BaseDirectionProvider.Current;
        var attributes = Attributes;
        var role = Role;
        var child = ChildContent;
        var inline = Inline;
        Content surface = When(
            () => dialog.Open,
            () => Surface(dialog, role, attributes, child, inline ? null : dir))
            .AnimateExit();
        return Inline ? Contents.Of([], new Slot(() => surface)) : Contents.Of([], new Slot(() => Portal("body", surface)));
    }

    // Built inside the When branch, so its scripts attach when it mounts and detach the moment the
    // dialog closes (its exit animation then plays on an inert node).
    private static Element Surface(DialogContext dialog, string role, Content[] attributes, Slot? child, Direction? portalDir)
    {
        {
            var surface = Div(
                Attr("role", role),
                Id(dialog.ContentId),
                Attr("tabindex", "-1"),
                dialog.Modal ? Attr("aria-modal", "true") : Spread(),
                Attr("aria-labelledby", () => dialog.HasTitle.Value ? dialog.TitleId : null),
                Attr("aria-describedby", () => dialog.HasDescription.Value ? dialog.DescriptionId : null),
                portalDir is { } d ? Attr("dir", d.ToAttribute()) : Spread(),
                Splat(attributes),
                child is null ? Spread() : child);

            Surfaces.FocusScope(surface, trapped: dialog.Modal, loop: dialog.Modal);
            // Escape only: a press outside is the overlay's to judge, and a dialog without one stays open.
            Surfaces.DismissableLayer(
                surface,
                () =>
                {
                    if (!dialog.PreventDismiss)
                    {
                        dialog.SetOpen(false);
                    }
                },
                dismissOnEscape: true,
                dismissOnOutsidePress: false);
            if (dialog.Modal)
            {
                Surfaces.ScrollLock();
            }

            return surface;
        }
    }
}

/// <summary>The dialog's accessible name. Renders an <c>h2</c>.</summary>
public sealed class BaseDialogTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var dialog = DialogContext.Current;
        dialog.HasTitle.Value = true;
        OnCleanup(() => dialog.HasTitle.Value = false);
        return H2(Id(dialog.TitleId), Splat(Attributes), ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The dialog's description. Renders a <c>p</c>.</summary>
public sealed class BaseDialogDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var dialog = DialogContext.Current;
        dialog.HasDescription.Value = true;
        OnCleanup(() => dialog.HasDescription.Value = false);
        return P(Id(dialog.DescriptionId), Splat(Attributes), ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>Closes the dialog.</summary>
public sealed class BaseDialogClose : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var dialog = DialogContext.Current;
        Content[] attrs = [Attr("type", "button"), Splat(Attributes), OnClick(() => dialog.SetOpen(false))];
        return Primitive.Render("button", attrs, ChildContent, RenderAs);
    }
}
