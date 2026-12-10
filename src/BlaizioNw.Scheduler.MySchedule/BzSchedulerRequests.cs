using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.MySchedule;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The planner's inbox of the people's requests (from <see cref="BzMySchedule"/>): what waits first, each with who asked,
/// what for, their note, and Approve or Decline; a swap asked of "anyone" picks the person here. Approving a swap gives the
/// event to that person (one undo step on the timeline); approved time off shows as days off in the person's schedule. A
/// count of what waits sits in its heading (<c>data-requests="count"</c>).
/// </summary>
public sealed class BzSchedulerRequests : Component
{
    /// <summary>The requests shared with the people's app.</summary>
    public required SchedulerRequests Requests { get; init; }

    /// <summary>Also lists the answered ones (under what waits). Default true.</summary>
    public bool ShowAnswered { get; init; } = true;

    protected override Node Build()
    {
        var m = Requests.Timeline;
        return El(
            "section",
            Class("bz-my-inbox"),
            Attr("data-requests", "inbox"),
            m.Dir(),
            m.Lang(),
            Attr("aria-labelledby", "bz-my-inbox-title"),
            Div(Class("bz-my-inbox-head"),
                new BzIcon { Icon = BzGlyphs.Inbox, Attributes = [Attr("aria-hidden", "true")] },
                H2(Id("bz-my-inbox-title"), Class("bz-my-h"), Text(() => m.T(ChromeText.MyInbox))),
                new BzBadge
                {
                    Variant = BadgeVariant.Accent,
                    Attributes = [Class("bz-my-inbox-count"), Attr("data-requests", "count"), Attr("data-count", () => BzMySchedule.Int(Requests.PendingCount))],
                    ChildContent = new Slot(() => Text(() => BzMySchedule.Int(Requests.PendingCount))),
                }),
            Each(
                () => Requests.All.Where(r => r.State == MyRequestState.Pending || ShowAnswered).OrderBy(r => r.State == MyRequestState.Pending ? 0 : 1).ThenByDescending(r => r.Id).ToList(),
                r => BzMySchedule.Int(r.Id) + ":" + BzMySchedule.StateName(r.State),
                r => Card(m, r)),
            When(() => Requests.PendingCount == 0 && (!ShowAnswered || Requests.All.Count == 0), () => P(Class("bz-my-empty"), Attr("data-requests", "empty"), Text(() => m.T(ChromeText.MyInboxEmpty)))));
    }

    private Node Card(TimelineModel m, SchedulerRequest r)
    {
        if (r.Kind != SchedulerRequestKind.Swap || r.SwapWith >= 0 || r.State != MyRequestState.Pending)
        {
            return BzMySchedule.RequestCard(m, r, Requests);
        }

        // "Anyone": the planner picks who takes it (the first other person by default).
        var people = m.Schedule.Resources.Select((x, i) => (x, i)).Where(p => p.i != r.ResourceId && !p.x.IsRemoved).ToList();
        var to = new Signal<int>(people.Count > 0 ? people[0].i : -1);
        var id = "bz-my-give-" + BzMySchedule.Int(r.Id);
        var picker = Div(Class("bz-my-give"),
            Label(Class("bz-my-sublabel"), Attr("for", id), Text(() => m.T(ChromeText.MySwapWith))),
            El("select", Id(id), Class("bz-my-field"), Attr("data-requests", "give-to"),
                OnChange(ev => to.Value = int.TryParse(ev.Value, out var v) ? v : -1),
                Spread(people.Select(p => (Content)El("option", Attr("value", BzMySchedule.Int(p.i)), p.x.Name)).ToArray())));
        return BzMySchedule.RequestCard(m, r, Requests, () => to.Peek(), picker);
    }
}
