using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class InputTextSection
{
    public const string Title = "Input Text";

    public static Node Build()
    {
        var name = new Signal<string>("");
        var search = new Signal<string>("");
        return Div(Class("row"),
            Div(Style("width:16rem"),
                new BzInputText { Value = name, Placeholder = "Your name", Attributes = [Id("text-name")] },
                P(Id("text-echo"), Style("font-size:.8125rem;margin:.5rem 0 0"), Text(() => "Hello, " + name.Value))),
            Div(Style("width:16rem"),
                new BzInputText
                {
                    Value = search, DebounceDelay = 300, Type = "search", Placeholder = "Debounced 300 ms",
                    Attributes = [Id("text-debounced")],
                },
                P(Id("text-debounced-echo"), Style("font-size:.8125rem;margin:.5rem 0 0"), Text(() => "Search: " + search.Value))),
            Div(Style("width:16rem"), new BzInputText { Disabled = true, DefaultValue = "Disabled" }),
            Div(Style("width:16rem"), new BzInputText { Rows = 3, Placeholder = "A textarea that grows" }));
    }
}
