using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

/// <summary>
/// BzDataTable editing in its four modes: in place a cell at a time (spreadsheet keys, typing over,
/// paste), a row at a time with an edit-actions column, and a row in a dialog or a drawer form.
/// </summary>
internal static class DataTableEditSection
{
    public const string Title = "DataTable editing";

    private enum Category { Hardware, Software, Service }

    // A class with setters: the table writes each committed value straight into the row.
    private sealed class Product
    {
        public int Id { get; init; }
        public string Name { get; set; } = "";
        public Category Category { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public DateTime? Restock { get; set; }
        // The latest order time that still ships the same day.
        public TimeSpan Cutoff { get; set; }
        public bool Listed { get; set; }
    }

    private enum Role { Designer, Engineer, Manager, Support }

    private sealed class Member
    {
        public int Id { get; init; }
        public string Name { get; set; } = "";
        public Role Role { get; set; }
        public DateTime Start { get; set; }
        public int Hours { get; set; }
    }

    private enum Plan { Free, Team, Business }

    private sealed class Account
    {
        public int Id { get; init; }
        public string Company { get; set; } = "";
        public string Contact { get; set; } = "";
        public Plan Plan { get; set; }
        public int Seats { get; set; }
        public string Region { get; set; } = "Europe";
        public bool Active { get; set; }
        public string Notes { get; set; } = "";
    }

    private static readonly string[] Regions = ["Americas", "Europe", "Asia Pacific"];

    private static string? Required(string text) => string.IsNullOrWhiteSpace(text) ? "Enter a value." : null;

    public static Node Build()
    {
        var products = new List<Product>
        {
            new() { Id = 1, Name = "Mechanical keyboard", Category = Category.Hardware, Price = 129.00m, Stock = 42, Restock = new(2026, 12, 1), Cutoff = new(16, 0, 0), Listed = true },
            new() { Id = 2, Name = "Design license", Category = Category.Software, Price = 299.00m, Stock = 0, Cutoff = new(23, 30, 0), Listed = true },
            new() { Id = 3, Name = "Setup call", Category = Category.Service, Price = 75.00m, Stock = 12, Cutoff = new(12, 0, 0), Listed = false },
            new() { Id = 4, Name = "USB-C dock", Category = Category.Hardware, Price = 189.50m, Stock = 7, Restock = new(2026, 11, 20), Cutoff = new(15, 30, 0), Listed = true },
        };
        var members = new List<Member>
        {
            new() { Id = 1, Name = "Amara Okafor", Role = Role.Designer, Start = new(2023, 3, 6), Hours = 40 },
            new() { Id = 2, Name = "Lucas Ferreira", Role = Role.Engineer, Start = new(2022, 9, 12), Hours = 32 },
            new() { Id = 3, Name = "Mei Tanaka", Role = Role.Manager, Start = new(2024, 1, 15), Hours = 40 },
        };
        List<Account> Accounts() =>
        [
            new() { Id = 1, Company = "Northwind Studio", Contact = "Amara Okafor", Plan = Plan.Business, Seats = 48, Region = "Europe", Active = true },
            new() { Id = 2, Company = "Blue Harbor", Contact = "Lucas Ferreira", Plan = Plan.Team, Seats = 12, Region = "Americas", Active = true, Notes = "Asked about yearly billing." },
            new() { Id = 3, Company = "Kite & Co", Contact = "Mei Tanaka", Plan = Plan.Free, Seats = 3, Region = "Asia Pacific", Active = false },
        ];

        var editOnClick = new Signal<bool>(false);
        var cellStatus = new Signal<string>("Double-click a cell, or tap it twice, to edit it in place. Type over a cell to replace it, or paste a block copied from a spreadsheet.");
        var rowStatus = new Signal<string>("Press Edit on a row, change its fields, then Save or Cancel.");
        var dialogStatus = new Signal<string>("Double-click a row or press Enter to open it in a dialog.");
        var drawerStatus = new Signal<string>("Open a row in the drawer. Previous and Next save it and move on in the table's order.");

        BzColumnBase<Account>[] AccountColumns() =>
        [
            new BzPropertyColumn<Account, string> { Title = "Company", Property = a => a.Company, Setter = (a, v) => a.Company = v, Editable = true, Sortable = true, Validate = Required },
            new BzPropertyColumn<Account, string> { Title = "Contact", Property = a => a.Contact, Setter = (a, v) => a.Contact = v, Editable = true, Sortable = true },
            new BzPropertyColumn<Account, Plan> { Title = "Plan", Property = a => a.Plan, Setter = (a, v) => a.Plan = v, Editable = true, Sortable = true },
            new BzPropertyColumn<Account, int>
            {
                Title = "Seats", Property = a => a.Seats, Setter = (a, v) => a.Seats = v, Editable = true, Sortable = true, Align = "end",
                Validate = seats => seats is < 1 or > 500 ? "Seats must be from 1 to 500." : null,
            },
            new BzPropertyColumn<Account, string> { Title = "Region", Property = a => a.Region, Setter = (a, v) => a.Region = v, Editable = true, Options = Regions, Visible = false },
            new BzPropertyColumn<Account, bool> { Title = "Active", Property = a => a.Active, Setter = (a, v) => a.Active = v, Editable = true, Editor = DataTableEditor.Switch, Visible = false },
            new BzPropertyColumn<Account, string>
            {
                Title = "Notes", Property = a => a.Notes, Setter = (a, v) => a.Notes = v, Editable = true, Visible = false,
                // A column's own editor: a multi-line text box, labelled and marked by the table's attributes.
                EditorContent = new Slot<DataTableCellEditor<Account, string>>(context => new BzInputText
                {
                    DefaultValue = context.Value,
                    OnValueChange = v => context.Value = v,
                    Rows = 3,
                    Attributes = context.Attributes,
                }),
            },
        ];

        // minmax(0, 1fr): a grid column is as wide as its widest table by default, wider than a phone.
        return Div(Style("display:grid;grid-template-columns:minmax(0,1fr);gap:1rem"),
            H3(Class("text-sm font-medium"), "Cell"),
            Div(Class("flex items-center gap-2"),
                new BzSwitch { Checked = editOnClick, Attributes = [Id("dte-edit-on-click")] },
                new BzLabel { For = "dte-edit-on-click", ChildContent = new Slot(() => "Edit with a single click") }),
            new BzDataTable<Product>
            {
                Attributes = [Id("dte-cell")],
                Items = products,
                RowKey = p => p.Id,
                EditOnClick = new Prop<bool>(() => editOnClick.Value),
                ContainerAriaLabel = "Products",
                // One call per action: a committed cell, a flipped checkbox, a paste or a Delete.
                OnEdit = e =>
                {
                    var change = e.Changes[0];
                    cellStatus.Value = e.Changes.Count == 1
                        ? $"{change.ColumnKey} of {change.Item.Name}: {change.OldValue ?? "empty"} to {change.NewValue ?? "empty"}."
                        : $"{e.Reason}: {e.Changes.Count} cells changed.";
                    return Task.CompletedTask;
                },
                ChildColumns =
                [
                    new BzPropertyColumn<Product, string> { Title = "Name", Property = p => p.Name, Setter = (p, v) => p.Name = v, Editable = true, Sortable = true, Validate = Required },
                    new BzPropertyColumn<Product, Category> { Title = "Category", Property = p => p.Category, Setter = (p, v) => p.Category = v, Editable = true, Sortable = true },
                    new BzPropertyColumn<Product, decimal>
                    {
                        Title = "Price", Property = p => p.Price, Setter = (p, v) => p.Price = v, Format = "$0.00", Align = "end", Editable = true, Sortable = true,
                        Validate = price => price <= 0 ? "Price must be above zero." : null,
                    },
                    new BzPropertyColumn<Product, int>
                    {
                        Title = "Stock", Property = p => p.Stock, Setter = (p, v) => p.Stock = v, Align = "end", Editable = true, Sortable = true,
                        Validate = stock => stock is < 0 or > 9999 ? "Stock must be from 0 to 9999." : null,
                    },
                    new BzPropertyColumn<Product, DateTime?> { Title = "Restock", Property = p => p.Restock, Setter = (p, v) => p.Restock = v, Format = "d MMM yyyy", Editable = true },
                    new BzPropertyColumn<Product, TimeSpan> { Title = "Cut-off", Property = p => p.Cutoff, Setter = (p, v) => p.Cutoff = v, Format = @"hh\:mm", Editable = true },
                    new BzPropertyColumn<Product, bool> { Title = "Listed", Property = p => p.Listed, Setter = (p, v) => p.Listed = v, Editor = DataTableEditor.Switch, Editable = true },
                ],
            },
            P(Id("dte-cell-status"), Class("text-sm text-muted-foreground"), Text(() => cellStatus.Value)),

            H3(Class("text-sm font-medium"), "Row"),
            new BzDataTable<Member>
            {
                Attributes = [Id("dte-row")],
                Items = members,
                RowKey = m => m.Id,
                EditMode = DataTableEditMode.Row,
                ContainerAriaLabel = "Team members",
                // The row is already written; Save shows a spinner while this runs.
                OnEdit = async e =>
                {
                    var member = e.Changes[0].Item;
                    await Task.Delay(400); // your API call
                    rowStatus.Value = $"Saved {member.Name}: {e.Changes.Count} field(s) changed.";
                },
                ChildColumns =
                [
                    new BzPropertyColumn<Member, string> { Title = "Name", Property = m => m.Name, Setter = (m, v) => m.Name = v, Editable = true, Validate = Required },
                    new BzPropertyColumn<Member, Role> { Title = "Role", Property = m => m.Role, Setter = (m, v) => m.Role = v, Editable = true },
                    new BzPropertyColumn<Member, DateTime> { Title = "Start date", Property = m => m.Start, Setter = (m, v) => m.Start = v, Format = "d MMM yyyy", Editable = true },
                    new BzPropertyColumn<Member, int>
                    {
                        Title = "Hours a week", Property = m => m.Hours, Setter = (m, v) => m.Hours = v, Align = "end", Editable = true,
                        Validate = hours => hours is < 1 or > 60 ? "Hours must be from 1 to 60." : null,
                    },
                    new BzEditActionsColumn<Member> { Pinned = DataTablePin.End, Align = "end" },
                ],
            },
            P(Id("dte-row-status"), Class("text-sm text-muted-foreground"), Text(() => rowStatus.Value)),

            H3(Class("text-sm font-medium"), "Dialog"),
            new BzDataTable<Account>
            {
                Attributes = [Id("dte-dialog")],
                Items = Accounts(),
                RowKey = a => a.Id,
                EditMode = DataTableEditMode.Dialog,
                EditFormTitle = "Edit account",
                ContainerAriaLabel = "Accounts in a dialog",
                OnEdit = e =>
                {
                    dialogStatus.Value = $"Saved {e.Changes[0].Item.Company}: {string.Join(", ", e.Changes.Select(c => c.ColumnKey))}.";
                    return Task.CompletedTask;
                },
                ChildColumns = [.. AccountColumns(), new BzEditActionsColumn<Account> { Align = "end" }],
            },
            P(Id("dte-dialog-status"), Class("text-sm text-muted-foreground"), Text(() => dialogStatus.Value)),

            H3(Class("text-sm font-medium"), "Drawer"),
            new BzDataTable<Account>
            {
                Attributes = [Id("dte-drawer")],
                Items = Accounts(),
                RowKey = a => a.Id,
                EditMode = DataTableEditMode.Drawer,
                EditFormTitle = "Edit account",
                EditFormDescription = "Previous and Next save this account and open the one before or after it.",
                ContainerAriaLabel = "Accounts in a drawer",
                OnEdit = e =>
                {
                    drawerStatus.Value = $"Saved {e.Changes[0].Item.Company}: {string.Join(", ", e.Changes.Select(c => c.ColumnKey))}.";
                    return Task.CompletedTask;
                },
                ChildColumns = [.. AccountColumns(), new BzEditActionsColumn<Account> { Align = "end" }],
            },
            P(Id("dte-drawer-status"), Class("text-sm text-muted-foreground"), Text(() => drawerStatus.Value)));
    }
}
