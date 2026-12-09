using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>The ERP example's shared page parts: headers with their explanation, panels with captions, table cells.</summary>
internal static class ErpUi
{
    /// <summary>A page's title and a few sentences on what it shows and how to read it.</summary>
    public static Node Header(string title, string text, Slot? actions = null, Slot? tabs = null) => new BzPageHeader
    {
        Title = title,
        Description = text,
        Actions = actions,
        Tabs = tabs,
    }.Render();

    /// <summary>A card with a title, a short description, the body and a caption under it saying how to read it.</summary>
    public static Node Panel(string id, string title, string? description, Content body, string? caption = null, string classes = "") =>
        El("section", Id(id), Class("flex min-w-0 flex-col gap-4 rounded-xl border border-border/70 bg-card p-4 " + classes),
            Div(Class("flex flex-col gap-0.5"),
                H2(Class("m-0 text-sm font-semibold"), title),
                description is null ? Spread() : P(Class("m-0 text-xs text-muted-foreground"), description)),
            Div(Class("min-w-0"), body),
            caption is null ? Spread() : Caption(caption));

    public static Node Caption(string text) => P(Attr("data-erp", "caption"), Class("m-0 text-xs leading-relaxed text-muted-foreground"), text);

    /// <summary>A heading and a paragraph between sections of a long page.</summary>
    public static Node Intro(string title, string text) =>
        Div(Class("flex max-w-3xl flex-col gap-1"),
            H2(Class("m-0 text-base font-semibold"), title),
            P(Class("m-0 text-sm text-muted-foreground"), text));

    public static Content Head(string label, string? classes = null) =>
        new BzTableHead { Attributes = classes is null ? [] : [Class(classes)], ChildContent = new Slot(() => label) };

    public static Content Cell(Content body, string? classes = null) =>
        new BzTableCell { Attributes = classes is null ? [] : [Class(classes)], ChildContent = new Slot(() => body) };

    public static Content Num(string text, string? extra = null) =>
        Cell(text, "text-end tabular-nums whitespace-nowrap" + (extra is null ? "" : " " + extra));

    /// <summary>A table with a header row and body rows, in a box that scrolls sideways by itself on a phone.</summary>
    public static Node Table(string label, Content[] heads, IEnumerable<Content> rows, string? id = null) =>
        Div(id is null ? Spread() : (Content)Id(id), Class("min-w-0 overflow-hidden rounded-xl border border-border/70 bg-card"),
            new BzTable
            {
                ContainerAriaLabel = label,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzTableHeader { ChildContent = new Slot(() => new BzTableRow { ChildContent = new Slot(() => heads) }) },
                    new BzTableBody { ChildContent = new Slot(() => rows.ToArray()) },
                }),
            });

    public static Content Row(Content[] cells, string? classes = null) => new BzTableRow
    {
        Attributes = classes is null ? [] : [Class(classes)],
        ChildContent = new Slot(() => cells),
    };

    /// <summary>A variance as a badge: green when it helps the result, red when it hurts, grey when small.</summary>
    public static Node Variance(double fraction, bool good)
    {
        var text = (fraction >= 0 ? "+" : "") + ErpData.Pct(fraction);
        var variant = Math.Abs(fraction) < 0.01 ? BadgeVariant.Secondary : good ? BadgeVariant.Success : BadgeVariant.Destructive;
        return new BzBadge { Variant = variant, Attributes = [Attr("data-erp", "variance"), Class("tabular-nums")], ChildContent = new Slot(() => text) }.Render();
    }

    public static Node Status(string status) => new BzStatus
    {
        Soft = true,
        Label = status,
        Tone = status switch
        {
            "Paid" => StatusTone.Success,
            "Open" => StatusTone.Info,
            "Overdue" => StatusTone.Danger,
            "Draft" => StatusTone.Neutral,
            "Credited" => StatusTone.Warning,
            _ => StatusTone.Neutral,
        },
    }.Render();

    /// <summary>A pressed or not pressed chip that is a 44 px target on a touch screen.</summary>
    public static Node Chip(string id, string label, Func<bool> on, Action toggle) =>
        new BzButton
        {
            Size = ButtonSize.Sm,
            Variant = ButtonVariant.Outline,
            Attributes =
            [
                Id(id),
                Attr("data-erp", "chip"),
                Class(() => on() ? "rounded-full border-primary bg-primary/10 text-primary pointer-coarse:h-11 pointer-coarse:px-4" : "rounded-full text-muted-foreground pointer-coarse:h-11 pointer-coarse:px-4"),
                Attr("aria-pressed", () => on() ? "true" : "false"),
            ],
            OnClick = toggle,
            ChildContent = new Slot(() => label),
        }.Render();

    /// <summary>Rebuilds its content each time <paramref name="read"/> gives a different value.</summary>
    public static Node Live<T>(Func<T> read, Func<T, Node> render)
        where T : notnull =>
        Div(Class("contents"), Each(() => new[] { read() }, x => x, render));
}
