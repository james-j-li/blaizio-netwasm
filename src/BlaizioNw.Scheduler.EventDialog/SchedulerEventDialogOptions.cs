using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Timeline;

namespace BlaizioNw.Scheduler;

/// <summary>The full editor's sections, in the rail's order.</summary>
public enum EventDialogSection
{
    Details,
    Time,
    People,
    Rules,
    Links,
    Checklist,
    Notes,
    Activity,
    Fields,
}

/// <summary>What kind of value a custom field holds.</summary>
public enum EventFieldKind
{
    Text,
    Number,
    Select,
    Date,
    Switch,

    /// <summary>The host draws it (<see cref="EventField.Render"/>); the value is text.</summary>
    Custom,
}

/// <summary>
/// A custom field of the host's (<see cref="SchedulerEventDialogOptions.Fields"/>): shown in Details or in a section of its own
/// ("More fields"), checked before Save, kept in <see cref="SchedulerEventDetails.Fields"/> under <see cref="Key"/>.
/// </summary>
public sealed class EventField
{
    public required string Key { get; init; }

    /// <summary>Its label, in the host's language (the host knows its own fields' words).</summary>
    public required string Label { get; init; }

    public EventFieldKind Kind { get; init; } = EventFieldKind.Text;

    /// <summary>A line under the field.</summary>
    public string? Hint { get; init; }

    public bool Required { get; init; }

    /// <summary>A number's least and most; a text's most characters (<see cref="Max"/>).</summary>
    public double? Min { get; init; }

    public double? Max { get; init; }

    /// <summary>A select's options: (value, label).</summary>
    public IReadOnlyList<(string Value, string Label)>? Options { get; init; }

    /// <summary>Shown in Details (true) or in the "More fields" section (false, the default).</summary>
    public bool InDetails { get; init; }

    /// <summary>A check of the host's own after the built-in ones: the message, or null.</summary>
    public Func<string?, string?>? Validate { get; init; }

    /// <summary>For <see cref="EventFieldKind.Custom"/>: draws the field over its value (text); the label is drawn around it.</summary>
    public Func<Signal<string?>, Node>? Render { get; init; }

    /// <summary>The value a new event starts with.</summary>
    public string? Default { get; init; }
}

/// <summary>An event type the Details section offers (task, meeting, shift, milestone, and the host's own).</summary>
public sealed record EventTypeOption(string Key, string Label, int? Colour = null);

/// <summary>
/// A starting point for a new event: its name, type, work, people and details. The host's own
/// (<see cref="SchedulerEventDialogOptions.Templates"/>) and those saved with "Save as template"
/// (<see cref="SchedulerEventDialogOptions.OnSaveTemplate"/>, <see cref="SchedulerEventDialogOptions.SavedTemplates"/>).
/// </summary>
public sealed class EventTemplate
{
    public required string Name { get; init; }

    /// <summary>The new event's name (default: the template's).</summary>
    public string? EventName { get; init; }

    public TimeSpan Work { get; init; } = TimeSpan.FromHours(2);

    /// <summary>The people, by resource id, with their units (1 = full time).</summary>
    public IReadOnlyList<(int ResourceId, double Units)> People { get; init; } = [];

    public SchedulerEventDetails Details { get; init; } = new();

    /// <summary>The engine's priority (0 to 1000).</summary>
    public int Priority { get; init; } = 500;

    /// <summary>Saved by someone (true) rather than the host's own.</summary>
    public bool Saved { get; init; }
}

/// <summary>What a new event starts with (<see cref="SchedulerEventDialogPart.OpenNew"/>).</summary>
public sealed class EventDefaults
{
    public string Name { get; init; } = "";

    public DateTime? Start { get; init; }

    public TimeSpan Work { get; init; } = TimeSpan.FromHours(1);

    public int? ResourceId { get; init; }

    public EventTemplate? Template { get; init; }
}

/// <summary>A person the People section can add (<see cref="SchedulerEventDialogOptions.PeopleLookup"/>).</summary>
public sealed record EventPerson(int ResourceId, string Name, string? Detail = null, string? Avatar = null);

/// <summary>
/// The full editor's settings (<c>chrome.UseEventDialog(options)</c>): which sections show, the event types and custom fields,
/// the templates, how people are found, and the host's hooks for files, comments and who is editing.
/// </summary>
public sealed class SchedulerEventDialogOptions
{
    /// <summary>Where each event's details live (shared with the host: it reads colours, tags and the rest from it).</summary>
    public SchedulerEventStore Store { get; init; } = new();

    /// <summary>Sections the host leaves out (their data is kept as it is).</summary>
    public IReadOnlySet<EventDialogSection> Hidden { get; init; } = new HashSet<EventDialogSection>();

    /// <summary>The types offered (null: task, meeting, shift and milestone in the chrome's words).</summary>
    public IReadOnlyList<EventTypeOption>? Types { get; init; }

    /// <summary>The host's custom fields.</summary>
    public IReadOnlyList<EventField> Fields { get; init; } = [];

    /// <summary>The host's own templates for "New from template".</summary>
    public IReadOnlyList<EventTemplate> Templates { get; init; } = [];

    /// <summary>Templates saved earlier (the host's storage); read each time the list opens.</summary>
    public Func<IReadOnlyList<EventTemplate>>? SavedTemplates { get; init; }

    /// <summary>"Save as template" was chosen: keep it (they also stay in memory for this page).</summary>
    public Action<EventTemplate>? OnSaveTemplate { get; init; }

    /// <summary>People matching a search (null: the timeline's resources by name).</summary>
    public Func<string, IEnumerable<EventPerson>>? PeopleLookup { get; init; }

    /// <summary>A person's picture (an image URL) or null for initials.</summary>
    public Func<int, string?>? AvatarOf { get; init; }

    /// <summary>Who is editing, for comments and the activity (default: "You" in the chrome's words).</summary>
    public Func<string>? Who { get; init; }

    /// <summary>
    /// "Attach a file" was pressed: the host picks and stores the file and returns what to list (null: nothing attached).
    /// Without it, Attach adds a sample file in memory. If the task throws, the dialog shows the error as a toast and lists nothing.
    /// </summary>
    public Func<int, Task<SchedulerEventFile?>>? OnAttach { get; init; }

    /// <summary>A comment was posted (the host may store it elsewhere too).</summary>
    public Action<int, SchedulerEventComment>? OnComment { get; init; }

    /// <summary>The time zone control in Time, with its own label (pass <c>m => new BzSchedulerZonePicker { Model = m }.Render()</c> with BlaizioNw.Scheduler.Zones).</summary>
    public Func<TimelineModel, Node>? TimeZoneField { get; init; }

    /// <summary>The section shown first (Details).</summary>
    public EventDialogSection First { get; init; } = EventDialogSection.Details;
}
