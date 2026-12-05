using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class CommandTests
{
    [Theory]
    [InlineData("", "Calendar", true)]
    [InlineData("cal", "Calendar", true)]
    [InlineData("CAL", "Calendar", true)]
    [InlineData("  cal ", "Calendar", true)]
    [InlineData("cdr", "Calendar", true)] // in-order subsequence
    [InlineData("rdc", "Calendar", false)]
    [InlineData("xyz", "Calendar", false)]
    public void The_filter_matches_a_substring_or_an_in_order_subsequence_ignoring_case(string search, string value, bool expected) =>
        Assert.Equal(expected, CommandFilter.Matches(search, value, null));

    [Fact]
    public void The_filter_also_matches_keywords() =>
        Assert.True(CommandFilter.Matches("smil", "Search Emoji", ["smiley", "face"]));

    private static (TestRenderer r, FakeScripts scripts, Signal<string?> search, List<string> selected) Render(bool shouldFilter = true)
    {
        var scripts = new FakeScripts();
        var search = new Signal<string?>("");
        var selected = new List<string>();
        Content Item(string value, bool off = false) => new BaseCommandItem
        {
            Value = value,
            Disabled = off,
            OnSelect = selected.Add,
            Attributes = [Attr("data-test", value)],
            ChildContent = new Slot(() => value),
        };
        var app = new BaseCommand
        {
            Search = search,
            ShouldFilter = shouldFilter,
            Label = "Commands",
            ChildContent = new Slot(() => new Content[]
            {
                new BaseCommandInput { Placeholder = "Search" },
                new BaseCommandList
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BaseCommandEmpty { ChildContent = new Slot(() => "Nothing") },
                        new BaseCommandGroup { Heading = "Apps", Attributes = [Attr("data-test", "apps")], ChildContent = new Slot(() => new Content[] { Item("Calendar"), Item("Calculator", off: true) }) },
                        new BaseCommandSeparator(),
                        new BaseCommandGroup { Heading = "Settings", Attributes = [Attr("data-test", "settings")], ChildContent = new Slot(() => new Content[] { Item("Profile") }) },
                    }),
                },
            }),
        };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts, search, selected);
    }

    [Fact]
    public void The_input_is_a_combobox_wired_to_the_list()
    {
        var (r, scripts, _, _) = Render();
        using (r)
        {
            var input = r.Find("input");
            var list = r.Find("[role=listbox]");
            Assert.Equal("combobox", input.GetAttribute("role"));
            Assert.Equal(list.GetAttribute("id"), input.GetAttribute("aria-controls"));
            Assert.Equal("list", input.GetAttribute("aria-autocomplete"));
            Assert.Equal("Commands", list.GetAttribute("aria-label"));
            Assert.Contains("\"inputId\":\"" + input.GetAttribute("id") + "\"", scripts.Find("command.createCommand").Args.ToJson());
            Assert.Equal("Apps", r.Find("#" + r.Find("[data-test=apps] [role=group]").GetAttribute("aria-labelledby")).Text);
        }
    }

    [Fact]
    public void Typing_hides_what_does_not_match_and_the_groups_and_separator_follow()
    {
        var (r, _, search, _) = Render();
        using (r)
        {
            Assert.Empty(r.FindAll("[hidden]"));
            r.Input(r.Find("input"), "prof");

            Assert.Equal("prof", search.Value);
            Assert.True(r.Find("[data-test=Calendar]").HasAttribute("hidden"));
            Assert.False(r.Find("[data-test=Profile]").HasAttribute("hidden"));
            Assert.True(r.Find("[data-test=apps]").HasAttribute("hidden"));
            Assert.False(r.Find("[data-test=settings]").HasAttribute("hidden"));
            Assert.True(r.Find("[data-bz-command-separator]").HasAttribute("hidden"));
            Assert.Empty(r.FindAll("[data-bz-command-empty]"));

            search.Value = "";
            Assert.Empty(r.FindAll("[hidden]"));
        }
    }

    [Fact]
    public void The_empty_state_shows_only_while_a_search_matches_nothing()
    {
        var (r, _, search, _) = Render();
        using (r)
        {
            Assert.Empty(r.FindAll("[data-bz-command-empty]"));
            search.Value = "zzz";
            Assert.Equal("Nothing", r.Find("[data-bz-command-empty]").Text);
            search.Value = "cal";
            Assert.Empty(r.FindAll("[data-bz-command-empty]"));
        }
    }

    [Fact]
    public void Without_filtering_every_item_stays_visible()
    {
        var (r, _, search, _) = Render(shouldFilter: false);
        using (r)
        {
            search.Value = "zzz";
            Assert.Empty(r.FindAll("[hidden]"));
            Assert.Empty(r.FindAll("[data-bz-command-empty]"));
        }
    }

    [Fact]
    public void Clicking_an_item_selects_its_value_unless_it_is_disabled()
    {
        var (r, _, _, selected) = Render();
        using (r)
        {
            r.Click(r.Find("[data-test=Calendar]"));
            r.Click(r.Find("[data-test=Calculator]"));
            Assert.Equal(["Calendar"], selected);
            Assert.Equal("true", r.Find("[data-test=Calculator]").GetAttribute("aria-disabled"));
        }
    }
}
