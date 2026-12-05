using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum BadgeVariant { Default, Secondary, Accent, Destructive, Success, Warning, Info, Outline, Ghost, Link }

/// <summary>A small status or label pill: a <c>&lt;span&gt;</c>, or your own element (a link) through <see cref="RenderAs"/>.</summary>
public sealed class BzBadge : Component
{
    public BadgeVariant Variant { get; set; } = BadgeVariant.Default;

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-badge group/badge inline-flex w-fit shrink-0 items-center justify-center overflow-hidden " +
        "whitespace-nowrap outline-none focus-visible:border-ring focus-visible:ring-2 focus-visible:ring-ring/50 " +
        "aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 " +
        "[&>svg]:pointer-events-none";

    internal static string VariantClasses(BadgeVariant variant) => variant switch
    {
        BadgeVariant.Secondary => "bz-badge-variant-secondary",
        BadgeVariant.Accent => "bz-badge-variant-accent",
        BadgeVariant.Destructive => "bz-badge-variant-destructive",
        BadgeVariant.Success => "bz-badge-variant-success",
        BadgeVariant.Warning => "bz-badge-variant-warning",
        BadgeVariant.Info => "bz-badge-variant-info",
        BadgeVariant.Outline => "bz-badge-variant-outline",
        BadgeVariant.Ghost => "bz-badge-variant-ghost",
        BadgeVariant.Link => "bz-badge-variant-link",
        _ => "bz-badge-variant-default",
    };

    protected override Node Build() =>
        SimplePart.Render("span", "badge", Tw.Merge(BaseClasses, VariantClasses(Variant)), Attributes, ChildContent, RenderAs,
            Attr("data-variant", BzButton.Kebab(Variant)));
}
