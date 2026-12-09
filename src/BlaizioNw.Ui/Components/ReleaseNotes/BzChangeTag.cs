// New here (not in upstream Blaizio).
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>A small label for a kind of change ("Added", "Fixed"...), coloured by kind.</summary>
public sealed class BzChangeTag : Component
{
    public ChangeKind Kind { get; set; }

    /// <summary>The text shown; defaults to the kind's name.</summary>
    public string? Label { get; set; }

    internal static BadgeVariant VariantOf(ChangeKind kind) => kind switch
    {
        ChangeKind.Added => BadgeVariant.Success,
        ChangeKind.Changed => BadgeVariant.Info,
        ChangeKind.Fixed => BadgeVariant.Accent,
        ChangeKind.Removed => BadgeVariant.Destructive,
        ChangeKind.Deprecated => BadgeVariant.Warning,
        ChangeKind.Security => BadgeVariant.Destructive,
        _ => BadgeVariant.Secondary,
    };

    protected override Node Build()
    {
        var label = Label ?? Kind.ToString();
        return new BzBadge
        {
            Variant = VariantOf(Kind),
            Attributes = [Attr("data-slot", "change-tag"), Attr("data-kind", Kind.ToString().ToLowerInvariant()), Splat(Attributes)],
            ChildContent = new Slot(() => label),
        }.Render();
    }
}
