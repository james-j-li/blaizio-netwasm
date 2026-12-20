using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
#if NETWASM
using NetWasm.UI.Browser;
#endif
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// 0.7.0: a short "New event" form for a range drawn on empty space while the timeline's
/// <see cref="TimelineOptions.SelectMode"/> is <see cref="SelectMode.Report"/> (<see cref="BzSchedulerChrome.SelectMode"/>):
/// a name and a resource. Save makes the event over the drawn range; Cancel (or Escape, or a press outside) clears the range
/// (<see cref="TimelineModel.ClearSelectionRange"/>). Next to the range on a wide screen, a bottom sheet on a phone.
/// </summary>
public sealed class BzSchedulerQuickCreate : Component
{
    public TimelineModel Model { get; set; } = null!;

    /// <summary>The drawn range: set by the chrome's <c>OnSelect</c>, null once it is cleared (<c>OnUnselect</c>).</summary>
    public Signal<SelectArgs?> Args { get; set; } = null!;

    /// <summary>
    /// The view a part shows in the timeline's place, while it does (the calendar): the new event is brought into view
    /// there, and the form opens beside the range drawn in it.
    /// </summary>
    public Func<ISchedulerView?>? View { get; set; }

    /// <summary>Where the toast after Save goes ("Added “Name”", with Undo); null: none.</summary>
    public IToastService? Toasts { get; set; }

    /// <summary>Where the focus goes after (the timeline).</summary>
    public Action? ReturnFocus { get; set; }

    protected override Node Build()
    {
        var m = Model;
        var args = Args;
        var refocus = ReturnFocus ?? (() => { });
        var view = View ?? (() => null);
        var toasts = Toasts;
        var shown = new Signal<Shown?>(null);
        _ = new Effect(() =>
        {
            var a = args.Value;
            if (a is null)
            {
                shown.Peek()?.Close?.Invoke();
            }
            else if (!m.ReadOnly.Peek() && a.ResourceId >= 0 && a.ResourceId < m.Schedule.Resources.Count)
            {
                shown.Peek()?.Close?.Invoke();
                shown.Value = new Shown(a);
            }
        });

        return Div(
            Style("display:contents"),
            Each(
                () => shown.Value is { } h ? [h] : Array.Empty<Shown>(),
                h => h,
                h => Form(m, h, args, shown, refocus, view, toasts)));
    }

    private sealed class Shown(SelectArgs args)
    {
        public SelectArgs Args { get; } = args;

        public Action? Close { get; set; }
    }

    private static Node Form(TimelineModel m, Shown h, Signal<SelectArgs?> args, Signal<Shown?> shown, Action refocus, Func<ISchedulerView?> view, IToastService? toasts)
    {
        var a = h.Args;
        var shownIn = view();
        // Beside the range where it was drawn: the timeline gives its rectangle; another view says where it is.
        var (left, top, width, height) = shownIn is ISchedulerRangeAnchor anchor ? anchor.Anchor(a) : (a.Left, a.Top, a.Width, a.Height);
        var s = m.Schedule;
        var sheet = SchedulerSurface.UseSheet();
        var keys = SchedulerFormat.UniqueKeys(s.Resources.Select(r => r.Name).ToArray());
        var name = new Signal<string>(m.T(ChromeText.NewEvent));
        var resource = new Signal<string?>(keys[a.ResourceId]);
        var refused = new Signal<string?>(null);
        var open = new Signal<bool>(false);
        var closed = false;
        var nameId = UseId("bz-scheduler-quick-name");
        var resourceId = UseId("bz-scheduler-quick-resource");
        Timers.After(1, () => open.Value = ReferenceEquals(shown.Peek(), h) && !closed);

        // Closing: the form goes, and the range with it (the timeline's OnUnselect then lets go of the request).
        void Close(bool focus)
        {
            if (closed)
            {
                return;
            }

            closed = true;
            open.Value = false;
            if (ReferenceEquals(args.Peek(), a))
            {
                args.Value = null;
                m.ClearSelectionRange();
            }

            if (focus)
            {
                BzSchedulerMenu.AfterKey(refocus);
            }

            Timers.After(250, () =>
            {
                if (ReferenceEquals(shown.Peek(), h))
                {
                    shown.Value = null;
                }
            });
        }

        h.Close = () => Close(focus: false);

        string? NameError() => SchedulerFormat.NameError(name.Value);

        void Save()
        {
            if (NameError() is not null)
            {
                return;
            }

            var row = Array.IndexOf(keys, resource.Peek());
            row = row < 0 ? a.ResourceId : row;
            var work = a.End > a.Start ? a.End - a.Start : TimeSpan.FromHours(1);
            var text = name.Peek().Trim();
            // The user's own edit: asked as the timeline asks before one.
            if (m.Options.CanEdit is { } canEdit && !canEdit(new EditRequest(EditKind.Create, null, row, a.Start, work, text)))
            {
                refused.Value = "Not allowed: adding an event on " + s.Resources[row].Name + ".";
                return;
            }

            if (m.Create(row, a.Start, work, text) is int id)
            {
                // Drawn over time the calendar does not work (a holiday, a weekend), the event starts at the next working
                // time, maybe off screen: then it is brought into view there. Otherwise the view stays as it is.
                var on = view();
                var (from, to) = on?.VisibleTime ?? m.VisibleTime;
                if (s.Events[id].Start >= to || s.Events[id].End <= from)
                {
                    if (on is not null)
                    {
                        on.Reveal(id);
                    }
                    else
                    {
                        m.Reveal(id);
                    }
                }
                else
                {
                    m.Select(id.ToString(CultureInfo.InvariantCulture));
                }

                // What was added, with Undo: that edit and nothing else.
                if (toasts is not null)
                {
                    var label = m.History.NextUndo;
                    toasts.Show(m.F(ChromeText.AddedEvent, text), new ToastOptions
                    {
                        Duration = TimeSpan.FromSeconds(6),
                        Action = new ToastAction(m.T(ChromeText.Undo), () =>
                        {
                            if (ReferenceEquals(m.History.NextUndo, label) && !m.ReadOnly.Peek())
                            {
                                m.Undo();
                            }

                            BzSchedulerMenu.AfterKey(refocus);
                        }),
                    });
                }
            }

            Close(focus: true);
        }

        void Changed(bool isOpen)
        {
            if (!isOpen)
            {
                BzSchedulerMenu.Dismissed(m, () => Close(focus: true));
            }
        }

        Node Body() => Html.Form(
            Class("bz-scheduler-editor bz-scheduler-quick"),
            Attr("data-scheduler", "quick"),
            Attr("novalidate", ""),
            OnSubmit(_ => Save()),
            P(Class("bz-scheduler-hint"), Attr("data-scheduler", "quick-span"), SchedulerFormat.Span(a.Start, a.End)),
            new BzField
            {
                Error = new Prop<string?>(NameError),
                ChildContent = new Slot(() => new Content[]
                {
                    new BzFieldLabel { For = nameId, ChildContent = new Slot(() => Text(() => m.T(ChromeText.Name))) },
                    new BzFieldControl
                    {
                        ChildContent = new Slot<BzRenderProps>(p => new BzInputText
                        {
                            Value = name,
                            // Not in a sheet: there it would raise the keyboard over half of it.
                            AutoFocus = !sheet,
                            AutoSelect = !sheet,
                            Attributes = [Id(nameId), Attr("data-scheduler", "quick-name"), Attr("autocomplete", "off"), Splat(p.Attributes)],
                        }),
                    },
                    new BzFieldError(),
                }),
            },
            Div(
                Class("bz-scheduler-field"),
                new BzLabel { Attributes = [Id(resourceId)], ChildContent = new Slot(() => Text(() => m.T(ChromeText.Resource))) },
                new BzSelect
                {
                    Value = resource,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSelectTrigger
                        {
                            Size = SelectTriggerSize.Sm,
                            AriaLabelledBy = resourceId,
                            Attributes = [Class("bz-scheduler-select"), Attr("data-scheduler", "quick-resource")],
                            ChildContent = new Slot(() => new BzSelectValue()),
                        },
                        new BzSelectContent
                        {
                            ChildContent = new Slot(() => keys.Select(k => (Content)new BzSelectItem
                            {
                                Value = k,
                                ChildContent = new Slot(() => k),
                            }).ToArray()),
                        },
                    }),
                }),
            P(Class("bz-scheduler-refused"), Attr("role", "alert"), Attr("hidden", () => refused.Value is null ? "" : null), Text(() => refused.Value ?? "")),
            Div(
                Class("bz-scheduler-editor-footer"),
                Div(Class("bz-scheduler-spacer")),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => Close(focus: true),
                    Attributes = [Attr("data-scheduler", "quick-cancel")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.Cancel))),
                },
                new BzButton
                {
                    Size = ButtonSize.Sm,
                    Type = "submit",
                    Disabled = new Prop<bool>(() => NameError() is not null),
                    Attributes = [Attr("data-scheduler", "quick-save")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.Save))),
                }));

        if (sheet)
        {
            return new BzSchedulerSheet
            {
                Open = open,
                Model = m,
                OnOpenChange = Changed,
                Part = "quick-surface",
                Attributes = [Class("bz-scheduler-quick-sheet")],
                Title = new Slot(() => Text(() => m.T(ChromeText.NewEvent))),
                ChildContent = new Slot(() => Body()),
            }.Render();
        }

        return new BzPopover
        {
            Open = open,
            OnOpenChange = Changed,
            ChildContent = new Slot(() => new Content[]
            {
                // The drawn range's rectangle, where it was when it was let go.
                new BzPopoverAnchor
                {
                    Attributes = [Attr("aria-hidden", "true"), Style(string.Create(CultureInfo.InvariantCulture,
                        $"position:fixed;left:{left:0.#}px;top:{top:0.#}px;width:{Math.Max(1, width):0.#}px;height:{Math.Max(1, height):0.#}px;pointer-events:none"))],
                },
                new BzPopoverContent
                {
                    Side = Side.Bottom,
                    Align = Align.Start,
                    SideOffset = 6,
                    Attributes = [Class("bz-scheduler-editor-popover bz-scheduler-quick-popover"), Attr("data-scheduler", "quick-surface"), m.Dir(), m.Lang()],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzPopoverHeader { ChildContent = new Slot(() => new BzPopoverTitle { ChildContent = new Slot(() => Text(() => m.T(ChromeText.NewEvent))) }) },
                        Body(),
                    }),
                },
            }),
        }.Render();
    }
}
