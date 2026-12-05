using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class MarkerSection
{
    public const string Title = "Marker";

    public static Node Build()
    {
        var opened = new Signal<int>(0);
        return Div(Style("max-width:28rem;display:grid;gap:.75rem"),
            new BzMarker
            {
                Attributes = [Attr("role", "status")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzMarkerIcon { ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Search }) },
                    new BzMarkerContent { ChildContent = new Slot(() => "Explored 4 files") },
                }),
            },
            new BzMarker { Variant = MarkerVariant.Separator, ChildContent = new Slot(() => new BzMarkerContent { ChildContent = new Slot(() => "Yesterday") }) },
            new BzMarker
            {
                Variant = MarkerVariant.Border,
                OnClick = () => opened.Value++,
                Attributes = [Id("marker-pressable")],
                ChildContent = new Slot(() => new BzMarkerContent { ChildContent = new Slot(() => "Show 3 earlier steps") }),
            },
            P(Id("marker-presses"), Text(() => opened.Value)));
    }
}
