using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Ssr;

/// <summary>A few components: a counter button, a dialog and a card. All in the server's HTML; they respond once the app has hydrated.</summary>
public static class HomePage
{
    public static Node Build()
    {
        var count = new Signal<int>(0);
        var open = new Signal<bool>(false);
        return Div(Class("flex flex-col gap-4"),
            H1(Id("title"), Class("text-2xl font-semibold"), "Rendered on the server"),
            P(Class("text-muted-foreground"), "This page arrived as HTML. The buttons work once the WebAssembly app has hydrated it."),
            Div(Class("flex flex-wrap items-center gap-3"),
                new BzButton
                {
                    Attributes = [Id("count")],
                    OnClick = () => count.Value++,
                    ChildContent = new Slot(() => Text(() => "Clicked " + count.Value + " times")),
                },
                new BzDialog
                {
                    Open = open,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDialogTrigger { Variant = ButtonVariant.Outline, Attributes = [Id("open-dialog")], ChildContent = new Slot(() => "Open dialog") },
                        new BzDialogContent
                        {
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzDialogHeader
                                {
                                    ChildContent = new Slot(() => new Content[]
                                    {
                                        new BzDialogTitle { ChildContent = new Slot(() => "A dialog") },
                                        new BzDialogDescription { ChildContent = new Slot(() => "Opened after hydration, by the same component the server rendered.") },
                                    }),
                                },
                                new BzDialogFooter
                                {
                                    ChildContent = new Slot(() => new Content[] { new BzDialogClose { ChildContent = new Slot(() => "Close") } }),
                                },
                            }),
                        },
                    }),
                }),
            new BzCard
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCardHeader { ChildContent = new Slot(() => new Content[] { new BzCardTitle { ChildContent = new Slot(() => "Two modes") } }) },
                    new BzCardContent
                    {
                        ChildContent = new Slot(() => P(
                            "The website is prerendered at publish time (any static host); this sample renders each request on an ASP.NET Core server. The components are the same.")),
                    },
                }),
            });
    }
}
