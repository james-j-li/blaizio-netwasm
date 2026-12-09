using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// A select of the timeline's languages, each by its own name (Deutsch, 日本語, العربية), that switches the timeline while
/// it runs (<see cref="TimelineModel.SetLocale"/>): its header, cards and flags, the chrome's own words, and in right to
/// left the direction. Lists <see cref="Locales"/>, or every registered locale (<see cref="TimelineLocale.All"/>: English,
/// and what the app registered, such as <c>TimelineLocales.RegisterAll()</c>).
/// </summary>
/// <example><code>
/// TimelineLocales.RegisterAll();                               // Scheduling.Locales: the ten shipped languages
/// new BzSchedulerLanguagePicker { Model = timeline }
/// </code></example>
public sealed class BzSchedulerLanguagePicker : Component
{
    public TimelineModel Model { get; set; } = null!;

    /// <summary>The languages offered (null: every registered one, English first).</summary>
    public IReadOnlyList<TimelineLocale>? Locales { get; set; }

    /// <summary>Its label ("Language" in the timeline's language when null).</summary>
    public string? Label { get; set; }

    /// <summary>A part of the controls' <c>data-scheduler</c> values (several pickers on a page).</summary>
    public string Part { get; set; } = "language";

    protected override Node Build()
    {
        var m = Model;
        var locales = Locales ?? TimelineLocale.All;
        var label = Label;
        var part = Part;
        var value = new Signal<string?>(m.Locale.Name);
        _ = new Effect(() =>
        {
            _ = m.LocaleRevision.Value;
            var name = m.Locale.Name;
            if (value.Peek() != name)
            {
                value.Value = name;
            }
        });
        var labelId = UseId("bz-scheduler-" + part);
        return Div(
            Class("bz-scheduler-field bz-scheduler-language"),
            Attr("data-scheduler", part + "-field"),
            new BzLabel { Attributes = [Id(labelId)], ChildContent = new Slot(() => Text(() => label ?? m.T(ChromeText.Language))) },
            new BzSelect
            {
                Value = value,
                OnValueChange = v =>
                {
                    if (v is not null && v != m.Locale.Name && locales.FirstOrDefault(l => l.Name == v) is { } locale)
                    {
                        // After the click that chose: the select gives the focus back first.
                        SchedulerChromeKit.AfterKey(() => m.SetLocale(locale));
                    }
                },
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger
                    {
                        Size = SelectTriggerSize.Sm,
                        AriaLabelledBy = labelId,
                        Attributes = [Class("bz-scheduler-select"), Attr("data-scheduler", part)],
                        ChildContent = new Slot(() => new BzSelectValue()),
                    },
                    new BzSelectContent
                    {
                        Attributes = [Attr("data-scheduler", part + "-list")],
                        ChildContent = new Slot(() => locales.Select(l => (Content)new BzSelectItem
                        {
                            Value = l.Name,
                            // Each in its own language and direction, so it reads right in any of them.
                            Attributes = [Attr("data-value", l.Name), Attr("lang", l.Name), Attr("dir", l.Direction == TimelineDirection.Rtl ? "rtl" : "ltr")],
                            ChildContent = new Slot(() => l.NativeName),
                        }).ToArray()),
                    },
                }),
            });
    }
}

/// <summary>The language picker in View (<see cref="SchedulerLanguageExtensions.UseLanguages"/>).</summary>
public sealed class SchedulerLanguagesPart(IReadOnlyList<TimelineLocale>? locales) : SchedulerChromePart
{
    public IReadOnlyList<TimelineLocale>? Locales { get; } = locales;

    public override Node? ViewSection(TimelineModel m) => new BzSchedulerLanguagePicker { Model = m, Locales = Locales, Part = "view-language" }.Render();
}

public static class SchedulerLanguageExtensions
{
    /// <summary>
    /// Adds the language picker to View (<paramref name="locales"/>, or every registered locale). The chrome's words follow the
    /// timeline's language whether or not the picker is there.
    /// </summary>
    public static SchedulerLanguagesPart UseLanguages(this BzSchedulerChrome chrome, IReadOnlyList<TimelineLocale>? locales = null) =>
        chrome.Use(new SchedulerLanguagesPart(locales));
}
