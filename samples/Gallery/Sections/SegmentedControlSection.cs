using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SegmentedControlSection
{
    public const string Title = "Segmented Control";

    private static readonly Icon List = new("""<path d="M9 6l11 0" /><path d="M9 12l11 0" /><path d="M9 18l11 0" /><path d="M5 6l0 .01" /><path d="M5 12l0 .01" /><path d="M5 18l0 .01" />""", IconKind.Outline);
    private static readonly Icon Board = new("""<path d="M4 4m0 2a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2z" /><path d="M10 4l0 16" /><path d="M14 4l0 16" />""", IconKind.Outline);

    public static Node Build()
    {
        var view = new Signal<string>("list");
        var range = new Signal<string>("7d");
        return Div(Class("flex flex-wrap items-center gap-4"),
            new BzSegmentedControl
            {
                Value = view,
                Attributes = [Id("segmented-view")],
                Options = [new("list", "List", List), new("board", "Board", Board), new("timeline", "Timeline")],
            },
            new BzSegmentedControl
            {
                Value = range,
                Small = true,
                Label = "Range",
                Options = [new("24h", "24h"), new("7d", "7d"), new("30d", "30d"), new("90d", "90d")],
            },
            Span(Id("segmented-value"), Class("text-sm text-muted-foreground"), Text(() => view.Value + " · " + range.Value)));
    }
}
