using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Styled accordion: the headless <see cref="BaseAccordion"/>; the styles draw the dividers and the open/close animation.</summary>
public sealed class BzAccordion : Component
{
    public SelectionMode SelectionMode { get; set; } = SelectionMode.Single;

    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public Signal<IReadOnlyList<string>>? Values { get; set; }

    public IReadOnlyList<string>? DefaultValues { get; set; }

    public Action<IReadOnlyList<string>>? OnValuesChange { get; set; }

    public bool Collapsible { get; set; }

    public Prop<bool> Disabled { get; set; }

    public int HeadingLevel { get; set; } = 3;

    public bool Region { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseAccordion
    {
        SelectionMode = SelectionMode,
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        Values = Values,
        DefaultValues = DefaultValues,
        OnValuesChange = OnValuesChange,
        Collapsible = Collapsible,
        Disabled = Disabled,
        HeadingLevel = HeadingLevel,
        Region = Region,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "accordion"), Class("bz-accordion flex w-full flex-col"), Splat(Attributes)],
    }.Render();
}

/// <summary>One section of a <see cref="BzAccordion"/>.</summary>
public sealed class BzAccordionItem : Component
{
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseAccordionItem
    {
        Value = Value,
        Disabled = Disabled,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "accordion-item"), Class("bz-accordion-item"), Splat(Attributes)],
    }.Render();
}

/// <summary>The heading button with the up/down chevrons that swap off its <c>aria-expanded</c>.</summary>
public sealed class BzAccordionTrigger : Component
{
    public Slot? ChildContent { get; set; }

    private const string BaseClasses =
        "bz-accordion-trigger group/accordion-trigger relative flex flex-1 items-start justify-between " +
        "border border-transparent transition-all outline-none disabled:pointer-events-none disabled:opacity-50";

    protected override Node Build()
    {
        var child = ChildContent;
        return new BaseAccordionTrigger
        {
            HeaderClass = "flex",
            Attributes = [Attr("data-slot", "accordion-trigger"), Class(BaseClasses), Splat(Attributes)],
            ChildContent = new Slot(() => new Content[]
            {
                child is null ? Spread() : child,
                new BzIcon
                {
                    Icon = BzGlyphs.ChevronDown,
                    Attributes = [Attr("data-slot", "accordion-trigger-icon"), Class("bz-accordion-trigger-icon pointer-events-none shrink-0 group-aria-expanded/accordion-trigger:hidden")],
                },
                new BzIcon
                {
                    Icon = BzGlyphs.ChevronUp,
                    Attributes = [Attr("data-slot", "accordion-trigger-icon"), Class("bz-accordion-trigger-icon pointer-events-none hidden shrink-0 group-aria-expanded/accordion-trigger:inline")],
                },
            }),
        }.Render();
    }
}

/// <summary>
/// The animated panel: the outer element clips and animates to the measured
/// <c>--bz-accordion-content-height</c>, the inner one holds the content at that height.
/// <see cref="Class"/> lands on the inner div.
/// </summary>
public sealed class BzAccordionContent : Component
{
    /// <summary>Extra classes for the inner content wrapper.</summary>
    public string? Class { get; set; }

    public Slot? ChildContent { get; set; }

    // Child combinator on purpose: prose conveniences for the content's own top-level paragraphs and
    // links, not for everything nested in the panel.
    private const string InnerClasses =
        "bz-accordion-content-inner h-(--bz-accordion-content-height) " +
        "[&>a]:underline [&>a]:underline-offset-3 [&>a]:hover:text-foreground [&>p:not(:last-child)]:mb-4";

    protected override Node Build()
    {
        var (cls, child) = (Class, ChildContent);
        return new BaseAccordionContent
        {
            Attributes = [Attr("data-slot", "accordion-content"), Html.Class("bz-accordion-content overflow-hidden"), Splat(Attributes)],
            ChildContent = new Slot(() => Div(Html.Class(Tw.Merge(InnerClasses, cls)), child is null ? Spread() : child)),
        }.Render();
    }
}
