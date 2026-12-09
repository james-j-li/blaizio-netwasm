using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// Toasts for the timeline's larger edits, each with an Undo action: a delete (one event or several, and
/// a cut), Level, a paste and a removed link ("Deleted “Job 42 · Build”", "Levelled: 1,204 events
/// delayed", "Pasted 3 events", "Removed link"). A refused edit (the timeline's <c>CanEdit</c> said no,
/// or a link would loop) shows a destructive toast with the reason. Moves, resizes, renames, progress and
/// lags get none: the timeline's own status line says those.
/// </summary>
/// <remarks>
/// It follows the schedule (<see cref="Schedule.Changed"/>), the history (<see cref="EditHistory.NextUndo"/>)
/// and the timeline's <see cref="TimelineModel.LastAction"/>, so an edit from the keyboard, the menu,
/// the editor or code through the model gets its toast the same way. Undo only undoes that edit: once
/// something else was done or undone, it does nothing. Needs a toast host on the page
/// (<see cref="BzToastProvider"/>), sharing <see cref="Service"/>'s store.
/// </remarks>
public sealed class BzSchedulerToasts : Component
{
    public TimelineModel Model { get; set; } = null!;

    /// <summary>Where the toasts go: <see cref="ToastService.Shared"/> (what a <see cref="BzToastProvider"/> shows) by default.</summary>
    public IToastService? Service { get; set; }

    /// <summary>How long a toast stays.</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(6);

    /// <summary>Puts the focus back on the timeline after Undo was pressed (<see cref="BzSchedulerChrome.FocusTimeline"/>).</summary>
    public Action? ReturnFocus { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var toasts = Service ?? ToastService.Shared;
        var duration = Duration;
        var refocus = ReturnFocus ?? (() => { });
        var seen = m.Revision.Peek();
        ChangeSet? pending = null;
        var scheduled = false;

        // Raised inside the edit, before the timeline has said what it did: look a tick later, once.
        void OnChanged(ChangeSet change)
        {
            pending = change;
            if (scheduled)
            {
                return;
            }

            scheduled = true;
            Timers.After(1, () =>
            {
                scheduled = false;
                var change = pending;
                pending = null;
                // Only the timeline's own edits (which move its revision), not a host changing the schedule directly.
                var revision = m.Revision.Peek();
                if (change is null || revision == seen)
                {
                    return;
                }

                seen = revision;
                var label = m.History.NextUndo;
                if (SchedulerFormat.EditToast(label, m.LastAction.Peek(), change.EventsRemoved.Count, change.EventsUpdated.Count) is not { } text)
                {
                    return;
                }

                toasts.Show(text, new ToastOptions
                {
                    Duration = duration,
                    Action = new ToastAction(SchedulerChromeText.Get(m.Locale.Name, ChromeText.Undo), () =>
                    {
                        // That edit, and nothing else: once it is no longer the last one, Undo does nothing.
                        if (ReferenceEquals(m.History.NextUndo, label) && !m.ReadOnly.Peek())
                        {
                            m.Undo();
                        }

                        BzSchedulerMenu.AfterKey(refocus);
                    }),
                });
            });
        }

        m.Schedule.Changed += OnChanged;
        OnCleanup(() => m.Schedule.Changed -= OnChanged);

        // A refusal: the timeline (or this chrome's editors) said why in LastAction.
        _ = new Effect(() =>
        {
            var said = m.LastAction.Value;
            if (SchedulerFormat.IsRefusal(said))
            {
                Timers.After(1, () => toasts.Error(said, new ToastOptions { Duration = duration, RichColors = true }));
            }
        });

        return Span(Attr("hidden", ""), Attr("data-scheduler", "toasts"));
    }
}
