using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Styled collapsible root: the headless <see cref="BaseCollapsible"/> plus its <c>data-slot</c> (it has no look of its own).</summary>
public sealed class BzCollapsible : Component
{
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; }

    public Action<bool>? OnOpenChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseCollapsible
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        OnOpenChange = OnOpenChange,
        Disabled = Disabled,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "collapsible"), Splat(Attributes)],
    }.Render();
}

/// <summary>
/// Styled collapsible trigger. Use <see cref="RenderAs"/> to put the behaviour on a styled
/// <see cref="BzButton"/>.
/// </summary>
public sealed class BzCollapsibleTrigger : Component
{
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseCollapsibleTrigger
    {
        RenderAs = RenderAs,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "collapsible-trigger"), Splat(Attributes)],
    }.Render();
}

/// <summary>
/// Styled collapsible content: the outer element clips and animates (the style's
/// collapsible-down/up keyframes target the measured <c>--bz-collapsible-content-height</c>); the
/// inner <c>div</c> holds the content at that height so it does not reflow while the height
/// animates. <see cref="Class"/> lands on the inner div; other attributes on the outer one.
/// </summary>
public sealed class BzCollapsibleContent : Component
{
    /// <summary>Extra classes for the inner content wrapper.</summary>
    public string? Class { get; set; }

    /// <summary>Keep the content in the page while closed, hidden (see <see cref="BaseCollapsibleContent.KeepRendered"/>).</summary>
    public bool KeepRendered { get; set; }

    public Slot? ChildContent { get; set; }

    private const string InnerClasses = "h-(--bz-collapsible-content-height)";

    protected override Node Build()
    {
        var (cls, child) = (Class, ChildContent);
        return new BaseCollapsibleContent
        {
            KeepRendered = KeepRendered,
            Attributes = [Attr("data-slot", "collapsible-content"), Html.Class("bz-collapsible-content overflow-hidden"), Splat(Attributes)],
            ChildContent = new Slot(() => Div(Html.Class(Tw.Merge(InnerClasses, cls)), child is null ? Spread() : child)),
        }.Render();
    }
}
