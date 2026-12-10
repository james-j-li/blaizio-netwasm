using NetWasm.UI.Reactive;
using Scheduling.MySchedule;
using Scheduling.Timeline;

namespace BlaizioNw.Scheduler;

/// <summary>What a person asked the planner for.</summary>
public enum SchedulerRequestKind
{
    /// <summary>To swap or hand over one of their events (to a person, or to anyone).</summary>
    Swap,

    /// <summary>Whole days off.</summary>
    TimeOff,
}

/// <summary>One request: who asked, for what, and where it stands.</summary>
public sealed class SchedulerRequest
{
    internal SchedulerRequest(int id, SchedulerRequestKind kind, int resourceId)
    {
        Id = id;
        Kind = kind;
        ResourceId = resourceId;
    }

    /// <summary>Its id (from 1, in the order asked).</summary>
    public int Id { get; }

    public SchedulerRequestKind Kind { get; }

    /// <summary>The person who asked.</summary>
    public int ResourceId { get; }

    /// <summary>The event to swap (-1 for time off).</summary>
    public int EventId { get; init; } = -1;

    /// <summary>The event's name when asked (the event may be renamed or removed since).</summary>
    public string EventName { get; init; } = "";

    /// <summary>The swap's other person (-1: anyone; the planner picks on Approve).</summary>
    public int SwapWith { get; init; } = -1;

    /// <summary>The event's time, or the first day off.</summary>
    public DateTime Start { get; init; }

    /// <summary>The event's end, or the last day off (inclusive).</summary>
    public DateTime End { get; init; }

    /// <summary>The person's note or reason.</summary>
    public string Note { get; init; } = "";

    /// <summary>When it was asked.</summary>
    public DateTime Asked { get; init; }

    /// <summary>Where it stands: Pending until the planner answers.</summary>
    public MyRequestState State { get; internal set; } = MyRequestState.Pending;

    /// <summary>Who the planner gave the event to on Approve (-1: none).</summary>
    public int GivenTo { get; internal set; } = -1;
}

/// <summary>
/// The requests and notes between the people (BzMySchedule) and the planner (BzSchedulerRequests): swaps, time off, notes on
/// events. One per schedule, shared by both sides. Approving a swap gives the event to the other person (one undo step on
/// the timeline); approved time off is drawn as days the person does not work in My schedule. A host that keeps them on a
/// server listens to <see cref="Asked"/> and <see cref="Answered"/>, and calls <see cref="Approve"/> or <see cref="Decline"/>
/// when the answer comes from elsewhere.
/// </summary>
public sealed class SchedulerRequests(TimelineModel timeline)
{
    private readonly Signal<IReadOnlyList<SchedulerRequest>> _all = new(Array.Empty<SchedulerRequest>());
    private readonly Dictionary<int, string> _notes = new();
    private readonly Signal<int> _revision = new(0);
    private int _next;

    /// <summary>The timeline the requests are about.</summary>
    public TimelineModel Timeline { get; } = timeline;

    /// <summary>Every request, oldest first (reactive).</summary>
    public IReadOnlyList<SchedulerRequest> All => _all.Value;

    /// <summary>Rises on every change (a request, an answer, a note): what reads the requests reads it.</summary>
    public int Revision => _revision.Value;

    /// <summary>How many wait for an answer (reactive).</summary>
    public int PendingCount => _all.Value.Count(r => r.State == MyRequestState.Pending);

    /// <summary>A request was made.</summary>
    public event Action<SchedulerRequest>? Asked;

    /// <summary>A request was approved or declined.</summary>
    public event Action<SchedulerRequest>? Answered;

    /// <summary>A note was saved.</summary>
    public event Action<int, string>? NoteSaved;

    /// <summary>Clock for <see cref="SchedulerRequest.Asked"/> (the schedule's now by default).</summary>
    public Func<DateTime> Now { get; set; } = () => DateTime.Now;

    /// <summary>The requests of one person, newest first (reactive).</summary>
    public IReadOnlyList<SchedulerRequest> Of(int resourceId) => _all.Value.Where(r => r.ResourceId == resourceId).Reverse().ToList();

    /// <summary>Asks to swap or hand over an event.</summary>
    public SchedulerRequest AskSwap(int resourceId, int eventId, int swapWith = -1, string note = "")
    {
        var e = Timeline.Schedule.Events[eventId];
        return Add(new SchedulerRequest(++_next, SchedulerRequestKind.Swap, resourceId)
        {
            EventId = eventId,
            EventName = e.Name,
            SwapWith = swapWith,
            Start = e.Start,
            End = e.End,
            Note = note,
            Asked = Now(),
        });
    }

    /// <summary>Asks for whole days off, <paramref name="first"/> to <paramref name="last"/>.</summary>
    public SchedulerRequest AskTimeOff(int resourceId, DateTime first, DateTime last, string reason = "")
    {
        if (last < first)
        {
            (first, last) = (last, first);
        }

        return Add(new SchedulerRequest(++_next, SchedulerRequestKind.TimeOff, resourceId)
        {
            Start = first.Date,
            End = last.Date,
            Note = reason,
            Asked = Now(),
        });
    }

    /// <summary>
    /// Approves a waiting request. A swap gives the event to <paramref name="to"/> (or to the person asked for); with
    /// nobody to give it to, or when the timeline refuses (read-only, locked), nothing is approved.
    /// </summary>
    public bool Approve(int id, int? to = null)
    {
        if (Find(id) is not { State: MyRequestState.Pending } r)
        {
            return false;
        }

        if (r.Kind == SchedulerRequestKind.Swap)
        {
            var target = to ?? r.SwapWith;
            if (target < 0 || !Timeline.Reassign(r.EventId, r.ResourceId, target))
            {
                return false;
            }

            r.GivenTo = target;
        }

        r.State = MyRequestState.Approved;
        Changed();
        Answered?.Invoke(r);
        return true;
    }

    /// <summary>Declines a waiting request: nothing changes on the schedule.</summary>
    public bool Decline(int id)
    {
        if (Find(id) is not { State: MyRequestState.Pending } r)
        {
            return false;
        }

        r.State = MyRequestState.Declined;
        Changed();
        Answered?.Invoke(r);
        return true;
    }

    /// <summary>A request by id, or null.</summary>
    public SchedulerRequest? Find(int id) => _all.Peek().FirstOrDefault(r => r.Id == id);

    /// <summary>Where the latest swap of an event stands (reactive).</summary>
    public MyRequestState SwapState(int eventId)
    {
        _ = _revision.Value;
        return _all.Value.LastOrDefault(r => r.Kind == SchedulerRequestKind.Swap && r.EventId == eventId)?.State ?? MyRequestState.None;
    }

    /// <summary>A person's time off and its answers, as My schedule draws it (reactive).</summary>
    public IReadOnlyList<MyTimeOff> TimeOffOf(int resourceId)
    {
        _ = _revision.Value;
        return _all.Value
            .Where(r => r.Kind == SchedulerRequestKind.TimeOff && r.ResourceId == resourceId)
            .Select(r => new MyTimeOff(r.Start, r.End, r.State, r.Note))
            .ToList();
    }

    /// <summary>The note on an event ("" when none; reactive).</summary>
    public string NoteOf(int eventId)
    {
        _ = _revision.Value;
        return _notes.TryGetValue(eventId, out var n) ? n : "";
    }

    /// <summary>Saves (or with "" removes) the note on an event.</summary>
    public void SetNote(int eventId, string text)
    {
        text = text.Trim();
        if (text.Length == 0)
        {
            _notes.Remove(eventId);
        }
        else
        {
            _notes[eventId] = text;
        }

        Changed();
        NoteSaved?.Invoke(eventId, text);
    }

    private SchedulerRequest Add(SchedulerRequest r)
    {
        _all.Value = [.. _all.Peek(), r];
        Changed();
        Asked?.Invoke(r);
        return r;
    }

    private void Changed()
    {
        // The list itself is new on every change, so a reader of All sees an answer too.
        _all.Value = [.. _all.Peek()];
        _revision.Value = _revision.Peek() + 1;
    }
}
