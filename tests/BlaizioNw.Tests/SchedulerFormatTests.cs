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
    [InlineData(0, 8)]
    [InlineData(1, 72)]
    [InlineData(2, 336)]
    public void Page_step_grows_with_the_zoom(int zoom, double hours)
    {
        Assert.Equal(TimeSpan.FromHours(hours), SchedulerFormat.PageStep(zoom));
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
    [InlineData(-3, 0)]
    [InlineData(double.NaN, 0)]
    public void Lag_is_whole_quarter_hours_and_never_negative(double hours, double minutes)
    {
        Assert.Equal(TimeSpan.FromMinutes(minutes), SchedulerFormat.LagFromHours(hours));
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
}
