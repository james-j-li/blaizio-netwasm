using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery;

/// <summary>Every ported component family on one page, with a light/dark switch that goes
/// through <see cref="ThemeService"/> like the ThemeSwitcher does, so both stay in step.</summary>
public sealed class App : Component
{
    protected override Node Build()
    {
        var theme = ThemeService.Current;
        theme.Follow();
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
                        theme.SetTheme(theme.Resolved.Value == "dark" ? "light" : "dark");
                    },
                    ChildContent = new Slot(() => (Content)Text(() => theme.Resolved.Value == "dark" ? "Light" : "Dark")),
                }),
        };
        foreach (var (title, build) in Sections.All.Sections)
        {
            sections.Add(El("section", Attr("data-section", title), H2(Text(title)), build()));
        }

        return Div([Class("gallery"), .. sections]);
    }
}
