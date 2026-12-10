using System.Runtime.InteropServices.JavaScript;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Browser;
using NetWasm.UI.Reactive;
using Scheduling.Calendar;
using Scheduling.MySchedule;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>A tab of the My schedule app.</summary>
public enum MyShellTab
{
    Today,
    Week,
    Month,
    Requests,
}

/// <summary>What My schedule keeps between visits, in memory (the default: what the person last saw, for the bell).</summary>
public sealed class MyShellMemoryCache : IMyScheduleCache
{
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    public string? Get(string key) => _values.TryGetValue(key, out var v) ? v : null;

    public void Set(string key, string value) => _values[key] = value;
}

/// <summary>
/// My schedule as an app: <see cref="MyScheduleView"/> (Scheduling.MySchedule) in a shell of Blaizio parts. An app bar with
/// the person, the date and a bell that counts the changes since they last looked; tabs at the bottom on a phone and a rail
/// at the side when the shell is wide (Today, Week, Month, Requests); safe-area padding; pull to refresh (<see cref="OnRefresh"/>).
/// An event opens a sheet: how much is done, Start and Done, a note for the planner, Got it for a change, Ask to swap (with
/// a person or anyone) and the calendar file (<see cref="CalendarFile"/>). Time off is asked in a sheet of its own; the
/// Requests tab lists what the person asked and where it stands. Reminders show as toasts. The requests go to the planner's
/// <see cref="BzSchedulerRequests"/> through the shared <see cref="Requests"/>. Every word comes from SchedulerChromeText, in
/// the timeline's language, and the shell mirrors in a right-to-left one.
/// </summary>
public sealed class BzMySchedule : Component
{
    private static int s_count;
    private readonly string _key = "bzmy" + (++s_count).ToString(System.Globalization.CultureInfo.InvariantCulture);
    private readonly Signal<MyShellTab> _tab = new(MyShellTab.Today);
    private readonly Signal<int> _event = new(-1);
    private readonly Signal<bool> _timeOff = new(false);
    private readonly Signal<bool> _bell = new(false);
    private readonly Signal<string> _said = new("");
    private readonly Signal<MyScheduleModel?> _model = new(null);
    private JSObject? _marker;
    private bool _created;

    /// <summary>The timeline whose events are shown (the planner's, so both sides see one schedule).</summary>
    public required TimelineModel Timeline { get; init; }

    /// <summary>The requests and notes shared with the planner's inbox.</summary>
    public required SchedulerRequests Requests { get; init; }

    /// <summary>Whose schedule (a resource id); a host's person switcher sets it.</summary>
    public Signal<int> Person { get; init; } = new(0);

    /// <summary>Now (the timeline's clock by default).</summary>
    public Func<DateTime>? Now { get; init; }

    /// <summary>What the person last saw (in memory by default; <c>MyScheduleCache.LocalStorage(...)</c> keeps it between visits).</summary>
    public IMyScheduleCache Cache { get; init; } = new MyShellMemoryCache();

    /// <summary>
    /// The calendar file of one event for this person (resource id, event id), or null: with it, the event sheet offers
    /// "Add to calendar (.ics)". A host with Scheduling.Ics gives <c>(r, id) =&gt; Ics.ExportPerson(schedule, r, ...)</c>.
    /// </summary>
    public Func<int, int, string?>? CalendarFile { get; init; }

    /// <summary>Pull to refresh (and the Refresh button): fetch the schedule again. The shell then reads it again and says so.</summary>
    public Func<Task>? OnRefresh { get; init; }

    /// <summary>Where toasts go (reminders, "Request sent"); null: the shared toast service.</summary>
    public IToastService? Toasts { get; init; }

    /// <summary>Called with each model the shell makes (one per person): a host seeds or watches it there.</summary>
    public Action<MyScheduleModel>? Created { get; init; }

    /// <summary>The tab shown first.</summary>
    public MyShellTab StartTab { get; init; } = MyShellTab.Today;

    /// <summary>The model of the person shown (null before the first render).</summary>
    public MyScheduleModel? Model => _model.Peek();

    /// <summary>The tab shown.</summary>
    public Signal<MyShellTab> Tab => _tab;

    private IToastService ToastService => Toasts ?? BlaizioNw.ToastService.Shared;

    private string T(ChromeText key) => Timeline.T(key);

    private string F(ChromeText key, string a, string b = "") => Timeline.F(key, a, b);

    protected override Node Build()
    {
        if (!_created)
        {
            _created = true;
            _tab.Value = StartTab;
        }

        var marker = Span(Attr("hidden", ""), Attr("data-bz-hook", ""));
        var root = Div(
            Class("bz-my"),
            Attr("data-my-shell", "root"),
            Attr("data-tab", () => TabName(_tab.Value)),
            Timeline.Dir(),
            Timeline.Lang(),
            marker,
            Div(Class("bz-my-pull"), Attr("aria-hidden", "true"), new BzIcon { Icon = BzGlyphs.Refresh }),
            Each(() => new[] { Person.Value }, p => p, Shell),
            P(Class("bz-my-sr"), Attr("role", "status"), Attr("aria-live", "polite"), Attr("data-my-shell", "live"), Text(() => _said.Value)));

        OnMount(() =>
        {
            try
            {
                _marker = BrowserDom.GetHandle((Element)marker);
                MyShellJs.Attach(_marker, _key, what =>
                {
                    if (what == "refresh")
                    {
                        _ = Refresh();
                    }
                });
            }
            catch (InvalidOperationException)
            {
                // Not in a browser.
            }
        });
        OnCleanup(() =>
        {
            try
            {
                MyShellJs.Detach(_key);
            }
            catch (Exception)
            {
                // Not in a browser.
            }

            _marker?.Dispose();
            _marker = null;
        });
        return root;
    }

    // ---- one person's app ------------------------------------------------------------------------------------------------

    private Node Shell(int person)
    {
        _event.Value = -1;
        _timeOff.Value = false;
        _bell.Value = false;
        var my = new MyScheduleModel(Timeline, new MyScheduleOptions
        {
            ResourceId = person,
            Now = Now,
            Cache = Cache,
            CacheKey = "my-schedule:" + person.ToString(System.Globalization.CultureInfo.InvariantCulture),
            StartView = _tab.Peek() switch { MyShellTab.Week => MyScheduleTab.Week, MyShellTab.Month => MyScheduleTab.Month, _ => MyScheduleTab.Today },
            OnEventTap = a => OpenEvent(a.EventId),
            NoteOf = id => Requests.NoteOf(id) is { Length: > 0 } n ? n : null,
            OnNote = a => Requests.SetNote(a.EventId, a.Text),
            OnSwapRequest = a => Requests.AskSwap(person, a.EventId, -1, a.Note),
            SwapStateOf = Requests.SwapState,
            OnTimeOffRequest = a => Requests.AskTimeOff(person, a.Start, a.End, a.Reason),
            TimeOff = () => Requests.TimeOffOf(person),
            OnUpcoming = (a, minutes) => ToastService.Show(F(ChromeText.MyReminder, a.Name, Int(minutes)), new ToastOptions { Duration = TimeSpan.FromSeconds(10) }),
        });
        _model.Value = my;
        Created?.Invoke(my);

        return Div(
            Class("bz-my-app"),
            AppBar(my),
            Div(
                Class("bz-my-main"),
                Attr("data-my-shell", "main"),
                Div(Class("bz-my-view"), Attr("hidden", () => _tab.Value == MyShellTab.Requests ? "" : null), new MyScheduleView(my)),
                When(() => _tab.Value == MyShellTab.Requests, () => RequestsTab(my, person))),
            Nav(my),
            When(() => _event.Value >= 0, () => EventSheet(my, person, _event.Peek())),
            When(() => _timeOff.Value, () => TimeOffSheet(my, person)),
            When(() => _bell.Value, () => BellSheet(my)));
    }

    // ---- the app bar -----------------------------------------------------------------------------------------------------

    private Node AppBar(MyScheduleModel my) => El(
        "header",
        Class("bz-my-bar"),
        Attr("data-my-shell", "bar"),
        new BzAvatar
        {
            Attributes = [Class("bz-my-avatar"), Attr("aria-hidden", "true")],
            ChildContent = new Slot(() => new BzAvatarFallback { ChildContent = new Slot(() => Text(Initials(my.Name))) }),
        },
        Div(
            Class("bz-my-who"),
            P(Class("bz-my-name"), Attr("data-my-shell", "name"), my.Name),
            P(Class("bz-my-date"), Text(() =>
            {
                _ = my.Minute.Value;
                _ = Timeline.LocaleRevision.Value;
                return Timeline.Locale.LongDay(my.Today);
            }))),
        OnRefresh is null
            ? Spread()
            : IconButton(T(ChromeText.MyRefresh), BzGlyphs.Refresh, "refresh", () => _ = Refresh(), "bz-my-refresh"),
        new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Icon,
            OnClick = () => _bell.Value = true,
            Attributes =
            [
                Class("bz-my-bell"),
                Attr("data-my-shell", "bell"),
                Attr("data-count", () => Int(my.Changes().Count)),
                Attr("aria-label", () => my.Changes().Count > 0 ? F(ChromeText.MyBell, Int(my.Changes().Count)) : T(ChromeText.MyNothingNew)),
                Attr("title", () => my.Changes().Count > 0 ? F(ChromeText.MyBell, Int(my.Changes().Count)) : T(ChromeText.MyNothingNew)),
                Attr("aria-haspopup", "dialog"),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                new BzIcon { Icon = BzNotificationCenter.Bell },
                Span(Class("bz-my-bell-count"), Attr("aria-hidden", "true"), Attr("hidden", () => my.Changes().Count > 0 ? null : ""), Text(() => Int(my.Changes().Count))),
            }),
        });

    // ---- the tabs (bottom bar or side rail) ------------------------------------------------------------------------------

    private Node Nav(MyScheduleModel my)
    {
        Node Tab(MyShellTab t, Icon icon, Func<string> word) => Button(
            Type("button"),
            Class(() => _tab.Value == t ? "bz-my-tab active" : "bz-my-tab"),
            Attr("role", "tab"),
            Attr("data-my-shell-tab", TabName(t)),
            Attr("aria-selected", () => _tab.Value == t ? "true" : "false"),
            OnClick(() => SetTab(my, t)),
            Span(Class("bz-my-tab-icon"), new BzIcon { Icon = icon }),
            Span(Class("bz-my-tab-text"), Text(word)),
            t == MyShellTab.Requests
                ? Span(Class("bz-my-tab-count"), Attr("hidden", () => Requests.Of(my.ResourceId).Any(r => r.State == MyRequestState.Pending) ? null : ""),
                    Text(() => Int(Requests.Of(my.ResourceId).Count(r => r.State == MyRequestState.Pending))))
                : Spread());

        return El(
            "nav",
            Class("bz-my-nav"),
            Attr("role", "tablist"),
            Attr("aria-label", () => my.Word(MyText.Title)),
            Tab(MyShellTab.Today, BzGlyphs.Clock, () => my.Word(CalendarText.Today)),
            Tab(MyShellTab.Week, BzGlyphs.Calendar, () => my.Word(CalendarText.Week)),
            Tab(MyShellTab.Month, BzGlyphs.CalendarDown, () => my.Word(CalendarText.Month)),
            Tab(MyShellTab.Requests, BzGlyphs.Inbox, () => T(ChromeText.MyRequests)));
    }

    /// <summary>Shows a tab.</summary>
    public void SetTab(MyShellTab tab)
    {
        if (_model.Peek() is { } my)
        {
            SetTab(my, tab);
        }
        else
        {
            _tab.Value = tab;
        }
    }

    private void SetTab(MyScheduleModel my, MyShellTab t)
    {
        _tab.Value = t;
        switch (t)
        {
            case MyShellTab.Today:
                my.SetTab(MyScheduleTab.Today);
                break;
            case MyShellTab.Week:
                my.SetTab(MyScheduleTab.Week);
                break;
            case MyShellTab.Month:
                my.SetTab(MyScheduleTab.Month);
                break;
        }
    }

    // ---- the Requests tab ------------------------------------------------------------------------------------------------

    private Node RequestsTab(MyScheduleModel my, int person) => Div(
        Class("bz-my-requests"),
        Attr("data-my-shell", "requests"),
        Attr("role", "tabpanel"),
        Div(Class("bz-my-requests-head"),
            H2(Class("bz-my-h"), Text(() => T(ChromeText.MyRequests))),
            new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                OnClick = () => OpenTimeOff(),
                Attributes = [Class("bz-my-touch"), Attr("data-my-shell", "ask-time-off")],
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Calendar }, Span(Text(() => T(ChromeText.MyAskTimeOff))) }),
            }),
        Each(() => Requests.Of(person), r => r.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + r.State, r => RequestRow(r, mine: true)),
        When(() => Requests.Of(person).Count == 0, () => P(Class("bz-my-empty"), Attr("data-my-shell", "no-requests"), Text(() => T(ChromeText.MyNoRequests)))));

    internal Node RequestRow(SchedulerRequest r, bool mine) => RequestCard(Timeline, r, mine ? null : Requests);

    /// <summary>One request as a card (the person's list, the planner's inbox: with <paramref name="answer"/>, Approve and Decline).</summary>
    internal static Node RequestCard(TimelineModel m, SchedulerRequest r, SchedulerRequests? answer, Func<int>? pickTo = null, Node? picker = null)
    {
        var what = r.Kind == SchedulerRequestKind.Swap
            ? m.F(ChromeText.MySwapOf, r.EventName)
            : m.F(ChromeText.MyTimeOffOf, r.Start == r.End ? m.Locale.DayMonth(r.Start) : m.Locale.DayMonth(r.Start) + " – " + m.Locale.DayMonth(r.End));
        var when = r.Kind == SchedulerRequestKind.Swap
            ? m.Locale.DateAndTime(r.Start)
            : (r.End - r.Start).Days + 1 + " · " + m.Locale.LongDay(r.Start);
        var with = r.Kind == SchedulerRequestKind.Swap
            ? m.T(ChromeText.MySwapWith) + ": " + (r.GivenTo >= 0 ? Who(m, r.GivenTo) : r.SwapWith >= 0 ? Who(m, r.SwapWith) : m.T(ChromeText.MyAnyone))
            : "";
        return Div(
            Class("bz-my-request"),
            Attr("data-my-request", r.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Attr("data-kind", r.Kind == SchedulerRequestKind.Swap ? "swap" : "time-off"),
            Attr("data-state", StateName(r.State)),
            Div(Class("bz-my-request-top"),
                answer is null ? Spread() : P(Class("bz-my-request-from"), m.F(ChromeText.MyFrom, Who(m, r.ResourceId))),
                P(Class("bz-my-request-what"), what),
                StateBadge(m, r.State)),
            P(Class("bz-my-request-when"), when),
            with.Length > 0 ? P(Class("bz-my-request-with"), with) : Spread(),
            r.Note.Length > 0 ? P(Class("bz-my-request-note"), "“" + r.Note + "”") : Spread(),
            answer is not null && r.State == MyRequestState.Pending
                ? Div(Class("bz-my-request-actions"),
                    picker ?? Spread(),
                    new BzButton
                    {
                        Variant = ButtonVariant.Default,
                        Size = ButtonSize.Sm,
                        OnClick = () => answer.Approve(r.Id, pickTo?.Invoke() is int to && to >= 0 ? to : null),
                        Attributes = [Class("bz-my-touch"), Attr("data-requests", "approve")],
                        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Check }, Span(m.T(ChromeText.MyApprove)) }),
                    },
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        OnClick = () => answer.Decline(r.Id),
                        Attributes = [Class("bz-my-touch"), Attr("data-requests", "decline")],
                        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.X }, Span(m.T(ChromeText.MyDecline)) }),
                    })
                : Spread());
    }

    internal static Node StateBadge(TimelineModel m, MyRequestState state) => new BzBadge
    {
        Variant = state switch { MyRequestState.Approved => BadgeVariant.Success, MyRequestState.Declined => BadgeVariant.Destructive, _ => BadgeVariant.Warning },
        Attributes = [Class("bz-my-state"), Attr("data-state", StateName(state))],
        ChildContent = new Slot(() => Text(m.T(state switch { MyRequestState.Approved => ChromeText.MyApproved, MyRequestState.Declined => ChromeText.MyDeclined, _ => ChromeText.MyWaiting }))),
    }.Render();

    internal static string StateName(MyRequestState s) => s switch { MyRequestState.Approved => "approved", MyRequestState.Declined => "declined", MyRequestState.Pending => "pending", _ => "none" };

    internal static string Who(TimelineModel m, int resource) =>
        resource >= 0 && resource < m.Schedule.Resources.Count ? m.Schedule.Resources[resource].Name : "";

    // ---- the sheets ------------------------------------------------------------------------------------------------------

    /// <summary>Opens an event's sheet.</summary>
    public void OpenEvent(int eventId)
    {
        _timeOff.Value = false;
        _bell.Value = false;
        _event.Value = -1;
        _event.Value = eventId;
        FocusLater("[data-my-shell-sheet] [data-my-shell=close]");
    }

    /// <summary>Opens the time off sheet.</summary>
    public void OpenTimeOff()
    {
        _event.Value = -1;
        _bell.Value = false;
        _timeOff.Value = true;
        FocusLater("[data-my-shell-sheet] [data-my-shell=off-first]");
    }

    private void CloseSheets()
    {
        _event.Value = -1;
        _timeOff.Value = false;
        _bell.Value = false;
    }

    private Node Sheet(string part, Func<string> title, params Content[] body) => Div(
        Class("bz-my-layer"),
        Attr("data-my-shell-sheet", part),
        Div(Class("bz-my-scrim"), Attr("aria-hidden", "true"), OnClick(CloseSheets)),
        Div(
            Class("bz-my-sheet"),
            Attr("role", "dialog"),
            Attr("aria-modal", "true"),
            Attr("aria-label", title),
            OnKeyDown(e =>
            {
                if (e.Key == "Escape")
                {
                    CloseSheets();
                }
            }),
            Div(Class("bz-my-grip"), Attr("aria-hidden", "true")),
            Div(Class("bz-my-sheet-head"),
                H2(Class("bz-my-sheet-title"), Text(title)),
                IconButton(T(ChromeText.Close), BzGlyphs.X, "close", CloseSheets, "bz-my-close")),
            Div([Class("bz-my-sheet-body"), .. body])));

    private Node EventSheet(MyScheduleModel my, int person, int id)
    {
        var e = Timeline.Schedule.Events[id];
        var done = new Signal<double>(Math.Round(e.PercentDone * 100));
        var note = new Signal<string>(Requests.NoteOf(id));
        var swapWith = new Signal<int>(-1);
        var swapNote = new Signal<string>("");
        var canProgress = my.CanProgress(id);
        var people = Timeline.Schedule.Resources.Select((r, i) => (r, i)).Where(x => x.i != person && !x.r.IsRemoved).ToList();
        void Sync() => done.Value = Math.Round(Timeline.Schedule.Events[id].PercentDone * 100);

        var noteId = _key + "-note";
        var swapId = _key + "-swap";
        return Sheet(
            "event",
            () => Timeline.Schedule.Events[id].Name,
            Attr("data-event", Int(id)),
            P(Class("bz-my-when"), Attr("data-my-shell", "when"), Text(() =>
            {
                _ = Timeline.Revision.Value;
                var ev = Timeline.Schedule.Events[id];
                return Timeline.Locale.LongDay(ev.Start) + " · " + Timeline.Locale.Clock(ev.Start) + " – " + Timeline.Locale.Clock(ev.End);
            })),
            my.Detail(e) is { Length: > 0 } detail ? P(Class("bz-my-detail"), detail) : Spread(),
            // A change since they looked: Got it.
            When(() => my.MarkOf(id) is not null, () => Div(
                Class("bz-my-mark"),
                Attr("data-my-shell", "mark"),
                new BzIcon { Icon = BzGlyphs.InfoCircle, Attributes = [Attr("aria-hidden", "true")] },
                P(Class("bz-my-mark-text"), Text(() => MarkText(my, id))),
                new BzButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ButtonSize.Sm,
                    OnClick = () =>
                    {
                        my.Acknowledge(id);
                        Say(T(ChromeText.MyAcknowledge));
                    },
                    Attributes = [Class("bz-my-touch"), Attr("data-my-shell", "ack")],
                    ChildContent = new Slot(() => Text(T(ChromeText.MyAcknowledge))),
                })),
            // How much is done.
            canProgress
                ? El("section", Class("bz-my-section"), Attr("data-my-shell", "progress"),
                    Div(Class("bz-my-row"),
                        H2(Class("bz-my-label"), Text(() => T(ChromeText.Progress))),
                        Span(Class("bz-my-percent"), Attr("data-my-shell", "percent"), Text(() => Int((int)done.Value) + "%"))),
                    new BzSlider
                    {
                        Value = done,
                        Min = 0,
                        Max = 100,
                        Step = 5,
                        AriaLabel = T(ChromeText.Progress),
                        AriaValueText = v => Int((int)v) + "%",
                        OnValueCommit = v =>
                        {
                            my.SetProgress(id, v[0] / 100.0);
                            Sync();
                        },
                    },
                    Div(Class("bz-my-actions"),
                        new BzButton
                        {
                            Variant = ButtonVariant.Outline,
                            Disabled = new Prop<bool>(() => done.Value > 0),
                            OnClick = () =>
                            {
                                my.Start(id);
                                Sync();
                                Say(T(ChromeText.MyStarted));
                            },
                            Attributes = [Class("bz-my-touch bz-my-grow"), Attr("data-my-shell", "start")],
                            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.PlayerPlay }, Span(Text(() => T(ChromeText.MyStart))) }),
                        },
                        new BzButton
                        {
                            Variant = ButtonVariant.Default,
                            Disabled = new Prop<bool>(() => done.Value >= 100),
                            OnClick = () =>
                            {
                                my.Finish(id);
                                Sync();
                                Say(T(ChromeText.Done));
                            },
                            Attributes = [Class("bz-my-touch bz-my-grow"), Attr("data-my-shell", "done")],
                            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.CircleCheck }, Span(Text(() => T(ChromeText.Done))) }),
                        }))
                : Spread(),
            // A note for the planner.
            El("section", Class("bz-my-section"),
                Label(Class("bz-my-label"), Attr("for", noteId), Text(() => T(ChromeText.MyNote))),
                El("textarea", Id(noteId), Class("bz-my-field bz-my-textarea"), Attr("data-my-shell", "note"), Attr("rows", "3"),
                    Attr("placeholder", () => T(ChromeText.MyNoteHint)),
                    Html.Value(() => note.Value),
                    OnInput(ev => note.Value = ev.Value ?? "")),
                Div(Class("bz-my-actions"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ButtonSize.Sm,
                        OnClick = () =>
                        {
                            my.SaveNote(id, note.Peek());
                            my.Refresh();
                            Say(T(ChromeText.MyNoteSaved));
                            ToastService.Show(T(ChromeText.MyNoteSaved));
                        },
                        Attributes = [Class("bz-my-touch"), Attr("data-my-shell", "save-note")],
                        ChildContent = new Slot(() => Text(T(ChromeText.Save))),
                    })),
            // Ask to swap or hand it over.
            El("section", Class("bz-my-section"), Attr("data-my-shell", "swap"),
                H2(Class("bz-my-label"), Text(() => T(ChromeText.MyAskSwap))),
                Each(
                    () => Requests.SwapState(id) is MyRequestState.Pending or MyRequestState.Approved ? new[] { Requests.SwapState(id) } : Array.Empty<MyRequestState>(),
                    s => StateName(s),
                    s => Div(Class("bz-my-row"), Attr("data-my-shell", "swap-state"), StateBadge(Timeline, s))),
                When(
                    () => Requests.SwapState(id) is not (MyRequestState.Pending or MyRequestState.Approved),
                    () => Div(
                        Class("bz-my-swap"),
                        Label(Class("bz-my-sublabel"), Attr("for", swapId), Text(() => T(ChromeText.MySwapWith))),
                        El("select", Id(swapId), Class("bz-my-field"), Attr("data-my-shell", "swap-with"),
                            OnChange(ev => swapWith.Value = int.TryParse(ev.Value, out var v) ? v : -1),
                            El("option", Attr("value", "-1"), T(ChromeText.MyAnyone)),
                            Spread(people.Select(x => (Content)El("option", Attr("value", Int(x.i)), x.r.Name)).ToArray())),
                        El("input", Class("bz-my-field"), Attr("type", "text"), Attr("data-my-shell", "swap-note"),
                            Attr("aria-label", () => T(ChromeText.MyNote)), Attr("placeholder", () => T(ChromeText.MyNote)),
                            OnInput(ev => swapNote.Value = ev.Value ?? "")),
                        new BzButton
                        {
                            Variant = ButtonVariant.Outline,
                            OnClick = () =>
                            {
                                Requests.AskSwap(person, id, swapWith.Peek(), swapNote.Peek());
                                my.Refresh();
                                Say(T(ChromeText.MyRequestSent));
                                ToastService.Show(T(ChromeText.MyRequestSent));
                            },
                            Attributes = [Class("bz-my-touch"), Attr("data-my-shell", "send-swap")],
                            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Send }, Span(Text(() => T(ChromeText.MySendRequest))) }),
                        }))),
            // The calendar file.
            CalendarFile is { } file
                ? new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    OnClick = () =>
                    {
                        if (file(person, id) is { } ics)
                        {
                            try
                            {
                                MyShellJs.Download(SafeName(Timeline.Schedule.Events[id].Name) + ".ics", "text/calendar", ics);
                            }
                            catch (Exception)
                            {
                                // Not in a browser.
                            }
                        }
                    },
                    Attributes = [Class("bz-my-touch bz-my-ics"), Attr("data-my-shell", "ics")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.CalendarDown }, Span(Text(() => T(ChromeText.MyAddToCalendar))) }),
                }.Render()
                : Spread());
    }

    private string MarkText(MyScheduleModel my, int id)
    {
        if (my.MarkOf(id) is not { } c)
        {
            return "";
        }

        return c.Kind switch
        {
            MyChangeKind.Moved => my.Word(MyText.Moved) + (c.OldStart is { } was ? " · " + Timeline.F(ChromeText.AskWas, Timeline.Locale.DateAndTime(was)) : ""),
            MyChangeKind.Removed => my.Word(MyText.Removed),
            _ => my.Word(MyText.New),
        };
    }

    private Node TimeOffSheet(MyScheduleModel my, int person)
    {
        var first = new Signal<string>(TimeText.Iso(my.Today.AddDays(7)));
        var last = new Signal<string>(TimeText.Iso(my.Today.AddDays(7)));
        var reason = new Signal<string>("");
        Node DateField(string part, ChromeText label, Signal<string> value)
        {
            var id = _key + "-" + part;
            return Div(Class("bz-my-section"),
                Label(Class("bz-my-label"), Attr("for", id), Text(() => T(label))),
                El("input", Id(id), Class("bz-my-field"), Attr("type", "date"), Attr("data-my-shell", part),
                    Html.Value(() => value.Value), OnInput(ev => value.Value = ev.Value ?? ""), OnChange(ev => value.Value = ev.Value ?? "")));
        }

        var reasonId = _key + "-reason";
        return Sheet(
            "time-off",
            () => T(ChromeText.MyAskTimeOff),
            Div(Class("bz-my-two"), DateField("off-first", ChromeText.MyFirstDay, first), DateField("off-last", ChromeText.MyLastDay, last)),
            Div(Class("bz-my-section"),
                Label(Class("bz-my-label"), Attr("for", reasonId), Text(() => T(ChromeText.MyReason))),
                El("input", Id(reasonId), Class("bz-my-field"), Attr("type", "text"), Attr("data-my-shell", "off-reason"),
                    Attr("placeholder", () => T(ChromeText.MyReasonHint)), OnInput(ev => reason.Value = ev.Value ?? ""))),
            Div(Class("bz-my-actions bz-my-sheet-foot"),
                new BzButton
                {
                    Variant = ButtonVariant.Default,
                    Disabled = new Prop<bool>(() => !DateTime.TryParse(first.Value, out _) || !DateTime.TryParse(last.Value, out _)),
                    OnClick = () =>
                    {
                        if (DateTime.TryParse(first.Peek(), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var a)
                            && DateTime.TryParse(last.Peek(), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var b))
                        {
                            my.AskTimeOff(a, b, reason.Peek());
                            my.Refresh();
                            CloseSheets();
                            SetTab(my, MyShellTab.Requests);
                            Say(T(ChromeText.MyRequestSent));
                            ToastService.Show(T(ChromeText.MyRequestSent));
                        }
                    },
                    Attributes = [Class("bz-my-touch bz-my-grow"), Attr("data-my-shell", "send-off")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Send }, Span(Text(() => T(ChromeText.MySendRequest))) }),
                }));
    }

    private Node BellSheet(MyScheduleModel my) => Sheet(
        "bell",
        () => my.Changes().Count > 0 ? F(ChromeText.MyBell, Int(my.Changes().Count)) : T(ChromeText.MyNothingNew),
        Each(() => my.Changes(), c => c.Key + ":" + c.Kind, c => Div(
            Class("bz-my-change"),
            Attr("data-my-shell", "change"),
            Attr("data-kind", c.Kind.ToString().ToLowerInvariant()),
            Div(Class("bz-my-change-text"),
                P(Class("bz-my-change-name"), c.Name),
                P(Class("bz-my-change-kind"), c.Kind switch
                {
                    MyChangeKind.Moved => my.Word(MyText.Moved) + (c.OldStart is { } was ? " · " + Timeline.F(ChromeText.AskWas, Timeline.Locale.DateAndTime(was)) : ""),
                    MyChangeKind.Removed => my.Word(MyText.Removed),
                    _ => my.Word(MyText.New),
                })),
            new BzButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ButtonSize.Sm,
                OnClick = () =>
                {
                    if (c.Kind == MyChangeKind.Removed)
                    {
                        my.Forget(c.Key);
                    }
                    else
                    {
                        my.Acknowledge(c.EventId);
                    }

                    Say(T(ChromeText.MyAcknowledge));
                },
                Attributes = [Class("bz-my-touch"), Attr("data-my-shell", "ack-change")],
                ChildContent = new Slot(() => Text(T(ChromeText.MyAcknowledge))),
            })),
        When(() => my.Changes().Count == 0, () => P(Class("bz-my-empty"), Text(() => T(ChromeText.MyNothingNew)))),
        When(() => my.Changes().Count > 1, () => Div(Class("bz-my-actions bz-my-sheet-foot"), new BzButton
        {
            Variant = ButtonVariant.Outline,
            OnClick = () => my.MarkSeen(),
            Attributes = [Class("bz-my-touch bz-my-grow"), Attr("data-my-shell", "seen-all")],
            ChildContent = new Slot(() => Text(() => my.Word(MyText.MarkAllSeen))),
        })));

    // ---- helpers ---------------------------------------------------------------------------------------------------------

    /// <summary>Fetches again (<see cref="OnRefresh"/>), reads the requests again and says so.</summary>
    public async Task Refresh()
    {
        if (OnRefresh is { } refresh)
        {
            await refresh();
        }

        _model.Peek()?.Refresh();
        Say(T(ChromeText.MyUpToDate));
        ToastService.Show(T(ChromeText.MyUpToDate), new ToastOptions { Duration = TimeSpan.FromSeconds(3) });
    }

    private void Say(string text)
    {
        _said.Value = "";
        _said.Value = text;
    }

    private void FocusLater(string selector)
    {
        if (_marker is null)
        {
            return;
        }

        try
        {
            MyShellJs.FocusIn(_marker, selector);
        }
        catch (Exception)
        {
            // Not in a browser.
        }
    }

    private Node IconButton(string label, Icon icon, string part, Action click, string cls) => new BzButton
    {
        Variant = ButtonVariant.Ghost,
        Size = ButtonSize.Icon,
        OnClick = click,
        Attributes = [Class(cls), Attr("data-my-shell", part), Attr("aria-label", label), Attr("title", label)],
        ChildContent = new Slot(() => new BzIcon { Icon = icon }),
    }.Render();

    private static string TabName(MyShellTab t) => t switch { MyShellTab.Week => "week", MyShellTab.Month => "month", MyShellTab.Requests => "requests", _ => "today" };

    private static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? "·" : parts.Length == 1 ? parts[0][..1] : parts[0][..1] + parts[^1][..1];
    }

    private static string SafeName(string name)
    {
        var chars = name.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-').ToArray();
        var s = new string(chars).Trim('-');
        return s.Length == 0 ? "event" : s;
    }

    internal static string Int(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
