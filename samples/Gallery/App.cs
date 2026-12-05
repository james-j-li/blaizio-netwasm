using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery;

/// <summary>Every ported component family on one page, with a light/dark switch.</summary>
public sealed class App : Component
{
    protected override Node Build()
    {
        var dark = new Signal<bool>(false);
        var sections = new List<Content>
        {
            H1(Text("BlaizioNw gallery")),
            Div(Class("row"),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Attributes = [Id("theme")],
                    OnClick = () =>
                    {
                        dark.Value = !dark.Value;
                        ThemeJs.Set(dark.Value);
                    },
                    ChildContent = new Slot(() => Text(() => dark.Value ? "Light" : "Dark")),
                }),
        };
        foreach (var (title, build) in Sections.All.Sections)
        {
            sections.Add(El("section", Attr("data-section", title), H2(Text(title)), build()));
        }

        return Div([Class("gallery"), .. sections]);
    }
}
