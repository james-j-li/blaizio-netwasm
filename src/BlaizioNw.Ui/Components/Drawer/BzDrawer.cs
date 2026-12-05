// Port of Blaizio.Ui/Components/Drawer, on BaseDialog as upstream, with drag-to-dismiss and snap
// points from ts/drawerDrag.ts. Changed: BzDrawerProvider does not relay the drawer's surface out of
// the scaled wrapper - the surface is portalled to the body already (unless Inline), so the provider
// only tracks whether a scaling drawer is open. Left out: the obsolete DismissOnOutsideClick root
// parameter, and ZIndex/OnExitComplete/OverlayLayer (set by BzDialogProvider for imperatively stacked
// drawers, which is not ported).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A dialog that slides in from an edge and can be dragged towards that edge to dismiss. Same state
/// API as <see cref="BaseDialog"/>; <see cref="PreventDismiss"/> also stops the drag from closing it.
/// </summary>
public sealed class BzDrawer : Component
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

/// <summary>
/// Scales the content it wraps back while a drawer with <see cref="BzDrawerContent.ScaleBackground"/>
/// is open (the "indent" effect). Place it over a dark surface so the inset shows.
/// </summary>
public sealed class BzDrawerProvider : Component
{
    internal static readonly Context<BzDrawerProvider?> Context = new("BlaizioNw.Ui.DrawerProvider", null);

    private readonly Signal<int> _scaling = new(0);

    public Slot? ChildContent { get; set; }

    internal void SetScaled(bool on) => _scaling.Value = Math.Max(0, _scaling.Peek() + (on ? 1 : -1));

    protected override Node Build()
    {
        Provide(Context, this);
        return Div(
            Primitive.Splat(Attributes,
                "bz-drawer-scale-bg h-full origin-top transition-[transform,translate,border-radius,scale] duration-500 ease-[cubic-bezier(0.32,0.72,0,1)] data-[scaled=on]:scale-[0.965] data-[scaled=on]:translate-y-3 data-[scaled=on]:overflow-hidden data-[scaled=on]:rounded-2xl"),
            Attr("data-scaled", () => _scaling.Value > 0 ? "on" : "off"),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>Opens the drawer: a <see cref="BzButton"/> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzDrawerTrigger : Component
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
            Attributes = [Attr("data-slot", "drawer-trigger"), Splat(Attributes)],
            RenderAs = RenderAs ?? new Slot<BzRenderProps>(p =>
                new BzButton { Variant = variant, Size = size, Attributes = p.Attributes, ChildContent = child }),
        }.Render();
    }
}

/// <summary>
/// The panel and its backdrop: a dialog window docked to <see cref="Side"/>, which slides in and out
/// and follows the pointer when dragged towards its edge (a far or fast enough release dismisses it;
/// otherwise it springs back, or settles on the nearest of <see cref="SnapPoints"/>).
/// </summary>
public sealed class BzDrawerContent : Component
{
    public PanelSide Side { get; set; } = PanelSide.Bottom;

    /// <summary>Show the drag handle. Unset: only on bottom drawers.</summary>
    public bool? ShowHandle { get; set; }

    public bool ShowCloseButton { get; set; } = true;

    public string CloseLabel { get; set; } = "Close";

    /// <summary>
    /// Resting positions, each the fraction (0..1] of the panel visible there (1 = fully open). A drag
    /// below the lowest dismisses. Empty: no snapping.
    /// </summary>
    public IReadOnlyList<double>? SnapPoints { get; set; }

    /// <summary>The active snap fraction: where the drawer opens, written back as the user drags between snaps.</summary>
    public Signal<double>? SnapPoint { get; set; }

    /// <summary>Called with the new snap fraction when the drawer settles on another snap.</summary>
    public Action<double>? OnSnapPointChange { get; set; }

    /// <summary>Scale the content of an ancestor <see cref="BzDrawerProvider"/> back while open.</summary>
    public bool ScaleBackground { get; set; }

    public bool DismissOnOutsideClick { get; set; } = true;

    public bool Inline { get; set; }

    public string? OverlayClass { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-drawer-content group/drawer-content fixed z-50 flex h-auto flex-col gap-4 outline-none transition ease-in-out " +
        "data-open:animate-in data-closed:animate-out data-open:duration-500 data-closed:duration-300 " +
        "data-closed:data-[dragging]:!animate-none " +
        "data-[snap]:data-open:!animate-none";

    internal static string SideClasses(PanelSide side) => side switch
    {
        PanelSide.Bottom => "inset-x-0 bottom-0 mt-24 max-h-[80vh] rounded-t-xl border-t data-open:slide-in-from-bottom data-closed:slide-out-to-bottom data-[snap]:translate-y-full",
        PanelSide.Top => "inset-x-0 top-0 mb-24 max-h-[80vh] rounded-b-xl border-b data-open:slide-in-from-top data-closed:slide-out-to-top data-[snap]:-translate-y-full",
        PanelSide.Start => "inset-y-0 start-0 w-3/4 border-e rounded-e-xl sm:max-w-sm " +
            "ltr:data-open:slide-in-from-left ltr:data-closed:slide-out-to-left " +
            "rtl:data-open:slide-in-from-right rtl:data-closed:slide-out-to-right " +
            "data-[snap]:ltr:-translate-x-full data-[snap]:rtl:translate-x-full",
        PanelSide.End => "inset-y-0 end-0 w-3/4 border-s rounded-s-xl sm:max-w-sm " +
            "ltr:data-open:slide-in-from-right ltr:data-closed:slide-out-to-right " +
            "rtl:data-open:slide-in-from-left rtl:data-closed:slide-out-to-left " +
            "data-[snap]:ltr:translate-x-full data-[snap]:rtl:-translate-x-full",
        _ => "",
    };

    protected override Node Build()
    {
        var dialog = DialogContext.Current;
        var provider = ScaleBackground ? Use(BzDrawerProvider.Context) : null;
        var scripts = BzScripts.Current;
        var side = Side;
        var child = ChildContent;
        var showClose = ShowCloseButton && !dialog.PreventDismiss;
        var showHandle = ShowHandle ?? side == PanelSide.Bottom;
        var closeLabel = CloseLabel;
        // Only the fractions the script can use: 25 (for 25%) or 0 would park the drawer off screen.
        var snaps = (SnapPoints ?? []).Where(f => f is > 0 and <= 1).OrderBy(f => f).ToArray();
        var snapPoint = SnapPoint;
        var initialSnap = snapPoint?.Peek();
        var onSnapChange = OnSnapPointChange;

        // Runs inside the open surface's scope (its child slot): attaches when the surface mounts,
        // detaches the moment the drawer closes.
        void WhileOpen()
        {
            if (provider is not null)
            {
                OnMount(() => provider.SetScaled(true));
                OnCleanup(() => provider.SetScaled(false));
            }

            IBzScriptHandle? drag = null;
            OnMount(() =>
            {
                var active = snaps.Length == 0 ? 0 : snapPoint is null ? snaps.Length - 1 : Nearest(snaps, snapPoint.Peek());
                drag = scripts.Create("drawerDrag", "createDrawerDrag", new BzArgs()
                    .String(dialog.ContentId)
                    .Ref(BzCallbacks.WithResult((method, args) =>
                    {
                        switch (method)
                        {
                            case "OnDragDismiss":
                                if (dialog.PreventDismiss)
                                {
                                    return "false";
                                }

                                dialog.SetOpen(false);
                                // A controlled drawer whose handler kept it open refused: the panel springs back.
                                return dialog.State.Signal.Peek() ? "false" : "true";
                            case "OnSnapChanged":
                                var index = args[0].AsInt();
                                if (index >= 0 && index < snaps.Length)
                                {
                                    if (snapPoint is not null)
                                    {
                                        snapPoint.Value = snaps[index];
                                    }

                                    onSnapChange?.Invoke(snaps[index]);
                                }

                                return null;
                            default:
                                return null;
                        }
                    }))
                    .Object(o =>
                    {
                        o.Name("direction").String(BzButton.Kebab(side))
                            .Name("closeThreshold").Number(0.4)
                            .Name("velocityThreshold").Number(0.4)
                            .Name("dismissible").Bool(!dialog.PreventDismiss)
                            .Name("snapPoints").BeginArray();
                        foreach (var f in snaps)
                        {
                            o.Number(f);
                        }

                        o.EndArray().Name("activeSnap").Number(active);
                    }));
                if (snaps.Length > 0)
                {
                    // With snap points the script owns the open motion: from hidden to the active snap.
                    drag.Invoke("open");
                }
            });
            OnCleanup(() =>
            {
                drag?.Dispose();
                // Reopen where it first opened, not where it was last dragged.
                if (snapPoint is not null && initialSnap is { } init && Math.Abs(snapPoint.Peek() - init) > 1e-9)
                {
                    snapPoint.Value = init;
                    onSnapChange?.Invoke(init);
                }
            });
        }

        return Contents.Of([], new Slot(() => new Content[]
        {
            new BzDialogOverlay
            {
                DismissOnOutsideClick = DismissOnOutsideClick,
                Inline = Inline,
                Attributes = [Attr("data-drawer-overlay", dialog.ContentId), OverlayClass is null ? Spread() : Class(OverlayClass)],
            },
            new BaseDialogContent
            {
                Inline = Inline,
                Attributes =
                [
                    Attr("data-slot", "drawer-content"),
                    Attr("data-side", BzButton.Kebab(side)),
                    snaps.Length > 0 ? Attr("data-snap", "") : Spread(),
                    Class(Tw.Merge(BaseClasses, SideClasses(side))),
                    Splat(Attributes),
                ],
                ChildContent = new Slot(() =>
                {
                    WhileOpen();
                    return new Content[]
                    {
                        showHandle ? Div(Attr("data-slot", "drawer-handle"), Attr("data-drawer-handle", ""), Class("bz-drawer-handle"), Attr("aria-hidden", "true")) : Spread(),
                        child is null ? Spread() : child,
                        showClose
                            ? new BaseDialogClose
                            {
                                Attributes = [Attr("data-slot", "drawer-close")],
                                RenderAs = new Slot<BzRenderProps>(p => new BzButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ButtonSize.IconSm,
                                    Attributes = [Class("bz-drawer-close"), Splat(p.Attributes)],
                                    ChildContent = new Slot(() => new Content[]
                                    {
                                        new BzIcon { Icon = BzGlyphs.X },
                                        Span(Class("sr-only"), Text(closeLabel)),
                                    }),
                                }),
                            }
                            : Spread(),
                    };
                }),
            },
        }));
    }

    private static int Nearest(double[] fractions, double value)
    {
        var best = 0;
        var bestDist = double.MaxValue;
        for (var i = 0; i < fractions.Length; i++)
        {
            var d = Math.Abs(fractions[i] - value);
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }

        return best;
    }
}

/// <summary>Stacks the title and description (centred on top and bottom drawers).</summary>
public sealed class BzDrawerHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "drawer-header"),
        Primitive.Splat(Attributes,
            "bz-drawer-header flex flex-col " +
            "group-data-[side=bottom]/drawer-content:text-center group-data-[side=top]/drawer-content:text-center md:text-start"),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>The action row, pinned to the bottom of the panel.</summary>
public sealed class BzDrawerFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Div(Attr("data-slot", "drawer-footer"), Primitive.Splat(Attributes, "bz-drawer-footer mt-auto flex flex-col gap-2"), ChildContent is null ? Spread() : ChildContent);
}

public sealed class BzDrawerTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialogTitle
    {
        Attributes = [Attr("data-slot", "drawer-title"), Class("bz-drawer-title bz-font-heading"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

public sealed class BzDrawerDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseDialogDescription
    {
        Attributes = [Attr("data-slot", "drawer-description"), Class("bz-drawer-description"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>Closes the drawer: an outline <see cref="BzButton"/> unless <see cref="RenderAs"/> says otherwise.</summary>
public sealed class BzDrawerClose : Component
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
            Attributes = [Attr("data-slot", "drawer-close"), Splat(Attributes)],
            RenderAs = RenderAs ?? new Slot<BzRenderProps>(p =>
                new BzButton { Variant = variant, Size = size, Attributes = p.Attributes, ChildContent = child }),
        }.Render();
    }
}
