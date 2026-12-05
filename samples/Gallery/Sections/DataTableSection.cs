using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class DataTableSection
{
    public const string Title = "DataTable";

    private sealed record Payment(string Id, string Email, string Status, decimal Amount);

    private static readonly string[] Statuses = ["Success", "Processing", "Failed", "Pending"];

    private static readonly Payment[] Payments = Enumerable.Range(1, 23)
        .Select(i => new Payment(
            "PAY-" + i.ToString("000"),
            new[] { "ken", "abe", "monserrat", "silas", "carmella", "jason", "lina" }[i % 7] + i + "@example.com",
            Statuses[i % Statuses.Length],
            Math.Round(37.5m * i % 900 + 12.25m, 2)))
        .ToArray();

    private static readonly Payment[] Many = Enumerable.Range(1, 2000)
        .Select(i => new Payment("ROW-" + i.ToString("0000"), "user" + i + "@example.com", Statuses[i % Statuses.Length], i * 1.5m))
        .ToArray();

    public static Node Build()
    {
        var lastClick = new Signal<string>("none");
        return Div(Style("display:grid;gap:2rem"),
            new BzDataTable<Payment>
            {
                Attributes = [Id("dt-payments")],
                Items = Payments,
                Searchable = true,
                SearchPlaceholder = "Filter emails...",
                SearchColumn = "Email",
                ColumnToggle = true,
                Selectable = true,
                PageSize = 5,
                OnRowClick = p => lastClick.Value = p.Id,
                ChildColumns =
                [
                    new BzPropertyColumn<Payment, string> { Title = "Id", Property = p => p.Id, Sortable = true },
                    new BzTemplateColumn<Payment>
                    {
                        Title = "Status",
                        SortBy = p => p.Status,
                        Sortable = true,
                        ChildContent = new Slot<Payment>(p => new BzBadge
                        {
                            Variant = p.Status == "Failed" ? BadgeVariant.Destructive : BadgeVariant.Secondary,
                            ChildContent = new Slot(() => p.Status),
                        }),
                    },
                    new BzPropertyColumn<Payment, string> { Title = "Email", Property = p => p.Email, Sortable = true },
                    new BzPropertyColumn<Payment, decimal> { Title = "Amount", Property = p => p.Amount, Format = "$0.00", Sortable = true, Align = "end" },
                ],
            },
            P(Attr("id", "dt-last-click"), "Last row clicked: ", Text(() => lastClick.Value)),
            new BzDataTable<Payment>
            {
                Attributes = [Id("dt-virtual")],
                Items = Many,
                Virtualize = true,
                ItemSize = 40,
                MaxHeight = "320px",
                StickyHeader = true,
                ContainerAriaLabel = "Two thousand rows",
                Columns =
                [
                    new DataTableColumn<Payment> { Title = "Row", Cell = new Slot<Payment>(p => p.Id), SortBy = p => p.Id },
                    new DataTableColumn<Payment> { Title = "Email", Cell = new Slot<Payment>(p => p.Email), Text = p => p.Email },
                    new DataTableColumn<Payment> { Title = "Amount", Cell = new Slot<Payment>(p => p.Amount.ToString("N2")), SortBy = p => p.Amount, Align = "end" },
                ],
            });
    }
}
