namespace BlaizioNw;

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
/// Tri-state of a checkbox: <see cref="Indeterminate"/> is surfaced as <c>aria-checked="mixed"</c> and
/// <c>data-state="indeterminate"</c>, and resolves to checked on the next user toggle.
/// </summary>
public enum CheckedState
{
    Unchecked,
    Checked,
    Indeterminate,
}

/// <summary>
/// How many items a composite widget (accordion, toggle group...) lets the user have selected or
/// expanded at once. Widgets that require a selection treat <see cref="None"/> as <see cref="Single"/>.
/// </summary>
public enum SelectionMode
{
    None,
    Single,
    Multiple,
}

/// <summary>The attribute strings of the enums above, as upstream's <c>BzEnumExtensions</c>.</summary>
public static class EnumAttributeExtensions
{
    public static string ToAttribute(this Orientation orientation) =>
        orientation == Orientation.Vertical ? "vertical" : "horizontal";

    /// <summary>The <c>data-state</c> string for a checkbox and its indicator.</summary>
    public static string ToAttribute(this CheckedState state) => state switch
    {
        CheckedState.Checked => "checked",
        CheckedState.Indeterminate => "indeterminate",
        _ => "unchecked",
    };
}
