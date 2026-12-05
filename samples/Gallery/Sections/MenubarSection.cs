using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class MenubarSection
{
    public const string Title = "Menubar";

    public static Node Build()
    {
        var open = new Signal<string?>(null);
        var last = new Signal<string>("none");
        var zoom = new Signal<string?>("100");
        Slot T(string s) => new(() => s);
        return Div(Class("row"),
            new BzMenubar
            {
                Value = open,
                AriaLabel = "Application",
                Attributes = [Id("menubar")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzMenubarMenu
                    {
                        Value = "file",
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzMenubarTrigger { Attributes = [Attr("data-test", "mb-file")], ChildContent = T("File") },
                            new BzMenubarContent
                            {
                                Attributes = [Attr("data-test", "mb-file-content")],
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzMenubarItem { OnSelect = _ => last.Value = "new-tab", ChildContent = new Slot(() => new Content[] { "New Tab", new BzMenubarShortcut { ChildContent = T("⌘T") } }) },
                                    new BzMenubarItem { OnSelect = _ => last.Value = "new-window", ChildContent = T("New Window") },
                                    new BzMenubarSeparator(),
                                    new BzMenubarSub
                                    {
                                        ChildContent = new Slot(() => new Content[]
                                        {
                                            new BzMenubarSubTrigger { ChildContent = T("Share") },
                                            new BzMenubarSubContent
                                            {
                                                ChildContent = new Slot(() => new Content[]
                                                {
                                                    new BzMenubarItem { OnSelect = _ => last.Value = "email", ChildContent = T("Email link") },
                                                    new BzMenubarItem { OnSelect = _ => last.Value = "notes", ChildContent = T("Notes") },
                                                }),
                                            },
                                        }),
                                    },
                                }),
                            },
                        }),
                    },
                    new BzMenubarMenu
                    {
                        Value = "edit",
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzMenubarTrigger { Attributes = [Attr("data-test", "mb-edit")], ChildContent = T("Edit") },
                            new BzMenubarContent
                            {
                                Attributes = [Attr("data-test", "mb-edit-content")],
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzMenubarItem { OnSelect = _ => last.Value = "undo", ChildContent = T("Undo") },
                                    new BzMenubarItem { OnSelect = _ => last.Value = "redo", ChildContent = T("Redo") },
                                }),
                            },
                        }),
                    },
                    new BzMenubarMenu
                    {
                        Value = "view",
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzMenubarTrigger { Attributes = [Attr("data-test", "mb-view")], ChildContent = T("View") },
                            new BzMenubarContent
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzMenubarLabel { ChildContent = T("Zoom") },
                                    new BzMenubarRadioGroup
                                    {
                                        Value = zoom,
                                        ChildContent = new Slot(() => new Content[]
                                        {
                                            new BzMenubarRadioItem { Value = "100", ChildContent = T("100%") },
                                            new BzMenubarRadioItem { Value = "200", ChildContent = T("200%") },
                                        }),
                                    },
                                }),
                            },
                        }),
                    },
                }),
            },
            P(Id("mb-state"), Text(() => "open: " + (open.Value ?? "none") + ", selected: " + last.Value + ", zoom: " + zoom.Value)));
    }
}
