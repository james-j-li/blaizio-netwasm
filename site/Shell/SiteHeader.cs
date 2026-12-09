using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Routing;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>The sticky top bar: logo, sections, search (Ctrl/Cmd+K), theme, and a menu sheet on a phone.</summary>
public sealed class SiteHeader : Component
{
    protected override Node Build()
    {
        var searchOpen = new Signal<bool>(false);
        var menuOpen = new Signal<bool>(false);
        // A link chosen in the menu sheet navigates; the sheet closes with the route change.
        _ = new Effect(() =>
        {
            _ = Router.Current?.Path.Value;
            menuOpen.Value = false;
        });

        return Header(Class("sticky top-0 z-40 border-b border-border bg-background/85 backdrop-blur"),
            Div(Class("mx-auto flex h-14 max-w-7xl items-center gap-3 px-4 sm:px-6"),
                MenuSheet(menuOpen),
                Logo(),
                // The full navigation from lg up; below that, the menu sheet. GitHub as a word only from xl
                // (the icon on the right is always there), so the bar fits at 1024 px.
                Nav(Class("ms-4 hidden items-center gap-1 text-sm whitespace-nowrap lg:flex"), Attr("aria-label", "Main"),
                    NavItem("/components", "Components"),
                    NavItem("/scheduler", "Scheduler"),
                    NavItem("/plot", "Plot"),
                    NavItem("/grid", "Data Grid"),
                    NavItem("/examples/dashboard", "Example app"),
                    NavItem("/examples/erp", "ERP"),
                    A(Href(Links.Repository), Attr("target", "_blank"), Attr("rel", "noopener"),
                        Class("hidden rounded-md px-3 py-1.5 text-muted-foreground transition-colors hover:text-foreground xl:inline-flex"), "GitHub")),
                Div(Class("ms-auto flex items-center gap-2"),
                    SearchButton(searchOpen),
                    A(Href(Links.Repository), Attr("target", "_blank"), Attr("rel", "noopener"), Attr("aria-label", "GitHub repository"),
                        Class("inline-flex size-9 items-center justify-center rounded-md text-muted-foreground hover:bg-accent hover:text-foreground"),
                        new BzIcon { Icon = SiteIcons.Github, Attributes = [Class("size-5")] }),
                    new BzThemeToggle())),
            new SearchDialog(searchOpen));
    }

    public static Node Logo() =>
        Link("/", Class("flex items-center gap-2 font-semibold tracking-tight"), Attr("aria-label", "BlaizioNw home"),
            Span(Class("flex size-7 items-center justify-center rounded-lg bg-primary text-sm font-bold text-primary-foreground"), Attr("aria-hidden", "true"), "B"),
            Span("BlaizioNw"));

    private static Node NavItem(string href, string label) =>
        Link(href, Class(() => "rounded-md px-3 py-1.5 transition-colors hover:text-foreground " +
                (Router.Current is { } r && r.IsActive(href) ? "text-foreground" : "text-muted-foreground")),
            label);

    private static Node SearchButton(Signal<bool> open) =>
        new BzButton
        {
            Variant = ButtonVariant.Outline,
            Attributes = [Id("site-search"), Class("h-9 w-9 justify-center px-0 text-muted-foreground sm:w-60 sm:justify-start sm:px-3 lg:w-48 xl:w-60"), Attr("aria-label", "Search components")],
            OnClick = () => open.Value = true,
            ChildContent = new Slot(() => new Content[]
            {
                new BzIcon { Icon = BzGlyphs.Search, Attributes = [Class("size-4")] },
                Span(Class("hidden sm:inline"), "Search components..."),
                // The shortcut hint only where the button is wide enough for it (not at lg, beside the full nav).
                Span(Class("ms-auto hidden sm:inline-flex lg:hidden xl:inline-flex"), new BzKbd { Key = "mod+k", OnTrigger = () => open.Value = true }),
            }),
        }.Render();

    /// <summary>On a phone the sections and every component are in a sheet from the start edge.</summary>
    private static Node MenuSheet(Signal<bool> open) =>
        Div(Class("lg:hidden"),
            new BzSheet
            {
                Open = open,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSheetTrigger
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.Icon,
                        Attributes = [Id("site-menu"), Attr("aria-label", "Open menu")],
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Menu2, Attributes = [Class("size-5")] }),
                    },
                    new BzSheetContent
                    {
                        Side = PanelSide.Start,
                        Attributes = [Class("w-72 overflow-y-auto")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSheetHeader { ChildContent = new Slot(() => new BzSheetTitle { ChildContent = new Slot(() => "BlaizioNw") }) },
                            Div(Class("px-4 pb-6"),
                                Link("/", Class("block rounded-md px-2 py-1.5 text-sm hover:bg-accent"), "Home"),
                                Link("/components", Class("block rounded-md px-2 py-1.5 text-sm hover:bg-accent"), "All components"),
                                Link("/scheduler", Class("block rounded-md px-2 py-1.5 text-sm hover:bg-accent"), "Scheduler"),
                                Link("/plot", Class("block rounded-md px-2 py-1.5 text-sm hover:bg-accent"), "Plot"),
                                Link("/grid", Class("block rounded-md px-2 py-1.5 text-sm hover:bg-accent"), "Data Grid"),
                                Link("/examples/dashboard", Class("block rounded-md px-2 py-1.5 text-sm hover:bg-accent"), "Example app"),
                                Link("/examples/erp", Class("block rounded-md px-2 py-1.5 text-sm hover:bg-accent"), "ERP example"),
                                ComponentNav.Build()),
                        }),
                    },
                }),
            });
}
