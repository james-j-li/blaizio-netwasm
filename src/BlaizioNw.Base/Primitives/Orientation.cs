namespace BlaizioNw;

/// <summary>The axis a component is laid out along (upstream <c>Primitives/Enums.cs</c>).</summary>
public enum Orientation
{
    Horizontal,
    Vertical,
}

public static class OrientationExtensions
{
    /// <summary>The <c>data-orientation</c> / <c>aria-orientation</c> value.</summary>
    public static string ToAttribute(this Orientation orientation) =>
        orientation == Orientation.Vertical ? "vertical" : "horizontal";
}
