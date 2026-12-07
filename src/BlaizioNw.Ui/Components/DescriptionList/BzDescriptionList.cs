// Not in upstream Blaizio: the key / value list of a detail page (a deployment's commit and
// region, an invoice's customer and total), as a <dl> with the terms quiet and the values aligned.
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A list of term / value pairs (<c>&lt;dl&gt;</c>) of <see cref="BzDescriptionItem"/>s, in one
/// column or, from the <c>sm</c> breakpoint, in <see cref="Columns"/> columns.
/// </summary>
public sealed class BzDescriptionList : Component
{
    public int Columns { get; set; } = 1;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => El("dl",
        Attr("data-slot", "description-list"),
        Primitive.Splat(Attributes, "bz-description-list m-0 grid gap-x-8 text-sm" + Columns switch
        {
            2 => " sm:grid-cols-2",
            3 => " sm:grid-cols-3",
            _ => "",
        }),
        ChildContent is null ? Spread() : ChildContent);
}

/// <summary>One pair: <see cref="Term"/> above or beside its value (<see cref="ChildContent"/>), with a hairline between pairs.</summary>
public sealed class BzDescriptionItem : Component
{
    public string Term { get; set; } = "";

    public Slot? ChildContent { get; set; }

    protected override Node Build() => Div(
        Attr("data-slot", "description-item"),
        Primitive.Splat(Attributes, "flex flex-col gap-1 border-t border-border/60 py-3 sm:flex-row sm:items-baseline sm:gap-4"),
        El("dt", Class("shrink-0 text-muted-foreground sm:w-36"), Term),
        El("dd", Class("m-0 min-w-0 text-foreground"), ChildContent is null ? Spread() : ChildContent));
}
