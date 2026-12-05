using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ToggleGroupSection
{
    public const string Title = "Toggle Group";

    public static Node Build() => Div(Class("row"),
        new BzToggleGroup
        {
            SelectionMode = SelectionMode.Multiple,
            Variant = ToggleVariant.Outline,
            Attributes = [Id("toggle-group"), Attr("aria-label", "Text style")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzToggleGroupItem { Value = "bold", ChildContent = new Slot(() => "B") },
                new BzToggleGroupItem { Value = "italic", ChildContent = new Slot(() => "I") },
                new BzToggleGroupItem { Value = "underline", ChildContent = new Slot(() => "U") },
            }),
        },
        new BzToggleGroup
        {
            SelectionMode = SelectionMode.Single,
            DefaultValue = "left",
            Spacing = 2,
            Attributes = [Attr("aria-label", "Alignment")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzToggleGroupItem { Value = "left", ChildContent = new Slot(() => "Left") },
                new BzToggleGroupItem { Value = "center", ChildContent = new Slot(() => "Center") },
                new BzToggleGroupItem { Value = "right", ChildContent = new Slot(() => "Right") },
            }),
        });
}
