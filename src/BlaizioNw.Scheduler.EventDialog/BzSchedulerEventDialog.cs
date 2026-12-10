using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Browser;
using NetWasm.UI.Reactive;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The full event editor (BlaizioNw.Scheduler.EventDialog): everything about one event in one place. A wide dialog with a rail of
/// sections on a desktop, a full-height sheet with a sticky header and Save bar on a phone. Details (name, type, colour,
/// status and percent done, priority, location, description, tags, the host's fields), Time (start and end, duration and
/// effort kept consistent with the working calendar, all day, the time zone, the scheduling rule, the deadline, Repeat),
/// People (who, their share, their load on those days, a free time for everyone), Rules (the edit flags, keep within, no
/// overlap, manual or automatic), Links (with type, lag and a loop check), Checklist, Files and notes, Activity and More fields.
/// </summary>
/// <remarks>
/// Save is one undo step (<see cref="EventDialogDraft.Apply"/>): the engine's fields through the timeline's edits, the details in
/// the <see cref="SchedulerEventStore"/> with that step. A problem blocks Save, is listed at the top (and said by a screen reader)
/// and marked on its section and field. Ctrl or Cmd+Enter saves; Escape, Close and Cancel ask first when something changed. The
/// focus stays in the dialog and goes back where it was when it closes. Render it through <c>chrome.Overlays</c> (the part does).
/// </remarks>
public sealed class BzSchedulerEventDialog : Component
{
    private static int _made;

    public SchedulerEventDialogPart Part { get; set; } = null!;

    public TimelineModel Model { get; set; } = null!;

    /// <summary>Opens the full editor of the chrome last given one (<c>chrome.UseEventDialog</c>) on an event.</summary>
    public static void Open(int eventId) => SchedulerEventDialogPart.Current?.Open(eventId);

    /// <summary>Opens it on a new event (nothing is made until Save).</summary>
    public static void OpenNew(EventDefaults? defaults = null) => SchedulerEventDialogPart.Current?.OpenNew(defaults);

    protected override Node Build()
    {
        var part = Part;
        var m = Model;
        // One surface per request (compared by reference): the same event asked again opens again.
        return Div(
            Style("display:contents"),
            Each(
                () => part.Request.Value is { } r && (r.EventId < 0 || (r.EventId < m.Schedule.Events.Count && !m.Schedule.Events[r.EventId].IsRemoved)) ? [r] : Array.Empty<EventDialogRequest>(),
                r => r,
                r => Surface(part, m, r, (++_made).ToString(CultureInfo.InvariantCulture))));
    }

    private static readonly EventDialogSection[] Order =
    [
        EventDialogSection.Details, EventDialogSection.Time, EventDialogSection.People, EventDialogSection.Rules, EventDialogSection.Links,
        EventDialogSection.Checklist, EventDialogSection.Notes, EventDialogSection.Activity, EventDialogSection.Fields,
    ];

    internal static string Key(EventDialogSection s) => s.ToString().ToLowerInvariant();

    internal static ChromeText Word(EventDialogSection s) => s switch
    {
        EventDialogSection.Details => ChromeText.SecDetails,
        EventDialogSection.Time => ChromeText.SecTime,
        EventDialogSection.People => ChromeText.SecPeople,
        EventDialogSection.Rules => ChromeText.SecRules,
        EventDialogSection.Links => ChromeText.SecLinks,
        EventDialogSection.Checklist => ChromeText.SecChecklist,
        EventDialogSection.Notes => ChromeText.SecNotes,
        EventDialogSection.Activity => ChromeText.SecActivity,
        _ => ChromeText.SecFields,
    };

    private static Node Surface(SchedulerEventDialogPart part, TimelineModel m, EventDialogRequest request, string n)
    {
        var o = part.Settings;
        var draft = new EventDialogDraft(m, o, request.EventId, request.Defaults);
        // The parts' own sections (Repeat), for an event that exists.
        var sections = request.EventId >= 0
            ? part.Chrome.Parts.Where(p => p != part).Select(p => p.EditorSection(m, request.EventId)).Where(x => x is not null).Select(x => x!).ToList()
            : new List<SchedulerEditorSection>();
        var shown = Order.Where(s => !o.Hidden.Contains(s) && (s != EventDialogSection.Fields || o.Fields.Any(f => !f.InDetails))
            && (s != EventDialogSection.Activity || request.EventId >= 0)).ToArray();
        var section = new Signal<EventDialogSection>(shown.Contains(o.First) ? o.First : shown[0]);
        var open = new Signal<bool>(false);
        var asking = new Signal<bool>(false);
        var tried = new Signal<bool>(false);
        var refused = new Signal<string?>(null);
        var menu = new Signal<bool>(false);
        var templateName = new Signal<string?>(null);
        var closed = false;
        Element? root = null;
        var ctx = new EventDialogContext(m, o, part, draft, sections, n, section, tried, () => root);

        // A section's dot once Save was pressed (before that, an empty new event is not "wrong").
        string? Problem(EventDialogSection s) => tried.Value && (ctx.Errors().Any(e => e.Section == s) || (s == EventDialogSection.Time && sections.Any(x => x.Error() is not null))) ? "error" : null;

        void Close(bool restore)
        {
            if (closed)
            {
                return;
            }

            closed = true;
            open.Value = false;
            if (root is not null)
            {
                try
                {
                    using var handle = BrowserDom.GetHandle(root);
                    EventDialogJs.Detach(handle, restore);
                }
                catch (InvalidOperationException)
                {
                }
            }

            Timers.After(220, () =>
            {
                if (ReferenceEquals(part.Request.Peek(), request))
                {
                    part.Request.Value = null;
                }
            });
        }

        // Escape, Close or Cancel: straight away when nothing changed, else after asking.
        void AskClose()
        {
            if (asking.Peek())
            {
                asking.Value = false;
                return;
            }

            if (draft.Dirty())
            {
                asking.Value = true;
                Timers.After(30, () => Focus("[data-ed=keep-editing]"));
            }
            else
            {
                Close(restore: true);
            }
        }

        void Focus(string selector) => ctx.Focus(selector);

        void GoTo(EventDialogSection s, string? field)
        {
            section.Value = s;
            Timers.After(40, () =>
            {
                if (root is null)
                {
                    return;
                }

                try
                {
                    using var handle = BrowserDom.GetHandle(root);
                    if (field is null || !EventDialogJs.FocusField(handle, field))
                    {
                        EventDialogJs.FocusSection(handle);
                    }
                }
                catch (InvalidOperationException)
                {
                }
            });
        }

        void Save()
        {
            if (closed)
            {
                return;
            }

            tried.Value = true;
            refused.Value = null;
            var errors = ctx.Errors();
            if (errors.Count > 0 || sections.Any(x => x.Error() is not null))
            {
                var first = errors.FirstOrDefault();
                GoTo(errors.Count > 0 ? first.Section : EventDialogSection.Time, errors.Count > 0 ? first.Field : null);
                return;
            }

            if (m.ReadOnly.Peek())
            {
                refused.Value = "The timeline is read-only: nothing can be changed.";
                return;
            }

            var before = m.LastAction.Peek();
            var id = draft.Apply(sections, ctx.Who());
            if (id is null)
            {
                refused.Value = m.LastAction.Peek() != before ? m.LastAction.Peek() : "Not allowed.";
                return;
            }

            Close(restore: true);
            if (draft.IsNew)
            {
                m.Select(id.Value.ToString(CultureInfo.InvariantCulture));
            }
        }

        void Duplicate()
        {
            menu.Value = false;
            if (draft.IsNew || draft.Errors().Count > 0)
            {
                return;
            }

            var s = m.Schedule;
            var e = s.Events[draft.Id];
            var details = o.Store.Get(draft.Id);
            details.Activity = [];
            details.Comments = [];
            int? made;
            using (m.History.Batch("Duplicate " + e.Name))
            {
                made = m.Create(e.ResourceId, e.Start, e.Work, e.Name);
                if (made is int c)
                {
                    foreach (var a in e.Assignments.Skip(1))
                    {
                        m.AddAssignment(c, a.ResourceId, a.Units);
                    }

                    if (e.Priority != 500)
                    {
                        m.SetPriority(c, e.Priority);
                    }
                }
            }

            if (made is int copy)
            {
                details.Activity = [new SchedulerEventActivity(ctx.Who(), EventDialogSections.Now(m), m.F(ChromeText.ActivityCreated, ctx.Who()))];
                o.Store.Commit(copy, null, details);
                part.Chrome.ToastsOrNull?.Success(m.F(ChromeText.Duplicated, e.Name));
                Close(restore: false);
                Timers.After(260, () => part.Open(copy));
            }
        }

        void Delete()
        {
            menu.Value = false;
            if (draft.IsNew)
            {
                Close(restore: true);
                return;
            }

            Close(restore: true);
            m.Delete(draft.Id);
        }

        void SaveTemplate()
        {
            var name = (templateName.Peek() ?? "").Trim();
            if (name.Length == 0)
            {
                return;
            }

            var details = draft.Details();
            details.Activity = [];
            details.Comments = [];
            part.SaveTemplate(new EventTemplate
            {
                Name = name,
                EventName = draft.Name.Peek(),
                Work = draft.Work,
                People = [.. draft.People.Peek().Select(p => (p.ResourceId, Math.Round(p.Percent.Peek()) / 100))],
                Details = details,
                Priority = SchedulerEventRules.PriorityOf(draft.Priority.Peek() ?? "normal"),
                Saved = true,
            });
            templateName.Value = null;
            part.Chrome.ToastsOrNull?.Success(m.F(ChromeText.TemplateSaved, name));
        }

        Timers.After(1, () =>
        {
            if (!closed && ReferenceEquals(part.Request.Peek(), request))
            {
                open.Value = true;
            }
        });

        // ---- the header ----
        Node Header() => Div(
            Class("bz-ed-header"),
            Div(
                Class("bz-ed-heading"),
                Span(
                    Class("bz-ed-type-dot"),
                    Attr("aria-hidden", "true"),
                    Style(() => "background:" + ctx.ColourVar())),
                Div(
                    Class("bz-ed-titles"),
                    new BzDialogTitle
                    {
                        Attributes = [Class("bz-ed-title"), Attr("data-ed", "title")],
                        ChildContent = new Slot(() => Text(() => draft.Name.Value.Trim() is { Length: > 0 } t ? t : m.T(draft.IsNew ? ChromeText.NewEvent : ChromeText.FullEditorTitle))),
                    },
                    new BzDialogDescription
                    {
                        Attributes = [Class("bz-ed-subtitle"), Attr("data-ed", "subtitle")],
                        ChildContent = new Slot(() => Text(ctx.Subtitle)),
                    })),
            Div(
                Class("bz-ed-header-end"),
                Span(Class("bz-ed-dirty"), Attr("aria-hidden", "true"), Attr("hidden", () => ctx.DirtyNow() ? null : ""), "●"),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    OnClick = AskClose,
                    Attributes = [Class("bz-ed-close"), Attr("data-ed", "close"), Attr("aria-label", () => m.T(ChromeText.Close))],
                    ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                }));

        // ---- the rail ----
        Node Rail() => Div([
            Class("bz-ed-rail"),
            Attr("role", "tablist"),
            Attr("aria-orientation", "vertical"),
            Attr("aria-label", () => m.T(ChromeText.SectionsLabel)),
            Attr("data-ed", "rail"),
            OnKeyDown(e =>
            {
                var at = Array.IndexOf(shown, section.Peek());
                var to = e.Key switch
                {
                    "ArrowDown" or "ArrowRight" => (at + 1) % shown.Length,
                    "ArrowUp" or "ArrowLeft" => (at - 1 + shown.Length) % shown.Length,
                    "Home" => 0,
                    "End" => shown.Length - 1,
                    _ => -1,
                };
                if (to >= 0)
                {
                    section.Value = shown[to];
                    Timers.After(1, () => FocusTab(shown[to]));
                }
            }),
            .. shown.Select(s => (Content)Button(
                Type("button"),
                Class("bz-ed-tab"),
                Id(n + "-tab-" + Key(s)),
                Attr("role", "tab"),
                Attr("data-ed-tab", Key(s)),
                Attr("aria-selected", () => section.Value == s ? "true" : "false"),
                Attr("aria-controls", n + "-panel"),
                Attr("tabindex", () => section.Value == s ? "0" : "-1"),
                Attr("data-mark", () => Problem(s)),
                OnClick(() => section.Value = s),
                new BzIcon { Icon = EventDialogIcons.Of(s), Attributes = [Class("bz-ed-tab-icon")] },
                Span(Class("bz-ed-tab-text"), Text(() => m.T(Word(s)))),
                Span(Class("bz-ed-tab-badge"), Attr("hidden", () => ctx.Badge(s) is null ? "" : null), Text(() => ctx.Badge(s) ?? "")),
                Span(Class("bz-ed-tab-dot"), Attr("aria-hidden", "true"), Attr("hidden", () => Problem(s) is null ? "" : null)),
                Span(Class("bz-scheduler-sr"), Text(() => Problem(s) is null ? "" : " " + m.T(ChromeText.NeedsFix)))))]);

        void FocusTab(EventDialogSection s)
        {
            if (root is null)
            {
                return;
            }

            try
            {
                using var handle = BrowserDom.GetHandle(root);
                EventDialogJs.FocusSelector(handle, "[data-ed-tab=\"" + Key(s) + "\"]");
            }
            catch (InvalidOperationException)
            {
            }
        }

        // ---- the summary of problems ----
        Node Summary() => Div(
            Class("bz-ed-summary"),
            Attr("data-ed", "summary"),
            Attr("role", "alert"),
            Attr("hidden", () => tried.Value && (ctx.Errors().Count > 0 || sections.Any(x => x.Error() is not null)) ? null : ""),
            Div(Class("bz-ed-summary-title"),
                new BzIcon { Icon = EventDialogIcons.Alert },
                Span(Text(() => m.T(ChromeText.FixThese) + " · " + m.F(ChromeText.ErrorsCount, (ctx.Errors().Count + sections.Count(x => x.Error() is not null)).ToString(CultureInfo.InvariantCulture))))),
            Ul(
                Class("bz-ed-summary-list"),
                Each(
                    () => tried.Value ? ctx.Errors().Select(e => e.Section + "|" + e.Field + "|" + e.Text).ToArray() : [],
                    k => k,
                    k =>
                    {
                        var p = k.Split('|');
                        var s = Enum.Parse<EventDialogSection>(p[0]);
                        return Li(Button(
                            Type("button"),
                            Class("bz-ed-summary-item"),
                            Attr("data-ed-error", p[1]),
                            OnClick(() => GoTo(s, p[1])),
                            Span(Class("bz-ed-summary-where"), Text(() => m.T(Word(s)))),
                            Span(p[2])));
                    })));

        // ---- the panel ----
        Node Panel() => Div(
            Class("bz-ed-panel"),
            Id(n + "-panel"),
            Attr("role", "tabpanel"),
            Attr("data-ed-panel", ""),
            Attr("aria-labelledby", () => n + "-tab-" + Key(section.Value)),
            Summary(),
            Each(() => new[] { section.Value }, s => s, s => Div(
                Class("bz-ed-section"),
                Attr("data-ed-section", Key(s)),
                H3(Class("bz-ed-section-title"), Text(() => m.T(Word(s)))),
                EventDialogSections.Body(ctx, s, GoTo))));

        // ---- the footer ----
        Node Footer() => Div(
            Class("bz-ed-footer"),
            Attr("data-ed", "footer"),
            Div(
                Class("bz-ed-footer-start"),
                Div(
                    Class("bz-ed-menu-wrap"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.Sm,
                        OnClick = () => menu.Value = !menu.Peek(),
                        Attributes =
                        [
                            Class("bz-ed-menu-button"),
                            Attr("data-ed", "more-actions"),
                            Attr("aria-haspopup", "menu"),
                            Attr("aria-expanded", () => menu.Value ? "true" : "false"),
                            Attr("aria-label", () => m.T(ChromeText.MoreActions)),
                        ],
                        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = EventDialogIcons.Dots }, Span(Class("bz-ed-menu-label"), Text(() => m.T(ChromeText.MoreActions))) }),
                    },
                    Div(
                        Class("bz-ed-menu"),
                        Attr("role", "menu"),
                        Attr("data-ed", "menu"),
                        Attr("aria-label", () => m.T(ChromeText.MoreActions)),
                        Attr("hidden", () => menu.Value ? null : ""),
                        OnKeyDown(e =>
                        {
                            if (e.Key == "Escape")
                            {
                                menu.Value = false;
                            }
                        }),
                        MenuItem("duplicate", () => m.T(ChromeText.Duplicate), Duplicate, () => draft.IsNew),
                        MenuItem("save-template", () => m.T(ChromeText.SaveAsTemplate), () =>
                        {
                            menu.Value = false;
                            templateName.Value = draft.Name.Peek().Trim() is { Length: > 0 } t ? t : m.T(ChromeText.TypeTask);
                        }, () => false),
                        Div(Class("bz-ed-menu-separator"), Attr("role", "separator")),
                        MenuItem("delete", () => m.T(ChromeText.Delete), Delete, () => draft.IsNew, destructive: true)))),
            Span(Class("bz-ed-keys"), Attr("aria-hidden", "true"), Text(() => m.T(ChromeText.SaveKeys))),
            P(Class("bz-ed-refused"), Attr("role", "alert"), Attr("data-ed", "refused"), Attr("hidden", () => refused.Value is null ? "" : null), Text(() => refused.Value ?? "")),
            Div(
                Class("bz-ed-footer-end"),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = AskClose,
                    Attributes = [Attr("data-ed", "cancel")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.Cancel))),
                },
                new BzButton
                {
                    Size = ButtonSize.Sm,
                    OnClick = Save,
                    Attributes = [Attr("data-ed", "save"), Attr("aria-keyshortcuts", "Control+Enter Meta+Enter")],
                    ChildContent = new Slot(() => Text(() => m.T(ChromeText.Save))),
                }));

        Node MenuItem(string key, Func<string> label, Action run, Func<bool> disabled, bool destructive = false) => Button(
            Type("button"),
            Class(destructive ? "bz-ed-menu-item bz-ed-menu-item-destructive" : "bz-ed-menu-item"),
            Attr("role", "menuitem"),
            Attr("data-ed", key),
            Attr("disabled", () => disabled() ? "" : null),
            OnClick(run),
            Text(label));

        // Asked before closing with changes; and the template's name.
        Node Ask() => Div(
            Class("bz-ed-ask-layer"),
            Attr("hidden", () => asking.Value ? null : ""),
            Div(
                Class("bz-ed-ask"),
                Attr("role", "alertdialog"),
                Attr("aria-modal", "true"),
                Attr("aria-labelledby", n + "-ask-title"),
                Attr("aria-describedby", n + "-ask-text"),
                Attr("data-ed", "ask"),
                H3(Id(n + "-ask-title"), Class("bz-ed-ask-title"), Text(() => m.T(ChromeText.DiscardTitle))),
                P(Id(n + "-ask-text"), Class("bz-ed-ask-text"), Text(() => m.T(ChromeText.DiscardText))),
                Div(
                    Class("bz-ed-ask-actions"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        OnClick = () => asking.Value = false,
                        Attributes = [Attr("data-ed", "keep-editing")],
                        ChildContent = new Slot(() => Text(() => m.T(ChromeText.KeepEditing))),
                    },
                    new BzButton
                    {
                        Variant = ButtonVariant.Destructive,
                        Size = ButtonSize.Sm,
                        OnClick = () =>
                        {
                            asking.Value = false;
                            Close(restore: true);
                        },
                        Attributes = [Attr("data-ed", "discard")],
                        ChildContent = new Slot(() => Text(() => m.T(ChromeText.Discard))),
                    })));

        var templateNameValue = new Signal<string>("");
        _ = new Effect(() =>
        {
            if (templateName.Value is { } t)
            {
                templateNameValue.Value = t;
            }
        });
        Node TemplateAsk() => Div(
            Class("bz-ed-ask-layer"),
            Attr("hidden", () => templateName.Value is null ? "" : null),
            Div(
                Class("bz-ed-ask"),
                Attr("role", "dialog"),
                Attr("aria-modal", "true"),
                Attr("aria-labelledby", n + "-tpl-title"),
                Attr("data-ed", "template-ask"),
                H3(Id(n + "-tpl-title"), Class("bz-ed-ask-title"), Text(() => m.T(ChromeText.SaveAsTemplate))),
                Label(Attr("for", n + "-tpl-name"), Class("bz-ed-label"), Text(() => m.T(ChromeText.TemplateName))),
                new BzInputText
                {
                    Value = templateNameValue,
                    OnValueChange = v => templateName.Value = v,
                    Attributes = [Id(n + "-tpl-name"), Attr("data-ed", "template-name"), Attr("autocomplete", "off")],
                },
                Div(
                    Class("bz-ed-ask-actions"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        OnClick = () => templateName.Value = null,
                        Attributes = [Attr("data-ed", "template-cancel")],
                        ChildContent = new Slot(() => Text(() => m.T(ChromeText.Cancel))),
                    },
                    new BzButton
                    {
                        Size = ButtonSize.Sm,
                        OnClick = SaveTemplate,
                        Attributes = [Attr("data-ed", "template-save")],
                        ChildContent = new Slot(() => Text(() => m.T(ChromeText.Save))),
                    })));

        Node Body()
        {
            var body = Div(
                Class("bz-ed tl-tokens"),
                Attr("data-ed", "root"),
                Attr("data-ed-new", draft.IsNew ? "true" : "false"),
                Attr("data-section", () => Key(section.Value)),
                m.Dir(),
                m.Lang(),
                Header(),
                Div(Class("bz-ed-main"), Rail(), Panel()),
                Footer(),
                Ask(),
                TemplateAsk());
            root = body;
            OnMount(() =>
            {
                try
                {
                    using var handle = BrowserDom.GetHandle(body);
                    EventDialogJs.Attach(handle, Save, AskClose);
                }
                catch (InvalidOperationException)
                {
                }

                // The name takes the focus on a wide screen (a phone's keyboard would cover half the sheet).
                if (!SchedulerSurface.UseSheet())
                {
                    Timers.After(80, () =>
                    {
                        try
                        {
                            using var handle = BrowserDom.GetHandle(body);
                            EventDialogJs.FocusField(handle, "name");
                        }
                        catch (InvalidOperationException)
                        {
                        }
                    });
                }
            });
            return body;
        }

        return new BzDialog
        {
            Open = open,
            PreventDismiss = true,
            ChildContent = new Slot(() => new BzDialogContent
            {
                ShowCloseButton = false,
                DismissOnOutsideClick = false,
                Attributes = [Class("bz-ed-dialog"), Attr("data-scheduler", "event-dialog"), m.Dir(), m.Lang()],
                ChildContent = new Slot(() => Body()),
            }),
        }.Render();
    }
}

/// <summary>What the sections share: the model, the options, the draft, the ids, and the live problems.</summary>
internal sealed class EventDialogContext(TimelineModel m, SchedulerEventDialogOptions o, SchedulerEventDialogPart part, EventDialogDraft d,
    IReadOnlyList<SchedulerEditorSection> sections, string n, Signal<EventDialogSection> section, Signal<bool> tried, Func<Element?> root)
{
    private readonly Signal<IReadOnlyList<string>> _touched = new(Array.Empty<string>());

    /// <summary>Whether the field was left once (its message shows from then on).</summary>
    public bool Touched(string key) => _touched.Value.Contains(key);

    public void Touch(string key)
    {
        if (!_touched.Peek().Contains(key))
        {
            _touched.Value = [.. _touched.Peek(), key];
        }
    }

    /// <summary>Focuses the first element inside the dialog that matches <paramref name="selector"/>.</summary>
    public void Focus(string selector)
    {
        if (root() is not { } r)
        {
            return;
        }

        try
        {
            using var handle = BrowserDom.GetHandle(r);
            EventDialogJs.FocusSelector(handle, selector);
        }
        catch (InvalidOperationException)
        {
        }
    }

    /// <summary>The colour "Automatic" gives: the type's, else the timeline's step for the first person.</summary>
    public string AutoColourVar()
    {
        var t = EventDialogSections.Types(this).FirstOrDefault(x => x.Key == D.Type.Value);
        _ = D.People.Value;
        if (t?.Colour is null && D.Id >= 0)
        {
            _ = M.Revision.Value;
            return "var(--tl-step-" + (M.Options.ColourOf(M.Schedule.Events[D.Id]) & 7).ToString(CultureInfo.InvariantCulture) + ")";
        }

        return "var(--tl-step-" + ((t?.Colour ?? D.PrimaryResource) & 7).ToString(CultureInfo.InvariantCulture) + ")";
    }

    public TimelineModel M { get; } = m;

    public SchedulerEventDialogOptions O { get; } = o;

    public SchedulerEventDialogPart Part { get; } = part;

    public EventDialogDraft D { get; } = d;

    public IReadOnlyList<SchedulerEditorSection> Sections { get; } = sections;

    public string N { get; } = n;

    public Signal<EventDialogSection> Section { get; } = section;

    /// <summary>Whether Save was pressed (problems of untouched required fields show from then on).</summary>
    public Signal<bool> Tried { get; } = tried;

    public string Id(string field) => N + "-" + field;

    public string Who() => O.Who?.Invoke() ?? M.T(ChromeText.You);

    public IReadOnlyList<(EventDialogSection Section, string Field, string Text)> Errors() => D.Errors();

    public bool DirtyNow()
    {
        // Read the draft's signals so this follows them.
        _ = D.Name.Value;
        _ = D.Hours.Value;
        _ = D.StartDate.Value;
        _ = D.StartTime.Value;
        _ = D.Percent.Value;
        _ = D.People.Value;
        _ = D.Tags.Value;
        _ = D.Checklist.Value;
        _ = D.Type.Value;
        _ = D.Status.Value;
        return D.Dirty();
    }

    /// <summary>The colour shown for the event: the one chosen, else its type's, else the timeline's step for its person.</summary>
    public string ColourVar()
    {
        var c = D.Colour.Value;
        if (int.TryParse(c, NumberStyles.Integer, CultureInfo.InvariantCulture, out var step))
        {
            return "var(--tl-step-" + (step & 7).ToString(CultureInfo.InvariantCulture) + ")";
        }

        return AutoColourVar();
    }

    /// <summary>The header's second line: when it runs and who is on it.</summary>
    public string Subtitle()
    {
        _ = D.StartDate.Value;
        _ = D.StartTime.Value;
        _ = D.EndDate.Value;
        _ = D.EndTime.Value;
        _ = D.People.Value;
        _ = M.LocaleRevision.Value;
        var s = M.Schedule;
        var when = EventDialogSections.Range(M, s.ToDisplay(D.StartAt), s.ToDisplay(D.EndAt), D.IsMilestone);
        var who = string.Join(", ", D.People.Peek().Select(p => p.ResourceId >= 0 && p.ResourceId < s.Resources.Count ? s.Resources[p.ResourceId].Name : "?").Take(3));
        return who.Length > 0 ? when + " · " + who : when;
    }

    /// <summary>A count beside a section's name in the rail (people, links, checklist, files and comments).</summary>
    public string? Badge(EventDialogSection s)
    {
        int count = s switch
        {
            EventDialogSection.People => D.People.Value.Count,
            EventDialogSection.Links => D.Predecessors.Value.Count + D.Successors.Value.Count,
            EventDialogSection.Checklist => D.Checklist.Value.Count,
            EventDialogSection.Notes => D.Files.Value.Count + D.Comments.Value.Count,
            _ => 0,
        };
        if (s == EventDialogSection.Checklist && count > 0)
        {
            return D.Checklist.Value.Count(r => r.Done.Value).ToString(CultureInfo.InvariantCulture) + "/" + count.ToString(CultureInfo.InvariantCulture);
        }

        return count > 0 ? count.ToString(CultureInfo.InvariantCulture) : null;
    }
}
