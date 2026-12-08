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
}
