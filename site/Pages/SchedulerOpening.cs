using System.Globalization;
using NetWasm.UI;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// A timeline that opens on a time (<c>TimelineViewport.Start</c>) at a zoom other than the model's first one.
/// Scheduler 0.10.0 works the opening out once, in the model's constructor, at 6 px an hour: a <c>SetScale</c> before the
/// page has the timeline moves the rendered window but not the offset the stylesheet draws it at (<c>--tl-open</c>, the
/// opened time's x), so the HTML showed another day than the window it had rendered, and the page scrolled there when it
/// started. Until the scheduler moves the opening with the zoom, this zooms about the opened time (so the window is the
/// one around it at the new scale) and writes the opened time's x at that scale over the stylesheet's, for this timeline
/// only (its <c>data-tl</c>). The same markup in the prerender and the browser's first render, so hydration keeps it.
/// </summary>
internal static class SchedulerOpening
{
    public static Content Zoom(TimelineModel m, double pxPerHour, DateTime start)
    {
        m.SetScale(pxPerHour, m.X(start));
        var x = m.X(start).ToString("0.##", CultureInfo.InvariantCulture);
        var key = m.InstanceKey.ToString(CultureInfo.InvariantCulture);
        return El("style", Attr("data-tl-opening", key),
            Text(".tl-viewport[data-tl=\"" + key + "\"][data-opening]{--tl-open:" + x + "px !important}"));
    }
}
