using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

// Only the presentational table is here. BzDataTable (sorting, filtering, selection, editing,
// virtualization: about 5,000 lines with its columns, editors and Base virtualizer) is not ported.

/// <summary>
/// A <c>&lt;table&gt;</c> inside a scroll container. Compose with the header, body, footer, row,
/// head, cell and caption parts; the style sheet supplies density and borders. The component's
/// attributes go on the table; the container has its own.
/// </summary>
public sealed class BzTable : Component
{
    public string? ContainerClass { get; set; }

    public string? ContainerStyle { get; set; }

    public string? ContainerId { get; set; }

    /// <summary>Makes the scroll container a focusable, labelled region, so keyboard users can scroll it.</summary>
    public bool ContainerFocusable { get; set; }

    public string ContainerAriaLabel { get; set; } = "Table";

    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        Div(
            Attr("data-slot", "table-container"),
            string.IsNullOrEmpty(ContainerId) ? Spread() : Attr("id", ContainerId!),
            ContainerFocusable ? Spread(Attr("tabindex", "0"), Attr("role", "region"), Attr("aria-label", ContainerAriaLabel)) : Spread(),
            Class(Tw.Merge("bz-table-container", ContainerClass)),
            ContainerStyle is null ? Spread() : Style(ContainerStyle),
            SimplePart.Render("table", "table", "bz-table", Attributes, ChildContent, null, Attr("role", "table")));
}

/// <summary>The column-header group (<c>&lt;thead&gt;</c>).</summary>
public sealed class BzTableHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SimplePart.Render("thead", "table-header", "bz-table-header", Attributes, ChildContent);
}

/// <summary>The data rows (<c>&lt;tbody&gt;</c>).</summary>
public sealed class BzTableBody : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SimplePart.Render("tbody", "table-body", "bz-table-body", Attributes, ChildContent);
}

/// <summary>Totals and summaries (<c>&lt;tfoot&gt;</c>).</summary>
public sealed class BzTableFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SimplePart.Render("tfoot", "table-footer", "bz-table-footer", Attributes, ChildContent);
}

/// <summary>A row; <see cref="Active"/> marks it selected (<c>data-state="selected"</c>).</summary>
public sealed class BzTableRow : Component
{
    public Prop<bool> Active { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var active = Active;
        return SimplePart.Render("tr", "table-row", "bz-table-row", Attributes, ChildContent, null,
            Attr("data-state", () => active.Value ? "selected" : null));
    }
}

/// <summary>A column header (<c>&lt;th scope="col"&gt;</c>).</summary>
public sealed class BzTableHead : Component
{
    public string Scope { get; set; } = "col";

    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("th", "table-head", "bz-table-head group/table-head", Attributes, ChildContent, null, Attr("scope", Scope));
}

/// <summary>A data cell (<c>&lt;td&gt;</c>).</summary>
public sealed class BzTableCell : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SimplePart.Render("td", "table-cell", "bz-table-cell", Attributes, ChildContent);
}

/// <summary>The table's caption (<c>&lt;caption&gt;</c>).</summary>
public sealed class BzTableCaption : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => SimplePart.Render("caption", "table-caption", "bz-table-caption", Attributes, ChildContent);
}
