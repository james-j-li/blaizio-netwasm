using System.Globalization;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;

namespace BlaizioNw.Scheduler;

/// <summary>
/// What <see cref="BzSchedulerEventEditor"/> edits, as signals, apart from the controls: the event's fields
/// as they were when the editor opened, then as the user changes them. <see cref="Apply"/> saves every
/// change in one undo step; until then the schedule is untouched (Cancel just drops the draft).
/// </summary>
internal sealed class SchedulerEventDraft
{
    private readonly TimelineModel _m;
    private readonly int _id;
    private readonly string[] _keys;
    private readonly IReadOnlyList<(string Name, WorkCalendar Calendar)> _calendars;
    private int _nextKey;

    // The four lock switches as the editor opened (what Save compares with).
    private readonly (bool Move, bool Resize, bool Row, bool Overlap) _locks;

    /// <summary>The calendar select's value for "its resource's calendar".</summary>
    public const string ResourceCalendar = "resource";

    /// <summary>The calendar select's value for a calendar of its own that is not one of the host's.</summary>
    public const string OwnCalendar = "own";

    public SchedulerEventDraft(TimelineModel m, int id, string[] resourceKeys, IReadOnlyList<(string Name, WorkCalendar Calendar)>? calendars, bool rules = false)
    {
        Rules = rules;
        _m = m;
        _id = id;
        _keys = resourceKeys;
        _calendars = calendars ?? [];
        var e = m.Schedule.Events[id];
        Name = new(e.Name);
        // A milestone opens with an hour ready for when the switch is turned off.
        Hours = new(e.IsMilestone ? 1 : Math.Round(e.Work.TotalHours, 2));
        Milestone = new(e.IsMilestone);
        Progress = new(SchedulerFormat.PercentStep(e.PercentDone));

        Rule = new(((int)e.Constraint).ToString(CultureInfo.InvariantCulture));
        RuleDate = new(e.ConstraintDate?.Date);
        RuleTime = new(e.ConstraintDate?.TimeOfDay);
        DeadlineDate = new(e.Deadline?.Date);
        DeadlineTime = new(e.Deadline?.TimeOfDay);
        Pinned = new(e.IsPinned);
        Calendar = new(CalendarValue(e.Calendar));
        Priority = new(e.Priority);
        BufferBefore = new(Math.Round(e.BufferBefore.TotalHours, 2));
        BufferAfter = new(Math.Round(e.BufferAfter.TotalHours, 2));
        var o = m.Options;
        var editable = e.Editable ?? o.Editable;
        CanMove = new(editable && (e.StartEditable ?? o.StartEditable));
        CanResize = new(editable && (e.DurationEditable ?? o.DurationEditable));
        CanChangeRow = new(editable && (e.ResourceEditable ?? o.ResourceEditable));
        MayOverlap = new(e.AllowOverlap ?? o.AllowOverlap);
        _locks = (CanMove.Peek(), CanResize.Peek(), CanChangeRow.Peek(), MayOverlap.Peek());
        OnlyFrom = new(e.ConstrainTo?.From?.Date);
        OnlyUntil = new(SchedulerFormat.UntilDay(e.ConstrainTo?.To));

        // The first row is the event's own resource (General's Resource): one signal for both.
        Resource = new(keys(e.ResourceId));
        var rows = new List<AssignmentRow>();
        foreach (var a in e.Assignments)
        {
            rows.Add(a.ResourceId == e.ResourceId
                ? new AssignmentRow(_nextKey++, Resource, new(SchedulerFormat.PercentOfUnits(a.Units)))
                : new AssignmentRow(_nextKey++, new(keys(a.ResourceId)), new(SchedulerFormat.PercentOfUnits(a.Units))));
        }

        // The primary first, whatever order the engine lists them in.
        rows.Sort((x, y) => (ReferenceEquals(y.Resource, Resource) ? 1 : 0) - (ReferenceEquals(x.Resource, Resource) ? 1 : 0));
        Assignments = new(rows);
        EffortDriven = new(e.EffortDriven);

        var preds = new List<LinkRow>();
        foreach (var d in m.Schedule.PredecessorsOf(id))
        {
            preds.Add(new LinkRow(_nextKey++, d.From, false, (int)d.Type, d.Lag));
        }

        var succs = new List<LinkRow>();
        foreach (var d in m.Schedule.SuccessorsOf(id))
        {
            succs.Add(new LinkRow(_nextKey++, d.To, false, (int)d.Type, d.Lag));
        }

        Predecessors = new(preds);
        Successors = new(succs);

        string keys(int resourceId) => resourceKeys[resourceId];
    }

    public int Id => _id;

    public ScheduledEvent Event => _m.Schedule.Events[_id];

    // ---- General ----------------------------------------------------------------------------------------

    public Signal<string> Name { get; }

    /// <summary>The event's own (first) resource, by its unique key; also the first assignment row's.</summary>
    public Signal<string?> Resource { get; }

    public Signal<double> Hours { get; }

    public Signal<bool> Milestone { get; }

    /// <summary>0 to 100 in steps of 5.</summary>
    public Signal<double> Progress { get; }

    // ---- Schedule ---------------------------------------------------------------------------------------

    /// <summary>The date rule, as the number of its ConstraintType ("0" to "7").</summary>
    public Signal<string?> Rule { get; }

    public Signal<DateTime?> RuleDate { get; }

    public Signal<TimeSpan?> RuleTime { get; }

    public Signal<DateTime?> DeadlineDate { get; }

    public Signal<TimeSpan?> DeadlineTime { get; }

    public Signal<bool> Pinned { get; }

    /// <summary><see cref="ResourceCalendar"/>, <see cref="OwnCalendar"/> or one of the host's calendars by name.</summary>
    public Signal<string?> Calendar { get; }

    public Signal<double> Priority { get; }

    public Signal<double> BufferBefore { get; }

    public Signal<double> BufferAfter { get; }

    // ---- Schedule, 0.7.0 (with BzSchedulerChrome.EditRules) ----------------------------------------------

    /// <summary>Whether the Schedule tab shows the Locks and "Only between" (<see cref="BzSchedulerChrome.EditRules"/>).</summary>
    public bool Rules { get; }

    /// <summary>May its start move (a drag, the arrow keys): StartEditable, with Editable.</summary>
    public Signal<bool> CanMove { get; }

    /// <summary>May its work change (the end edge): DurationEditable, with Editable.</summary>
    public Signal<bool> CanResize { get; }

    /// <summary>May it move to another row: ResourceEditable, with Editable.</summary>
    public Signal<bool> CanChangeRow { get; }

    /// <summary>May it be dropped over another event on its row: AllowOverlap.</summary>
    public Signal<bool> MayOverlap { get; }

    /// <summary>"Only between": the first day it may start on (null: no limit).</summary>
    public Signal<DateTime?> OnlyFrom { get; }

    /// <summary>"Only between": the last day it may end on, the whole day counting (null: no limit).</summary>
    public Signal<DateTime?> OnlyUntil { get; }

    // ---- Resources --------------------------------------------------------------------------------------

    public Signal<IReadOnlyList<AssignmentRow>> Assignments { get; }

    public Signal<bool> EffortDriven { get; }

    // ---- Links ------------------------------------------------------------------------------------------

    /// <summary>What this event waits for (each row's <see cref="LinkRow.Other"/> is the event it waits for).</summary>
    public Signal<IReadOnlyList<LinkRow>> Predecessors { get; }

    /// <summary>What waits for this event.</summary>
    public Signal<IReadOnlyList<LinkRow>> Successors { get; }

    /// <summary>The host's named calendars, for the select.</summary>
    public IReadOnlyList<(string Name, WorkCalendar Calendar)> Calendars => _calendars;

    public string[] ResourceKeys => _keys;

    public int RuleNumber => int.TryParse(Rule.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var r) ? r : 0;

    public DateTime? RuleAt => RuleDate.Value is { } d ? d.Date + (RuleTime.Value ?? TimeSpan.Zero) : null;

    public DateTime? DeadlineAt => DeadlineDate.Value is { } d ? d.Date + (DeadlineTime.Value ?? TimeSpan.FromHours(17)) : null;

    public TimeSpan Work => Milestone.Value ? TimeSpan.Zero : SchedulerFormat.WorkFromHours(Hours.Value);

    private string CalendarValue(WorkCalendar? calendar)
    {
        if (calendar is null)
        {
            return ResourceCalendar;
        }

        foreach (var (name, c) in _calendars)
        {
            if (ReferenceEquals(c, calendar))
            {
                return name;
            }
        }

        return OwnCalendar;
    }

    // ---- rows -------------------------------------------------------------------------------------------

    /// <summary>Another resource on the event: the first one not on it yet, full time.</summary>
    public void AddAssignment()
    {
        var used = new HashSet<string?>(Assignments.Peek().Select(r => r.Resource.Peek()));
        var free = _keys.FirstOrDefault(k => !used.Contains(k));
        if (free is null)
        {
            return;
        }

        Assignments.Value = [.. Assignments.Peek(), new AssignmentRow(_nextKey++, new(free), new(100))];
    }

    /// <summary>
    /// Takes a row away. The first row is the event's own resource: taking it away makes the next one the
    /// event's own (General's Resource follows), and the last one left cannot go.
    /// </summary>
    public void RemoveAssignment(AssignmentRow row)
    {
        var rows = Assignments.Peek().ToList();
        if (rows.Count < 2)
        {
            return;
        }

        if (ReferenceEquals(row, rows[0]))
        {
            var next = rows[1];
            Resource.Value = next.Resource.Peek();
            rows[0].Percent.Value = next.Percent.Peek();
            rows.RemoveAt(1);
        }
        else
        {
            rows.Remove(row);
        }

        Assignments.Value = rows;
    }

    public LinkRow NewLink(int other) => new(_nextKey++, other, true, 0, TimeSpan.Zero);

    // ---- errors -----------------------------------------------------------------------------------------

    public string? NameError() => SchedulerFormat.NameError(Name.Value);

    public string? WorkError() => Milestone.Value ? null : SchedulerFormat.WorkError(Hours.Value);

    public string? RuleError() => SchedulerFormat.RuleDateError(RuleNumber, RuleDate.Value);

    public string? PriorityError() => SchedulerFormat.PriorityError(Priority.Value);

    public string? BufferBeforeError() => SchedulerFormat.BufferError(BufferBefore.Value);

    public string? BufferAfterError() => SchedulerFormat.BufferError(BufferAfter.Value);

    public string? DuplicateError() => SchedulerFormat.DuplicateError(Assignments.Value.Select(r => r.Resource.Value).ToArray());

    public static string? UnitsError(AssignmentRow row) => SchedulerFormat.UnitsError(row.Percent.Value);

    /// <summary>A new link that would close a loop, in words; null when none would.</summary>
    public string? LoopError(LinkRow row, bool predecessor)
    {
        if (!row.IsNew)
        {
            return null;
        }

        var (from, to) = predecessor ? (row.Other, _id) : (_id, row.Other);
        var cycle = _m.Schedule.CycleIfLinked(from, to);
        if (cycle.Length == 0)
        {
            return null;
        }

        var names = string.Join(" → ", cycle.Select(c => _m.Schedule.Events[c].Name));
        return "This would close a loop: " + names + " → " + _m.Schedule.Events[from].Name + ".";
    }

    public string? GeneralError() => NameError() ?? WorkError();

    public string? OnlyBetweenError() => Rules ? SchedulerFormat.OnlyBetweenError(OnlyFrom.Value, OnlyUntil.Value) : null;

    public string? ScheduleError() => RuleError() ?? PriorityError() ?? BufferBeforeError() ?? BufferAfterError() ?? OnlyBetweenError();

    public string? ResourcesError()
    {
        foreach (var row in Assignments.Value)
        {
            if (UnitsError(row) is { } error)
            {
                return error;
            }
        }

        return DuplicateError();
    }

    public string? LinksError()
    {
        foreach (var row in Predecessors.Value)
        {
            if (LoopError(row, predecessor: true) is { } error)
            {
                return error;
            }
        }

        foreach (var row in Successors.Value)
        {
            if (LoopError(row, predecessor: false) is { } error)
            {
                return error;
            }
        }

        return null;
    }

    public bool Valid() => GeneralError() is null && ScheduleError() is null && ResourcesError() is null && LinksError() is null;

    /// <summary>
    /// A tab's mark: "error" while something on it must be fixed to save, "warn" while the event breaks a
    /// rule there (Schedule: its date rule is not met or it misses its deadline; Links: a pinned end
    /// breaks one of its links), else null.
    /// </summary>
    public string? Mark(string tab)
    {
        _ = _m.Revision.Value;
        var e = Event;
        return tab switch
        {
            "general" => GeneralError() is null ? null : "error",
            "schedule" => ScheduleError() is not null ? "error" : !e.IsRemoved && (e.ConstraintViolated || e.MissesDeadline) ? "warn" : null,
            "resources" => ResourcesError() is not null ? "error" : null,
            "links" => LinksError() is not null ? "error" : !e.IsRemoved && BrokenLinks() > 0 ? "warn" : null,
            _ => null,
        };
    }

    /// <summary>How many of the event's links a pinned end breaks.</summary>
    public int BrokenLinks()
    {
        var s = _m.Schedule;
        var n = 0;
        foreach (var d in s.PredecessorsOf(_id))
        {
            n += s.LinkSlip(d.From, d.To) > TimeSpan.Zero ? 1 : 0;
        }

        foreach (var d in s.SuccessorsOf(_id))
        {
            n += s.LinkSlip(d.From, d.To) > TimeSpan.Zero ? 1 : 0;
        }

        return n;
    }

    // ---- saving -----------------------------------------------------------------------------------------

    /// <summary>What the draft would change, for the host's <c>CanEdit</c> to be asked about before any of it is made.</summary>
    public (bool Moves, bool Resizes, bool Renames, bool Progresses, bool Links, bool Unlinks, int ResourceId, TimeSpan Work, string Name, double? Done) Changes()
    {
        var e = Event;
        var newName = Name.Peek().Trim();
        var resourceId = ResourceId(Resource.Peek()) ?? e.ResourceId;
        var work = Work;
        double? done = Milestone.Peek() ? null : Progress.Peek() / 100;
        var renames = newName != e.Name;
        var resizes = work != e.Work;
        var progresses = done is double p && Math.Abs(p - e.PercentDone) > 1e-9;
        var moves = resourceId != e.ResourceId || ScheduleChanges(e) || AssignmentChanges(e);
        var (links, unlinks) = LinkChanges();
        return (moves, resizes, renames, progresses, links, unlinks, resourceId, work, newName, done);
    }

    public int? ResourceId(string? key)
    {
        var i = key is null ? -1 : Array.IndexOf(_keys, key);
        return i < 0 ? null : i;
    }

    private bool ScheduleChanges(ScheduledEvent e)
    {
        var rule = RuleNumber;
        DateTime? date = SchedulerFormat.RuleHasDate(rule) ? RuleAt : null;
        return rule != (int)e.Constraint || date != (SchedulerFormat.RuleHasDate((int)e.Constraint) ? e.ConstraintDate : null)
            || DeadlineAt != e.Deadline
            || Pinned.Peek() != e.IsPinned
            || CalendarValue(e.Calendar) != Calendar.Peek()
            || (int)Math.Round(Priority.Peek()) != e.Priority
            || SchedulerFormat.BufferFromHours(BufferBefore.Peek()) != e.BufferBefore
            || SchedulerFormat.BufferFromHours(BufferAfter.Peek()) != e.BufferAfter;
    }

    private bool AssignmentChanges(ScheduledEvent e)
    {
        var rows = Assignments.Peek();
        if (rows.Count != e.AssignmentCount || EffortDriven.Peek() != e.EffortDriven)
        {
            return true;
        }

        foreach (var row in rows)
        {
            if (ResourceId(row.Resource.Peek()) is not int r || !e.IsAssignedTo(r) || Math.Abs(e.UnitsOn(r) - SchedulerFormat.UnitsFromPercent(row.Percent.Peek())) > 1e-9)
            {
                return true;
            }
        }

        return false;
    }

    private (bool Links, bool Unlinks) LinkChanges()
    {
        var s = _m.Schedule;
        var links = false;
        var unlinks = false;
        var preds = Predecessors.Peek();
        var succs = Successors.Peek();
        foreach (var d in s.PredecessorsOf(_id))
        {
            unlinks |= !preds.Any(r => !r.IsNew && r.Other == d.From);
        }

        foreach (var d in s.SuccessorsOf(_id))
        {
            unlinks |= !succs.Any(r => !r.IsNew && r.Other == d.To);
        }

        foreach (var r in preds)
        {
            links |= r.IsNew || Changed(r, s.DependencyOf(r.Other, _id));
        }

        foreach (var r in succs)
        {
            links |= r.IsNew || Changed(r, s.DependencyOf(_id, r.Other));
        }

        return (links, unlinks);
    }

    private static bool Changed(LinkRow r, Dependency? d) =>
        d is not { } dep || (int)dep.Type != r.TypeNumber || dep.Lag != SchedulerFormat.LagFromHours(r.Hours.Peek());

    /// <summary>
    /// Makes every change at once, ONE undo step ("Edit name"): the general fields through
    /// <see cref="TimelineModel.Edit"/>, then the resources, the rules, the calendar, priority and buffers,
    /// the pin and the links, each through the model (rescheduled and animated), then <paramref name="also"/> (the chrome
    /// parts' sections: a repeat rule) in the same step. Returns whether anything changed. The step is quiet
    /// (<c>History.Batch(label, quiet: true)</c>): the editor has shown its rules, so no conflict prompt follows it.
    /// </summary>
    public bool Apply(Action<int>? also = null)
    {
        var m = _m;
        var s = m.Schedule;
        var e = Event;
        var before = m.History.UndoCount;
        var c = Changes();
        var rows = Assignments.Peek();
        var wanted = new List<(int Resource, double Units)>();
        foreach (var row in rows)
        {
            if (ResourceId(row.Resource.Peek()) is int r)
            {
                wanted.Add((r, SchedulerFormat.UnitsFromPercent(row.Percent.Peek())));
            }
        }

        var primary = wanted.Count > 0 ? wanted[0].Resource : e.ResourceId;
        using var saving = SchedulerEditorSave.Begin();
        using (m.History.Batch("Edit " + e.Name, quiet: true))
        {
            // Resources that go, before the event's own moves (it may move onto one of them).
            foreach (var a in e.Assignments.ToArray())
            {
                if (a.ResourceId != e.ResourceId && (a.ResourceId == primary || !wanted.Any(w => w.Resource == a.ResourceId)))
                {
                    m.RemoveAssignment(_id, a.ResourceId);
                }
            }

            if (c.Renames || c.Resizes || c.Progresses || primary != e.ResourceId)
            {
                m.Edit(_id, name: c.Name, resourceId: primary, work: c.Work, percentDone: c.Done);
            }

            // The first row's units, then the others (added or changed).
            for (var i = 0; i < wanted.Count; i++)
            {
                var (r, units) = wanted[i];
                if (i > 0 && !e.IsAssignedTo(r))
                {
                    m.AddAssignment(_id, r, units);
                }
                else if (e.IsAssignedTo(r) && Math.Abs(e.UnitsOn(r) - units) > 1e-9)
                {
                    m.SetUnits(_id, r, units);
                }
            }

            if (EffortDriven.Peek() != e.EffortDriven)
            {
                m.SetEffortDriven(_id, EffortDriven.Peek());
            }

            var rule = (ConstraintType)RuleNumber;
            DateTime? date = SchedulerFormat.RuleHasDate(RuleNumber) ? RuleAt : null;
            if (rule != e.Constraint || date != e.ConstraintDate)
            {
                m.SetConstraint(_id, rule, date);
            }

            if (DeadlineAt != e.Deadline)
            {
                m.SetDeadline(_id, DeadlineAt);
            }

            if (CalendarValue(e.Calendar) != Calendar.Peek() && Calendar.Peek() != OwnCalendar)
            {
                m.SetCalendar(_id, Calendar.Peek() == ResourceCalendar ? null : _calendars.FirstOrDefault(x => x.Name == Calendar.Peek()).Calendar);
            }

            var priority = (int)Math.Round(Priority.Peek());
            if (priority != e.Priority)
            {
                m.SetPriority(_id, priority);
            }

            var bufferBefore = SchedulerFormat.BufferFromHours(BufferBefore.Peek());
            var bufferAfter = SchedulerFormat.BufferFromHours(BufferAfter.Peek());
            if (bufferBefore != e.BufferBefore || bufferAfter != e.BufferAfter)
            {
                m.SetBuffers(_id, bufferBefore, bufferAfter);
            }

            // Links: those taken away, then those changed, then the new ones.
            var preds = Predecessors.Peek();
            var succs = Successors.Peek();
            foreach (var d in s.PredecessorsOf(_id).ToArray())
            {
                if (!preds.Any(r => !r.IsNew && r.Other == d.From))
                {
                    m.Unlink(d.From, _id);
                }
            }

            foreach (var d in s.SuccessorsOf(_id).ToArray())
            {
                if (!succs.Any(r => !r.IsNew && r.Other == d.To))
                {
                    m.Unlink(_id, d.To);
                }
            }

            foreach (var r in preds)
            {
                Save(r, r.Other, _id);
            }

            foreach (var r in succs)
            {
                Save(r, _id, r.Other);
            }

            if (Rules)
            {
                SaveRules(e);
            }

            // Last: a pin holds the event where everything above put it.
            if (Pinned.Peek() && !e.IsPinned)
            {
                m.Pin(_id);
            }
            else if (!Pinned.Peek() && e.IsPinned)
            {
                m.Unpin(_id);
            }

            also?.Invoke(_id);
        }

        return m.History.UndoCount != before;

        void SaveRules(ScheduledEvent e)
        {
            var o = m.Options;
            var (mv, rs, rw, ov) = (CanMove.Peek(), CanResize.Peek(), CanChangeRow.Peek(), MayOverlap.Peek());
            var (mv0, rs0, rw0, ov0) = _locks;
            if (mv != mv0 || rs != rs0 || rw != rw0 || ov != ov0)
            {
                var three = mv != mv0 || rs != rs0 || rw != rw0;
                // A whole-event lock goes once any of the three is turned on; otherwise it stays as it was.
                var wasLocked = !(e.Editable ?? o.Editable);
                bool? editable = three && wasLocked && (mv || rs || rw) ? (o.Editable ? null : true) : e.Editable;
                m.SetEditFlags(_id, new EventEditFlags
                {
                    Editable = editable,
                    // Null where the switch says what the timeline's default says.
                    StartEditable = three ? (mv == o.StartEditable ? null : mv) : e.StartEditable,
                    DurationEditable = three ? (rs == o.DurationEditable ? null : rs) : e.DurationEditable,
                    ResourceEditable = three ? (rw == o.ResourceEditable ? null : rw) : e.ResourceEditable,
                    AllowOverlap = ov == ov0 ? e.AllowOverlap : (ov == o.AllowOverlap ? null : ov),
                });
            }

            var area = e.ConstrainTo;
            var from = OnlyFrom.Peek()?.Date;
            var to = SchedulerFormat.AreaEnd(OnlyUntil.Peek());
            if (from != area?.From || to != area?.To)
            {
                // Its resources and calendar, when it has them, stay as they were.
                m.SetConstrainTo(_id, from is null && to is null && area?.ResourceIds is null && area?.Calendar is null
                    ? null
                    : new EventArea { From = from, To = to, ResourceIds = area?.ResourceIds, Calendar = area?.Calendar });
            }
        }

        void Save(LinkRow r, int from, int to)
        {
            var type = (DependencyType)r.TypeNumber;
            var lag = SchedulerFormat.LagFromHours(r.Hours.Peek());
            if (r.IsNew)
            {
                if (s.LagOf(from, to) is null)
                {
                    m.Link(from, to, lag, type);
                }

                return;
            }

            if (s.DependencyOf(from, to) is not { } d)
            {
                return;
            }

            if (d.Type != type)
            {
                m.SetDependencyType(from, to, type);
            }

            if (d.Lag != lag)
            {
                m.SetLag(from, to, lag);
            }
        }
    }
}

/// <summary>One resource on the event in the editor: which (a unique key) and its units as a percentage.</summary>
internal sealed class AssignmentRow(int key, Signal<string?> resource, Signal<double> percent)
{
    public int Key { get; } = key;

    public Signal<string?> Resource { get; } = resource;

    public Signal<double> Percent { get; } = percent;

    /// <summary>The resources matching the row's search, for its combobox.</summary>
    public Signal<IReadOnlyList<string>> Found { get; } = new(Array.Empty<string>());
}

/// <summary>One link in the editor: the event at its other end, its type ("0" to "3") and its lag in hours (negative: a lead).</summary>
internal sealed class LinkRow
{
    public LinkRow(int key, int other, bool isNew, int type, TimeSpan lag)
    {
        Key = key;
        Other = other;
        IsNew = isNew;
        Type = new(type.ToString(CultureInfo.InvariantCulture));
        Hours = new(Math.Round(lag.TotalHours, 2));
    }

    public int Key { get; }

    public int Other { get; }

    /// <summary>Added in this editing: made on Save.</summary>
    public bool IsNew { get; }

    public Signal<string?> Type { get; }

    public Signal<double> Hours { get; }

    public int TypeNumber => int.TryParse(Type.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var t) ? t : 0;
}

/// <summary>
/// Whether the event editor's Save is running: the timeline checks a batch's edits for conflicts when the batch ends (0.7.0),
/// still inside Save, and the chrome does not ask about those (the editor has shown what its rules say already).
/// </summary>
internal static class SchedulerEditorSave
{
    // One per thread on a server (each render runs on its own), as a server renders many requests at once.
#if !NETWASM
    [ThreadStatic]
#endif
    private static int _depth;

    public static bool Running => _depth > 0;

    public static Scope Begin()
    {
        _depth++;
        return new Scope();
    }

    public readonly struct Scope : IDisposable
    {
        public void Dispose() => _depth--;
    }
}
