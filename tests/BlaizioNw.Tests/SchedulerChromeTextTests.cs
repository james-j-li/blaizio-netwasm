using System.Text.RegularExpressions;
using BlaizioNw.Tests.SchedulerChrome;
using Scheduling.Recurrence;

namespace BlaizioNw.Tests;

/// <summary>
/// The scheduler chrome's words in its eleven languages (every key in each, nothing misspelt, the same {0} {1} {2} as English),
/// and the Repeat section's form: to and from a rule, and its one-line summary in English, German and Japanese.
/// </summary>
public class SchedulerChromeTextTests
{
    private static readonly string[] EnglishDays = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
    private static readonly string[] EnglishMonths = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
    private static readonly string[] GermanDays = ["Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag"];
    private static readonly string[] GermanMonths = ["Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember"];
    private static readonly string[] JapaneseDays = ["日曜日", "月曜日", "火曜日", "水曜日", "木曜日", "金曜日", "土曜日"];
    private static readonly string[] JapaneseMonths = ["1月", "2月", "3月", "4月", "5月", "6月", "7月", "8月", "9月", "10月", "11月", "12月"];

    public static TheoryData<string> Languages()
    {
        var data = new TheoryData<string>();
        foreach (var l in SchedulerChromeText.Languages)
        {
            data.Add(l);
        }

        return data;
    }

    [Fact]
    public void Eleven_languages_are_shipped()
    {
        Assert.Equal(["en", "de", "fr", "es", "it", "pt", "nl", "sv", "zh-Hans", "ja", "ar"], SchedulerChromeText.Languages);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_word_is_there_in_each_language(string language)
    {
        var keys = SchedulerChromeText.KeysIn(language);
        var missing = Enum.GetNames<ChromeText>().Where(k => !keys.Contains(k)).ToArray();

        Assert.Empty(missing);
        Assert.Empty(SchedulerChromeText.UnknownIn(language));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Each_word_fills_in_what_the_english_one_does(string language)
    {
        static string Holes(string text) => string.Join(",", Regex.Matches(text, @"\{\d\}").Select(m => m.Value).Order(StringComparer.Ordinal));
        var wrong = Enum.GetValues<ChromeText>()
            .Where(k => Holes(SchedulerChromeText.Get(language, k)) != Holes(SchedulerChromeText.Get("en", k)))
            .ToArray();

        Assert.Empty(wrong);
    }

    [Fact]
    public void A_regional_language_reads_its_own_and_an_unknown_one_reads_english()
    {
        Assert.Equal("Heute", SchedulerChromeText.Get("de-CH", ChromeText.Today));
        Assert.Equal("今日", SchedulerChromeText.Get("ja", ChromeText.Today));
        Assert.Equal("Today", SchedulerChromeText.Get("xx", ChromeText.Today));
        Assert.Equal("Today", SchedulerChromeText.Get(null, ChromeText.Today));
    }

    [Fact]
    public void A_host_changes_a_word()
    {
        SchedulerChromeText.Set("sv", ChromeText.Unplanned, "Att planera");

        try
        {
            Assert.Equal("Att planera", SchedulerChromeText.Get("sv", ChromeText.Unplanned));
            Assert.Equal("Att planera", SchedulerChromeText.Get("sv-FI", ChromeText.Unplanned));
            Assert.Equal("Unplanned", SchedulerChromeText.Get("en", ChromeText.Unplanned));
        }
        finally
        {
            SchedulerChromeText.Set("sv", ChromeText.Unplanned, "Oplanerat");
        }
    }

    [Fact]
    public void Format_fills_in_the_holes()
    {
        Assert.Equal("Undo “Move Job 4”", SchedulerChromeText.Format("en", ChromeText.UndoThis, "Move Job 4"));
        Assert.Equal("„Job 4“ rückgängig machen", SchedulerChromeText.Format("de", ChromeText.UndoThis, "Job 4"));
    }

    // ---- the Repeat form ----------------------------------------------------------------------------

    private static readonly DateTime Start = new(2026, 12, 8, 9, 0, 0);                 // a Tuesday, the second in December

    [Fact]
    public void A_new_form_takes_its_defaults_from_the_start()
    {
        var f = RepeatForm.For(Start);

        Assert.Equal(RepeatKind.None, f.Kind);
        Assert.Equal([DayOfWeek.Tuesday], f.Days);
        Assert.Equal(8, f.DayOfMonth);
        Assert.Equal(2, f.Ordinal);
        Assert.Equal(DayOfWeek.Tuesday, f.Weekday);
        Assert.Equal(12, f.Month);
        Assert.Null(f.ToRule());
    }

    [Fact]
    public void A_weekly_form_makes_a_weekly_rule_and_comes_back_the_same()
    {
        var f = RepeatForm.For(Start);
        f.Kind = RepeatKind.Weekly;
        f.Interval = 2;
        f.Days.Add(DayOfWeek.Thursday);
        f.End = RepeatEnd.OnDate;
        f.Until = new DateTime(2027, 6, 30);

        var rule = f.ToRule()!;
        Assert.Equal(Frequency.Weekly, rule.Frequency);
        Assert.Equal(2, rule.Interval);
        Assert.Equal([DayOfWeek.Tuesday, DayOfWeek.Thursday], rule.ByDay.Select(d => d.Day).Order());
        Assert.Equal(new DateTime(2027, 6, 30, 23, 59, 59), rule.Until);
        Assert.StartsWith("FREQ=WEEKLY;INTERVAL=2;", rule.ToString(), StringComparison.Ordinal);

        var back = RepeatForm.FromRule(RecurrenceRule.Parse(rule.ToString()), Start);
        Assert.Equal(RepeatKind.Weekly, back.Kind);
        Assert.Equal(2, back.Interval);
        Assert.Equal([DayOfWeek.Tuesday, DayOfWeek.Thursday], back.Days);
        Assert.Equal(RepeatEnd.OnDate, back.End);
        Assert.Equal(new DateTime(2027, 6, 30), back.Until);
        Assert.Equal(rule.ToString(), back.ToRule()!.ToString());
    }

    [Fact]
    public void A_monthly_form_on_a_weekday_makes_byday_with_its_ordinal()
    {
        var f = RepeatForm.For(Start);
        f.Kind = RepeatKind.Monthly;
        f.Monthly = RepeatMonthly.WeekdayOfMonth;
        f.End = RepeatEnd.After;
        f.Count = 6;

        var rule = f.ToRule()!;
        Assert.Equal(Frequency.Monthly, rule.Frequency);
        Assert.Equal(new WeekdayRule(DayOfWeek.Tuesday, 2), Assert.Single(rule.ByDay));
        Assert.Equal(6, rule.Count);

        var back = RepeatForm.FromRule(rule, Start);
        Assert.Equal(RepeatMonthly.WeekdayOfMonth, back.Monthly);
        Assert.Equal(2, back.Ordinal);
        Assert.Equal(RepeatEnd.After, back.End);
        Assert.Equal(6, back.Count);
    }

    [Fact]
    public void Daily_monthly_and_yearly_rules_come_back_as_forms()
    {
        Assert.Equal(RepeatKind.Daily, RepeatForm.FromRule(RecurrenceRule.EveryNDays(3), Start).Kind);
        Assert.Equal(3, RepeatForm.FromRule(RecurrenceRule.EveryNDays(3), Start).Interval);
        var monthly = RepeatForm.FromRule(RecurrenceRule.MonthlyOn(15), Start);
        Assert.Equal((RepeatKind.Monthly, RepeatMonthly.DayOfMonth, 15), (monthly.Kind, monthly.Monthly, monthly.DayOfMonth));
        var yearly = RepeatForm.FromRule(RecurrenceRule.Parse("FREQ=YEARLY;BYMONTH=3;BYMONTHDAY=1"), Start);
        Assert.Equal((RepeatKind.Yearly, 3, 1), (yearly.Kind, yearly.Month, yearly.DayOfMonth));
        Assert.Equal("FREQ=YEARLY;BYMONTHDAY=1;BYMONTH=3", yearly.ToRule()!.ToString());
    }

    [Fact]
    public void A_weekly_form_without_a_day_cannot_be_saved()
    {
        var f = RepeatForm.For(Start);
        f.Kind = RepeatKind.Weekly;
        f.Days.Clear();

        Assert.Null(f.ToRule());
        Assert.Equal("Pick at least one day.", f.Error("en"));
        Assert.Equal("Wählen Sie mindestens einen Tag.", f.Error("de"));
    }

    [Fact]
    public void Skipped_days_are_exceptions_at_the_events_time()
    {
        var f = RepeatForm.FromRule(RecurrenceRule.Weekly([DayOfWeek.Tuesday]), Start, [new DateTime(2026, 12, 22, 9, 0, 0)]);

        Assert.Equal([new DateTime(2026, 12, 22)], f.Skips);
        Assert.Equal([new DateTime(2026, 12, 22, 9, 0, 0)], f.Exceptions(Start));
    }

    // ---- the summary in three languages ---------------------------------------------------------------

    private static RepeatForm Weekly()
    {
        var f = RepeatForm.For(Start);
        f.Kind = RepeatKind.Weekly;
        f.Interval = 2;
        f.Days.Add(DayOfWeek.Monday);
        f.Days.Add(DayOfWeek.Thursday);
        f.End = RepeatEnd.OnDate;
        f.Until = new DateTime(2027, 6, 30);
        return f;
    }

    [Fact]
    public void The_summary_reads_in_english()
    {
        Assert.Equal("Every 2 weeks on Monday, Tuesday and Thursday until 30 June",
            RepeatSummary.Of(Weekly(), "en", EnglishDays, EnglishMonths));

        var monthly = RepeatForm.For(Start);
        monthly.Kind = RepeatKind.Monthly;
        monthly.Monthly = RepeatMonthly.WeekdayOfMonth;
        monthly.End = RepeatEnd.After;
        monthly.Count = 6;
        Assert.Equal("Every month on the second Tuesday, 6 times", RepeatSummary.Of(monthly, "en", EnglishDays, EnglishMonths));
        Assert.Equal("Does not repeat", RepeatSummary.Of(RepeatForm.For(Start), "en", EnglishDays, EnglishMonths));
    }

    [Fact]
    public void The_summary_reads_in_german()
    {
        Assert.Equal("Alle 2 Wochen am Montag, Dienstag und Donnerstag bis 30. Juni",
            RepeatSummary.Of(Weekly(), "de", GermanDays, GermanMonths, DayOfWeek.Monday, "{d}. {m}"));

        var daily = RepeatForm.For(Start);
        daily.Kind = RepeatKind.Daily;
        daily.Skips.Add(new DateTime(2026, 12, 25));
        Assert.Equal("Jeden Tag, außer 25. Dezember", RepeatSummary.Of(daily, "de", GermanDays, GermanMonths, DayOfWeek.Monday, "{d}. {m}"));
    }

    [Fact]
    public void The_summary_reads_in_japanese()
    {
        Assert.Equal("2 週ごとの 月曜日、火曜日と木曜日（6月30日 まで）",
            RepeatSummary.Of(Weekly(), "ja", JapaneseDays, JapaneseMonths, DayOfWeek.Sunday, "{m}{d}日"));

        var monthly = RepeatForm.For(Start);
        monthly.Kind = RepeatKind.Monthly;
        Assert.Equal("毎月 8 日", RepeatSummary.Of(monthly, "ja", JapaneseDays, JapaneseMonths, DayOfWeek.Sunday, "{m}{d}日"));
    }

    [Fact]
    public void Days_are_listed_from_the_first_day_of_the_week()
    {
        var f = Weekly();

        Assert.StartsWith("Every 2 weeks on Monday", RepeatSummary.Of(f, "en", EnglishDays, EnglishMonths, DayOfWeek.Monday), StringComparison.Ordinal);
        Assert.Equal([DayOfWeek.Thursday, DayOfWeek.Monday, DayOfWeek.Tuesday], RepeatSummary.Ordered(f.Days, DayOfWeek.Wednesday));
    }
}
