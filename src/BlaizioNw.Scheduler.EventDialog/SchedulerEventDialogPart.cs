using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Timeline;

namespace BlaizioNw.Scheduler;

/// <summary>Adds the full event editor to the scheduler chrome (BlaizioNw.Scheduler.EventDialog).</summary>
public static class SchedulerEventDialogChrome
{
    /// <summary>
    /// The full editor: opened from the quick editor's "More options", from the event menu ("Open in the full editor"), and by
    /// the host (<see cref="SchedulerEventDialogPart.Open"/>, <see cref="SchedulerEventDialogPart.OpenNew"/>, or
    /// <see cref="BzSchedulerEventDialog.Open"/>). Render the chrome's overlays once (<c>chrome.Overlays(timeline)</c>).
    /// </summary>
    /// <example><code>
    /// var store = new SchedulerEventStore();
    /// var dialog = chrome.UseEventDialog(new SchedulerEventDialogOptions { Store = store, Fields = [new EventField { Key = "budget", Label = "Budget", Kind = EventFieldKind.Number }] });
    /// dialog.Open(eventId);
    /// </code></example>
    public static SchedulerEventDialogPart UseEventDialog(this BzSchedulerChrome chrome, SchedulerEventDialogOptions? options = null) =>
        chrome.Use(new SchedulerEventDialogPart(options ?? new SchedulerEventDialogOptions()));
}

/// <summary>What the full editor is asked to show: an event, or a new one from defaults (a template among them).</summary>
public sealed record EventDialogRequest(int EventId, EventDefaults? Defaults);

/// <summary>
/// The full editor's part of the chrome: its options, the request on screen (<see cref="Request"/>), the templates saved on this
/// page, and the hooks it adds (the quick editor's "More options", the event menu's "Open in the full editor").
/// </summary>
public sealed class SchedulerEventDialogPart : SchedulerChromePart
{
    private readonly List<EventTemplate> _saved = new();
    private TimelineModel? _model;

    public SchedulerEventDialogPart(SchedulerEventDialogOptions options)
    {
        Settings = options;
        Current = this;
    }

    /// <summary>The last part made (what <see cref="BzSchedulerEventDialog.Open"/> opens in).</summary>
    internal static SchedulerEventDialogPart? Current { get; private set; }

    public SchedulerEventDialogOptions Settings { get; }

    /// <summary>The event (or new event) shown; null while closed.</summary>
    public Signal<EventDialogRequest?> Request { get; } = new(null);

    /// <summary>The timeline it edits (set by <c>chrome.Overlays</c>).</summary>
    public TimelineModel? Model => _model;

    /// <summary>Opens the full editor on an event.</summary>
    public void Open(int eventId)
    {
        Chrome.Menu.Value = null;
        Chrome.Editor.Value = null;
        Request.Value = new EventDialogRequest(eventId, null);
    }

    /// <summary>Opens the full editor on a new event (nothing is made until Save).</summary>
    public void OpenNew(EventDefaults? defaults = null)
    {
        Chrome.Menu.Value = null;
        Chrome.Editor.Value = null;
        Request.Value = new EventDialogRequest(-1, defaults ?? new EventDefaults());
    }

    /// <summary>The templates "New from template" offers: the host's, then those saved (by the host's hook and on this page).</summary>
    public IReadOnlyList<EventTemplate> Templates()
    {
        var all = new List<EventTemplate>(Settings.Templates);
        if (Settings.SavedTemplates?.Invoke() is { } saved)
        {
            all.AddRange(saved.Where(t => !all.Any(a => a.Name == t.Name)));
        }

        all.AddRange(_saved.Where(t => !all.Any(a => a.Name == t.Name)));
        return all;
    }

    internal void SaveTemplate(EventTemplate template)
    {
        _saved.RemoveAll(t => t.Name == template.Name);
        _saved.Add(template);
        Settings.OnSaveTemplate?.Invoke(template);
    }

    /// <inheritdoc />
    public override Node? Overlay(TimelineModel m)
    {
        _model = m;
        Settings.Store.Attach(m.History);
        return new BzSchedulerEventDialog { Part = this, Model = m }.Render();
    }

    /// <inheritdoc />
    public override Action<int>? FullEditor(TimelineModel m) => Open;

    /// <inheritdoc />
    public override IEnumerable<SchedulerMenuItem> EventMenuItems(TimelineModel m, ContextMenuArgs a, int eventId) =>
        [new SchedulerMenuItem("full-editor", m.T(ChromeText.OpenFullEditor), () => Open(eventId))];
}
