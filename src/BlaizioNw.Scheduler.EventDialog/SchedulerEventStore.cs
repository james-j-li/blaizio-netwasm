using System;
using System.Collections.Generic;
using System.Linq;
using Scheduling;

// The unit tests compile this file on its own (no UI types in it), against the scheduler's engine.
#if BLAIZIONW_SCHEDULER_FORMAT_TESTS
namespace BlaizioNw.Tests.SchedulerChrome;
#else
namespace BlaizioNw.Scheduler;
#endif

/// <summary>A line of an event's checklist.</summary>
public sealed record SchedulerChecklistItem(string Text, bool Done);

/// <summary>A file attached to an event (the host keeps the file; the event keeps its name, size and where it is).</summary>
public sealed record SchedulerEventFile(string Name, long Size, string? Url = null, string? Kind = null);

/// <summary>A comment on an event.</summary>
public sealed record SchedulerEventComment(string Who, DateTime At, string Text);

/// <summary>A line of an event's activity: who changed what, when.</summary>
public sealed record SchedulerEventActivity(string Who, DateTime At, string What);

/// <summary>
/// What the full editor keeps about an event beside the engine's own fields (name, times, work, people, links, rules): its
/// type, colour, status, location, description, tags, checklist, files, comments, activity and the host's custom fields.
/// <see cref="Fields"/> holds every custom value by key, also those of fields the editor does not show: nothing a host stored
/// is lost by an edit.
/// </summary>
public sealed class SchedulerEventDetails
{
    /// <summary>Task, meeting, shift, milestone, or a host's own key.</summary>
    public string Type { get; set; } = "task";

    /// <summary>One of the timeline's eight colour steps (0 to 7), or null for the timeline's own choice.</summary>
    public int? Colour { get; set; }

    /// <summary>"todo", "doing", "done" or "blocked".</summary>
    public string Status { get; set; } = "todo";

    public string Location { get; set; } = "";

    /// <summary>Markdown.</summary>
    public string Description { get; set; } = "";

    public List<string> Tags { get; set; } = [];

    public List<SchedulerChecklistItem> Checklist { get; set; } = [];

    /// <summary>Whether ticking the checklist sets the percent done.</summary>
    public bool ChecklistDrivesProgress { get; set; }

    public List<SchedulerEventFile> Files { get; set; } = [];

    public List<SchedulerEventComment> Comments { get; set; } = [];

    public List<SchedulerEventActivity> Activity { get; set; } = [];

    /// <summary>Whether it is shown as all day (whole working days).</summary>
    public bool AllDay { get; set; }

    /// <summary>The custom fields' values by key, as text (numbers in the invariant culture, dates yyyy-MM-dd, "true"/"false").</summary>
    public Dictionary<string, string?> Fields { get; set; } = new(StringComparer.Ordinal);

    /// <summary>A deep copy.</summary>
    public SchedulerEventDetails Clone() => new()
    {
        Type = Type,
        Colour = Colour,
        Status = Status,
        Location = Location,
        Description = Description,
        Tags = [.. Tags],
        Checklist = [.. Checklist],
        ChecklistDrivesProgress = ChecklistDrivesProgress,
        Files = [.. Files],
        Comments = [.. Comments],
        Activity = [.. Activity],
        AllDay = AllDay,
        Fields = new Dictionary<string, string?>(Fields, StringComparer.Ordinal),
    };

    /// <summary>The names of what differs from <paramref name="other"/> (for the activity line).</summary>
    public IReadOnlyList<string> Differences(SchedulerEventDetails other)
    {
        var d = new List<string>();
        if (Type != other.Type) d.Add("type");
        if (Colour != other.Colour) d.Add("colour");
        if (Status != other.Status) d.Add("status");
        if (Location != other.Location) d.Add("location");
        if (Description != other.Description) d.Add("description");
        if (!Tags.SequenceEqual(other.Tags)) d.Add("tags");
        if (!Checklist.SequenceEqual(other.Checklist) || ChecklistDrivesProgress != other.ChecklistDrivesProgress) d.Add("checklist");
        if (!Files.SequenceEqual(other.Files)) d.Add("files");
        if (!Comments.SequenceEqual(other.Comments)) d.Add("comments");
        if (AllDay != other.AllDay) d.Add("all day");
        foreach (var k in Fields.Keys.Union(other.Fields.Keys).OrderBy(k => k, StringComparer.Ordinal))
        {
            if ((Fields.TryGetValue(k, out var a) ? a : null) != (other.Fields.TryGetValue(k, out var b) ? b : null))
            {
                d.Add(k);
            }
        }

        return d;
    }
}

/// <summary>
/// The full editor's details of each event, in step with the schedule's undo history: a save records its details with the
/// undo step it made, so Undo puts the details back with the times and people, and Redo applies them again. Keep one per
/// schedule (the dialog's options take it; the host reads it to draw colours, tags and the like).
/// </summary>
public sealed class SchedulerEventStore
{
    private readonly Dictionary<int, SchedulerEventDetails> _details = new();
    private readonly List<Entry> _entries = new();
    // The ids (EditHistory.Recorded) of the steps on the undo list then the redo list, in order, as far as this store has seen.
    private readonly List<long> _steps = new();
    private EditHistory? _history;
    private int _undo;

    private sealed class Entry(long step, int eventId, SchedulerEventDetails? before, SchedulerEventDetails after)
    {
        public long Step { get; } = step;

        public int EventId { get; } = eventId;

        public SchedulerEventDetails? Before { get; } = before;

        public SchedulerEventDetails After { get; } = after;

        public bool Applied { get; set; } = true;
    }

    /// <summary>Raised after details changed (a save, an undo or redo of one, a host's <see cref="Set"/>).</summary>
    public event Action? Changed;

    /// <summary>How many times the details changed (for a page that redraws on it).</summary>
    public int Version { get; private set; }

    /// <summary>Follows a schedule's history: an undo or redo of a save puts its details back or applies them again.</summary>
    public void Attach(EditHistory history)
    {
        if (ReferenceEquals(_history, history))
        {
            return;
        }

        _history = history ?? throw new ArgumentNullException(nameof(history));
        _undo = history.UndoCount;
        _steps.Clear();
        for (var i = 0; i < history.UndoCount + history.RedoCount; i++)
        {
            _steps.Add(-1);
        }

        history.StepRecorded += Recorded;
        history.Schedule.Changed += _ => Moved();
    }

    /// <summary>The details of an event (a copy; an event with none gets the defaults).</summary>
    public SchedulerEventDetails Get(int eventId) => _details.TryGetValue(eventId, out var d) ? d.Clone() : new SchedulerEventDetails();

    /// <summary>Whether an event has details of its own.</summary>
    public bool Has(int eventId) => _details.ContainsKey(eventId);

    /// <summary>The details as they are (not a copy): read only.</summary>
    public SchedulerEventDetails? Peek(int eventId) => _details.TryGetValue(eventId, out var d) ? d : null;

    /// <summary>Every tag in use, the most used first (the Tags field suggests them).</summary>
    public IReadOnlyList<string> AllTags() => _details.Values
        .SelectMany(d => d.Tags)
        .GroupBy(t => t, StringComparer.OrdinalIgnoreCase)
        .OrderByDescending(g => g.Count())
        .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
        .Select(g => g.First())
        .ToList();

    /// <summary>Sets an event's details outside the history (loading them).</summary>
    public void Set(int eventId, SchedulerEventDetails details)
    {
        _details[eventId] = details.Clone();
        Bump();
    }

    /// <summary>
    /// Sets an event's details as part of the undo step that was just recorded (a save's batch): Undo puts back
    /// <paramref name="before"/> (null: none), Redo <paramref name="after"/>.
    /// </summary>
    public void Commit(int eventId, SchedulerEventDetails? before, SchedulerEventDetails after)
    {
        _details[eventId] = after.Clone();
        if (_history is { } h && _steps.Count > 0 && h.UndoCount > 0)
        {
            _entries.Add(new Entry(_steps[Math.Min(_steps.Count, h.UndoCount) - 1], eventId, before?.Clone(), after.Clone()));
        }

        Bump();
    }

    private void Recorded()
    {
        var h = _history!;
        // The redo list is gone: keep the undo part as it was, then the new step.
        if (_steps.Count > _undo)
        {
            _steps.RemoveRange(_undo, _steps.Count - _undo);
        }

        _steps.Add(h.Recorded);
        while (_steps.Count > h.UndoCount)
        {
            _steps.RemoveAt(0);
        }

        _undo = h.UndoCount;
        _entries.RemoveAll(e => !e.Applied || !_steps.Contains(e.Step));
    }

    private void Moved()
    {
        var h = _history!;
        if (h.UndoCount == _undo || h.IsBatching)
        {
            return;
        }

        _undo = h.UndoCount;
        var changed = false;
        // Newest first going back, oldest first going forward: the details end as the history now stands.
        foreach (var e in _entries.OrderByDescending(x => x.Step))
        {
            var at = _steps.IndexOf(e.Step);
            var applied = at >= 0 && at < _undo;
            if (applied || !e.Applied)
            {
                continue;
            }

            e.Applied = false;
            Put(e.EventId, e.Before);
            changed = true;
        }

        foreach (var e in _entries.OrderBy(x => x.Step))
        {
            var at = _steps.IndexOf(e.Step);
            if (at >= 0 && at < _undo && !e.Applied)
            {
                e.Applied = true;
                Put(e.EventId, e.After);
                changed = true;
            }
        }

        if (changed)
        {
            Bump();
        }
    }

    private void Put(int eventId, SchedulerEventDetails? details)
    {
        if (details is null)
        {
            _details.Remove(eventId);
        }
        else
        {
            _details[eventId] = details.Clone();
        }
    }

    private void Bump()
    {
        Version++;
        Changed?.Invoke();
    }
}
