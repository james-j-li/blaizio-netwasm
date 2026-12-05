using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Styled separator: <see cref="BaseSeparator"/> sized by its <c>data-orientation</c>.</summary>
public sealed class BzSeparator : Component
{
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public bool Decorative { get; set; } = true;

    internal const string BaseClasses =
        "shrink-0 bg-border data-horizontal:h-px data-horizontal:w-full data-vertical:w-px data-vertical:self-stretch";

    protected override Node Build() => new BaseSeparator
    {
        Orientation = Orientation,
        Decorative = Decorative,
        Attributes = [Class(BaseClasses), Splat(Attributes)],
    }.Render();
}
