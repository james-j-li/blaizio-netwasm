using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class PaginationSection
{
    public const string Title = "Pagination";

    public static Node Build()
    {
        var page = new Signal<int>(1);
        const int last = 5;
        return Div(
            new BzPagination
            {
                ChildContent = new Slot(() => new BzPaginationContent
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPaginationItem
                        {
                            ChildContent = new Slot(() => new BzPaginationPrevious
                            {
                                Disabled = new Prop<bool>(() => page.Value == 1),
                                OnClick = () => page.Value--,
                                Attributes = [Id("page-prev")],
                            }),
                        },
                        Each(() => new[] { 1, 2, 3 }, n => n, n => new BzPaginationItem
                        {
                            ChildContent = new Slot(() => new BzPaginationLink
                            {
                                Active = new Prop<bool>(() => page.Value == n),
                                OnClick = () => page.Value = n,
                                Attributes = [Id("page-" + n)],
                                ChildContent = new Slot(() => n.ToString()),
                            }),
                        }.Render()),
                        new BzPaginationItem { ChildContent = new Slot(() => new BzPaginationEllipsis()) },
                        new BzPaginationItem
                        {
                            ChildContent = new Slot(() => new BzPaginationNext
                            {
                                Disabled = new Prop<bool>(() => page.Value == last),
                                OnClick = () => page.Value++,
                                Attributes = [Id("page-next")],
                            }),
                        },
                    }),
                }),
            },
            P(Id("page"), Text(() => page.Value)));
    }
}
