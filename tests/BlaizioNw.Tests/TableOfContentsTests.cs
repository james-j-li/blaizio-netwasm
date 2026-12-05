using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class TableOfContentsTests
{
    private const string Headings = """[[{"id":"intro","text":"Intro","level":2},{"id":"setup","text":"Setup","level":3},{"id":"usage","text":"Usage","level":2}]]""";

    private static (TestRenderer r, FakeScripts scripts) Render(TocVariant variant = TocVariant.List)
    {
        var scripts = new FakeScripts();
        var app = new BzTableOfContents { Variant = variant, ContentSelector = "#doc" };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    [Fact]
    public void Hidden_until_the_scan_finds_headings_then_one_link_each_and_the_spy_attaches()
    {
        var (r, scripts) = Render();
        using (r)
        {
            var nav = r.Find("nav");
            Assert.NotNull(nav.GetAttribute("hidden"));
            Assert.Empty(r.FindAll("a"));
            Assert.DoesNotContain(scripts.Live, c => c.Name == "toc.createSpy");

            scripts.Find("tocScan.createScan").Callback("OnHeadings", Headings);
            Scheduler.Flush();

            Assert.Null(nav.GetAttribute("hidden"));
            Assert.Equal("toc", nav.GetAttribute("data-slot"));
            Assert.Equal("list", nav.GetAttribute("data-variant"));
            Assert.Equal("inline", nav.GetAttribute("data-position"));
            Assert.Equal("On This Page", r.Find("[data-slot=toc-title]").Text);
            var links = r.FindAll("a[data-slot=toc-link]");
            Assert.Equal(["#intro", "#setup", "#usage"], links.Select(a => a.GetAttribute("href")));
            Assert.Equal(["intro", "setup", "usage"], links.Select(a => a.GetAttribute("data-toc-id")));
            Assert.Equal(["Intro", "Setup", "Usage"], links.Select(a => a.Text));
            // An h3 is indented under its section.
            Assert.Contains("ps-4", links[1].GetAttribute("class"));
            Assert.Single(scripts.Live, c => c.Name == "toc.createSpy");
        }
    }

    [Fact]
    public void A_rescan_with_no_headings_hides_the_nav_and_drops_the_spy()
    {
        var (r, scripts) = Render();
        using (r)
        {
            var scan = scripts.Find("tocScan.createScan");
            scan.Callback("OnHeadings", Headings);
            Scheduler.Flush();
            scan.Callback("OnHeadings", "[[]]");
            Scheduler.Flush();
            Assert.NotNull(r.Find("nav").GetAttribute("hidden"));
            Assert.Empty(r.FindAll("a"));
            Assert.DoesNotContain(scripts.Live, c => c.Name == "toc.createSpy");
        }
    }

    [Fact]
    public void Rail_and_marks_variants_draw_their_parts()
    {
        var (r, scripts) = Render(TocVariant.Progress);
        using (r)
        {
            scripts.Find("tocScan.createScan").Callback("OnHeadings", Headings);
            Scheduler.Flush();
            Assert.Single(r.FindAll("[data-slot=toc-track]"));
            Assert.Single(r.FindAll("[data-slot=toc-progress]"));
            Assert.Equal("true", r.Find("[data-slot=toc-indicator]").GetAttribute("aria-hidden"));
        }

        (r, scripts) = Render(TocVariant.Marks);
        using (r)
        {
            scripts.Find("tocScan.createScan").Callback("OnHeadings", Headings);
            Scheduler.Flush();
            Assert.Equal(3, r.FindAll("a [data-slot=toc-mark]").Count);
            Assert.Equal(["Intro", "Setup", "Usage"], r.FindAll("[data-slot=toc-label]").Select(l => l.Text));
            Assert.Contains("sr-only", r.Find("[data-slot=toc-title]").GetAttribute("class"));
        }
    }
}
