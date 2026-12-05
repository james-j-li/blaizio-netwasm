using NetWasm.UI;

namespace BlaizioNw.Ui;

public enum AlertVariant { Default, Accent, Destructive, Success, Warning, Info }

/// <summary>
/// A callout for an important message (<c>role="alert"</c>). Compose with
/// <see cref="BzAlertTitle"/>, <see cref="BzAlertDescription"/> and optionally a leading icon and
/// <see cref="BzAlertAction"/>; the style sheet lays them out.
/// </summary>
public sealed class BzAlert : Component
{
    public AlertVariant Variant { get; set; } = AlertVariant.Default;

    public Slot? ChildContent { get; set; }

    internal static string VariantClasses(AlertVariant variant) => variant switch
    {
        AlertVariant.Accent => "bz-alert-variant-accent",
        AlertVariant.Destructive => "bz-alert-variant-destructive",
        AlertVariant.Success => "bz-alert-variant-success",
        AlertVariant.Warning => "bz-alert-variant-warning",
        AlertVariant.Info => "bz-alert-variant-info",
        _ => "bz-alert-variant-default",
    };

    protected override Node Build() =>
        SimplePart.Render("div", "alert", Tw.Merge("bz-alert group/alert relative w-full", VariantClasses(Variant)), Attributes, ChildContent, null, Html.Attr("role", "alert"));
}

/// <summary>The alert's title line.</summary>
public sealed class BzAlertTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "alert-title", "bz-alert-title [&>a]:underline [&>a]:underline-offset-3 [&>a]:hover:text-foreground", Attributes, ChildContent);
}

/// <summary>The alert's body text.</summary>
public sealed class BzAlertDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "alert-description", "bz-alert-description [&>a]:underline [&>a]:underline-offset-3 [&>a]:hover:text-foreground", Attributes, ChildContent);
}

/// <summary>An action (a small button), pinned top-right by the style sheet.</summary>
public sealed class BzAlertAction : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "alert-action", "bz-alert-action", Attributes, ChildContent);
}
