// Port of Blaizio.Ui/Components/Table/BzEditActionsColumn.razor. A column object like the others
// (ChildColumns): the table hands it its rows. Both button sets are built once per row and follow the
// row's edit through signals; in Row mode the set not in use stays in the cell, invisible and inert,
// as upstream's does, so the column keeps the wider set's width.
using System;
using System.Threading.Tasks;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Per-row edit buttons for a <see cref="BzDataTable{TItem}"/> whose rows edit as a whole (EditMode
/// Row, Dialog or Drawer; the column stays hidden in Cell mode and in a table with nothing editable):
/// <c>new BzEditActionsColumn&lt;Person&gt; { Pinned = DataTablePin.End }</c>. Idle, each row shows
/// Edit. In Row mode the row being edited shows Save and Cancel instead; in Dialog and Drawer modes
/// Edit opens the row's form. The buttons are icon buttons named by their labels
/// (<see cref="EditLabel"/>, <see cref="SaveLabel"/>, <see cref="CancelLabel"/>) with a tooltip each.
/// <see cref="ChildContent"/> replaces them and receives <see cref="DataTableEditActions{TItem}"/>
/// (Item, IsEditing, Busy, BeginAsync, SaveAsync, CancelAsync). Either way the cell's controls
/// belong to the row's edit: a press on Save or Cancel keeps the editors open until its click runs,
/// and Tab from the row's last editor reaches them.
/// </summary>
/// <typeparam name="TItem">The row data type.</typeparam>
public sealed class BzEditActionsColumn<TItem> : BzColumnBase<TItem>
{
    /// <summary>
    /// Your own buttons in place of the built-in ones, with the row's edit actions as the context.
    /// The columns keep their widths while a row edits: when your buttons change while the row
    /// edits, give the cell room for the wider set from the start (the built-in buttons stack both
    /// sets in one grid cell, the one not in use invisible and inert).
    /// </summary>
    public Slot<DataTableEditActions<TItem>>? ChildContent { get; set; }

    /// <summary>The name and tooltip of the button that opens a row's edit. Defaults to "Edit".</summary>
    public string EditLabel { get; set; } = "Edit";

    /// <summary>The name and tooltip of the button that saves a row being edited (Row mode). Defaults to "Save".</summary>
    public string SaveLabel { get; set; } = "Save";

    /// <summary>The name and tooltip of the button that cancels a row being edited (Row mode). Defaults to "Cancel".</summary>
    public string CancelLabel { get; set; } = "Cancel";

    /// <summary>
    /// The header's text for screen readers, shown to no one else, when the column has no
    /// <c>Title</c> or <c>HeaderContent</c>. Defaults to "Actions".
    /// </summary>
    public string HeaderLabel { get; set; } = "Actions";

    internal override bool HoldsEditActions => true;

    internal override bool RowEditsOnly => true;

    // As narrow as its buttons.
    internal override string? FrameClass => "bz-table-edit-actions-cell";

    internal override string? FallbackKey => "actions";

    // Without a Title or HeaderContent, the header names the column for screen readers only.
    internal override Slot? HeaderFragment =>
        HeaderContent ?? (string.IsNullOrEmpty(Title) ? new Slot(() => Span(Class("sr-only"), HeaderLabel)) : null);

    private protected override Content RenderCell(TItem item, DataTableCellState state)
    {
        if (Grid is null) return Spread();
        var actions = new DataTableEditActions<TItem>(Grid, item);
        return ChildContent is { } custom ? custom.With(actions) : RenderButtons(actions);
    }

    private protected override bool CanSort => false;

    private protected override int CompareCore(TItem a, TItem b) => 0;

    private protected override string? GetTextCore(TItem item) => null;

    private protected override bool HasText => false;

    // Row mode, while the row edits: Save and Cancel. Otherwise Edit (which opens the form in Dialog
    // and Drawer modes). In Row mode both sets share one grid cell, the set not in use invisible and
    // inert: the columns keep their widths while a row edits, so the column is as wide as Save and
    // Cancel from the start (a lone Edit would leave them no room).
    private Node RenderButtons(DataTableEditActions<TItem> actions)
    {
        var align = Align is "center" or "end" ? Attr("data-align", Align) : Spread();
        if (actions.Mode != DataTableEditMode.Row)
        {
            return Div(Class("bz-table-edit-actions"), align,
                RenderButton(EditLabel, BzGlyphs.Pencil, () => false, () => false, () => actions.BeginAsync()));
        }

        return Div(Class("bz-table-edit-actions"), align,
            Div(Class("bz-table-edit-actions-set"),
                Attr("data-hidden", () => actions.IsEditing ? "" : null),
                Attr("inert", () => actions.IsEditing ? "" : null),
                // Hidden while the row edits: out of the tab order, so the grid's Tab passes it by.
                When(() => actions.IsEditing,
                    () => RenderPlaceholder(BzGlyphs.Pencil),
                    () => RenderButton(EditLabel, BzGlyphs.Pencil, () => false, () => false, () => actions.BeginAsync()))),
            Div(Class("bz-table-edit-actions-set"),
                Attr("data-hidden", () => actions.IsEditing ? null : ""),
                Attr("inert", () => actions.IsEditing ? null : ""),
                When(() => actions.IsEditing,
                    () => Contents.Of([], new Slot(() => new Content[]
                    {
                        RenderButton(SaveLabel, BzGlyphs.Check, () => actions.Busy, () => actions.Busy, actions.SaveAsync),
                        RenderButton(CancelLabel, BzGlyphs.X, () => actions.Busy, () => false, actions.CancelAsync),
                    })),
                    () => Contents.Of([], new Slot(() => new Content[] { RenderPlaceholder(BzGlyphs.Check), RenderPlaceholder(BzGlyphs.X) })))));
    }

    // 44px on a touch screen, the height of a row there.
    private const string TouchSize = "pointer-coarse:size-11";

    // The set not in use: the same buttons, only holding their room (no name, no tooltip, no action;
    // the set around them is inert and invisible).
    private static Node RenderPlaceholder(Icon icon) => new BzButton
    {
        Variant = ButtonVariant.Ghost,
        Size = ButtonSize.IconSm,
        Attributes = [Class(TouchSize), Attr("tabindex", "-1")],
        ChildContent = new Slot(() => new BzIcon { Icon = icon }),
    }.Render();

    // An icon button named by its label, with the label as its tooltip. A busy Save turns its check
    // into a spinning loader.
    private static Node RenderButton(string label, Icon icon, Func<bool> disabled, Func<bool> busy, Func<Task> action) => new BzTooltip
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzTooltipTrigger
            {
                RenderAs = new Slot<BzRenderProps>(trigger => new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    Disabled = new Prop<bool>(disabled),
                    OnClick = () => _ = action(),
                    Attributes =
                    [
                        Class(TouchSize),
                        Attr("aria-label", label),
                        Attr("aria-busy", () => busy() ? "true" : null),
                        Splat(trigger.Attributes),
                    ],
                    ChildContent = new Slot(() => When(busy,
                        () => new BzIcon { Icon = BzGlyphs.Loader2, Attributes = [Class("animate-spin")] }.Render(),
                        () => new BzIcon { Icon = icon }.Render())),
                }),
            },
            new BzTooltipContent { ChildContent = new Slot(() => new Content[] { label, new BzTooltipArrow() }) },
        }),
    }.Render();
}
