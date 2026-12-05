using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ContextMenuSection
{
    public const string Title = "Context Menu";

    public static Node Build()
    {
        var last = new Signal<string>("none");
        var bookmarks = new Signal<bool>(true);
        Slot T(string s) => new(() => s);
        return Div(Class("row"),
            new BzContextMenu
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzContextMenuTrigger
                    {
                        Attributes = [Attr("data-test", "ctx-area"), Style("display:flex;height:9rem;width:18rem;align-items:center;justify-content:center;border:1px dashed var(--border);border-radius:var(--radius);font-size:.875rem")],
                        ChildContent = T("Right click here"),
                    },
                    new BzContextMenuContent
                    {
                        Attributes = [Attr("data-test", "ctx-content"), Style("width:13rem")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzContextMenuItem { Inset = true, OnSelect = _ => last.Value = "back", ChildContent = new Slot(() => new Content[] { "Back", new BzContextMenuShortcut { ChildContent = T("⌘[") } }) },
                            new BzContextMenuItem { Inset = true, Disabled = true, ChildContent = T("Forward") },
                            new BzContextMenuItem { Inset = true, OnSelect = _ => last.Value = "reload", ChildContent = T("Reload") },
                            new BzContextMenuSub
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzContextMenuSubTrigger { Inset = true, ChildContent = T("More Tools") },
                                    new BzContextMenuSubContent
                                    {
                                        ChildContent = new Slot(() => new Content[]
                                        {
                                            new BzContextMenuItem { OnSelect = _ => last.Value = "save", ChildContent = T("Save Page...") },
                                            new BzContextMenuItem { OnSelect = _ => last.Value = "devtools", ChildContent = T("Developer Tools") },
                                        }),
                                    },
                                }),
                            },
                            new BzContextMenuSeparator(),
                            new BzContextMenuCheckboxItem { Checked = bookmarks, ChildContent = T("Show Bookmarks") },
                        }),
                    },
                }),
            },
            P(Id("ctx-state"), Text(() => "selected: " + last.Value + ", bookmarks: " + (bookmarks.Value ? "on" : "off"))));
    }
}
