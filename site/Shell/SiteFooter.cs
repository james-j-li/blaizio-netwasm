using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Site;

public static class SiteFooter
{
    public static Node Build() =>
        Footer(Class("mt-auto border-t border-border"),
            Div(Class("mx-auto flex max-w-7xl flex-col gap-2 px-4 py-8 text-sm text-muted-foreground sm:flex-row sm:items-center sm:justify-between sm:px-6"),
                P(Class("m-0"),
                    "A port of ", A(Href(Links.Upstream), Class("font-medium text-foreground underline-offset-4 hover:underline"), "Blaizio"),
                    " to ", A(Href(Links.NetWasmUi), Class("font-medium text-foreground underline-offset-4 hover:underline"), "NetWasm.UI"),
                    ". MIT licensed."),
                P(Class("m-0"), "This site is built with BlaizioNw: C# compiled to WebAssembly.")));
}
