using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SeparatorSection
{
    public const string Title = "Separator";

    public static Node Build() =>
        Div(Style("max-width:20rem"),
            Div(Style("font-weight:500"), "Blaizio"),
            Div(Style("color:var(--muted-foreground);font-size:.875rem"), "Components for NetWasm.UI."),
            new BzSeparator { Attributes = [Style("margin:1rem 0")] },
            Div(Style("display:flex;height:1.25rem;align-items:center;gap:1rem;font-size:.875rem"),
                "Blog",
                new BzSeparator { Orientation = Orientation.Vertical, Decorative = false, Attributes = [Id("separator-vertical")] },
                "Docs",
                new BzSeparator { Orientation = Orientation.Vertical },
                "Source"));
}
