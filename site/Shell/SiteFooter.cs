using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Site;

public static class SiteFooter
{
    private const string LinkClass = "font-medium text-foreground underline-offset-4 hover:underline";

    public static Node Build() =>
        Footer(Class("mt-auto border-t border-border"),
            Div(Class("mx-auto flex max-w-7xl flex-col gap-2 px-4 py-8 text-sm text-muted-foreground sm:px-6"),
                P(Class("m-0"),
                    "Special thanks to ", A(Href(Links.NetWasmUi), Class(LinkClass), "NetWasm.UI"),
                    " and its creator ", A(Href(Links.NetWasmUiCreator), Class(LinkClass), "matengo"),
                    ", the framework this runs on, and to ", A(Href(Links.Upstream), Class(LinkClass), "Blaizio"),
                    " and its contributors, whose components, design and styling this port brings to NetWasm.UI."),
                P(Class("m-0"), "MIT licensed. This site is built with BlaizioNw: C# compiled to WebAssembly.")));
}
