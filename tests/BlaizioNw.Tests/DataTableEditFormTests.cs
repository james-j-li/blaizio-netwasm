using System.Globalization;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

/// <summary>
/// The Dialog and Drawer forms, the edit-actions column, EditorLabels, typed numbers and the app's
/// wording of refusals: ported from upstream's DataTableEditFormTests, DataTableEditActionsTests,
/// DataTableEditorLabelsTests, DataTableNumberCellTests and DataTableLocalizationTests.
/// </summary>
public class DataTableEditFormTests
{
    private static string Row(int index) => $"tbody tr[data-bz-row-index=\"{index}\"]";

    private static TestElement FormInput(EditHost h, string value) =>
        h.R.FindAll("form.bz-data-table-edit-form input").Single(i => i.Value == value);

    // Name and Age only, as upstream's form tests have it.
    private static EditHost Form(DataTableEditMode mode, SortState? sort = null, Action<BzDataTable<EditPerson>>? configure = null,
        Func<DataTableEditEventArgs<EditPerson>, Task>? handler = null) =>
        EditHost.Standard(mode: mode, sort: sort, handler: handler, configure: table =>
        {
            table.ChildColumns = [.. table.ChildColumns!.Take(2)];
            configure?.Invoke(table);
        });

    // ---- the drawer ----

    [Fact]
    public async Task Drawer_mode_edits_the_row_in_a_sheet_at_the_inline_end_edge()
    {
        using var h = Form(DataTableEditMode.Drawer);

        Assert.True(await h.Begin(1, 1, null, "key"));
        h.R.AdvanceTime(1000);

        var sheet = h.R.Find("[data-slot=sheet-content]");
        Assert.Equal("end", sheet.GetAttribute("data-side"));
        Assert.Contains("w-full", sheet.GetAttribute("class"));
        Assert.Equal("Edit row", h.R.Find("[data-slot=sheet-title]").Text.Trim());
        Assert.NotNull(h.R.Find(".bz-data-table-edit-drawer-body.scrollbar-thin"));
        Assert.NotNull(h.R.Find("[data-slot=sheet-content] form.bz-data-table-edit-form"));
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]"));
        Assert.Equal("1", h.R.Find("tbody tr[data-editing]").GetAttribute("data-bz-row-index"));

        h.R.Input(FormInput(h, "28"), "29");
        h.R.Dispatch(h.R.Find("form.bz-data-table-edit-form"), new DomEvent("submit"));
        await Task.Yield();

        Assert.Equal(29, h.People[1].Age);
        Assert.Single(h.Edits);
        Assert.Empty(h.R.FindAll("tbody tr[data-editing]"));
    }

    [Fact]
    public async Task No_button_in_the_drawers_header_submits_a_form_around_it()
    {
        using var h = Form(DataTableEditMode.Drawer);

        await h.Begin(1, 1, null, "key");

        // Previous, Next and the close button.
        var buttons = h.R.FindAll(".bz-data-table-edit-drawer-actions button");
        Assert.Equal(3, buttons.Count);
        Assert.All(buttons, b => Assert.Equal("button", b.GetAttribute("type")));
    }

    [Fact]
    public async Task Previous_and_Next_save_and_move_in_the_current_order()
    {
        // Sorted by name, descending: Cy, Bo, Ada.
        using var h = Form(DataTableEditMode.Drawer, sort: new SortState("Name", SortDirection.Descending));

        await h.Begin(0, 1, null, "key");
        Assert.True(h.R.Find("button[aria-label='Previous row']").HasAttribute("disabled"));
        Assert.False(h.R.Find("button[aria-label='Next row']").HasAttribute("disabled"));

        h.R.Input(FormInput(h, "51"), "52");
        h.R.Click(h.R.Find("button[aria-label='Next row']"));
        await Task.Yield();

        // Cy saved, Bo open in the same drawer.
        Assert.Equal(52, h.People[2].Age);
        Assert.NotNull(FormInput(h, "28"));
        Assert.Equal("1", h.R.Find("tbody tr[data-editing]").GetAttribute("data-bz-row-index"));
        Assert.True(h.Table.IsEditing(h.People[1]));

        h.R.Click(h.R.Find("button[aria-label='Next row']"));
        await Task.Yield();
        Assert.True(h.Table.IsEditing(h.People[0]));
        Assert.True(h.R.Find("button[aria-label='Next row']").HasAttribute("disabled"));
        Assert.Single(h.Edits); // Bo had no change
    }

    [Fact]
    public async Task An_invalid_value_keeps_the_drawer_on_its_row()
    {
        using var h = Form(DataTableEditMode.Drawer);

        await h.Begin(0, 1, null, "key");
        h.R.Input(FormInput(h, "36"), "13");
        h.R.Click(h.R.Find("button[aria-label='Next row']"));
        await Task.Yield();

        Assert.Contains("Unlucky.", h.R.Find("form.bz-data-table-edit-form").Text);
        Assert.True(h.Table.IsEditing(h.People[0]));
        Assert.Equal(36, h.People[0].Age);
        Assert.Empty(h.Edits);
    }

    // ---- the close guard ----

    [Theory]
    [InlineData(DataTableEditMode.Dialog)]
    [InlineData(DataTableEditMode.Drawer)]
    public async Task Closing_a_changed_form_asks_first(DataTableEditMode mode)
    {
        using var h = Form(mode);

        // A clean form closes at once.
        await h.Begin(0, 1, null, "key");
        h.R.Click(h.R.Find("[data-bz-edit-cancel]"));
        await Task.Yield();
        Assert.False(h.Table.IsEditing(h.People[0]));

        await h.Begin(0, 1, null, "key");
        h.R.Input(FormInput(h, "36"), "40");
        h.R.Click(h.R.Find("[data-bz-edit-cancel]"));
        await Task.Yield();

        // The footer asks instead of closing, and says so to screen readers.
        Assert.True(h.Table.IsEditing(h.People[0]));
        var confirm = h.R.Find(".bz-data-table-edit-confirm");
        Assert.Equal("Discard your changes?", confirm.Find(".bz-data-table-edit-confirm-text").Text);
        Assert.Equal("Discard your changes?", h.Live);
        Assert.Empty(h.R.FindAll("[data-bz-edit-cancel]"));

        // Keep editing: back to the form, the change still there.
        h.R.Click(confirm.FindAll("button").Single(b => b.Text.Trim() == "Keep editing"));
        Assert.Empty(h.R.FindAll(".bz-data-table-edit-confirm"));
        Assert.NotNull(FormInput(h, "40"));

        // Discard: closed, nothing saved.
        h.R.Click(h.R.Find("[data-bz-edit-cancel]"));
        h.R.Click(h.R.FindAll(".bz-data-table-edit-confirm button").Single(b => b.Text.Trim() == "Discard"));
        await Task.Yield();
        Assert.False(h.Table.IsEditing(h.People[0]));
        Assert.Equal(36, h.People[0].Age);
        Assert.Empty(h.Edits);
    }

    [Fact]
    public async Task Your_own_drawer_shares_the_form_context_and_its_guard()
    {
        DataTableEditForm<EditPerson>? last = null;
        using var h = Form(DataTableEditMode.Drawer, configure: table => table.EditDrawerContent = new Slot<DataTableEditForm<EditPerson>>(form =>
        {
            last = form;
            return Div(Class("custom-form"), Attr("data-open", () => form.Open.Value ? "true" : "false"),
                H2(form.Item.Name),
                Span(Class("flags"), Text(() => (form.HasPrevious ? "prev|" : "") + (form.HasNext ? "next|" : "") + (form.ConfirmingDiscard ? "asking" : ""))),
                Button(Class("next"), OnClick(() => _ = form.NextAsync()), "Next"),
                Div(Class("actions"), form.Actions));
        }));

        await h.Begin(0, 0, null, "key");
        Assert.Equal("true", h.R.Find(".custom-form").GetAttribute("data-open"));
        Assert.Empty(h.R.FindAll("[data-slot=sheet-content]")); // no built-in drawer
        Assert.Equal("next|", h.R.Find(".flags").Text);

        var context = last!;
        context.SetValue("Age", 41);
        Assert.True(context.HasChanges);

        // OpenChanged(false) from the surface (Escape, a press outside) asks first; asked again, it keeps editing.
        context.OpenChanged(false);
        await Task.Yield();
        Assert.Equal("next|asking", h.R.Find(".flags").Text);
        Assert.NotNull(h.R.Find(".custom-form .actions .bz-data-table-edit-confirm"));
        last!.OpenChanged(false);
        await Task.Yield();
        Assert.Equal("next|", h.R.Find(".flags").Text);

        // Next saves and moves on.
        h.R.Click(h.R.Find(".next"));
        await Task.Yield();
        Assert.Equal("Bo", h.R.Find(".custom-form h2").Text);
        Assert.Equal(41, h.People[0].Age);
        Assert.Equal("prev|next|", h.R.Find(".flags").Text);

        await last!.DiscardAsync();
        Assert.Equal("false", h.R.Find(".custom-form").GetAttribute("data-open"));
    }

    [Fact]
    public async Task Your_own_dialog_gets_the_same_form_context()
    {
        DataTableEditForm<EditPerson>? last = null;
        using var h = Form(DataTableEditMode.Dialog, configure: table => table.EditDialogContent = new Slot<DataTableEditForm<EditPerson>>(form =>
        {
            last = form;
            return Div(Class("custom-form"), H2(form.Item.Name));
        }));

        await h.Begin(1, 0, null, "key");

        Assert.Equal("Bo", h.R.Find(".custom-form h2").Text);
        Assert.Empty(h.R.FindAll("[role=dialog]"));
        Assert.Equal(["Name", "Age"], last!.ColumnKeys);
    }

    [Fact]
    public async Task A_form_never_opens_a_popup_or_takes_typed_text()
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Dialog);

        await h.Begin(0, 4, "a", "typing", popup: true);

        Assert.Equal("false", h.R.Find("form.bz-data-table-edit-form [data-slot=select-trigger]").GetAttribute("aria-expanded"));
        Assert.NotNull(FormInput(h, "Ada"));
    }

    [Fact]
    public async Task In_row_mode_only_the_editor_the_edit_started_in_gets_the_typed_text()
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Row);

        await h.Begin(0, 0, "Z", "typing");

        var editing = h.R.Find("tr[data-editing]");
        Assert.Equal("Z", editing.FindAll("td")[0].Find("input").Value);
        Assert.Equal("36", editing.FindAll("td")[1].Find("input").Value);
    }

    // ---- the edit-actions column ----

    private static EditHost Actions(DataTableEditMode mode = DataTableEditMode.Row, Func<DataTableEditEventArgs<EditPerson>, Task>? handler = null) =>
        Form(mode, handler: handler, configure: table => table.ChildColumns = [.. table.ChildColumns!, new BzEditActionsColumn<EditPerson> { EditLabel = "Change" }]);

    [Fact]
    public async Task Each_row_gets_Edit_and_the_editing_row_Save_and_Cancel()
    {
        using var h = Actions();

        // An icon button per row, named by its label; the header names the column for screen readers.
        Assert.Equal(3, h.R.FindAll("button[aria-label=Change]").Count);
        Assert.Equal("Actions", h.R.FindAll("thead th").Last().Find(".sr-only").Text);
        Assert.All(h.R.FindAll("tbody td.bz-table-edit-actions-cell"), td => Assert.True(td.HasAttribute("data-bz-edit-actions")));

        h.R.Click(h.R.Find($"{Row(1)} button[aria-label=Change]"));
        await Task.Yield();

        Assert.True(h.Table.IsEditing(h.People[1]));
        Assert.NotEmpty(h.R.FindAll($"{Row(1)} [data-bz-cell-editor]"));
        Assert.NotNull(h.R.Find($"{Row(1)} button[aria-label=Save]"));
        Assert.NotNull(h.R.Find($"{Row(1)} button[aria-label=Cancel]"));
        Assert.Empty(h.R.FindAll($"{Row(1)} button[aria-label=Change]"));
        Assert.NotNull(h.R.Find($"{Row(0)} button[aria-label=Change]"));

        h.R.Click(h.R.Find($"{Row(1)} button[aria-label=Cancel]"));
        await Task.Yield();

        Assert.False(h.Table.IsEditing(h.People[1]));
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]"));
        Assert.Empty(h.Edits);
    }

    [Fact]
    public async Task In_Row_mode_both_sets_share_the_cell_so_it_has_room_for_Save_and_Cancel_from_the_start()
    {
        using var h = Actions();
        string Sets(TestElement row) => string.Join(" | ", row.FindAll(".bz-table-edit-actions-set").Select(set =>
            (set.HasAttribute("inert") && set.HasAttribute("data-hidden") ? "hidden:" : "shown:") +
            string.Join(",", set.FindAll("button").Select(b => b.GetAttribute("aria-label") ?? "-"))));

        Assert.Equal("shown:Change | hidden:-,-", Sets(h.R.Find(Row(1))));

        h.R.Click(h.R.Find($"{Row(1)} button[aria-label=Change]"));
        await Task.Yield();

        Assert.Equal("hidden:- | shown:Save,Cancel", Sets(h.R.Find(Row(1))));
        Assert.Equal("shown:Change | hidden:-,-", Sets(h.R.Find(Row(0))));
    }

    [Fact]
    public void Dialog_mode_never_shows_Save_and_Cancel_in_the_row()
    {
        using var dialog = Actions(DataTableEditMode.Dialog);
        Assert.Empty(dialog.R.FindAll(".bz-table-edit-actions-set"));
        Assert.NotNull(dialog.R.Find($"{Row(0)} .bz-table-edit-actions button[aria-label=Change]"));
    }

    [Fact]
    public async Task Save_commits_the_row_with_the_text_its_editors_hold()
    {
        using var h = Actions();
        h.Grid.Answer("values", "{\"Name\":\"Bea\",\"Age\":\"29\"}");

        h.R.Click(h.R.Find($"{Row(1)} button[aria-label=Change]"));
        await Task.Yield();
        h.R.Click(h.R.Find($"{Row(1)} button[aria-label=Save]"));
        await Task.Yield();

        Assert.Equal(("Bea", 29), (h.People[1].Name, h.People[1].Age));
        Assert.Equal(["Name", "Age"], Assert.Single(h.Edits).Changes.Select(c => c.ColumnKey));
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]"));
    }

    [Fact]
    public async Task Save_spins_and_both_buttons_wait_while_OnEdit_runs()
    {
        var save = new TaskCompletionSource();
        using var h = Actions(handler: _ => save.Task);
        h.Grid.Answer("values", "{\"Name\":\"Bea\"}");

        h.R.Click(h.R.Find($"{Row(1)} button[aria-label=Change]"));
        await Task.Yield();
        h.R.Click(h.R.Find($"{Row(1)} button[aria-label=Save]"));
        await Task.Yield();

        Assert.Equal("true", h.R.Find($"{Row(1)} button[aria-label=Save]").GetAttribute("aria-busy"));
        Assert.True(h.R.Find($"{Row(1)} button[aria-label=Save]").HasAttribute("disabled"));
        Assert.True(h.R.Find($"{Row(1)} button[aria-label=Cancel]").HasAttribute("disabled"));

        save.SetResult();
        await Task.Yield();
        Assert.Empty(h.R.FindAll("[data-bz-cell-editor]"));
        Assert.Equal("Bea", h.People[1].Name);
    }

    [Fact]
    public void The_column_is_hidden_in_Cell_mode()
    {
        using var h = Actions(DataTableEditMode.Cell);
        Assert.Empty(h.R.FindAll("button[aria-label=Change]"));
        Assert.Equal(2, h.R.FindAll("thead th").Count);
    }

    [Fact]
    public async Task In_Dialog_mode_Edit_opens_the_form()
    {
        using var h = Actions(DataTableEditMode.Dialog);

        h.R.Click(h.R.Find($"{Row(2)} button[aria-label=Change]"));
        await Task.Yield();

        Assert.True(h.Table.IsEditing(h.People[2]));
        Assert.NotNull(FormInput(h, "Cy"));
    }

    [Fact]
    public void EditOnClick_reaches_the_grid_script()
    {
        using var h = EditHost.Standard(configure: t => t.EditOnClick = true);
        Assert.Contains("\"editOnClick\":true", h.Grid.Args.ToJson());
    }

    [Fact]
    public void Cells_of_an_editable_table_name_their_group_and_Cell_mode_tints_the_hovered_one()
    {
        using var h = EditHost.Standard();
        Assert.Contains("group/table-cell", h.R.Find("tbody td").GetAttribute("class"));
        Assert.Contains("bz-table-body-hover", h.R.Find("tbody").GetAttribute("class"));
    }

    [Fact]
    public void Row_mode_does_not_tint_the_hovered_cell()
    {
        using var row = EditHost.Standard(mode: DataTableEditMode.Row);
        Assert.Contains("group/table-cell", row.R.Find("tbody td").GetAttribute("class"));
        Assert.DoesNotContain("bz-table-body-hover", row.R.Find("tbody").GetAttribute("class") ?? "");
    }

    // ---- EditorLabels ----

    [Fact]
    public async Task The_date_editor_speaks_English_without_EditorLabels()
    {
        using var h = EditHost.Typed(DataTableEditMode.Row);
        await h.Begin(0, 2, null, "key");

        Assert.NotNull(h.R.Find("[data-bz-cell-editor=date] input[aria-label=Day]"));
        Assert.NotNull(h.R.Find("[data-bz-cell-editor=date] button[aria-label='Open calendar']"));
    }

    [Fact]
    public async Task EditorLabels_words_the_date_editor_and_a_partial_set_keeps_English_for_the_rest()
    {
        using var h = EditHost.Typed(DataTableEditMode.Row);
        h.Table.EditorLabels = new DataTableEditorLabels { Day = "Tag", Year = "Jahr" };
        await h.Begin(0, 2, null, "key");

        Assert.NotNull(h.R.Find("[data-bz-cell-editor=date] input[aria-label=Tag]"));
        Assert.NotNull(h.R.Find("[data-bz-cell-editor=date] input[aria-label=Jahr]"));
        Assert.NotNull(h.R.Find("[data-bz-cell-editor=date] input[aria-label=Month]"));
    }

    // ---- typed numbers ----

    [Theory]
    [InlineData("en-US", "1.5", 1.5)]
    [InlineData("de-DE", "1.5", 1.5)]
    [InlineData("de-DE", "1,5", 1.5)]
    [InlineData("fr-FR", "2.25", 2.25)]
    public async Task A_typed_dot_is_the_decimal_point_in_every_culture(string culture, string text, double expected)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            using var h = Rates();
            await h.Begin(0, 0, null, "key");
            Assert.True((await h.End(true, [("Rate", text)])).Ok);
            Assert.Equal(expected, h.People[0].Rate);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public async Task A_whole_number_cell_refuses_a_fraction_instead_of_reading_it_as_grouping()
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            using var h = EditHost.Standard();
            await h.Begin(0, 1, null, "key");
            Assert.False((await h.End(true, [("Age", "1.5")])).Ok);
            Assert.Equal(36, h.People[0].Age);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    private static EditHost Rates() => EditHost.Standard(configure: t => t.ChildColumns =
        [new BzPropertyColumn<EditPerson, double> { Title = "Rate", Property = p => p.Rate, Setter = (p, v) => p.Rate = v, Editable = true }]);

    // ---- the app's words ----

    [Fact]
    public async Task Refused_values_are_worded_by_the_app()
    {
        using var h = EditHost.Standard(configure: t => t.EditParseErrorMessage = e => $"{e.Field}: keine Zahl.");

        await h.Begin(0, 1, null, "key");
        await h.End(true, [("Age", "abc")]);

        Assert.Equal("Age: keine Zahl.", h.R.Find(".bz-table-cell-error").Text);
    }

    [Fact]
    public async Task Refused_saves_and_discarded_edits_are_worded_by_the_app()
    {
        using var h = EditHost.Standard(
            handler: e =>
            {
                e.Reject();
                return Task.CompletedTask;
            },
            configure: t =>
            {
                t.EditRejectedMessage = "Nicht gespeichert.";
                t.EditDiscardedMessage = "Verworfen.";
            });

        await h.Begin(0, 0, null, "key");
        await h.End(true, [("Name", "Zoe")]);
        Assert.Equal("Nicht gespeichert.", h.Live);

        await h.Begin(0, 1, null, "key");
        await h.End(true, [("Age", "abc")], discardOnError: true);
        Assert.Equal("The Age field must be a number. Verworfen.", h.Live);
    }

    [Theory]
    [InlineData(DataTableEditMode.Dialog, false, "Close")]
    [InlineData(DataTableEditMode.Dialog, true, "Schließen")]
    [InlineData(DataTableEditMode.Drawer, false, "Close")]
    [InlineData(DataTableEditMode.Drawer, true, "Schließen")]
    public async Task The_forms_close_button_takes_the_apps_name(DataTableEditMode mode, bool localized, string name)
    {
        using var h = Form(mode, configure: t =>
        {
            if (localized) t.EditFormCloseLabel = "Schließen";
        });
        await h.Begin(0, 0, null, "key");
        var selector = mode == DataTableEditMode.Dialog ? ".bz-dialog-close .sr-only" : ".bz-data-table-edit-drawer-actions .sr-only";
        Assert.Equal(name, h.R.Find(selector).Text.Trim());
    }

    [Theory]
    [InlineData(false, "None")]
    [InlineData(true, "Keine")]
    public async Task A_nullable_enums_blank_option_takes_the_apps_label(bool localized, string label)
    {
        using var h = EditHost.Standard(mode: DataTableEditMode.Row, configure: t => t.ChildColumns =
        [
            new BzPropertyColumn<EditPerson, EditRole?>
            {
                Title = "Role", Property = p => p.Role, Setter = (p, v) => p.Role = v ?? EditRole.Member, Editable = true,
                NoneLabel = localized ? "Keine" : "None",
            },
        ]);
        await h.Begin(0, 0, null, "key", popup: true);
        Assert.Contains(h.R.FindAll("[role=option]"), o => o.Text.Trim() == label);
    }
}
