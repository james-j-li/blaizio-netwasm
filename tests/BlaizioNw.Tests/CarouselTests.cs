using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class CarouselTests
{
    private static (TestRenderer r, FakeScripts scripts) Render(Signal<int>? index = null, Action<int>? onChange = null)
    {
        var scripts = new FakeScripts();
        var app = new BaseCarousel
        {
            AriaLabel = "Photos",
            SelectedIndex = index,
            OnSelectedIndexChange = onChange,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseCarouselContent
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BaseCarouselItem { ChildContent = new Slot(() => "one") },
                        new BaseCarouselItem { ChildContent = new Slot(() => "two") },
                        new BaseCarouselItem { AriaLabel = "Last", ChildContent = new Slot(() => "three") },
                    }),
                },
            }),
        };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    [Fact]
    public void A_named_region_of_slides_labelled_by_their_place()
    {
        var (r, _) = Render();
        using (r)
        {
            var region = r.Find("[role=region]");
            Assert.Equal("carousel", region.GetAttribute("aria-roledescription"));
            Assert.Equal("Photos", region.GetAttribute("aria-label"));
            Assert.Equal("-1", r.Find("[data-slot=carousel-content]").GetAttribute("tabindex"));
            var slides = r.FindAll("[role=group]");
            Assert.Equal(["1 of 3", "2 of 3", "Last"], slides.Select(s => s.GetAttribute("aria-label")));
            Assert.All(slides, s => Assert.Equal("slide", s.GetAttribute("aria-roledescription")));
        }
    }

    [Fact]
    public void The_engine_report_moves_the_selection_and_a_new_controlled_index_scrolls_there()
    {
        var changes = new List<int>();
        var index = new Signal<int>(0);
        var (r, scripts) = Render(index, changes.Add);
        using (r)
        {
            var engine = scripts.Find("carousel.createCarousel");
            engine.Callback("OnScrollState", "[0,false,true,3,false]");
            Assert.Empty(engine.Invoked);

            engine.Callback("OnScrollState", "[1,true,true,3,true]");
            Assert.Equal(1, index.Value);
            Assert.Equal([1], changes);

            index.Value = 2;
            Assert.Equal(["scrollTo"], engine.Invoked);
            // Passing slide 1 on the way is not a selection.
            engine.Callback("OnScrollState", "[1,true,true,3,false]");
            Assert.Equal(2, index.Value);
            engine.Callback("OnScrollState", "[2,true,false,3,false]");
            Assert.Equal([1], changes);
        }
    }
}
