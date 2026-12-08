using System.Globalization;
using Scheduling;
using Scheduling.Timeline;

namespace BlaizioNw.Scheduler;

/// <summary>
/// Ready-made columns for the timeline's resource grid (<see cref="TimelineOptions.Columns"/>), each a
/// thin wrapper that builds a <see cref="TimelineColumn"/>. Under BlaizioNw's themes the badges and
/// avatars look like <c>BzBadge</c> and <c>BzAvatar</c> (<c>styles/scheduler.css</c>). Every column sorts
/// when its header is clicked; the row filter searches the name and the Text, Badge and Avatar cells.
/// </summary>
/// <example>
/// <code>
/// Columns =
/// [
///     SchedulerColumns.Avatar("Crew", r => ((Crew)r.Tag!).Role),
///     SchedulerColumns.Badge("status", "Status", r => ((Crew)r.Tag!).Status),
///     SchedulerColumns.Load(),
/// ],
/// </code>
/// </example>
public static class SchedulerColumns
{
    /// <summary>The resource's name with its calendar, its overlap count and its lanes (the timeline's own first column).</summary>
    public static TimelineColumn Name(string header = "Resource", int width = 220) => TimelineColumn.Name(header, width);

    /// <summary>Text from the resource (keep <paramref name="value"/> a cheap read, say of <see cref="Resource.Tag"/>).</summary>
    public static TimelineColumn Text(string id, string header, Func<Resource, string> value, int width = 120) => new()
    {
        Id = id,
        Header = header,
        Width = width,
        MinWidth = 56,
        Kind = ColumnKind.Text,
        Value = r => value(r),
    };

    /// <summary>
    /// A number, right-aligned in tabular figures and sorted as a number. <paramref name="format"/> is a
    /// .NET format string ("N0" by default, "0.0", "P0" ...), invariant culture.
    /// </summary>
    public static TimelineColumn Number(string id, string header, Func<Resource, double> value, string? format = null, int width = 90)
    {
        var f = format ?? "N0";
        return new()
        {
            Id = id,
            Header = header,
            Width = width,
            MinWidth = 48,
            Kind = ColumnKind.Number,
            Value = r => value(r).ToString(f, CultureInfo.InvariantCulture),
            Compare = (a, b) => value(a).CompareTo(value(b)),
        };
    }

    /// <summary>A pill in one of the four tones (Neutral, Accent, Warning, Danger): a status, a priority.</summary>
    public static TimelineColumn Badge(string id, string header, Func<Resource, (string Text, RangeTone Tone)> value, int width = 110) => new()
    {
        Id = id,
        Header = header,
        Width = width,
        MinWidth = 64,
        Kind = ColumnKind.Badge,
        Value = r => value(r).Text,
        Tone = r => value(r).Tone,
    };

    /// <summary>
    /// The resource's initials in a circle (one of the eight category colours, from the name), its name, and
    /// <paramref name="detail"/> as a muted second line at the Default and Comfortable densities. Use it
    /// in place of <see cref="Name"/>.
    /// </summary>
    public static TimelineColumn Avatar(string header = "Resource", Func<Resource, string?>? detail = null, int width = 240) => new()
    {
        Id = "resource",
        Header = header,
        Width = width,
        MinWidth = 120,
        Kind = ColumnKind.Avatar,
        Detail = detail,
    };

    /// <summary>
    /// A thin track of the work booked on screen against the working time there, the part over 100% in
    /// the conflict colour, and the percentage. Sorting by it takes the loads at the moment of the click.
    /// </summary>
    public static TimelineColumn Load(string header = "Load", int width = 110) => new()
    {
        Id = "load",
        Header = header,
        Width = width,
        MinWidth = 72,
        Kind = ColumnKind.Load,
    };
}
