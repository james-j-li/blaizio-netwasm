using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class BreadcrumbSection
{
    public const string Title = "Breadcrumb";

    public static Node Build()
    {
        var clicks = new Signal<int>(0);
        return Div(
            new BzBreadcrumb
            {
                ChildContent = new Slot(() => new BzBreadcrumbList
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzBreadcrumbItem { ChildContent = new Slot(() => new BzBreadcrumbLink { Href = "#", ChildContent = new Slot(() => "Home") }) },
                        new BzBreadcrumbSeparator(),
                        new BzBreadcrumbItem { ChildContent = new Slot(() => new BzBreadcrumbEllipsis()) },
                        new BzBreadcrumbSeparator(),
                        new BzBreadcrumbItem
                        {
                            ChildContent = new Slot(() => new BzBreadcrumbLink
                            {
                                OnClick = () => clicks.Value++,
                                Attributes = [Id("crumb-button")],
                                ChildContent = new Slot(() => "Components"),
                            }),
                        },
                        new BzBreadcrumbSeparator(),
                        new BzBreadcrumbItem { Active = true, ChildContent = new Slot(() => "Breadcrumb") },
                    }),
                }),
            },
            P(Id("crumb-clicks"), Text(() => clicks.Value)));
    }
}
