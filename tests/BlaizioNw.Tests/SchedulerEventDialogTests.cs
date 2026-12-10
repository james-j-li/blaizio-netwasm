using BlaizioNw.Tests.SchedulerChrome;
using Scheduling;

namespace BlaizioNw.Tests;

/// <summary>
/// The full event editor's arithmetic and rules (BlaizioNw.Scheduler.EventDialog): its start, end, duration and effort agree with
/// what the engine schedules on random inputs; custom fields are checked; a checklist gives the percent done; the details store
/// follows Undo and Redo.
/// </summary>
public class SchedulerEventDialogTests
{
    private static readonly DateTime Monday = new(2026, 3, 2);

    private static WorkCalendar Calendar(Random rnd)
    {
        var c = rnd.Next(3) switch
        {
            0 => WorkCalendar.Standard(),
            1 => new WorkCalendar([new WorkInterval(TimeSpan.FromHours(8), TimeSpan.FromHours(12)), new WorkInterval(TimeSpan.FromHours(13), TimeSpan.FromHours(17))],
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday),
            _ => new WorkCalendar(TimeSpan.FromHours(7), TimeSpan.FromHours(15), DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday),
        };
        if (rnd.Next(2) == 0)
        {
            c.AddHoliday(Monday.AddDays(rnd.Next(1, 12)));
        }

        return c;
    }

    [Fact]
    public void Times_agree_with_the_engine_on_random_inputs()
    {
        var rnd = new Random(20261210);
        for (var i = 0; i < 400; i++)
        {
            var cal = Calendar(rnd);
            var s = new Schedule(cal, Monday);
            var a = s.AddResource("A");
            var b = s.AddResource("B");
            var effortDriven = rnd.Next(2) == 0;
            var units = rnd.Next(1, 5) * 0.25;
            var second = rnd.Next(0, 5) * 0.25;
            var total = units + second;
            var duration = TimeSpan.FromMinutes(15 * rnd.Next(1, 120));
            var asked = Monday.AddDays(rnd.Next(0, 10)).AddMinutes(15 * rnd.Next(0, 96));

            // What the editor sends for what it shows...
            var work = SchedulerEventTime.WorkOf(duration, total, effortDriven);
            var e = s.AddEvent("E", a.Id, work, asked);
            s.SetUnits(e.Id, a.Id, units);
            if (second > 0)
            {
                s.AddAssignment(e.Id, b.Id, second);
            }

            s.SetEffortDriven(e.Id, effortDriven);

            // ...is what the engine makes of it: the same start, duration and end.
            Assert.Equal(SchedulerEventTime.StartOf(cal, asked), e.Start);
            var expected = SchedulerEventTime.DurationOfWork(work, total, effortDriven);
            Assert.Equal(expected, e.Duration);
            Assert.True(Math.Abs((e.Duration - duration).TotalMinutes) <= 1, $"duration {e.Duration} for {duration} at {total}");
            Assert.Equal(SchedulerEventTime.EndOf(cal, e.Start, e.Duration), e.End);

            // The duration between start and end is the duration; the effort round-trips.
            Assert.Equal(e.Duration, SchedulerEventTime.DurationOf(cal, e.Start, e.End));
            var effort = SchedulerEventTime.EffortHours(e.Duration, total);
            Assert.True(Math.Abs((SchedulerEventTime.DurationOfEffort(effort, total) - e.Duration).TotalMinutes) <= 1);
        }
    }

    [Fact]
    public void An_end_after_a_day_off_says_so()
    {
        var cal = WorkCalendar.Standard();
        var friday = Monday.AddDays(4).AddHours(13);
        var end = SchedulerEventTime.EndOf(cal, friday, TimeSpan.FromHours(8));
        var x = SchedulerEventTime.Explain(cal, friday, end);
        Assert.Equal(EndReason.DayOff, x.Reason);
        Assert.Equal(DayOfWeek.Saturday, x.Day.DayOfWeek);
    }

    [Fact]
    public void An_end_the_next_morning_says_work_stops_overnight()
    {
        var cal = WorkCalendar.Standard();
        var start = Monday.AddHours(15);
        var end = SchedulerEventTime.EndOf(cal, start, TimeSpan.FromHours(4));
        var x = SchedulerEventTime.Explain(cal, start, end);
        Assert.Equal(EndReason.Overnight, x.Reason);
        Assert.Equal(EndReason.None, SchedulerEventTime.Explain(cal, start, start.AddHours(1)).Reason);
    }

    [Fact]
    public void An_afternoon_off_is_named()
    {
        var cal = WorkCalendar.Standard();
        var wednesday = Monday.AddDays(2);
        cal.AddException(new CalendarException("Half day", wednesday, wednesday, true, [new WorkInterval(TimeSpan.FromHours(9), TimeSpan.FromHours(12))]));
        var start = wednesday.AddHours(9);
        var end = SchedulerEventTime.EndOf(cal, start, TimeSpan.FromHours(8));
        var x = SchedulerEventTime.Explain(cal, start, end);
        Assert.Equal(EndReason.PartOff, x.Reason);
        Assert.True(x.Afternoon);
        Assert.Equal(wednesday, x.Day);
    }

    [Theory]
    [InlineData("text", null, true, null, null, "FieldRequired")]
    [InlineData("text", "  ", true, null, null, "FieldRequired")]
    [InlineData("text", null, false, null, null, null)]
    [InlineData("text", "abcdef", false, null, 5.0, "FieldMax:5")]
    [InlineData("number", "x", false, null, null, "FieldNumber")]
    [InlineData("number", "4", false, 5.0, null, "FieldMin:5")]
    [InlineData("number", "12.5", false, 0.0, 10.0, "FieldMax:10")]
    [InlineData("number", "7.25", true, 0.0, 10.0, null)]
    [InlineData("date", "2026-02-30", false, null, null, "FieldDate")]
    [InlineData("date", "2026-02-28", true, null, null, null)]
    [InlineData("switch", null, true, null, null, null)]
    [InlineData("switch", "maybe", false, null, null, "FieldOption")]
    public void Fields_are_checked(string kind, string? value, bool required, double? min, double? max, string? error) =>
        Assert.Equal(error, SchedulerEventRules.FieldError(kind, value, required, min, max, null));

    [Fact]
    public void A_select_takes_only_its_options()
    {
        Assert.Equal("FieldOption", SchedulerEventRules.FieldError("select", "c", false, null, null, ["a", "b"]));
        Assert.Null(SchedulerEventRules.FieldError("select", "b", true, null, null, ["a", "b"]));
    }

    [Fact]
    public void A_checklist_gives_the_percent_done()
    {
        Assert.Null(SchedulerEventRules.ChecklistPercent([]));
        Assert.Equal(0, SchedulerEventRules.ChecklistPercent([false, false]));
        Assert.Equal(33, SchedulerEventRules.ChecklistPercent([true, false, false]));
        Assert.Equal(67, SchedulerEventRules.ChecklistPercent([true, true, false]));
        Assert.Equal(100, SchedulerEventRules.ChecklistPercent([true, true]));
    }

    [Theory]
    [InlineData("low", 250)]
    [InlineData("normal", 500)]
    [InlineData("high", 750)]
    [InlineData("urgent", 1000)]
    public void Priorities_round_trip(string level, int priority)
    {
        Assert.Equal(priority, SchedulerEventRules.PriorityOf(level));
        Assert.Equal(level, SchedulerEventRules.LevelOf(priority));
    }

    [Fact]
    public void A_link_back_to_an_earlier_event_is_a_loop()
    {
        var next = new Dictionary<int, int[]> { [1] = [2], [2] = [3], [3] = [] };
        IEnumerable<int> Of(int at) => next.TryGetValue(at, out var n) ? n : [];
        Assert.True(SchedulerEventRules.MakesCycle(3, 1, Of));
        Assert.True(SchedulerEventRules.MakesCycle(2, 2, Of));
        Assert.False(SchedulerEventRules.MakesCycle(1, 3, Of));
    }

    [Fact]
    public void The_details_follow_undo_and_redo()
    {
        var s = new Schedule(WorkCalendar.Standard(), Monday);
        var a = s.AddResource("A");
        var history = new EditHistory(s);
        var store = new SchedulerEventStore();
        store.Attach(history);
        var e = s.AddEvent("E", a.Id, TimeSpan.FromHours(2), Monday);

        var before = store.Get(e.Id);
        var after = before.Clone();
        after.Tags = ["design"];
        after.Checklist = [new SchedulerChecklistItem("Draft", true)];
        using (history.Batch("Edit E"))
        {
            history.SetWork(e.Id, TimeSpan.FromHours(3));
        }

        store.Commit(e.Id, before, after);
        Assert.Equal(["design"], store.Get(e.Id).Tags);

        history.Undo();
        Assert.Empty(store.Get(e.Id).Tags);
        Assert.Equal(TimeSpan.FromHours(2), s.Events[e.Id].Work);

        history.Redo();
        Assert.Equal(["design"], store.Get(e.Id).Tags);
        Assert.Single(store.Get(e.Id).Checklist);
        Assert.Contains("design", store.AllTags());
    }

    [Fact]
    public void Differences_name_what_changed_and_keep_unknown_fields()
    {
        var a = new SchedulerEventDetails { Location = "Room 1" };
        a.Fields["budget"] = "100";
        a.Fields["host-only"] = "kept";
        var b = a.Clone();
        b.Location = "Room 2";
        b.Fields["budget"] = "120";
        var diff = a.Differences(b);
        Assert.NotEmpty(diff);
        Assert.Equal("kept", b.Fields["host-only"]);
        Assert.Empty(a.Differences(a.Clone()));
    }
}
