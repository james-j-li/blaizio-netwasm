using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ToggleSection
{
    public const string Title = "Toggle";

    public static Node Build() => Div(Class("row"),
        new BzToggle { Attributes = [Id("toggle"), Attr("aria-label", "Bold")], ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Check }) },
        new BzToggle { Variant = ToggleVariant.Outline, ChildContent = new Slot(() => "Italic") },
        new BzToggle { Size = ToggleSize.Sm, DefaultPressed = true, ChildContent = new Slot(() => "Small") },
        new BzToggle { Size = ToggleSize.Lg, Disabled = true, ChildContent = new Slot(() => "Disabled") });
}
