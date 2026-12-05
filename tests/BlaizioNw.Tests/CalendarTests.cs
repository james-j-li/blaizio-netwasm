using System.Globalization;
using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class CalendarTests
{
    private static readonly CalendarSystem Gregorian = new(CultureInfo.InvariantCulture);

    // ---- the date logic ----

    [Fact]
    public void A_month_grid_starts_on_the_week_start_and_covers_the_whole_month()
    {
        // 1 June 2026 is a Monday; 30 June a Tuesday.
        var sunday = Gregorian.Weeks(new DateTime(2026, 6, 17), DayOfWeek.Sunday);
        Assert.Equal(5, sunday.Count);
        Assert.Equal(new DateTime(2026, 5, 31), sunday[0][0]);
        Assert.Equal(new DateTime(2026, 7, 4), sunday[^1][6]);

        var monday = Gregorian.Weeks(new DateTime(2026, 6, 1), DayOfWeek.Monday);
        Assert.Equal(new DateTime(2026, 6, 1), monday[0][0]);
        Assert.Equal(new DateTime(2026, 7, 5), monday[^1][6]);
    }

    [Fact]
    public void A_month_that_needs_six_rows_gets_them()
    {
        // August 2026 starts on a Saturday and has 31 days.
        var weeks = Gregorian.Weeks(new DateTime(2026, 8, 1), DayOfWeek.Sunday);
        Assert.Equal(6, weeks.Count);
        Assert.Equal(new DateTime(2026, 8, 31), weeks[5][1]);
    }

    [Fact]
    public void The_last_month_the_calendar_can_show_pads_with_empty_days_instead_of_throwing()
    {
        var weeks = Gregorian.Weeks(new DateTime(9999, 12, 1), DayOfWeek.Sunday);
        var last = weeks[^1];
        Assert.Contains(new DateTime(9999, 12, 31), last.Where(d => d is not null).Select(d => d!.Value));
        Assert.Contains(null, last);
        Assert.Equal(new DateTime(9999, 12, 31), Gregorian.AddDays(new DateTime(9999, 12, 30), 7));
        Assert.Equal(new DateTime(9999, 12, 31), Gregorian.AddMonths(new DateTime(9999, 12, 1), 1));
    }

    [Theory]
    [InlineData("ArrowRight", false, false, "2026-06-18")]
    [InlineData("ArrowRight", false, true, "2026-06-16")]
    [InlineData("ArrowLeft", false, true, "2026-06-18")]
    [InlineData("ArrowUp", false, false, "2026-06-10")]
    [InlineData("ArrowDown", false, false, "2026-06-24")]
    [InlineData("Home", false, false, "2026-06-14")]
    [InlineData("End", false, false, "2026-06-20")]
    [InlineData("PageUp", false, false, "2026-05-17")]
    [InlineData("PageDown", true, false, "2027-06-17")]
    public void Grid_keys_move_by_day_week_month_and_year(string key, bool shift, bool rtl, string expected)
    {
        // Wednesday 17 June 2026, weeks starting on Sunday.
        var target = Gregorian.Navigate(new DateTime(2026, 6, 17), key, shift, rtl, DayOfWeek.Sunday);
        Assert.Equal(DateTime.Parse(expected, CultureInfo.InvariantCulture), target);
    }

    [Fact]
    public void Paging_a_month_clamps_the_day_to_the_shorter_month()
    {
        Assert.Equal(new DateTime(2026, 2, 28), Gregorian.Navigate(new DateTime(2026, 3, 31), "PageUp", false, false, DayOfWeek.Sunday));
        Assert.Equal(new DateTime(2024, 2, 29), Gregorian.AddMonths(new DateTime(2024, 1, 31), 1));
    }

    [Fact]
    public void A_range_is_picked_in_two_clicks_runs_forward_and_a_third_click_starts_over()
    {
        var range = default(DateRange)
            .Click(new DateTime(2026, 6, 20))
            .Click(new DateTime(2026, 6, 10));

        Assert.Equal(new DateRange(new DateTime(2026, 6, 10), new DateTime(2026, 6, 20)), range);
        Assert.True(range.Contains(new DateTime(2026, 6, 15)));
        Assert.False(range.Contains(new DateTime(2026, 6, 21)));
        Assert.Equal(new DateRange(new DateTime(2026, 6, 25), null), range.Click(new DateTime(2026, 6, 25)));
    }

    [Fact]
    public void A_persian_culture_lays_out_persian_months_with_their_names_and_digits()
    {
        var fa = new CultureInfo("fa-IR");
        Assert.IsType<PersianCalendar>(fa.DateTimeFormat.Calendar);
        var system = new CalendarSystem(fa);

        // Nowruz 1405 is 21 March 2026: the first of Farvardin.
        Assert.Equal(new DateTime(2026, 3, 21), system.FirstOfMonth(new DateTime(2026, 4, 1)));
        Assert.Equal(1405, system.GetYear(new DateTime(2026, 3, 21)));
        Assert.Equal("فروردین", system.MonthName(fa, 1));
        Assert.Equal("۱۴۰۵", CalendarSystem.Digits(1405, fa));
    }

    // ---- the component ----

    private static readonly DateTime Today = new(2026, 6, 17);

    private static (TestRenderer r, FakeScripts scripts) Render(BaseCalendar calendar)
    {
        var scripts = new FakeScripts();
        calendar.Culture ??= CultureInfo.InvariantCulture;
        calendar.Today ??= Today;
        calendar.WeekStartsOn ??= DayOfWeek.Sunday;
        return (TestRenderer.Render(calendar, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    private static TestElement Day(TestRenderer r, int day) =>
        r.FindAll("[data-slot=calendar-day-button]").Single(b => b.Text == day.ToString(CultureInfo.InvariantCulture) && !b.HasAttribute("data-outside"));

    // As the browser bridge does: a script's callback runs in one batch, so its DOM work (a focus) is flushed with it.
    private static void Navigate(FakeScripts.Created calendar, string args) =>
        Scheduler.Batch(() => calendar.Callback("OnNavigate", args));

    private static string Caption(TestRenderer r) => r.Find("[data-slot=calendar-caption-label]").Text;

    [Fact]
    public void A_click_selects_a_day_and_a_second_click_clears_it()
    {
        var value = new Signal<DateTime?>(null);
        var changes = new List<DateTime?>();
        var (r, _) = Render(new BaseCalendar { Value = value, OnValueChange = changes.Add });
        using (r)
        {
            Assert.Equal("June 2026", Caption(r));
            Assert.Equal("grid", r.Find("table").GetAttribute("role"));

            r.Click(Day(r, 3));

            Assert.Equal(new DateTime(2026, 6, 3), value.Value);
            var cell = Day(r, 3).Parent!;
            Assert.Equal("true", cell.GetAttribute("aria-selected"));
            Assert.True(Day(r, 3).HasAttribute("data-selected-single"));
            Assert.Equal("0", Day(r, 3).GetAttribute("tabindex"));
            Assert.Equal("-1", Day(r, 17).GetAttribute("tabindex"));

            r.Click(Day(r, 3));

            Assert.Null(value.Value);
            Assert.Null(Day(r, 3).Parent!.GetAttribute("aria-selected"));
            Assert.Equal([new DateTime(2026, 6, 3), null], changes);
        }
    }

    [Fact]
    public void Today_holds_the_tab_stop_until_something_is_selected_and_is_marked()
    {
        var (r, _) = Render(new BaseCalendar());
        using (r)
        {
            Assert.Equal("0", Day(r, 17).GetAttribute("tabindex"));
            Assert.True(Day(r, 17).HasAttribute("data-today"));
            Assert.Single(r.FindAll("[data-slot=calendar-day-button][tabindex=\"0\"]"));
            Assert.Equal("Wednesday, 17 June 2026", Day(r, 17).GetAttribute("aria-label"));
        }
    }

    [Fact]
    public void A_range_marks_its_ends_and_the_days_between()
    {
        var range = new Signal<DateRange>(default);
        var (r, _) = Render(new BaseCalendar { Mode = CalendarMode.Range, Range = range });
        using (r)
        {
            r.Click(Day(r, 12));
            Assert.True(Day(r, 12).HasAttribute("data-selected-single"));   // a lone start reads as a plain pick

            r.Click(Day(r, 8));

            Assert.Equal(new DateRange(new DateTime(2026, 6, 8), new DateTime(2026, 6, 12)), range.Value);
            Assert.True(Day(r, 8).HasAttribute("data-range-start"));
            Assert.True(Day(r, 10).HasAttribute("data-range-middle"));
            Assert.True(Day(r, 12).HasAttribute("data-range-end"));
            Assert.False(Day(r, 12).HasAttribute("data-selected-single"));
            Assert.Equal(5, r.FindAll("td[aria-selected=true]").Count);
        }
    }

    [Fact]
    public void Multiple_mode_toggles_days_and_keeps_them_sorted()
    {
        var values = new Signal<IReadOnlyList<DateTime>>([]);
        var (r, _) = Render(new BaseCalendar { Mode = CalendarMode.Multiple, Values = values });
        using (r)
        {
            r.Click(Day(r, 20));
            r.Click(Day(r, 5));
            r.Click(Day(r, 12));
            r.Click(Day(r, 20));

            Assert.Equal([new DateTime(2026, 6, 5), new DateTime(2026, 6, 12)], values.Value);
        }
    }

    [Fact]
    public void Days_outside_the_bounds_refuse_selection_and_paging_stops_at_the_bounds()
    {
        var value = new Signal<DateTime?>(null);
        var (r, _) = Render(new BaseCalendar
        {
            Value = value,
            Min = new DateTime(2026, 6, 10),
            Max = new DateTime(2026, 7, 5),
            DisabledSelector = d => d.DayOfWeek == DayOfWeek.Saturday,
        });
        using (r)
        {
            Assert.Equal("true", Day(r, 9).GetAttribute("aria-disabled"));
            Assert.Equal("true", Day(r, 13).GetAttribute("aria-disabled"));   // a Saturday
            r.Click(Day(r, 9));
            r.Click(Day(r, 13));
            Assert.Null(value.Value);

            var previous = r.Find("[data-slot=calendar-button-previous]");
            Assert.Equal("true", previous.GetAttribute("aria-disabled"));
            r.Click(previous);
            Assert.Equal("June 2026", Caption(r));

            r.Click(r.Find("[data-slot=calendar-button-next]"));
            Assert.Equal("July 2026", Caption(r));
            Assert.Equal("true", r.Find("[data-slot=calendar-button-next]").GetAttribute("aria-disabled"));
            Assert.Null(r.Find("[data-slot=calendar-button-previous]").GetAttribute("aria-disabled"));
        }
    }

    [Fact]
    public void Grid_keys_move_the_tab_stop_and_focus_and_page_the_month_when_they_leave_it()
    {
        var month = new Signal<DateTime>(new DateTime(2026, 6, 1));
        var (r, scripts) = Render(new BaseCalendar { Month = month });
        using (r)
        {
            var calendar = scripts.Find("calendar.createCalendar");

            Navigate(calendar, """["ArrowRight", false]""");
            Assert.Equal("0", Day(r, 18).GetAttribute("tabindex"));
            Assert.Equal(Day(r, 18), r.Focused);

            Navigate(calendar, """["PageDown", false]""");
            Assert.Equal("July 2026", Caption(r));
            Assert.Equal(new DateTime(2026, 7, 1), month.Value);
            Assert.Equal(Day(r, 18), r.Focused);
            Assert.Equal("0", Day(r, 18).GetAttribute("tabindex"));

            Navigate(calendar, """["ArrowUp", false]""");
            Navigate(calendar, """["ArrowUp", false]""");
            Navigate(calendar, """["ArrowUp", false]""");
            Assert.Equal("June 2026", Caption(r));
            Assert.Equal(Day(r, 27), r.Focused);
        }
    }

    [Fact]
    public void Under_rtl_the_left_arrow_moves_forward()
    {
        var (r, scripts) = Render(new BaseCalendar { Dir = Direction.Rtl });
        using (r)
        {
            Assert.Equal("rtl", r.Find("[data-slot=calendar]").GetAttribute("dir"));
            Navigate(scripts.Find("calendar.createCalendar"), """["ArrowLeft", false]""");
            Assert.Equal(Day(r, 18), r.Focused);
        }
    }

    [Fact]
    public void Two_months_show_side_by_side_with_the_buttons_on_the_outer_edges()
    {
        var (r, _) = Render(new BaseCalendar { NumberOfMonths = 2 });
        using (r)
        {
            var months = r.FindAll("[data-slot=calendar-month]");
            Assert.Equal(2, months.Count);
            Assert.Single(months[0].FindAll("[data-slot=calendar-button-previous]"));
            Assert.Empty(months[0].FindAll("[data-slot=calendar-button-next]"));
            Assert.Single(months[1].FindAll("[data-slot=calendar-button-next]"));
            Assert.Equal("July 2026", months[1].Find("[data-slot=calendar-caption-label]").Text);
        }
    }

    [Fact]
    public void Hidden_outside_days_leave_empty_cells_and_a_week_number_column_can_lead()
    {
        var (r, _) = Render(new BaseCalendar { ShowOutsideDays = false, ShowWeekNumber = true });
        using (r)
        {
            Assert.Empty(r.FindAll("[data-outside]"));
            Assert.Equal(5, r.FindAll("[data-slot=calendar-week-number]").Count);
            Assert.Equal(30, r.FindAll("[data-slot=calendar-day-button]").Count);
        }
    }

    [Fact]
    public void The_caption_pickers_are_selects_that_move_the_grid()
    {
        using var r = TestRenderer.Render(new BlaizioNw.Ui.BzCalendar
        {
            CaptionLayout = CalendarCaptionLayout.Dropdown,
            FromYear = 2025,
            ToYear = 2027,
            Culture = CultureInfo.InvariantCulture,
            Today = Today,
            DefaultMonth = Today,
        }, new Services().Add<IBzScripts>(new FakeScripts()));
        var month = r.Find("button[aria-label=Month]");
        Assert.Equal("combobox", month.GetAttribute("role"));
        Assert.Contains("June", month.Text);
        Assert.Contains("2026", r.Find("button[aria-label=Year]").Text);

        r.Click(month);
        r.Click(r.FindAll("[role=option]").Single(o => o.Text.Contains("July")));
        Assert.Contains("July", r.Find("button[aria-label=Month]").Text);
        Assert.Equal("Month", r.Focused?.GetAttribute("aria-label"));   // the new caption's picker
        Assert.Equal(31, r.FindAll("[data-slot=calendar-day-button]").Count(b => !b.HasAttribute("data-outside")));   // June has 30

        r.Click(r.Find("button[aria-label=Year]"));
        r.Click(r.FindAll("[role=option]").Single(o => o.Text == "2027"));
        Assert.Contains("2027", r.Find("button[aria-label=Year]").Text);
        Assert.Equal("Year", r.Focused?.GetAttribute("aria-label"));
        Assert.Contains("July", r.Find("button[aria-label=Month]").Text);
    }
}
