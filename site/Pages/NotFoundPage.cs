using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Site;

public static class NotFoundPage
{
    public static Node Build()
    {
        SiteJs.SetTitle("Not found - BlaizioNw");
        return Main(Class("mx-auto flex max-w-md flex-1 flex-col items-center justify-center gap-4 px-6 py-24 text-center"),
            P(Class("m-0 text-sm font-medium text-muted-foreground"), "404"),
            H1(Class("m-0 text-2xl font-bold"), "This page does not exist"),
            P(Class("m-0 text-muted-foreground"), "It may have moved. Every component is listed on the components page."),
            new BzButton
            {
                RenderAs = new Slot<BlaizioNw.BzRenderProps>(p => Link("/components", Spread(p.Attributes), "Browse components")),
            }.Render());
    }
}
