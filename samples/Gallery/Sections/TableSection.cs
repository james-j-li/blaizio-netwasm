using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class TableSection
{
    public const string Title = "Table";

    private static readonly (string Invoice, string Status, string Amount)[] Rows =
    [
        ("INV001", "Paid", "$250.00"),
        ("INV002", "Pending", "$150.00"),
        ("INV003", "Unpaid", "$350.00"),
    ];

    public static Node Build()
    {
        var selected = new Signal<string?>("INV002");
        return new BzTable
        {
            ContainerFocusable = true,
            ContainerAriaLabel = "Invoices",
            ChildContent = new Slot(() => new Content[]
            {
                new BzTableCaption { ChildContent = new Slot(() => "A list of your recent invoices.") },
                new BzTableHeader
                {
                    ChildContent = new Slot(() => new BzTableRow
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzTableHead { ChildContent = new Slot(() => "Invoice") },
                            new BzTableHead { ChildContent = new Slot(() => "Status") },
                            new BzTableHead { Attributes = [Style("text-align:right")], ChildContent = new Slot(() => "Amount") },
                        }),
                    }),
                },
                new BzTableBody
                {
                    ChildContent = new Slot(() => Each(() => Rows, r => r.Invoice, r => new BzTableRow
                    {
                        Active = new Prop<bool>(() => selected.Value == r.Invoice),
                        Attributes = [OnClick(() => selected.Value = r.Invoice)],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzTableCell { ChildContent = new Slot(() => r.Invoice) },
                            new BzTableCell { ChildContent = new Slot(() => r.Status) },
                            new BzTableCell { Attributes = [Style("text-align:right")], ChildContent = new Slot(() => r.Amount) },
                        }),
                    }.Render())),
                },
                new BzTableFooter
                {
                    ChildContent = new Slot(() => new BzTableRow
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzTableCell { Attributes = [Attr("colspan", "2")], ChildContent = new Slot(() => "Total") },
                            new BzTableCell { Attributes = [Style("text-align:right")], ChildContent = new Slot(() => "$750.00") },
                        }),
                    }),
                },
            }),
        }.Render();
    }
}
