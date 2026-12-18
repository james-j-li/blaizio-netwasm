using System.Globalization;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>The full editor's glyphs: one per section, from Blaizio's own set (people and history drawn here in the same stroke).</summary>
internal static class EventDialogIcons
{
    public static readonly Icon Users = new("<path d=\"M5 7a4 4 0 1 0 8 0a4 4 0 1 0 -8 0\" /><path d=\"M3 21v-2a4 4 0 0 1 4 -4h4a4 4 0 0 1 4 4v2\" /><path d=\"M16 3.13a4 4 0 0 1 0 7.75\" /><path d=\"M21 21v-2a4 4 0 0 0 -3 -3.85\" />", IconKind.Outline);

    public static readonly Icon History = new("<path d=\"M12 8l0 4l2 2\" /><path d=\"M3.05 11a9 9 0 1 1 .5 4m-.5 5v-5h5\" />", IconKind.Outline);

    public static readonly Icon Alert = BzGlyphs.AlertCircle;

    public static readonly Icon Dots = BzGlyphs.Dots;

    public static Icon Of(EventDialogSection s) => s switch
    {
        EventDialogSection.Details => BzGlyphs.Pencil,
        EventDialogSection.Time => BzGlyphs.Clock,
        EventDialogSection.People => Users,
        EventDialogSection.Rules => BzGlyphs.Shield,
        EventDialogSection.Links => BzGlyphs.Link,
        EventDialogSection.Checklist => BzGlyphs.ListCheck,
        EventDialogSection.Notes => BzGlyphs.Paperclip,
        EventDialogSection.Activity => History,
        _ => BzGlyphs.Adjustments,
    };
}

/// <summary>The full editor's sections (<see cref="BzSchedulerEventDialog"/>), each over the draft.</summary>
internal static class EventDialogSections
{
    public static Content Body(EventDialogContext c, EventDialogSection s, Action<EventDialogSection, string?> goTo) => s switch
    {
        EventDialogSection.Details => Details(c),
        EventDialogSection.Time => Time(c),
        EventDialogSection.People => People(c),
        EventDialogSection.Rules => Rules(c),
        EventDialogSection.Links => Links(c),
        EventDialogSection.Checklist => Checklist(c),
        EventDialogSection.Notes => Notes(c),
        EventDialogSection.Activity => Activity(c),
        _ => Fields(c, inDetails: false),
    };

    // ---- words and dates in the timeline's language ----------------------------------------------------------------

    public static string Day(TimelineModel m, DateTime d)
    {
        var l = m.Locale;
        return l.ShortDays[(int)d.DayOfWeek] + " " + l.DayMonthPattern
            .Replace("{d}", d.Day.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{m}", l.ShortMonths[d.Month - 1], StringComparison.Ordinal);
    }

    /// <summary>The timeline's "now" (its Now option, else the clock).</summary>
    public static DateTime Now(TimelineModel m) => m.Options.Now?.Invoke() ?? TimelineModel.LocalNow();

    public static string Clock(TimelineModel m, DateTime t)
    {
        var l = m.Locale;
        if (l.Clock24)
        {
            return t.ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        var h = t.Hour % 12 == 0 ? 12 : t.Hour % 12;
        return h.ToString(CultureInfo.InvariantCulture) + ":" + t.ToString("mm", CultureInfo.InvariantCulture) + " " + l.AmPm[t.Hour < 12 ? 0 : 1];
    }

    public static string Range(TimelineModel m, DateTime start, DateTime end, bool milestone)
    {
        if (milestone || end <= start)
        {
            return Day(m, start) + " " + Clock(m, start);
        }

        return start.Date == end.Date
            ? Day(m, start) + " " + Clock(m, start) + "–" + Clock(m, end)
            : Day(m, start) + " " + Clock(m, start) + " – " + Day(m, end) + " " + Clock(m, end);
    }

    public static string Hours(TimelineModel m, double h) =>
        m.F(ChromeText.HoursValue, Math.Round(h, 2).ToString("0.##", CultureInfo.InvariantCulture));

    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant(),
            _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant(),
        };
    }

    public static IReadOnlyList<EventTypeOption> Types(EventDialogContext c) => c.O.Types ??
    [
        new EventTypeOption("task", c.M.T(ChromeText.TypeTask)),
        new EventTypeOption("meeting", c.M.T(ChromeText.TypeMeeting), 2),
        new EventTypeOption("shift", c.M.T(ChromeText.TypeShift), 4),
        new EventTypeOption("milestone", c.M.T(ChromeText.Milestone), 6),
    ];

    private static string ResourceName(TimelineModel m, int id) =>
        id >= 0 && id < m.Schedule.Resources.Count ? m.Schedule.Resources[id].Name : "?";

    // ---- a labelled field ------------------------------------------------------------------------------------------

    /// <summary>
    /// A field: its label, the control (given the attributes that tie it to the label, the hint and the message), a hint and
    /// the message, shown once the field was left or Save was pressed.
    /// </summary>
    public static Node Field(EventDialogContext c, string key, Func<string> label, Func<Content[], Content> control, Func<string?>? error = null,
        Func<string?>? hint = null, string? cls = null)
    {
        var id = c.Id(key);
        string? Shown() => error is null ? null : c.Tried.Value || c.Touched(key) ? error() : null;
        var described = hint is null ? id + "-error" : id + "-hint " + id + "-error";
        Content[] attrs =
        [
            Id(id),
            Attr("data-ed-field", key),
            Attr("aria-labelledby", id + "-label"),
            Attr("aria-describedby", described),
            Attr("aria-invalid", () => Shown() is null ? null : "true"),
        ];
        return Div(
            Class(cls is null ? "bz-ed-field" : "bz-ed-field " + cls),
            Attr("data-ed-wrap", key),
            Attr("data-invalid", () => Shown() is null ? null : "true"),
            On("focusout", () => c.Touch(key)),
            Label(Id(id + "-label"), Attr("for", id), Class("bz-ed-label"), Text(label)),
            control(attrs),
            hint is null ? Spread() : P(Id(id + "-hint"), Class("bz-ed-hint"), Attr("hidden", () => hint() is null ? "" : null), Text(() => hint() ?? "")),
            P(Id(id + "-error"), Class("bz-ed-error"), Attr("aria-live", "polite"), Attr("data-ed-error-of", key), Attr("hidden", () => Shown() is null ? "" : null),
                new BzIcon { Icon = BzGlyphs.AlertCircle, Attributes = [Class("bz-ed-error-icon")] },
                Span(Text(() => Shown() ?? ""))));
    }

    /// <summary>A switch with its label and a line under it.</summary>
    private static Node Toggle(EventDialogContext c, string key, Func<string> label, Signal<bool> value, Func<string>? hint = null, Action? changed = null, Func<bool>? disabled = null)
    {
        var id = c.Id(key);
        return Div(
            Class("bz-ed-toggle"),
            Attr("data-ed-wrap", key),
            Div(
                Class("bz-ed-toggle-text"),
                Label(Id(id + "-label"), Class("bz-ed-label"), Attr("for", id), Text(label)),
                hint is null ? Spread() : P(Id(id + "-hint"), Class("bz-ed-hint"), Text(hint))),
            new BzSwitch
            {
                Checked = value,
                OnCheckedChange = _ => changed?.Invoke(),
                Disabled = new Prop<bool>(() => disabled?.Invoke() == true),
                AriaLabelledBy = id + "-label",
                Attributes = [Id(id), Attr("data-ed-field", key), hint is null ? Spread() : Attr("aria-describedby", id + "-hint")],
            });
    }

    private static Node Choice(TimelineModel m, Signal<string?> value, IReadOnlyList<(string Value, Func<string> Text)> items, Content[] attrs, Action<string?>? changed = null) =>
        new BzSelect
        {
            Value = value,
            OnValueChange = v => changed?.Invoke(v),
            ChildContent = new Slot(() => new Content[]
            {
                new BzSelectTrigger
                {
                    Size = SelectTriggerSize.Sm,
                    Attributes = [Class("bz-ed-select"), .. attrs],
                    ChildContent = new Slot(() => new BzSelectValue()),
                },
                new BzSelectContent
                {
                    Attributes = [m.Dir(), m.Lang(), Class("bz-ed-select-list")],
                    ChildContent = new Slot(() => items.Select(i => (Content)new BzSelectItem
                    {
                        Value = i.Value,
                        Attributes = [Attr("data-value", i.Value)],
                        ChildContent = new Slot(() => Text(i.Text)),
                    }).ToArray()),
                },
            }),
        }.Render();

    private static Node Group(string key, Func<string> title, params Content[] body) => Div(
        Class("bz-ed-group"),
        Attr("data-ed-group", key),
        Attr("role", "group"),
        Attr("aria-labelledby", "bz-ed-group-" + key),
        Div(Attr("role", "heading"), Attr("aria-level", "4"), Id("bz-ed-group-" + key), Class("bz-ed-group-title"), Text(title)),
        Div([Class("bz-ed-group-body"), .. body]));

    private static Node Empty(Func<string> text, Icon icon, string key) => Div(
        Class("bz-ed-empty"),
        Attr("data-ed-empty", key),
        new BzIcon { Icon = icon, Attributes = [Class("bz-ed-empty-icon")] },
        Span(Text(text)));

    // ---- Details ---------------------------------------------------------------------------------------------------

    private static Node Details(EventDialogContext c)
    {
        var m = c.M;
        var d = c.D;
        var types = Types(c);
        var tagSearch = new Signal<string>("");
        return Div(
            Class("bz-ed-stack"),
            Field(c, "name", () => m.T(ChromeText.Name), a => new BzInputText
            {
                Value = d.Name,
                Required = true,
                MaxLength = 200,
                Attributes = [.. a, Attr("autocomplete", "off"), Class("bz-ed-name")],
            }, d.NameError),
            Div(
                Class("bz-ed-row bz-ed-row-2"),
                Field(c, "type", () => m.T(ChromeText.EventType), a => Choice(m, d.Type, [.. types.Select(t => (t.Key, (Func<string>)(() => t.Label)))], a,
                    v => d.TypeChanged(types.FirstOrDefault(t => t.Key == v)?.Colour))),
                Field(c, "status", () => m.T(ChromeText.Status), a => Choice(m, d.Status,
                [
                    ("todo", () => m.T(ChromeText.StatusTodo)),
                    ("doing", () => m.T(ChromeText.StatusDoing)),
                    ("done", () => m.T(ChromeText.StatusDone)),
                    ("blocked", () => m.T(ChromeText.StatusBlocked)),
                ], a, v =>
                {
                    if (v == "done" && d.Percent.Peek() < 100)
                    {
                        d.Percent.Value = 100;
                    }
                }))),
            Colours(c),
            Field(c, "percent", () => m.T(ChromeText.PercentDone), a => Div(
                Class("bz-ed-percent"),
                new BzSlider
                {
                    Value = d.Percent,
                    Min = 0,
                    Max = 100,
                    Step = 5,
                    AriaLabel = m.T(ChromeText.PercentDone),
                    AriaValueText = v => v.ToString("0", CultureInfo.InvariantCulture) + "%",
                    Attributes = [Class("bz-ed-percent-slider"), Attr("data-ed", "percent-slider")],
                },
                new BzInputNumber<double>
                {
                    Value = d.Percent,
                    Min = 0,
                    Max = 100,
                    Step = 5,
                    LargeStep = 25,
                    Buttons = false,
                    FieldClass = "bz-ed-percent-number",
                    InputAttributes = a,
                },
                Span(Class("bz-ed-unit"), Attr("aria-hidden", "true"), "%")), d.PercentError,
                () => d.ChecklistDrives.Value ? m.T(ChromeText.ChecklistDrives) : null),
            Div(
                Class("bz-ed-row bz-ed-row-2"),
                Field(c, "priority", () => m.T(ChromeText.Priority), a => Choice(m, d.Priority,
                [
                    ("low", () => m.T(ChromeText.PriorityLow)),
                    ("normal", () => m.T(ChromeText.PriorityNormal)),
                    ("high", () => m.T(ChromeText.PriorityHigh)),
                    ("urgent", () => m.T(ChromeText.PriorityUrgent)),
                ], a)),
                Field(c, "location", () => m.T(ChromeText.Location), a => new BzInputText
                {
                    Value = d.Location,
                    MaxLength = 300,
                    Placeholder = m.T(ChromeText.LocationHint),
                    Attributes = [.. a, Attr("autocomplete", "off")],
                })),
            Field(c, "tags", () => m.T(ChromeText.Tags), a => Div(
                Class("bz-ed-tags"),
                new BzInputTags
                {
                    Values = d.Tags,
                    Search = tagSearch,
                    Placeholder = m.T(ChromeText.TagsPlaceholder),
                    Label = m.T(ChromeText.Tags),
                    InputAttributes = a,
                },
                Div(
                    Class("bz-ed-tag-suggestions"),
                    Attr("data-ed", "tag-suggestions"),
                    Each(() => TagSuggestions(c, tagSearch.Value, d.Tags.Value), t => t, t => Button(
                        Type("button"),
                        Class("bz-ed-chip"),
                        Attr("data-ed-tag", t.Text),
                        OnClick(() =>
                        {
                            if (!d.Tags.Peek().Contains(t.Text))
                            {
                                d.Tags.Value = [.. d.Tags.Peek(), t.Text];
                            }

                            tagSearch.Value = "";
                        }),
                        new BzIcon { Icon = t.Create ? BzGlyphs.Plus : BzGlyphs.Tag, Attributes = [Class("bz-ed-chip-icon")] },
                        Span(t.Create ? m.F(ChromeText.CreateTag, t.Text) : t.Text))))),
                () => null),
            Field(c, "description", () => m.T(ChromeText.Description), a => new BzRichTextEditor
            {
                Markdown = d.Description,
                Placeholder = m.T(ChromeText.DescriptionPlaceholder),
                AriaLabel = m.T(ChromeText.Description),
                MinHeight = "7rem",
                Attributes = [Class("bz-ed-description"), Attr("data-ed-field", "description")],
            }),
            Fields(c, inDetails: true));
    }

    private sealed record TagOption(string Text, bool Create);

    // Tags the store knows (most used first) that match what is typed, then "Create" for new text.
    private static IReadOnlyList<TagOption> TagSuggestions(EventDialogContext c, string typed, IReadOnlyList<string> have)
    {
        var q = typed.Trim();
        var known = c.O.Store.AllTags()
            .Where(t => !have.Contains(t, StringComparer.OrdinalIgnoreCase) && (q.Length == 0 || t.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .Take(6)
            .Select(t => new TagOption(t, false))
            .ToList();
        if (q.Length > 0 && !known.Any(t => string.Equals(t.Text, q, StringComparison.OrdinalIgnoreCase)) && !have.Contains(q, StringComparer.OrdinalIgnoreCase))
        {
            known.Add(new TagOption(q, true));
        }

        return known;
    }

    private static Node Colours(EventDialogContext c)
    {
        var m = c.M;
        var d = c.D;
        var id = c.Id("colour");
        var keys = new[] { "auto", "0", "1", "2", "3", "4", "5", "6", "7" };
        return Div(
            Class("bz-ed-field"),
            Div(Id(id + "-label"), Class("bz-ed-label"), Text(() => m.T(ChromeText.Colour))),
            Div([
                Class("bz-ed-swatches"),
                Attr("role", "radiogroup"),
                Attr("aria-labelledby", id + "-label"),
                Attr("data-ed-field", "colour"),
                OnKeyDown(e =>
                {
                    var at = Array.IndexOf(keys, d.Colour.Peek() ?? "auto");
                    var rtl = m.Locale.Direction == TimelineDirection.Rtl;
                    var step = e.Key switch
                    {
                        "ArrowRight" => rtl ? -1 : 1,
                        "ArrowLeft" => rtl ? 1 : -1,
                        "ArrowDown" => 1,
                        "ArrowUp" => -1,
                        _ => 0,
                    };
                    if (step != 0)
                    {
                        d.Colour.Value = keys[(at + step + keys.Length) % keys.Length];
                        Timers.After(1, () => c.Focus("[data-ed-swatch][aria-checked=true]"));
                    }
                }),
                .. keys.Select(k => (Content)Button(
                    Type("button"),
                    Class(k == "auto" ? "bz-ed-swatch bz-ed-swatch-auto" : "bz-ed-swatch"),
                    Attr("role", "radio"),
                    Attr("data-ed-swatch", k),
                    Attr("aria-checked", () => (d.Colour.Value ?? "auto") == k ? "true" : "false"),
                    Attr("tabindex", () => (d.Colour.Value ?? "auto") == k ? "0" : "-1"),
                    Attr("aria-label", () => k == "auto" ? m.T(ChromeText.ColourAuto) : m.F(ChromeText.ColourN, (int.Parse(k, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture))),
                    Attr("title", () => k == "auto" ? m.T(ChromeText.ColourAuto) : m.F(ChromeText.ColourN, (int.Parse(k, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture))),
                    k == "auto" ? Style(() => "--bz-ed-swatch:" + c.AutoColourVar()) : Style("--bz-ed-swatch:var(--tl-step-" + k + ")"),
                    OnClick(() => d.Colour.Value = k),
                    Span(Class("bz-ed-swatch-fill"), Attr("aria-hidden", "true")),
                    new BzIcon { Icon = BzGlyphs.Check, Attributes = [Class("bz-ed-swatch-check")] }))]));
    }

    // ---- custom fields ---------------------------------------------------------------------------------------------

    private static Content Fields(EventDialogContext c, bool inDetails)
    {
        var fields = c.O.Fields.Where(f => f.InDetails == inDetails).ToList();
        if (fields.Count == 0)
        {
            return Spread();
        }

        return Div([Class(inDetails ? "bz-ed-stack bz-ed-custom-in-details" : "bz-ed-stack bz-ed-custom"), .. fields.Select(f => (Content)CustomField(c, f))]);
    }

    private static Node CustomField(EventDialogContext c, EventField f)
    {
        var m = c.M;
        var d = c.D;
        var value = d.FieldValues[f.Key];
        var key = "field-" + f.Key;
        Func<string> label = () => f.Required ? f.Label + " *" : f.Label;
        Func<string?> error = () => d.FieldError(f);
        Func<string?>? hint = f.Hint is null ? null : () => f.Hint;
        switch (f.Kind)
        {
            case EventFieldKind.Number:
                var number = new Signal<double>(double.TryParse(value.Peek(), NumberStyles.Float, CultureInfo.InvariantCulture, out var n0) ? n0 : 0);
                var empty = value.Peek() is null or "";
                return Field(c, key, label, a => new BzInputNumber<double>
                {
                    Value = number,
                    DefaultValue = number.Peek(),
                    Min = f.Min,
                    Max = f.Max,
                    Placeholder = empty ? "" : null,
                    OnValueChange = v => value.Value = double.IsNaN(v) ? null : v.ToString(CultureInfo.InvariantCulture),
                    InputAttributes = a,
                }, error, hint);
            case EventFieldKind.Select:
                return Field(c, key, label, a => Choice(m, value, [.. (f.Options ?? []).Select(o => (o.Value, (Func<string>)(() => o.Label)))], a), error, hint);
            case EventFieldKind.Date:
                var date = new Signal<DateTime?>(DateTime.TryParse(value.Peek(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d0) ? d0 : null);
                return Field(c, key, label, a => new BzInputDate
                {
                    Value = date,
                    ShowCalendar = true,
                    OnValueChange = v => value.Value = v?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    InputAttributes = a,
                }, error, hint);
            case EventFieldKind.Switch:
                var on = new Signal<bool>(value.Peek() == "true");
                return Toggle(c, key, label, on, f.Hint is null ? null : () => f.Hint!, () => value.Value = on.Peek() ? "true" : "false");
            case EventFieldKind.Custom when f.Render is not null:
                return Field(c, key, label, a => Div([Class("bz-ed-custom-render"), .. a, f.Render(value)]), error, hint);
            default:
                var text = new Signal<string>(value.Peek() ?? "");
                return Field(c, key, label, a => new BzInputText
                {
                    Value = text,
                    OnValueChange = v => value.Value = v,
                    MaxLength = f.Max is double max ? (int)max : null,
                    Attributes = [.. a, Attr("autocomplete", "off")],
                }, error, hint);
        }
    }

    // ---- Time ------------------------------------------------------------------------------------------------------

    private static Node Time(EventDialogContext c)
    {
        var m = c.M;
        var d = c.D;
        Node When(string key, Func<string> label, Signal<DateTime?> date, Signal<TimeSpan?> time, Action changed, Func<string?>? error) =>
            Field(c, key, label, a => Div(
                Class("bz-ed-when"),
                new BzInputDate
                {
                    Value = date,
                    ShowCalendar = true,
                    OnValueChange = _ => changed(),
                    InputAttributes = [.. a, Attr("data-ed", key + "-date")],
                },
                Div(
                    Class("bz-ed-when-time"),
                    Attr("hidden", () => d.AllDay.Value ? "" : null),
                    new BzInputTime
                    {
                        Value = time,
                        HourCycle = m.Locale.Clock24 ? InputTimeHourCycle.TwentyFourHour : InputTimeHourCycle.TwelveHour,
                        MinuteStep = 15,
                        OnValueChange = _ => changed(),
                        AriaLabel = label(),
                        InputAttributes = [Attr("data-ed", key + "-time"), Attr("aria-label", label())],
                    })), error);

        var repeat = c.Sections.Count > 0
            ? Div([Class("bz-ed-repeat"), Attr("data-ed", "repeat"), .. c.Sections.Select(x => (Content)x.Body())])
            : d.IsNew && c.Part.Chrome.Parts.Any(p => p.GetType().Name.Contains("Repeat", StringComparison.Ordinal))
                ? P(Class("bz-ed-hint"), Attr("data-ed", "repeat-new"), Text(() => m.T(ChromeText.RepeatNewHint)))
                : Spread();

        return Div(
            Class("bz-ed-stack"),
            Div(
                Class("bz-ed-row bz-ed-row-2"),
                When("start", () => m.T(ChromeText.StartLabel), d.StartDate, d.StartTime, d.StartChanged, null),
                When("end", () => m.T(ChromeText.EndLabel), d.EndDate, d.EndTime, d.EndChanged, d.EndError)),
            P(
                Class("bz-ed-explain"),
                Attr("data-ed", "explanation"),
                Attr("role", "status"),
                Attr("hidden", () => d.Explanation.Value is null ? "" : null),
                new BzIcon { Icon = BzGlyphs.InfoCircle, Attributes = [Class("bz-ed-explain-icon")] },
                Span(Text(() => d.Explanation.Value ?? ""))),
            Div(
                Class("bz-ed-row bz-ed-row-2"),
                Field(c, "duration", () => m.T(ChromeText.Duration), a => Div(
                    Class("bz-ed-number-unit"),
                    new BzInputNumber<double>
                    {
                        Value = d.Hours,
                        Min = 0,
                        Step = 0.25,
                        LargeStep = 1,
                        OnValueChange = _ => d.HoursChanged(),
                        Disabled = d.IsMilestone,
                        InputAttributes = a,
                    },
                    Span(Class("bz-ed-unit"), Attr("aria-hidden", "true"), Text(() => m.T(ChromeText.Hours).ToLowerInvariant()))),
                    null, () => m.T(ChromeText.DurationHint)),
                Field(c, "effort", () => m.T(ChromeText.Effort), a => Div(
                    Class("bz-ed-number-unit"),
                    new BzInputNumber<double>
                    {
                        Value = d.Effort,
                        Min = 0,
                        Step = 0.25,
                        LargeStep = 1,
                        OnValueChange = _ => d.EffortChanged(),
                        Disabled = d.IsMilestone,
                        InputAttributes = a,
                    },
                    Span(Class("bz-ed-unit"), Attr("aria-hidden", "true"), Text(() => m.T(ChromeText.Hours).ToLowerInvariant()))),
                    null, () => m.T(ChromeText.EffortHint))),
            Toggle(c, "all-day", () => m.T(ChromeText.AllDay), d.AllDay, null, d.AllDayChanged),
            c.O.TimeZoneField is { } zone
                // The host's control brings its own label (the zone picker's "Time zone").
                ? Div(Class("bz-ed-field bz-ed-zone"), Attr("data-ed", "zone"), zone(m))
                : Spread(),
            Group("constraint", () => m.T(ChromeText.ConstraintLabel), Constraint(c)),
            Field(c, "deadline", () => m.T(ChromeText.DeadlineLabel), a => new BzInputDate
            {
                Value = d.Deadline,
                ShowCalendar = true,
                InputAttributes = a,
            }, null, () => m.T(ChromeText.DeadlineHint)),
            c.Sections.Count > 0 || d.IsNew ? Group("repeat", () => m.T(ChromeText.Repeat), repeat) : Spread());
    }

    private static Node Constraint(EventDialogContext c)
    {
        var m = c.M;
        var d = c.D;
        var options = new List<(string Key, ChromeText Label, ChromeText Hint)>
        {
            ("asap", ChromeText.ConstraintAsap, ChromeText.ConstraintAsapHint),
            ("snet", ChromeText.ConstraintSnet, ChromeText.ConstraintSnetHint),
            ("mso", ChromeText.ConstraintMso, ChromeText.ConstraintMsoHint),
        };
        if (d.Constraint.Peek() == "other")
        {
            options.Add(("other", ChromeText.ConstraintOther, ChromeText.ConstraintOther));
        }

        var keys = options.Select(o => o.Key).ToArray();
        return Div([
            Class("bz-ed-cards"),
            Attr("role", "radiogroup"),
            Attr("aria-labelledby", "bz-ed-group-constraint"),
            Attr("data-ed-field", "constraint"),
            OnKeyDown(e =>
            {
                var at = Array.IndexOf(keys, d.Constraint.Peek());
                var step = e.Key is "ArrowDown" or "ArrowRight" ? 1 : e.Key is "ArrowUp" or "ArrowLeft" ? -1 : 0;
                if (step != 0)
                {
                    d.Constraint.Value = keys[(at + step + keys.Length) % keys.Length];
                    Timers.After(1, () => c.Focus("[data-ed-constraint][aria-checked=true]"));
                }
            }),
            .. options.Select(o => (Content)Button(
                Type("button"),
                Class("bz-ed-card"),
                Attr("role", "radio"),
                Attr("data-ed-constraint", o.Key),
                Attr("aria-checked", () => d.Constraint.Value == o.Key ? "true" : "false"),
                Attr("tabindex", () => d.Constraint.Value == o.Key ? "0" : "-1"),
                OnClick(() => d.Constraint.Value = o.Key),
                Span(Class("bz-ed-card-dot"), Attr("aria-hidden", "true")),
                Span(
                    Class("bz-ed-card-text"),
                    Span(Class("bz-ed-card-title"), Text(() => m.T(o.Label))),
                    o.Key == "other" ? Spread() : Span(Class("bz-ed-card-hint"), Text(() => m.T(o.Hint))))))]);
    }

    // ---- People ----------------------------------------------------------------------------------------------------

    private static Node People(EventDialogContext c)
    {
        var m = c.M;
        var d = c.D;
        var s = m.Schedule;
        var search = new Signal<string?>("");
        var pick = new Signal<string?>(null);
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        var found = new Signal<IReadOnlyList<string>>(Array.Empty<string>());
        var slots = new Signal<IReadOnlyList<DateTime>?>(null);

        void Search(string? q)
        {
            var have = d.People.Peek().Select(p => p.ResourceId).ToHashSet();
            IEnumerable<EventPerson> people = c.O.PeopleLookup?.Invoke(q ?? "")
                ?? s.Resources.Where(r => !r.IsRemoved && (string.IsNullOrWhiteSpace(q) || r.Name.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)))
                    .Select(r => new EventPerson(r.Id, r.Name));
            map.Clear();
            var list = new List<string>();
            foreach (var p in people)
            {
                if (have.Contains(p.ResourceId) || p.ResourceId < 0 || p.ResourceId >= s.Resources.Count)
                {
                    continue;
                }

                var key = p.Detail is { Length: > 0 } detail ? p.Name + " · " + detail : p.Name;
                while (map.ContainsKey(key))
                {
                    key += " ";
                }

                map[key] = p.ResourceId;
                list.Add(key);
                if (list.Count >= 30)
                {
                    break;
                }
            }

            found.Value = list;
        }

        void Add(string? key)
        {
            if (key is null || !map.TryGetValue(key, out var rid))
            {
                return;
            }

            if (!d.People.Peek().Any(p => p.ResourceId == rid))
            {
                d.People.Value = [.. d.People.Peek(), new PersonRow(d.NextKey(), rid, 100)];
                d.UnitsChanged();
                slots.Value = null;
            }

            Timers.After(1, () =>
            {
                pick.Value = null;
                search.Value = "";
            });
        }

        return Div(
            Class("bz-ed-stack"),
            Group("people", () => m.T(ChromeText.AssignedPeople),
                Div(
                    Class("bz-ed-people"),
                    Attr("data-ed-field", "people"),
                    Each(() => d.People.Value, p => p.Key, p => PersonView(c, p, slots))),
                new BzCombobox<string>
                {
                    Items = found,
                    Value = pick,
                    Search = search,
                    ShouldFilter = false,
                    Label = m.T(ChromeText.AddPerson),
                    OnOpenChange = open =>
                    {
                        if (open)
                        {
                            Search(search.Peek());
                        }
                    },
                    OnSearchChange = Search,
                    OnValueChange = Add,
                    Attributes = [Class("bz-ed-add")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzComboboxInput
                        {
                            Placeholder = m.T(ChromeText.FindPerson),
                            Attributes = [Attr("data-ed", "add-person"), Attr("aria-label", m.T(ChromeText.AddPerson))],
                        },
                        new BzComboboxContent
                        {
                            Attributes = [Attr("data-ed", "person-options"), m.Dir(), m.Lang()],
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzComboboxEmpty { ChildContent = new Slot(() => Text(() => m.T(ChromeText.NoPersonMatch))) },
                                new BzComboboxList<string>
                                {
                                    ChildContent = new Slot<string>(k => new BzComboboxItem<string> { Value = k, ChildContent = new Slot(() => k.TrimEnd()) }),
                                },
                            }),
                        },
                    }),
                },
                Toggle(c, "effort-driven", () => m.T(ChromeText.EffortDriven), d.EffortDriven, () => m.T(ChromeText.EffortHint), d.UnitsChanged)),
            Group("free-time", () => m.T(ChromeText.FindFreeTime),
                P(Class("bz-ed-hint"), Text(() =>
                {
                    _ = d.Hours.Value;
                    return m.F(ChromeText.FreeTimeHint, Hours(m, d.DurationValue.TotalHours));
                })),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => slots.Value = FreeTimes(c, 5),
                    Disabled = new Prop<bool>(() => d.People.Value.Count == 0),
                    Attributes = [Attr("data-ed", "find-free"), Class("bz-ed-find")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Search }, Span(Text(() => m.T(ChromeText.FindFreeTime))) }),
                },
                Div(
                    Class("bz-ed-slots"),
                    Attr("data-ed", "slots"),
                    Attr("aria-live", "polite"),
                    Each(() => slots.Value is null ? [] : slots.Value.Count == 0 ? new[] { DateTime.MinValue } : slots.Value.ToArray(), t => t, t => t == DateTime.MinValue
                        ? Empty(() => m.T(ChromeText.NoFreeTime), BzGlyphs.Clock, "slots")
                        : Div(
                            Class("bz-ed-slot"),
                            Attr("data-ed-slot", t.ToString("s", CultureInfo.InvariantCulture)),
                            Span(Class("bz-ed-slot-text"), Text(() => Range(m, s.ToDisplay(t), s.ToDisplay(SchedulerEventTime.EndOf(d.Calendar, t, d.DurationValue)), d.IsMilestone))),
                            new BzButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ButtonSize.Sm,
                                OnClick = () =>
                                {
                                    d.UseStart(t);
                                    slots.Value = null;
                                },
                                Attributes = [Attr("data-ed", "use-slot")],
                                ChildContent = new Slot(() => Text(() => m.T(ChromeText.UseThisTime))),
                            })))));
    }

    private static Node PersonView(EventDialogContext c, PersonRow p, Signal<IReadOnlyList<DateTime>?> slots)
    {
        var m = c.M;
        var d = c.D;
        var name = ResourceName(m, p.ResourceId);
        var unitsKey = "units-" + p.Key.ToString(CultureInfo.InvariantCulture);
        var avatar = c.O.AvatarOf?.Invoke(p.ResourceId);
        return Div(
            Class("bz-ed-person"),
            Attr("data-ed-person", p.ResourceId.ToString(CultureInfo.InvariantCulture)),
            new BzAvatar
            {
                Size = AvatarSize.Sm,
                Attributes = [Class("bz-ed-avatar"), Style("--bz-ed-avatar:var(--tl-step-" + (p.ResourceId & 7).ToString(CultureInfo.InvariantCulture) + ")")],
                ChildContent = new Slot(() => new Content[]
                {
                    avatar is null ? Spread() : new BzAvatarImage { Src = avatar, Alt = "" },
                    new BzAvatarFallback { ChildContent = new Slot(() => Initials(name)) },
                }),
            },
            Div(
                Class("bz-ed-person-main"),
                Span(Class("bz-ed-person-name"), Attr("title", name), name),
                P(
                    Class("bz-ed-load"),
                    Attr("data-ed", "load-hint"),
                    Attr("data-over", () => Load(c, p).Over ? "true" : null),
                    Text(() => Load(c, p).Text))),
            Div(
                Class("bz-ed-person-units"),
                Label(Class("bz-scheduler-sr"), Attr("for", c.Id(unitsKey)), Text(() => m.T(ChromeText.Units) + ": " + name)),
                new BzInputNumber<double>
                {
                    Value = p.Percent,
                    Min = 1,
                    Max = 1000,
                    Step = 25,
                    LargeStep = 50,
                    Buttons = false,
                    OnValueChange = _ =>
                    {
                        d.UnitsChanged();
                        slots.Value = null;
                    },
                    FieldClass = "bz-ed-units",
                    InputAttributes = [Id(c.Id(unitsKey)), Attr("data-ed-field", unitsKey), Attr("data-ed", "units"), Attr("aria-invalid", () => d.UnitsError(p) is null ? null : "true")],
                },
                Span(Class("bz-ed-unit"), Attr("aria-hidden", "true"), "%")),
            new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.IconSm,
                Disabled = new Prop<bool>(() => d.People.Value.Count <= 1),
                OnClick = () =>
                {
                    d.People.Value = [.. d.People.Peek().Where(x => x.Key != p.Key)];
                    d.UnitsChanged();
                    slots.Value = null;
                },
                Attributes = [Class("bz-ed-remove"), Attr("data-ed", "remove-person"), Attr("aria-label", () => m.F(ChromeText.RemovePerson, name))],
                ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
            });
    }

    /// <summary>The busiest working day of the event for this person, with the event as the editor has it.</summary>
    internal static (bool Over, string Text) Load(EventDialogContext c, PersonRow p)
    {
        var m = c.M;
        var d = c.D;
        var s = m.Schedule;
        _ = m.Revision.Value;
        _ = d.StartDate.Value;
        _ = d.EndDate.Value;
        _ = d.EndTime.Value;
        _ = d.Hours.Value;
        _ = p.Percent.Value;
        var name = ResourceName(m, p.ResourceId);
        if (p.ResourceId < 0 || p.ResourceId >= s.Resources.Count || d.IsMilestone)
        {
            return (false, m.F(ChromeText.LoadFine, name));
        }

        var calendar = s.Resources[p.ResourceId].Calendar ?? s.Calendar;
        var start = d.StartAt;
        var end = d.EndAt;
        var units = Math.Max(0, p.Percent.Peek()) / 100;
        var worst = 0.0;
        var worstDay = DateTime.MinValue;
        var day = s.ToDisplay(start).Date;
        var last = s.ToDisplay(end).Date;
        for (var i = 0; day <= last && i < 62; day = day.AddDays(1), i++)
        {
            var from = s.FromDisplay(day);
            var to = s.FromDisplay(day.AddDays(1));
            var load = s.LoadOf(p.ResourceId, from, to);
            if (load.Available <= TimeSpan.Zero)
            {
                continue;
            }

            var booked = load.Booked;
            // This event as it is now, out; as the editor has it, in.
            if (d.Id >= 0 && s.Events[d.Id] is { IsRemoved: false } e && e.IsAssignedTo(p.ResourceId))
            {
                var a = e.Start > from ? e.Start : from;
                var b = e.End < to ? e.End : to;
                if (b > a)
                {
                    booked -= TimeSpan.FromTicks((long)(calendar.WorkBetween(a, b).Ticks * e.UnitsOn(p.ResourceId)));
                }
            }

            var x = start > from ? start : from;
            var y = end < to ? end : to;
            if (y > x)
            {
                booked += TimeSpan.FromTicks((long)(calendar.WorkBetween(x, y).Ticks * units));
            }

            var ratio = (double)booked.Ticks / load.Available.Ticks;
            if (ratio > worst)
            {
                worst = ratio;
                worstDay = day;
            }
        }

        return worst > 1.005
            ? (true, m.F(ChromeText.LoadOver, name, Math.Round(worst * 100).ToString("0", CultureInfo.InvariantCulture) + "%", m.Locale.Days[(int)worstDay.DayOfWeek]))
            : (false, m.F(ChromeText.LoadFine, name));
    }

    /// <summary>The next starts (from the event's own day, or from now when that is earlier) when everyone on it is free for its duration.</summary>
    internal static IReadOnlyList<DateTime> FreeTimes(EventDialogContext c, int count)
    {
        var m = c.M;
        var d = c.D;
        var s = m.Schedule;
        var cal = d.Calendar;
        var people = d.People.Peek().Select(p => p.ResourceId).Where(r => r >= 0 && r < s.Resources.Count).Distinct().ToArray();
        var length = d.IsMilestone ? TimeSpan.FromMinutes(15) : d.DurationValue;
        var now = SchedulerFormat.QuarterHour(EventDialogSections.Now(m));
        var from = cal.NextWorkingInstant(now);
        var limit = from.AddDays(28);
        var found = new List<DateTime>();
        var at = from;
        for (var guard = 0; at < limit && found.Count < count && guard < 4000; guard++)
        {
            at = cal.NextWorkingInstant(at);
            var end = SchedulerEventTime.EndOf(cal, at, length);
            DateTime? busyUntil = null;
            foreach (var r in people)
            {
                foreach (var e in s.EventsOn(r))
                {
                    if (e.Id == d.Id || e.IsRemoved || e.IsMilestone)
                    {
                        continue;
                    }

                    if (e.Start < end && at < e.End)
                    {
                        busyUntil = busyUntil is { } u && u > e.End ? u : e.End;
                    }
                }
            }

            if (busyUntil is { } next)
            {
                at = next;
                continue;
            }

            found.Add(at);
            // The next one after this one ends (another choice, not a quarter-hour later).
            at = end;
        }

        return found;
    }

    // ---- Rules -----------------------------------------------------------------------------------------------------

    private static Node Rules(EventDialogContext c)
    {
        var m = c.M;
        var d = c.D;
        var mode = new Signal<string>(d.Manual.Peek() ? "manual" : "auto");
        Func<bool> locked = () => d.Locked.Value;
        return Div(
            Class("bz-ed-stack"),
            Toggle(c, "locked", () => m.T(ChromeText.LockedLabel), d.Locked, () => m.T(ChromeText.LockedHint)),
            Group("edits", () => m.T(ChromeText.SecRules),
                Toggle(c, "can-move", () => m.T(ChromeText.CanMove), d.CanMove, null, null, locked),
                Toggle(c, "can-resize", () => m.T(ChromeText.CanResize), d.CanResize, null, null, locked),
                Toggle(c, "can-reassign", () => m.T(ChromeText.CanReassign), d.CanReassign, null, null, locked),
                Toggle(c, "no-overlap", () => m.T(ChromeText.NoOverlapLabel), d.NoOverlap, () => m.T(ChromeText.NoOverlapHint))),
            Field(c, "keep", () => m.T(ChromeText.KeepWithin), a => Div(
                Class("bz-ed-row bz-ed-row-2 bz-ed-keep"),
                new BzInputDate
                {
                    Value = d.KeepFrom,
                    ShowCalendar = true,
                    InputAttributes = [.. a, Attr("data-ed", "keep-from")],
                },
                new BzInputDate
                {
                    Value = d.KeepUntil,
                    ShowCalendar = true,
                    InputAttributes = [Attr("aria-labelledby", c.Id("keep") + "-label"), Attr("data-ed", "keep-until")],
                }), d.KeepError, () => m.T(ChromeText.KeepWithinHint)),
            Div(
                Class("bz-ed-field"),
                Div(Id(c.Id("mode") + "-label"), Class("bz-ed-label"), Text(() => m.T(ChromeText.SchedulingMode))),
                new BzSegmentedControl
                {
                    Value = mode,
                    OnValueChange = v => d.Manual.Value = v == "manual",
                    Label = m.T(ChromeText.SchedulingMode),
                    Options = [new Segment("auto", m.T(ChromeText.Automatic)), new Segment("manual", m.T(ChromeText.Manual))],
                    Attributes = [Class("bz-ed-mode"), Attr("data-ed-field", "mode"), m.Dir()],
                },
                P(Class("bz-ed-hint"), Text(() => m.T(d.Manual.Value ? ChromeText.ManualHint : ChromeText.AutomaticHint)))));
    }

    // ---- Links -----------------------------------------------------------------------------------------------------

    private static Node Links(EventDialogContext c)
    {
        var m = c.M;
        return Div(
            Class("bz-ed-stack"),
            Attr("data-ed-field", "links"),
            LinkList(c, true, () => m.T(ChromeText.WaitsFor)),
            LinkList(c, false, () => m.T(ChromeText.ThenComes)));
    }

    private static Node LinkList(EventDialogContext c, bool predecessor, Func<string> title)
    {
        var m = c.M;
        var d = c.D;
        var s = m.Schedule;
        var rows = predecessor ? d.Predecessors : d.Successors;
        var part = predecessor ? "pred" : "succ";
        var search = new Signal<string?>("");
        var pick = new Signal<string?>(null);
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        var found = new Signal<IReadOnlyList<string>>(Array.Empty<string>());

        void Search(string? q)
        {
            map.Clear();
            var list = new List<string>();
            var have = rows.Peek().Select(r => r.Other).ToHashSet();
            foreach (var e in s.Events)
            {
                if (e.IsRemoved || e.Id == d.Id || have.Contains(e.Id)
                    || (!string.IsNullOrWhiteSpace(q) && !e.Name.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var key = e.Name + " · " + Day(m, s.ToDisplay(e.Start));
                while (map.ContainsKey(key))
                {
                    key += " ";
                }

                map[key] = e.Id;
                list.Add(key);
                if (list.Count >= 30)
                {
                    break;
                }
            }

            found.Value = list;
        }

        void Add(string? key)
        {
            if (key is null || !map.TryGetValue(key, out var other))
            {
                return;
            }

            if (!rows.Peek().Any(r => r.Other == other))
            {
                rows.Value = [.. rows.Peek(), new LinkEntry(d.NextKey(), other, true, 0, 0)];
            }

            Timers.After(1, () =>
            {
                pick.Value = null;
                search.Value = "";
            });
        }

        return Group(part, title,
            Div(
                Class("bz-ed-links"),
                Attr("data-ed", "links-" + part),
                Each(() => rows.Value, r => r.Key, r => LinkView(c, r, rows, predecessor)),
                Div(Attr("hidden", () => rows.Value.Count == 0 ? null : ""), Empty(() => m.T(ChromeText.NoLinks), BzGlyphs.Link, part))),
            new BzCombobox<string>
            {
                Items = found,
                Value = pick,
                Search = search,
                ShouldFilter = false,
                Label = m.T(ChromeText.AddLink),
                OnOpenChange = open =>
                {
                    if (open)
                    {
                        Search(search.Peek());
                    }
                },
                OnSearchChange = Search,
                OnValueChange = Add,
                Attributes = [Class("bz-ed-add")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzComboboxInput
                    {
                        Placeholder = m.T(ChromeText.FindEventToLink),
                        Attributes = [Attr("data-ed", "add-" + part), Attr("aria-label", title() + ": " + m.T(ChromeText.AddLink))],
                    },
                    new BzComboboxContent
                    {
                        Attributes = [Attr("data-ed", part + "-options"), m.Dir(), m.Lang()],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzComboboxEmpty { ChildContent = new Slot(() => Text(() => m.T(ChromeText.NoLinks))) },
                            new BzComboboxList<string>
                            {
                                ChildContent = new Slot<string>(k => new BzComboboxItem<string> { Value = k, ChildContent = new Slot(() => k.TrimEnd()) }),
                            },
                        }),
                    },
                }),
            });
    }

    private static Node LinkView(EventDialogContext c, LinkEntry r, Signal<IReadOnlyList<LinkEntry>> rows, bool predecessor)
    {
        var m = c.M;
        var d = c.D;
        var name = m.Schedule.Events[r.Other].Name;
        var key = "link-" + r.Key.ToString(CultureInfo.InvariantCulture);
        string? Error() => d.LinkError(r, predecessor);
        return Div(
            Class("bz-ed-link"),
            Attr("data-ed-link", r.Other.ToString(CultureInfo.InvariantCulture)),
            Attr("data-invalid", () => Error() is null ? null : "true"),
            Div(
                Class("bz-ed-link-head"),
                new BzIcon { Icon = predecessor ? BzGlyphs.ArrowLeft : BzGlyphs.ArrowRight, Attributes = [Class("bz-ed-link-icon bz-ed-flip")] },
                Span(Class("bz-ed-link-name"), Attr("title", name), name),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    OnClick = () => rows.Value = [.. rows.Peek().Where(x => x.Key != r.Key)],
                    Attributes = [Class("bz-ed-remove"), Attr("data-ed", "remove-link"), Attr("aria-label", () => m.T(ChromeText.Remove) + " " + name)],
                    ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                }),
            Div(
                Class("bz-ed-link-fields"),
                Div(
                    Class("bz-ed-link-type"),
                    Label(Class("bz-ed-label bz-ed-label-sm"), Id(c.Id(key) + "-type-label"), Text(() => m.T(ChromeText.LinkTypeLabel))),
                    Choice(m, r.Type,
                    [
                        ("0", () => m.T(ChromeText.FinishToStart)),
                        ("1", () => m.T(ChromeText.StartToStart)),
                        ("2", () => m.T(ChromeText.FinishToFinish)),
                        ("3", () => m.T(ChromeText.StartToFinish)),
                    ], [Attr("aria-labelledby", c.Id(key) + "-type-label"), Attr("data-ed", "link-type")])),
                Div(
                    Class("bz-ed-link-lag"),
                    Label(Class("bz-ed-label bz-ed-label-sm"), Attr("for", c.Id(key) + "-lag"), Text(() => m.T(ChromeText.LagHours))),
                    new BzInputNumber<double>
                    {
                        Value = r.Lag,
                        Step = 1,
                        LargeStep = 8,
                        Min = -1000,
                        Max = 1000,
                        Buttons = false,
                        FieldClass = "bz-ed-lag",
                        InputAttributes = [Id(c.Id(key) + "-lag"), Attr("data-ed", "link-lag")],
                    })),
            P(Class("bz-ed-error"), Attr("role", "alert"), Attr("data-ed", "link-cycle"), Attr("hidden", () => Error() is null ? "" : null),
                new BzIcon { Icon = BzGlyphs.AlertTriangle, Attributes = [Class("bz-ed-error-icon")] },
                Span(Text(() => Error() ?? ""))));
    }

    // ---- Checklist -------------------------------------------------------------------------------------------------

    private static Node Checklist(EventDialogContext c)
    {
        var m = c.M;
        var d = c.D;
        var text = new Signal<string>("");

        void Add()
        {
            var t = text.Peek().Trim();
            if (t.Length == 0)
            {
                return;
            }

            d.Checklist.Value = [.. d.Checklist.Peek(), new CheckRow(d.NextKey(), t, false)];
            text.Value = "";
            d.ChecklistChanged();
        }

        return Div(
            Class("bz-ed-stack"),
            Div(
                Class("bz-ed-progress"),
                Attr("data-ed", "checklist-progress"),
                Div(Class("bz-ed-progress-bar"), Attr("aria-hidden", "true"),
                    Span(Style(() =>
                    {
                        var rows = d.Checklist.Value;
                        var done = rows.Count(r => r.Done.Value);
                        return string.Create(CultureInfo.InvariantCulture, $"width:{(rows.Count == 0 ? 0 : 100.0 * done / rows.Count):0.#}%");
                    }))),
                Span(Class("bz-ed-progress-text"), Attr("aria-live", "polite"), Text(() =>
                {
                    var rows = d.Checklist.Value;
                    return m.F(ChromeText.ChecklistCount, rows.Count(r => r.Done.Value).ToString(CultureInfo.InvariantCulture), rows.Count.ToString(CultureInfo.InvariantCulture));
                }))),
            Toggle(c, "checklist-drives", () => m.T(ChromeText.ChecklistDrives), d.ChecklistDrives, null, d.ChecklistChanged),
            Div(
                Class("bz-ed-checklist"),
                Attr("data-ed", "checklist"),
                new BzSortableList<CheckRow>
                {
                    Items = d.Checklist,
                    KeySelector = r => r.Key,
                    Handle = true,
                    ItemClass = "bz-ed-check",
                    ItemContent = new Slot<CheckRow>(r => CheckView(c, r)),
                },
                Div(Attr("hidden", () => d.Checklist.Value.Count == 0 ? null : ""), Empty(() => m.T(ChromeText.NoItems), BzGlyphs.ListCheck, "checklist")),
                P(Class("bz-ed-hint"), Attr("hidden", () => d.Checklist.Value.Count > 1 ? null : ""), Text(() => m.T(ChromeText.ReorderHint)))),
            Div(
                Class("bz-ed-add-row"),
                Label(Class("bz-scheduler-sr"), Attr("for", c.Id("new-item")), Text(() => m.T(ChromeText.AddItem))),
                new BzInputText
                {
                    Value = text,
                    Placeholder = m.T(ChromeText.ItemPlaceholder),
                    MaxLength = 200,
                    OnKeyDown = e =>
                    {
                        if (e.Key == "Enter")
                        {
                            Add();
                        }
                    },
                    PreventKeys = "Enter",
                    Attributes = [Id(c.Id("new-item")), Attr("data-ed-field", "new-item"), Attr("autocomplete", "off")],
                },
                new BzButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ButtonSize.Sm,
                    OnClick = Add,
                    Attributes = [Attr("data-ed", "add-item")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Plus }, Span(Text(() => m.T(ChromeText.AddItem))) }),
                }));
    }

    private static Node CheckView(EventDialogContext c, CheckRow r)
    {
        var m = c.M;
        var d = c.D;
        var key = "item-" + r.Key.ToString(CultureInfo.InvariantCulture);
        var state = new Signal<CheckedState>(r.Done.Peek() ? CheckedState.Checked : CheckedState.Unchecked);

        void Move(int by)
        {
            var list = d.Checklist.Peek().ToList();
            var at = list.FindIndex(x => x.Key == r.Key);
            var to = at + by;
            if (at < 0 || to < 0 || to >= list.Count)
            {
                return;
            }

            (list[at], list[to]) = (list[to], list[at]);
            d.Checklist.Value = list;
            Timers.After(30, () => c.Focus("[data-ed-check='" + r.Key.ToString(CultureInfo.InvariantCulture) + "'] [data-ed=" + (by < 0 ? "item-up" : "item-down") + "]"));
        }

        return Div(
            Class("bz-ed-check-row"),
            Attr("data-ed-check", r.Key.ToString(CultureInfo.InvariantCulture)),
            Attr("data-done", () => r.Done.Value ? "true" : null),
            new BzSortableHandle { Attributes = [Class("bz-ed-grip"), Attr("aria-label", () => m.T(ChromeText.ReorderHint))] },
            new BzCheckbox
            {
                Checked = state,
                OnCheckedChange = v =>
                {
                    r.Done.Value = v == CheckedState.Checked;
                    d.ChecklistChanged();
                },
                Attributes = [Attr("aria-labelledby", c.Id(key)), Attr("data-ed", "item-done"), Class("bz-ed-check-box")],
            },
            Span(Id(c.Id(key)), Class("bz-scheduler-sr"), Text(() => r.Text.Value)),
            new BzInputText
            {
                Value = r.Text,
                MaxLength = 200,
                Attributes = [Class("bz-ed-check-text"), Attr("aria-label", () => r.Text.Value), Attr("data-ed", "item-text"), Attr("autocomplete", "off")],
            },
            Div(
                Class("bz-ed-check-actions"),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    OnClick = () => Move(-1),
                    Disabled = new Prop<bool>(() => d.Checklist.Value.Count == 0 || d.Checklist.Value[0].Key == r.Key),
                    Attributes = [Attr("data-ed", "item-up"), Attr("aria-label", () => m.T(ChromeText.MoveUp) + ": " + r.Text.Value)],
                    ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronUp }),
                },
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    OnClick = () => Move(1),
                    Disabled = new Prop<bool>(() => d.Checklist.Value.Count == 0 || d.Checklist.Value[^1].Key == r.Key),
                    Attributes = [Attr("data-ed", "item-down"), Attr("aria-label", () => m.T(ChromeText.MoveDown) + ": " + r.Text.Value)],
                    ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ChevronDown }),
                },
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    OnClick = () =>
                    {
                        d.Checklist.Value = [.. d.Checklist.Peek().Where(x => x.Key != r.Key)];
                        d.ChecklistChanged();
                    },
                    Attributes = [Class("bz-ed-remove"), Attr("data-ed", "item-remove"), Attr("aria-label", () => m.T(ChromeText.Remove) + ": " + r.Text.Value)],
                    ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Trash }),
                }));
    }

    // ---- Files and notes -------------------------------------------------------------------------------------------

    private static Node Notes(EventDialogContext c)
    {
        var m = c.M;
        var d = c.D;
        var comment = new Signal<string>("");
        var attaching = new Signal<bool>(false);
        var sample = 0;

        async void Attach()
        {
            if (attaching.Peek())
            {
                return;
            }

            attaching.Value = true;
            try
            {
                SchedulerEventFile? file;
                if (c.O.OnAttach is { } hook)
                {
                    file = await hook(d.Id);
                }
                else
                {
                    sample++;
                    file = new SchedulerEventFile("notes-" + (d.Files.Peek().Count + sample).ToString(CultureInfo.InvariantCulture) + ".pdf", 18_400 + (sample * 3_100), null, "pdf");
                }

                if (file is not null)
                {
                    d.Files.Value = [.. d.Files.Peek(), file];
                }
            }
            catch (Exception e)
            {
                // An async void that throws would take the page down: the app's upload hook failing is the user's news.
                c.Part.Chrome.ToastsOrNull?.Error(m.F(ChromeText.AttachFailed, e.Message));
            }
            finally
            {
                attaching.Value = false;
            }
        }

        void Post()
        {
            var t = comment.Peek().Trim();
            if (t.Length == 0)
            {
                return;
            }

            var entry = new SchedulerEventComment(c.Who(), EventDialogSections.Now(m), t);
            d.Comments.Value = [.. d.Comments.Peek(), entry];
            comment.Value = "";
            if (d.Id >= 0)
            {
                c.O.OnComment?.Invoke(d.Id, entry);
            }
        }

        return Div(
            Class("bz-ed-stack"),
            Group("files", () => m.T(ChromeText.Files),
                Div(
                    Class("bz-ed-files"),
                    Attr("data-ed", "files"),
                    Each(() => d.Files.Value, f => f, f => Div(
                        Class("bz-ed-file"),
                        Attr("data-ed-file", f.Name),
                        Span(Class("bz-ed-file-icon"), Attr("aria-hidden", "true"), new BzIcon { Icon = BzGlyphs.File }),
                        Div(
                            Class("bz-ed-file-main"),
                            f.Url is { } url
                                ? A(Href(url), Attr("target", "_blank"), Attr("rel", "noopener"), Class("bz-ed-file-name"), f.Name)
                                : Span(Class("bz-ed-file-name"), f.Name),
                            Span(Class("bz-ed-file-size"), Size(f.Size))),
                        new BzButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ButtonSize.IconSm,
                            OnClick = () => d.Files.Value = [.. d.Files.Peek().Where(x => !ReferenceEquals(x, f))],
                            Attributes = [Class("bz-ed-remove"), Attr("data-ed", "remove-file"), Attr("aria-label", () => m.T(ChromeText.Remove) + ": " + f.Name)],
                            ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                        })),
                    Div(Attr("hidden", () => d.Files.Value.Count == 0 ? null : ""), Empty(() => m.T(ChromeText.NoFiles), BzGlyphs.Paperclip, "files"))),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = Attach,
                    Disabled = new Prop<bool>(() => attaching.Value),
                    Attributes = [Attr("data-ed", "attach")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Paperclip }, Span(Text(() => m.T(ChromeText.AttachFile))) }),
                }),
            Group("comments", () => m.T(ChromeText.Comments),
                Div(
                    Class("bz-ed-comments"),
                    Attr("data-ed", "comments"),
                    Each(() => d.Comments.Value, x => x, x => Div(
                        Class("bz-ed-comment"),
                        new BzAvatar
                        {
                            Size = AvatarSize.Sm,
                            Attributes = [Class("bz-ed-avatar"), Style("--bz-ed-avatar:var(--tl-step-" + ((x.Who.Length * 7) & 7).ToString(CultureInfo.InvariantCulture) + ")")],
                            ChildContent = new Slot(() => new BzAvatarFallback { ChildContent = new Slot(() => Initials(x.Who)) }),
                        },
                        Div(
                            Class("bz-ed-comment-main"),
                            Div(Class("bz-ed-comment-head"), Span(Class("bz-ed-comment-who"), x.Who), Span(Class("bz-ed-comment-when"), Text(() => Day(m, x.At) + " " + Clock(m, x.At)))),
                            P(Class("bz-ed-comment-text"), x.Text)))),
                    Div(Attr("hidden", () => d.Comments.Value.Count == 0 ? null : ""), Empty(() => m.T(ChromeText.NoComments), BzGlyphs.Mail, "comments"))),
                Div(
                    Class("bz-ed-comment-new"),
                    Label(Class("bz-scheduler-sr"), Attr("for", c.Id("comment")), Text(() => m.T(ChromeText.AddComment))),
                    new BzInputText
                    {
                        Value = comment,
                        Rows = 2,
                        MaxLength = 2000,
                        Placeholder = m.T(ChromeText.AddComment),
                        Attributes = [Id(c.Id("comment")), Attr("data-ed-field", "comment")],
                    },
                    new BzButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ButtonSize.Sm,
                        OnClick = Post,
                        Disabled = new Prop<bool>(() => comment.Value.Trim().Length == 0),
                        Attributes = [Attr("data-ed", "post-comment")],
                        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Send, Attributes = [Class("bz-ed-flip")] }, Span(Text(() => m.T(ChromeText.Post))) }),
                    })));
    }

    private static string Size(long bytes) => bytes switch
    {
        < 1024 => bytes.ToString(CultureInfo.InvariantCulture) + " B",
        < 1024 * 1024 => (bytes / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB",
        _ => (bytes / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB",
    };

    // ---- Activity --------------------------------------------------------------------------------------------------

    private static Node Activity(EventDialogContext c)
    {
        var m = c.M;
        var d = c.D;
        var entries = d.Before.Activity.AsEnumerable().Reverse().ToArray();
        var name = d.IsNew ? "" : m.Schedule.Events[d.Id].Name;
        return Div(
            Class("bz-ed-stack"),
            Div(
                Class("bz-ed-activity"),
                Attr("data-ed", "activity"),
                entries.Length == 0
                    ? Empty(() => m.T(ChromeText.NoActivity), EventDialogIcons.History, "activity")
                    : Ol([Class("bz-ed-activity-list"), .. entries.Select(a => (Content)Li(
                        Class("bz-ed-activity-item"),
                        Span(Class("bz-ed-activity-dot"), Attr("aria-hidden", "true")),
                        Div(
                            Class("bz-ed-activity-main"),
                            Span(Class("bz-ed-activity-what"), a.What),
                            Span(Class("bz-ed-activity-when"), Text(() => Day(m, a.At) + " " + Clock(m, a.At))))))])),
            Group("plan-history", () => m.T(ChromeText.PlanHistory),
                Ul([
                    Class("bz-ed-history"),
                    Attr("data-ed", "plan-history"),
                    .. Enumerable.Range(0, Math.Min(40, m.History.UndoCount))
                        .Select(i => m.History.UndoLabel(i))
                        .Where(l => name.Length > 0 && l.Contains(name, StringComparison.Ordinal))
                        .Take(8)
                        .Select(l => (Content)Li(Class("bz-ed-history-item"), l))]),
                P(Class("bz-ed-hint"), Enumerable.Range(0, Math.Min(40, m.History.UndoCount)).Any(i => name.Length > 0 && m.History.UndoLabel(i).Contains(name, StringComparison.Ordinal)) ? Attr("hidden", "") : Spread(),
                    Text(() => m.T(ChromeText.NoActivity)))));
    }
}
