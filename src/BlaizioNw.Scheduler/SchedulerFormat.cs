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
    /// The tooltip of Undo or Redo: what it would do (<c>Undo “Move Job 4”</c>), or that there is nothing
    /// to do. The shortcut is shown beside it, not in it.
    /// </summary>
    public static string HistoryTitle(string verb, string? next) =>
        next is { Length: > 0 } what ? verb + " “" + what + "”" : "Nothing to " + verb.ToLowerInvariant();

    /// <summary>
    /// How far the Earlier and Later buttons move when the visible width is not known: about 80% of a
    /// typical screen at each zoom (Hours, Days, Weeks).
    /// </summary>
    public static TimeSpan PageStep(int zoomIndex) => zoomIndex switch
    {
        0 => TimeSpan.FromHours(8),
        1 => TimeSpan.FromDays(3),
        _ => TimeSpan.FromDays(14),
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
