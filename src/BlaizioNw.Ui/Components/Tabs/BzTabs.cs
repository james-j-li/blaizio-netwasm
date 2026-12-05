using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Visual style of a <see cref="BzTabsList"/>.</summary>
public enum TabsListVariant
{
    /// <summary>Filled pill strip: the active tab gets a raised surface.</summary>
    Default,

    /// <summary>Transparent strip: the active tab gets an underline.</summary>
    Line,
}

/// <summary>Styled tabs root: horizontal tabs stack list over content, vertical ones sit side by side.</summary>
public sealed class BzTabs : Component
{
    public Signal<string?>? Value { get; set; }

    public string? DefaultValue { get; set; }

    public Action<string?>? OnValueChange { get; set; }

    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public TabsActivationMode ActivationMode { get; set; } = TabsActivationMode.Manual;

    public bool PanelFocusable { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseTabs
    {
        Value = Value,
        DefaultValue = DefaultValue,
        OnValueChange = OnValueChange,
        Orientation = Orientation,
        ActivationMode = ActivationMode,
        PanelFocusable = PanelFocusable,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "tabs"), Class("bz-tabs group/tabs flex data-horizontal:flex-col"), Splat(Attributes)],
    }.Render();
}

/// <summary>Styled tab strip: a filled pill strip (Default) or a transparent one with underlines (Line).</summary>
public sealed class BzTabsList : Component
{
    public TabsListVariant Variant { get; set; } = TabsListVariant.Default;

    public bool Loop { get; set; } = true;

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public Slot? ChildContent { get; set; }

    private const string BaseClasses =
        "bz-tabs-list group/tabs-list inline-flex w-fit items-center justify-center text-muted-foreground " +
        "group-data-vertical/tabs:h-fit group-data-vertical/tabs:flex-col";

    private static string VariantClasses(TabsListVariant variant) => variant switch
    {
        TabsListVariant.Line => "bz-tabs-list-variant-line gap-1 bg-transparent",
        _ => "bz-tabs-list-variant-default bg-muted",
    };

    protected override Node Build() => new BaseTabsList
    {
        Loop = Loop,
        AriaLabel = AriaLabel,
        AriaLabelledBy = AriaLabelledBy,
        ChildContent = ChildContent,
        Attributes =
        [
            Attr("data-slot", "tabs-list"),
            Attr("data-variant", Variant == TabsListVariant.Line ? "line" : "default"),
            Class(Tw.Merge(BaseClasses, VariantClasses(Variant))),
            Splat(Attributes),
        ],
    }.Render();
}

/// <summary>Styled tab: the active look keys off <c>data-state="active"</c>; the after element is the Line variant's underline.</summary>
public sealed class BzTabsTrigger : Component
{
    public string Value { get; set; } = "";

    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    private const string BaseClasses =
        "bz-tabs-trigger relative inline-flex h-[calc(100%-1px)] flex-1 items-center justify-center " +
        "whitespace-nowrap text-foreground/70 outline-none transition-all group-data-vertical/tabs:w-full " +
        "group-data-vertical/tabs:justify-start hover:text-foreground focus-visible:border-ring " +
        "focus-visible:ring-2 focus-visible:ring-ring/50 dark:focus-visible:border-ring " +
        "dark:data-active:focus-visible:border-ring " +
        "disabled:pointer-events-none disabled:opacity-50 dark:text-muted-foreground dark:hover:text-foreground " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0 " +
        "group-data-[variant=line]/tabs-list:bg-transparent group-data-[variant=line]/tabs-list:data-active:bg-transparent " +
        "dark:group-data-[variant=line]/tabs-list:data-active:border-transparent dark:group-data-[variant=line]/tabs-list:data-active:bg-transparent " +
        "data-active:bg-background data-active:text-foreground dark:data-active:border-input " +
        "dark:data-active:bg-input/30 dark:data-active:text-foreground " +
        "after:absolute after:bg-foreground after:opacity-0 after:transition-opacity " +
        "group-data-horizontal/tabs:after:inset-x-0 group-data-horizontal/tabs:after:bottom-[-5px] " +
        "group-data-horizontal/tabs:after:h-0.5 group-data-vertical/tabs:after:inset-y-0 " +
        "group-data-vertical/tabs:after:-end-1 group-data-vertical/tabs:after:w-0.5 " +
        "group-data-[variant=line]/tabs-list:data-active:after:opacity-100";

    protected override Node Build() => new BaseTabsTrigger
    {
        Value = Value,
        Disabled = Disabled,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "tabs-trigger"), Class(BaseClasses), Splat(Attributes)],
    }.Render();
}

/// <summary>Styled tab panel, rendered only while its tab is selected.</summary>
public sealed class BzTabsContent : Component
{
    public string Value { get; set; } = "";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseTabsContent
    {
        Value = Value,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "tabs-content"), Class("bz-tabs-content flex-1 outline-none"), Splat(Attributes)],
    }.Render();
}
