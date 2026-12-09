using System;
using System.Collections.Generic;
using System.Globalization;

// The unit tests compile this file on their own. Under its real namespace it would hide NetWasm.UI's
// Scheduler class from every test in namespace BlaizioNw.Tests (BlaizioNw.Scheduler is found first), so
// there it gets a namespace of its own.
#if BLAIZIONW_SCHEDULER_FORMAT_TESTS
namespace BlaizioNw.Tests.SchedulerChrome;
#else
namespace BlaizioNw.Scheduler;
#endif

/// <summary>
/// The words, numbers and lists the scheduler chrome shows, kept apart from the components so they can
/// be tested without a browser (no scheduler types in here: the unit tests compile this file alone).
/// </summary>
public static class SchedulerFormat
{
    /// <summary>How long a scheduled span reads in the editor: "Wed 16 Dec 11:00 – Thu 17 Dec 11:00".</summary>
    public static string Span(DateTime start, DateTime end) =>
        start.ToString("ddd d MMM HH:mm", CultureInfo.InvariantCulture) + " – " + end.ToString("ddd d MMM HH:mm", CultureInfo.InvariantCulture);

    /// <summary>
    /// The editor's summary of when an event runs: "Milestone on Wed 16 Dec 11:00" for a milestone (no
    /// work), else "Scheduled Wed 16 Dec 11:00 – Thu 17 Dec 11:00".
    /// </summary>
    public static string When(DateTime start, DateTime end, bool milestone) =>
        milestone ? "Milestone on " + start.ToString("ddd d MMM HH:mm", CultureInfo.InvariantCulture) : "Scheduled " + Span(start, end);

    /// <summary>A share done (0 to 1) as the editor shows it: "60%".</summary>
    public static string Percent(double done) =>
        Math.Round(Math.Clamp(double.IsNaN(done) ? 0 : done, 0, 1) * 100).ToString("0", CultureInfo.InvariantCulture) + "%";

    /// <summary>The progress slider's value (0 to 100, steps of 5) for a share done.</summary>
    public static double PercentStep(double done) =>
        Math.Round(Math.Clamp(double.IsNaN(done) ? 0 : done, 0, 1) * 20, MidpointRounding.AwayFromZero) * 5;

    /// <summary>Hours typed as a dependency's lag: whole quarter hours; below zero, a lead (the two overlap).</summary>
    public static TimeSpan LagFromHours(double hours) =>
        double.IsNaN(hours) || double.IsInfinity(hours) ? TimeSpan.Zero : TimeSpan.FromMinutes(Math.Round(hours * 4, MidpointRounding.AwayFromZero) * 15);

    /// <summary>
    /// What a lag of <paramref name="hours"/> means, under its field: "No lag: one follows the other at once.",
    /// "2.5 h of lag: working time between the two.", "2 h of lead: the two overlap by that much."
    /// </summary>
    public static string LagHint(double hours)
    {
        var lag = LagFromHours(hours);
        if (lag == TimeSpan.Zero)
        {
            return "No lag: one follows the other at once.";
        }

        var h = Hours(Math.Abs(lag.TotalHours));
        return lag > TimeSpan.Zero
            ? h + " of lag: working time between the two."
            : h + " of lead: the two overlap by that much.";
    }

    /// <summary>"Lag" for zero or more, "Lead" below zero: the word beside a link's hours.</summary>
    public static string LagWord(double hours) => LagFromHours(hours) < TimeSpan.Zero ? "Lead" : "Lag";

    /// <summary>Hours as the editors write them: "2 h", "1.5 h", "0.25 h".</summary>
    public static string Hours(double hours) =>
        Math.Round(hours, 2).ToString("0.##", CultureInfo.InvariantCulture) + " h";

    /// <summary>A working-time span as the editors write it: "8 h", "1 h 30 min", "45 min", "0 h".</summary>
    public static string Duration(TimeSpan span)
    {
        var minutes = (long)Math.Round(Math.Abs(span.TotalMinutes));
        var h = minutes / 60;
        var m = minutes % 60;
        var text = h == 0 && m > 0 ? m.ToString(CultureInfo.InvariantCulture) + " min"
            : m == 0 ? h.ToString("N0", CultureInfo.InvariantCulture) + " h"
            : h.ToString("N0", CultureInfo.InvariantCulture) + " h " + m.ToString(CultureInfo.InvariantCulture) + " min";
        return span < TimeSpan.Zero ? "−" + text : text;
    }

    /// <summary>
    /// How long an event takes from its work: the work itself, or (effort-driven) the work shared by its
    /// resources' units together (two full-time resources halve it), to the minute. As the engine does.
    /// </summary>
    public static TimeSpan DurationOf(TimeSpan work, bool effortDriven, double totalUnits) =>
        !effortDriven || !(totalUnits > 0) ? work : TimeSpan.FromMinutes(Math.Round(work.TotalMinutes / totalUnits));

    /// <summary>A time to the nearest quarter hour (a point on the timeline, for a deadline or a split).</summary>
    public static DateTime QuarterHour(DateTime t) =>
        new DateTime((long)Math.Round(t.Ticks / (double)TimeSpan.TicksPerMinute / 15, MidpointRounding.AwayFromZero) * 15 * TimeSpan.TicksPerMinute, t.Kind);

    // ---- link types --------------------------------------------------------------------------------------

    /// <summary>A link type's name by its number (the order of the scheduler's DependencyType): "Finish to start", ...</summary>
    public static string LinkTypeName(int type) => type switch
    {
        1 => "Start to start",
        2 => "Finish to finish",
        3 => "Start to finish",
        _ => "Finish to start",
    };

    /// <summary>
    /// One line on what a link type means, with the two events' names: "Start to start: Pour cannot start
    /// before Dig starts." (<paramref name="to"/> waits for <paramref name="from"/>).
    /// </summary>
    public static string LinkTypeExplanation(int type, string from, string to) => type switch
    {
        1 => "Start to start: " + to + " cannot start before " + from + " starts.",
        2 => "Finish to finish: " + to + " cannot finish before " + from + " finishes.",
        3 => "Start to finish: " + to + " cannot finish before " + from + " starts.",
        _ => "Finish to start: " + to + " cannot start before " + from + " finishes.",
    };

    // ---- rules -------------------------------------------------------------------------------------------

    /// <summary>
    /// The editor's name for a date rule by its number (the order of the scheduler's ConstraintType): "As
    /// soon as possible", "Start no earlier than", ..., "As late as possible".
    /// </summary>
    public static string RuleName(int rule) => rule switch
    {
        1 => "Start no earlier than",
        2 => "Start no later than",
        3 => "Finish no earlier than",
        4 => "Finish no later than",
        5 => "Must start on",
        6 => "Must finish on",
        7 => "As late as possible",
        _ => "As soon as possible",
    };

    /// <summary>The rules in the order the editor lists them: the two without a date first.</summary>
    public static readonly int[] RuleOrder = [0, 7, 1, 2, 3, 4, 5, 6];

    /// <summary>Whether a rule has a date (all but as soon and as late as possible).</summary>
    public static bool RuleHasDate(int rule) => rule is >= 1 and <= 6;

    /// <summary>The message under a rule's date, or null when it is fine.</summary>
    public static string? RuleDateError(int rule, DateTime? date) =>
        RuleHasDate(rule) && date is null ? "Pick a date for “" + RuleName(rule).ToLowerInvariant() + "”." : null;

    /// <summary>One line on what a rule does, under the select.</summary>
    public static string RuleHint(int rule) => rule switch
    {
        1 => "It starts then, or later if what it waits for ends later.",
        2 => "It starts by then at the latest; a link that pushes it later breaks the rule.",
        3 => "It finishes then at the earliest.",
        4 => "It finishes by then at the latest; a link that pushes it later breaks the rule.",
        5 => "It starts on that date, unless a link puts it later.",
        6 => "It finishes on that date, unless a link puts it later.",
        7 => "It uses its slack: as late as what waits for it allows, delaying nothing.",
        _ => "As soon as what it waits for allows.",
    };

    /// <summary>The message for a priority, or null when it is a whole number from 0 to 1,000.</summary>
    public static string? PriorityError(double priority) =>
        double.IsNaN(priority) || priority < 0 || priority > 1000 || Math.Abs(priority - Math.Round(priority)) > 1e-9
            ? "Priority is a whole number from 0 to 1,000."
            : null;

    /// <summary>The message for a buffer in hours, or null when it is fine (0 or more).</summary>
    public static string? BufferError(double hours) =>
        double.IsNaN(hours) || hours < 0 ? "A buffer cannot be less than 0 hours." : null;

    /// <summary>Hours typed as a buffer: whole quarter hours, never negative.</summary>
    public static TimeSpan BufferFromHours(double hours) =>
        double.IsNaN(hours) || hours <= 0 ? TimeSpan.Zero : TimeSpan.FromMinutes(Math.Round(hours * 4, MidpointRounding.AwayFromZero) * 15);

    // ---- assignments -------------------------------------------------------------------------------------

    /// <summary>The message for a resource's units as a percentage, or null when it is fine (above 0, up to 10,000%).</summary>
    public static string? UnitsError(double percent) =>
        double.IsNaN(percent) || percent <= 0 || percent > 10000 ? "Units are more than 0% and at most 10,000%." : null;

    /// <summary>A percentage typed as units: 100 is 1 (full time); whole percents.</summary>
    public static double UnitsFromPercent(double percent) => Math.Round(percent) / 100;

    /// <summary>Units as the percentage the editor shows: 0.5 is 50.</summary>
    public static double PercentOfUnits(double units) => Math.Round(units * 100);

    /// <summary>The message when a resource is in an event's list twice, or null: "Paint 002 is listed twice."</summary>
    public static string? DuplicateError(IReadOnlyList<string?> resources)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in resources)
        {
            if (r is not null && !seen.Add(r))
            {
                return r + " is listed twice.";
            }
        }

        return null;
    }

    /// <summary>
    /// The Resources tab's line on how long the event takes: "Takes 8 h (16 h of work shared by 2
    /// resources)." when effort-driven with more than one, else "Takes 16 h on each resource.".
    /// </summary>
    public static string DurationLine(TimeSpan work, bool effortDriven, double totalUnits, int resources)
    {
        if (work == TimeSpan.Zero)
        {
            return "A milestone takes no time.";
        }

        var duration = DurationOf(work, effortDriven, totalUnits);
        if (!effortDriven)
        {
            return "Takes " + Duration(duration) + (resources > 1 ? " on each resource." : ".");
        }

        return "Takes " + Duration(duration) + " (" + Duration(work) + " of work shared by " +
            (resources == 1 ? "1 resource" : resources.ToString(CultureInfo.InvariantCulture) + " resources") + ").";
    }

    // ---- levelling ---------------------------------------------------------------------------------------

    /// <summary>A delay as the levelling details write it: "+3 h", "+1 d 4 h", "+15 min" (calendar time).</summary>
    public static string Delay(TimeSpan delay)
    {
        var minutes = (long)Math.Round(Math.Abs(delay.TotalMinutes));
        var d = minutes / (24 * 60);
        var h = minutes / 60 % 24;
        var m = minutes % 60;
        var parts = new List<string>(3);
        if (d > 0)
        {
            parts.Add(d.ToString("N0", CultureInfo.InvariantCulture) + " d");
        }

        if (h > 0)
        {
            parts.Add(h.ToString(CultureInfo.InvariantCulture) + " h");
        }

        if (m > 0 || parts.Count == 0)
        {
            parts.Add(m.ToString(CultureInfo.InvariantCulture) + " min");
        }

        return (delay < TimeSpan.Zero ? "−" : "+") + string.Join(" ", parts);
    }

    /// <summary>One line of the levelling details: "Weld frame: Mon 4 Jan 08:00 to Tue 5 Jan 13:00 (+1 d 5 h, split)".</summary>
    public static string LevelMove(string name, DateTime from, DateTime to, bool split) =>
        name + ": " + from.ToString("ddd d MMM HH:mm", CultureInfo.InvariantCulture) + " to " + to.ToString("ddd d MMM HH:mm", CultureInfo.InvariantCulture)
        + " (" + Delay(to - from) + (split ? ", split" : "") + ")";

    /// <summary>The toast after levelling: "Levelled: 12 events moved", "…, 2 split", or "Nothing needed to move".</summary>
    public static string LevelToast(int moved, int split) =>
        moved == 0 ? "Nothing needed to move"
        : "Levelled: " + Events(moved) + " moved" + (split > 0 ? ", " + split.ToString("N0", CultureInfo.InvariantCulture) + " split" : "");

    /// <summary>The message for the levelling options' longest delay in hours (empty: none), or null when it is fine.</summary>
    public static string? MaxDelayError(double? hours) =>
        hours is double h && (double.IsNaN(h) || h <= 0) ? "The longest delay must be more than 0 hours, or empty for none." : null;

    /// <summary>The message for the levelling options' dates, or null when they are fine.</summary>
    public static string? RangeError(DateTime? from, DateTime? to) =>
        from is { } f && to is { } t && t <= f ? "“Until” must be after “From”." : null;

    // ---- conflicts ---------------------------------------------------------------------------------------

    /// <summary>
    /// The toast after a conflict's fix was applied: what it did, in the fix's own words ("Remove the
    /// constraint" becomes "Removed the constraint"), and the edit it went with.
    /// </summary>
    public static string FixToast(string label) => label switch
    {
        _ when label.StartsWith("Remove ", StringComparison.Ordinal) => "Removed " + label.Substring(7),
        _ when label.StartsWith("Pin ", StringComparison.Ordinal) => "Pinned " + label.Substring(4),
        _ when label.StartsWith("Drop ", StringComparison.Ordinal) => "Dropped " + label.Substring(5),
        _ when label.StartsWith("Level ", StringComparison.Ordinal) => "Levelled " + label.Substring(6),
        _ => label,
    };

    /// <summary>"1 event", "5 events" (with a thousands separator).</summary>
    public static string Events(int count) =>
        count.ToString("N0", CultureInfo.InvariantCulture) + (count == 1 ? " event" : " events");

    /// <summary>The toolbar's selection badge: "5 selected".</summary>
    public static string Selected(int count) => count.ToString("N0", CultureInfo.InvariantCulture) + " selected";

    /// <summary>A time range tone's name in the --tl-range-&lt;tone&gt; tokens, by its number: "neutral", "accent", "warning", "danger".</summary>
    public static string ToneName(int tone) => tone switch
    {
        1 => "accent",
        2 => "warning",
        3 => "danger",
        _ => "neutral",
    };

    /// <summary>What the View popover calls a tone by default: "Neutral", "Accent", "Warning", "Danger".</summary>
    public static string ToneLabel(int tone) => tone switch
    {
        1 => "Accent",
        2 => "Warning",
        3 => "Danger",
        _ => "Neutral",
    };

    /// <summary>
    /// The toast for an edit, from the undo step it left (<paramref name="undoLabel"/>, the history's
    /// <c>NextUndo</c>), the timeline's message about it (<paramref name="lastAction"/>, which must agree)
    /// and how many events it removed and changed: "Deleted “Job 42 · Build”", "Deleted 5 events", "Cut 2
    /// events", "Levelled: 1,204 events delayed", "Pasted 3 events", "Removed link". Null for an edit that
    /// gets no toast (a move, a resize, a rename, progress, a lag, an undo or a redo).
    /// </summary>
    public static string? EditToast(string? undoLabel, string? lastAction, int removed, int updated)
    {
        if (undoLabel is null || lastAction is null)
        {
            return null;
        }

        bool Says(string prefix) => lastAction.StartsWith(prefix, StringComparison.Ordinal);

        if (undoLabel.StartsWith("Delete ", StringComparison.Ordinal) && removed > 0 && (Says("Deleted ") || Says("Cut ")))
        {
            var verb = Says("Cut ") ? "Cut" : "Deleted";
            return removed > 1 ? verb + " " + Events(removed) : verb + " “" + undoLabel.Substring(7) + "”";
        }

        if (undoLabel == "Level resources" && Says("Levelled "))
        {
            return "Levelled: " + Events(updated) + " delayed";
        }

        if (undoLabel.StartsWith("Paste ", StringComparison.Ordinal) && Says("Pasted "))
        {
            return "Pasted " + undoLabel.Substring(6);
        }

        if (undoLabel.StartsWith("Unlink ", StringComparison.Ordinal) && Says("Unlinked"))
        {
            return "Removed link";
        }

        return null;
    }

    /// <summary>Whether the timeline's message says an edit was refused (by <c>CanEdit</c>, or a link that would loop).</summary>
    public static bool IsRefusal(string? lastAction) =>
        lastAction is not null && (lastAction.StartsWith("Not allowed:", StringComparison.Ordinal) || lastAction.StartsWith("Not linked:", StringComparison.Ordinal));

    /// <summary>
    /// The tooltip of Undo or Redo: what it would do (<c>Undo “Move Job 4”</c>), or that there is nothing
    /// to do. The shortcut is shown beside it, not in it.
    /// </summary>
    public static string HistoryTitle(string verb, string? next) =>
        next is { Length: > 0 } what ? verb + " “" + what + "”" : "Nothing to " + verb.ToLowerInvariant();

    /// <summary>
    /// How many hours Earlier and Later move: 80% of the visible time span, <paramref name="bodyPx"/>
    /// pixels of timeline at <paramref name="pxPerHour"/>. Works at any scale.
    /// </summary>
    public static double PageHours(double bodyPx, double pxPerHour) =>
        pxPerHour > 0 && bodyPx > 0 ? bodyPx * 0.8 / pxPerHour : 0;

    /// <summary>The zoom slider's number of steps: its value runs from 0 (least detail) to this (most).</summary>
    public const int ZoomSteps = 1000;

    /// <summary>
    /// Where a scale sits on the zoom slider: 0 at <paramref name="min"/>, <see cref="ZoomSteps"/> at
    /// <paramref name="max"/>, logarithmic in between (each step multiplies the scale by the same factor),
    /// rounded to a whole step.
    /// </summary>
    public static double SliderFromScale(double scale, double min, double max)
    {
        if (!(min > 0) || !(max > min) || double.IsNaN(scale))
        {
            return 0;
        }

        var t = Math.Log(Math.Clamp(scale, min, max) / min) / Math.Log(max / min);
        return Math.Round(t * ZoomSteps);
    }

    /// <summary>The scale at a zoom slider position (the inverse of <see cref="SliderFromScale"/>).</summary>
    public static double ScaleFromSlider(double position, double min, double max)
    {
        if (!(min > 0) || !(max > min) || double.IsNaN(position))
        {
            return min;
        }

        var t = Math.Clamp(position, 0, ZoomSteps) / ZoomSteps;
        return min * Math.Exp(t * Math.Log(max / min));
    }

    /// <summary>
    /// The preset a scale is close enough to that the slider should land on it exactly: within
    /// <paramref name="tolerance"/> (relative, on a log scale; by default a little over one slider step
    /// over the timeline's range). Null when it is between them.
    /// </summary>
    public static string? NearPreset(double scale, IReadOnlyList<(string Name, double PxPerHour)> presets, double tolerance = 0.012)
    {
        if (!(scale > 0))
        {
            return null;
        }

        foreach (var (name, pph) in presets)
        {
            if (pph > 0 && Math.Abs(Math.Log(scale / pph)) <= tolerance)
            {
                return name;
            }
        }

        return null;
    }

    /// <summary>
    /// The zoom slider's spoken value: the preset at this scale ("Days"), else the two it lies between
    /// ("between Days and Weeks"), or "more detail than Hours" / "less detail than Quarters" past the ends.
    /// <paramref name="presets"/> may come in any order.
    /// </summary>
    public static string ZoomValueText(double scale, IReadOnlyList<(string Name, double PxPerHour)> presets)
    {
        if (presets.Count == 0 || !(scale > 0))
        {
            return "";
        }

        if (NearPreset(scale, presets, 1e-6) is { } exact)
        {
            return exact;
        }

        // Most detail first.
        var sorted = new List<(string Name, double PxPerHour)>(presets);
        sorted.Sort((a, b) => b.PxPerHour.CompareTo(a.PxPerHour));
        if (scale > sorted[0].PxPerHour)
        {
            return "more detail than " + sorted[0].Name;
        }

        for (var i = 1; i < sorted.Count; i++)
        {
            if (scale > sorted[i].PxPerHour)
            {
                return "between " + sorted[i - 1].Name + " and " + sorted[i].Name;
            }
        }

        return "less detail than " + sorted[^1].Name;
    }

    /// <summary>The zoom menu button's label: the preset's name, or "Custom" between presets.</summary>
    public static string PresetLabel(string? preset) => string.IsNullOrEmpty(preset) ? "Custom" : preset;

    /// <summary>
    /// Where a popover at a bar goes, and how tall it may be: below the bar (from <paramref name="top"/>
    /// to <paramref name="bottom"/>, client pixels) when there is room for most editors there or more
    /// room than above, else above it, never over the top <paramref name="inset"/> pixels (a sticky
    /// header) nor past the bottom of a screen <paramref name="screen"/> pixels tall (0 when unknown:
    /// below, with no cap). <paramref name="gap"/> is the popover's distance from the bar, and 8 px are
    /// kept clear at the screen's edges. The room is at least 160 px: on a tiny screen it scrolls.
    /// </summary>
    public static (bool Below, double Room) PopoverRoom(double top, double bottom, double inset, double screen, double gap)
    {
        const double edge = 8, enough = 360, least = 160;
        if (!(screen > 0))
        {
            return (true, double.PositiveInfinity);
        }

        var below = screen - Math.Max(bottom, inset) - gap - edge;
        var above = top - gap - edge - Math.Max(0, inset);
        return below >= enough || below >= above
            ? (true, Math.Max(least, Math.Floor(below)))
            : (false, Math.Max(least, Math.Floor(above)));
    }

    /// <summary>One line on what a row layout does, for the View popover.</summary>
    public static string LayoutHint(string layout) => layout switch
    {
        "Pack" => "Rows keep one height; overlapping bars get thinner lanes.",
        "Overlap" => "Rows keep one height; overlapping bars are drawn over each other.",
        _ => "Each overlap gets a lane of its own and the row grows.",
    };

    /// <summary>Hours typed in the editor as work: whole quarter hours, at least one.</summary>
    public static TimeSpan WorkFromHours(double hours) =>
        TimeSpan.FromMinutes(Math.Max(15, Math.Round(hours * 4, MidpointRounding.AwayFromZero) * 15));

    /// <summary>The editor's message for the name, or null when it is fine.</summary>
    public static string? NameError(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "Give the event a name." : null;

    /// <summary>The editor's message for the work, or null when it is fine.</summary>
    public static string? WorkError(double hours) =>
        double.IsNaN(hours) || hours <= 0 ? "Work must be more than 0 hours." : null;

    /// <summary>
    /// The resource names to offer for <paramref name="query"/>: those containing it (ignoring case), in
    /// order, at most <paramref name="cap"/>. An empty query (or one that is the current name, as when the
    /// field shows the selection) lists the first ones, with <paramref name="current"/> first so the
    /// selection is always there to see.
    /// </summary>
    public static IReadOnlyList<string> Matches(IReadOnlyList<string> names, string? query, int cap, string? current = null)
    {
        var q = (query ?? "").Trim();
        var all = q.Length == 0 || q == current;
        var found = new List<string>(Math.Min(cap, names.Count));
        if (all && current is not null)
        {
            found.Add(current);
        }

        for (var i = 0; i < names.Count && found.Count < cap; i++)
        {
            var name = names[i];
            if (all ? name != current : name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                found.Add(name);
            }
        }

        return found;
    }

    /// <summary>How many names contain <paramref name="query"/>, for "50 of 1,204" under a capped list.</summary>
    public static int CountMatches(IReadOnlyList<string> names, string? query, string? current = null)
    {
        var q = (query ?? "").Trim();
        if (q.Length == 0 || q == current)
        {
            return names.Count;
        }

        var count = 0;
        foreach (var name in names)
        {
            count += name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0;
        }

        return count;
    }

    /// <summary>
    /// Unique display keys for names that may repeat: the name itself, or "Name (#id)" for the second
    /// and later of the same name.
    /// </summary>
    public static string[] UniqueKeys(IReadOnlyList<string> names)
    {
        var keys = new string[names.Count];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < names.Count; i++)
        {
            var key = names[i];
            if (!seen.Add(key))
            {
                key = key + " (#" + i.ToString(CultureInfo.InvariantCulture) + ")";
                seen.Add(key);
            }

            keys[i] = key;
        }

        return keys;
    }

    // ---- Touch ----------------------------------------------------------------------------------------

    /// <summary>
    /// The menu's touch actions (the timeline's TouchActions flags, by value), in the order a menu shows them, each with its
    /// data-scheduler part and its words.
    /// </summary>
    public static readonly IReadOnlyList<(int Flag, string Part, string Label)> TouchActionItems =
    [
        (128, "edit", "Edit"),
        (64, "rename", "Rename"),
        (1, "select-several", "Select several"),
        (2, "pin", "Pin here"),
        (4, "unpin", "Unpin"),
        (8, "move-whole", "Move all parts"),
        (16, "milestone", "Make milestone"),
        (32, "paste", "Paste"),
        (512, "copy", "Copy"),
        (1024, "cut", "Cut"),
        (256, "delete", "Delete"),
    ];

    /// <summary>The one touch action item for <paramref name="flag"/> when <paramref name="actions"/> has it, else null.</summary>
    public static (int Flag, string Part, string Label)? TouchActionItem(int actions, int flag)
    {
        foreach (var item in TouchActionItems)
        {
            if (item.Flag == flag)
            {
                return (actions & flag) != 0 ? item : null;
            }
        }

        return null;
    }

    // ---- 0.7.0: locks, "Only between", the time axis -------------------------------------------------

    /// <summary>
    /// The editor title's lock badge: "Locked" when nothing about the event can change from the timeline (not editable, or it
    /// can neither move, resize nor change row), "Partly locked" when some of it cannot, null when all of it can.
    /// </summary>
    public static string? LockText(bool editable, bool canMove, bool canResize, bool canChangeRow)
    {
        if (!editable || (!canMove && !canResize && !canChangeRow))
        {
            return "Locked";
        }

        return canMove && canResize && canChangeRow ? null : "Partly locked";
    }

    /// <summary>"Only between"'s Until, a day (the whole of it counts), as the area's end: midnight after it.</summary>
    public static DateTime? AreaEnd(DateTime? untilDay) => untilDay is { } d ? d.Date.AddDays(1) : null;

    /// <summary>An area's end as "Only between"'s Until day: the day before a midnight end, else the end's own day.</summary>
    public static DateTime? UntilDay(DateTime? areaEnd) => areaEnd is { } t ? (t.TimeOfDay == TimeSpan.Zero ? t.Date.AddDays(-1) : t.Date) : null;

    /// <summary>"Only between"'s message: an Until before the From cannot be saved.</summary>
    public static string? OnlyBetweenError(DateTime? from, DateTime? until) =>
        from is { } f && until is { } u && u.Date < f.Date ? "“Until” is before “From”." : null;

    /// <summary>"Only between" in words, for its hint.</summary>
    public static string OnlyBetweenHint(DateTime? from, DateTime? until) => (from, until) switch
    {
        (null, null) => "Empty: it may go anywhere in time.",
        ({ } f, null) => "Not before " + f.ToString("ddd d MMM", CultureInfo.InvariantCulture) + ".",
        (null, { } u) => "Done by the end of " + u.ToString("ddd d MMM", CultureInfo.InvariantCulture) + ".",
        ({ } f, { } u) => "From " + f.ToString("ddd d MMM", CultureInfo.InvariantCulture) + " to the end of " + u.ToString("ddd d MMM", CultureInfo.InvariantCulture) + ".",
    };

    /// <summary>An hour of the day for the working-hours selects: "08:00"; 24 reads "24:00".</summary>
    public static string Hour(int hour) => hour.ToString("00", CultureInfo.InvariantCulture) + ":00";

    /// <summary>
    /// Working hours from the two selects ("8" and "18"): null when either is not a whole hour from 0 to 24 or the end is not
    /// after the start (the timeline refuses such a range).
    /// </summary>
    public static (int From, int To)? WorkingHours(string? from, string? to) =>
        int.TryParse(from, NumberStyles.Integer, CultureInfo.InvariantCulture, out var f)
        && int.TryParse(to, NumberStyles.Integer, CultureInfo.InvariantCulture, out var t)
        && f >= 0 && t <= 24 && t > f
            ? (f, t)
            : null;
}
