using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary><see cref="BaseAspectRatio"/> plus the <c>data-slot</c> marker; no look of its own.</summary>
public sealed class BzAspectRatio : Component
{
    public double Ratio { get; set; } = 1;

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseAspectRatio
    {
        Ratio = Ratio,
        ChildContent = ChildContent,
        Attributes = [Attr("data-slot", "aspect-ratio"), Splat(Attributes)],
    }.Render();
}
