using System.Globalization;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

/// <summary>A mutable row: every editable column has a Setter the table writes through.</summary>
public sealed class EditPerson
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public int Age { get; set; }
    public int? Score { get; set; }
    public bool Active { get; set; }
    public EditRole Role { get; set; }
    public string Code { get; set; } = "";
    public DateTime Joined { get; set; } = new(2024, 1, 15);
    public double Rate { get; set; }

    public static List<EditPerson> Sample() =>
    [
        new() { Id = 1, Name = "Ada", Age = 36, Score = 90, Active = true, Role = EditRole.Admin, Code = "A1" },
        new() { Id = 2, Name = "Bo", Age = 28, Score = null, Active = false, Role = EditRole.Member, Code = "B2" },
        new() { Id = 3, Name = "Cy", Age = 51, Score = 70, Active = true, Role = EditRole.Member, Code = "C3" },
    ];
}

public enum EditRole { Member, Admin }

/// <summary>
/// A rendered editable table and what a test plays against it: the grid script's calls (BeginEdit,
/// EndEdit, Toggle, Clear, Paste) through the callback object the table gave the script, as the
/// browser would make them, and every OnEdit it raised.
/// </summary>
internal sealed class EditHost : IDisposable
{
    public EditHost(BzDataTable<EditPerson> table, List<EditPerson> people, Signal<IReadOnlyList<EditPerson>> items,
        List<DataTableEditEventArgs<EditPerson>> edits)
    {
        Table = table;
        People = people;
        Items = items;
        Edits = edits;
        Scripts = new FakeScripts();
        R = TestHost.Render(table, Scripts);
    }

    public TestRenderer R { get; }
    public FakeScripts Scripts { get; }
    public BzDataTable<EditPerson> Table { get; }
    public List<EditPerson> People { get; }
    public Signal<IReadOnlyList<EditPerson>> Items { get; }
    public List<DataTableEditEventArgs<EditPerson>> Edits { get; }

    public FakeScripts.Created Grid => Scripts.Find("dataTable.createGrid");

    public async Task<bool> Begin(int row, int col, string? seed, string start, bool popup = false) =>
        await Grid.CallbackAsync("BeginEdit", Json(w => w.BeginArray().Number(row).Number(col).String(seed).String(start).Bool(popup).EndArray())) == "true";

    public async Task<(bool Ok, string? Focus)> End(bool commit, (string Key, string? Text)[]? values = null, bool discardOnError = false)
    {
        var answer = await Grid.CallbackAsync("EndEdit", Json(w =>
        {
            w.BeginArray().Bool(commit);
            if (values is null) w.NullValue();
            else
            {
                w.BeginObject();
                foreach (var (key, text) in values) w.Name(key).String(text);
                w.EndObject();
            }
            w.Bool(discardOnError).EndArray();
        }));
        var result = BzJsonValue.Parse(answer);
        return (result["ok"].AsBool(), result["focus"].AsString());
    }

    public Task Toggle(int row, int col) => Grid.CallbackAsync("Toggle", $"[{row},{col}]");

    public Task Clear(int row, int col) => Grid.CallbackAsync("Clear", $"[{row},{col}]");

    public Task Paste(int row, int col, string text) =>
        Grid.CallbackAsync("Paste", Json(w => w.BeginArray().Number(row).Number(col).String(text).EndArray()));

    public string Live => R.Find(".bz-data-table-live").Text;

    public void Dispose() => R.Dispose();

    private static string Json(Action<BzJsonWriter> write)
    {
        var w = new BzJsonWriter();
        write(w);
        return w.ToString();
    }

    /// <summary>
    /// Columns by cell index: Name 0, Age 1, Score 2, Active 3, Role 4, Code 5 (read-only).
    /// Age refuses 13 ("Unlucky.") and what is out of 0 to 150, as upstream's [Range] did.
    /// </summary>
    public static EditHost Standard(List<EditPerson>? people = null, DataTableEditMode mode = DataTableEditMode.Cell,
        Func<DataTableEditEventArgs<EditPerson>, Task>? handler = null, SortState? sort = null, Action<BzDataTable<EditPerson>>? configure = null)
    {
        people ??= EditPerson.Sample();
        var items = new Signal<IReadOnlyList<EditPerson>>(people);
        var edits = new List<DataTableEditEventArgs<EditPerson>>();
        var table = new BzDataTable<EditPerson>
        {
            Items = items,
            RowKey = p => p.Id,
            EditMode = mode,
            DefaultSort = sort,
            OnEdit = async e =>
            {
                edits.Add(e);
                if (handler is not null) await handler(e);
            },
            ChildColumns =
            [
                new BzPropertyColumn<EditPerson, string> { Title = "Name", Property = p => p.Name, Setter = (p, v) => p.Name = v, Editable = true, Sortable = true },
                new BzPropertyColumn<EditPerson, int>
                {
                    Title = "Age", Property = p => p.Age, Setter = (p, v) => p.Age = v, Editable = true,
                    Validate = age => age == 13 ? "Unlucky." : age is < 0 or > 150 ? "The field Age must be between 0 and 150." : null,
                },
                new BzPropertyColumn<EditPerson, int?> { Title = "Score", Property = p => p.Score, Setter = (p, v) => p.Score = v, Editable = true },
                new BzPropertyColumn<EditPerson, bool> { Title = "Active", Property = p => p.Active, Setter = (p, v) => p.Active = v, Editable = true },
                new BzPropertyColumn<EditPerson, EditRole> { Title = "Role", Property = p => p.Role, Setter = (p, v) => p.Role = v, Editable = true },
                new BzPropertyColumn<EditPerson, string> { Title = "Code", Property = p => p.Code },
            ],
        };
        configure?.Invoke(table);
        return new EditHost(table, people, items, edits);
    }

    /// <summary>Columns by cell index: Name 0 (a pick list over Options), Active 1 (a switch), Joined 2 (a date).</summary>
    public static EditHost Typed(DataTableEditMode mode = DataTableEditMode.Cell, List<EditPerson>? people = null)
    {
        people ??= EditPerson.Sample();
        var items = new Signal<IReadOnlyList<EditPerson>>(people);
        var edits = new List<DataTableEditEventArgs<EditPerson>>();
        var table = new BzDataTable<EditPerson>
        {
            Items = items,
            RowKey = p => p.Id,
            EditMode = mode,
            OnEdit = e =>
            {
                edits.Add(e);
                return Task.CompletedTask;
            },
            ChildColumns =
            [
                new BzPropertyColumn<EditPerson, string> { Title = "Name", Property = p => p.Name, Setter = (p, v) => p.Name = v, Editable = true, Options = ["Ada", "Bo", "Cy", "Dee"] },
                new BzPropertyColumn<EditPerson, bool> { Title = "Active", Property = p => p.Active, Setter = (p, v) => p.Active = v, Editable = true, Editor = DataTableEditor.Switch },
                new BzPropertyColumn<EditPerson, DateTime> { Title = "Joined", Property = p => p.Joined, Setter = (p, v) => p.Joined = v, Editable = true, Format = "yyyy-MM-dd" },
            ],
        };
        return new EditHost(table, people, items, edits);
    }
}

/// <summary>
/// The .NET half of an editable BzDataTable, ported from upstream's DataTableEditingTests: what the
/// keyboard grid's calls do to the rows, the rendered editors and OnEdit. The keyboard itself lives in
/// ts/dataTable.ts and is exercised in a browser (tests/e2e/table-edit.mjs); here the test is the script.
/// </summary>
public class DataTableEditingTests
{
    private static string CellText(TestElement cell) => cell.Text.Trim();

    [Fact]
    public void An_editable_column_turns_the_table_into_a_grid()
    {
        using var h = EditHost.Standard();

        Assert.Equal("grid", h.R.Find("table").GetAttribute("role"));
        Assert.Equal("0", h.R.Find("tbody tr").GetAttribute("data-bz-row-index"));
        // A bool shows as a checkbox. The first cell is the grid's tab stop from the first render, so
        // Tab reaches the table before its script attaches; the script roves it from there.
        Assert.Equal("true", h.R.FindAll("tbody tr")[0].FindAll("td")[3].Find("[role=checkbox]").GetAttribute("aria-checked"));
        var stop = Assert.Single(h.R.FindAll("[tabindex=\"0\"]"));
        Assert.Equal("Ada", CellText(stop));
        // The script hears the mode and every column's editor kind.
        var options = h.Grid.Args.ToJson();
        Assert.Contains("\"mode\":\"cell\"", options);
        Assert.Contains("{\"key\":\"Age\",\"kind\":\"number\"}", options);
        Assert.Contains("{\"key\":\"Code\",\"kind\":\"none\"}", options);
    }

    [Fact]
    public void A_table_without_editable_columns_stays_a_plain_table()
    {
        var table = new BzDataTable<EditPerson>
        {
            Items = EditPerson.Sample(),
            ChildColumns = [new BzPropertyColumn<EditPerson, string> { Title = "Name", Property = p => p.Name }],
        };
        var scripts = new FakeScripts();
        using var r = TestHost.Render(table, scripts);
        Assert.NotEqual("grid", r.Find("table").GetAttribute("role"));
        Assert.DoesNotContain(scripts.Live, c => c.Name == "dataTable.createGrid");
        Assert.Empty(r.FindAll(".bz-data-table-live"));
    }

    [Fact]
    public async Task Quick_entry_seeds_the_editor_and_a_commit_writes_through()
    {
        using var h = EditHost.Standard();

        Assert.True(await h.Begin(0, 0, "Z", "typing"));
        // The library's own text box, laid over the cell's display (kept underneath, hidden and inert).
        var input = h.R.Find("[data-bz-cell-editor=text] input");
        Assert.Equal("Z", input.Value);
        Assert.Contains("bz-input", input.GetAttribute("class"));
        Assert.Equal("Name", input.GetAttribute("aria-label"));
        Assert.Equal("Ada", h.R.Find("td[data-editing] .bz-table-cell-ghost[inert]").Text);

        var result = await h.End(true, [("Name", "Zoe")]);

        Assert.True(result.Ok);
        Assert.Equal("Zoe", h.People[0].Name);
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]"));
        Assert.Equal("Zoe", CellText(h.R.FindAll("tbody tr")[0].FindAll("td")[0]));
        var edit = Assert.Single(h.Edits);
        Assert.Equal(DataTableEditReason.Edit, edit.Reason);
        var change = Assert.Single(edit.Changes);
        Assert.Equal(("Name", (object?)"Ada", (object?)"Zoe"), (change.ColumnKey, change.OldValue, change.NewValue));
    }

    [Fact]
    public async Task An_unparseable_value_keeps_the_editor_open_with_its_message()
    {
        using var h = EditHost.Standard();

        await h.Begin(0, 1, null, "key");
        // An int edits in the library's number field; its text still travels with the commit.
        Assert.Equal("36", h.R.Find("[data-bz-cell-editor=number] .bz-input-number input").Value);
        var result = await h.End(true, [("Age", "abc")]);

        Assert.False(result.Ok);
        Assert.Equal("Age", result.Focus);
        Assert.Equal(36, h.People[0].Age);
        Assert.Equal("The Age field must be a number.", h.R.Find(".bz-table-cell-error").Text);
        Assert.Equal("true", h.R.Find("[data-bz-cell-editor=number] input").GetAttribute("aria-invalid"));
        Assert.NotNull(h.R.Find("td[data-editing][data-invalid]"));
        Assert.Empty(h.Edits);
    }

    [Theory]
    [InlineData("200", "The field Age must be between 0 and 150.")]
    [InlineData("13", "Unlucky.")]
    public async Task Rules_refuse_a_value_before_anything_is_written(string text, string message)
    {
        using var h = EditHost.Standard();

        await h.Begin(0, 1, null, "key");
        var result = await h.End(true, [("Age", text)]);

        Assert.False(result.Ok);
        Assert.Equal(message, h.R.Find(".bz-table-cell-error").Text);
        Assert.Equal(36, h.People[0].Age);
    }

    [Fact]
    public async Task Focus_leaving_the_table_discards_an_invalid_edit_and_says_so()
    {
        using var h = EditHost.Standard();

        await h.Begin(0, 1, null, "key");
        var result = await h.End(true, [("Age", "abc")], discardOnError: true);

        Assert.True(result.Ok);
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]"));
        Assert.Equal("The Age field must be a number. The edit was discarded.", h.Live);
    }

    [Fact]
    public async Task Cancel_and_unchanged_commits_raise_nothing()
    {
        using var h = EditHost.Standard();

        await h.Begin(0, 0, null, "key");
        await h.End(false);
        await h.Begin(0, 0, null, "key");
        var result = await h.End(true, [("Name", "Ada")]);

        Assert.True(result.Ok);
        Assert.Empty(h.Edits);
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]"));
    }

    [Fact]
    public async Task A_rejected_save_puts_the_old_value_back_and_marks_the_cell()
    {
        using var h = EditHost.Standard(handler: e =>
        {
            e.Reject("Server said no.");
            return Task.CompletedTask;
        });

        await h.Begin(0, 0, null, "key");
        await h.End(true, [("Name", "Zoe")]);

        Assert.Equal("Ada", h.People[0].Name);
        var cell = h.R.Find("tbody tr td[data-invalid]");
        Assert.Equal("Server said no.", cell.GetAttribute("title"));
        Assert.Equal("Ada", CellText(cell));
        Assert.Equal("Server said no.", h.Live);
    }

    [Fact]
    public async Task A_slow_save_shows_the_cell_pending_while_the_cursor_moves_on()
    {
        var save = new TaskCompletionSource();
        using var h = EditHost.Standard(handler: _ => save.Task);

        await h.Begin(0, 0, null, "key");
        var result = await h.End(true, [("Name", "Zoe")]);

        // EndEdit answered before the save finished: the keyboard is not held up.
        Assert.True(result.Ok);
        Assert.Equal("Zoe", h.People[0].Name);
        Assert.NotNull(h.R.Find("tbody tr td[data-pending]"));

        save.SetResult();
        await Task.Yield();
        Assert.Empty(h.R.FindAll("td[data-pending]"));
    }

    [Fact]
    public async Task Toggle_flips_a_bool_in_place()
    {
        using var h = EditHost.Standard();

        await h.Toggle(0, 3);

        Assert.False(h.People[0].Active);
        Assert.Equal((true, false), ((bool)Assert.Single(h.Edits).Changes[0].OldValue!, h.People[0].Active));
        Assert.Equal("false", h.R.FindAll("tbody tr")[0].FindAll("td")[3].Find("[role=checkbox]").GetAttribute("aria-checked"));
    }

    [Fact]
    public async Task A_click_on_a_bool_cells_box_flips_it_too()
    {
        using var h = EditHost.Standard();

        h.R.Click(h.R.FindAll("tbody tr")[1].FindAll("td")[3].Find("[role=checkbox]"));

        await Task.Yield();
        Assert.True(h.People[1].Active);
        Assert.Single(h.Edits);
    }

    [Fact]
    public async Task Clear_empties_a_nullable_cell_but_not_a_plain_number()
    {
        using var h = EditHost.Standard();

        await h.Clear(0, 2);
        await h.Clear(0, 1);

        Assert.Null(h.People[0].Score);
        Assert.Equal(36, h.People[0].Age);
        var edit = Assert.Single(h.Edits);
        Assert.Equal(DataTableEditReason.Clear, edit.Reason);
    }

    [Fact]
    public async Task A_pasted_block_is_one_edit_and_skips_what_does_not_parse()
    {
        using var h = EditHost.Standard();

        await h.Paste(0, 0, "Xena\t40\r\nYuri\tabc\r\n");

        Assert.Equal(("Xena", 40), (h.People[0].Name, h.People[0].Age));
        Assert.Equal(("Yuri", 28), (h.People[1].Name, h.People[1].Age));
        var edit = Assert.Single(h.Edits);
        Assert.Equal(DataTableEditReason.Paste, edit.Reason);
        Assert.Equal(3, edit.Changes.Count);
        Assert.Equal("The Age field must be a number.", h.Live);
        Assert.Equal("Xena", CellText(h.R.FindAll("tbody tr")[0].FindAll("td")[0]));
    }

    [Fact]
    public async Task A_paste_stops_at_the_table_edges_and_skips_read_only_columns()
    {
        using var h = EditHost.Standard();

        // From Role (col 4): Role takes "Admin", the read-only Code skips, the extra cell falls off.
        await h.Paste(2, 4, "Admin\tZZ\textra\r\nAdmin\r\n");

        Assert.Equal(EditRole.Admin, h.People[2].Role);
        Assert.Equal("C3", h.People[2].Code);
        Assert.Single(Assert.Single(h.Edits).Changes);
    }

    [Fact]
    public async Task Typing_over_a_pick_list_opens_its_list_and_a_pick_commits()
    {
        using var h = EditHost.Standard();

        // Typing "a" over Bo's Role opens the list (the script types the key into its type-ahead);
        // nothing is picked yet, so the trigger still shows Member.
        await h.Begin(1, 4, "a", "typing");
        var trigger = h.R.Find("[data-bz-cell-editor=select] [data-slot=select-trigger]");
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        Assert.Equal("Member", trigger.Text.Trim());

        // A pick is the cell's draft and asks the grid script to commit, which it does as Enter would.
        h.R.Click(h.R.FindAll("[role=option]").Single(o => o.Text.Trim() == "Admin"));
        Assert.Contains("commit", h.Grid.Invoked);
        await h.End(true, [("Role", null)]);
        Assert.Equal(EditRole.Admin, h.People[1].Role);
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]"));

        // Text for a pick list (a paste, the script's text) parses by name.
        await h.Begin(1, 4, null, "key");
        Assert.Equal("false", h.R.Find("[data-bz-cell-editor=select] [data-slot=select-trigger]").GetAttribute("aria-expanded"));
        await h.End(true, [("Role", "member")]);
        Assert.Equal(EditRole.Member, h.People[1].Role);
    }

    [Fact]
    public async Task Read_only_cells_and_bool_cells_open_no_editor_in_cell_mode()
    {
        using var h = EditHost.Standard();

        Assert.False(await h.Begin(0, 5, null, "key"));
        Assert.False(await h.Begin(0, 3, null, "key"));
        Assert.False(await h.Begin(9, 0, null, "key"));
    }

    [Fact]
    public async Task Row_mode_opens_every_editable_cell_and_commits_the_row_once()
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Row);

        Assert.True(await h.Begin(1, 0, null, "key"));
        Assert.NotNull(h.R.Find("tbody tr[data-editing]"));
        Assert.Equal(5, h.R.FindAll("tr[data-editing] [data-bz-cell-editor]").Count);

        var result = await h.End(true, [("Name", "Bo"), ("Age", "29"), ("Score", "75"), ("Active", null), ("Role", "Admin")]);

        Assert.True(result.Ok);
        Assert.Equal((29, (int?)75, EditRole.Admin), (h.People[1].Age, h.People[1].Score, h.People[1].Role));
        var edit = Assert.Single(h.Edits);
        Assert.Equal(["Age", "Score", "Role"], edit.Changes.Select(c => c.ColumnKey));
        Assert.Empty(h.R.FindAll("tr[data-editing]"));
    }

    [Fact]
    public async Task Row_mode_reject_keeps_the_row_open_with_the_message_on_its_field()
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Row, handler: e =>
        {
            e.Reject(e.Changes.First(c => c.ColumnKey == "Age"), "Too old for this team.");
            return Task.CompletedTask;
        });

        await h.Begin(2, 0, null, "key");
        var result = await h.End(true, [("Name", "Cyrus"), ("Age", "99")]);

        Assert.False(result.Ok);
        Assert.Equal("Age", result.Focus);
        Assert.Equal(("Cy", 51), (h.People[2].Name, h.People[2].Age)); // rolled back
        Assert.NotNull(h.R.Find("tr[data-editing]"));
        Assert.Equal("Too old for this team.", h.R.Find(".bz-table-cell-error").Text);
        // The editors keep what was typed: their starting text does not follow the rollback.
        Assert.Equal("51", h.R.Find("tr[data-editing]").FindAll("td")[1].Find("[data-bz-cell-editor] input").Value);
    }

    [Fact]
    public async Task Row_mode_waits_on_a_slow_save_and_marks_the_row_busy()
    {
        var save = new TaskCompletionSource();
        using var h = EditHost.Standard(mode: DataTableEditMode.Row, handler: _ => save.Task);

        await h.Begin(0, 0, null, "key");
        var ending = h.End(true, [("Name", "Ana")]);

        // The script's promise waits; the row's cells show the save running.
        Assert.False(ending.IsCompleted);
        Assert.NotNull(h.R.Find("tr[data-editing] td[data-pending]"));
        Assert.True(h.Table.IsEditing(h.People[0]));

        save.SetResult();
        var result = await ending;
        Assert.True(result.Ok);
        Assert.False(h.Table.IsEditing(h.People[0]));
        Assert.Empty(h.R.FindAll("td[data-pending]"));
    }

    [Fact]
    public async Task Space_on_a_bool_in_row_mode_opens_the_row_with_the_box_flipped()
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Row);

        await h.Toggle(0, 3);

        Assert.True(h.People[0].Active); // nothing written until the row commits
        Assert.Equal("false", h.R.Find("tr[data-editing]").FindAll("td")[3].Find("[data-bz-cell-editor] [role=checkbox]").GetAttribute("aria-checked"));
        await h.End(true, [("Active", null)]);
        Assert.False(h.People[0].Active);
    }

    [Fact]
    public async Task Dialog_mode_edits_the_row_in_a_form_with_every_editable_column()
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Dialog);

        Assert.True(await h.Begin(0, 1, null, "key"));
        var form = h.R.Find("form.bz-data-table-edit-form");
        Assert.Equal(["Name", "Age", "Score", "Active", "Role"],
            form.FindAll("label").Select(l => l.Text.Trim()).Where(t => t.Length > 0));
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]")); // nothing opens in the table itself
        Assert.NotNull(h.R.Find("tbody tr[data-editing]"));

        var age = form.FindAll("input").Single(i => i.Value == "36");
        h.R.Input(age, "37");
        h.R.Dispatch(h.R.Find("form.bz-data-table-edit-form"), new DomEvent("submit"));

        await Task.Yield();
        Assert.Equal(37, h.People[0].Age);
        Assert.Single(h.Edits);
        Assert.False(h.Table.IsEditing(h.People[0]));
        Assert.Contains("formClosed", h.Grid.Invoked);
    }

    [Fact]
    public async Task Begin_and_cancel_from_code()
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Row);

        await h.Table.BeginEditAsync(h.People[2], "Age");
        Assert.True(h.Table.IsEditing(h.People[2]));
        Assert.NotNull(h.R.Find("tbody tr[data-bz-row-index=\"2\"][data-editing]"));
        // The asked-for column's editor is marked for the focus.
        Assert.NotNull(h.R.Find("tr[data-editing]").FindAll("td")[1].Find("[data-bz-cell-editor][data-bz-focus]"));

        await h.Table.CancelEditAsync();
        Assert.False(h.Table.IsEditing(h.People[2]));
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]"));
    }

    [Fact]
    public async Task CommitEditAsync_takes_the_text_the_browser_holds()
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Row);

        await h.Table.BeginEditAsync(h.People[0]);
        h.Grid.Answer("values", "{\"Name\":\"Ana\",\"Age\":\"37\"}");
        Assert.True(await h.Table.CommitEditAsync());

        Assert.Equal(("Ana", 37), (h.People[0].Name, h.People[0].Age));
        Assert.Equal(["Name", "Age"], Assert.Single(h.Edits).Changes.Select(c => c.ColumnKey));
    }

    [Fact]
    public async Task An_edit_does_not_re_sort_the_row_away_until_the_next_sort()
    {
        using var h = EditHost.Standard(sort: new SortState("Name", SortDirection.Ascending));

        await h.Begin(0, 0, null, "key");
        await h.End(true, [("Name", "Zed")]);

        // The row stays where the cursor is.
        Assert.Equal(["Zed", "Bo", "Cy"], h.R.FindAll("tbody tr").Select(tr => CellText(tr.FindAll("td")[0])));

        // A new list from the page sorts again.
        h.Items.Value = h.People.ToList();
        Assert.Equal(["Bo", "Cy", "Zed"], h.R.FindAll("tbody tr").Select(tr => CellText(tr.FindAll("td")[0])));
    }

    [Fact]
    public async Task A_record_replaced_in_answer_to_OnEdit_keeps_its_place_and_shows_its_values()
    {
        Signal<IReadOnlyList<EditPerson>>? items = null;
        var host = EditHost.Standard(sort: new SortState("Name", SortDirection.Ascending), handler: e =>
        {
            // A record would be replaced: here a fresh copy stands in for one.
            var change = e.Changes[0];
            var list = items!.Peek().Select(p => p.Id == change.Item.Id
                ? new EditPerson { Id = p.Id, Name = (string)change.NewValue!, Age = p.Age, Role = p.Role, Code = p.Code }
                : p).ToList();
            items.Value = list;
            return Task.CompletedTask;
        });
        using var h = host;
        items = h.Items;

        await h.Begin(0, 0, null, "key");
        await h.End(true, [("Name", "Zed")]);

        Assert.Equal(["Zed", "Bo", "Cy"], h.R.FindAll("tbody tr").Select(tr => CellText(tr.FindAll("td")[0])));
    }

    [Fact]
    public void An_editable_column_without_a_setter_or_OnEdit_is_a_configuration_error()
    {
        var table = new BzDataTable<EditPerson>
        {
            Items = EditPerson.Sample(),
            ChildColumns = [new BzPropertyColumn<EditPerson, string> { Title = "Name", Property = p => p.Name, Editable = true }],
        };
        var error = Assert.ThrowsAny<Exception>(() => TestHost.Render(table).Dispose());
        Assert.Contains("Handle the table's OnEdit", (error.InnerException ?? error).Message + error.Message);
    }

    [Fact]
    public async Task Row_mode_edits_each_column_with_the_control_its_type_gets()
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Row);

        await h.Begin(0, 0, null, "key");

        Assert.Equal(["text", "number", "number", "checkbox", "select"],
            h.R.FindAll("tr[data-editing] [data-bz-cell-editor]").Select(e => e.GetAttribute("data-bz-cell-editor")));
        Assert.Contains("bz-input", h.R.Find("[data-bz-cell-editor=text] input").GetAttribute("class"));
        Assert.Equal(2, h.R.FindAll("[data-bz-cell-editor=number] .bz-input-number").Count);
        Assert.NotNull(h.R.Find("[data-bz-cell-editor=checkbox] .bz-checkbox"));
        Assert.NotNull(h.R.Find("[data-bz-cell-editor=select] .bz-select-trigger"));
        // Every editing cell keeps its display underneath, hidden: nothing shows beside a control.
        Assert.Equal(5, h.R.FindAll("tr[data-editing] td[data-editing] .bz-table-cell-ghost").Count);
    }

    [Fact]
    public async Task Options_make_a_pick_list_for_any_type()
    {
        using var h = EditHost.Typed();

        await h.Begin(1, 0, "d", "typing");
        Assert.Equal("true", h.R.Find("[data-bz-cell-editor=select] [data-slot=select-trigger]").GetAttribute("aria-expanded"));
        h.R.Click(h.R.FindAll("[role=option]").Single(o => o.Text.Trim() == "Dee"));
        await h.End(true, [("Name", null)]);
        Assert.Equal("Dee", h.People[1].Name);

        // A pasted value must be one of the options.
        await h.Paste(0, 0, "Zed");
        Assert.Equal("Ada", h.People[0].Name);
        Assert.Equal("The Name field must be one of: Ada, Bo, Cy, Dee.", h.Live);
    }

    [Fact]
    public async Task Editor_Switch_shows_a_bool_as_a_switch_that_flips_in_place()
    {
        using var h = EditHost.Typed();

        Assert.Equal("true", h.R.FindAll("tbody tr")[0].FindAll("td")[1].Find("[role=switch]").GetAttribute("aria-checked"));
        Assert.Empty(h.R.FindAll("tbody [role=checkbox]"));

        await h.Toggle(0, 1);
        Assert.False(h.People[0].Active);
        Assert.Equal("false", h.R.FindAll("tbody tr")[0].FindAll("td")[1].Find("[role=switch]").GetAttribute("aria-checked"));
    }

    [Fact]
    public async Task A_date_edits_in_a_date_field_and_a_half_typed_date_is_refused()
    {
        using var h = EditHost.Typed(DataTableEditMode.Row);

        await h.Begin(0, 2, null, "key");
        Assert.NotNull(h.R.Find("[data-bz-cell-editor=date] .bz-input-date"));
        Assert.Equal("2024", h.R.Find("[data-bz-cell-editor=date] input[aria-label=Year]").Value);

        // A date left without a value (a half-typed field reports none) is refused: Joined needs one.
        h.R.Input(h.R.Find("[data-bz-cell-editor=date] input[aria-label=Day]"), "");
        var result = await h.End(true, [("Name", null), ("Active", null), ("Joined", null)]);
        Assert.False(result.Ok);
        Assert.Equal("The Joined field must be a date.", h.R.Find(".bz-table-cell-error").Text);
        Assert.Equal(new DateTime(2024, 1, 15), h.People[0].Joined);

        h.R.Input(h.R.Find("[data-bz-cell-editor=date] input[aria-label=Day]"), "20");
        result = await h.End(true, [("Name", null), ("Active", null), ("Joined", null)]);
        Assert.True(result.Ok);
        Assert.Equal(new DateTime(2024, 1, 20), h.People[0].Joined);
    }

    [Fact]
    public void An_Editor_that_does_not_fit_the_type_is_a_configuration_error()
    {
        var table = new BzDataTable<EditPerson>
        {
            Items = EditPerson.Sample(),
            OnEdit = _ => Task.CompletedTask,
            ChildColumns = [new BzPropertyColumn<EditPerson, string> { Title = "Name", Property = p => p.Name, Editable = true, Editor = DataTableEditor.Number }],
        };
        var error = Assert.ThrowsAny<Exception>(() => TestHost.Render(table).Dispose());
        Assert.Contains("does not fit a String value", (error.InnerException ?? error).Message + error.Message);
    }

    [Fact]
    public void A_type_with_no_built_in_editor_needs_EditorContent()
    {
        var table = new BzDataTable<EditPerson>
        {
            Items = EditPerson.Sample(),
            OnEdit = _ => Task.CompletedTask,
            ChildColumns = [new BzPropertyColumn<EditPerson, List<int>> { Title = "Tags", Property = _ => [], Editable = true }],
        };
        var error = Assert.ThrowsAny<Exception>(() => TestHost.Render(table).Dispose());
        Assert.Contains("Give the column an EditorContent", (error.InnerException ?? error).Message + error.Message);
    }

    [Fact]
    public void Tab_separated_text_round_trips_quoted_cells()
    {
        var rows = TabSeparatedText.Parse("a\t\"b\tc\"\r\n\"say \"\"hi\"\"\"\td\r\n");
        Assert.Equal(2, rows.Count);
        Assert.Equal(["a", "b\tc"], rows[0]);
        Assert.Equal(["say \"hi\"", "d"], rows[1]);
        Assert.Equal("a\t\"b\tc\"\r\n\"say \"\"hi\"\"\"\td", TabSeparatedText.Format(rows));
    }
}
