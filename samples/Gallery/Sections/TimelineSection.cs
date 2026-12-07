using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class TimelineSection
{
    public const string Title = "Timeline";

    public static Node Build() => Div(Class("max-w-md"),
        new BzTimeline
        {
            Attributes = [Id("timeline")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzTimelineItem
                {
                    Tone = StatusTone.Success,
                    Icon = BzGlyphs.Check,
                    Title = new Slot(() => new Content[] { Strong("Ada"), " deployed ", Code("main") }),
                    Time = "2m ago",
                    ChildContent = new Slot(() => "Production · 48s"),
                },
                new BzTimelineItem
                {
                    Tone = StatusTone.Danger,
                    Icon = BzGlyphs.X,
                    Title = new Slot(() => new Content[] { "Build failed on ", Code("feat/search") }),
                    Time = "1h ago",
                },
                new BzTimelineItem
                {
                    Title = new Slot(() => new Content[] { Strong("Grace"), " commented on ATL-142" }),
                    Time = "Yesterday",
                    ChildContent = new Slot(() => "Looks good, merging after the review."),
                },
            }),
        });
}
