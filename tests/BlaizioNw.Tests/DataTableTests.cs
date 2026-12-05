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
}
