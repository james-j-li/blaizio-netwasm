using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class TraceSection
{
    public const string Title = "Trace";

    public static Node Build()
    {
        var status = new Signal<TraceStatus>(TraceStatus.Running);
        Node Line(TraceStatus s, string title, string? description = null) => new BzTraceLine
        {
            Status = s,
            ChildContent = new Slot(() => new Content[]
            {
                new BzTraceStatusIcon(),
                new BzTraceTitle { ChildContent = new Slot(() => title) },
                description is null ? Spread() : new BzTraceDescription { ChildContent = new Slot(() => description) },
            }),
        }.Render();
        return Div(Style("max-width:28rem"),
            new BzTrace
            {
                ChildContent = new Slot(() => new Content[]
                {
                    Line(TraceStatus.Done, "Read Program.cs", "120 lines"),
                    Line(TraceStatus.Error, "Failed to run tests"),
                    Line(TraceStatus.Pending, "Deploy"),
                    new BzTraceLine
                    {
                        Status = status,
                        Attributes = [Id("trace-live")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzTraceStatusIcon(),
                            new BzTraceTitle { ChildContent = new Slot(() => Text(() => status.Value == TraceStatus.Running ? "Running dotnet build" : "Ran dotnet build")) },
                        }),
                    },
                    // Open while the build runs; once the reader toggles it, their choice wins.
                    new BzTraceCollapsible
                    {
                        AutoOpen = new Prop<bool>(() => status.Value == TraceStatus.Running),
                        Attributes = [Id("trace-collapsible")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzTraceCollapsibleTrigger
                            {
                                ChildContent = new Slot(() => new BzTraceLine
                                {
                                    ChildContent = new Slot(() => new Content[]
                                    {
                                        new BzTraceIcon { ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Copy }) },
                                        new BzTraceTitle { ChildContent = new Slot(() => "Build output") },
                                        new BzTraceDescription { ChildContent = new Slot(() => "3 lines") },
                                    }),
                                }),
                            },
                            new BzTraceCollapsibleContent
                            {
                                ChildContent = new Slot(() => Pre(Style("font-size:.75rem;margin:0"), "Restored 12 packages\nBuilt Shop.Web\n0 warnings, 0 errors")),
                            },
                        }),
                    },
                    A(Href("#trace"), new BzTraceLine
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzTraceIcon { ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Search }) },
                            new BzTraceTitle { ChildContent = new Slot(() => "Searched the docs (a link)") },
                        }),
                    }),
                }),
            },
            new BzButton { Size = ButtonSize.Sm, Variant = ButtonVariant.Outline, Attributes = [Id("trace-finish")], OnClick = () => status.Value = TraceStatus.Done, ChildContent = new Slot(() => "Finish the build") });
    }
}
