using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

/// <summary>The dashboard building blocks and the preset switcher.</summary>
public class DashboardComponentsTests
{
    private static TestRenderer Render(Func<Node> app, FakeScripts? scripts = null) =>
        TestRenderer.Render(new Host(app), new Services().Add<IBzScripts>(scripts ?? new FakeScripts()));

    [Theory]
    [InlineData(Trend.Up, true, "text-success")]
    [InlineData(Trend.Up, false, "text-destructive")]
    [InlineData(Trend.Down, true, "text-destructive")]
    [InlineData(Trend.Down, false, "text-success")]
    [InlineData(Trend.Flat, true, "text-muted-foreground")]
    public void A_stat_colours_its_change_by_whether_it_is_good_news(Trend trend, bool upIsGood, string expected)
    {
        using var r = Render(() => new BzStatCard { Label = "Errors", Value = "12", Delta = "4%", Trend = trend, UpIsGood = upIsGood, DeltaLabel = "vs last week" }.Render());
        Assert.Contains(expected, r.Find("[data-slot=stat-delta]").GetAttribute("class"));
        Assert.Equal(trend.ToString().ToLowerInvariant(), r.Find("[data-slot=stat-delta]").GetAttribute("data-trend"));
        Assert.Equal("12", r.Find("[data-slot=stat-value]").Text);
    }

    [Fact]
    public void A_sparkline_spans_the_grid_from_the_lowest_to_the_highest_value()
    {
        using var r = Render(() => new BzStatCard { Label = "Visits", Value = "3", Sparkline = [1, 3, 2] }.Render());
        var line = r.FindAll("[data-slot=sparkline] path")[1].GetAttribute("d");
        Assert.Equal("M0 30 L50 2 L100 16", line);
    }

    [Fact]
    public void A_flat_sparkline_runs_through_the_middle()
    {
        using var r = Render(() => BzStatCard.SparklineSvg([5, 5], ""));
        Assert.Contains("M0 16 L100 16", r.Html);
    }

    [Fact]
    public void A_status_has_a_dot_in_its_tone_and_a_label()
    {
        using var r = Render(() => new BzStatus { Tone = StatusTone.Success, Label = "Ready", Pulse = true, Soft = true }.Render());
        Assert.Equal("success", r.Find("[data-slot=status]").GetAttribute("data-tone"));
        Assert.Equal("Ready", r.Find("[data-slot=status]").Text);
        Assert.Equal(2, r.FindAll("[data-slot=status-dot] span").Count);
        Assert.Equal("true", r.Find("[data-slot=status-dot]").GetAttribute("aria-hidden"));
    }

    [Fact]
    public void A_dismissible_banner_goes_away_and_says_so()
    {
        var dismissed = 0;
        using var r = Render(() => new BzBanner { Tone = StatusTone.Warning, Title = "Heads up", Dismissible = true, OnDismiss = () => dismissed++, ChildContent = new Slot(() => "Maintenance tonight.") }.Render());
        Assert.Equal("alert", r.Find("[data-slot=banner]").GetAttribute("role"));
        r.Click(r.Find("[data-slot=banner-close]"));
        Assert.Empty(r.FindAll("[data-slot=banner]"));
        Assert.Equal(1, dismissed);
    }

    [Fact]
    public void A_description_list_pairs_terms_with_values()
    {
        using var r = Render(() => new BzDescriptionList
        {
            Columns = 2,
            ChildContent = new Slot(() => new Content[]
            {
                new BzDescriptionItem { Term = "Region", ChildContent = new Slot(() => "eu-north") },
                new BzDescriptionItem { Term = "Branch", ChildContent = new Slot(() => "main") },
            }),
        }.Render());
        Assert.Equal("dl", r.Find("[data-slot=description-list]").Tag);
        Assert.Equal(["Region", "Branch"], r.FindAll("dt").Select(e => e.Text));
        Assert.Equal(["eu-north", "main"], r.FindAll("dd").Select(e => e.Text));
    }

    [Fact]
    public void A_stepper_marks_done_current_and_upcoming_steps_and_goes_back_to_done_ones()
    {
        var current = new Signal<int>(1);
        using var r = Render(() => new BzStepper
        {
            Steps = [new("Account"), new("Team", "Invite people"), new("Done")],
            Current = current,
            OnStepClick = i => current.Value = i,
        }.Render());

        Assert.Equal(["complete", "current", "upcoming"], r.FindAll("[data-slot=stepper-step]").Select(e => e.GetAttribute("data-state")));
        Assert.Equal("step", r.FindAll("[data-slot=stepper-step]")[1].GetAttribute("aria-current"));
        var buttons = r.FindAll("[data-slot=stepper-step] button");
        Assert.False(buttons[0].HasAttribute("disabled"));
        Assert.True(buttons[2].HasAttribute("disabled"));

        r.Click(buttons[0]);
        Assert.Equal(0, current.Value);
        Assert.Equal(["current", "upcoming", "upcoming"], r.FindAll("[data-slot=stepper-step]").Select(e => e.GetAttribute("data-state")));
    }

    [Fact]
    public void A_timeline_item_has_a_marker_a_title_and_a_time()
    {
        using var r = Render(() => new BzTimeline
        {
            ChildContent = new Slot(() => new BzTimelineItem
            {
                Tone = StatusTone.Info,
                Icon = BzGlyphs.Check,
                Title = new Slot(() => "Deployed"),
                Time = "2m ago",
                ChildContent = new Slot(() => "main@4f2a"),
            }),
        }.Render());
        Assert.Equal("ol", r.Find("[data-slot=timeline]").Tag);
        Assert.Equal("Deployed", r.Find("[data-slot=timeline-title]").Text);
        Assert.Equal("2m ago", r.Find("time").Text);
        Assert.NotNull(r.Find("[data-slot=timeline-marker] svg"));
    }

    [Fact]
    public void A_segmented_control_is_a_radio_group_driven_by_clicks_and_arrows()
    {
        var value = new Signal<string>("list");
        var changes = new List<string>();
        using var r = Render(() => new BzSegmentedControl
        {
            Options = [new("list", "List"), new("board", "Board"), new("timeline", "Timeline")],
            Value = value,
            OnValueChange = changes.Add,
        }.Render());

        var group = r.Find("[role=radiogroup]");
        var segments = r.FindAll("[role=radio]");
        Assert.Equal(["true", "false", "false"], segments.Select(s => s.GetAttribute("aria-checked")));
        Assert.Equal(["0", "-1", "-1"], segments.Select(s => s.GetAttribute("tabindex")));

        r.Click(segments[2]);
        Assert.Equal("timeline", value.Value);

        r.KeyDown(segments[2], "ArrowRight");
        Assert.Equal("list", value.Value);
        Assert.Equal(segments[0], r.Focused);

        r.KeyDown(group, "End");
        Assert.Equal("timeline", value.Value);
        Assert.Equal(["timeline", "list", "timeline"], changes);
    }

    [Fact]
    public void The_filter_bar_shows_chips_per_field_and_removes_and_clears_them()
    {
        var filters = new Signal<IReadOnlyList<AppliedFilter>>(new[] { new AppliedFilter("status", "Todo"), new AppliedFilter("status", "Done"), new AppliedFilter("owner", "Ada") });
        using var r = Render(() => new BzFilterBar
        {
            Fields = [new("status", "Status", ["Todo", "Done"]), new("owner", "Owner", ["Ada", "Linus"])],
            Filters = filters,
        }.Render());

        var chips = r.FindAll("[data-slot=filter-chip]");
        Assert.Equal(2, chips.Count);
        Assert.Equal("Statusis any ofTodo, Done", chips[0].Text);

        r.Click(chips[1].Find("button"));
        Assert.Equal(2, filters.Value.Count);
        Assert.Single(r.FindAll("[data-slot=filter-chip]"));

        r.Click(r.Find("[data-slot=filter-clear]"));
        Assert.Empty(filters.Value);
        Assert.Empty(r.FindAll("[data-slot=filter-chip]"));
        Assert.Empty(r.FindAll("[data-slot=filter-clear]"));
    }

    [Fact]
    public void The_notification_bell_counts_unread_and_marks_them_read()
    {
        var items = new Signal<IReadOnlyList<NotificationItem>>(new[]
        {
            new NotificationItem("1", "Build failed", "web#42", "1m"),
            new NotificationItem("2", "New comment", Read: true),
            new NotificationItem("3", "Invite accepted"),
        });
        NotificationItem? opened = null;
        using var r = Render(() => new BzNotificationCenter { Items = items, OnOpenItem = n => opened = n }.Render());

        Assert.Equal("2", r.Find("[data-slot=notification-count]").Text);
        Assert.Equal("Notifications, 2 unread", r.Find("[data-slot=notification-trigger]").GetAttribute("aria-label"));

        r.Click(r.Find("[data-slot=notification-trigger]"));
        var rows = r.FindAll("[data-slot=notification-item]");
        Assert.Equal(3, rows.Count);
        r.Click(rows[0]);
        Assert.Equal("1", opened?.Id);
        Assert.Equal("1", r.Find("[data-slot=notification-count]").Text);

        r.Click(r.Find("[data-slot=notification-trigger]"));
        r.Click(r.Find("[data-slot=notification-mark-all]"));
        Assert.Empty(r.FindAll("[data-slot=notification-count]"));
        Assert.All(items.Value, n => Assert.True(n.Read));
    }

    [Fact]
    public void The_preset_switcher_reads_the_page_preset_and_applies_a_choice()
    {
        var scripts = new FakeScripts();
        scripts.Answer("theme.getPreset", "\"calm\"");
        using var r = Render(() => new BzPresetSwitcher().Render(), scripts);

        var segments = r.FindAll("[role=radio]");
        Assert.Equal("true", segments[1].GetAttribute("aria-checked"));
        r.Click(segments[0]);
        Assert.Contains("theme.setPreset", scripts.Calls);
    }

    [Fact]
    public void The_shortcuts_sheet_opens_with_its_hotkey_and_lists_the_combos()
    {
        var scripts = new FakeScripts();
        using var r = Render(() => new BzShortcutsDialog
        {
            Groups = [new("General", [new("mod+k", "Command palette"), new("mod+b", "Toggle sidebar")])],
        }.Render(), scripts);

        Assert.Empty(r.FindAll("[data-slot=shortcuts-dialog]"));
        scripts.Find("hotkeys.createHotkey").Callback("OnHotkey");
        Assert.Equal(2, r.FindAll("[data-slot=shortcuts-dialog] li").Count);
        Assert.Equal("Ctrl+K", r.FindAll("[data-slot=shortcuts-dialog] li kbd")[0].Text);
    }

    private sealed class Host(Func<Node> build) : Component
    {
        protected override Node Build() => build();
    }
}
