using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class NavigationMenuSection
{
    public const string Title = "Navigation Menu";

    public static Node Build()
    {
        var open = new Signal<string?>(null);
        var openViewport = new Signal<string?>(null);
        var last = new Signal<string>("none");
        return Div(
            Div(Class("row"), Style("min-height:15rem;align-items:flex-start"),
                Menu("nav", open, last, viewport: false),
                P(Id("nav-state"), Text(() => "open: " + (string.IsNullOrEmpty(open.Value) ? "none" : open.Value) + ", chose: " + last.Value))),
            Div(Class("row"), Style("min-height:15rem;align-items:flex-start"),
                Menu("navv", openViewport, last, viewport: true),
                P(Id("navv-state"), Text(() => "open: " + (string.IsNullOrEmpty(openViewport.Value) ? "none" : openViewport.Value)))));
    }

    private static Content Menu(string prefix, Signal<string?> open, Signal<string> last, bool viewport)
    {
        Slot T(string s) => new(() => s);
        Content Row(string id, string title, string text) => Li(new BzNavigationMenuLink
        {
            OnClick = () => last.Value = id,
            Attributes = [Attr("href", "#" + prefix + "-" + id), Attr("data-test", prefix + "-" + id), Style("width:14rem;color:inherit;text-decoration:none")],
            ChildContent = new Slot(() => new Content[]
            {
                Div(Style("font-weight:500"), title),
                P(Style("margin:0;color:var(--muted-foreground)"), text),
            }),
        });
        return new BzNavigationMenu
        {
            Value = open,
            Viewport = viewport,
            Attributes = [Attr("data-test", prefix)],
            // The gallery page has no CSS reset: the list and links keep the browser's padding and underline.
            ChildContent = new Slot(() => new BzNavigationMenuList
            {
                Attributes = [Style("margin:0;padding:0;flex-wrap:wrap")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzNavigationMenuItem
                    {
                        Value = "start",
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzNavigationMenuTrigger { Attributes = [Attr("data-test", prefix + "-start")], ChildContent = T("Getting started") },
                            new BzNavigationMenuContent
                            {
                                Attributes = [Attr("data-test", prefix + "-start-content")],
                                ChildContent = new Slot(() => Ul(Style("list-style:none;margin:0;padding:0"),
                                    Row("intro", "Introduction", "Reusable components."),
                                    Row("install", "Installation", "How to add it to an app."))),
                            },
                        }),
                    },
                    new BzNavigationMenuItem
                    {
                        Value = "components",
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzNavigationMenuTrigger { Attributes = [Attr("data-test", prefix + "-components")], ChildContent = T("Components") },
                            new BzNavigationMenuContent
                            {
                                Attributes = [Attr("data-test", prefix + "-components-content")],
                                ChildContent = new Slot(() => Ul(Style("list-style:none;margin:0;padding:0;display:grid;grid-template-columns:1fr 1fr"),
                                    Row("dialog", "Dialog", "A window over the page."),
                                    Row("select", "Select", "Pick from a list."),
                                    Row("menu", "Menu", "A list of commands."))),
                            },
                        }),
                    },
                    new BzNavigationMenuItem
                    {
                        ChildContent = new Slot(() => new BzNavigationMenuLink
                        {
                            OnClick = () => last.Value = "docs",
                            Attributes = [Attr("href", "#" + prefix + "-docs"), Attr("data-test", prefix + "-docs"), Class(NavigationMenuTriggerStyle.Classes), Style("color:inherit;text-decoration:none")],
                            ChildContent = T("Docs"),
                        }),
                    },
                    new BzNavigationMenuArrow(),
                }),
            }),
        };
    }
}
