using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class CopyButtonSection
{
    public const string Title = "CopyButton";

    public static Node Build()
    {
        var outcome = new Signal<string>("");
        return Div(Class("row"),
            new BaseCopyButton
            {
                Value = "npm install blaizio",
                OnCopied = ok => outcome.Value = ok ? "copied" : "failed",
                Attributes = [Id("copy-plain")],
                RenderAs = new Slot<BzRenderProps>(p => new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Attributes = p.Attributes,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzIcon { Icon = BzGlyphs.Copy },
                        Text(() => BaseCopyButton.CurrentState?.Value == true ? "Copied" : "Copy the install command"),
                    }),
                }),
            },
            Span(Id("copy-outcome"), Text(() => outcome.Value)));
    }
}
