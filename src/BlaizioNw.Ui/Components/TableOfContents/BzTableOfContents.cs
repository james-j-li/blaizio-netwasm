// Port of Blaizio.Ui/Components/TableOfContents (BzTableOfContents, TocPosition, TocVariant). The
// [Description] attribute names become ToAttribute() switches (no reflection). ItemContent and
// PeekContent are Funcs returning nodes, like BaseTableOfContents.ItemContent. The dock wave's sibling
// rules live in upstream blaizio.css (bz-toc-wave), which this port's stylesheet carries.
// Deviation: the links add no-underline, standing in for the preflight this stylesheet does not have.
using System;
using System.Collections.Generic;
using System.Globalization;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Where a <see cref="BzTableOfContents"/> sits. <see cref="Inline"/> leaves it in the layout flow; every
/// other value floats it against an edge of the viewport (logical edges: Start is the left in LTR).
/// </summary>
public enum TocPosition
{
    Inline,
    StartTop,
    StartCenter,
    StartBottom,
    EndTop,
    EndCenter,
    EndBottom,
}

/// <summary>How a <see cref="BzTableOfContents"/> presents its headings.</summary>
public enum TocVariant
{
    /// <summary>A plain list of links, indented by heading level (the default).</summary>
    List,

    /// <summary>The list against a hairline rail, with one indicator bar that slides between sections.</summary>
    Rail,

    /// <summary>A column of marks sized by level; the labels slide in when the panel is hovered or focused.</summary>
    Marks,

    /// <summary>The rail with a progress track that fills as the tracked region scrolls.</summary>
    Progress,

    /// <summary>Marks only; hovering one pops that section's label beside it.</summary>
    Peek,
}

/// <summary>The layout classes and attribute values behind <see cref="TocPosition"/> and <see cref="TocVariant"/>.</summary>
public static class TocPositionExtensions
{
    /// <summary>True for every value that takes the panel out of the layout flow.</summary>
    public static bool IsFloating(this TocPosition position) => position != TocPosition.Inline;

    /// <summary>The positioning utilities for a floating panel (empty for <see cref="TocPosition.Inline"/>).</summary>
    public static string Classes(this TocPosition position) => position switch
    {
        TocPosition.Inline => string.Empty,
        TocPosition.StartTop => "fixed z-30 start-6 top-6",
        TocPosition.StartCenter => "fixed z-30 start-6 inset-y-6 my-auto h-fit",
        TocPosition.StartBottom => "fixed z-30 start-6 bottom-6",
        TocPosition.EndTop => "fixed z-30 end-6 top-6",
        TocPosition.EndCenter => "fixed z-30 end-6 inset-y-6 my-auto h-fit",
        _ => "fixed z-30 end-6 bottom-6",
    };

    /// <summary>The <c>data-position</c> value.</summary>
    public static string ToAttribute(this TocPosition position) => position switch
    {
        TocPosition.Inline => "inline",
        TocPosition.StartTop => "start-top",
        TocPosition.StartCenter => "start-center",
        TocPosition.StartBottom => "start-bottom",
        TocPosition.EndTop => "end-top",
        TocPosition.EndCenter => "end-center",
        _ => "end-bottom",
    };

    /// <summary>The <c>data-variant</c> value.</summary>
    public static string ToAttribute(this TocVariant variant) => variant switch
    {
        TocVariant.List => "list",
        TocVariant.Rail => "rail",
        TocVariant.Marks => "marks",
        TocVariant.Progress => "progress",
        _ => "peek",
    };
}

/// <summary>
/// Styled TableOfContents - the "On This Page" panel: a muted link per heading, indented by level, the
/// section in view highlighted (data-active, set by the scrollspy). Hidden on pages without headings.
/// Five looks (<see cref="Variant"/>) and a floating <see cref="Position"/>.
/// </summary>
public sealed class BzTableOfContents : Component
{
    private const string LinkFocus =
        "rounded-sm border border-transparent outline-none no-underline " +
        "focus-visible:border-ring focus-visible:ring-2 focus-visible:ring-ring/50";

    /// <summary>The panel's title. Defaults to "On This Page". Set null to omit it.</summary>
    public string? Title { get; set; } = "On This Page";

    public TocVariant Variant { get; set; } = TocVariant.List;

    /// <summary>Gives <see cref="TocVariant.Peek"/>'s column a dock-style magnification.</summary>
    public bool Wave { get; set; }

    /// <summary>Base length, in rem, of a section-level line at rest for Marks and Peek.</summary>
    public double? MarkWidth { get; set; }

    /// <summary>How far, in rem, the line under the pointer grows when <see cref="Wave"/> is on.</summary>
    public double? WaveAmplitude { get; set; }

    public TocPosition Position { get; set; } = TocPosition.Inline;

    public string ContentSelector { get; set; } = "main";

    public string HeadingSelector { get; set; } = "h2, h3";

    public int TopOffset { get; set; }

    public string? RootSelector { get; set; }

    public bool UpdateHash { get; set; } = true;

    /// <summary>Pins an inline panel with <c>position: sticky</c> below a header (<c>top-20 self-start</c>).</summary>
    public bool Sticky { get; set; }

    /// <summary>Extra classes for each link, merged over the defaults.</summary>
    public string? LinkClass { get; set; }

    /// <summary>Extra classes for the title, merged over the defaults.</summary>
    public string? TitleClass { get; set; }

    /// <summary>Replaces the title entirely.</summary>
    public Slot? TitleContent { get; set; }

    /// <summary>Replaces the link for each heading. Keep <c>href="#id"</c> and <c>data-toc-id="id"</c>.</summary>
    public Func<TocHeading, Node>? ItemContent { get; set; }

    /// <summary>The card a <see cref="TocVariant.Peek"/> mark shows while hovered or focused.</summary>
    public Slot<TocHeading>? PeekContent { get; set; }

    private bool HasRail => Variant is TocVariant.Rail or TocVariant.Progress;

    private string RailInset => Position.IsFloating() ? "start-3" : "start-0";

    private bool OpensInward => Position is TocPosition.EndTop or TocPosition.EndCenter or TocPosition.EndBottom;

    protected override Node Build()
    {
        var header = new List<Content>();
        if (TitleContent is not null)
        {
            header.Add(TitleContent);
        }
        else if (Title is not null)
        {
            header.Add(P(Attr("data-slot", "toc-title"), Class(TitleClasses()), Text(Title)));
        }

        if (HasRail)
        {
            // Absolutely positioned decorations, measured by the spy and handed over as custom properties.
            header.Add(Span(Attr("data-slot", "toc-track"), Attr("aria-hidden", "true"), Class(TrackClasses())));
            if (Variant is TocVariant.Progress)
            {
                header.Add(Span(Attr("data-slot", "toc-progress"), Attr("aria-hidden", "true"), Class(ProgressClasses())));
            }

            header.Add(Span(Attr("data-slot", "toc-indicator"), Attr("aria-hidden", "true"), Class(IndicatorClasses())));
        }

        var headerContent = header.ToArray();
        return new BaseTableOfContents
        {
            ContentSelector = ContentSelector,
            HeadingSelector = HeadingSelector,
            TopOffset = TopOffset,
            RootSelector = RootSelector,
            UpdateHash = UpdateHash,
            Attributes =
            [
                Class(RootClasses()),
                Attr("data-slot", "toc"),
                Attr("data-variant", Variant.ToAttribute()),
                Attr("data-position", Position.ToAttribute()),
                CssVarStyle() is { } style ? Style(style) : Spread(),
                Splat(Attributes),
            ],
            HeaderContent = headerContent.Length == 0 ? null : new Slot(() => headerContent),
            ItemContent = ItemContent ?? Link,
        }.Render();
    }

    private Node Link(TocHeading heading)
    {
        var common = new Content[]
        {
            Attr("href", "#" + heading.Id),
            Attr("data-toc-id", heading.Id),
            Attr("data-slot", "toc-link"),
            Class(LinkClasses(heading)),
        };

        if (Variant is TocVariant.Peek)
        {
            // Per-heading reveal: only the hovered (or focused) mark shows its label. The label is in
            // the DOM at all times - opacity hides it from the eye, never from a screen reader or Tab.
            return A(
                Spread(common),
                Span(Attr("data-slot", "toc-mark"), Attr("aria-hidden", "true"), Class(MarkClasses)),
                Span(
                    Attr("data-slot", "toc-peek"),
                    Class(PeekClasses()),
                    PeekContent is not null ? PeekContent.With(heading) : Span(Class("block font-medium"), Text(heading.Text))));
        }

        if (Variant is TocVariant.Marks)
        {
            return A(
                Spread(common),
                Span(Attr("data-slot", "toc-mark"), Attr("aria-hidden", "true"), Class(MarkClasses)),
                Span(Attr("data-slot", "toc-label"), Class(LabelClasses), Text(heading.Text)));
        }

        return A(Spread(common), Text(heading.Text));
    }

    // The sizing knobs travel as custom properties on the nav (invariant culture). Null when neither
    // is set, so the spy's own properties on the same style attribute are never overwritten.
    private string? CssVarStyle()
    {
        if (MarkWidth is null && WaveAmplitude is null)
        {
            return null;
        }

        var parts = new List<string>(2);
        if (MarkWidth is { } width)
        {
            parts.Add(string.Format(CultureInfo.InvariantCulture, "--bz-toc-mark-base:{0}rem", width));
        }

        if (WaveAmplitude is { } amplitude)
        {
            parts.Add(string.Format(CultureInfo.InvariantCulture, "--bz-toc-wave-amp:{0}rem", amplitude));
        }

        return string.Join(";", parts);
    }

    private string RootClasses() => Tw.Merge(
        "bz-toc text-sm",
        Variant is TocVariant.List ? null : "group/toc relative",
        Variant is TocVariant.Marks
            ? "flex w-fit flex-col gap-px rounded-lg p-2 transition-[background-color,box-shadow,gap] duration-300 " +
              "hover:gap-1 has-focus-visible:gap-1 " +
              "hover:bg-popover hover:shadow-md has-focus-visible:bg-popover has-focus-visible:shadow-md"
            : null,
        Variant is TocVariant.Peek
            ? Wave ? "bz-toc-wave flex w-fit flex-col gap-0.5 py-1" : "flex w-fit flex-col gap-1 py-1"
            : null,
        Position.IsFloating() && Variant is not (TocVariant.Marks or TocVariant.Peek)
            ? "max-h-[min(24rem,80vh)] w-56 overflow-y-auto rounded-lg p-3 scrollbar-thin"
            : null,
        Position.IsFloating() ? Position.Classes() : Sticky ? "sticky top-20 self-start" : null);

    private string TitleClasses() => Tw.Merge(
        "bz-toc-title text-foreground mb-2 font-medium",
        Variant is TocVariant.Marks or TocVariant.Peek ? "sr-only" : null,
        TitleClass);

    private string TrackClasses() => Tw.Merge(
        "bg-border pointer-events-none absolute w-px rounded-full " +
        "top-[var(--bz-toc-links-top,0px)] h-[var(--bz-toc-links-h,0px)]",
        RailInset);

    private string ProgressClasses() => Tw.Merge(
        "bg-primary/40 pointer-events-none absolute w-px origin-top rounded-full " +
        "top-[var(--bz-toc-links-top,0px)] h-[var(--bz-toc-links-h,0px)] scale-y-[var(--bz-toc-progress,0)] " +
        "transition-transform duration-150 ease-out",
        RailInset);

    private string IndicatorClasses() => Tw.Merge(
        "bg-primary pointer-events-none absolute top-0 w-0.5 rounded-full " +
        "h-[var(--bz-toc-indicator-h,0px)] translate-y-[var(--bz-toc-indicator-y,0px)] " +
        "transition-[translate,height] duration-300 ease-out",
        RailInset);

    private const string MarkClasses =
        "bg-current h-[var(--bz-toc-mark-h,1px)] w-[calc(var(--bz-toc-mark-w,1rem)+var(--bz-toc-wave,0rem))] shrink-0 rounded-full " +
        "transition-[width,height] duration-300 ease-out";

    private const string LabelClasses =
        "overflow-hidden whitespace-nowrap opacity-0 leading-[0] " +
        "transition-[opacity,line-height] duration-200 ease-out " +
        "group-hover/toc:opacity-100 group-hover/toc:leading-5 " +
        "group-has-focus-visible/toc:opacity-100 group-has-focus-visible/toc:leading-5 " +
        "delay-[calc(var(--bz-toc-index,0)*25ms)]";

    private string PeekClasses() => Tw.Merge(
        "bz-toc-peek bg-popover text-popover-foreground pointer-events-none absolute top-1/2 z-20 " +
        "w-max max-w-64 -translate-y-1/2 rounded-md border px-2.5 py-1.5 text-xs leading-snug shadow-md " +
        "opacity-0 scale-95 origin-[var(--bz-toc-peek-origin)] transition-[opacity,scale] duration-150 ease-out " +
        "group-hover/toc-item:opacity-100 group-hover/toc-item:scale-100 " +
        "group-focus-visible/toc-item:opacity-100 group-focus-visible/toc-item:scale-100",
        OpensInward
            ? "end-full me-2 [--bz-toc-peek-origin:right_center]"
            : "start-full ms-2 [--bz-toc-peek-origin:left_center]");

    private string LinkClasses(TocHeading heading) => Variant switch
    {
        TocVariant.Marks => Tw.Merge(
            LinkFocus,
            "bz-toc-link text-muted-foreground/70 hover:text-foreground data-active:text-foreground " +
            "grid grid-cols-[auto_0fr] items-center gap-0 py-0.5 " +
            "transition-[grid-template-columns,column-gap,padding,color] duration-300 ease-out " +
            "delay-[calc(var(--bz-toc-index,0)*25ms)] " +
            "group-hover/toc:grid-cols-[auto_1fr] group-hover/toc:gap-2 group-hover/toc:py-1 " +
            "group-has-focus-visible/toc:grid-cols-[auto_1fr] group-has-focus-visible/toc:gap-2 group-has-focus-visible/toc:py-1 " +
            "data-active:[--bz-toc-mark-h:2px]",
            heading.Level switch
            {
                <= 2 => "[--bz-toc-mark-w:var(--bz-toc-mark-base,1.5rem)] data-active:[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.5rem)_+_0.5rem)]",
                3 => "[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.5rem)*0.667)] data-active:[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.5rem)*0.667_+_0.5rem)]",
                _ => "[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.5rem)*0.5)] data-active:[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.5rem)*0.5_+_0.5rem)]",
            },
            LinkClass),

        TocVariant.Peek => Tw.Merge(
            LinkFocus,
            "bz-toc-link group/toc-item text-muted-foreground/50 hover:text-foreground data-active:text-foreground " +
            "relative flex items-center transition-colors duration-200 " +
            "data-active:[--bz-toc-mark-h:2px]",
            Wave ? "py-0.5" : "py-1",
            (Wave, heading.Level) switch
            {
                (false, <= 2) => "[--bz-toc-mark-w:var(--bz-toc-mark-base,1.25rem)] data-active:[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.25rem)_+_0.5rem)]",
                (false, 3) => "[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.25rem)*0.7)] data-active:[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.25rem)*0.7_+_0.5rem)]",
                (false, _) => "[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.25rem)*0.5)] data-active:[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1.25rem)*0.5_+_0.5rem)]",
                (true, <= 2) => "[--bz-toc-mark-w:var(--bz-toc-mark-base,1rem)] data-active:[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1rem)_+_0.25rem)]",
                (true, 3) => "[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1rem)*0.75)] data-active:[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1rem)*0.75_+_0.25rem)]",
                (true, _) => "[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1rem)*0.5)] data-active:[--bz-toc-mark-w:calc(var(--bz-toc-mark-base,1rem)*0.5_+_0.25rem)]",
            },
            LinkClass),

        TocVariant.Rail or TocVariant.Progress => Tw.Merge(
            LinkFocus,
            "bz-toc-link text-muted-foreground hover:text-foreground data-active:text-foreground " +
            "block py-1 transition-colors data-active:font-medium",
            heading.Level switch { <= 2 => "ps-4", 3 => "ps-7", _ => "ps-10" },
            LinkClass),

        _ => Tw.Merge(
            LinkFocus,
            "bz-toc-link text-muted-foreground hover:text-foreground data-active:text-foreground " +
            "block py-1 transition-colors data-active:font-medium",
            heading.Level switch { <= 2 => null, 3 => "ps-4", _ => "ps-8" },
            LinkClass),
    };
}
