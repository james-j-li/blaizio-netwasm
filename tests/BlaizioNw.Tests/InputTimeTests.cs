using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class InputTimeTests
{
    [Theory]
    [InlineData("1", 23, 1, false)]          // could still become 1x
    [InlineData("3", 23, 3, true)]           // 3x would be past 23: complete
    [InlineData("14", 23, 14, true)]         // full
    [InlineData("597", 59, 7, true)]         // "59" then "7": the last two, "97", is past 59 -> 7
    [InlineData("a", 59, null, false)]       // a letter is no digit
    [InlineData("", 59, null, false)]
    [InlineData("0", 12, 0, false)]
    public void A_typed_segment_keeps_digits_and_knows_when_it_is_complete(string text, int max, int? number, bool done)
    {
        var entry = DigitSegment.Read(text, 2, max);
        Assert.Equal(number, entry.Number);
        Assert.Equal(done, entry.Done);
    }

    [Fact]
    public void Native_values_parse_and_format_in_24_hours()
    {
        Assert.Equal(new TimeSpan(14, 30, 0), TimeSegments.ParseNative("14:30"));
        Assert.Equal(new TimeSpan(14, 30, 5), TimeSegments.ParseNative("14:30:05.250"));
        Assert.Null(TimeSegments.ParseNative(""));
        Assert.Null(TimeSegments.ParseNative("25:00"));
        Assert.Null(TimeSegments.ParseNative("1x:00"));
        Assert.Equal("09:05", TimeSegments.FormatNative(new TimeSpan(9, 5, 7), seconds: false));
        Assert.Equal("09:05:07", TimeSegments.FormatNative(new TimeSpan(9, 5, 7), seconds: true));
        Assert.Null(TimeSegments.FormatNative(null, false));
    }

    [Fact]
    public void Arrows_wrap_on_the_step_grid_and_start_an_empty_segment_at_an_end()
    {
        var model = new TimeSegments(twelveHour: false, seconds: false, minuteStep: 15);
        model.Arrow(TimePart.Minute, "ArrowDown");
        Assert.Equal("45", model.Shown(TimePart.Minute));
        model.Arrow(TimePart.Minute, "ArrowUp");
        Assert.Equal("00", model.Shown(TimePart.Minute));
        model.Arrow(TimePart.Hour, "ArrowDown");
        Assert.Equal("23", model.Shown(TimePart.Hour));
        model.Arrow(TimePart.Hour, "ArrowUp");
        Assert.Equal("00", model.Shown(TimePart.Hour));
        Assert.Equal(TimeSpan.Zero, model.Compose());
    }

    [Fact]
    public void A_twelve_hour_face_shows_1_to_12_and_keeps_the_meridiem()
    {
        var model = new TimeSegments(twelveHour: true, seconds: false, minuteStep: 1);
        model.Load(new TimeSpan(0, 15, 0));
        Assert.Equal("12", model.Shown(TimePart.Hour));
        Assert.False(model.Pm);

        Assert.True(model.MeridiemKey("p"));
        Assert.Equal(new TimeSpan(12, 15, 0), model.Compose());
        Assert.False(model.MeridiemKey("p"));   // already PM

        model.Type(TimePart.Hour, "3");
        Assert.Equal(new TimeSpan(15, 15, 0), model.Compose());
    }

    private static BzInputTime Segmented(Signal<TimeSpan?> value, InputTimeHourCycle cycle, bool seconds = false) => new()
    {
        Value = value,
        HourCycle = cycle,
        ShowSeconds = seconds,
        Name = "at",
        InputAttributes = [Id("row")],
    };

    [Fact]
    public void Typing_fills_the_segments_moves_the_focus_and_sets_the_time()
    {
        var value = new Signal<TimeSpan?>(null);
        using var r = TestHost.Render(Segmented(value, InputTimeHourCycle.TwentyFourHour));
        var hour = r.Find("input[aria-label=Hour]");
        var minute = r.Find("input[aria-label=Minute]");

        r.Focus(hour);
        r.Input(hour, "1");
        Assert.Equal("1", hour.Value);                 // still typing: not padded
        Assert.Equal(hour, r.Focused);
        r.Input(hour, "18");
        Assert.Equal("18", hour.Value);
        Assert.Equal(minute, r.Focused);
        Assert.Null(value.Value);                      // no minute yet

        r.Input(minute, "7");
        Assert.Equal(new TimeSpan(18, 7, 0), value.Value);
        Assert.Equal("07", minute.Value);
        Assert.Equal("18:07", r.Find("input[type=hidden][name=at]").GetAttribute("value"));
    }

    [Fact]
    public void A_letter_is_taken_back_out_and_clearing_a_segment_clears_the_time()
    {
        var value = new Signal<TimeSpan?>(new TimeSpan(8, 30, 0));
        using var r = TestHost.Render(Segmented(value, InputTimeHourCycle.TwentyFourHour));
        var minute = r.Find("input[aria-label=Minute]");

        r.Input(minute, "");
        Assert.Null(value.Value);
        Assert.Empty(r.FindAll("input[type=hidden]"));

        r.Input(minute, "x");
        Assert.Equal("", minute.Value);
    }

    [Fact]
    public void A_time_set_from_outside_reaches_the_segments()
    {
        var value = new Signal<TimeSpan?>(new TimeSpan(8, 30, 0));
        using var r = TestHost.Render(Segmented(value, InputTimeHourCycle.TwelveHour));
        Assert.Equal("08", r.Find("input[aria-label=Hour]").Value);

        value.Value = new TimeSpan(21, 5, 0);

        Assert.Equal("09", r.Find("input[aria-label=Hour]").Value);
        Assert.Equal("05", r.Find("input[aria-label=Minute]").Value);
        Assert.Equal("PM", r.Find("button[aria-label='AM or PM']").Text);
    }

    [Fact]
    public void The_meridiem_toggle_flips_the_hour_by_click_and_by_key()
    {
        var value = new Signal<TimeSpan?>(new TimeSpan(9, 0, 0));
        using var r = TestHost.Render(Segmented(value, InputTimeHourCycle.TwelveHour));
        var toggle = r.Find("button[aria-label='AM or PM']");
        Assert.Equal("AM", toggle.Text);

        r.Click(toggle);
        Assert.Equal(new TimeSpan(21, 0, 0), value.Value);
        Assert.Equal("PM", toggle.Text);

        r.KeyDown(toggle, "a");
        Assert.Equal(new TimeSpan(9, 0, 0), value.Value);
    }

    [Fact]
    public void The_native_face_reads_the_change_event()
    {
        var value = new Signal<TimeSpan?>(null);
        using var r = TestHost.Render(new BzInputTime { Value = value, MinuteStep = 15 });
        var input = r.Find("input[type=time]");
        Assert.Equal("900", input.GetAttribute("step"));
        Assert.Equal("Time", input.GetAttribute("aria-label"));

        r.Change(input, "07:45");

        Assert.Equal(new TimeSpan(7, 45, 0), value.Value);
        Assert.NotNull(r.Find("[data-slot=input-time] [data-slot=input-time-icon] svg"));
    }
}
