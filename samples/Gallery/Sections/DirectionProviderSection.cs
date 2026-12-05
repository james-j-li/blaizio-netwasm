using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class DirectionProviderSection
{
    public const string Title = "DirectionProvider";

    public static Node Build() =>
        new BzDirectionProvider
        {
            Dir = Direction.Rtl,
            ChildContent = new Slot(() => Div(Class("row"),
                new BzBreadcrumb
                {
                    ChildContent = new Slot(() => new BzBreadcrumbList
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzBreadcrumbItem { ChildContent = new Slot(() => new BzBreadcrumbLink { Href = "#", ChildContent = new Slot(() => "الرئيسية") }) },
                            new BzBreadcrumbSeparator(),
                            new BzBreadcrumbItem { Active = true, ChildContent = new Slot(() => "المكونات") },
                        }),
                    }),
                },
                new BzBadge { ChildContent = new Slot(() => "من اليمين إلى اليسار") })),
            Attributes = [Id("rtl")],
        }.Render();
}
