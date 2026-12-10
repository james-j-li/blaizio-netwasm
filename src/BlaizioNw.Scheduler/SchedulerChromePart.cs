using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The chrome's words in the timeline's language, and its direction. Every surface of the chrome reads its words here, so
/// they follow <see cref="TimelineModel.SetLocale"/> while it runs (they read <see cref="TimelineModel.LocaleRevision"/>).
/// </summary>
public static class SchedulerChromeWords
{
    /// <summary>The word for <paramref name="key"/> in the timeline's language (<see cref="SchedulerChromeText"/>).</summary>
    public static string T(this TimelineModel m, ChromeText key)
    {
        _ = m.LocaleRevision.Value;
        return SchedulerChromeText.Get(m.Locale.Name, key);
    }

    /// <summary>The word with {0}, {1} and {2} filled in.</summary>
    public static string F(this TimelineModel m, ChromeText key, string a, string b = "", string c = "")
    {
        _ = m.LocaleRevision.Value;
        return SchedulerChromeText.Format(m.Locale.Name, key, a, b, c);
    }

    /// <summary>
    /// <c>dir="rtl"</c> while the timeline reads right to left, <c>dir="ltr"</c> otherwise: on every surface of the chrome, so
    /// the toolbar's order, the menus, the sheets and the arrows mirror with the timeline (a page that is left to right
    /// around them stays so).
    /// </summary>
    public static Content Dir(this TimelineModel m) => Attr("dir", () => m.IsRtl ? "rtl" : "ltr");

    /// <summary>The chrome's language as a <c>lang</c> attribute (the timeline's locale name), for fonts and screen readers.</summary>
    public static Content Lang(this TimelineModel m) => Attr("lang", () =>
    {
        _ = m.LocaleRevision.Value;
        return m.Locale.Name;
    });
}

/// <summary>
/// A piece of chrome that plugs into <see cref="BzSchedulerChrome"/> (<see cref="BzSchedulerChrome.Use"/>): the sources, the
/// unplanned list, export and import, repeating events, time zones and languages each come as one, from the project that
/// holds what it needs (BlaizioNw.Scheduler.Data, BlaizioNw.Scheduler.Repeat, BlaizioNw.Scheduler.Zones), so an app that
/// uses none of them carries none of their code. Every member is optional.
/// </summary>
public abstract class SchedulerChromePart
{
    /// <summary>The chrome it was added to (set by <see cref="BzSchedulerChrome.Use"/>).</summary>
    public BzSchedulerChrome Chrome { get; internal set; } = null!;

    /// <summary>
    /// What it puts in the toolbar's row, before Undo and Redo (<see cref="SchedulerToolbarItem.WideOnly"/>: only on a wide screen;
    /// a phone reaches it through <see cref="MoreItem"/>). Null: nothing.
    /// </summary>
    public virtual SchedulerToolbarItem? ToolbarItem(TimelineModel m) => null;

    /// <summary>Its row in the toolbar's More sheet on a phone. Null: none.</summary>
    public virtual SchedulerMoreItem? MoreItem(TimelineModel m) => null;

    /// <summary>A thin strip right under the toolbar (the loading line). Null: none.</summary>
    public virtual Node? UnderToolbar(TimelineModel m) => null;

    /// <summary>Settings of its own in View (the popover and the phone's sheet each build their own). Null: none.</summary>
    public virtual Node? ViewSection(TimelineModel m) => null;

    /// <summary>Items of its own in an event's context menu, before Copy and Cut.</summary>
    public virtual IEnumerable<SchedulerMenuItem> EventMenuItems(TimelineModel m, ContextMenuArgs a, int eventId) => [];

    /// <summary>A section of its own in the event editor's Schedule tab, one per opening of the editor. Null: none.</summary>
    public virtual SchedulerEditorSection? EditorSection(TimelineModel m, int eventId) => null;

    /// <summary>
    /// A fuller editor of its own (BlaizioNw.Scheduler.EventDialog's): the quick editor then offers "More options", which closes
    /// it and calls this with the event. Null: none.
    /// </summary>
    public virtual Action<int>? FullEditor(TimelineModel m) => null;

    /// <summary>Its dialogs and sheets, rendered once with the chrome's other overlays. Null: none.</summary>
    public virtual Node? Overlay(TimelineModel m) => null;

    /// <summary>The chrome's options are being made: a part sets the hooks it needs (keep what the host set).</summary>
    public virtual TimelineOptions Options(TimelineOptions options) => options;

    /// <summary>
    /// True while this part asks something about the edit that is under way (a repeating event's "which ones?"): the
    /// conflict dialog stays shut meanwhile, so that two questions about one edit never stack up.
    /// </summary>
    public virtual bool Asking => false;

    /// <summary>
    /// The view this part shows in the timeline's place right now (the calendar of BlaizioNw.Scheduler.Calendar), or null
    /// while the timeline shows (the default). Reactive: the toolbar hides what only the timeline uses while it is set, and the
    /// menu, the editors and the focus go to that view.
    /// </summary>
    public virtual ISchedulerView? ActiveView => null;

    /// <summary>
    /// What <see cref="BzSchedulerChrome.View"/> renders: the timeline's stage (<paramref name="timeline"/>), or a node of the
    /// part's own around it (a switch between it and another view). Parts wrap it in the order added.
    /// </summary>
    public virtual Node WrapView(TimelineModel m, Node timeline) => timeline;
}

/// <summary>
/// Another view of the same <see cref="TimelineModel"/> shown in the timeline's place (a calendar): what the chrome's menu,
/// editors and toasts ask of the view on screen, so that they act there and not on a timeline that is out of sight.
/// </summary>
public interface ISchedulerView
{
    /// <summary>Opens the editor for an event, anchored to it in this view. Returns whether it was asked.</summary>
    bool RequestEdit(int eventId);

    /// <summary>Starts renaming an event in place.</summary>
    void StartRename(int eventId);

    /// <summary>Shows today.</summary>
    void GoToToday();

    /// <summary>Brings an event into view (and selects it).</summary>
    void Reveal(int eventId);

    /// <summary>The time shown (schedule time): an event outside it is brought into view after it is made.</summary>
    (DateTime Start, DateTime End) VisibleTime { get; }

    /// <summary>Puts the keyboard focus on the view.</summary>
    void Focus();
}

/// <summary>A view that knows where a range drawn in it is on screen (for the quick form beside it).</summary>
public interface ISchedulerRangeAnchor
{
    /// <summary>The range's rectangle in client pixels (where the pointer let go, when nothing better is known).</summary>
    (double Left, double Top, double Width, double Height) Anchor(SelectArgs range);
}

/// <summary>A part's toolbar control: the node, and whether it shows only on a wide screen (a phone has it in More).</summary>
public sealed record SchedulerToolbarItem(Node Node, bool WideOnly = false);

/// <summary>
/// A part's row in the toolbar's More sheet on a phone: its label and hint (read again when the language changes), an icon,
/// and what to open (the More sheet closes first, then <see cref="Open"/> runs).
/// </summary>
public sealed record SchedulerMoreItem(string Part, Func<string> Label, Func<string> Hint, Icon Icon, Action Open);

/// <summary>A part's item in the event menu: a label, what it does, and whether it is shown at all.</summary>
public sealed record SchedulerMenuItem(string Part, string Label, Action Run, bool Destructive = false);

/// <summary>
/// A part's section in the event editor (one per opening): its body for the Schedule tab, a badge for the title, whether it
/// can be saved, and what Save does with it (after the editor's own changes, in the same undo step).
/// </summary>
public abstract class SchedulerEditorSection
{
    /// <summary>The section's body, in the Schedule tab (built each time the tab is shown; keep its state in the section).</summary>
    public abstract Node Body();

    /// <summary>A badge beside the editor's title ("Repeats"), or null.</summary>
    public virtual Node? TitleBadge() => null;

    /// <summary>What to fix before Save (shown under the section), or null when it can be saved.</summary>
    public virtual string? Error() => null;

    /// <summary>Whether Save has anything of this section's to do.</summary>
    public virtual bool Changed() => false;

    /// <summary>
    /// Save: after the editor's own changes, inside the same undo step (<paramref name="eventId"/> is the event as it now is).
    /// </summary>
    public virtual void Apply(int eventId)
    {
    }
}

/// <summary>Helpers for the parts' own surfaces (one sheet or popover at a time, the More sheet's hand-over).</summary>
public static class SchedulerChromeKit
{
    /// <summary>After the More sheet has closed (it animates out), opens <paramref name="next"/>.</summary>
    public static void AfterMore(Action next) => Timers.After(320, next);

    /// <summary>Whether a surface that opens now opens as a bottom sheet (<see cref="SchedulerSurface.UseSheet"/>).</summary>
    public static bool UseSheet() => SchedulerSurface.UseSheet();

    /// <summary>A section title in the chrome's style (<c>bz-scheduler-section-title</c>).</summary>
    public static Node SectionTitle(string id, Func<string> text) => Div(Id(id), Class("bz-scheduler-section-title"), Text(text));

    /// <summary>After the key or click that chose has finished (the timeline listens for keys on the window).</summary>
    public static void AfterKey(Action action) => BzSchedulerMenu.AfterKey(action);
}
