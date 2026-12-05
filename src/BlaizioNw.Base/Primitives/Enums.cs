namespace BlaizioNw;

// Upstream's Blaizio.Base/Primitives/Enums.cs, minus Direction (Direction.cs) and Side/Align
// (Surfaces.cs), which the bridge already defines.

/// <summary>
/// Orientation of a composite widget. Surfaced as <c>data-orientation</c> and, where semantically
/// required, <c>aria-orientation</c>.
/// </summary>
public enum Orientation
{
    /// <summary>Laid out along the horizontal axis (the default).</summary>
    Horizontal,

    /// <summary>Laid out along the vertical axis.</summary>
    Vertical,
}

/// <summary>
/// Tri-state of a checkbox (<c>boolean | 'indeterminate'</c>): the <see cref="Indeterminate"/>
/// middle state is surfaced as <c>aria-checked="mixed"</c> and <c>data-state="indeterminate"</c>.
/// </summary>
public enum CheckedState
{
    /// <summary>Not checked (the default).</summary>
    Unchecked,

    /// <summary>Checked.</summary>
    Checked,

    /// <summary>Neither fully checked nor unchecked.</summary>
    Indeterminate,
}

/// <summary>How many items a composite widget lets the user have selected at once.</summary>
public enum SelectionMode
{
    /// <summary>Selection is disabled.</summary>
    None,

    /// <summary>At most one item at a time (the default).</summary>
    Single,

    /// <summary>Any number of items.</summary>
    Multiple,
}

/// <summary>Lower-cased string forms used in <c>data-*</c> / <c>aria-*</c> attributes.</summary>
public static class BzEnumExtensions
{
    public static string ToAttribute(this Orientation orientation) =>
        orientation == Orientation.Vertical ? "vertical" : "horizontal";

    /// <summary>The <c>data-state</c> string for a checkbox/indicator.</summary>
    public static string ToAttribute(this CheckedState state) => state switch
    {
        CheckedState.Checked => "checked",
        CheckedState.Indeterminate => "indeterminate",
        _ => "unchecked",
    };
}
