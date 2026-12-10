using System.Globalization;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;

namespace BlaizioNw.Scheduler;

/// <summary>A person on the event in the full editor: who, and their share of time in percent.</summary>
internal sealed class PersonRow(int key, int resourceId, double percent)
{
    public int Key { get; } = key;

    public int ResourceId { get; } = resourceId;

    public Signal<double> Percent { get; } = new(percent);
}

/// <summary>A link in the full editor: the other event, the type (0 to 3) and the lag in hours.</summary>
internal sealed class LinkEntry(int key, int other, bool isNew, int type, double lagHours)
{
    public int Key { get; } = key;

    public int Other { get; } = other;

    public bool IsNew { get; } = isNew;

    public Signal<string?> Type { get; } = new(type.ToString(CultureInfo.InvariantCulture));

    public Signal<double> Lag { get; } = new(lagHours);

    public int TypeNumber => int.TryParse(Type.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var t) ? t : 0;
}

/// <summary>A checklist line in the full editor.</summary>
internal sealed class CheckRow(int key, string text, bool done)
{
    public int Key { get; } = key;

    public Signal<string> Text { get; } = new(text);

    public Signal<bool> Done { get; } = new(done);
}

/// <summary>
/// Everything the full editor (<see cref="BzSchedulerEventDialog"/>) edits, as signals, read from an event (or from defaults for
/// a new one) and applied back in one undo step: the engine's own fields through the timeline's edits, the rest in the
/// <see cref="SchedulerEventStore"/>. The times stay consistent with the working calendar (<see cref="SchedulerEventTime"/>):
/// a change of one says what moved in <see cref="Explanation"/>.
/// </summary>
internal sealed class EventDialogDraft
{
    private readonly TimelineModel _m;
    private readonly SchedulerEventDialogOptions _o;
    private readonly SchedulerEventDetails _before;
    private int _next;
    private bool _syncing;

    // The schedule-time start and the working duration the displayed fields come from.
    private DateTime _start;
    private TimeSpan _duration;

    public EventDialogDraft(TimelineModel m, SchedulerEventDialogOptions o, int id, EventDefaults? defaults)
    {
        _m = m;
        _o = o;
        Id = id;
        var s = m.Schedule;
        var t = defaults?.Template;
        if (id >= 0)
        {
            var e = s.Events[id];
            _before = o.Store.Get(id);
            Name = new(e.Name);
            _start = e.Start;
            _duration = e.Duration;
            Priority = new(SchedulerEventRules.LevelOf(e.Priority));
            Percent = new(Math.Round(e.PercentDone * 100));
            EffortDriven = new(e.EffortDriven);
            People = new([.. e.Assignments.Select(a => new PersonRow(_next++, a.ResourceId, Math.Round(a.Units * 100)))]);
            Constraint = new(e.Constraint switch
            {
                ConstraintType.AsSoonAsPossible => "asap",
                ConstraintType.StartNoEarlierThan => "snet",
                ConstraintType.MustStartOn => "mso",
                _ => "other",
            });
            Deadline = new(e.Deadline is { } dl ? s.ToDisplay(dl).Date : null);
            Locked = new(e.Editable == false);
            CanMove = new(e.StartEditable != false);
            CanResize = new(e.DurationEditable != false);
            CanReassign = new(e.ResourceEditable != false);
            NoOverlap = new(e.AllowOverlap == false);
            KeepFrom = new(e.ConstrainTo?.From is { } f ? s.ToDisplay(f).Date : null);
            KeepUntil = new(SchedulerFormat.UntilDay(e.ConstrainTo?.To is { } u ? s.ToDisplay(u) : null));
            Manual = new(e.PinnedStart is not null);
            Predecessors = new([.. s.PredecessorsOf(id).Select(d => new LinkEntry(_next++, d.From, false, (int)d.Type, Math.Round(d.Lag.TotalHours * 4) / 4))]);
            Successors = new([.. s.SuccessorsOf(id).Select(d => new LinkEntry(_next++, d.To, false, (int)d.Type, Math.Round(d.Lag.TotalHours * 4) / 4))]);
        }
        else
        {
            _before = t?.Details.Clone() ?? new SchedulerEventDetails();
            _before.Activity = [];
            _before.Comments = [];
            Name = new(defaults?.Name is { Length: > 0 } n ? n : t?.EventName ?? t?.Name ?? "");
            var resource = defaults?.ResourceId ?? t?.People.FirstOrDefault().ResourceId ?? FirstResource(s);
            var start = defaults?.Start ?? s.FromDisplay(SchedulerFormat.QuarterHour(s.ToDisplay(EventDialogSections.Now(m))));
            var units = t?.People.Count > 0 ? t.People.Sum(p => p.Units) : 1;
            _start = CalendarFor(resource).NextWorkingInstant(start);
            _duration = t is not null ? t.Work : defaults?.Work ?? TimeSpan.FromHours(1);
            Priority = new(SchedulerEventRules.LevelOf(t?.Priority ?? 500));
            Percent = new(0);
            EffortDriven = new(false);
            People = new(t?.People.Count > 0
                ? [.. t.People.Select(p => new PersonRow(_next++, p.ResourceId, Math.Round(p.Units * 100)))]
                : [new PersonRow(_next++, resource, 100)]);
            _ = units;
            Constraint = new("snet");
            Deadline = new(null);
            Locked = new(false);
            CanMove = new(true);
            CanResize = new(true);
            CanReassign = new(true);
            NoOverlap = new(false);
            KeepFrom = new(null);
            KeepUntil = new(null);
            Manual = new(false);
            Predecessors = new(Array.Empty<LinkEntry>());
            Successors = new(Array.Empty<LinkEntry>());
            foreach (var f in o.Fields)
            {
                if (f.Default is not null && !_before.Fields.ContainsKey(f.Key))
                {
                    _before.Fields[f.Key] = f.Default;
                }
            }
        }

        var d = _before;
        Type = new(d.Type);
        Colour = new(d.Colour is int c ? c.ToString(CultureInfo.InvariantCulture) : "auto");
        Status = new(d.Status);
        Location = new(d.Location);
        Description = new(d.Description);
        Tags = new(d.Tags.ToArray());
        Checklist = new([.. d.Checklist.Select(i => new CheckRow(_next++, i.Text, i.Done))]);
        ChecklistDrives = new(d.ChecklistDrivesProgress);
        Files = new(d.Files.ToArray());
        Comments = new(d.Comments.ToArray());
        AllDay = new(d.AllDay);
        FieldValues = o.Fields.ToDictionary(f => f.Key, f => new Signal<string?>(d.Fields.TryGetValue(f.Key, out var v) ? v : null), StringComparer.Ordinal);

        StartDate = new(null);
        StartTime = new(null);
        EndDate = new(null);
        EndTime = new(null);
        Hours = new(0);
        Effort = new(0);
        Shown();
        Snapshot = Fingerprint();
    }

    public int Id { get; }

    public bool IsNew => Id < 0;

    public TimelineModel Model => _m;

    // ---- Details ----
    public Signal<string> Name { get; }

    public Signal<string?> Type { get; }

    public Signal<string?> Colour { get; }

    public Signal<string?> Status { get; }

    public Signal<double> Percent { get; }

    public Signal<string?> Priority { get; }

    public Signal<string> Location { get; }

    public Signal<string> Description { get; }

    public Signal<IReadOnlyList<string>> Tags { get; }

    // ---- Time ----
    public Signal<DateTime?> StartDate { get; }

    public Signal<TimeSpan?> StartTime { get; }

    public Signal<DateTime?> EndDate { get; }

    public Signal<TimeSpan?> EndTime { get; }

    /// <summary>The duration in working hours.</summary>
    public Signal<double> Hours { get; }

    /// <summary>The effort in person-hours.</summary>
    public Signal<double> Effort { get; }

    public Signal<bool> AllDay { get; }

    public Signal<string?> Constraint { get; }

    public Signal<DateTime?> Deadline { get; }

    /// <summary>What the last change of a time moved, in the chrome's words (or null).</summary>
    public Signal<string?> Explanation { get; } = new(null);

    // ---- People ----
    public Signal<IReadOnlyList<PersonRow>> People { get; }

    public Signal<bool> EffortDriven { get; }

    // ---- Rules ----
    public Signal<bool> Locked { get; }

    public Signal<bool> CanMove { get; }

    public Signal<bool> CanResize { get; }

    public Signal<bool> CanReassign { get; }

    public Signal<bool> NoOverlap { get; }

    public Signal<DateTime?> KeepFrom { get; }

    public Signal<DateTime?> KeepUntil { get; }

    public Signal<bool> Manual { get; }

    // ---- Links ----
    public Signal<IReadOnlyList<LinkEntry>> Predecessors { get; }

    public Signal<IReadOnlyList<LinkEntry>> Successors { get; }

    // ---- Checklist, notes ----
    public Signal<IReadOnlyList<CheckRow>> Checklist { get; }

    public Signal<bool> ChecklistDrives { get; }

    public Signal<IReadOnlyList<SchedulerEventFile>> Files { get; }

    public Signal<IReadOnlyList<SchedulerEventComment>> Comments { get; }

    public IReadOnlyDictionary<string, Signal<string?>> FieldValues { get; }

    /// <summary>The details as they were when the editor opened (the store's, for an event).</summary>
    public SchedulerEventDetails Before => _before;

    /// <summary>What the editor held when it opened: <see cref="Dirty"/> compares with it.</summary>
    public string Snapshot { get; private set; }

    public int NextKey() => _next++;

    private static int FirstResource(Schedule s)
    {
        foreach (var r in s.Resources)
        {
            if (!r.IsRemoved)
            {
                return r.Id;
            }
        }

        return 0;
    }

    // ---- the times -------------------------------------------------------------------------------------------------

    public int PrimaryResource => People.Peek().Count > 0 ? People.Peek()[0].ResourceId : Id >= 0 ? _m.Schedule.Events[Id].ResourceId : FirstResource(_m.Schedule);

    /// <summary>The working calendar the times are counted on: the event's own, else its first person's, else the schedule's.</summary>
    public WorkCalendar Calendar => Id >= 0 && _m.Schedule.Events[Id].Calendar is { } own ? own : CalendarFor(PrimaryResource);

    private WorkCalendar CalendarFor(int resourceId)
    {
        var s = _m.Schedule;
        return resourceId >= 0 && resourceId < s.Resources.Count && s.Resources[resourceId].Calendar is { } c ? c : s.Calendar;
    }

    public double TotalUnits => Math.Max(0.01, People.Peek().Sum(p => Math.Max(0, p.Percent.Peek())) / 100);

    public bool IsMilestone => Type.Peek() == "milestone";

    public DateTime StartAt => _start;

    public TimeSpan DurationValue => _duration;

    public DateTime EndAt => SchedulerEventTime.EndOf(Calendar, _start, IsMilestone ? TimeSpan.Zero : _duration);

    /// <summary>The engine's work for what is shown.</summary>
    public TimeSpan Work => IsMilestone ? TimeSpan.Zero : SchedulerEventTime.WorkOf(_duration, TotalUnits, EffortDriven.Peek());

    // The displayed fields from _start and _duration.
    private void Shown()
    {
        _syncing = true;
        try
        {
            var s = _m.Schedule;
            var start = s.ToDisplay(_start);
            var end = s.ToDisplay(EndAt);
            StartDate.Value = start.Date;
            StartTime.Value = start.TimeOfDay;
            EndDate.Value = end.Date;
            EndTime.Value = end.TimeOfDay;
            Hours.Value = IsMilestone ? 0 : Math.Round(_duration.TotalHours, 2);
            Effort.Value = IsMilestone ? 0 : SchedulerEventTime.EffortHours(_duration, TotalUnits);
        }
        finally
        {
            _syncing = false;
        }
    }

    private void Explain(DateTime asked)
    {
        var cal = Calendar;
        var s = _m.Schedule;
        var l = _m.Locale;
        string When(DateTime t) => l.Days[(int)s.ToDisplay(t).DayOfWeek] + " " + EventDialogSections.Clock(_m, s.ToDisplay(t));
        if (_start > asked.AddMinutes(1))
        {
            Explanation.Value = _m.F(ChromeText.StartsLater, When(_start), When(asked));
            return;
        }

        var end = EndAt;
        var x = SchedulerEventTime.Explain(cal, _start, end);
        Explanation.Value = x.Reason switch
        {
            EndReason.DayOff => _m.F(ChromeText.EndsDayOff, When(end), EventDialogSections.Day(_m, x.Day)),
            EndReason.PartOff => _m.F(ChromeText.EndsPartOff, When(end), _m.F(x.Afternoon ? ChromeText.PartAfternoon : ChromeText.PartMorning, l.Days[(int)x.Day.DayOfWeek])),
            EndReason.Overnight => _m.F(ChromeText.EndsOvernight, When(end), new DateTime(1, 1, 1).Add(x.Stop).ToString("HH:mm", CultureInfo.InvariantCulture)),
            _ => null,
        };
    }

    /// <summary>The start was changed: the duration stays, the end moves.</summary>
    public void StartChanged()
    {
        if (_syncing || StartDate.Peek() is not { } d)
        {
            return;
        }

        var asked = _m.Schedule.FromDisplay(d.Date + (AllDay.Peek() ? TimeSpan.Zero : StartTime.Peek() ?? TimeSpan.FromHours(9)));
        _start = Calendar.NextWorkingInstant(asked);
        if (Constraint.Peek() == "asap")
        {
            // A start of one's own choosing is a "not earlier than".
            Constraint.Value = "snet";
        }

        Shown();
        Explain(asked);
    }

    /// <summary>The end was changed: the duration is the working time up to it.</summary>
    public void EndChanged()
    {
        if (_syncing || EndDate.Peek() is not { } d)
        {
            return;
        }

        var cal = Calendar;
        var end = _m.Schedule.FromDisplay(d.Date + (AllDay.Peek() ? TimeSpan.FromDays(1) : EndTime.Peek() ?? TimeSpan.FromHours(17)));
        var dur = SchedulerEventTime.DurationOf(cal, _start, end);
        if (dur <= TimeSpan.Zero)
        {
            // Not after the start: shown as it was asked, Save waits (EndError).
            _endError = true;
            Explanation.Value = null;
            return;
        }

        _endError = false;
        _duration = TimeSpan.FromMinutes(Math.Max(15, Math.Round(dur.TotalMinutes / 15) * 15));
        var shownEnd = _m.Schedule.ToDisplay(EndAt);
        Shown();
        // The end typed may be outside working time: it is where the work there is done.
        Explanation.Value = shownEnd != _m.Schedule.ToDisplay(end) ? _m.F(ChromeText.EndsOvernight, _m.Locale.Days[(int)shownEnd.DayOfWeek] + " " + shownEnd.ToString("HH:mm", CultureInfo.InvariantCulture), new DateTime(1, 1, 1).Add(cal.HoursOf(shownEnd.Date).LastOrDefault()?.End ?? TimeSpan.FromHours(17)).ToString("HH:mm", CultureInfo.InvariantCulture)) : null;
    }

    private bool _endError;

    /// <summary>The duration was changed: the end moves, the effort follows.</summary>
    public void HoursChanged()
    {
        if (_syncing)
        {
            return;
        }

        _duration = TimeSpan.FromMinutes(Math.Max(0, Math.Round(Hours.Peek() * 60)));
        _endError = false;
        Shown();
        Explain(_start);
    }

    /// <summary>The effort was changed: the duration is the effort over the people's units; the end moves.</summary>
    public void EffortChanged()
    {
        if (_syncing)
        {
            return;
        }

        _duration = SchedulerEventTime.DurationOfEffort(Effort.Peek(), TotalUnits);
        _endError = false;
        Shown();
        Explain(_start);
    }

    /// <summary>
    /// People or their units changed: effort-driven, the effort stays and the duration follows; otherwise the duration stays
    /// and the effort follows.
    /// </summary>
    public void UnitsChanged()
    {
        if (EffortDriven.Peek())
        {
            _duration = SchedulerEventTime.DurationOfEffort(Effort.Peek(), TotalUnits);
            Shown();
            Explain(_start);
        }
        else
        {
            Shown();
        }
    }

    /// <summary>All day was switched: whole working days from the start's first working instant.</summary>
    public void AllDayChanged()
    {
        var cal = Calendar;
        if (AllDay.Peek())
        {
            var day = _m.Schedule.ToDisplay(_start).Date;
            _start = cal.NextWorkingInstant(_m.Schedule.FromDisplay(day));
            var perDay = cal.WorkPerDay;
            var days = Math.Max(1, Math.Ceiling(_duration.TotalMinutes / Math.Max(1, perDay.TotalMinutes)));
            _duration = TimeSpan.FromMinutes(perDay.TotalMinutes * days);
        }

        Shown();
        Explain(_start);
    }

    /// <summary>The type changed: a milestone has no duration.</summary>
    public void TypeChanged(int? colour)
    {
        if (colour is int c && Colour.Peek() == "auto")
        {
            Colour.Value = c.ToString(CultureInfo.InvariantCulture);
        }

        if (!IsMilestone && _duration <= TimeSpan.Zero)
        {
            _duration = TimeSpan.FromHours(1);
        }

        Shown();
    }

    /// <summary>A free time was chosen: the event starts there (not earlier than it).</summary>
    public void UseStart(DateTime start)
    {
        _start = start;
        Constraint.Value = "snet";
        Manual.Value = false;
        Shown();
        Explain(start);
    }

    /// <summary>The checklist changed: with "Ticking sets percent done", the percent follows it.</summary>
    public void ChecklistChanged()
    {
        if (ChecklistDrives.Peek() && SchedulerEventRules.ChecklistPercent(Checklist.Peek().Select(r => r.Done.Peek()).ToArray()) is double p)
        {
            Percent.Value = p;
        }
    }

    // ---- checks ----------------------------------------------------------------------------------------------------

    public string? NameError() => string.IsNullOrWhiteSpace(Name.Value) ? _m.T(ChromeText.NameRequired) : null;

    public string? EndError()
    {
        _ = EndDate.Value;
        _ = EndTime.Value;
        _ = Hours.Value;
        return _endError && !IsMilestone ? _m.T(ChromeText.EndBeforeStart) : null;
    }

    public string? PercentError() => Percent.Value is < 0 or > 100 || double.IsNaN(Percent.Value) ? _m.T(ChromeText.PercentRange) : null;

    public string? KeepError() => SchedulerFormat.OnlyBetweenError(KeepFrom.Value, KeepUntil.Value) is { } e ? _m.T(ChromeText.ToAfterFrom) : null;

    public string? UnitsError(PersonRow row) => row.Percent.Value is < 1 or > 1000 || double.IsNaN(row.Percent.Value) ? _m.F(ChromeText.FieldMin, "1") : null;

    public string? PeopleError() => People.Value.Select(UnitsError).FirstOrDefault(e => e is not null);

    /// <summary>A link that would close a loop.</summary>
    public string? LinkError(LinkEntry row, bool predecessor)
    {
        if (Id < 0)
        {
            return null;
        }

        var s = _m.Schedule;
        var (from, to) = predecessor ? (row.Other, Id) : (Id, row.Other);
        if (!row.IsNew)
        {
            return null;
        }

        return SchedulerEventRules.MakesCycle(from, to, at => s.SuccessorsOf(at).Select(d => d.To)
            .Concat(at == Id ? Successors.Peek().Where(r => r.IsNew).Select(r => r.Other) : [])
            .Concat(Predecessors.Peek().Where(r => r.IsNew && r.Other == at && !ReferenceEquals(r, row)).Select(_ => Id)))
            ? _m.T(ChromeText.LinkCycle)
            : null;
    }

    public string? LinksError() =>
        Predecessors.Value.Select(r => LinkError(r, true)).Concat(Successors.Value.Select(r => LinkError(r, false))).FirstOrDefault(e => e is not null);

    public string? FieldError(EventField f)
    {
        var v = FieldValues[f.Key].Value;
        var kind = f.Kind switch
        {
            EventFieldKind.Number => "number",
            EventFieldKind.Select => "select",
            EventFieldKind.Date => "date",
            EventFieldKind.Switch => "switch",
            _ => "text",
        };
        if (SchedulerEventRules.FieldError(kind, v, f.Required, f.Min, f.Max, f.Options?.Select(o => o.Value).ToArray()) is { } key)
        {
            var colon = key.IndexOf(':');
            var word = Enum.Parse<ChromeText>(colon < 0 ? key : key[..colon]);
            return colon < 0 ? _m.T(word) : _m.F(word, key[(colon + 1)..]);
        }

        return f.Validate?.Invoke(v);
    }

    /// <summary>Every problem, with the section it is in and the field to focus: the summary's list.</summary>
    public IReadOnlyList<(EventDialogSection Section, string Field, string Text)> Errors()
    {
        var list = new List<(EventDialogSection, string, string)>();
        void Add(EventDialogSection s, string field, string? e)
        {
            if (e is not null)
            {
                list.Add((s, field, e));
            }
        }

        Add(EventDialogSection.Details, "name", NameError());
        Add(EventDialogSection.Details, "percent", PercentError());
        Add(EventDialogSection.Time, "end", EndError());
        Add(EventDialogSection.People, "people", PeopleError());
        Add(EventDialogSection.Rules, "keep", KeepError());
        Add(EventDialogSection.Links, "links", LinksError());
        foreach (var f in _o.Fields)
        {
            Add(f.InDetails ? EventDialogSection.Details : EventDialogSection.Fields, "field-" + f.Key, FieldError(f));
        }

        return list;
    }

    // ---- what changed ----------------------------------------------------------------------------------------------

    /// <summary>The details as edited (custom values of fields not shown are kept as they were).</summary>
    public SchedulerEventDetails Details()
    {
        var d = _before.Clone();
        d.Type = Type.Peek() ?? "task";
        d.Colour = int.TryParse(Colour.Peek(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var c) ? c : null;
        d.Status = Status.Peek() ?? "todo";
        d.Location = Location.Peek().Trim();
        d.Description = Description.Peek();
        d.Tags = [.. Tags.Peek()];
        d.Checklist = [.. Checklist.Peek().Where(r => r.Text.Peek().Trim().Length > 0).Select(r => new SchedulerChecklistItem(r.Text.Peek().Trim(), r.Done.Peek()))];
        d.ChecklistDrivesProgress = ChecklistDrives.Peek();
        d.Files = [.. Files.Peek()];
        d.Comments = [.. Comments.Peek()];
        d.AllDay = AllDay.Peek();
        foreach (var (key, value) in FieldValues)
        {
            d.Fields[key] = value.Peek();
        }

        return d;
    }

    /// <summary>A text of everything edited, to tell whether anything changed since it opened.</summary>
    public string Fingerprint()
    {
        var d = Details();
        var parts = new List<string>
        {
            Name.Peek(), _start.Ticks.ToString(CultureInfo.InvariantCulture), _duration.Ticks.ToString(CultureInfo.InvariantCulture),
            Percent.Peek().ToString(CultureInfo.InvariantCulture), Priority.Peek() ?? "", Constraint.Peek() ?? "", Deadline.Peek()?.Ticks.ToString(CultureInfo.InvariantCulture) ?? "",
            EffortDriven.Peek() ? "e" : "", Locked.Peek() ? "l" : "", CanMove.Peek() ? "m" : "", CanResize.Peek() ? "r" : "", CanReassign.Peek() ? "a" : "",
            NoOverlap.Peek() ? "o" : "", KeepFrom.Peek()?.Ticks.ToString(CultureInfo.InvariantCulture) ?? "", KeepUntil.Peek()?.Ticks.ToString(CultureInfo.InvariantCulture) ?? "",
            Manual.Peek() ? "p" : "",
            string.Join(",", People.Peek().Select(p => p.ResourceId.ToString(CultureInfo.InvariantCulture) + ":" + p.Percent.Peek().ToString(CultureInfo.InvariantCulture))),
            string.Join(",", Predecessors.Peek().Select(r => r.Other.ToString(CultureInfo.InvariantCulture) + ":" + r.TypeNumber.ToString(CultureInfo.InvariantCulture) + ":" + r.Lag.Peek().ToString(CultureInfo.InvariantCulture))),
            string.Join(",", Successors.Peek().Select(r => r.Other.ToString(CultureInfo.InvariantCulture) + ":" + r.TypeNumber.ToString(CultureInfo.InvariantCulture) + ":" + r.Lag.Peek().ToString(CultureInfo.InvariantCulture))),
            d.Differences(new SchedulerEventDetails()).Count.ToString(CultureInfo.InvariantCulture),
            string.Join("|", _before.Differences(d)),
        };
        return string.Join("\u0001", parts);
    }

    public bool Dirty() => Fingerprint() != Snapshot;

    // ---- Save ------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Applies everything in one undo step (the parts' sections, a repeat rule, in it too) and records the details with it. A
    /// new event is made first. Returns the event's id, or null when a rule refused it (the timeline says why).
    /// </summary>
    public int? Apply(IReadOnlyList<SchedulerEditorSection> sections, string who)
    {
        var m = _m;
        var s = m.Schedule;
        var after = Details();
        var name = Name.Peek().Trim();
        var people = People.Peek().Where(p => p.ResourceId >= 0 && p.ResourceId < s.Resources.Count).ToList();
        var primary = people.Count > 0 ? people[0].ResourceId : PrimaryResource;
        var work = Work;
        int id = Id;
        var changedSchedule = false;
        using (SchedulerEditorSave.Begin())
        using (m.History.Batch((IsNew ? "Add " : "Edit ") + name))
        {
            if (IsNew)
            {
                if (m.Create(primary, _start, work, name) is not int made)
                {
                    return null;
                }

                id = made;
                changedSchedule = true;
            }

            var e = s.Events[id];

            // People who go, before the event's own move (it may move onto one of them).
            foreach (var a in e.Assignments.ToArray())
            {
                if (a.ResourceId != e.ResourceId && (a.ResourceId == primary || !people.Any(p => p.ResourceId == a.ResourceId)))
                {
                    m.RemoveAssignment(id, a.ResourceId);
                    changedSchedule = true;
                }
            }

            var done = Math.Clamp(Percent.Peek(), 0, 100) / 100;
            if (e.Name != name || e.Work != work || Math.Abs(e.PercentDone - done) > 1e-9 || e.ResourceId != primary)
            {
                m.Edit(id, name: name, resourceId: primary, work: work, percentDone: done);
                changedSchedule = true;
            }

            for (var i = 0; i < people.Count; i++)
            {
                var units = Math.Round(people[i].Percent.Peek()) / 100;
                if (i > 0 && !e.IsAssignedTo(people[i].ResourceId))
                {
                    m.AddAssignment(id, people[i].ResourceId, units);
                    changedSchedule = true;
                }
                else if (e.IsAssignedTo(people[i].ResourceId) && Math.Abs(e.UnitsOn(people[i].ResourceId) - units) > 1e-9)
                {
                    m.SetUnits(id, people[i].ResourceId, units);
                    changedSchedule = true;
                }
            }

            if (EffortDriven.Peek() != e.EffortDriven)
            {
                m.SetEffortDriven(id, EffortDriven.Peek());
                changedSchedule = true;
            }

            // The start: the rule chosen, at the start shown.
            var (rule, date) = Constraint.Peek() switch
            {
                "asap" => (ConstraintType.AsSoonAsPossible, (DateTime?)null),
                "mso" => (ConstraintType.MustStartOn, (DateTime?)_start),
                "snet" => (ConstraintType.StartNoEarlierThan, (DateTime?)_start),
                _ => (e.Constraint, e.ConstraintDate),
            };
            if (rule != e.Constraint || date != e.ConstraintDate)
            {
                m.SetConstraint(id, rule, date);
                changedSchedule = true;
            }

            DateTime? deadline = Deadline.Peek() is { } dl ? s.FromDisplay(dl.Date.AddDays(1)) : null;
            if (deadline != e.Deadline)
            {
                m.SetDeadline(id, deadline);
                changedSchedule = true;
            }

            var priority = SchedulerEventRules.PriorityOf(Priority.Peek() ?? "normal");
            if (SchedulerEventRules.LevelOf(e.Priority) != (Priority.Peek() ?? "normal"))
            {
                m.SetPriority(id, priority);
                changedSchedule = true;
            }

            // Rules.
            var flags = new EventEditFlags
            {
                Editable = Locked.Peek() ? false : null,
                StartEditable = CanMove.Peek() ? null : false,
                DurationEditable = CanResize.Peek() ? null : false,
                ResourceEditable = CanReassign.Peek() ? null : false,
                AllowOverlap = NoOverlap.Peek() ? false : null,
            };
            if (flags.Editable != e.Editable || flags.StartEditable != e.StartEditable || flags.DurationEditable != e.DurationEditable
                || flags.ResourceEditable != e.ResourceEditable || flags.AllowOverlap != e.AllowOverlap)
            {
                m.SetEditFlags(id, flags);
                changedSchedule = true;
            }

            DateTime? from = KeepFrom.Peek() is { } kf ? s.FromDisplay(kf.Date) : null;
            DateTime? until = SchedulerFormat.AreaEnd(KeepUntil.Peek()) is { } ku ? s.FromDisplay(ku) : null;
            if (from != e.ConstrainTo?.From || until != e.ConstrainTo?.To)
            {
                m.SetConstrainTo(id, from is null && until is null ? null : new EventArea { From = from, To = until });
                changedSchedule = true;
            }

            if (Manual.Peek() != (e.PinnedStart is not null))
            {
                if (Manual.Peek())
                {
                    m.Pin(id, _start);
                }
                else
                {
                    m.Unpin(id);
                }

                changedSchedule = true;
            }

            // Links: those taken away, those changed, then the new ones.
            changedSchedule |= ApplyLinks(id);

            foreach (var x in sections)
            {
                if (x.Changed())
                {
                    x.Apply(id);
                    changedSchedule = true;
                }
            }

            // Nothing of the engine's changed but the details did: a step of its own all the same, so that Undo takes them back.
            if (!changedSchedule)
            {
                m.History.Rename(id, s.Events[id].Name);
            }
        }

        var diff = _before.Differences(after);
        if (IsNew)
        {
            after.Activity = [new SchedulerEventActivity(who, EventDialogSections.Now(m), m.F(ChromeText.ActivityCreated, who))];
        }
        else
        {
            var what = new List<string>(diff);
            var e = s.Events[id];
            if (Snapshot != Fingerprint() && what.Count == 0)
            {
                what.Add(m.T(ChromeText.SecTime).ToLowerInvariant());
            }

            if (what.Count > 0)
            {
                after.Activity = [.. _before.Activity, new SchedulerEventActivity(who, EventDialogSections.Now(m), m.F(ChromeText.ActivityChanged, who, string.Join(", ", what)))];
            }

            _ = e;
        }

        _o.Store.Commit(id, IsNew ? null : (_o.Store.Has(id) ? _o.Store.Peek(id)!.Clone() : null), after);
        return id;
    }

    private bool ApplyLinks(int id)
    {
        var m = _m;
        var s = m.Schedule;
        var changed = false;
        var preds = Predecessors.Peek();
        var succs = Successors.Peek();
        foreach (var d in s.PredecessorsOf(id).ToArray())
        {
            if (!preds.Any(r => !r.IsNew && r.Other == d.From))
            {
                m.Unlink(d.From, id);
                changed = true;
            }
        }

        foreach (var d in s.SuccessorsOf(id).ToArray())
        {
            if (!succs.Any(r => !r.IsNew && r.Other == d.To))
            {
                m.Unlink(id, d.To);
                changed = true;
            }
        }

        foreach (var (rows, pred) in new[] { (preds, true), (succs, false) })
        {
            foreach (var r in rows)
            {
                var (from, to) = pred ? (r.Other, id) : (id, r.Other);
                var lag = SchedulerFormat.LagFromHours(r.Lag.Peek());
                var type = (DependencyType)r.TypeNumber;
                var same = s.PredecessorsOf(to).Where(d => d.From == from).ToList();
                if (same.Count == 0)
                {
                    m.Link(from, to, lag, type);
                    changed = true;
                }
                else
                {
                    var existing = same[0];
                    if (existing.Lag != lag)
                    {
                        m.SetLag(from, to, lag);
                        changed = true;
                    }

                    if (existing.Type != type)
                    {
                        m.SetDependencyType(from, to, type);
                        changed = true;
                    }
                }
            }
        }

        return changed;
    }
}
