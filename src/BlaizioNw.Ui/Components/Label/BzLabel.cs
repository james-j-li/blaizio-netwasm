using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A caption for a form control: a native <c>&lt;label&gt;</c>, associated through
/// <see cref="For"/> (the control's id), or your own element through <see cref="RenderAs"/>.
/// </summary>
public sealed class BzLabel : Component
{
    /// <summary>The id of the labelled control (<c>for</c>). Ignored with <see cref="RenderAs"/>.</summary>
    public string? For { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-label flex items-center select-none " +
        "group-data-[disabled=true]:pointer-events-none peer-disabled:cursor-not-allowed";

    protected override Node Build() =>
        SimplePart.Render("label", "label", BaseClasses, Attributes, ChildContent, RenderAs,
            RenderAs is null && For is not null ? Attr("for", For) : Spread());
}
