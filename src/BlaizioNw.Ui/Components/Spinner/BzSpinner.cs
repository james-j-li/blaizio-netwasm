using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The one loading indicator: a spinning <see cref="BzGlyphs.Loader2"/>, announced as a status
/// ("Loading" by default). Size it with a <c>size-*</c> class; it inherits the text colour.
/// </summary>
public sealed class BzSpinner : Component
{
    public Icon Icon { get; set; } = BzGlyphs.Loader2;

    public string Label { get; set; } = "Loading";

    protected override Node Build() => Render(Icon, Label, Attributes);

    internal const string BaseClasses = "bz-spinner size-4 animate-spin";

    /// <summary>The spinner as an element, for a component that shows it inside a <c>When</c>.</summary>
    public static Node Render(Icon icon, string label, Content[] attributes) =>
        new BzIcon
        {
            Icon = icon,
            Attributes =
            [
                Attr("data-slot", "spinner"),
                Attr("role", "status"),
                Attr("aria-label", label),
                Class(BaseClasses),
                Splat(attributes),
            ],
        }.Render();
}
