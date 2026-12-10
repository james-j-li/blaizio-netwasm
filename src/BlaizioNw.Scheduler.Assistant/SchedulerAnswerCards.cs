using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The cards the assistant panel draws its answers as, one per kind (<see cref="SchedulerAnswerKind"/>): rows of events that
/// select and show themselves on the chart, free slots, each person's load against capacity, conflicts by kind, the critical
/// path with slack, what changed by event, the facts about an event, and a proposal with Accept and Reject.
/// </summary>
internal static class SchedulerAnswerCards
{
    private const int Rows = 6;

    public static Node Render(TimelineModel m, BzSchedulerAssistant assistant, SchedulerAnswerCard card)
    {
        var a = card.Answer;
        var body = card switch
        {
            SchedulerProposalCard p => Proposal(m, assistant, p),
            _ => a.Kind switch
            {
                SchedulerAnswerKind.Events => Events(m, assistant, a),
                SchedulerAnswerKind.FreeTime => Free(m, assistant, card),
                SchedulerAnswerKind.Load => Load(m, a),
                SchedulerAnswerKind.Conflicts => Conflicts(m, assistant, a),
                SchedulerAnswerKind.CriticalPath => Critical(m, assistant, a),
                SchedulerAnswerKind.Changes => Changes(m, assistant, a),
                SchedulerAnswerKind.Explain => Explain(m, assistant, a),
                SchedulerAnswerKind.Error => Error(a),
                SchedulerAnswerKind.Done => Done(a),
                _ => Suggestions(m, assistant, card),
            },
        };
        return Div(
            Class("bz-assist-card"),
            Attr("data-scheduler", "ask-card"),
            Attr("data-kind", KindName(a.Kind, card)),
            body);
    }

    /// <summary>The card's <c>data-kind</c>: events, free, load, conflicts, critical, changes, explain, proposal, done, error, suggestions.</summary>
    public static string KindName(SchedulerAnswerKind kind, SchedulerAnswerCard? card = null) => card is SchedulerProposalCard ? "proposal" : kind switch
    {
        SchedulerAnswerKind.Events => "events",
        SchedulerAnswerKind.FreeTime => "free",
        SchedulerAnswerKind.Load => "load",
        SchedulerAnswerKind.Conflicts => "conflicts",
        SchedulerAnswerKind.CriticalPath => "critical",
        SchedulerAnswerKind.Changes => "changes",
        SchedulerAnswerKind.Explain => "explain",
        SchedulerAnswerKind.Proposal => "proposal",
        SchedulerAnswerKind.Done => "done",
        SchedulerAnswerKind.Error => "error",
        _ => "suggestions",
    };

    // ---- pieces ----------------------------------------------------------------------------------------------------------

    private static Node Head(string title, string? summary, params Content[] actions) => Div(
        Class("bz-assist-card-head"),
        Div(Class("bz-assist-card-titles"),
            Div(Class("bz-assist-card-title"), title),
            summary is { Length: > 0 } ? P(Class("bz-assist-card-summary"), summary) : Spread()),
        actions.Length > 0 ? Div([Class("bz-assist-card-actions"), .. actions]) : Spread());

    private static Node Small(string label, string part, Action run, Icon? icon = null, ButtonVariant variant = ButtonVariant.Outline) => new BzButton
    {
        Variant = variant,
        Size = ButtonSize.Xs,
        OnClick = run,
        Attributes = [Class("bz-assist-small"), Attr("data-scheduler", part)],
        ChildContent = new Slot(() => icon is null ? new Content[] { label } : new Content[] { new BzIcon { Icon = icon.Value }, label }),
    }.Render();

    private static string Colour(TimelineModel m, int id)
    {
        var s = m.Schedule;
        if (id < 0 || id >= s.Events.Count || s.Events[id].IsRemoved)
        {
            return "var(--muted-foreground)";
        }

        var n = ((m.Options.ColourOf(s.Events[id]) % 8) + 8) % 8;
        return "var(--tl-step-" + n.ToString(CultureInfo.InvariantCulture) + ", var(--primary))";
    }

    /// <summary>"Mon 14 Dec 09:00–17:00", or with both days when it spans more than one.</summary>
    internal static string WhenText(TimelineModel m, string start, string end)
    {
        if (SchedulerAnswer.Time(start) is not { } a)
        {
            return start;
        }

        var l = m.Locale;
        var first = l.ShortDay(a) + " " + l.DayMonth(a);
        var timed = a.TimeOfDay != TimeSpan.Zero || (SchedulerAnswer.Time(end) is { } e0 && e0.TimeOfDay != TimeSpan.Zero);
        if (SchedulerAnswer.Time(end) is not { } b)
        {
            return timed ? first + " " + l.Clock(a) : first;
        }

        if (!timed)
        {
            var last = b.AddDays(-1);
            return last.Date <= a.Date ? first : first + " – " + l.ShortDay(last) + " " + l.DayMonth(last);
        }

        return a.Date == b.Date
            ? first + " " + l.Clock(a) + "–" + l.Clock(b)
            : first + " " + l.Clock(a) + " – " + l.ShortDay(b) + " " + l.DayMonth(b) + " " + l.Clock(b);
    }

    private static string Day(TimelineModel m, string iso) =>
        SchedulerAnswer.Time(iso) is { } t ? m.Locale.ShortDay(t) + " " + m.Locale.DayMonth(t) + (t.TimeOfDay != TimeSpan.Zero ? " " + m.Locale.Clock(t) : "") : iso;

    private static void Reveal(TimelineModel m, BzSchedulerAssistant assistant, int id)
    {
        if (id < 0 || id >= m.Schedule.Events.Count || m.Schedule.Events[id].IsRemoved)
        {
            return;
        }

        m.Reveal(id);
        if (assistant.Chrome?.ActiveView is { } view)
        {
            view.Reveal(id);
        }
    }

    private static void Select(TimelineModel m, BzSchedulerAssistant assistant, IReadOnlyList<int> ids)
    {
        var live = ids.Where(i => i >= 0 && i < m.Schedule.Events.Count && !m.Schedule.Events[i].IsRemoved).ToArray();
        if (live.Length == 0)
        {
            return;
        }

        m.SelectMany(live);
        if (assistant.Chrome?.ActiveView is { } view)
        {
            view.Reveal(live[0]);
            m.SelectMany(live);
        }
        else
        {
            m.GoTo(m.Schedule.Events[live[0]].Start);
        }
    }

    private static string StatusWord(TimelineModel m, string status) => status switch
    {
        "late" => m.T(ChromeText.AskLate),
        "at_risk" => m.T(ChromeText.AskAtRisk),
        "in_progress" => m.T(ChromeText.AskInProgress),
        "done" => m.T(ChromeText.Done),
        _ => "",
    };

    private static Node EventRow(TimelineModel m, BzSchedulerAssistant assistant, int id, string name, string when, string person, string status = "", string? extra = null) =>
        Button(
            Type("button"),
            Class("bz-assist-row"),
            Attr("data-scheduler", "ask-row"),
            Attr("data-id", BzSchedulerAssistant.Int(id)),
            Attr("aria-pressed", () =>
            {
                _ = m.Selection.Value;
                return m.Selection.Value.Contains(id) ? "true" : "false";
            }),
            OnClick(() => Reveal(m, assistant, id)),
            Span(Class("bz-assist-dot"), Attr("aria-hidden", "true"), Style("background:" + Colour(m, id))),
            Span(Class("bz-assist-row-main"),
                Span(Class("bz-assist-row-name"), name),
                Span(Class("bz-assist-row-detail"), person.Length > 0 ? when + " · " + person : when),
                extra is { Length: > 0 } ? Span(Class("bz-assist-row-extra"), extra) : Spread()),
            StatusWord(m, status) is { Length: > 0 } word
                ? Span(Class("bz-assist-status"), Attr("data-status", status), word)
                : Spread());

    // A list that shows its first rows and a button for the rest.
    private static Node Folded(TimelineModel m, int count, Func<int, Node> row, string part = "ask-rows")
    {
        var all = new Signal<bool>(count <= Rows + 1);
        return Div(Class("bz-assist-rows"), Attr("data-scheduler", part),
            Each(() => Enumerable.Range(0, all.Value ? count : Math.Min(Rows, count)).ToArray(), i => i, row),
            When(() => !all.Value, () => new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.Xs,
                OnClick = () => all.Value = true,
                Attributes = [Class("bz-assist-more"), Attr("data-scheduler", "ask-more")],
                ChildContent = new Slot(() => m.F(ChromeText.AskMore, BzSchedulerAssistant.Int(count - Rows))),
            }.Render()));
    }

    // ---- the cards -------------------------------------------------------------------------------------------------------

    private static Node Events(TimelineModel m, BzSchedulerAssistant assistant, SchedulerAnswer a)
    {
        var ids = a.Events.Select(e => e.Id).ToArray();
        if (a.Events.Count == 0)
        {
            return Head(m.T(ChromeText.AskNothing), a.Summary);
        }

        return Div(Class("contents"),
            Head(m.F(ChromeText.AskEventsFound, BzSchedulerAssistant.Int(a.Total)), a.Summary,
                Small(m.T(ChromeText.AskSelectAll), "ask-select-all", () => Select(m, assistant, ids)),
                Small(m.T(ChromeText.AskShowOnly), "ask-show-only", () => assistant.ShowOnly(ids))),
            Folded(m, a.Events.Count, i =>
            {
                var e = a.Events[i];
                return EventRow(m, assistant, e.Id, e.Name, WhenText(m, e.Start, e.End), e.Resource, e.Status, e.Done is int d && d > 0 && d < 100 ? BzSchedulerAssistant.Int(d) + " %" : null);
            }));
    }

    private static Node Free(TimelineModel m, BzSchedulerAssistant assistant, SchedulerAnswerCard card)
    {
        var a = card.Answer;
        var target = card.Target is int t && t >= 0 && t < m.Schedule.Events.Count && !m.Schedule.Events[t].IsRemoved ? t : (int?)null;
        return Div(Class("contents"),
            Head(m.T(ChromeText.AskFreeTime), a.Summary),
            target is int tid ? P(Class("bz-assist-card-note"), m.F(ChromeText.AskSlotFor, m.Schedule.Events[tid].Name)) : Spread(),
            a.Slots.Count == 0
                ? P(Class("bz-assist-card-note"), m.T(ChromeText.AskNothing))
                : Folded(m, a.Slots.Count, i =>
                {
                    var s = a.Slots[i];
                    return Div(Class("bz-assist-slot"), Attr("data-scheduler", "ask-slot"),
                        new BzIcon { Icon = BzGlyphs.Clock, Attributes = [Class("bz-assist-slot-icon"), Attr("aria-hidden", "true")] },
                        Span(Class("bz-assist-row-main"),
                            Span(Class("bz-assist-row-name"), WhenText(m, s.Start, s.End)),
                            Span(Class("bz-assist-row-detail"), m.T(ChromeText.HoursValue).Replace("{0}", SchedulerAnswer.Hours(s.Hours)))),
                        target is int id
                            ? Small(m.T(ChromeText.AskUseSlot), "ask-use-slot", () => assistant.Run(
                                m.T(ChromeText.AskUseSlot) + ": " + m.Schedule.Events[id].Name + " · " + WhenText(m, s.Start, ""),
                                "propose_move",
                                "{\"event\":" + BzSchedulerAssistant.Int(id) + ",\"start\":\"" + s.Start + "\"}"))
                            : Spread());
                }, "ask-slots"));
    }

    private static Node Load(TimelineModel m, SchedulerAnswer a) => Div(Class("contents"),
        Head(m.T(ChromeText.AskLoad), a.Summary),
        Div(Class("bz-assist-rows"), Attr("data-scheduler", "ask-load"),
            Spread(a.Load.Select(l => (Content)Div(
                Class(l.Over ? "bz-assist-load bz-assist-load-over" : "bz-assist-load"),
                Attr("data-scheduler", "ask-load-row"),
                Attr("data-over", l.Over ? "true" : "false"),
                Div(Class("bz-assist-load-top"),
                    Span(Class("bz-assist-row-name"), l.Resource),
                    l.Over ? Span(Class("bz-assist-status"), Attr("data-status", "over"), m.T(ChromeText.AskOver)) : Spread(),
                    Span(Class("bz-assist-load-num"), BzSchedulerAssistant.Int(l.Percent) + " %")),
                new BzProgress
                {
                    Value = new Prop<double?>(() => Math.Min(100, l.Percent)),
                    Color = l.Over ? StatusColor.Destructive : l.Percent >= 85 ? StatusColor.Warning : StatusColor.Default,
                    AriaLabel = l.Resource + " " + BzSchedulerAssistant.Int(l.Percent) + " %",
                    Attributes = [Class("bz-assist-load-bar")],
                },
                Span(Class("bz-assist-row-detail"), m.F(ChromeText.AskBooked, SchedulerAnswer.Hours(l.Booked), SchedulerAnswer.Hours(l.Capacity))
                    + (l.OverloadedDays.Count > 0 ? " · " + string.Join(", ", l.OverloadedDays.Take(4).Select(d => Day(m, d))) : "")))).ToArray())));

    private static Node Conflicts(TimelineModel m, BzSchedulerAssistant assistant, SchedulerAnswer a)
    {
        if (a.Conflicts.Count == 0)
        {
            return Head(m.T(ChromeText.AskConflicts), a.Summary);
        }

        static string Group(string kind) => kind switch
        {
            "overlap" => "overlap",
            "link" or "dependency" or "broken_link" => "link",
            "deadline" or "missed_deadline" => "deadline",
            _ => "other",
        };

        var groups = a.Conflicts.GroupBy(c => Group(c.Kind)).OrderBy(g => g.Key switch { "overlap" => 0, "link" => 1, "deadline" => 2, _ => 3 }).ToArray();
        return Div(Class("contents"),
            Head(m.T(ChromeText.AskConflicts), a.Summary),
            Spread(groups.Select(g => (Content)Div(Class("bz-assist-group"), Attr("data-scheduler", "ask-conflict-group"), Attr("data-group", g.Key),
                Div(Class("bz-assist-group-title"), m.T(g.Key switch
                {
                    "overlap" => ChromeText.AskOverlaps,
                    "link" => ChromeText.AskBrokenLinks,
                    "deadline" => ChromeText.AskMissedDeadlines,
                    _ => ChromeText.AskOtherProblems,
                }) + " · " + BzSchedulerAssistant.Int(g.Count())),
                Spread(g.Select(c => (Content)Div(Class("bz-assist-conflict"), Attr("data-scheduler", "ask-conflict"), Attr("data-key", c.Key),
                    Div(Class("bz-assist-row-main"),
                        Span(Class("bz-assist-row-name"), c.Reason),
                        Span(Class("bz-assist-row-detail"), WhenText(m, c.Start, c.End) + (c.Resource is { Length: > 0 } r ? " · " + r : ""))),
                    Div(Class("bz-assist-conflict-actions"),
                        Small(m.T(ChromeText.AskShow), "ask-conflict-show", () => Select(m, assistant, c.Events), BzGlyphs.Search, ButtonVariant.Ghost),
                        Small(m.T(ChromeText.AskProposeFix), "ask-conflict-fix", () => assistant.Run(
                            m.T(ChromeText.AskProposeFix) + ": " + c.Reason, "propose_resolve", "{\"conflict\":\"" + c.Key.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"}"))))).ToArray()))).ToArray()));
    }

    private static Node Critical(TimelineModel m, BzSchedulerAssistant assistant, SchedulerAnswer a) => Div(Class("contents"),
        Head(m.T(ChromeText.AskCritical), a.Summary,
            Small(m.T(ChromeText.AskSelectAll), "ask-select-all", () => Select(m, assistant, a.Chain.Select(s => s.Id).ToArray()))),
        El("ol", Class("bz-assist-chain"), Attr("data-scheduler", "ask-chain"),
            Spread(a.Chain.Select((s, i) => (Content)Li(Class("bz-assist-chain-step"),
                Span(Class("bz-assist-chain-n"), Attr("aria-hidden", "true"), BzSchedulerAssistant.Int(i + 1)),
                EventRow(m, assistant, s.Id, s.Name, WhenText(m, s.Start, s.End), "", "", m.F(ChromeText.AskSlack, SchedulerAnswer.Hours(s.Slack))))).ToArray())),
        a.ProjectEnd.Length > 0 ? P(Class("bz-assist-card-note"), m.F(ChromeText.AskEnds, Day(m, a.ProjectEnd))) : Spread());

    private static string Place(TimelineModel m, SchedulerAnswerPlace? p) =>
        p is null ? "—" : WhenText(m, p.Start, p.End) + (p.Resource.Length > 0 ? " · " + p.Resource : "");

    private static Node ChangeRow(TimelineModel m, BzSchedulerAssistant assistant, SchedulerAnswerChange c) => Div(
        Class("bz-assist-change"),
        Attr("data-scheduler", "ask-change"),
        Attr("data-id", BzSchedulerAssistant.Int(c.Id)),
        Button(Type("button"), Class("bz-assist-change-name"), OnClick(() => Reveal(m, assistant, c.Id)),
            Span(Class("bz-assist-dot"), Attr("aria-hidden", "true"), Style("background:" + Colour(m, c.Id))),
            Span(Class("bz-assist-row-name"), c.Name),
            c.KnockOn ? Span(Class("bz-assist-knock"), m.T(ChromeText.AskKnockOn)) : Spread()),
        c.Text is { Length: > 0 } text ? P(Class("bz-assist-row-detail"), text) : Spread(),
        c.Before is not null || c.After is not null
            ? Div(Class("bz-assist-before-after"),
                Span(Class("bz-assist-before"), Place(m, c.Before)),
                new BzIcon { Icon = BzGlyphs.ArrowRight, Attributes = [Class("bz-assist-arrow"), Attr("aria-hidden", "true")] },
                Span(Class("bz-assist-after"), Place(m, c.After)))
            : Spread());

    private static Node Changes(TimelineModel m, BzSchedulerAssistant assistant, SchedulerAnswer a) => Div(Class("contents"),
        Head(m.T(ChromeText.AskChanges), a.Summary),
        a.Changes.Count == 0
            ? P(Class("bz-assist-card-note"), m.T(ChromeText.AskNoChanges))
            : Folded(m, a.Changes.Count, i => ChangeRow(m, assistant, a.Changes[i]), "ask-changes"));

    private static Node Explain(TimelineModel m, BzSchedulerAssistant assistant, SchedulerAnswer a) => Div(Class("contents"),
        Head(m.T(ChromeText.AskExplain) + (a.EventId >= 0 && a.EventId < m.Schedule.Events.Count ? " · " + m.Schedule.Events[a.EventId].Name : ""), a.Summary),
        Ul(Class("bz-assist-facts"), Attr("data-scheduler", "ask-facts"),
            Spread(a.Facts.Select(f => (Content)Li(Class("bz-assist-fact"), Attr("data-kind", f.Kind),
                f.Event is int id && id >= 0 && id < m.Schedule.Events.Count
                    ? Button(Type("button"), Class("bz-assist-fact-link"), Attr("data-scheduler", "ask-fact-link"), OnClick(() => Reveal(m, assistant, id)), f.Text)
                    : Span(f.Text))).ToArray())));

    private static Node Proposal(TimelineModel m, BzSchedulerAssistant assistant, SchedulerProposalCard card)
    {
        var a = card.Answer;
        var p = card.Proposal;
        var changes = a.Changes.Count > 0 ? a.Changes : [];
        return Div(Class("contents"),
            Head(m.T(ChromeText.AskProposal), p.Refused ? m.F(ChromeText.AskRefused, p.Reason ?? a.Reason ?? "") : a.Summary),
            changes.Count > 0 ? Folded(m, changes.Count, i => ChangeRow(m, assistant, changes[i]), "ask-proposal-changes") : Spread(),
            a.MoreChanges > 0 ? P(Class("bz-assist-card-note"), m.F(ChromeText.AskMoreChanges, BzSchedulerAssistant.Int(a.MoreChanges))) : Spread(),
            a.Clears.Count > 0 || a.Makes.Count > 0
                ? Div(Class("bz-assist-badges"),
                    a.Clears.Count > 0 ? Span(Class("bz-assist-status"), Attr("data-status", "ok"), Attr("data-scheduler", "ask-clears"), m.F(ChromeText.AskClears, BzSchedulerAssistant.Int(a.Clears.Count))) : Spread(),
                    a.Makes.Count > 0 ? Span(Class("bz-assist-status"), Attr("data-status", "over"), Attr("data-scheduler", "ask-makes"), m.F(ChromeText.AskMakes, BzSchedulerAssistant.Int(a.Makes.Count))) : Spread())
                : Spread(),
            a.EndAfter.Length > 0 ? P(Class("bz-assist-card-note"), m.F(ChromeText.AskEndMoves, Day(m, a.EndAfter), Day(m, a.EndBefore))) : Spread(),
            p.Refused
                ? Spread()
                : new BzApproval
                {
                    Part = card.Approval,
                    ApproveLabel = m.T(ChromeText.AskAccept),
                    RejectLabel = m.T(ChromeText.AskReject),
                    ApprovedLabel = m.T(ChromeText.AskAccepted),
                    RejectedLabel = m.T(ChromeText.AskRejected),
                    CancelledLabel = m.T(ChromeText.AskDropped),
                    OnAnswer = card.Decide,
                    Attributes = [Class("bz-assist-approval"), Attr("data-scheduler", "ask-approval")],
                }.Render());
    }

    private static Node Done(SchedulerAnswer a) => P(Class("bz-assist-card-note"), Attr("data-status", a.Status), a.Summary);

    private static Node Error(SchedulerAnswer a) => P(Class("bz-assist-card-note bz-assist-card-error"), Attr("role", "alert"), a.Summary);

    private static Node Suggestions(TimelineModel m, BzSchedulerAssistant assistant, SchedulerAnswerCard card) =>
        card.Suggestions.Count == 0
            ? P(Class("bz-assist-card-note"), card.Answer.Summary)
            : Div(Class("bz-assist-chips bz-assist-chips-wrap"), Attr("data-scheduler", "ask-suggestions"), Attr("role", "group"), Attr("aria-label", m.T(ChromeText.AskSuggestions)),
                Spread(card.Suggestions.Select(s => (Content)new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => assistant.Ask(s),
                    Attributes = [Class("bz-assist-chip"), Attr("data-scheduler", "ask-chip"), Attr("title", s)],
                    ChildContent = new Slot(() => Span(Class("bz-assist-chip-text"), s)),
                }).ToArray()));
}
