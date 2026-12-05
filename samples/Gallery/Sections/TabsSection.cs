using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class TabsSection
{
    public const string Title = "Tabs";

    public static Node Build() => Div(Class("row"), Style("align-items:flex-start"),
        Tabs("tabs", TabsListVariant.Default),
        Tabs("tabs-line", TabsListVariant.Line));

    private static Node Tabs(string id, TabsListVariant variant) => Div(Style("width:20rem"),
        new BzTabs
        {
            DefaultValue = "account",
            Attributes = [Id(id)],
            ChildContent = new Slot(() => new Content[]
            {
                new BzTabsList
                {
                    Variant = variant,
                    AriaLabel = "Settings",
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzTabsTrigger { Value = "account", ChildContent = new Slot(() => "Account") },
                        new BzTabsTrigger { Value = "password", ChildContent = new Slot(() => "Password") },
                        new BzTabsTrigger { Value = "billing", Disabled = true, ChildContent = new Slot(() => "Billing") },
                    }),
                },
                new BzTabsContent { Value = "account", ChildContent = new Slot(() => P(Style("padding:.5rem;font-size:.875rem"), "Change your name and email.")) },
                new BzTabsContent { Value = "password", ChildContent = new Slot(() => P(Style("padding:.5rem;font-size:.875rem"), "Change your password.")) },
            }),
        });
}
