using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class PanelSection
{
    public const string Title = "Panel";

    public static Node Build()
    {
        var open = new Signal<bool>(true);
        return Div(
            Div(Class("row"), Style("margin-bottom:.75rem"),
                new BzButton { Variant = ButtonVariant.Outline, Attributes = [Id("panel-toggle")], OnClick = () => open.Value = !open.Value, ChildContent = new Slot(() => "Toggle panel") }),
            Div(Style("display:flex;height:16rem;border:1px solid var(--border);border-radius:var(--radius);overflow:hidden"),
                Div(Style("flex:1;padding:1rem;min-width:0"), "Main content. The panel pushes it aside instead of covering it."),
                new BzPanel
                {
                    Open = open,
                    Size = "16rem",
                    Resizable = true,
                    Handle = PanelHandleVariant.Grip,
                    Attributes = [Id("panel")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPanelHeader
                        {
                            Attributes = [Class("flex-row items-center justify-between")],
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzPanelTitle { ChildContent = new Slot(() => "Details") },
                                new BzPanelClose { Attributes = [Id("panel-close")] },
                            }),
                        },
                        new BzPanelContent { ChildContent = new Slot(() => "Panel content scrolls here.") },
                        new BzPanelFooter { ChildContent = new Slot(() => new BzButton { Size = ButtonSize.Sm, ChildContent = new Slot(() => "Save") }) },
                    }),
                }));
    }
}
