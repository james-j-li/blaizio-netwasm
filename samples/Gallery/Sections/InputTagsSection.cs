using System.Collections.Generic;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class InputTagsSection
{
    public const string Title = "Input Tags";

    public static Node Build()
    {
        var tags = new Signal<IReadOnlyList<string>>(["design", "wasm"]);
        return Div(Class("row"),
            Div(Style("width:22rem"),
                new BzInputTags { Values = tags, Label = "Tags", Placeholder = "Add a tag...", Attributes = [Id("tags")] },
                P(Id("tags-echo"), Style("font-size:.8125rem;margin:.5rem 0 0"), Text(() => "Tags: " + string.Join("|", tags.Value)))),
            Div(Style("width:22rem"),
                new BzInputTags { DefaultValues = ["read", "only"], Disabled = true, Label = "Disabled tags" }));
    }
}
