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

    /// <summary>Hours typed as a dependency's lag: whole quarter hours, never negative.</summary>
    public static TimeSpan LagFromHours(double hours) =>
        double.IsNaN(hours) || hours <= 0 ? TimeSpan.Zero : TimeSpan.FromMinutes(Math.Round(hours * 4, MidpointRounding.AwayFromZero) * 15);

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
}
