using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Recurrence;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// "Which ones does this change?" for an edit of a repeating event (<see cref="SeriesSetOptions.OnRecurringEdit"/>): This one,
/// This and following, All of them, each with a line that says what it does, and Cancel, which takes the edit back (so do
/// Escape and a press outside). A dialog; a bottom sheet on a phone. <see cref="BzSchedulerRepeats"/> shows one; a host without
/// the rest of the chrome can use it alone.
/// </summary>
public sealed class BzSchedulerRecurringDialog : Component
{
    /// <summary>The timeline (its language and direction).</summary>
    public TimelineModel Model { get; set; } = null!;

    /// <summary>The question to show; set to null once answered.</summary>
    public Signal<RecurringEditArgs?> Args { get; set; } = null!;

    protected override Node Build()
    {
        var m = Model;
        var args = Args;
        var dialog = new Signal<bool>(false);
        var sheet = new Signal<bool>(false);
        var shown = new Signal<RecurringEditArgs?>(null);
        _ = new Effect(() =>
        {
            if (args.Value is { Answered: false } a)
            {
                shown.Value = a;
                var useSheet = SchedulerChromeKit.UseSheet();
                Timers.After(1, () =>
                {
                    sheet.Value = useSheet;
                    dialog.Value = !useSheet;
                });
            }
        });

        void Answer(RecurringEditChoice? choice)
        {
            if (shown.Peek() is { } a)
            {
                if (choice is { } c)
                {
                    a.Apply(c);
                }
                else
                {
                    a.Cancel();
                }
            }

            dialog.Value = false;
            sheet.Value = false;
            if (ReferenceEquals(args.Peek(), shown.Peek()))
            {
                args.Value = null;
            }

            SchedulerChromeKit.AfterKey(() => { });
        }

        void Dismissed(bool open)
        {
            if (!open && shown.Peek() is { Answered: false })
            {
                Answer(null);
            }
        }

        string TitleOf(RecurringEditArgs? a) => a?.Kind switch
        {
            RecurringEditKind.Move => m.T(ChromeText.RecurringMove),
            RecurringEditKind.Resize => m.T(ChromeText.RecurringResize),
            RecurringEditKind.Rename => m.T(ChromeText.RecurringRename),
            RecurringEditKind.Delete => m.T(ChromeText.RecurringDelete),
            _ => "",
        };

        Node Choice(RecurringEditArgs a, RecurringEditChoice choice, ChromeText label, string hint, bool first) => new BzButton
        {
            Variant = first ? ButtonVariant.Default : ButtonVariant.Outline,
            OnClick = () => Answer(choice),
            Attributes = [Class("bz-scheduler-recurring-choice"), Attr("data-scheduler", "recurring-" + choice.ToString().ToLowerInvariant())],
            ChildContent = new Slot(() => new Content[]
            {
                Span(Class("bz-scheduler-recurring-label"), Text(() => m.T(label))),
                Span(Class("bz-scheduler-recurring-hint"), hint),
            }),
        }.Render();

        Node Body(RecurringEditArgs a)
        {
            var day = m.Locale.LongDay(a.OccurrenceDate);
            var choices = new List<Node>();
            foreach (var c in a.Choices)
            {
                choices.Add(c switch
                {
                    RecurringEditChoice.ThisOne => Choice(a, c, ChromeText.ThisOne, m.F(ChromeText.ThisOneHint, day), choices.Count == 0),
                    RecurringEditChoice.ThisAndFollowing => Choice(a, c, ChromeText.ThisAndFollowing, m.F(ChromeText.ThisAndFollowingHint, day), choices.Count == 0),
                    _ => Choice(a, c, ChromeText.AllOfThem, m.F(ChromeText.AllHint, a.Series.Name), choices.Count == 0),
                });
            }

            return Div(
                Class("bz-scheduler-recurring"),
                Attr("data-scheduler", "recurring-body"),
                P(Class("bz-scheduler-hint bz-scheduler-recurring-question"), m.F(ChromeText.RecurringQuestion, a.Series.Name)),
                Div([Class("bz-scheduler-recurring-choices"), .. choices.Select(n => (Content)n)]),
                Div(
                    Class("bz-scheduler-editor-footer"),
                    Div(Class("bz-scheduler-spacer")),
                    new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.Sm,
                        OnClick = () => Answer(null),
                        Attributes = [Attr("data-scheduler", "recurring-cancel")],
                        ChildContent = new Slot(() => Text(() => m.T(ChromeText.Cancel))),
                    }));
        }

        Content Current() => Each(() => shown.Value is { } a ? new[] { a } : [], a => a, Body);

        return Div(
            Style("display:contents"),
            new BzDialog
            {
                Open = dialog,
                OnOpenChange = Dismissed,
                ChildContent = new Slot(() => new BzDialogContent
                {
                    CloseLabel = m.T(ChromeText.Close),
                    Attributes = [Class("bz-scheduler-recurring-dialog"), Attr("data-scheduler", "recurring-surface"), Attr("role", "alertdialog"), m.Dir(), m.Lang()],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDialogHeader
                        {
                            ChildContent = new Slot(() => new BzDialogTitle { ChildContent = new Slot(() => Text(() => TitleOf(shown.Value))) }),
                        },
                        Current(),
                    }),
                }),
            },
            new BzSchedulerSheet
            {
                Open = sheet,
                OnOpenChange = Dismissed,
                Model = m,
                Part = "recurring-surface",
                Attributes = [Class("bz-scheduler-recurring-sheet"), Attr("role", "alertdialog")],
                Title = new Slot(() => Text(() => TitleOf(shown.Value))),
                ChildContent = new Slot(() => Current()),
            });
    }
}
