using System.Collections.Generic;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ResizableSection
{
    public const string Title = "Resizable";

    public static Node Build()
    {
        var layout = new Signal<string>("");
        var outline = new Signal<bool>(false);
        return Div(Class("flex flex-col"), Style("gap:.75rem;max-width:36rem"),
            Div(new BzButton
            {
                Size = ButtonSize.Sm,
                Variant = ButtonVariant.Outline,
                OnClick = () => outline.Value = !outline.Value,
                Attributes = [Id("resizable-outline-toggle")],
                ChildContent = new Slot(() => Text(() => outline.Value ? "Hide outline" : "Show outline")),
            }),
            Div(Class("rounded-lg border"), Style("height:12rem"),
                new BzResizablePanelGroup
                {
                    OnLayout = sizes => layout.Value = string.Join(" / ", System.Linq.Enumerable.Select(sizes, s => System.Math.Round(s).ToString())),
                    Attributes = [Id("resizable")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        // Appears before the others: the group reads the document order back.
                        When(() => outline.Value, () => new BzResizablePanel { DefaultSize = 20, MinSize = 10, Attributes = [Id("panel-outline")], ChildContent = new Slot(() => Pane("Outline")) }.Render()),
                        When(() => outline.Value, () => new BzResizableHandle { AriaLabel = "Resize outline", Attributes = [Id("resize-outline")] }.Render()),
                        new BzResizablePanel { DefaultSize = 30, MinSize = 15, Collapsible = true, Attributes = [Id("panel-side")], ChildContent = new Slot(() => Pane("Sidebar")) },
                        new BzResizableHandle { Handle = ResizableHandleVariant.Grip, AriaLabel = "Resize sidebar", AriaControls = "panel-side", Attributes = [Id("resize-handle")] },
                        new BzResizablePanel
                        {
                            ChildContent = new Slot(() => new BzResizablePanelGroup
                            {
                                Orientation = Orientation.Vertical,
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzResizablePanel { DefaultSize = 60, ChildContent = new Slot(() => Pane("Editor")) },
                                    new BzResizableHandle { Handle = ResizableHandleVariant.Pill, AriaLabel = "Resize console" },
                                    new BzResizablePanel { ChildContent = new Slot(() => Pane("Console")) },
                                }),
                            }),
                        },
                    }),
                }),
            P(Id("resizable-layout"), Style("font-size:.875rem"), Text(() => layout.Value)));
    }

    private static Node Pane(string text) => Div(Class("flex h-full items-center justify-center font-medium"), Style("padding:1rem;font-size:.875rem"), text);
}
