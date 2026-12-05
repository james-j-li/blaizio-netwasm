using System.Globalization;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class InputDateTests
{
    [Fact]
    public void A_format_becomes_segments_and_separators_in_its_order()
    {
        var tokens = DateSegments.Tokenize("dd/MM/yyyy");
        Assert.Equal(
            [new DateToken(DatePart.Day, null), new DateToken(null, "/"), new DateToken(DatePart.Month, null), new DateToken(null, "/"), new DateToken(DatePart.Year, null)],
            tokens);

        // A format without all three parts falls back to the ISO order.
        Assert.Equal(DatePart.Year, DateSegments.Tokenize("dd.MM").First().Part);
        Assert.Equal(5, DateSegments.Tokenize("").Count);
    }

    [Fact]
    public void A_date_needs_all_three_parts_and_the_day_clamps_to_the_month()
    {
        var model = new DateSegments(DateSegments.Tokenize("yyyy-MM-dd"));
        model.Type(DatePart.Year, "2025");
        model.Type(DatePart.Month, "2");
        Assert.Null(model.Compose());
        model.Type(DatePart.Day, "31");
        Assert.Equal(new DateTime(2025, 2, 28), model.Compose());

        model.Type(DatePart.Day, "0");   // the start of "05": not a day yet
        Assert.Null(model.Compose());
    }

    [Fact]
    public void Arrows_wrap_and_land_on_the_ends_of_an_empty_segment()
    {
        var model = new DateSegments(DateSegments.Tokenize("yyyy-MM-dd"));
        model.Arrow(DatePart.Month, "ArrowUp");
        Assert.Equal("01", model.Shown(DatePart.Month));     // empty + up: max, wrapped past it
        model.Arrow(DatePart.Month, "ArrowDown");
        Assert.Equal("12", model.Shown(DatePart.Month));
        model.Arrow(DatePart.Day, "ArrowDown");
        Assert.Equal("31", model.Shown(DatePart.Day));
    }

    [Fact]
    public void Typing_follows_the_format_order_and_posts_an_iso_date()
    {
        var value = new Signal<DateTime?>(null);
        using var r = TestHost.Render(new BzInputDate { Value = value, Format = "dd/MM/yyyy", Name = "on" });
        var day = r.Find("input[aria-label=Day]");
        var month = r.Find("input[aria-label=Month]");
        var year = r.Find("input[aria-label=Year]");
        Assert.Equal("/", r.FindAll("[data-slot=input-date-input] span")[0].Text);

        r.Focus(day);
        r.Input(day, "4");                  // 40 > 31: complete
        Assert.Equal(month, r.Focused);
        r.Input(month, "11");
        Assert.Equal(year, r.Focused);
        r.Input(year, "2026");

        Assert.Equal(new DateTime(2026, 11, 4), value.Value);
        Assert.Equal("04", day.Value);
        Assert.Equal("2026-11-04", r.Find("input[type=hidden][name=on]").GetAttribute("value"));

        value.Value = new DateTime(1999, 1, 2);
        Assert.Equal("02", day.Value);
        Assert.Equal("1999", year.Value);
    }

    [Fact]
    public void Picking_a_day_in_the_calendar_fills_the_field_and_closes_the_popup()
    {
        var value = new Signal<DateTime?>(new DateTime(2026, 6, 10));
        var open = new List<bool>();
        using var r = TestHost.Render(new BzInputDate { Value = value, ShowCalendar = true, OnCalendarOpenChange = open.Add });
        var button = r.Find("button[aria-label='Open calendar']");
        Assert.Equal("false", button.GetAttribute("aria-expanded"));

        r.Click(button);
        Assert.Equal("true", button.GetAttribute("aria-expanded"));
        Assert.Equal("Calendar", r.Find("[data-slot=popover-content]").GetAttribute("aria-label"));

        r.Click(r.FindAll("[data-slot=calendar-day-button]").Single(b => b.Text == "20" && !b.HasAttribute("data-outside")));

        Assert.Equal(new DateTime(2026, 6, 20), value.Value);
        Assert.Equal("20", r.Find("input[aria-label=Day]").Value);
        Assert.Equal("false", button.GetAttribute("aria-expanded"));
        Assert.Equal([true, false], open);
    }
}
