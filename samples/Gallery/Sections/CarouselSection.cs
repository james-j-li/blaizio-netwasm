using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class CarouselSection
{
    public const string Title = "Carousel";

    // A simple numbered slide (gallery styles inline: the gallery's own markup is not scanned for utilities).
    private static Node Slide(int n) =>
        Div(
            Style("display:flex;aspect-ratio:1;align-items:center;justify-content:center;border:1px solid var(--border);border-radius:.75rem;background:var(--muted)"),
            Span(Style("font-size:2.25rem;font-weight:600"), n.ToString()));

    private static Slot Slides() => new(() => Enumerable.Range(1, 5)
        .Select(i => (Content)new BzCarouselItem { ChildContent = new Slot(() => Slide(i)) })
        .ToArray());

    public static Node Build()
    {
        var index = new Signal<int>(0);
        return Div(Style("display:flex;flex-wrap:wrap;gap:6rem;padding:0 3.5rem 3rem"),
            Div(Style("width:16rem"),
                new BzCarousel
                {
                    AriaLabel = "Sample slides",
                    SelectedIndex = index,
                    Attributes = [Id("carousel-default")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzCarouselContent { ChildContent = Slides() },
                        new BzCarouselPrevious(),
                        new BzCarouselNext(),
                        new BzCarouselDots(),
                    }),
                },
                P(Id("carousel-index"), Style("margin-top:3rem;font-size:.875rem;color:var(--muted-foreground)"), Text(() => "Slide " + (index.Value + 1).ToString()))),
            Div(Style("width:16rem"),
                new BzCarousel
                {
                    AriaLabel = "Autoplay slides",
                    Loop = true,
                    AutoplayInterval = 3000,
                    Attributes = [Id("carousel-autoplay")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzCarouselPlayPause(),
                        new BzCarouselContent { ChildContent = Slides() },
                        new BzCarouselDots(),
                    }),
                }));
    }
}
