using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class DataTableTests
{
    private sealed record Person(string Name, int Age, string City);

    private static readonly Person[] People =
    [
        new("Carol", 41, "Oslo"),
        new("Alice", 30, "Paris"),
        new("Bob", 25, "Oslo"),
    ];

    private static BzDataTable<Person> Table(Action<BzDataTable<Person>>? configure = null)
    {
        var table = new BzDataTable<Person>
        {
            Items = People,
            ChildColumns =
            [
                new BzPropertyColumn<Person, string> { Title = "Name", Property = p => p.Name, Sortable = true },
                new BzPropertyColumn<Person, int> { Title = "Age", Property = p => p.Age, Sortable = true, Align = "end" },
                new BzTemplateColumn<Person> { Title = "City", ChildContent = new Slot<Person>(p => Span(Class("city"), p.City)), Text = p => p.City },
            ],
        };
        configure?.Invoke(table);
        return table;
    }

    private static string[] Names(TestRenderer r) =>
        r.FindAll("tbody tr[data-slot=table-row]").Where(row => row.FindAll(".bz-table-empty").Count == 0).Select(row => row.FindAll("td")[0].Text).ToArray();

    [Fact]
    public void A_header_click_cycles_ascending_descending_and_off()
    {
        using var r = TestHost.Render(Table());
        var head = r.FindAll("th")[0];
        Assert.Equal("none", head.GetAttribute("aria-sort"));
        Assert.Null(r.FindAll("th")[2].GetAttribute("aria-sort"));

        r.Click(head.Find("button[data-bz-sort]"));
        Assert.Equal("ascending", r.FindAll("th")[0].GetAttribute("aria-sort"));
        Assert.Equal(["Alice", "Bob", "Carol"], Names(r));

        r.Click(r.FindAll("th")[0].Find("button"));
        Assert.Equal("descending", r.FindAll("th")[0].GetAttribute("aria-sort"));
        Assert.Equal(["Carol", "Bob", "Alice"], Names(r));

        r.Click(r.FindAll("th")[0].Find("button"));
        Assert.Equal("none", r.FindAll("th")[0].GetAttribute("aria-sort"));
        Assert.Equal(["Carol", "Alice", "Bob"], Names(r));
    }

    [Fact]
    public void A_controlled_sort_follows_the_caller()
    {
        var sort = new Signal<SortState?>(new SortState("Age", SortDirection.Ascending));
        using var r = TestHost.Render(Table(t => t.Sort = sort));
        Assert.Equal(["Bob", "Alice", "Carol"], Names(r));
        sort.Value = new SortState("Age", SortDirection.Descending);
        Assert.Equal(["Carol", "Alice", "Bob"], Names(r));
        Assert.Equal("descending", r.FindAll("th")[1].GetAttribute("aria-sort"));
    }

    [Fact]
    public void The_search_filters_the_searchable_columns_and_shows_the_empty_row()
    {
        using var r = TestHost.Render(Table(t => t.Searchable = true));
        var box = r.Find("input[type=search]");
        Assert.Equal("Search...", box.GetAttribute("aria-label"));

        r.Input(box, "oslo");
        Assert.Equal(["Carol", "Bob"], Names(r));

        r.Input(r.Find("input[type=search]"), "nobody");
        Assert.Empty(Names(r));
        var empty = r.Find("td.bz-table-empty");
        Assert.Equal("No results.", empty.Text);
        Assert.Equal("3", empty.GetAttribute("colspan"));
    }

    [Fact]
    public void A_hidden_column_leaves_the_header_and_the_rows()
    {
        using var r = TestHost.Render(Table(t => ((BzColumnBase<Person>)t.ChildColumns![2]).Visible = false));
        Assert.Equal(2, r.FindAll("th").Count);
        Assert.Equal(2, r.FindAll("tbody tr")[0].FindAll("td").Count);
        Assert.Empty(r.FindAll(".city"));
    }

    [Fact]
    public void Select_all_selects_the_rows_in_view_and_the_summary_counts_them()
    {
        IReadOnlyCollection<Person>? reported = null;
        using var r = TestHost.Render(Table(t =>
        {
            t.Selectable = true;
            t.OnSelectedItemsChange = s => reported = s;
        }));
        Assert.Equal("0 of 3 row(s) selected.", r.Find(".bz-data-table-status").Text);

        var all = r.Find("th button[role=checkbox]");
        Assert.Equal("Select all rows", all.GetAttribute("aria-label"));
        r.Click(all);
        Assert.Equal(3, reported!.Count);
        Assert.All(r.FindAll("tbody tr"), row => Assert.Equal("selected", row.GetAttribute("data-state")));
        Assert.Equal("3 of 3 row(s) selected.", r.Find(".bz-data-table-status").Text);

        r.Click(r.FindAll("tbody button[role=checkbox]")[1]);
        Assert.Equal(2, reported!.Count);
        Assert.Null(r.FindAll("tbody tr")[1].GetAttribute("data-state"));
        Assert.Equal("indeterminate", r.Find("th button[role=checkbox]").GetAttribute("data-state"));
    }

    [Fact]
    public void A_row_click_reported_by_the_script_selects_and_raises_OnRowClick()
    {
        var scripts = new FakeScripts();
        Person? clicked = null;
        using var r = TestHost.Render(Table(t =>
        {
            t.Selectable = true;
            t.OnRowClick = p => clicked = p;
        }), scripts);
        Assert.Equal("1", r.FindAll("tbody tr")[1].GetAttribute("data-bz-row-index"));

        scripts.Find("dataTable.createRowClicks").Callback("HandleRowClick", "[1]");
        Assert.Equal("Alice", clicked!.Name);
        Assert.Equal("selected", r.FindAll("tbody tr")[1].GetAttribute("data-state"));
    }

    [Fact]
    public void Paging_slices_the_rows_and_the_pager_moves_between_pages()
    {
        var many = Enumerable.Range(1, 25).Select(i => new Person("P" + i.ToString("00"), i, "X")).ToArray();
        var page = new Signal<int>(1);
        using var r = TestHost.Render(Table(t =>
        {
            t.Items = many;
            t.PageSize = 10;
            t.Page = page;
        }));
        Assert.Equal(10, Names(r).Length);
        Assert.Equal("P01", Names(r)[0]);

        r.Click(r.Find("[aria-label='Go to page 3']"));
        Assert.Equal(3, page.Value);
        Assert.Equal(["P21", "P22", "P23", "P24", "P25"], Names(r));
        Assert.True(r.Find("[aria-label='Go to next page']").HasAttribute("disabled"));

        r.Click(r.Find("[aria-label='Go to previous page']"));
        Assert.Equal("P11", Names(r)[0]);
    }

    [Fact]
    public void A_search_returns_to_the_first_page()
    {
        var many = Enumerable.Range(1, 25).Select(i => new Person("P" + i.ToString("00"), i, i % 2 == 0 ? "Even" : "Odd")).ToArray();
        using var r = TestHost.Render(Table(t =>
        {
            t.Items = many;
            t.PageSize = 5;
            t.DefaultPage = 3;
            t.Searchable = true;
        }));
        Assert.Equal("P11", Names(r)[0]);
        r.Input(r.Find("input[type=search]"), "even");
        Assert.Equal("P02", Names(r)[0]);
    }

    [Fact]
    public async Task An_items_provider_gets_the_page_sort_and_search()
    {
        var requests = new List<DataTableRequest<Person>>();
        var source = new TaskCompletionSource<DataTableResult<Person>>();
        using var r = TestHost.Render(Table(t =>
        {
            t.Items = Array.Empty<Person>();
            t.PageSize = 2;
            t.ItemsProvider = req =>
            {
                requests.Add(req);
                return new ValueTask<DataTableResult<Person>>(source.Task);
            };
        }));
        Assert.Single(requests);
        Assert.Equal((0, 2), (requests[0].StartIndex, requests[0].Count));
        // Loading with no rows yet: skeleton rows, hidden from assistive tech.
        Assert.NotEmpty(r.FindAll("tbody tr[aria-hidden=true]"));

        source.SetResult(new DataTableResult<Person>([People[0], People[1]], 3));
        await Task.Yield();
        Assert.Equal(["Carol", "Alice"], Names(r));

        source = new TaskCompletionSource<DataTableResult<Person>>();
        r.Click(r.Find("[aria-label='Go to page 2']"));
        Assert.Equal(2, requests.Count);
        Assert.Equal(2, requests[1].StartIndex);

        r.Click(r.FindAll("th")[0].Find("button"));
        Assert.Equal(new SortState("Name", SortDirection.Ascending), requests[^1].Sort);
    }

    [Fact]
    public void Page_tokens_keep_the_ends_and_a_window_around_the_current_page()
    {
        Assert.Equal([1, 0, 4, 5, 6, 0, 10], BzDataTable<Person>.PageTokens(10, 5));
        Assert.Equal([1, 2, 0, 10], BzDataTable<Person>.PageTokens(10, 1));
        Assert.Equal([1], BzDataTable<Person>.PageTokens(1, 1));
    }

    // MARK: column layout (sizing, pinning, moving)

    private static BzDataTable<Person> LaidOut(Action<BzDataTable<Person>>? configure = null) =>
        Table(t =>
        {
            t.ResizableColumns = true;
            t.ReorderableColumns = true;
            configure?.Invoke(t);
        });

    private static string[] HeadKeys(TestRenderer r) =>
        r.FindAll("thead th[data-bz-column]").Select(th => th.GetAttribute("data-bz-column")!).ToArray();

    [Fact]
    public void A_table_without_column_features_renders_no_colgroup_and_no_script()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(Table(), scripts);
        Assert.Empty(r.FindAll("colgroup"));
        Assert.Empty(r.FindAll("th[data-bz-column]"));
        Assert.DoesNotContain(scripts.Live, c => c.Name == "dataTable.createColumns");
    }

    [Fact]
    public void Resizable_columns_get_a_colgroup_handles_and_the_column_script()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(LaidOut(t => t.DefaultColumnWidths = new Dictionary<string, double> { ["Name"] = 180 }), scripts);
        Assert.Equal(3, r.FindAll("colgroup col").Count);
        Assert.Equal("width:180px", r.FindAll("colgroup col")[0].GetAttribute("style"));
        Assert.Null(r.FindAll("colgroup col")[1].GetAttribute("style"));
        Assert.Equal(["Name", "Age", "City"], HeadKeys(r));
        Assert.Equal(3, r.FindAll("th [data-bz-resizer]").Count);
        var city = r.FindAll("thead th")[2];
        Assert.Contains("bz-table-head-fixed", city.GetAttribute("class"));
        Assert.NotNull(city.GetAttribute("data-movable"));
        // City has no sort button: the header itself takes the keys.
        Assert.Equal("0", city.GetAttribute("tabindex"));
        Assert.Null(r.FindAll("thead th")[0].GetAttribute("tabindex"));

        var script = scripts.Find("dataTable.createColumns");
        var json = script.Args.ToJson();
        Assert.Contains("\"sized\":true", json);
        Assert.Contains("\"key\":\"Name\",\"title\":\"Name\",\"width\":180", json);
    }

    [Fact]
    public void A_finished_resize_stores_the_width_within_the_bounds_and_tells_the_caller()
    {
        var scripts = new FakeScripts();
        IReadOnlyDictionary<string, double>? reported = null;
        using var r = TestHost.Render(new BzDataTable<Person>
        {
            Items = People,
            ResizableColumns = true,
            OnColumnWidthsChange = w => reported = w,
            Columns =
            [
                new DataTableColumn<Person> { Title = "Name", Cell = new Slot<Person>(p => Text(p.Name)), MinWidth = 100, MaxWidth = 300 },
                new DataTableColumn<Person> { Title = "Age", Cell = new Slot<Person>(p => Text(p.Age.ToString())) },
            ],
        }, scripts);
        var script = scripts.Find("dataTable.createColumns");

        script.Callback("ColumnResized", "[\"Name\", 412.4]");
        Assert.Equal(300, reported!["Name"]);
        Assert.Equal("width:300px", r.FindAll("colgroup col")[0].GetAttribute("style"));
        Assert.Contains("update", script.Invoked);

        script.Callback("ColumnResized", "[\"Name\", 20]");
        Assert.Equal(100, reported!["Name"]);
    }

    [Fact]
    public void A_controlled_width_list_wins_and_null_goes_back_to_the_columns_own()
    {
        var widths = new Signal<IReadOnlyDictionary<string, double>?>(new Dictionary<string, double> { ["Age"] = 90 });
        using var r = TestHost.Render(LaidOut(t => t.ColumnWidths = widths));
        Assert.Equal("width:90px", r.FindAll("colgroup col")[1].GetAttribute("style"));
        widths.Value = null;
        Assert.Null(r.FindAll("colgroup col")[1].GetAttribute("style"));
    }

    [Fact]
    public void A_move_reported_by_the_script_reorders_header_and_cells_and_keeps_hidden_columns_in_place()
    {
        var scripts = new FakeScripts();
        IReadOnlyList<string>? order = null;
        using var r = TestHost.Render(LaidOut(t =>
        {
            t.OnColumnOrderChange = o => order = o;
            t.ChildColumns = [.. t.ChildColumns!, new BzPropertyColumn<Person, string> { Title = "Hidden", Property = p => p.City, Visible = false }];
        }), scripts);
        Assert.Equal(["Name", "Age", "City"], HeadKeys(r));

        scripts.Find("dataTable.createColumns").Callback("ColumnsReordered", "[[\"City\", \"Name\", \"Age\"]]");
        Assert.Equal(["City", "Name", "Age"], HeadKeys(r));
        Assert.Equal(["City", "Name", "Age", "Hidden"], order);
        Assert.Equal("Oslo", r.FindAll("tbody tr")[0].FindAll("td")[0].Text);

        // A list that does not match the columns in view is out of step: nothing moves.
        scripts.Find("dataTable.createColumns").Callback("ColumnsReordered", "[[\"City\", \"Name\"]]");
        Assert.Equal(["City", "Name", "Age"], HeadKeys(r));
    }

    [Fact]
    public void A_controlled_order_arranges_the_columns_and_unknown_keys_are_ignored()
    {
        var order = new Signal<IReadOnlyList<string>?>(["Age", "nope", "Name"]);
        using var r = TestHost.Render(LaidOut(t => t.ColumnOrder = order));
        Assert.Equal(["Age", "Name", "City"], HeadKeys(r));
        order.Value = null;
        Assert.Equal(["Name", "Age", "City"], HeadKeys(r));
    }

    [Fact]
    public void Pinned_columns_sit_at_their_edge_with_insets_and_the_selection_column_pins_with_the_start()
    {
        using var r = TestHost.Render(new BzDataTable<Person>
        {
            Items = People,
            Selectable = true,
            Columns =
            [
                new DataTableColumn<Person> { Title = "City", Cell = new Slot<Person>(p => Text(p.City)), Pinned = DataTablePin.End },
                new DataTableColumn<Person> { Title = "Age", Cell = new Slot<Person>(p => Text(p.Age.ToString())) },
                new DataTableColumn<Person> { Title = "Name", Cell = new Slot<Person>(p => Text(p.Name)), Pinned = DataTablePin.Start },
            ],
        });
        Assert.Equal(["Name", "Age", "City"], HeadKeys(r));
        Assert.Empty(r.FindAll("colgroup"));
        var heads = r.FindAll("thead th");
        Assert.Equal("start", heads[0].GetAttribute("data-pinned"));
        Assert.Equal("inset-inline-start:0px", heads[0].GetAttribute("style"));
        Assert.Equal("start", heads[1].GetAttribute("data-pinned"));
        Assert.Equal("inset-inline-start:var(--bz-pin-s1,0px)", heads[1].GetAttribute("style"));
        Assert.Equal("start", heads[1].GetAttribute("data-pinned-edge"));
        Assert.Null(heads[2].GetAttribute("data-pinned"));
        Assert.Equal("end", heads[3].GetAttribute("data-pinned"));
        Assert.Equal("end", heads[3].GetAttribute("data-pinned-edge"));

        var cells = r.FindAll("tbody tr")[0].FindAll("td");
        Assert.Equal("start", cells[0].GetAttribute("data-pinned"));
        Assert.Equal("inset-inline-start:var(--bz-pin-s1,0px)", cells[1].GetAttribute("style"));
        Assert.Equal("end", cells[3].GetAttribute("data-pinned"));
    }

    [Fact]
    public void The_column_menu_moves_within_the_pin_group_and_resets_a_chosen_width()
    {
        var table = LaidOut(t => t.DefaultColumnWidths = new Dictionary<string, double> { ["Age"] = 120 });
        using var r = TestHost.Render(table);
        Assert.Equal(3, r.FindAll("button[data-slot=data-table-column-menu]").Count);
        Assert.Equal("Name column options", r.FindAll("button[data-slot=data-table-column-menu]")[0].GetAttribute("aria-label"));
        Assert.Equal((null, "Age"), table.MoveTargets("Name"));

        table.MoveColumn("Name", 1);
        Assert.Equal(["Age", "Name", "City"], HeadKeys(r));
        table.MoveColumn("Age", -1);
        Assert.Equal(["Age", "Name", "City"], HeadKeys(r));

        table.ResetWidth("Age");
        Assert.Null(r.FindAll("colgroup col")[0].GetAttribute("style"));
    }

    [Fact]
    public void The_announcement_is_worded_by_the_caller_when_it_asks()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(LaidOut(t => t.ColumnAnnouncement = a => a.Kind == DataTableColumnAnnouncementKind.Moved
            ? $"{a.Column} ist jetzt Spalte {a.Position} von {a.Count}"
            : a.Message), scripts);
        var script = scripts.Find("dataTable.createColumns");
        Assert.Equal("\"Name ist jetzt Spalte 2 von 3\"", script.Callback("ColumnAnnouncementText", "[\"moved\", \"Name\", 2, 3]"));
        Assert.Equal("\"Age: 140 pixels\"", script.Callback("ColumnAnnouncementText", "[\"resized\", \"Age\", 140, 0]"));
        Assert.Equal("\"City cannot move further\"", script.Callback("ColumnAnnouncementText", "[\"blocked\", \"City\", 0, 0]"));
    }
}
