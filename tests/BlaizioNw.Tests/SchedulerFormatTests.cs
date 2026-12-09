using BlaizioNw.Tests.SchedulerChrome;

namespace BlaizioNw.Tests;

/// <summary>The words and lists of BlaizioNw.Scheduler's toolbar, menu and editor.</summary>
public class SchedulerFormatTests
{
    [Fact]
    public void Span_reads_as_day_date_month_and_time()
    {
        var text = SchedulerFormat.Span(new DateTime(2026, 12, 16, 11, 0, 0), new DateTime(2026, 12, 17, 11, 0, 0));

        Assert.Equal("Wed 16 Dec 11:00 – Thu 17 Dec 11:00", text);
    }

    [Fact]
    public void History_title_names_the_edit_or_says_there_is_none()
    {
        Assert.Equal("Undo “Move Job 4”", SchedulerFormat.HistoryTitle("Undo", "Move Job 4"));
        Assert.Equal("Nothing to redo", SchedulerFormat.HistoryTitle("Redo", null));
    }

    [Theory]
    [InlineData(1000, 6, 133.333)]   // Days: 1,000 px is about 167 hours, 80% of it
    [InlineData(1000, 0.055, 14545.45)]
    [InlineData(500, 480, 0.833)]
    [InlineData(0, 6, 0)]
    public void Page_hours_are_most_of_the_visible_span_at_any_scale(double body, double pph, double hours)
    {
        Assert.Equal(hours, SchedulerFormat.PageHours(body, pph), 2);
    }

    // The timeline's range and presets (TimelineModel.MinScale, MaxScale, Presets).
    private const double Min = 0.055, Max = 480;
    private static readonly (string, double)[] Presets = [("Hours", 40), ("Days", 6), ("Weeks", 1.25), ("Months", 0.165), ("Quarters", 0.055)];

    [Fact]
    public void Zoom_slider_is_logarithmic_with_the_ends_at_min_and_max()
    {
        Assert.Equal(0, SchedulerFormat.SliderFromScale(Min, Min, Max));
        Assert.Equal(SchedulerFormat.ZoomSteps, SchedulerFormat.SliderFromScale(Max, Min, Max));
        // The geometric middle of the range is the middle of the slider.
        Assert.Equal(500, SchedulerFormat.SliderFromScale(Math.Sqrt(Min * Max), Min, Max));
        Assert.Equal(Math.Sqrt(Min * Max), SchedulerFormat.ScaleFromSlider(500, Min, Max), 6);
        // Out of range clamps.
        Assert.Equal(0, SchedulerFormat.SliderFromScale(0.001, Min, Max));
        Assert.Equal(Max, SchedulerFormat.ScaleFromSlider(5000, Min, Max), 6);
    }

    [Theory]
    [InlineData(40)]
    [InlineData(6)]
    [InlineData(1.25)]
    [InlineData(0.165)]
    public void Zoom_slider_round_trips_a_preset_to_itself(double pph)
    {
        var back = SchedulerFormat.ScaleFromSlider(SchedulerFormat.SliderFromScale(pph, Min, Max), Min, Max);
        // A step is about 0.9%: the round trip lands close enough to snap back to the preset.
        Assert.NotNull(SchedulerFormat.NearPreset(back, Presets));
        Assert.Equal(pph, back, pph * 0.006);
    }

    [Theory]
    [InlineData(6, "Days")]
    [InlineData(0.055, "Quarters")]
    [InlineData(3, "between Days and Weeks")]
    [InlineData(20, "between Hours and Days")]
    [InlineData(0.5, "between Weeks and Months")]
    [InlineData(100, "more detail than Hours")]
    public void Zoom_value_text_names_the_preset_or_the_two_around_it(double pph, string text)
    {
        Assert.Equal(text, SchedulerFormat.ZoomValueText(pph, Presets));
    }

    [Fact]
    public void Preset_label_is_custom_between_presets()
    {
        Assert.Equal("Weeks", SchedulerFormat.PresetLabel("Weeks"));
        Assert.Equal("Custom", SchedulerFormat.PresetLabel(null));
        Assert.Equal("Days", SchedulerFormat.NearPreset(6.03, Presets));
        Assert.Null(SchedulerFormat.NearPreset(6.5, Presets));
    }

    [Fact]
    public void Popover_room_keeps_below_a_sticky_header_and_on_screen()
    {
        // A bar near the top, under a 64 px header: below, as tall as the rest of the screen.
        Assert.Equal((true, 900 - 130 - 6 - 8), SchedulerFormat.PopoverRoom(100, 130, 64, 900, 6));
        // Near the bottom: above, and not over the header.
        Assert.Equal((false, 800 - 6 - 8 - 64), SchedulerFormat.PopoverRoom(800, 830, 64, 900, 6));
        // A bar half under the header counts from the header's edge.
        Assert.Equal((true, 900 - 64 - 6 - 8), SchedulerFormat.PopoverRoom(40, 60, 64, 900, 6));
        // Unknown screen: below, uncapped. A tiny one still gets 160 px (it scrolls).
        Assert.True(SchedulerFormat.PopoverRoom(10, 20, 0, 0, 6).Below);
        Assert.Equal(160, SchedulerFormat.PopoverRoom(100, 120, 90, 200, 6).Room);
    }

    [Theory]
    [InlineData("Stack", "grows")]
    [InlineData("Pack", "thinner")]
    [InlineData("Overlap", "over each other")]
    public void Layout_hint_says_what_the_layout_does(string layout, string words)
    {
        Assert.Contains(words, SchedulerFormat.LayoutHint(layout));
    }

    [Theory]
    [InlineData(4, 240)]
    [InlineData(1.3, 75)]
    [InlineData(0.1, 15)]
    [InlineData(0.375, 30)]
    public void Work_is_whole_quarter_hours_and_at_least_one(double hours, double minutes)
    {
        Assert.Equal(TimeSpan.FromMinutes(minutes), SchedulerFormat.WorkFromHours(hours));
    }

    [Fact]
    public void Validation_refuses_an_empty_name_and_no_work()
    {
        Assert.NotNull(SchedulerFormat.NameError("  "));
        Assert.Null(SchedulerFormat.NameError("Job 4"));
        Assert.NotNull(SchedulerFormat.WorkError(0));
        Assert.NotNull(SchedulerFormat.WorkError(double.NaN));
        Assert.Null(SchedulerFormat.WorkError(0.25));
    }

    [Fact]
    public void Matches_are_capped_and_keep_the_current_resource_first()
    {
        var names = Enumerable.Range(1, 5000).Select(i => $"Crew {i}").ToArray();

        var all = SchedulerFormat.Matches(names, "", 50, "Crew 4200");
        Assert.Equal(50, all.Count);
        Assert.Equal("Crew 4200", all[0]);
        Assert.Equal("Crew 1", all[1]);

        // The field showing the selection counts as no search.
        Assert.Equal(all, SchedulerFormat.Matches(names, "Crew 4200", 50, "Crew 4200"));

        var typed = SchedulerFormat.Matches(names, "crew 42", 50, "Crew 1");
        Assert.All(typed, n => Assert.Contains("Crew 42", n));
        Assert.Equal("Crew 42", typed[0]);
        Assert.Equal(111, SchedulerFormat.CountMatches(names, "crew 42"));
        Assert.Empty(SchedulerFormat.Matches(names, "Paint", 50));
    }

    [Fact]
    public void Repeated_names_get_unique_keys()
    {
        Assert.Equal(["QA", "Paint", "QA (#2)"], SchedulerFormat.UniqueKeys(["QA", "Paint", "QA"]));
    }

    [Fact]
    public void When_reads_as_a_span_or_as_a_milestone()
    {
        var start = new DateTime(2026, 12, 16, 11, 0, 0);

        Assert.Equal("Milestone on Wed 16 Dec 11:00", SchedulerFormat.When(start, start, milestone: true));
        Assert.Equal("Scheduled Wed 16 Dec 11:00 – Thu 17 Dec 11:00", SchedulerFormat.When(start, start.AddDays(1), milestone: false));
    }

    [Theory]
    [InlineData(0.6, "60%", 60)]
    [InlineData(0, "0%", 0)]
    [InlineData(1, "100%", 100)]
    [InlineData(0.333, "33%", 35)]
    [InlineData(1.4, "100%", 100)]
    [InlineData(double.NaN, "0%", 0)]
    public void Percent_is_shown_whole_and_the_slider_takes_steps_of_five(double done, string text, double step)
    {
        Assert.Equal(text, SchedulerFormat.Percent(done));
        Assert.Equal(step, SchedulerFormat.PercentStep(done));
    }

    [Theory]
    [InlineData(2.5, 150)]
    [InlineData(0.1, 0)]
    [InlineData(0.2, 15)]
    [InlineData(0, 0)]
    [InlineData(-3, -180)]
    [InlineData(-0.6, -30)]
    [InlineData(double.NaN, 0)]
    [InlineData(double.PositiveInfinity, 0)]
    public void Lag_is_whole_quarter_hours_and_below_zero_a_lead(double hours, double minutes)
    {
        Assert.Equal(TimeSpan.FromMinutes(minutes), SchedulerFormat.LagFromHours(hours));
    }

    [Theory]
    [InlineData(0, "Lag", "No lag: one follows the other at once.")]
    [InlineData(2.5, "Lag", "2.5 h of lag: working time between the two.")]
    [InlineData(-2, "Lead", "2 h of lead: the two overlap by that much.")]
    [InlineData(-0.1, "Lag", "No lag: one follows the other at once.")]
    public void Lag_and_lead_read_in_words(double hours, string word, string hint)
    {
        Assert.Equal(word, SchedulerFormat.LagWord(hours));
        Assert.Equal(hint, SchedulerFormat.LagHint(hours));
    }

    [Theory]
    [InlineData(0, "Finish to start: Pour cannot start before Dig finishes.")]
    [InlineData(1, "Start to start: Pour cannot start before Dig starts.")]
    [InlineData(2, "Finish to finish: Pour cannot finish before Dig finishes.")]
    [InlineData(3, "Start to finish: Pour cannot finish before Dig starts.")]
    public void Link_types_explain_themselves_with_both_names(int type, string line)
    {
        Assert.Equal(line, SchedulerFormat.LinkTypeExplanation(type, "Dig", "Pour"));
        Assert.StartsWith(SchedulerFormat.LinkTypeName(type) + ":", line);
    }

    [Theory]
    [InlineData(480, "8 h")]
    [InlineData(90, "1 h 30 min")]
    [InlineData(45, "45 min")]
    [InlineData(0, "0 h")]
    [InlineData(-90, "−1 h 30 min")]
    public void Durations_read_in_hours_and_minutes(double minutes, string text)
    {
        Assert.Equal(text, SchedulerFormat.Duration(TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void Effort_driven_work_is_shared_by_the_units()
    {
        var work = TimeSpan.FromHours(16);
        Assert.Equal(TimeSpan.FromHours(8), SchedulerFormat.DurationOf(work, true, 2));
        Assert.Equal(work, SchedulerFormat.DurationOf(work, false, 2));
        Assert.Equal(work, SchedulerFormat.DurationOf(work, true, 0));
        Assert.Equal("Takes 8 h (16 h of work shared by 2 resources).", SchedulerFormat.DurationLine(work, true, 2, 2));
        Assert.Equal("Takes 16 h on each resource.", SchedulerFormat.DurationLine(work, false, 2, 2));
        Assert.Equal("Takes 16 h.", SchedulerFormat.DurationLine(work, false, 1, 1));
        Assert.Equal("A milestone takes no time.", SchedulerFormat.DurationLine(TimeSpan.Zero, true, 1, 1));
    }

    [Fact]
    public void Rules_list_the_dateless_two_first_and_ask_for_a_date()
    {
        Assert.Equal(new[] { 0, 7, 1, 2, 3, 4, 5, 6 }, SchedulerFormat.RuleOrder);
        Assert.Equal("As late as possible", SchedulerFormat.RuleName(7));
        Assert.False(SchedulerFormat.RuleHasDate(0));
        Assert.False(SchedulerFormat.RuleHasDate(7));
        Assert.True(SchedulerFormat.RuleHasDate(5));
        Assert.Null(SchedulerFormat.RuleDateError(0, null));
        Assert.Null(SchedulerFormat.RuleDateError(5, new DateTime(2027, 1, 4)));
        Assert.Equal("Pick a date for “must start on”.", SchedulerFormat.RuleDateError(5, null));
        foreach (var rule in SchedulerFormat.RuleOrder)
        {
            Assert.EndsWith(".", SchedulerFormat.RuleHint(rule));
        }
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1000, true)]
    [InlineData(500, true)]
    [InlineData(-1, false)]
    [InlineData(1001, false)]
    [InlineData(2.5, false)]
    [InlineData(double.NaN, false)]
    public void Priority_is_a_whole_number_up_to_a_thousand(double priority, bool ok)
    {
        Assert.Equal(ok, SchedulerFormat.PriorityError(priority) is null);
    }

    [Fact]
    public void Buffers_and_units_check_their_ranges()
    {
        Assert.Null(SchedulerFormat.BufferError(0));
        Assert.NotNull(SchedulerFormat.BufferError(-1));
        Assert.Equal(TimeSpan.FromMinutes(75), SchedulerFormat.BufferFromHours(1.2));
        Assert.Equal(TimeSpan.Zero, SchedulerFormat.BufferFromHours(-2));
        Assert.Null(SchedulerFormat.UnitsError(50));
        Assert.Null(SchedulerFormat.UnitsError(10000));
        Assert.NotNull(SchedulerFormat.UnitsError(0));
        Assert.NotNull(SchedulerFormat.UnitsError(10001));
        Assert.Equal(0.5, SchedulerFormat.UnitsFromPercent(50));
        Assert.Equal(150, SchedulerFormat.PercentOfUnits(1.5));
    }

    [Fact]
    public void A_resource_listed_twice_is_named()
    {
        Assert.Null(SchedulerFormat.DuplicateError(new[] { "A", "B", null, null }));
        Assert.Equal("B is listed twice.", SchedulerFormat.DuplicateError(new[] { "A", "B", "B" }));
    }

    [Theory]
    [InlineData(180, "+3 h")]
    [InlineData(1680, "+1 d 4 h")]
    [InlineData(15, "+15 min")]
    [InlineData(0, "+0 min")]
    public void Delays_read_in_days_hours_and_minutes(double minutes, string text)
    {
        Assert.Equal(text, SchedulerFormat.Delay(TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void Levelling_reads_as_moves_and_a_count()
    {
        Assert.Equal("Weld frame: Mon 4 Jan 08:00 to Tue 5 Jan 13:00 (+1 d 5 h, split)",
            SchedulerFormat.LevelMove("Weld frame", new DateTime(2027, 1, 4, 8, 0, 0), new DateTime(2027, 1, 5, 13, 0, 0), true));
        Assert.Equal("Levelled: 12 events moved, 2 split", SchedulerFormat.LevelToast(12, 2));
        Assert.Equal("Levelled: 1 event moved", SchedulerFormat.LevelToast(1, 0));
        Assert.Equal("Nothing needed to move", SchedulerFormat.LevelToast(0, 0));
        Assert.Null(SchedulerFormat.MaxDelayError(null));
        Assert.Null(SchedulerFormat.MaxDelayError(8));
        Assert.NotNull(SchedulerFormat.MaxDelayError(0));
        Assert.Null(SchedulerFormat.RangeError(new DateTime(2027, 1, 4), null));
        Assert.NotNull(SchedulerFormat.RangeError(new DateTime(2027, 1, 4), new DateTime(2027, 1, 4)));
    }

    [Theory]
    [InlineData("Remove the constraint", "Removed the constraint")]
    [InlineData("Pin it there", "Pinned it there")]
    [InlineData("Drop the link", "Dropped the link")]
    [InlineData("Level Paint 002", "Levelled Paint 002")]
    [InlineData("Keep it", "Keep it")]
    public void A_fix_reads_as_done(string label, string text)
    {
        Assert.Equal(text, SchedulerFormat.FixToast(label));
    }

    [Fact]
    public void Counts_read_as_events_and_selected()
    {
        Assert.Equal("1 event", SchedulerFormat.Events(1));
        Assert.Equal("1,204 events", SchedulerFormat.Events(1204));
        Assert.Equal("5 selected", SchedulerFormat.Selected(5));
    }

    [Theory]
    [InlineData("Delete Job 42 · Build", "Deleted “Job 42 · Build”: 3 events changed.", 1, 2, "Deleted “Job 42 · Build”")]
    [InlineData("Delete 5 events", "Deleted 5 events (Ctrl+Z brings them back): 9 events changed.", 5, 4, "Deleted 5 events")]
    [InlineData("Delete Job 1 · Prepare", "Cut 1 event: Ctrl+V pastes it under the pointer.", 1, 0, "Cut “Job 1 · Prepare”")]
    [InlineData("Level resources", "Levelled 3,077 overlapping events by delaying 1,204", 0, 1204, "Levelled: 1,204 events delayed")]
    [InlineData("Paste 3 events", "Pasted 3 events on Paint 002", 0, 3, "Pasted 3 events")]
    [InlineData("Unlink Job 1 · Build → Job 1 · Finish", "Unlinked: …", 0, 1, "Removed link")]
    public void Edits_that_deserve_a_toast_name_what_happened(string label, string lastAction, int removed, int updated, string toast)
    {
        Assert.Equal(toast, SchedulerFormat.EditToast(label, lastAction, removed, updated));
    }

    [Theory]
    [InlineData("Move Job 4", "Moved")]
    [InlineData("Resize Job 4", "Resized")]
    [InlineData("Rename Job 4", "Renamed")]
    [InlineData("Progress of Job 4", "“Job 4” is 60% done")]
    [InlineData("Delete Job 4", "Undid “Add Job 4”")]
    [InlineData("Level resources", "Redid “Level resources”")]
    [InlineData(null, "Anything")]
    public void Ordinary_edits_undo_and_redo_get_no_toast(string? label, string lastAction)
    {
        Assert.Null(SchedulerFormat.EditToast(label, lastAction, 0, 1));
    }

    [Theory]
    [InlineData("Not allowed: moving “Job 4” to QA 001.", true)]
    [InlineData("Not linked: “B” waiting for “A” would make a loop (A → B → A).", true)]
    [InlineData("Moved “Job 4”", false)]
    [InlineData(null, false)]
    public void Refusals_are_told_apart(string? lastAction, bool refused)
    {
        Assert.Equal(refused, SchedulerFormat.IsRefusal(lastAction));
    }

    [Theory]
    [InlineData(0, "neutral", "Neutral")]
    [InlineData(1, "accent", "Accent")]
    [InlineData(2, "warning", "Warning")]
    [InlineData(3, "danger", "Danger")]
    public void Tones_have_a_token_name_and_a_label(int tone, string name, string label)
    {
        Assert.Equal(name, SchedulerFormat.ToneName(tone));
        Assert.Equal(label, SchedulerFormat.ToneLabel(tone));
    }

    [Theory]
    [InlineData("2026-03-02T09:07:00", "2026-03-02T09:00:00")]
    [InlineData("2026-03-02T09:08:00", "2026-03-02T09:15:00")]
    [InlineData("2026-03-02T09:07:30", "2026-03-02T09:15:00")]
    [InlineData("2026-03-02T23:53:00", "2026-03-03T00:00:00")]
    [InlineData("2026-03-02T10:45:00", "2026-03-02T10:45:00")]
    public void A_pointer_time_snaps_to_the_nearest_quarter_hour(string at, string expected)
    {
        Assert.Equal(DateTime.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            SchedulerFormat.QuarterHour(DateTime.Parse(at, System.Globalization.CultureInfo.InvariantCulture)));
    }

    // ---- touch and 0.7.0 ------------------------------------------------------------------------------

    [Fact]
    public void Touch_actions_each_have_one_item_with_plain_words()
    {
        // The timeline's TouchActions flags, 1 to 1024.
        var flags = SchedulerFormat.TouchActionItems.Select(i => i.Flag).ToArray();
        Assert.Equal(11, flags.Length);
        Assert.Equal(flags.Length, flags.Distinct().Count());
        Assert.Equal(2047, flags.Aggregate(0, (a, f) => a | f));
        Assert.Equal(flags.Length, SchedulerFormat.TouchActionItems.Select(i => i.Part).Distinct().Count());
        Assert.Equal(
            ["Edit", "Rename", "Select several", "Pin here", "Unpin", "Move all parts", "Make milestone", "Paste", "Copy", "Cut", "Delete"],
            SchedulerFormat.TouchActionItems.Select(i => i.Label).ToArray());
    }

    [Fact]
    public void Touch_action_item_is_there_only_when_its_flag_is()
    {
        Assert.Equal("Pin here", SchedulerFormat.TouchActionItem(2 | 512, 2)?.Label);
        Assert.Null(SchedulerFormat.TouchActionItem(512, 2));
        Assert.Null(SchedulerFormat.TouchActionItem(2047, 4096));
    }

    [Theory]
    [InlineData(true, true, true, true, null)]
    [InlineData(false, true, true, true, "Locked")]
    [InlineData(true, false, false, false, "Locked")]
    [InlineData(true, false, true, true, "Partly locked")]
    [InlineData(true, true, true, false, "Partly locked")]
    public void Lock_badge_says_how_much_is_locked(bool editable, bool move, bool resize, bool row, string? text)
    {
        Assert.Equal(text, SchedulerFormat.LockText(editable, move, resize, row));
    }

    [Fact]
    public void Only_between_counts_the_whole_until_day()
    {
        var day = new DateTime(2026, 12, 18);
        Assert.Equal(new DateTime(2026, 12, 19), SchedulerFormat.AreaEnd(day));
        Assert.Equal(day, SchedulerFormat.UntilDay(new DateTime(2026, 12, 19)));
        Assert.Equal(day, SchedulerFormat.UntilDay(new DateTime(2026, 12, 18, 15, 0, 0)));
        Assert.Null(SchedulerFormat.AreaEnd(null));
        Assert.Null(SchedulerFormat.UntilDay(null));
    }

    [Fact]
    public void Only_between_refuses_an_until_before_the_from()
    {
        Assert.NotNull(SchedulerFormat.OnlyBetweenError(new DateTime(2026, 12, 18), new DateTime(2026, 12, 17)));
        Assert.Null(SchedulerFormat.OnlyBetweenError(new DateTime(2026, 12, 18), new DateTime(2026, 12, 18)));
        Assert.Null(SchedulerFormat.OnlyBetweenError(null, new DateTime(2026, 12, 17)));
        Assert.Equal("Empty: it may go anywhere in time.", SchedulerFormat.OnlyBetweenHint(null, null));
        Assert.Equal("Not before Fri 18 Dec.", SchedulerFormat.OnlyBetweenHint(new DateTime(2026, 12, 18), null));
    }

    [Theory]
    [InlineData("8", "18", 8, 18)]
    [InlineData("0", "24", 0, 24)]
    [InlineData("18", "8", -1, -1)]
    [InlineData("8", "8", -1, -1)]
    [InlineData(null, "8", -1, -1)]
    public void Working_hours_need_an_end_after_the_start(string? from, string? to, int f, int t)
    {
        var hours = SchedulerFormat.WorkingHours(from, to);
        Assert.Equal(f < 0 ? null : (f, t), hours);
        Assert.Equal("08:00", SchedulerFormat.Hour(8));
        Assert.Equal("24:00", SchedulerFormat.Hour(24));
    }
}
