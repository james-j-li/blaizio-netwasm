using NetWasm.UI;
using NetWasm.UI.Reactive;

namespace BlaizioNw;

/// <summary>Reading direction.</summary>
public enum Direction
{
    Ltr,
    Rtl,
}

/// <summary>
/// The reading direction for a subtree: the port of <c>BaseDirectionProvider</c>. Components read
/// it to swap arrow keys and sides; a surface that portals to the body stamps it on itself, since it
/// leaves the subtree's DOM ancestry.
/// </summary>
public sealed class BaseDirectionProvider : Component
{
    internal static readonly Context<Direction?> Context = new("BlaizioNw.Direction", null);

    public Direction Dir { get; set; } = Direction.Ltr;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        Html.Provide(Context, Dir);
        return Html.Div(
            Html.Attr("dir", Dir.ToAttribute()),
            Html.Style("display:contents"),
            Html.Splat(Attributes),
            ChildContent is null ? Html.Spread() : ChildContent);
    }

    /// <summary>The direction provided above, or <see langword="null"/>. Call while building.</summary>
    public static Direction? Current => Html.Use(Context);
}

public static class DirectionExtensions
{
    public static string ToAttribute(this Direction dir) => dir == Direction.Rtl ? "rtl" : "ltr";
}
