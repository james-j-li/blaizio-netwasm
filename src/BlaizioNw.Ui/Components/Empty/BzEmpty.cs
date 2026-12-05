using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum EmptyMediaVariant { Default, Icon }

/// <summary>
/// A centred placeholder for a state with nothing to show (no results, first run). Compose with
/// <see cref="BzEmptyHeader"/> (media, title, description) and <see cref="BzEmptyContent"/> (actions).
/// </summary>
public sealed class BzEmpty : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "empty", "bz-empty group/empty flex w-full min-w-0 flex-1 flex-col items-center justify-center text-balance text-center", Attributes, ChildContent);
}

/// <summary>Groups the media, title and description.</summary>
public sealed class BzEmptyHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "empty-header", "bz-empty-header flex max-w-sm min-w-0 flex-col items-center text-center", Attributes, ChildContent);
}

/// <summary>An icon or illustration above the title; <see cref="EmptyMediaVariant.Icon"/> puts a lone icon in a muted tile.</summary>
public sealed class BzEmptyMedia : Component
{
    public EmptyMediaVariant Variant { get; set; } = EmptyMediaVariant.Default;

    public Slot? ChildContent { get; set; }

    internal static string VariantClasses(EmptyMediaVariant variant) => variant switch
    {
        EmptyMediaVariant.Icon => "bz-empty-media-variant-icon",
        _ => "bz-empty-media-variant-default",
    };

    protected override Node Build() =>
        SimplePart.Render("div", "empty-media",
            Tw.Merge("bz-empty-media flex shrink-0 items-center justify-center [&_svg]:pointer-events-none [&_svg]:shrink-0", VariantClasses(Variant)),
            Attributes, ChildContent, null, Attr("data-variant", BzButton.Kebab(Variant)));
}

/// <summary>States what is missing.</summary>
public sealed class BzEmptyTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "empty-title", "bz-empty-title", Attributes, ChildContent);
}

/// <summary>Why it is empty, or what to do next.</summary>
public sealed class BzEmptyDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "empty-description", "bz-empty-description [&>a]:underline [&>a]:underline-offset-4 [&>a:hover]:text-foreground", Attributes, ChildContent);
}

/// <summary>The actions below the header.</summary>
public sealed class BzEmptyContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "empty-content", "bz-empty-content flex w-full max-w-sm min-w-0 flex-col items-center text-balance", Attributes, ChildContent);
}
