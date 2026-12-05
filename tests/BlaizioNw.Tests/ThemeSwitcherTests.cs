using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class ThemeSwitcherTests
{
    private static (TestRenderer r, FakeScripts scripts) Render(Func<Node> node)
    {
        var scripts = new FakeScripts();
        var services = new Services().Add<IBzScripts>(scripts).Add(new ThemeService());
        return (TestRenderer.Render(new Host(node), services), scripts);
    }

    private static Node Both() => NetWasm.UI.Html.Div(
        new BzThemeSwitcher(),
        new BzThemeToggle { Attributes = [NetWasm.UI.Html.Id("flip")] },
        new BzThemeToggle { ShowSystem = true, Attributes = [NetWasm.UI.Html.Id("cycle")] });

    private static string[] Visible(TestRenderer r, string toggle) =>
        r.FindAll($"#{toggle} [data-theme-icon]")
            .Where(e => !(e.GetAttribute("class") ?? "").Split(' ').Contains("hidden"))
            .Select(e => e.GetAttribute("data-theme-icon")!)
            .ToArray();

    [Fact]
    public void Until_the_theme_is_known_no_option_is_checked_and_the_flip_lets_css_choose()
    {
        var (r, _) = Render(Both);
        using (r)
        {
            Assert.Equal("radiogroup", r.Find("[data-slot=theme-switcher]").GetAttribute("role"));
            Assert.All(r.FindAll("[role=radio]"), b => Assert.Equal("false", b.GetAttribute("aria-checked")));
            Assert.Equal("dark:hidden", r.Find("#flip [data-theme-icon=light]").GetAttribute("class"));
            Assert.Equal("hidden dark:block", r.Find("#flip [data-theme-icon=dark]").GetAttribute("class"));
        }
    }

    [Fact]
    public void A_change_from_the_browser_shows_in_every_control()
    {
        var (r, scripts) = Render(Both);
        using (r)
        {
            var watch = Assert.Single(scripts.Live, c => c.Name == "theme.watchTheme");
            watch.Callback("OnThemeChangedAsync", """["system","dark"]""");

            var system = r.Find("[role=radio][aria-label='System theme']");
            Assert.Equal("true", system.GetAttribute("aria-checked"));
            Assert.Equal("on", system.GetAttribute("data-state"));
            Assert.Equal("off", r.Find("[role=radio][aria-label='Dark theme']").GetAttribute("data-state"));
            Assert.Equal(["dark"], Visible(r, "flip"));
            Assert.Equal(["system"], Visible(r, "cycle"));
        }
    }

    [Fact]
    public void Choosing_an_option_sets_the_theme_and_the_toggles_pick_the_next_one()
    {
        var (r, scripts) = Render(Both);
        using (r)
        {
            r.Click(r.Find("[role=radio][aria-label='Dark theme']"));
            Assert.Contains("theme.setTheme", scripts.Calls);

            var watch = scripts.Find("theme.watchTheme");
            watch.Callback("OnThemeChangedAsync", """["dark","dark"]""");
            Assert.Equal(["dark"], Visible(r, "cycle"));

            scripts.Calls.Clear();
            r.Click(r.Find("#cycle"));
            Assert.Equal(["theme.setTheme"], scripts.Calls);
        }
    }

    [Fact]
    public void The_system_option_can_be_left_out()
    {
        var (r, _) = Render(() => new BzThemeSwitcher { ShowSystem = false }.Render());
        using (r)
        {
            Assert.Equal(2, r.FindAll("[role=radio]").Count);
            Assert.Empty(r.FindAll("[aria-label='System theme']"));
        }
    }

    [Fact]
    public void The_menu_marks_the_preference_and_a_choice_sets_it_and_closes_the_menu()
    {
        var open = new NetWasm.UI.Reactive.Signal<bool>(true);
        var (r, scripts) = Render(() => new BzDropdownMenu
        {
            Open = open,
            ChildContent = new Slot(() => new Content[]
            {
                new BzDropdownMenuTrigger { ChildContent = new Slot(() => "Account") },
                new BzDropdownMenuContent { ChildContent = new Slot(() => new BzThemeMenu { ShowSystem = false }.Render()) },
            }),
        }.Render());
        using (r)
        {
            Assert.Equal(2, r.FindAll("[role=menuitemradio]").Count);
            Assert.All(r.FindAll("[role=menuitemradio]"), i => Assert.Equal("false", i.GetAttribute("aria-checked")));

            scripts.Find("theme.watchTheme").Callback("OnThemeChangedAsync", """["light","light"]""");
            var light = r.FindAll("[role=menuitemradio]").Single(i => i.Text == "Light");
            Assert.Equal("true", light.GetAttribute("aria-checked"));

            r.Click(r.FindAll("[role=menuitemradio]").Single(i => i.Text == "Dark"));
            Assert.Contains("theme.setTheme", scripts.Calls);
            Assert.False(open.Value);
        }
    }

    private sealed class Host(Func<Node> build) : Component
    {
        protected override Node Build() => build();
    }
}
