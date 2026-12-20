using System;
using System.Collections.Generic;

// The unit tests compile this file on their own (no scheduler types in it), under a namespace of their own, as
// SchedulerFormat.cs.
#if BLAIZIONW_SCHEDULER_FORMAT_TESTS
namespace BlaizioNw.Tests.SchedulerChrome;
#else
namespace BlaizioNw.Scheduler;
#endif

/// <summary>
/// The scheduler chrome's own words (its buttons, labels, hints and toasts), by key. Each is looked up in the language of the
/// timeline's locale (<c>timeline.Locale.Name</c>) through <see cref="SchedulerChromeText"/>.
/// </summary>
public enum ChromeText
{
    Today,
    GoToToday,
    Earlier,
    Later,
    Zoom,
    ZoomIn,
    ZoomOut,
    FitProject,
    FitSelection,
    Custom,
    Hours,
    Days,
    Weeks,
    Months,
    Quarters,
    FindEvent,
    FindEventLabel,
    NoMatch,
    FilterRows,
    FilterRowsLabel,
    ClearFilter,
    Undo,
    Redo,
    NothingToUndo,
    NothingToRedo,
    UndoThis,
    RedoThis,
    Level,
    LevelOptions,
    LevelOptionsHint,
    View,
    ViewHint,
    More,
    MoreTools,
    TimelineTools,
    DateGroup,
    History,
    Selected,
    ClearSelection,
    Selection,
    Delete,
    Copy,
    Cut,
    Done,
    Cancel,
    Save,
    Close,
    Apply,
    Retry,
    Remove,
    None,
    Off,
    Dependencies,
    Focus,
    All,
    TimeRanges,
    FilteredEvents,
    Hide,
    Dim,
    Rows,
    GroupBy,
    CollapseAll,
    ExpandAll,
    Layout,
    Stack,
    Pack,
    Overlap,
    LayoutStackHint,
    LayoutPackHint,
    LayoutOverlapHint,
    Density,
    Compact,
    Default,
    Comfortable,
    ZebraRows,
    Footer,
    Summary,
    Events,
    Minimap,
    Histograms,
    Bars,
    Style,
    Soft,
    Solid,
    CriticalPath,
    Time,
    HideWeekends,
    WorkingHoursOnly,
    From,
    To,
    ToAfterFrom,
    Language,
    TimeZone,
    SecondZone,
    FindZone,
    CommonZones,
    OtherZones,
    YourZone,
    NoZoneFound,
    EditMenu,
    Rename,
    MarkDone,
    MarkNotDone,
    PinHere,
    Unpin,
    SplitHere,
    AddDeadlineHere,
    PreviousOnRow,
    NextOnRow,
    ZoomToSelection,
    ZoomToFit,
    PasteHere,
    NewEventHere,
    NewMilestoneHere,
    EditSeries,
    DetachFromSeries,
    EditEvent,
    General,
    ScheduleTab,
    ResourcesTab,
    LinksTab,
    EventDetails,
    Name,
    Resource,
    WorkHours,
    Milestone,
    Progress,
    NeedsFix,
    RuleNotMetMark,
    SaveWaits,
    Repeat,
    Repeats,
    DoesNotRepeat,
    Daily,
    Weekly,
    Monthly,
    Yearly,
    Every,
    UnitDays,
    UnitWeeks,
    UnitMonths,
    UnitYears,
    OnDays,
    OnDayOfMonth,
    OnWeekdayOfMonth,
    Ordinal1,
    Ordinal2,
    Ordinal3,
    Ordinal4,
    OrdinalLast,
    Ends,
    EndsNever,
    EndsOnDate,
    EndsAfter,
    Times,
    SkipDates,
    AddDate,
    NoSkips,
    RepeatNeedsDay,
    SumDaily,
    SumEveryNDays,
    SumWeekly,
    SumEveryNWeeks,
    SumMonthlyDay,
    SumEveryNMonthsDay,
    SumMonthlyWeekday,
    SumEveryNMonthsWeekday,
    SumYearly,
    SumEveryNYears,
    SumUntil,
    SumCount,
    SumSkips,
    ListAnd,
    ListJoin,
    RecurringMove,
    RecurringResize,
    RecurringRename,
    RecurringDelete,
    RecurringQuestion,
    ThisOne,
    ThisOneHint,
    ThisAndFollowing,
    ThisAndFollowingHint,
    AllOfThem,
    AllHint,
    Sources,
    SourcesTitle,
    Refetch,
    RefetchAll,
    Loading,
    HeldCount,
    SourceFailed,
    SourceFailedWhy,
    SaveChanges,
    Unsaved,
    Saving,
    Saved,
    SaveFailed,
    NothingToSave,
    Unplanned,
    ToPlan,
    FindItem,
    DragHint,
    DragHintTouch,
    NothingToPlan,
    NoItemMatch,
    CantGoHere,
    DurationHours,
    ShowList,
    HideList,
    Planned,
    Export,
    ExportCsv,
    ExportImage,
    ExportPrint,
    ExportIcs,
    ImportIcs,
    CsvWhat,
    CsvEvents,
    CsvRows,
    ImageScale,
    Scale1,
    Scale2,
    ImageArea,
    WholePlan,
    OnScreen,
    Preview,
    Download,
    Paper,
    Orientation,
    Landscape,
    Portrait,
    PagesWide,
    PageCount,
    PrintTitle,
    Print,
    PdfHint,
    Lines,
    ChooseFile,
    PasteCalendar,
    ReadText,
    FoundEvents,
    LeftOut,
    AddEvents,
    AddedEvents,
    NoEventsFound,
    OnRow,
    Deleted,
    LevelTip,
    EmptyState,
    NewEvent,
    AddedEvent,
    ShowAs,
    TimelineView,
    CalendarView,
    ViewDay,
    ViewWeek,
    ViewMonth,
    CalendarViewLabel,
    PreviousPeriod,
    NextPeriod,
    GoToDate,
    AllResources,
    ResourcesShown,
    ShowResources,
    EventsOnDay,
    NoEventsDay,
    CalendarEmpty,
    LoadingCalendar,
    ViewList,
    ViewYear,
    ViewDaysN,
    ViewWeeksN,
    ViewOptions,
    ListSpan,
    ShowEmptyDays,
    TintBy,
    TintHours,
    TintCount,
    LoadLess,
    LoadMore,
    LoadLegend,
    ByPerson,
    ByPersonHint,
    PrintCalendar,
    PrintHint,
    PaperLetter,
    PaperLegal,
    PagesCount,
    PageOne,
    PrintPeriods,
    NoEventsList,
    SplitView,
    MovedAcross,
    RefusedAcross,
    Legend,
    MoreOptions,
    OpenFullEditor,
    FullEditorTitle,
    SectionsLabel,
    SecDetails,
    SecTime,
    SecPeople,
    SecRules,
    SecLinks,
    SecChecklist,
    SecNotes,
    SecActivity,
    SecFields,
    EventType,
    TypeTask,
    TypeMeeting,
    TypeShift,
    Colour,
    ColourAuto,
    ColourN,
    Status,
    StatusTodo,
    StatusDoing,
    StatusDone,
    StatusBlocked,
    PercentDone,
    Priority,
    PriorityLow,
    PriorityNormal,
    PriorityHigh,
    PriorityUrgent,
    Location,
    LocationHint,
    Description,
    DescriptionPlaceholder,
    Tags,
    TagsPlaceholder,
    CreateTag,
    StartLabel,
    EndLabel,
    Duration,
    DurationHint,
    Effort,
    EffortHint,
    HoursValue,
    AllDay,
    EndsDayOff,
    EndsPartOff,
    EndsOvernight,
    StartsLater,
    PartMorning,
    PartAfternoon,
    ConstraintLabel,
    ConstraintAsap,
    ConstraintAsapHint,
    ConstraintMso,
    ConstraintMsoHint,
    ConstraintSnet,
    ConstraintSnetHint,
    ConstraintOther,
    DeadlineLabel,
    DeadlineHint,
    TimesIn,
    AssignedPeople,
    AddPerson,
    FindPerson,
    NoPersonMatch,
    Units,
    RemovePerson,
    LoadOver,
    LoadFine,
    EffortDriven,
    FindFreeTime,
    FreeTimeHint,
    NoFreeTime,
    UseThisTime,
    NeedPerson,
    CanMove,
    CanResize,
    CanReassign,
    LockedLabel,
    LockedHint,
    KeepWithin,
    KeepWithinHint,
    NoOverlapLabel,
    NoOverlapHint,
    SchedulingMode,
    Automatic,
    AutomaticHint,
    Manual,
    ManualHint,
    WaitsFor,
    ThenComes,
    LinkTypeLabel,
    FinishToStart,
    StartToStart,
    FinishToFinish,
    StartToFinish,
    LagHours,
    AddLink,
    FindEventToLink,
    LinkCycle,
    NoLinks,
    AddItem,
    ItemPlaceholder,
    ChecklistDrives,
    ChecklistCount,
    MoveUp,
    MoveDown,
    NoItems,
    ReorderHint,
    Files,
    AttachFile,
    AttachFailed,
    NoFiles,
    Comments,
    AddComment,
    Post,
    NoComments,
    NoActivity,
    ActivityChanged,
    ActivityCreated,
    PlanHistory,
    FieldRequired,
    FieldNumber,
    FieldMin,
    FieldMax,
    FieldOption,
    FieldDate,
    FixThese,
    NameRequired,
    EndBeforeStart,
    PercentRange,
    ErrorsCount,
    Duplicate,
    SaveAsTemplate,
    TemplateName,
    NewFromTemplate,
    SavedTemplates,
    TemplateSaved,
    Duplicated,
    MoreActions,
    DiscardTitle,
    DiscardText,
    Discard,
    KeepEditing,
    You,
    SaveKeys,
    RepeatNewHint,
    NewEventFrom,
    Unchanged,
    Ask,
    AskTitle,
    AskPlaceholder,
    AskIntro,
    AskEnglishOnly,
    AskRules,
    AskModel,
    AskClear,
    AskResize,
    AskSuggestions,
    AskNotUnderstood,
    AskSelectAll,
    AskShowOnly,
    AskShowingOnly,
    AskShowAll,
    AskUseSlot,
    AskSlotFor,
    AskFreeTime,
    AskLoad,
    AskOver,
    AskBooked,
    AskConflicts,
    AskShow,
    AskProposeFix,
    AskCritical,
    AskSlack,
    AskEnds,
    AskChanges,
    AskExplain,
    AskProposal,
    AskAccept,
    AskReject,
    AskAccepted,
    AskRejected,
    AskDropped,
    AskClears,
    AskMakes,
    AskEndMoves,
    AskMoreChanges,
    AskWorking,
    AskApplied,
    AskRefused,
    AskNothing,
    AskMore,
    AskRunning,
    AskFailed,
    AskArguments,
    AskResult,
    AskSend,
    AskStop,
    AskThinking,
    AskEventsFound,
    AskKnockOn,
    AskOverlaps,
    AskBrokenLinks,
    AskMissedDeadlines,
    AskOtherProblems,
    AskWaitingForYou,
    AskLate,
    AskAtRisk,
    AskInProgress,
    AskNotStarted,
    AskWas,
    AskTools,
    AskNoChanges,
    AskPanelLabel,
    AskYou,
    MyRequests,
    MyBell,
    MyNothingNew,
    MyStart,
    MyNote,
    MyNoteHint,
    MyAcknowledge,
    MyAskSwap,
    MySwapWith,
    MyAnyone,
    MySendRequest,
    MyAddToCalendar,
    MyTimeOff,
    MyAskTimeOff,
    MyFirstDay,
    MyLastDay,
    MyReason,
    MyReasonHint,
    MyWaiting,
    MyApproved,
    MyDeclined,
    MyNoRequests,
    MySwapOf,
    MyTimeOffOf,
    MyApprove,
    MyDecline,
    MyReminder,
    MyRefresh,
    MyUpToDate,
    MyRequestSent,
    MyNoteSaved,
    MyInbox,
    MyInboxEmpty,
    MyFrom,
    MyPerson,
    MyStarted,
    MyMenu,
    MyNoteFor,
}

/// <summary>
/// The chrome's words in eleven languages, the timeline's own: English, German, French, Spanish, Italian, Portuguese, Dutch,
/// Swedish, Chinese (Simplified), Japanese and Arabic. A language is found by the locale's name ("de", "zh-Hans"), else by
/// its first part ("de-CH" reads German); a word a language lacks reads in English. A host changes any word with
/// <see cref="Set"/> (or adds a language of its own, word by word).
/// </summary>
/// <example><code>SchedulerChromeText.Set("de", ChromeText.Unplanned, "Offene Aufträge");</code></example>
public static class SchedulerChromeText
{
    /// <summary>The languages shipped, by the names of the timeline's locales.</summary>
    public static IReadOnlyList<string> Languages { get; } = ["en", "de", "fr", "es", "it", "pt", "nl", "sv", "zh-Hans", "ja", "ar"];

    // Every key's name, in the enum's order (no reflection: the tables below are read against this).
    internal static readonly string[] Names =
    [
        "Today", "GoToToday", "Earlier", "Later", "Zoom", "ZoomIn", "ZoomOut", "FitProject", "FitSelection", "Custom",
        "Hours", "Days", "Weeks", "Months", "Quarters", "FindEvent", "FindEventLabel", "NoMatch", "FilterRows",
        "FilterRowsLabel", "ClearFilter", "Undo", "Redo", "NothingToUndo", "NothingToRedo", "UndoThis", "RedoThis",
        "Level", "LevelOptions", "LevelOptionsHint", "View", "ViewHint", "More", "MoreTools", "TimelineTools", "DateGroup",
        "History", "Selected", "ClearSelection", "Selection", "Delete", "Copy", "Cut", "Done", "Cancel", "Save", "Close",
        "Apply", "Retry", "Remove", "None", "Off", "Dependencies", "Focus", "All", "TimeRanges", "FilteredEvents", "Hide",
        "Dim", "Rows", "GroupBy", "CollapseAll", "ExpandAll", "Layout", "Stack", "Pack", "Overlap", "LayoutStackHint",
        "LayoutPackHint", "LayoutOverlapHint", "Density", "Compact", "Default", "Comfortable", "ZebraRows", "Footer",
        "Summary", "Events", "Minimap", "Histograms", "Bars", "Style", "Soft", "Solid", "CriticalPath", "Time",
        "HideWeekends", "WorkingHoursOnly", "From", "To", "ToAfterFrom", "Language", "TimeZone", "SecondZone", "FindZone",
        "CommonZones", "OtherZones", "YourZone", "NoZoneFound", "EditMenu", "Rename", "MarkDone", "MarkNotDone", "PinHere",
        "Unpin", "SplitHere", "AddDeadlineHere", "PreviousOnRow", "NextOnRow", "ZoomToSelection", "ZoomToFit", "PasteHere",
        "NewEventHere", "NewMilestoneHere", "EditSeries", "DetachFromSeries", "EditEvent", "General", "ScheduleTab",
        "ResourcesTab", "LinksTab", "EventDetails", "Name", "Resource", "WorkHours", "Milestone", "Progress", "NeedsFix",
        "RuleNotMetMark", "SaveWaits", "Repeat", "Repeats", "DoesNotRepeat", "Daily", "Weekly", "Monthly", "Yearly",
        "Every", "UnitDays", "UnitWeeks", "UnitMonths", "UnitYears", "OnDays", "OnDayOfMonth", "OnWeekdayOfMonth",
        "Ordinal1", "Ordinal2", "Ordinal3", "Ordinal4", "OrdinalLast", "Ends", "EndsNever", "EndsOnDate", "EndsAfter",
        "Times", "SkipDates", "AddDate", "NoSkips", "RepeatNeedsDay", "SumDaily", "SumEveryNDays", "SumWeekly",
        "SumEveryNWeeks", "SumMonthlyDay", "SumEveryNMonthsDay", "SumMonthlyWeekday", "SumEveryNMonthsWeekday",
        "SumYearly", "SumEveryNYears", "SumUntil", "SumCount", "SumSkips", "ListAnd", "ListJoin", "RecurringMove",
        "RecurringResize", "RecurringRename", "RecurringDelete", "RecurringQuestion", "ThisOne", "ThisOneHint",
        "ThisAndFollowing", "ThisAndFollowingHint", "AllOfThem", "AllHint", "Sources", "SourcesTitle", "Refetch",
        "RefetchAll", "Loading", "HeldCount", "SourceFailed", "SourceFailedWhy", "SaveChanges", "Unsaved", "Saving",
        "Saved", "SaveFailed", "NothingToSave", "Unplanned", "ToPlan", "FindItem", "DragHint", "DragHintTouch",
        "NothingToPlan", "NoItemMatch", "CantGoHere", "DurationHours", "ShowList", "HideList", "Planned", "Export",
        "ExportCsv", "ExportImage", "ExportPrint", "ExportIcs", "ImportIcs", "CsvWhat", "CsvEvents", "CsvRows",
        "ImageScale", "Scale1", "Scale2", "ImageArea", "WholePlan", "OnScreen", "Preview", "Download", "Paper",
        "Orientation", "Landscape", "Portrait", "PagesWide", "PageCount", "PrintTitle", "Print", "PdfHint", "Lines",
        "ChooseFile", "PasteCalendar", "ReadText", "FoundEvents", "LeftOut", "AddEvents", "AddedEvents", "NoEventsFound",
        "OnRow", "Deleted", "LevelTip", "EmptyState",
        "NewEvent", "AddedEvent", "ShowAs", "TimelineView", "CalendarView", "ViewDay", "ViewWeek", "ViewMonth",
        "CalendarViewLabel", "PreviousPeriod", "NextPeriod", "GoToDate", "AllResources", "ResourcesShown", "ShowResources", "EventsOnDay", "NoEventsDay", "CalendarEmpty", "LoadingCalendar",
        "ViewList", "ViewYear", "ViewDaysN", "ViewWeeksN", "ViewOptions", "ListSpan", "ShowEmptyDays", "TintBy", "TintHours", "TintCount", "LoadLess", "LoadMore", "LoadLegend", "ByPerson", "ByPersonHint", "PrintCalendar", "PrintHint", "PaperLetter", "PaperLegal", "PagesCount", "PageOne", "PrintPeriods", "NoEventsList", "SplitView", "MovedAcross", "RefusedAcross",
        "Legend",
        "MoreOptions", "OpenFullEditor", "FullEditorTitle", "SectionsLabel", "SecDetails", "SecTime", "SecPeople", "SecRules", "SecLinks", "SecChecklist", "SecNotes", "SecActivity", "SecFields", "EventType", "TypeTask", "TypeMeeting", "TypeShift", "Colour", "ColourAuto", "ColourN", "Status", "StatusTodo", "StatusDoing", "StatusDone", "StatusBlocked", "PercentDone", "Priority", "PriorityLow", "PriorityNormal", "PriorityHigh", "PriorityUrgent", "Location", "LocationHint", "Description", "DescriptionPlaceholder", "Tags", "TagsPlaceholder", "CreateTag", "StartLabel", "EndLabel", "Duration", "DurationHint", "Effort", "EffortHint", "HoursValue", "AllDay", "EndsDayOff", "EndsPartOff", "EndsOvernight", "StartsLater", "PartMorning", "PartAfternoon", "ConstraintLabel", "ConstraintAsap", "ConstraintAsapHint", "ConstraintMso", "ConstraintMsoHint", "ConstraintSnet", "ConstraintSnetHint", "ConstraintOther", "DeadlineLabel", "DeadlineHint", "TimesIn", "AssignedPeople", "AddPerson", "FindPerson", "NoPersonMatch", "Units", "RemovePerson", "LoadOver", "LoadFine", "EffortDriven", "FindFreeTime", "FreeTimeHint", "NoFreeTime", "UseThisTime", "NeedPerson", "CanMove", "CanResize", "CanReassign", "LockedLabel", "LockedHint", "KeepWithin", "KeepWithinHint", "NoOverlapLabel", "NoOverlapHint", "SchedulingMode", "Automatic", "AutomaticHint", "Manual", "ManualHint", "WaitsFor", "ThenComes", "LinkTypeLabel", "FinishToStart", "StartToStart", "FinishToFinish", "StartToFinish", "LagHours", "AddLink", "FindEventToLink", "LinkCycle", "NoLinks", "AddItem", "ItemPlaceholder", "ChecklistDrives", "ChecklistCount", "MoveUp", "MoveDown", "NoItems", "ReorderHint", "Files", "AttachFile", "AttachFailed", "NoFiles", "Comments", "AddComment", "Post", "NoComments", "NoActivity", "ActivityChanged", "ActivityCreated", "PlanHistory", "FieldRequired", "FieldNumber", "FieldMin", "FieldMax", "FieldOption", "FieldDate", "FixThese", "NameRequired", "EndBeforeStart", "PercentRange", "ErrorsCount", "Duplicate", "SaveAsTemplate", "TemplateName", "NewFromTemplate", "SavedTemplates", "TemplateSaved", "Duplicated", "MoreActions", "DiscardTitle", "DiscardText", "Discard", "KeepEditing", "You", "SaveKeys", "RepeatNewHint", "NewEventFrom", "Unchanged",
        "Ask", "AskTitle", "AskPlaceholder", "AskIntro", "AskEnglishOnly", "AskRules", "AskModel", "AskClear", "AskResize", "AskSuggestions", "AskNotUnderstood", "AskSelectAll", "AskShowOnly", "AskShowingOnly", "AskShowAll", "AskUseSlot", "AskSlotFor", "AskFreeTime", "AskLoad", "AskOver", "AskBooked", "AskConflicts", "AskShow", "AskProposeFix", "AskCritical", "AskSlack", "AskEnds", "AskChanges", "AskExplain", "AskProposal", "AskAccept", "AskReject", "AskAccepted", "AskRejected", "AskDropped", "AskClears", "AskMakes", "AskEndMoves", "AskMoreChanges", "AskWorking", "AskApplied", "AskRefused", "AskNothing", "AskMore", "AskRunning", "AskFailed", "AskArguments", "AskResult", "AskSend", "AskStop", "AskThinking", "AskEventsFound", "AskKnockOn", "AskOverlaps", "AskBrokenLinks", "AskMissedDeadlines", "AskOtherProblems", "AskWaitingForYou", "AskLate", "AskAtRisk", "AskInProgress", "AskNotStarted", "AskWas", "AskTools", "AskNoChanges", "AskPanelLabel", "AskYou", "MyRequests", "MyBell", "MyNothingNew", "MyStart", "MyNote", "MyNoteHint", "MyAcknowledge", "MyAskSwap", "MySwapWith", "MyAnyone", "MySendRequest", "MyAddToCalendar", "MyTimeOff", "MyAskTimeOff", "MyFirstDay", "MyLastDay", "MyReason", "MyReasonHint", "MyWaiting", "MyApproved", "MyDeclined", "MyNoRequests", "MySwapOf", "MyTimeOffOf", "MyApprove", "MyDecline", "MyReminder", "MyRefresh", "MyUpToDate", "MyRequestSent", "MyNoteSaved", "MyInbox", "MyInboxEmpty", "MyFrom", "MyPerson", "MyStarted", "MyMenu", "MyNoteFor",
    ];

    private static readonly Dictionary<string, string[]> Tables = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Dictionary<int, string>> Overrides = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, int>? _index;
#if !NETWASM
    // A server renders many requests at once: the tables are filled on first use and a host's words are process
    // configuration, so every read and write takes this lock there. The browser has one thread and takes none.
    private static readonly object Gate = new();
#endif

    /// <summary>The word for <paramref name="key"/> in <paramref name="language"/> (a host's own first, then the table, then English).</summary>
    public static string Get(string? language, ChromeText key)
    {
#if !NETWASM
        lock (Gate)
#endif
        {
            var lang = Resolve(language);
            if (Overrides.Count > 0 && (Overrides.TryGetValue(lang, out var own) || (language is not null && Overrides.TryGetValue(language, out own))) && own.TryGetValue((int)key, out var word))
            {
                return word;
            }

            var table = TableOf(lang);
            var i = (int)key;
            return table is not null && (uint)i < (uint)table.Length && table[i] is { Length: > 0 } t ? t : TableOf("en")![i];
        }
    }

    /// <summary>The word with {0}, {1} and {2} filled in.</summary>
    public static string Format(string? language, ChromeText key, string a, string b = "", string c = "") =>
        Get(language, key).Replace("{0}", a).Replace("{1}", b).Replace("{2}", c);

    /// <summary>Changes one word in one language (a language of the host's own is fine: the rest of it reads in English).</summary>
    public static void Set(string language, ChromeText key, string text)
    {
#if !NETWASM
        lock (Gate)
#endif
        {
            if (!Overrides.TryGetValue(language, out var own))
            {
                Overrides[language] = own = new Dictionary<int, string>();
            }

            own[(int)key] = text;
        }
    }

    /// <summary>The keys a shipped language has a word for (for its completeness check).</summary>
    public static IReadOnlyList<string> KeysIn(string language)
    {
#if !NETWASM
        lock (Gate)
#endif
        {
            var table = TableOf(language);
            var keys = new List<string>();
            if (table is not null)
            {
                for (var i = 0; i < table.Length; i++)
                {
                    if (table[i] is { Length: > 0 })
                    {
                        keys.Add(Names[i]);
                    }
                }
            }

            return keys;
        }
    }

    /// <summary>Lines of a table that name no key (a typo), for the completeness check.</summary>
    public static IReadOnlyList<string> UnknownIn(string language)
    {
#if !NETWASM
        lock (Gate)
#endif
        {
            var unknown = new List<string>();
            if (Source(language) is { } text)
            {
                foreach (var line in text.Split('\n'))
                {
                    var at = line.IndexOf(" = ", StringComparison.Ordinal);
                    if (line.Trim().Length > 0 && (at < 0 || !Index().ContainsKey(line[..at].Trim())))
                    {
                        unknown.Add(line.Trim());
                    }
                }
            }

            return unknown;
        }
    }

    // "de-CH" reads as "de"; a language with neither its own table nor overrides reads in English.
    private static string Resolve(string? language)
    {
        if (string.IsNullOrEmpty(language))
        {
            return "en";
        }

        if (Source(language) is not null || Overrides.ContainsKey(language))
        {
            return language;
        }

        var dash = language.IndexOf('-');
        return dash > 0 && Source(language[..dash]) is not null ? language[..dash] : language;
    }

    private static Dictionary<string, int> Index()
    {
        if (_index is null)
        {
            _index = new Dictionary<string, int>(Names.Length, StringComparer.Ordinal);
            for (var i = 0; i < Names.Length; i++)
            {
                _index[Names[i]] = i;
            }
        }

        return _index;
    }

    private static string[]? TableOf(string language)
    {
        if (Tables.TryGetValue(language, out var table))
        {
            return table;
        }

        if (Source(language) is not { } text)
        {
            return null;
        }

        table = new string[Names.Length];
        var index = Index();
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var at = line.IndexOf(" = ", StringComparison.Ordinal);
            if (at > 0 && index.TryGetValue(line[..at].Trim(), out var i))
            {
                table[i] = line[(at + 3)..];
            }
        }

        Tables[language] = table;
        return table;
    }

    private static string? Source(string language) => language switch
    {
        "en" => English,
        "de" => German,
        "fr" => French,
        "es" => Spanish,
        "it" => Italian,
        "pt" => Portuguese,
        "nl" => Dutch,
        "sv" => Swedish,
        "zh-Hans" => ChineseSimplified,
        "ja" => Japanese,
        "ar" => Arabic,
        _ => null,
    };

    // English (en).
    private const string English = """
        Today = Today
        GoToToday = Go to today
        Earlier = Earlier
        Later = Later
        Zoom = Zoom
        ZoomIn = Zoom in
        ZoomOut = Zoom out
        FitProject = Fit project
        FitSelection = Fit selection
        Custom = Custom
        Hours = Hours
        Days = Days
        Weeks = Weeks
        Months = Months
        Quarters = Quarters
        FindEvent = Find an event
        FindEventLabel = Find an event by name (Enter for the next match)
        NoMatch = No match
        FilterRows = Filter rows
        FilterRowsLabel = Filter rows by name
        ClearFilter = Clear the row filter
        Undo = Undo
        Redo = Redo
        NothingToUndo = Nothing to undo
        NothingToRedo = Nothing to redo
        UndoThis = Undo “{0}”
        RedoThis = Redo “{0}”
        Level = Level
        LevelOptions = Level options
        LevelOptionsHint = Dates, resources, priority, splits
        View = View
        ViewHint = Lines, rows, footer, bars
        More = More
        MoreTools = More tools
        TimelineTools = Timeline tools
        DateGroup = Date
        History = History
        Selected = {0} selected
        ClearSelection = Clear the selection
        Selection = Selection
        Delete = Delete
        Copy = Copy
        Cut = Cut
        Done = Done
        Cancel = Cancel
        Save = Save
        Close = Close
        Apply = Apply
        Retry = Retry
        Remove = Remove
        None = None
        Off = Off
        Dependencies = Dependencies
        Focus = Focus
        All = All
        TimeRanges = Time ranges
        FilteredEvents = Filtered events
        Hide = Hide
        Dim = Dim
        Rows = Rows
        GroupBy = Group by
        CollapseAll = Collapse all
        ExpandAll = Expand all
        Layout = Layout
        Stack = Stack
        Pack = Pack
        Overlap = Overlap
        LayoutStackHint = Each overlap gets a lane of its own and the row grows.
        LayoutPackHint = Rows keep one height; overlapping bars get thinner lanes.
        LayoutOverlapHint = Rows keep one height; overlapping bars are drawn over each other.
        Density = Density
        Compact = Compact
        Default = Default
        Comfortable = Comfortable
        ZebraRows = Zebra rows
        Footer = Footer
        Summary = Summary
        Events = Events
        Minimap = Minimap
        Histograms = Histograms
        Bars = Bars
        Style = Style
        Soft = Soft
        Solid = Solid
        CriticalPath = Critical path
        Time = Time
        HideWeekends = Hide weekends
        WorkingHoursOnly = Working hours only
        From = From
        To = To
        ToAfterFrom = “To” must be after “From”.
        Language = Language
        TimeZone = Time zone
        SecondZone = Second zone
        FindZone = Find a zone
        CommonZones = Common zones
        OtherZones = Other zones
        YourZone = Your zone
        NoZoneFound = No zone matches
        EditMenu = Edit…
        Rename = Rename
        MarkDone = Mark as done
        MarkNotDone = Mark as not done
        PinHere = Pin here
        Unpin = Unpin
        SplitHere = Split here
        AddDeadlineHere = Add deadline here
        PreviousOnRow = Go to previous on this resource
        NextOnRow = Go to next on this resource
        ZoomToSelection = Zoom to selection
        ZoomToFit = Zoom to fit
        PasteHere = Paste here
        NewEventHere = New event here
        NewMilestoneHere = New milestone here
        EditSeries = Edit series…
        DetachFromSeries = Detach from series
        EditEvent = Edit event
        General = General
        ScheduleTab = Schedule
        ResourcesTab = Resources
        LinksTab = Links
        EventDetails = Event details
        Name = Name
        Resource = Resource
        WorkHours = Work (hours)
        Milestone = Milestone
        Progress = Progress
        NeedsFix = (needs a fix)
        RuleNotMetMark = (a rule is not met)
        SaveWaits = Save waits until the tab with a red dot is fixed.
        Repeat = Repeat
        Repeats = Repeats
        DoesNotRepeat = Does not repeat
        Daily = Every day
        Weekly = Every week
        Monthly = Every month
        Yearly = Every year
        Every = Every
        UnitDays = days
        UnitWeeks = weeks
        UnitMonths = months
        UnitYears = years
        OnDays = On
        OnDayOfMonth = On day {0}
        OnWeekdayOfMonth = On the {0} {1}
        Ordinal1 = first
        Ordinal2 = second
        Ordinal3 = third
        Ordinal4 = fourth
        OrdinalLast = last
        Ends = Ends
        EndsNever = Never
        EndsOnDate = On a date
        EndsAfter = After a number of times
        Times = times
        SkipDates = Skip these dates
        AddDate = Add a date
        NoSkips = None skipped
        RepeatNeedsDay = Pick at least one day.
        SumDaily = Every day
        SumEveryNDays = Every {0} days
        SumWeekly = Every week on {0}
        SumEveryNWeeks = Every {0} weeks on {1}
        SumMonthlyDay = Every month on day {0}
        SumEveryNMonthsDay = Every {0} months on day {1}
        SumMonthlyWeekday = Every month on the {0} {1}
        SumEveryNMonthsWeekday = Every {0} months on the {1} {2}
        SumYearly = Every year on {0}
        SumEveryNYears = Every {0} years on {1}
        SumUntil = {0} until {1}
        SumCount = {0}, {1} times
        SumSkips = {0}, skipping {1}
        ListAnd = {0} and {1}
        ListJoin = {0}, {1}
        RecurringMove = Move a repeating event
        RecurringResize = Change a repeating event
        RecurringRename = Rename a repeating event
        RecurringDelete = Delete a repeating event
        RecurringQuestion = “{0}” repeats. Which ones does this change?
        ThisOne = This one
        ThisOneHint = Only the one on {0}; the others stay as they are.
        ThisAndFollowing = This and following
        ThisAndFollowingHint = The one on {0} and every later one; the earlier ones stay.
        AllOfThem = All of them
        AllHint = Every time “{0}” happens, earlier ones too.
        Sources = Sources
        SourcesTitle = Where the events come from
        Refetch = Load again
        RefetchAll = Load all again
        Loading = Loading…
        HeldCount = {0} events loaded
        SourceFailed = {0} did not load
        SourceFailedWhy = {0} did not load: {1}
        SaveChanges = Save changes
        Unsaved = {0} unsaved
        Saving = Saving…
        Saved = Saved
        SaveFailed = Could not save: {0}
        NothingToSave = Nothing to save
        Unplanned = Unplanned
        ToPlan = {0} to plan
        FindItem = Find a job
        DragHint = Drag one onto a row, or focus it and press Enter, then the arrow keys.
        DragHintTouch = Hold one until it lifts, then drag it onto a row.
        NothingToPlan = Nothing left to plan.
        NoItemMatch = Nothing matches.
        CantGoHere = Can’t go here: {0}
        DurationHours = {0} h
        ShowList = Show the list
        HideList = Hide the list
        Planned = “{0}” planned on {1}
        Export = Export
        ExportCsv = Spreadsheet (CSV)
        ExportImage = Picture (PNG)
        ExportPrint = Print or PDF
        ExportIcs = Calendar file (.ics)
        ImportIcs = Import a calendar file
        CsvWhat = What
        CsvEvents = Events
        CsvRows = Rows as shown
        ImageScale = Size
        Scale1 = Normal
        Scale2 = Double
        ImageArea = Show
        WholePlan = Whole plan
        OnScreen = What is on screen
        Preview = Preview
        Download = Download
        Paper = Paper
        Orientation = Orientation
        Landscape = Landscape
        Portrait = Portrait
        PagesWide = Pages wide
        PageCount = {0} pages
        PrintTitle = Title
        Print = Print
        PdfHint = To save a PDF, pick “Save as PDF” in the print dialog.
        Lines = {0} lines
        ChooseFile = Choose a file
        PasteCalendar = Or paste the calendar text
        ReadText = Read it
        FoundEvents = {0} events found
        LeftOut = Left out
        AddEvents = Add {0} events
        AddedEvents = Added {0} events
        NoEventsFound = No events found in it.
        OnRow = Row
        Deleted = Deleted “{0}”
        LevelTip = Delays events until none overlaps another on its resource, keeping every dependency and calendar; one undo takes it back.
        EmptyState = Drag on a row to add the first event.
        NewEvent = New event
        AddedEvent = Added “{0}”
        ShowAs = Show as
        TimelineView = Timeline
        CalendarView = Calendar
        ViewDay = Day
        ViewWeek = Week
        ViewMonth = Month
        CalendarViewLabel = Calendar view
        PreviousPeriod = Previous
        NextPeriod = Next
        GoToDate = Go to a date
        AllResources = All resources
        ResourcesShown = {0} of {1}
        ShowResources = Show resources
        EventsOnDay = Events on {0}
        NoEventsDay = No events
        CalendarEmpty = Drag across the hours to add the first event.
        LoadingCalendar = Loading the calendar
        ViewList = List
        ViewYear = Year
        ViewDaysN = {0} days
        ViewWeeksN = {0} weeks
        ViewOptions = View options
        ListSpan = The list shows
        ShowEmptyDays = Show empty days
        TintBy = Shade days by
        TintHours = Hours booked
        TintCount = Number of events
        LoadLess = Less
        LoadMore = More
        LoadLegend = Busier days are darker
        ByPerson = By person
        ByPersonHint = A column for each person in the day views
        PrintCalendar = Print calendar
        PrintHint = Pages as they will print, with the date, page numbers and a key to the colours
        PaperLetter = Letter
        PaperLegal = Legal
        PagesCount = {0} pages
        PageOne = 1 page
        PrintPeriods = How many
        NoEventsList = Nothing planned for these days
        SplitView = Split
        MovedAcross = {0} moved to {1}
        RefusedAcross = {0} stays where it was: {1}
        Legend = Key to the colours
        MoreOptions = More options
        OpenFullEditor = Open in the full editor
        FullEditorTitle = Event
        SectionsLabel = Sections
        SecDetails = Details
        SecTime = Time
        SecPeople = People
        SecRules = Rules
        SecLinks = Links
        SecChecklist = Checklist
        SecNotes = Files and notes
        SecActivity = Activity
        SecFields = More fields
        EventType = Type
        TypeTask = Task
        TypeMeeting = Meeting
        TypeShift = Shift
        Colour = Colour
        ColourAuto = Automatic
        ColourN = Colour {0}
        Status = Status
        StatusTodo = Not started
        StatusDoing = In progress
        StatusDone = Done
        StatusBlocked = Blocked
        PercentDone = Percent done
        Priority = Priority
        PriorityLow = Low
        PriorityNormal = Normal
        PriorityHigh = High
        PriorityUrgent = Urgent
        Location = Location
        LocationHint = A room, an address or a call link
        Description = Description
        DescriptionPlaceholder = Notes, an agenda, links…
        Tags = Tags
        TagsPlaceholder = Add a tag
        CreateTag = Create “{0}”
        StartLabel = Start
        EndLabel = End
        Duration = Duration
        DurationHint = Working hours from start to end
        Effort = Effort
        EffortHint = Person-hours: duration × people
        HoursValue = {0} h
        AllDay = All day
        EndsDayOff = Ends {0} because {1} is not a working day
        EndsPartOff = Ends {0} because {1} is not working time
        EndsOvernight = Ends {0}: work stops at {1} and goes on the next working day
        StartsLater = Starts {0}, the first working time after {1}
        PartMorning = {0} morning
        PartAfternoon = {0} afternoon
        ConstraintLabel = Scheduling rule
        ConstraintAsap = As soon as possible
        ConstraintAsapHint = Starts as soon as its links and people allow
        ConstraintMso = Must start on
        ConstraintMsoHint = Starts exactly then, whatever else moves
        ConstraintSnet = Not earlier than
        ConstraintSnetHint = Starts then or later
        ConstraintOther = Another rule (kept)
        DeadlineLabel = Deadline
        DeadlineHint = A warning shows if it ends later
        TimesIn = Times are shown in {0}
        AssignedPeople = Who is on it
        AddPerson = Add a person
        FindPerson = Find a person
        NoPersonMatch = No one matches.
        Units = Share of their time
        RemovePerson = Remove {0}
        LoadOver = {0} is at {1} on {2}
        LoadFine = {0} has room on these days
        EffortDriven = More people finish sooner
        FindFreeTime = Find a free time
        FreeTimeHint = The next times when everyone here is free for {0}
        NoFreeTime = No free time in the next four weeks
        UseThisTime = Use this time
        NeedPerson = Add someone first
        CanMove = Can move
        CanResize = Can change length
        CanReassign = Can change person
        LockedLabel = Locked
        LockedHint = Nothing changes it until it is unlocked
        KeepWithin = Keep within
        KeepWithinHint = It cannot be moved outside these dates
        NoOverlapLabel = No overlap
        NoOverlapHint = A move onto someone’s busy time is refused
        SchedulingMode = Scheduling
        Automatic = Automatic
        AutomaticHint = Moves with its links and people
        Manual = Manual
        ManualHint = Stays where it is put
        WaitsFor = Waits for
        ThenComes = Then comes
        LinkTypeLabel = How they link
        FinishToStart = Finish to start
        StartToStart = Start to start
        FinishToFinish = Finish to finish
        StartToFinish = Start to finish
        LagHours = Lag (hours)
        AddLink = Add a link
        FindEventToLink = Find an event
        LinkCycle = Linking these would make a loop
        NoLinks = No links yet
        AddItem = Add an item
        ItemPlaceholder = What needs doing
        ChecklistDrives = Ticking sets percent done
        ChecklistCount = {0} of {1} done
        MoveUp = Move up
        MoveDown = Move down
        NoItems = Nothing on the list yet
        ReorderHint = Drag the grip, or press Space on it and use the arrows, to reorder
        Files = Files
        AttachFile = Attach a file
        AttachFailed = Could not attach the file: {0}
        NoFiles = No files yet
        Comments = Comments
        AddComment = Add a comment
        Post = Post
        NoComments = No comments yet
        NoActivity = No changes yet
        ActivityChanged = {0} changed {1}
        ActivityCreated = {0} created it
        PlanHistory = Recent edits on the plan
        FieldRequired = Required
        FieldNumber = Enter a number
        FieldMin = At least {0}
        FieldMax = At most {0}
        FieldOption = Choose one of the options
        FieldDate = Enter a date
        FixThese = Fix these before saving
        NameRequired = Give it a name
        EndBeforeStart = The end must be after the start
        PercentRange = Between 0 and 100
        ErrorsCount = {0} things to fix
        Duplicate = Duplicate
        SaveAsTemplate = Save as template
        TemplateName = Template name
        NewFromTemplate = New from template
        SavedTemplates = Saved templates
        TemplateSaved = Saved “{0}” as a template
        Duplicated = Duplicated “{0}”
        MoreActions = More actions
        DiscardTitle = Discard your changes?
        DiscardText = What you changed here is not saved yet.
        Discard = Discard
        KeepEditing = Keep editing
        You = You
        SaveKeys = Ctrl+Enter saves
        RepeatNewHint = Save it first, then set how it repeats
        NewEventFrom = New: {0}
        Unchanged = No changes
        Ask = Ask
        AskTitle = Ask the schedule
        AskPlaceholder = Ask about the schedule
        AskIntro = Ask about late work, conflicts, free time or load, or ask to move something. Nothing changes until you accept.
        AskEnglishOnly = Questions are read in English here; the suggestions work as they are.
        AskRules = Answered by rules on this page: no model, nothing sent.
        AskModel = Answered by a model; every change waits for your Accept.
        AskClear = Clear the conversation
        AskResize = Resize the panel
        AskSuggestions = Suggestions
        AskNotUnderstood = I could not read that. Try one of these:
        AskSelectAll = Select all
        AskShowOnly = Show only these
        AskShowingOnly = Showing only {0} events
        AskShowAll = Show all
        AskUseSlot = Use this slot
        AskSlotFor = For “{0}”
        AskFreeTime = Free time
        AskLoad = Load
        AskOver = Over capacity
        AskBooked = {0} of {1} h
        AskConflicts = Conflicts
        AskShow = Show
        AskProposeFix = Propose a fix
        AskCritical = Critical path
        AskSlack = {0} h slack
        AskEnds = Ends {0}
        AskChanges = What changed
        AskExplain = Why it is here
        AskProposal = Proposed change
        AskAccept = Accept
        AskReject = Reject
        AskAccepted = Accepted
        AskRejected = Rejected
        AskDropped = No longer open
        AskClears = Clears {0}
        AskMakes = Makes {0}
        AskEndMoves = The plan ends {0} (was {1})
        AskMoreChanges = {0} more changes
        AskWorking = Working out the change
        AskApplied = Applied: {0}
        AskRefused = Not possible: {0}
        AskNothing = Nothing found.
        AskMore = {0} more
        AskRunning = Running
        AskFailed = Failed
        AskArguments = Arguments
        AskResult = Result
        AskSend = Send
        AskStop = Stop
        AskThinking = Thinking
        AskEventsFound = {0} events
        AskKnockOn = moves with it
        AskOverlaps = Overlaps
        AskBrokenLinks = Broken links
        AskMissedDeadlines = Missed deadlines
        AskOtherProblems = Other problems
        AskWaitingForYou = Waiting for you to accept
        AskLate = Late
        AskAtRisk = At risk
        AskInProgress = In progress
        AskNotStarted = Not started
        AskWas = was {0}
        AskTools = What ran
        AskNoChanges = Nothing changed.
        AskPanelLabel = Assistant
        AskYou = You
        MyRequests = Requests
        MyBell = {0} changes since you last looked
        MyNothingNew = Nothing new since you last looked
        MyStart = Start
        MyNote = Note
        MyNoteHint = A note for the planner
        MyAcknowledge = Got it
        MyAskSwap = Ask to swap
        MySwapWith = Swap with
        MyAnyone = Anyone
        MySendRequest = Send request
        MyAddToCalendar = Add to calendar (.ics)
        MyTimeOff = Time off
        MyAskTimeOff = Ask for time off
        MyFirstDay = First day
        MyLastDay = Last day
        MyReason = Reason
        MyReasonHint = Holiday, appointment…
        MyWaiting = Waiting
        MyApproved = Approved
        MyDeclined = Declined
        MyNoRequests = No requests yet
        MySwapOf = Swap “{0}”
        MyTimeOffOf = Time off {0}
        MyApprove = Approve
        MyDecline = Decline
        MyReminder = “{0}” starts in {1} min
        MyRefresh = Refresh
        MyUpToDate = Up to date
        MyRequestSent = Request sent
        MyNoteSaved = Note saved
        MyInbox = Requests to answer
        MyInboxEmpty = Nothing waiting
        MyFrom = From {0}
        MyPerson = Person
        MyStarted = Started
        MyMenu = My schedule
        MyNoteFor = Note on “{0}”
        """;

    // German (de).
    private const string German = """
        Today = Heute
        GoToToday = Zu heute
        Earlier = Früher
        Later = Später
        Zoom = Zoom
        ZoomIn = Vergrößern
        ZoomOut = Verkleinern
        FitProject = Projekt einpassen
        FitSelection = Auswahl einpassen
        Custom = Eigene
        Hours = Stunden
        Days = Tage
        Weeks = Wochen
        Months = Monate
        Quarters = Quartale
        FindEvent = Termin suchen
        FindEventLabel = Termin nach Namen suchen (Enter für den nächsten Treffer)
        NoMatch = Kein Treffer
        FilterRows = Zeilen filtern
        FilterRowsLabel = Zeilen nach Namen filtern
        ClearFilter = Zeilenfilter leeren
        Undo = Rückgängig
        Redo = Wiederholen
        NothingToUndo = Nichts rückgängig zu machen
        NothingToRedo = Nichts zu wiederholen
        UndoThis = „{0}“ rückgängig machen
        RedoThis = „{0}“ wiederholen
        Level = Ausgleichen
        LevelOptions = Optionen zum Ausgleichen
        LevelOptionsHint = Daten, Ressourcen, Priorität, Teilungen
        View = Ansicht
        ViewHint = Linien, Zeilen, Fußzeile, Balken
        More = Mehr
        MoreTools = Weitere Werkzeuge
        TimelineTools = Werkzeuge der Zeitleiste
        DateGroup = Datum
        History = Verlauf
        Selected = {0} ausgewählt
        ClearSelection = Auswahl aufheben
        Selection = Auswahl
        Delete = Löschen
        Copy = Kopieren
        Cut = Ausschneiden
        Done = Fertig
        Cancel = Abbrechen
        Save = Speichern
        Close = Schließen
        Apply = Anwenden
        Retry = Erneut versuchen
        Remove = Entfernen
        None = Keine
        Off = Aus
        Dependencies = Abhängigkeiten
        Focus = Fokus
        All = Alle
        TimeRanges = Zeiträume
        FilteredEvents = Gefilterte Termine
        Hide = Ausblenden
        Dim = Abblenden
        Rows = Zeilen
        GroupBy = Gruppieren nach
        CollapseAll = Alle zuklappen
        ExpandAll = Alle aufklappen
        Layout = Anordnung
        Stack = Stapeln
        Pack = Packen
        Overlap = Überlappen
        LayoutStackHint = Jede Überschneidung bekommt eine eigene Spur und die Zeile wächst.
        LayoutPackHint = Zeilen behalten ihre Höhe; überlappende Balken bekommen schmalere Spuren.
        LayoutOverlapHint = Zeilen behalten ihre Höhe; überlappende Balken liegen übereinander.
        Density = Dichte
        Compact = Kompakt
        Default = Standard
        Comfortable = Großzügig
        ZebraRows = Zebrastreifen
        Footer = Fußzeile
        Summary = Zusammenfassung
        Events = Termine
        Minimap = Übersichtskarte
        Histograms = Histogramme
        Bars = Balken
        Style = Stil
        Soft = Weich
        Solid = Kräftig
        CriticalPath = Kritischer Pfad
        Time = Zeit
        HideWeekends = Wochenenden ausblenden
        WorkingHoursOnly = Nur Arbeitszeit
        From = Von
        To = Bis
        ToAfterFrom = „Bis“ muss nach „Von“ liegen.
        Language = Sprache
        TimeZone = Zeitzone
        SecondZone = Zweite Zeitzone
        FindZone = Zeitzone suchen
        CommonZones = Häufige Zeitzonen
        OtherZones = Weitere Zeitzonen
        YourZone = Ihre Zeitzone
        NoZoneFound = Keine Zeitzone passt
        EditMenu = Bearbeiten…
        Rename = Umbenennen
        MarkDone = Als erledigt markieren
        MarkNotDone = Als offen markieren
        PinHere = Hier fixieren
        Unpin = Lösen
        SplitHere = Hier teilen
        AddDeadlineHere = Frist hier setzen
        PreviousOnRow = Zum vorigen dieser Ressource
        NextOnRow = Zum nächsten dieser Ressource
        ZoomToSelection = Auf Auswahl zoomen
        ZoomToFit = Alles zeigen
        PasteHere = Hier einfügen
        NewEventHere = Neuer Termin hier
        NewMilestoneHere = Neuer Meilenstein hier
        EditSeries = Serie bearbeiten…
        DetachFromSeries = Aus der Serie lösen
        EditEvent = Termin bearbeiten
        General = Allgemein
        ScheduleTab = Planung
        ResourcesTab = Ressourcen
        LinksTab = Verknüpfungen
        EventDetails = Termindetails
        Name = Name
        Resource = Ressource
        WorkHours = Arbeit (Stunden)
        Milestone = Meilenstein
        Progress = Fortschritt
        NeedsFix = (muss korrigiert werden)
        RuleNotMetMark = (eine Regel ist nicht erfüllt)
        SaveWaits = Speichern wartet, bis der Reiter mit dem roten Punkt korrigiert ist.
        Repeat = Wiederholen
        Repeats = Wiederholt sich
        DoesNotRepeat = Keine Wiederholung
        Daily = Jeden Tag
        Weekly = Jede Woche
        Monthly = Jeden Monat
        Yearly = Jedes Jahr
        Every = Alle
        UnitDays = Tage
        UnitWeeks = Wochen
        UnitMonths = Monate
        UnitYears = Jahre
        OnDays = Am
        OnDayOfMonth = Am {0}. des Monats
        OnWeekdayOfMonth = Am {0} {1}
        Ordinal1 = ersten
        Ordinal2 = zweiten
        Ordinal3 = dritten
        Ordinal4 = vierten
        OrdinalLast = letzten
        Ends = Endet
        EndsNever = Nie
        EndsOnDate = An einem Datum
        EndsAfter = Nach einer Anzahl
        Times = Mal
        SkipDates = Diese Tage auslassen
        AddDate = Tag hinzufügen
        NoSkips = Keiner ausgelassen
        RepeatNeedsDay = Wählen Sie mindestens einen Tag.
        SumDaily = Jeden Tag
        SumEveryNDays = Alle {0} Tage
        SumWeekly = Jede Woche am {0}
        SumEveryNWeeks = Alle {0} Wochen am {1}
        SumMonthlyDay = Jeden Monat am {0}.
        SumEveryNMonthsDay = Alle {0} Monate am {1}.
        SumMonthlyWeekday = Jeden Monat am {0} {1}
        SumEveryNMonthsWeekday = Alle {0} Monate am {1} {2}
        SumYearly = Jedes Jahr am {0}
        SumEveryNYears = Alle {0} Jahre am {1}
        SumUntil = {0} bis {1}
        SumCount = {0}, {1}-mal
        SumSkips = {0}, außer {1}
        ListAnd = {0} und {1}
        ListJoin = {0}, {1}
        RecurringMove = Wiederkehrenden Termin verschieben
        RecurringResize = Wiederkehrenden Termin ändern
        RecurringRename = Wiederkehrenden Termin umbenennen
        RecurringDelete = Wiederkehrenden Termin löschen
        RecurringQuestion = „{0}“ wiederholt sich. Welche Termine betrifft das?
        ThisOne = Nur diesen
        ThisOneHint = Nur den am {0}; die anderen bleiben, wie sie sind.
        ThisAndFollowing = Diesen und alle folgenden
        ThisAndFollowingHint = Den am {0} und alle späteren; die früheren bleiben.
        AllOfThem = Alle
        AllHint = Jedes Vorkommen von „{0}“, auch frühere.
        Sources = Quellen
        SourcesTitle = Woher die Termine kommen
        Refetch = Neu laden
        RefetchAll = Alle neu laden
        Loading = Wird geladen…
        HeldCount = {0} Termine geladen
        SourceFailed = {0} wurde nicht geladen
        SourceFailedWhy = {0} wurde nicht geladen: {1}
        SaveChanges = Änderungen speichern
        Unsaved = {0} nicht gespeichert
        Saving = Wird gespeichert…
        Saved = Gespeichert
        SaveFailed = Speichern fehlgeschlagen: {0}
        NothingToSave = Nichts zu speichern
        Unplanned = Ungeplant
        ToPlan = {0} zu planen
        FindItem = Auftrag suchen
        DragHint = Auf eine Zeile ziehen, oder fokussieren und Enter drücken, dann die Pfeiltasten.
        DragHintTouch = Halten, bis er sich hebt, dann auf eine Zeile ziehen.
        NothingToPlan = Nichts mehr zu planen.
        NoItemMatch = Nichts passt.
        CantGoHere = Geht hier nicht: {0}
        DurationHours = {0} Std.
        ShowList = Liste zeigen
        HideList = Liste ausblenden
        Planned = „{0}“ geplant auf {1}
        Export = Exportieren
        ExportCsv = Tabelle (CSV)
        ExportImage = Bild (PNG)
        ExportPrint = Drucken oder PDF
        ExportIcs = Kalenderdatei (.ics)
        ImportIcs = Kalenderdatei importieren
        CsvWhat = Was
        CsvEvents = Termine
        CsvRows = Zeilen wie angezeigt
        ImageScale = Größe
        Scale1 = Normal
        Scale2 = Doppelt
        ImageArea = Zeigen
        WholePlan = Ganzer Plan
        OnScreen = Was zu sehen ist
        Preview = Vorschau
        Download = Herunterladen
        Paper = Papier
        Orientation = Ausrichtung
        Landscape = Querformat
        Portrait = Hochformat
        PagesWide = Seiten nebeneinander
        PageCount = {0} Seiten
        PrintTitle = Titel
        Print = Drucken
        PdfHint = Für ein PDF im Druckdialog „Als PDF speichern“ wählen.
        Lines = {0} Zeilen
        ChooseFile = Datei wählen
        PasteCalendar = Oder den Kalendertext einfügen
        ReadText = Einlesen
        FoundEvents = {0} Termine gefunden
        LeftOut = Ausgelassen
        AddEvents = {0} Termine hinzufügen
        AddedEvents = {0} Termine hinzugefügt
        NoEventsFound = Keine Termine darin gefunden.
        OnRow = Zeile
        Deleted = „{0}“ gelöscht
        LevelTip = Verschiebt Termine, bis sich auf keiner Ressource mehr zwei überschneiden, unter Wahrung aller Abhängigkeiten und Kalender; ein Rückgängig nimmt es zurück.
        EmptyState = Auf einer Zeile ziehen, um den ersten Termin anzulegen.
        NewEvent = Neuer Termin
        AddedEvent = „{0}“ hinzugefügt
        ShowAs = Anzeigen als
        TimelineView = Zeitleiste
        CalendarView = Kalender
        ViewDay = Tag
        ViewWeek = Woche
        ViewMonth = Monat
        CalendarViewLabel = Kalenderansicht
        PreviousPeriod = Zurück
        NextPeriod = Weiter
        GoToDate = Zu einem Datum
        AllResources = Alle Ressourcen
        ResourcesShown = {0} von {1}
        ShowResources = Ressourcen zeigen
        EventsOnDay = Termine am {0}
        NoEventsDay = Keine Termine
        CalendarEmpty = Über die Stunden ziehen, um den ersten Termin anzulegen.
        LoadingCalendar = Kalender wird geladen
        ViewList = Liste
        ViewYear = Jahr
        ViewDaysN = {0} Tage
        ViewWeeksN = {0} Wochen
        ViewOptions = Ansichtsoptionen
        ListSpan = Die Liste zeigt
        ShowEmptyDays = Leere Tage zeigen
        TintBy = Tage färben nach
        TintHours = Gebuchte Stunden
        TintCount = Anzahl Termine
        LoadLess = Weniger
        LoadMore = Mehr
        LoadLegend = Vollere Tage sind dunkler
        ByPerson = Nach Person
        ByPersonHint = Eine Spalte je Person in den Tagesansichten
        PrintCalendar = Kalender drucken
        PrintHint = Seiten wie gedruckt, mit Datum, Seitenzahlen und Farblegende
        PaperLetter = Letter
        PaperLegal = Legal
        PagesCount = {0} Seiten
        PageOne = 1 Seite
        PrintPeriods = Wie viele
        NoEventsList = Für diese Tage ist nichts geplant
        SplitView = Geteilt
        MovedAcross = {0} verschoben auf {1}
        RefusedAcross = {0} bleibt, wo es war: {1}
        Legend = Farblegende
        MoreOptions = Weitere Optionen
        OpenFullEditor = Im vollen Editor öffnen
        FullEditorTitle = Termin
        SectionsLabel = Abschnitte
        SecDetails = Details
        SecTime = Zeit
        SecPeople = Personen
        SecRules = Regeln
        SecLinks = Verknüpfungen
        SecChecklist = Checkliste
        SecNotes = Dateien und Notizen
        SecActivity = Verlauf
        SecFields = Weitere Felder
        EventType = Art
        TypeTask = Aufgabe
        TypeMeeting = Besprechung
        TypeShift = Schicht
        Colour = Farbe
        ColourAuto = Automatisch
        ColourN = Farbe {0}
        Status = Status
        StatusTodo = Nicht begonnen
        StatusDoing = In Arbeit
        StatusDone = Erledigt
        StatusBlocked = Blockiert
        PercentDone = Prozent erledigt
        Priority = Priorität
        PriorityLow = Niedrig
        PriorityNormal = Normal
        PriorityHigh = Hoch
        PriorityUrgent = Dringend
        Location = Ort
        LocationHint = Ein Raum, eine Adresse oder ein Anruflink
        Description = Beschreibung
        DescriptionPlaceholder = Notizen, eine Tagesordnung, Links …
        Tags = Schlagwörter
        TagsPlaceholder = Schlagwort hinzufügen
        CreateTag = „{0}“ anlegen
        StartLabel = Beginn
        EndLabel = Ende
        Duration = Dauer
        DurationHint = Arbeitsstunden von Beginn bis Ende
        Effort = Aufwand
        EffortHint = Personenstunden: Dauer × Personen
        HoursValue = {0} Std.
        AllDay = Ganztägig
        EndsDayOff = Endet {0}, weil {1} kein Arbeitstag ist
        EndsPartOff = Endet {0}, weil {1} keine Arbeitszeit ist
        EndsOvernight = Endet {0}: Die Arbeit ruht ab {1} und geht am nächsten Arbeitstag weiter
        StartsLater = Beginnt {0}, der ersten Arbeitszeit nach {1}
        PartMorning = {0} Vormittag
        PartAfternoon = {0} Nachmittag
        ConstraintLabel = Terminregel
        ConstraintAsap = So früh wie möglich
        ConstraintAsapHint = Beginnt, sobald Verknüpfungen und Personen es erlauben
        ConstraintMso = Muss beginnen am
        ConstraintMsoHint = Beginnt genau dann, egal was sich sonst verschiebt
        ConstraintSnet = Nicht früher als
        ConstraintSnetHint = Beginnt dann oder später
        ConstraintOther = Andere Regel (bleibt)
        DeadlineLabel = Frist
        DeadlineHint = Eine Warnung erscheint, wenn es später endet
        TimesIn = Zeiten in {0}
        AssignedPeople = Wer daran arbeitet
        AddPerson = Person hinzufügen
        FindPerson = Person suchen
        NoPersonMatch = Niemand passt.
        Units = Anteil ihrer Zeit
        RemovePerson = {0} entfernen
        LoadOver = {0} ist am {2} zu {1} ausgelastet
        LoadFine = {0} hat an diesen Tagen Zeit
        EffortDriven = Mehr Personen sind schneller fertig
        FindFreeTime = Freie Zeit finden
        FreeTimeHint = Die nächsten Zeiten, an denen alle hier {0} frei sind
        NoFreeTime = Keine freie Zeit in den nächsten vier Wochen
        UseThisTime = Diese Zeit nehmen
        NeedPerson = Erst jemanden hinzufügen
        CanMove = Verschiebbar
        CanResize = Länge änderbar
        CanReassign = Person änderbar
        LockedLabel = Gesperrt
        LockedHint = Nichts ändert es, bis es entsperrt ist
        KeepWithin = Nur zwischen
        KeepWithinHint = Es kann nicht außerhalb dieser Daten liegen
        NoOverlapLabel = Keine Überschneidung
        NoOverlapHint = Ein Verschieben in belegte Zeit wird abgelehnt
        SchedulingMode = Planung
        Automatic = Automatisch
        AutomaticHint = Folgt Verknüpfungen und Personen
        Manual = Manuell
        ManualHint = Bleibt, wo es steht
        WaitsFor = Wartet auf
        ThenComes = Danach kommt
        LinkTypeLabel = Art der Verknüpfung
        FinishToStart = Ende–Anfang
        StartToStart = Anfang–Anfang
        FinishToFinish = Ende–Ende
        StartToFinish = Anfang–Ende
        LagHours = Versatz (Std.)
        AddLink = Verknüpfung hinzufügen
        FindEventToLink = Termin suchen
        LinkCycle = Diese Verknüpfung würde einen Kreis bilden
        NoLinks = Noch keine Verknüpfungen
        AddItem = Eintrag hinzufügen
        ItemPlaceholder = Was zu tun ist
        ChecklistDrives = Abhaken setzt den Fortschritt
        ChecklistCount = {0} von {1} erledigt
        MoveUp = Nach oben
        MoveDown = Nach unten
        NoItems = Noch nichts auf der Liste
        ReorderHint = Zum Sortieren am Griff ziehen oder Leertaste und Pfeiltasten nutzen
        Files = Dateien
        AttachFile = Datei anhängen
        AttachFailed = Datei konnte nicht angehängt werden: {0}
        NoFiles = Noch keine Dateien
        Comments = Kommentare
        AddComment = Kommentar schreiben
        Post = Senden
        NoComments = Noch keine Kommentare
        NoActivity = Noch keine Änderungen
        ActivityChanged = {0} änderte {1}
        ActivityCreated = {0} hat es angelegt
        PlanHistory = Letzte Änderungen am Plan
        FieldRequired = Pflichtfeld
        FieldNumber = Eine Zahl eingeben
        FieldMin = Mindestens {0}
        FieldMax = Höchstens {0}
        FieldOption = Eine der Optionen wählen
        FieldDate = Ein Datum eingeben
        FixThese = Vor dem Speichern beheben
        NameRequired = Einen Namen angeben
        EndBeforeStart = Das Ende muss nach dem Beginn liegen
        PercentRange = Zwischen 0 und 100
        ErrorsCount = {0} Punkte zu beheben
        Duplicate = Duplizieren
        SaveAsTemplate = Als Vorlage speichern
        TemplateName = Name der Vorlage
        NewFromTemplate = Neu aus Vorlage
        SavedTemplates = Gespeicherte Vorlagen
        TemplateSaved = „{0}“ als Vorlage gespeichert
        Duplicated = „{0}“ dupliziert
        MoreActions = Weitere Aktionen
        DiscardTitle = Änderungen verwerfen?
        DiscardText = Was Sie hier geändert haben, ist noch nicht gespeichert.
        Discard = Verwerfen
        KeepEditing = Weiter bearbeiten
        You = Sie
        SaveKeys = Strg+Eingabe speichert
        RepeatNewHint = Erst speichern, dann die Wiederholung festlegen
        NewEventFrom = Neu: {0}
        Unchanged = Keine Änderungen
        Ask = Fragen
        AskTitle = Den Plan fragen
        AskPlaceholder = Frage zum Plan
        AskIntro = Frag nach verspäteter Arbeit, Konflikten, freier Zeit oder Auslastung, oder lass etwas verschieben. Nichts ändert sich, bevor du annimmst.
        AskEnglishOnly = Fragen werden hier auf Englisch gelesen; die Vorschläge funktionieren so, wie sie sind.
        AskRules = Beantwortet von Regeln auf dieser Seite: kein Modell, nichts wird gesendet.
        AskModel = Beantwortet von einem Modell; jede Änderung wartet auf dein Annehmen.
        AskClear = Unterhaltung leeren
        AskResize = Bereich anpassen
        AskSuggestions = Vorschläge
        AskNotUnderstood = Das konnte ich nicht lesen. Versuch eines davon:
        AskSelectAll = Alle auswählen
        AskShowOnly = Nur diese zeigen
        AskShowingOnly = Nur {0} Ereignisse sichtbar
        AskShowAll = Alle zeigen
        AskUseSlot = Diesen Termin nehmen
        AskSlotFor = Für „{0}“
        AskFreeTime = Freie Zeit
        AskLoad = Auslastung
        AskOver = Über Kapazität
        AskBooked = {0} von {1} Std.
        AskConflicts = Konflikte
        AskShow = Zeigen
        AskProposeFix = Lösung vorschlagen
        AskCritical = Kritischer Pfad
        AskSlack = {0} Std. Puffer
        AskEnds = Endet {0}
        AskChanges = Was sich geändert hat
        AskExplain = Warum es hier liegt
        AskProposal = Vorgeschlagene Änderung
        AskAccept = Annehmen
        AskReject = Ablehnen
        AskAccepted = Angenommen
        AskRejected = Abgelehnt
        AskDropped = Nicht mehr offen
        AskClears = Behebt {0}
        AskMakes = Erzeugt {0}
        AskEndMoves = Der Plan endet {0} (war {1})
        AskMoreChanges = {0} weitere Änderungen
        AskWorking = Änderung wird berechnet
        AskApplied = Übernommen: {0}
        AskRefused = Nicht möglich: {0}
        AskNothing = Nichts gefunden.
        AskMore = {0} weitere
        AskRunning = Läuft
        AskFailed = Fehlgeschlagen
        AskArguments = Argumente
        AskResult = Ergebnis
        AskSend = Senden
        AskStop = Stopp
        AskThinking = Denkt nach
        AskEventsFound = {0} Ereignisse
        AskKnockOn = bewegt sich mit
        AskOverlaps = Überschneidungen
        AskBrokenLinks = Verletzte Abhängigkeiten
        AskMissedDeadlines = Verpasste Fristen
        AskOtherProblems = Weitere Probleme
        AskWaitingForYou = Wartet auf dein Annehmen
        AskLate = Verspätet
        AskAtRisk = Gefährdet
        AskInProgress = In Arbeit
        AskNotStarted = Nicht begonnen
        AskWas = war {0}
        AskTools = Was ausgeführt wurde
        AskNoChanges = Nichts geändert.
        AskPanelLabel = Assistent
        AskYou = Du
        MyRequests = Anfragen
        MyBell = {0} Änderungen seit deinem letzten Blick
        MyNothingNew = Nichts Neues seit deinem letzten Blick
        MyStart = Beginnen
        MyNote = Notiz
        MyNoteHint = Eine Notiz für die Planung
        MyAcknowledge = Verstanden
        MyAskSwap = Tausch anfragen
        MySwapWith = Tauschen mit
        MyAnyone = Egal wer
        MySendRequest = Anfrage senden
        MyAddToCalendar = Zum Kalender (.ics)
        MyTimeOff = Freie Tage
        MyAskTimeOff = Freie Tage beantragen
        MyFirstDay = Erster Tag
        MyLastDay = Letzter Tag
        MyReason = Grund
        MyReasonHint = Urlaub, Termin…
        MyWaiting = Offen
        MyApproved = Genehmigt
        MyDeclined = Abgelehnt
        MyNoRequests = Noch keine Anfragen
        MySwapOf = Tausch „{0}“
        MyTimeOffOf = Frei {0}
        MyApprove = Genehmigen
        MyDecline = Ablehnen
        MyReminder = „{0}“ beginnt in {1} Min.
        MyRefresh = Aktualisieren
        MyUpToDate = Aktuell
        MyRequestSent = Anfrage gesendet
        MyNoteSaved = Notiz gespeichert
        MyInbox = Offene Anfragen
        MyInboxEmpty = Nichts offen
        MyFrom = Von {0}
        MyPerson = Person
        MyStarted = Begonnen
        MyMenu = Mein Plan
        MyNoteFor = Notiz zu „{0}“
        """;

    // French (fr).
    private const string French = """
        Today = Aujourd’hui
        GoToToday = Aller à aujourd’hui
        Earlier = Plus tôt
        Later = Plus tard
        Zoom = Zoom
        ZoomIn = Zoom avant
        ZoomOut = Zoom arrière
        FitProject = Ajuster au projet
        FitSelection = Ajuster à la sélection
        Custom = Personnalisé
        Hours = Heures
        Days = Jours
        Weeks = Semaines
        Months = Mois
        Quarters = Trimestres
        FindEvent = Chercher un événement
        FindEventLabel = Chercher un événement par son nom (Entrée pour le suivant)
        NoMatch = Aucun résultat
        FilterRows = Filtrer les lignes
        FilterRowsLabel = Filtrer les lignes par nom
        ClearFilter = Effacer le filtre des lignes
        Undo = Annuler
        Redo = Rétablir
        NothingToUndo = Rien à annuler
        NothingToRedo = Rien à rétablir
        UndoThis = Annuler « {0} »
        RedoThis = Rétablir « {0} »
        Level = Niveler
        LevelOptions = Options de nivellement
        LevelOptionsHint = Dates, ressources, priorité, fractionnements
        View = Affichage
        ViewHint = Liens, lignes, pied, barres
        More = Plus
        MoreTools = Autres outils
        TimelineTools = Outils de la frise
        DateGroup = Date
        History = Historique
        Selected = {0} sélectionné(s)
        ClearSelection = Effacer la sélection
        Selection = Sélection
        Delete = Supprimer
        Copy = Copier
        Cut = Couper
        Done = Terminé
        Cancel = Annuler
        Save = Enregistrer
        Close = Fermer
        Apply = Appliquer
        Retry = Réessayer
        Remove = Retirer
        None = Aucun
        Off = Désactivé
        Dependencies = Dépendances
        Focus = Focus
        All = Tous
        TimeRanges = Plages horaires
        FilteredEvents = Événements filtrés
        Hide = Masquer
        Dim = Atténuer
        Rows = Lignes
        GroupBy = Grouper par
        CollapseAll = Tout replier
        ExpandAll = Tout déplier
        Layout = Disposition
        Stack = Empiler
        Pack = Tasser
        Overlap = Superposer
        LayoutStackHint = Chaque chevauchement a sa propre voie et la ligne s’agrandit.
        LayoutPackHint = Les lignes gardent leur hauteur ; les barres qui se chevauchent ont des voies plus fines.
        LayoutOverlapHint = Les lignes gardent leur hauteur ; les barres qui se chevauchent sont dessinées l’une sur l’autre.
        Density = Densité
        Compact = Compacte
        Default = Par défaut
        Comfortable = Aérée
        ZebraRows = Lignes alternées
        Footer = Pied
        Summary = Résumé
        Events = Événements
        Minimap = Mini-carte
        Histograms = Histogrammes
        Bars = Barres
        Style = Style
        Soft = Doux
        Solid = Plein
        CriticalPath = Chemin critique
        Time = Temps
        HideWeekends = Masquer les week-ends
        WorkingHoursOnly = Heures ouvrées seulement
        From = De
        To = À
        ToAfterFrom = « À » doit être après « De ».
        Language = Langue
        TimeZone = Fuseau horaire
        SecondZone = Second fuseau
        FindZone = Chercher un fuseau
        CommonZones = Fuseaux courants
        OtherZones = Autres fuseaux
        YourZone = Votre fuseau
        NoZoneFound = Aucun fuseau ne correspond
        EditMenu = Modifier…
        Rename = Renommer
        MarkDone = Marquer comme fait
        MarkNotDone = Marquer comme non fait
        PinHere = Épingler ici
        Unpin = Désépingler
        SplitHere = Fractionner ici
        AddDeadlineHere = Ajouter une échéance ici
        PreviousOnRow = Aller au précédent sur cette ressource
        NextOnRow = Aller au suivant sur cette ressource
        ZoomToSelection = Zoomer sur la sélection
        ZoomToFit = Tout afficher
        PasteHere = Coller ici
        NewEventHere = Nouvel événement ici
        NewMilestoneHere = Nouveau jalon ici
        EditSeries = Modifier la série…
        DetachFromSeries = Détacher de la série
        EditEvent = Modifier l’événement
        General = Général
        ScheduleTab = Planification
        ResourcesTab = Ressources
        LinksTab = Liens
        EventDetails = Détails de l’événement
        Name = Nom
        Resource = Ressource
        WorkHours = Travail (heures)
        Milestone = Jalon
        Progress = Avancement
        NeedsFix = (à corriger)
        RuleNotMetMark = (une règle n’est pas respectée)
        SaveWaits = L’enregistrement attend que l’onglet au point rouge soit corrigé.
        Repeat = Répéter
        Repeats = Se répète
        DoesNotRepeat = Ne se répète pas
        Daily = Chaque jour
        Weekly = Chaque semaine
        Monthly = Chaque mois
        Yearly = Chaque année
        Every = Tous les
        UnitDays = jours
        UnitWeeks = semaines
        UnitMonths = mois
        UnitYears = ans
        OnDays = Le
        OnDayOfMonth = Le {0} du mois
        OnWeekdayOfMonth = Le {0} {1}
        Ordinal1 = premier
        Ordinal2 = deuxième
        Ordinal3 = troisième
        Ordinal4 = quatrième
        OrdinalLast = dernier
        Ends = Se termine
        EndsNever = Jamais
        EndsOnDate = À une date
        EndsAfter = Après un nombre de fois
        Times = fois
        SkipDates = Sauter ces dates
        AddDate = Ajouter une date
        NoSkips = Aucune sautée
        RepeatNeedsDay = Choisissez au moins un jour.
        SumDaily = Chaque jour
        SumEveryNDays = Tous les {0} jours
        SumWeekly = Chaque semaine le {0}
        SumEveryNWeeks = Toutes les {0} semaines le {1}
        SumMonthlyDay = Chaque mois le {0}
        SumEveryNMonthsDay = Tous les {0} mois le {1}
        SumMonthlyWeekday = Chaque mois le {0} {1}
        SumEveryNMonthsWeekday = Tous les {0} mois le {1} {2}
        SumYearly = Chaque année le {0}
        SumEveryNYears = Tous les {0} ans le {1}
        SumUntil = {0} jusqu’au {1}
        SumCount = {0}, {1} fois
        SumSkips = {0}, sauf le {1}
        ListAnd = {0} et {1}
        ListJoin = {0}, {1}
        RecurringMove = Déplacer un événement récurrent
        RecurringResize = Modifier un événement récurrent
        RecurringRename = Renommer un événement récurrent
        RecurringDelete = Supprimer un événement récurrent
        RecurringQuestion = « {0} » se répète. Lesquels sont concernés ?
        ThisOne = Celui-ci
        ThisOneHint = Seulement celui du {0} ; les autres restent tels quels.
        ThisAndFollowing = Celui-ci et les suivants
        ThisAndFollowingHint = Celui du {0} et tous les suivants ; les précédents restent.
        AllOfThem = Tous
        AllHint = Chaque occurrence de « {0} », les précédentes aussi.
        Sources = Sources
        SourcesTitle = D’où viennent les événements
        Refetch = Recharger
        RefetchAll = Tout recharger
        Loading = Chargement…
        HeldCount = {0} événements chargés
        SourceFailed = {0} n’a pas été chargé
        SourceFailedWhy = {0} n’a pas été chargé : {1}
        SaveChanges = Enregistrer les modifications
        Unsaved = {0} non enregistré(s)
        Saving = Enregistrement…
        Saved = Enregistré
        SaveFailed = Échec de l’enregistrement : {0}
        NothingToSave = Rien à enregistrer
        Unplanned = Non planifié
        ToPlan = {0} à planifier
        FindItem = Chercher une tâche
        DragHint = Faites-en glisser une sur une ligne, ou sélectionnez-la et appuyez sur Entrée, puis les flèches.
        DragHintTouch = Maintenez-en une jusqu’à ce qu’elle se soulève, puis glissez-la sur une ligne.
        NothingToPlan = Plus rien à planifier.
        NoItemMatch = Aucun résultat.
        CantGoHere = Impossible ici : {0}
        DurationHours = {0} h
        ShowList = Afficher la liste
        HideList = Masquer la liste
        Planned = « {0} » planifié sur {1}
        Export = Exporter
        ExportCsv = Tableur (CSV)
        ExportImage = Image (PNG)
        ExportPrint = Imprimer ou PDF
        ExportIcs = Fichier calendrier (.ics)
        ImportIcs = Importer un fichier calendrier
        CsvWhat = Contenu
        CsvEvents = Événements
        CsvRows = Lignes affichées
        ImageScale = Taille
        Scale1 = Normale
        Scale2 = Double
        ImageArea = Montrer
        WholePlan = Tout le planning
        OnScreen = Ce qui est à l’écran
        Preview = Aperçu
        Download = Télécharger
        Paper = Papier
        Orientation = Orientation
        Landscape = Paysage
        Portrait = Portrait
        PagesWide = Pages en largeur
        PageCount = {0} pages
        PrintTitle = Titre
        Print = Imprimer
        PdfHint = Pour un PDF, choisissez « Enregistrer au format PDF » dans la boîte d’impression.
        Lines = {0} lignes
        ChooseFile = Choisir un fichier
        PasteCalendar = Ou collez le texte du calendrier
        ReadText = Lire
        FoundEvents = {0} événements trouvés
        LeftOut = Laissés de côté
        AddEvents = Ajouter {0} événements
        AddedEvents = {0} événements ajoutés
        NoEventsFound = Aucun événement trouvé.
        OnRow = Ligne
        Deleted = « {0} » supprimé
        LevelTip = Retarde les événements jusqu’à ce qu’aucun n’en chevauche un autre sur sa ressource, en respectant chaque dépendance et calendrier ; une annulation revient en arrière.
        EmptyState = Glissez sur une ligne pour ajouter le premier événement.
        NewEvent = Nouvel événement
        AddedEvent = « {0} » ajouté
        ShowAs = Afficher en
        TimelineView = Chronologie
        CalendarView = Calendrier
        ViewDay = Jour
        ViewWeek = Semaine
        ViewMonth = Mois
        CalendarViewLabel = Vue du calendrier
        PreviousPeriod = Précédent
        NextPeriod = Suivant
        GoToDate = Aller à une date
        AllResources = Toutes les ressources
        ResourcesShown = {0} sur {1}
        ShowResources = Ressources affichées
        EventsOnDay = Événements du {0}
        NoEventsDay = Aucun événement
        CalendarEmpty = Glissez sur les heures pour ajouter le premier événement.
        LoadingCalendar = Chargement du calendrier
        ViewList = Liste
        ViewYear = Année
        ViewDaysN = {0} jours
        ViewWeeksN = {0} semaines
        ViewOptions = Options d’affichage
        ListSpan = La liste montre
        ShowEmptyDays = Afficher les jours vides
        TintBy = Teinter les jours selon
        TintHours = Heures réservées
        TintCount = Nombre d’événements
        LoadLess = Moins
        LoadMore = Plus
        LoadLegend = Les jours chargés sont plus foncés
        ByPerson = Par personne
        ByPersonHint = Une colonne par personne dans les vues de jours
        PrintCalendar = Imprimer le calendrier
        PrintHint = Les pages telles qu’imprimées, avec la date, les numéros de page et la légende des couleurs
        PaperLetter = Lettre US
        PaperLegal = Légal US
        PagesCount = {0} pages
        PageOne = 1 page
        PrintPeriods = Combien
        NoEventsList = Rien de prévu pour ces jours
        SplitView = Partagé
        MovedAcross = {0} déplacé au {1}
        RefusedAcross = {0} reste à sa place : {1}
        Legend = Légende des couleurs
        MoreOptions = Plus d’options
        OpenFullEditor = Ouvrir dans l’éditeur complet
        FullEditorTitle = Événement
        SectionsLabel = Sections
        SecDetails = Détails
        SecTime = Horaire
        SecPeople = Personnes
        SecRules = Règles
        SecLinks = Liens
        SecChecklist = Liste de contrôle
        SecNotes = Fichiers et notes
        SecActivity = Activité
        SecFields = Autres champs
        EventType = Type
        TypeTask = Tâche
        TypeMeeting = Réunion
        TypeShift = Service
        Colour = Couleur
        ColourAuto = Automatique
        ColourN = Couleur {0}
        Status = Statut
        StatusTodo = Pas commencé
        StatusDoing = En cours
        StatusDone = Terminé
        StatusBlocked = Bloqué
        PercentDone = Pourcentage fait
        Priority = Priorité
        PriorityLow = Basse
        PriorityNormal = Normale
        PriorityHigh = Haute
        PriorityUrgent = Urgente
        Location = Lieu
        LocationHint = Une salle, une adresse ou un lien d’appel
        Description = Description
        DescriptionPlaceholder = Notes, ordre du jour, liens…
        Tags = Étiquettes
        TagsPlaceholder = Ajouter une étiquette
        CreateTag = Créer « {0} »
        StartLabel = Début
        EndLabel = Fin
        Duration = Durée
        DurationHint = Heures ouvrées du début à la fin
        Effort = Effort
        EffortHint = Heures-personnes : durée × personnes
        HoursValue = {0} h
        AllDay = Toute la journée
        EndsDayOff = Se termine {0} car {1} n’est pas un jour ouvré
        EndsPartOff = Se termine {0} car {1} n’est pas travaillé
        EndsOvernight = Se termine {0} : le travail s’arrête à {1} et reprend le jour ouvré suivant
        StartsLater = Commence {0}, premier moment travaillé après {1}
        PartMorning = {0} matin
        PartAfternoon = {0} après-midi
        ConstraintLabel = Règle de planification
        ConstraintAsap = Dès que possible
        ConstraintAsapHint = Commence dès que ses liens et ses personnes le permettent
        ConstraintMso = Doit commencer le
        ConstraintMsoHint = Commence exactement à cette date, quoi qu’il arrive
        ConstraintSnet = Pas avant
        ConstraintSnetHint = Commence à cette date ou plus tard
        ConstraintOther = Autre règle (conservée)
        DeadlineLabel = Échéance
        DeadlineHint = Un avertissement s’affiche s’il finit plus tard
        TimesIn = Heures affichées en {0}
        AssignedPeople = Qui s’en occupe
        AddPerson = Ajouter une personne
        FindPerson = Trouver une personne
        NoPersonMatch = Personne ne correspond.
        Units = Part de leur temps
        RemovePerson = Retirer {0}
        LoadOver = {0} est à {1} le {2}
        LoadFine = {0} est disponible ces jours-là
        EffortDriven = Plus de personnes finissent plus tôt
        FindFreeTime = Trouver un créneau libre
        FreeTimeHint = Les prochains moments où tous sont libres pendant {0}
        NoFreeTime = Aucun créneau libre dans les quatre prochaines semaines
        UseThisTime = Prendre ce créneau
        NeedPerson = Ajoutez d’abord quelqu’un
        CanMove = Peut être déplacé
        CanResize = Durée modifiable
        CanReassign = Personne modifiable
        LockedLabel = Verrouillé
        LockedHint = Rien ne le modifie tant qu’il est verrouillé
        KeepWithin = Garder entre
        KeepWithinHint = Il ne peut pas sortir de ces dates
        NoOverlapLabel = Pas de chevauchement
        NoOverlapHint = Un déplacement sur un créneau occupé est refusé
        SchedulingMode = Planification
        Automatic = Automatique
        AutomaticHint = Suit ses liens et ses personnes
        Manual = Manuelle
        ManualHint = Reste où il est placé
        WaitsFor = Attend
        ThenComes = Ensuite vient
        LinkTypeLabel = Type de lien
        FinishToStart = Fin à début
        StartToStart = Début à début
        FinishToFinish = Fin à fin
        StartToFinish = Début à fin
        LagHours = Décalage (h)
        AddLink = Ajouter un lien
        FindEventToLink = Trouver un événement
        LinkCycle = Ce lien créerait une boucle
        NoLinks = Aucun lien pour l’instant
        AddItem = Ajouter un élément
        ItemPlaceholder = Ce qu’il faut faire
        ChecklistDrives = Cocher règle le pourcentage fait
        ChecklistCount = {0} sur {1} faits
        MoveUp = Monter
        MoveDown = Descendre
        NoItems = Rien dans la liste pour l’instant
        ReorderHint = Faites glisser la poignée, ou Espace puis les flèches, pour réordonner
        Files = Fichiers
        AttachFile = Joindre un fichier
        AttachFailed = Impossible de joindre le fichier : {0}
        NoFiles = Aucun fichier pour l’instant
        Comments = Commentaires
        AddComment = Ajouter un commentaire
        Post = Publier
        NoComments = Aucun commentaire pour l’instant
        NoActivity = Aucune modification pour l’instant
        ActivityChanged = {0} a modifié {1}
        ActivityCreated = {0} l’a créé
        PlanHistory = Dernières modifications du plan
        FieldRequired = Obligatoire
        FieldNumber = Saisissez un nombre
        FieldMin = Au moins {0}
        FieldMax = Au plus {0}
        FieldOption = Choisissez une des options
        FieldDate = Saisissez une date
        FixThese = À corriger avant d’enregistrer
        NameRequired = Donnez-lui un nom
        EndBeforeStart = La fin doit être après le début
        PercentRange = Entre 0 et 100
        ErrorsCount = {0} points à corriger
        Duplicate = Dupliquer
        SaveAsTemplate = Enregistrer comme modèle
        TemplateName = Nom du modèle
        NewFromTemplate = Nouveau depuis un modèle
        SavedTemplates = Modèles enregistrés
        TemplateSaved = « {0} » enregistré comme modèle
        Duplicated = « {0} » dupliqué
        MoreActions = Plus d’actions
        DiscardTitle = Abandonner vos modifications ?
        DiscardText = Vos modifications ici ne sont pas encore enregistrées.
        Discard = Abandonner
        KeepEditing = Continuer
        You = Vous
        SaveKeys = Ctrl+Entrée enregistre
        RepeatNewHint = Enregistrez d’abord, puis réglez la répétition
        NewEventFrom = Nouveau : {0}
        Unchanged = Aucune modification
        Ask = Demander
        AskTitle = Interroger le planning
        AskPlaceholder = Une question sur le planning
        AskIntro = Demandez le travail en retard, les conflits, le temps libre ou la charge, ou faites déplacer quelque chose. Rien ne change avant que vous acceptiez.
        AskEnglishOnly = Les questions sont lues en anglais ici ; les suggestions fonctionnent telles quelles.
        AskRules = Réponses par des règles sur cette page : aucun modèle, rien n'est envoyé.
        AskModel = Réponses d'un modèle ; chaque changement attend votre acceptation.
        AskClear = Effacer la conversation
        AskResize = Redimensionner le panneau
        AskSuggestions = Suggestions
        AskNotUnderstood = Je n'ai pas compris. Essayez l'une de celles-ci :
        AskSelectAll = Tout sélectionner
        AskShowOnly = N'afficher que ceux-ci
        AskShowingOnly = Seulement {0} événements affichés
        AskShowAll = Tout afficher
        AskUseSlot = Utiliser ce créneau
        AskSlotFor = Pour « {0} »
        AskFreeTime = Temps libre
        AskLoad = Charge
        AskOver = Surchargé
        AskBooked = {0} sur {1} h
        AskConflicts = Conflits
        AskShow = Afficher
        AskProposeFix = Proposer une solution
        AskCritical = Chemin critique
        AskSlack = {0} h de marge
        AskEnds = Fin {0}
        AskChanges = Ce qui a changé
        AskExplain = Pourquoi il est ici
        AskProposal = Changement proposé
        AskAccept = Accepter
        AskReject = Refuser
        AskAccepted = Accepté
        AskRejected = Refusé
        AskDropped = Plus ouvert
        AskClears = Résout {0}
        AskMakes = Crée {0}
        AskEndMoves = Le plan finit {0} (avant {1})
        AskMoreChanges = {0} autres changements
        AskWorking = Calcul du changement
        AskApplied = Appliqué : {0}
        AskRefused = Impossible : {0}
        AskNothing = Rien trouvé.
        AskMore = {0} de plus
        AskRunning = En cours
        AskFailed = Échec
        AskArguments = Arguments
        AskResult = Résultat
        AskSend = Envoyer
        AskStop = Arrêter
        AskThinking = Réflexion
        AskEventsFound = {0} événements
        AskKnockOn = suit le mouvement
        AskOverlaps = Chevauchements
        AskBrokenLinks = Liens non respectés
        AskMissedDeadlines = Échéances manquées
        AskOtherProblems = Autres problèmes
        AskWaitingForYou = En attente de votre accord
        AskLate = En retard
        AskAtRisk = À risque
        AskInProgress = En cours
        AskNotStarted = Pas commencé
        AskWas = avant {0}
        AskTools = Ce qui a été exécuté
        AskNoChanges = Rien n'a changé.
        AskPanelLabel = Assistant
        AskYou = Vous
        MyRequests = Demandes
        MyBell = {0} changements depuis votre dernière visite
        MyNothingNew = Rien de nouveau depuis votre dernière visite
        MyStart = Commencer
        MyNote = Note
        MyNoteHint = Une note pour le planificateur
        MyAcknowledge = Compris
        MyAskSwap = Demander un échange
        MySwapWith = Échanger avec
        MyAnyone = N'importe qui
        MySendRequest = Envoyer la demande
        MyAddToCalendar = Ajouter au calendrier (.ics)
        MyTimeOff = Congés
        MyAskTimeOff = Demander un congé
        MyFirstDay = Premier jour
        MyLastDay = Dernier jour
        MyReason = Motif
        MyReasonHint = Vacances, rendez-vous…
        MyWaiting = En attente
        MyApproved = Approuvé
        MyDeclined = Refusé
        MyNoRequests = Aucune demande pour l'instant
        MySwapOf = Échange « {0} »
        MyTimeOffOf = Congé {0}
        MyApprove = Approuver
        MyDecline = Refuser
        MyReminder = « {0} » commence dans {1} min
        MyRefresh = Actualiser
        MyUpToDate = À jour
        MyRequestSent = Demande envoyée
        MyNoteSaved = Note enregistrée
        MyInbox = Demandes à traiter
        MyInboxEmpty = Rien en attente
        MyFrom = De {0}
        MyPerson = Personne
        MyStarted = Commencé
        MyMenu = Mon planning
        MyNoteFor = Note sur « {0} »
        """;

    // Spanish (es).
    private const string Spanish = """
        Today = Hoy
        GoToToday = Ir a hoy
        Earlier = Antes
        Later = Después
        Zoom = Zoom
        ZoomIn = Acercar
        ZoomOut = Alejar
        FitProject = Ajustar al proyecto
        FitSelection = Ajustar a la selección
        Custom = Personalizado
        Hours = Horas
        Days = Días
        Weeks = Semanas
        Months = Meses
        Quarters = Trimestres
        FindEvent = Buscar un evento
        FindEventLabel = Buscar un evento por nombre (Intro para el siguiente)
        NoMatch = Sin resultados
        FilterRows = Filtrar filas
        FilterRowsLabel = Filtrar filas por nombre
        ClearFilter = Borrar el filtro de filas
        Undo = Deshacer
        Redo = Rehacer
        NothingToUndo = Nada que deshacer
        NothingToRedo = Nada que rehacer
        UndoThis = Deshacer «{0}»
        RedoThis = Rehacer «{0}»
        Level = Nivelar
        LevelOptions = Opciones de nivelación
        LevelOptionsHint = Fechas, recursos, prioridad, divisiones
        View = Vista
        ViewHint = Líneas, filas, pie, barras
        More = Más
        MoreTools = Más herramientas
        TimelineTools = Herramientas de la línea de tiempo
        DateGroup = Fecha
        History = Historial
        Selected = {0} seleccionados
        ClearSelection = Quitar la selección
        Selection = Selección
        Delete = Eliminar
        Copy = Copiar
        Cut = Cortar
        Done = Hecho
        Cancel = Cancelar
        Save = Guardar
        Close = Cerrar
        Apply = Aplicar
        Retry = Reintentar
        Remove = Quitar
        None = Ninguno
        Off = Desactivado
        Dependencies = Dependencias
        Focus = Enfoque
        All = Todos
        TimeRanges = Intervalos
        FilteredEvents = Eventos filtrados
        Hide = Ocultar
        Dim = Atenuar
        Rows = Filas
        GroupBy = Agrupar por
        CollapseAll = Contraer todo
        ExpandAll = Expandir todo
        Layout = Disposición
        Stack = Apilar
        Pack = Compactar
        Overlap = Superponer
        LayoutStackHint = Cada solapamiento tiene su propio carril y la fila crece.
        LayoutPackHint = Las filas mantienen su altura; las barras solapadas usan carriles más finos.
        LayoutOverlapHint = Las filas mantienen su altura; las barras solapadas se dibujan una sobre otra.
        Density = Densidad
        Compact = Compacta
        Default = Normal
        Comfortable = Holgada
        ZebraRows = Filas alternas
        Footer = Pie
        Summary = Resumen
        Events = Eventos
        Minimap = Minimapa
        Histograms = Histogramas
        Bars = Barras
        Style = Estilo
        Soft = Suave
        Solid = Sólido
        CriticalPath = Ruta crítica
        Time = Tiempo
        HideWeekends = Ocultar fines de semana
        WorkingHoursOnly = Solo horario laboral
        From = Desde
        To = Hasta
        ToAfterFrom = «Hasta» debe ser posterior a «Desde».
        Language = Idioma
        TimeZone = Zona horaria
        SecondZone = Segunda zona
        FindZone = Buscar una zona
        CommonZones = Zonas habituales
        OtherZones = Otras zonas
        YourZone = Tu zona
        NoZoneFound = Ninguna zona coincide
        EditMenu = Editar…
        Rename = Renombrar
        MarkDone = Marcar como hecho
        MarkNotDone = Marcar como pendiente
        PinHere = Fijar aquí
        Unpin = Soltar
        SplitHere = Dividir aquí
        AddDeadlineHere = Añadir fecha límite aquí
        PreviousOnRow = Ir al anterior de este recurso
        NextOnRow = Ir al siguiente de este recurso
        ZoomToSelection = Ampliar la selección
        ZoomToFit = Ver todo
        PasteHere = Pegar aquí
        NewEventHere = Nuevo evento aquí
        NewMilestoneHere = Nuevo hito aquí
        EditSeries = Editar la serie…
        DetachFromSeries = Separar de la serie
        EditEvent = Editar evento
        General = General
        ScheduleTab = Planificación
        ResourcesTab = Recursos
        LinksTab = Vínculos
        EventDetails = Detalles del evento
        Name = Nombre
        Resource = Recurso
        WorkHours = Trabajo (horas)
        Milestone = Hito
        Progress = Progreso
        NeedsFix = (hay que corregirlo)
        RuleNotMetMark = (no se cumple una regla)
        SaveWaits = Guardar espera a que se corrija la pestaña con el punto rojo.
        Repeat = Repetir
        Repeats = Se repite
        DoesNotRepeat = No se repite
        Daily = Cada día
        Weekly = Cada semana
        Monthly = Cada mes
        Yearly = Cada año
        Every = Cada
        UnitDays = días
        UnitWeeks = semanas
        UnitMonths = meses
        UnitYears = años
        OnDays = El
        OnDayOfMonth = El día {0}
        OnWeekdayOfMonth = El {0} {1}
        Ordinal1 = primer
        Ordinal2 = segundo
        Ordinal3 = tercer
        Ordinal4 = cuarto
        OrdinalLast = último
        Ends = Termina
        EndsNever = Nunca
        EndsOnDate = En una fecha
        EndsAfter = Tras un número de veces
        Times = veces
        SkipDates = Saltar estas fechas
        AddDate = Añadir una fecha
        NoSkips = Ninguna saltada
        RepeatNeedsDay = Elige al menos un día.
        SumDaily = Cada día
        SumEveryNDays = Cada {0} días
        SumWeekly = Cada semana el {0}
        SumEveryNWeeks = Cada {0} semanas el {1}
        SumMonthlyDay = Cada mes el día {0}
        SumEveryNMonthsDay = Cada {0} meses el día {1}
        SumMonthlyWeekday = Cada mes el {0} {1}
        SumEveryNMonthsWeekday = Cada {0} meses el {1} {2}
        SumYearly = Cada año el {0}
        SumEveryNYears = Cada {0} años el {1}
        SumUntil = {0} hasta el {1}
        SumCount = {0}, {1} veces
        SumSkips = {0}, salvo el {1}
        ListAnd = {0} y {1}
        ListJoin = {0}, {1}
        RecurringMove = Mover un evento periódico
        RecurringResize = Cambiar un evento periódico
        RecurringRename = Renombrar un evento periódico
        RecurringDelete = Eliminar un evento periódico
        RecurringQuestion = «{0}» se repite. ¿A cuáles afecta?
        ThisOne = Este
        ThisOneHint = Solo el del {0}; los demás quedan como están.
        ThisAndFollowing = Este y los siguientes
        ThisAndFollowingHint = El del {0} y todos los posteriores; los anteriores quedan.
        AllOfThem = Todos
        AllHint = Cada vez que ocurre «{0}», también las anteriores.
        Sources = Orígenes
        SourcesTitle = De dónde vienen los eventos
        Refetch = Volver a cargar
        RefetchAll = Volver a cargar todo
        Loading = Cargando…
        HeldCount = {0} eventos cargados
        SourceFailed = {0} no se cargó
        SourceFailedWhy = {0} no se cargó: {1}
        SaveChanges = Guardar los cambios
        Unsaved = {0} sin guardar
        Saving = Guardando…
        Saved = Guardado
        SaveFailed = No se pudo guardar: {0}
        NothingToSave = Nada que guardar
        Unplanned = Sin planificar
        ToPlan = {0} por planificar
        FindItem = Buscar un trabajo
        DragHint = Arrastra uno a una fila, o selecciónalo y pulsa Intro, luego las flechas.
        DragHintTouch = Mantén uno pulsado hasta que se levante y arrástralo a una fila.
        NothingToPlan = No queda nada por planificar.
        NoItemMatch = Nada coincide.
        CantGoHere = No puede ir aquí: {0}
        DurationHours = {0} h
        ShowList = Mostrar la lista
        HideList = Ocultar la lista
        Planned = «{0}» planificado en {1}
        Export = Exportar
        ExportCsv = Hoja de cálculo (CSV)
        ExportImage = Imagen (PNG)
        ExportPrint = Imprimir o PDF
        ExportIcs = Archivo de calendario (.ics)
        ImportIcs = Importar un archivo de calendario
        CsvWhat = Qué
        CsvEvents = Eventos
        CsvRows = Filas como se ven
        ImageScale = Tamaño
        Scale1 = Normal
        Scale2 = Doble
        ImageArea = Mostrar
        WholePlan = Todo el plan
        OnScreen = Lo que se ve
        Preview = Vista previa
        Download = Descargar
        Paper = Papel
        Orientation = Orientación
        Landscape = Horizontal
        Portrait = Vertical
        PagesWide = Páginas de ancho
        PageCount = {0} páginas
        PrintTitle = Título
        Print = Imprimir
        PdfHint = Para un PDF, elige «Guardar como PDF» en el cuadro de impresión.
        Lines = {0} líneas
        ChooseFile = Elegir un archivo
        PasteCalendar = O pega el texto del calendario
        ReadText = Leer
        FoundEvents = {0} eventos encontrados
        LeftOut = Omitidos
        AddEvents = Añadir {0} eventos
        AddedEvents = {0} eventos añadidos
        NoEventsFound = No se encontró ningún evento.
        OnRow = Fila
        Deleted = «{0}» eliminado
        LevelTip = Retrasa eventos hasta que ninguno se solape con otro en su recurso, respetando cada dependencia y calendario; un deshacer lo revierte.
        EmptyState = Arrastra sobre una fila para añadir el primer evento.
        NewEvent = Nuevo evento
        AddedEvent = Se añadió «{0}»
        ShowAs = Ver como
        TimelineView = Cronograma
        CalendarView = Calendario
        ViewDay = Día
        ViewWeek = Semana
        ViewMonth = Mes
        CalendarViewLabel = Vista del calendario
        PreviousPeriod = Anterior
        NextPeriod = Siguiente
        GoToDate = Ir a una fecha
        AllResources = Todos los recursos
        ResourcesShown = {0} de {1}
        ShowResources = Recursos visibles
        EventsOnDay = Eventos del {0}
        NoEventsDay = Sin eventos
        CalendarEmpty = Arrastra sobre las horas para añadir el primer evento.
        LoadingCalendar = Cargando el calendario
        ViewList = Lista
        ViewYear = Año
        ViewDaysN = {0} días
        ViewWeeksN = {0} semanas
        ViewOptions = Opciones de vista
        ListSpan = La lista muestra
        ShowEmptyDays = Mostrar días vacíos
        TintBy = Sombrear los días por
        TintHours = Horas reservadas
        TintCount = Número de eventos
        LoadLess = Menos
        LoadMore = Más
        LoadLegend = Los días más ocupados son más oscuros
        ByPerson = Por persona
        ByPersonHint = Una columna por persona en las vistas de días
        PrintCalendar = Imprimir el calendario
        PrintHint = Las páginas tal como se imprimirán, con la fecha, los números de página y la leyenda de colores
        PaperLetter = Carta
        PaperLegal = Oficio
        PagesCount = {0} páginas
        PageOne = 1 página
        PrintPeriods = Cuántos
        NoEventsList = Nada previsto para estos días
        SplitView = Dividido
        MovedAcross = {0} movido a {1}
        RefusedAcross = {0} se queda donde estaba: {1}
        Legend = Leyenda de colores
        MoreOptions = Más opciones
        OpenFullEditor = Abrir en el editor completo
        FullEditorTitle = Evento
        SectionsLabel = Secciones
        SecDetails = Detalles
        SecTime = Horario
        SecPeople = Personas
        SecRules = Reglas
        SecLinks = Vínculos
        SecChecklist = Lista de tareas
        SecNotes = Archivos y notas
        SecActivity = Actividad
        SecFields = Más campos
        EventType = Tipo
        TypeTask = Tarea
        TypeMeeting = Reunión
        TypeShift = Turno
        Colour = Color
        ColourAuto = Automático
        ColourN = Color {0}
        Status = Estado
        StatusTodo = Sin empezar
        StatusDoing = En curso
        StatusDone = Hecho
        StatusBlocked = Bloqueado
        PercentDone = Porcentaje hecho
        Priority = Prioridad
        PriorityLow = Baja
        PriorityNormal = Normal
        PriorityHigh = Alta
        PriorityUrgent = Urgente
        Location = Lugar
        LocationHint = Una sala, una dirección o un enlace de llamada
        Description = Descripción
        DescriptionPlaceholder = Notas, orden del día, enlaces…
        Tags = Etiquetas
        TagsPlaceholder = Añadir etiqueta
        CreateTag = Crear «{0}»
        StartLabel = Inicio
        EndLabel = Fin
        Duration = Duración
        DurationHint = Horas laborables de inicio a fin
        Effort = Esfuerzo
        EffortHint = Horas-persona: duración × personas
        HoursValue = {0} h
        AllDay = Todo el día
        EndsDayOff = Termina {0} porque {1} no es laborable
        EndsPartOff = Termina {0} porque {1} no es horario laboral
        EndsOvernight = Termina {0}: el trabajo se detiene a las {1} y sigue el siguiente día laborable
        StartsLater = Empieza {0}, la primera hora laborable tras {1}
        PartMorning = {0} por la mañana
        PartAfternoon = {0} por la tarde
        ConstraintLabel = Regla de programación
        ConstraintAsap = Lo antes posible
        ConstraintAsapHint = Empieza en cuanto sus vínculos y personas lo permiten
        ConstraintMso = Debe empezar el
        ConstraintMsoHint = Empieza exactamente entonces, pase lo que pase
        ConstraintSnet = No antes de
        ConstraintSnetHint = Empieza entonces o más tarde
        ConstraintOther = Otra regla (se mantiene)
        DeadlineLabel = Fecha límite
        DeadlineHint = Aparece un aviso si termina más tarde
        TimesIn = Horas mostradas en {0}
        AssignedPeople = Quién se encarga
        AddPerson = Añadir una persona
        FindPerson = Buscar una persona
        NoPersonMatch = Nadie coincide.
        Units = Parte de su tiempo
        RemovePerson = Quitar a {0}
        LoadOver = {0} está al {1} el {2}
        LoadFine = {0} tiene hueco esos días
        EffortDriven = Más personas acaban antes
        FindFreeTime = Buscar un hueco libre
        FreeTimeHint = Los próximos momentos en que todos están libres durante {0}
        NoFreeTime = Ningún hueco libre en las próximas cuatro semanas
        UseThisTime = Usar este hueco
        NeedPerson = Añade a alguien primero
        CanMove = Se puede mover
        CanResize = Duración modificable
        CanReassign = Persona modificable
        LockedLabel = Bloqueado
        LockedHint = Nada lo cambia hasta desbloquearlo
        KeepWithin = Mantener entre
        KeepWithinHint = No se puede mover fuera de estas fechas
        NoOverlapLabel = Sin solapamiento
        NoOverlapHint = Se rechaza mover a una hora ocupada
        SchedulingMode = Programación
        Automatic = Automática
        AutomaticHint = Sigue a sus vínculos y personas
        Manual = Manual
        ManualHint = Se queda donde se pone
        WaitsFor = Espera a
        ThenComes = Después viene
        LinkTypeLabel = Tipo de vínculo
        FinishToStart = Fin a inicio
        StartToStart = Inicio a inicio
        FinishToFinish = Fin a fin
        StartToFinish = Inicio a fin
        LagHours = Desfase (h)
        AddLink = Añadir un vínculo
        FindEventToLink = Buscar un evento
        LinkCycle = Este vínculo crearía un bucle
        NoLinks = Aún no hay vínculos
        AddItem = Añadir un elemento
        ItemPlaceholder = Qué hay que hacer
        ChecklistDrives = Marcar fija el porcentaje hecho
        ChecklistCount = {0} de {1} hechos
        MoveUp = Subir
        MoveDown = Bajar
        NoItems = Aún no hay nada en la lista
        ReorderHint = Arrastra el asa, o pulsa Espacio y las flechas, para reordenar
        Files = Archivos
        AttachFile = Adjuntar un archivo
        AttachFailed = No se pudo adjuntar el archivo: {0}
        NoFiles = Aún no hay archivos
        Comments = Comentarios
        AddComment = Añadir un comentario
        Post = Publicar
        NoComments = Aún no hay comentarios
        NoActivity = Aún no hay cambios
        ActivityChanged = {0} cambió {1}
        ActivityCreated = {0} lo creó
        PlanHistory = Últimos cambios del plan
        FieldRequired = Obligatorio
        FieldNumber = Escribe un número
        FieldMin = Al menos {0}
        FieldMax = Como máximo {0}
        FieldOption = Elige una de las opciones
        FieldDate = Escribe una fecha
        FixThese = Corrige esto antes de guardar
        NameRequired = Ponle un nombre
        EndBeforeStart = El fin debe ser posterior al inicio
        PercentRange = Entre 0 y 100
        ErrorsCount = {0} cosas por corregir
        Duplicate = Duplicar
        SaveAsTemplate = Guardar como plantilla
        TemplateName = Nombre de la plantilla
        NewFromTemplate = Nuevo desde plantilla
        SavedTemplates = Plantillas guardadas
        TemplateSaved = «{0}» guardado como plantilla
        Duplicated = «{0}» duplicado
        MoreActions = Más acciones
        DiscardTitle = ¿Descartar los cambios?
        DiscardText = Lo que cambiaste aquí aún no está guardado.
        Discard = Descartar
        KeepEditing = Seguir editando
        You = Tú
        SaveKeys = Ctrl+Intro guarda
        RepeatNewHint = Guárdalo primero y luego configura la repetición
        NewEventFrom = Nuevo: {0}
        Unchanged = Sin cambios
        Ask = Preguntar
        AskTitle = Preguntar al plan
        AskPlaceholder = Pregunta sobre el plan
        AskIntro = Pregunta por trabajo atrasado, conflictos, tiempo libre o carga, o pide mover algo. Nada cambia hasta que aceptes.
        AskEnglishOnly = Aquí las preguntas se leen en inglés; las sugerencias funcionan tal cual.
        AskRules = Respondido por reglas en esta página: sin modelo, nada se envía.
        AskModel = Responde un modelo; cada cambio espera a que aceptes.
        AskClear = Borrar la conversación
        AskResize = Cambiar el tamaño del panel
        AskSuggestions = Sugerencias
        AskNotUnderstood = No pude entenderlo. Prueba una de estas:
        AskSelectAll = Seleccionar todo
        AskShowOnly = Mostrar solo estos
        AskShowingOnly = Solo se muestran {0} eventos
        AskShowAll = Mostrar todo
        AskUseSlot = Usar este hueco
        AskSlotFor = Para «{0}»
        AskFreeTime = Tiempo libre
        AskLoad = Carga
        AskOver = Sobre capacidad
        AskBooked = {0} de {1} h
        AskConflicts = Conflictos
        AskShow = Mostrar
        AskProposeFix = Proponer una solución
        AskCritical = Ruta crítica
        AskSlack = {0} h de holgura
        AskEnds = Termina {0}
        AskChanges = Qué cambió
        AskExplain = Por qué está aquí
        AskProposal = Cambio propuesto
        AskAccept = Aceptar
        AskReject = Rechazar
        AskAccepted = Aceptado
        AskRejected = Rechazado
        AskDropped = Ya no está abierto
        AskClears = Resuelve {0}
        AskMakes = Crea {0}
        AskEndMoves = El plan termina {0} (antes {1})
        AskMoreChanges = {0} cambios más
        AskWorking = Calculando el cambio
        AskApplied = Aplicado: {0}
        AskRefused = No es posible: {0}
        AskNothing = No se encontró nada.
        AskMore = {0} más
        AskRunning = En curso
        AskFailed = Falló
        AskArguments = Argumentos
        AskResult = Resultado
        AskSend = Enviar
        AskStop = Detener
        AskThinking = Pensando
        AskEventsFound = {0} eventos
        AskKnockOn = se mueve con él
        AskOverlaps = Solapamientos
        AskBrokenLinks = Vínculos rotos
        AskMissedDeadlines = Plazos incumplidos
        AskOtherProblems = Otros problemas
        AskWaitingForYou = Esperando a que aceptes
        AskLate = Atrasado
        AskAtRisk = En riesgo
        AskInProgress = En curso
        AskNotStarted = Sin empezar
        AskWas = antes {0}
        AskTools = Qué se ejecutó
        AskNoChanges = Nada cambió.
        AskPanelLabel = Asistente
        AskYou = Tú
        MyRequests = Solicitudes
        MyBell = {0} cambios desde tu última visita
        MyNothingNew = Nada nuevo desde tu última visita
        MyStart = Empezar
        MyNote = Nota
        MyNoteHint = Una nota para quien planifica
        MyAcknowledge = Entendido
        MyAskSwap = Pedir un cambio
        MySwapWith = Cambiar con
        MyAnyone = Cualquiera
        MySendRequest = Enviar solicitud
        MyAddToCalendar = Añadir al calendario (.ics)
        MyTimeOff = Días libres
        MyAskTimeOff = Pedir días libres
        MyFirstDay = Primer día
        MyLastDay = Último día
        MyReason = Motivo
        MyReasonHint = Vacaciones, cita…
        MyWaiting = Pendiente
        MyApproved = Aprobado
        MyDeclined = Rechazado
        MyNoRequests = Aún no hay solicitudes
        MySwapOf = Cambio «{0}»
        MyTimeOffOf = Días libres {0}
        MyApprove = Aprobar
        MyDecline = Rechazar
        MyReminder = «{0}» empieza en {1} min
        MyRefresh = Actualizar
        MyUpToDate = Actualizado
        MyRequestSent = Solicitud enviada
        MyNoteSaved = Nota guardada
        MyInbox = Solicitudes por responder
        MyInboxEmpty = Nada pendiente
        MyFrom = De {0}
        MyPerson = Persona
        MyStarted = Empezado
        MyMenu = Mi horario
        MyNoteFor = Nota sobre «{0}»
        """;

    // Italian (it).
    private const string Italian = """
        Today = Oggi
        GoToToday = Vai a oggi
        Earlier = Prima
        Later = Dopo
        Zoom = Zoom
        ZoomIn = Ingrandisci
        ZoomOut = Riduci
        FitProject = Adatta al progetto
        FitSelection = Adatta alla selezione
        Custom = Personalizzato
        Hours = Ore
        Days = Giorni
        Weeks = Settimane
        Months = Mesi
        Quarters = Trimestri
        FindEvent = Cerca un evento
        FindEventLabel = Cerca un evento per nome (Invio per il successivo)
        NoMatch = Nessun risultato
        FilterRows = Filtra righe
        FilterRowsLabel = Filtra le righe per nome
        ClearFilter = Cancella il filtro righe
        Undo = Annulla
        Redo = Ripeti
        NothingToUndo = Niente da annullare
        NothingToRedo = Niente da ripetere
        UndoThis = Annulla «{0}»
        RedoThis = Ripeti «{0}»
        Level = Livella
        LevelOptions = Opzioni di livellamento
        LevelOptionsHint = Date, risorse, priorità, suddivisioni
        View = Vista
        ViewHint = Linee, righe, piè di pagina, barre
        More = Altro
        MoreTools = Altri strumenti
        TimelineTools = Strumenti della timeline
        DateGroup = Data
        History = Cronologia
        Selected = {0} selezionati
        ClearSelection = Annulla la selezione
        Selection = Selezione
        Delete = Elimina
        Copy = Copia
        Cut = Taglia
        Done = Fatto
        Cancel = Annulla
        Save = Salva
        Close = Chiudi
        Apply = Applica
        Retry = Riprova
        Remove = Rimuovi
        None = Nessuno
        Off = Spento
        Dependencies = Dipendenze
        Focus = Focus
        All = Tutti
        TimeRanges = Intervalli
        FilteredEvents = Eventi filtrati
        Hide = Nascondi
        Dim = Attenua
        Rows = Righe
        GroupBy = Raggruppa per
        CollapseAll = Comprimi tutto
        ExpandAll = Espandi tutto
        Layout = Disposizione
        Stack = Impila
        Pack = Compatta
        Overlap = Sovrapponi
        LayoutStackHint = Ogni sovrapposizione ha una corsia propria e la riga cresce.
        LayoutPackHint = Le righe mantengono l’altezza; le barre sovrapposte hanno corsie più sottili.
        LayoutOverlapHint = Le righe mantengono l’altezza; le barre sovrapposte sono disegnate una sull’altra.
        Density = Densità
        Compact = Compatta
        Default = Predefinita
        Comfortable = Ariosa
        ZebraRows = Righe alternate
        Footer = Piè di pagina
        Summary = Riepilogo
        Events = Eventi
        Minimap = Minimappa
        Histograms = Istogrammi
        Bars = Barre
        Style = Stile
        Soft = Tenue
        Solid = Pieno
        CriticalPath = Percorso critico
        Time = Tempo
        HideWeekends = Nascondi i fine settimana
        WorkingHoursOnly = Solo orario di lavoro
        From = Da
        To = A
        ToAfterFrom = «A» deve venire dopo «Da».
        Language = Lingua
        TimeZone = Fuso orario
        SecondZone = Secondo fuso
        FindZone = Cerca un fuso
        CommonZones = Fusi comuni
        OtherZones = Altri fusi
        YourZone = Il tuo fuso
        NoZoneFound = Nessun fuso corrisponde
        EditMenu = Modifica…
        Rename = Rinomina
        MarkDone = Segna come fatto
        MarkNotDone = Segna come da fare
        PinHere = Fissa qui
        Unpin = Sblocca
        SplitHere = Dividi qui
        AddDeadlineHere = Aggiungi scadenza qui
        PreviousOnRow = Vai al precedente di questa risorsa
        NextOnRow = Vai al successivo di questa risorsa
        ZoomToSelection = Zoom sulla selezione
        ZoomToFit = Mostra tutto
        PasteHere = Incolla qui
        NewEventHere = Nuovo evento qui
        NewMilestoneHere = Nuova milestone qui
        EditSeries = Modifica la serie…
        DetachFromSeries = Stacca dalla serie
        EditEvent = Modifica evento
        General = Generale
        ScheduleTab = Pianificazione
        ResourcesTab = Risorse
        LinksTab = Collegamenti
        EventDetails = Dettagli dell’evento
        Name = Nome
        Resource = Risorsa
        WorkHours = Lavoro (ore)
        Milestone = Milestone
        Progress = Avanzamento
        NeedsFix = (da correggere)
        RuleNotMetMark = (una regola non è rispettata)
        SaveWaits = Il salvataggio attende che la scheda con il punto rosso sia corretta.
        Repeat = Ripeti
        Repeats = Si ripete
        DoesNotRepeat = Non si ripete
        Daily = Ogni giorno
        Weekly = Ogni settimana
        Monthly = Ogni mese
        Yearly = Ogni anno
        Every = Ogni
        UnitDays = giorni
        UnitWeeks = settimane
        UnitMonths = mesi
        UnitYears = anni
        OnDays = Il
        OnDayOfMonth = Il giorno {0}
        OnWeekdayOfMonth = Il {0} {1}
        Ordinal1 = primo
        Ordinal2 = secondo
        Ordinal3 = terzo
        Ordinal4 = quarto
        OrdinalLast = ultimo
        Ends = Termina
        EndsNever = Mai
        EndsOnDate = In una data
        EndsAfter = Dopo un numero di volte
        Times = volte
        SkipDates = Salta queste date
        AddDate = Aggiungi una data
        NoSkips = Nessuna saltata
        RepeatNeedsDay = Scegli almeno un giorno.
        SumDaily = Ogni giorno
        SumEveryNDays = Ogni {0} giorni
        SumWeekly = Ogni settimana il {0}
        SumEveryNWeeks = Ogni {0} settimane il {1}
        SumMonthlyDay = Ogni mese il giorno {0}
        SumEveryNMonthsDay = Ogni {0} mesi il giorno {1}
        SumMonthlyWeekday = Ogni mese il {0} {1}
        SumEveryNMonthsWeekday = Ogni {0} mesi il {1} {2}
        SumYearly = Ogni anno il {0}
        SumEveryNYears = Ogni {0} anni il {1}
        SumUntil = {0} fino al {1}
        SumCount = {0}, {1} volte
        SumSkips = {0}, tranne il {1}
        ListAnd = {0} e {1}
        ListJoin = {0}, {1}
        RecurringMove = Sposta un evento ricorrente
        RecurringResize = Modifica un evento ricorrente
        RecurringRename = Rinomina un evento ricorrente
        RecurringDelete = Elimina un evento ricorrente
        RecurringQuestion = «{0}» si ripete. Quali cambia?
        ThisOne = Questo
        ThisOneHint = Solo quello del {0}; gli altri restano come sono.
        ThisAndFollowing = Questo e i successivi
        ThisAndFollowingHint = Quello del {0} e tutti i successivi; i precedenti restano.
        AllOfThem = Tutti
        AllHint = Ogni volta che si ripete «{0}», anche le precedenti.
        Sources = Origini
        SourcesTitle = Da dove vengono gli eventi
        Refetch = Ricarica
        RefetchAll = Ricarica tutto
        Loading = Caricamento…
        HeldCount = {0} eventi caricati
        SourceFailed = {0} non è stato caricato
        SourceFailedWhy = {0} non è stato caricato: {1}
        SaveChanges = Salva le modifiche
        Unsaved = {0} non salvati
        Saving = Salvataggio…
        Saved = Salvato
        SaveFailed = Impossibile salvare: {0}
        NothingToSave = Niente da salvare
        Unplanned = Da pianificare
        ToPlan = {0} da pianificare
        FindItem = Cerca un lavoro
        DragHint = Trascinane uno su una riga, oppure selezionalo e premi Invio, poi le frecce.
        DragHintTouch = Tienine premuto uno finché si solleva, poi trascinalo su una riga.
        NothingToPlan = Nient’altro da pianificare.
        NoItemMatch = Nessun risultato.
        CantGoHere = Non può andare qui: {0}
        DurationHours = {0} h
        ShowList = Mostra l’elenco
        HideList = Nascondi l’elenco
        Planned = «{0}» pianificato su {1}
        Export = Esporta
        ExportCsv = Foglio di calcolo (CSV)
        ExportImage = Immagine (PNG)
        ExportPrint = Stampa o PDF
        ExportIcs = File di calendario (.ics)
        ImportIcs = Importa un file di calendario
        CsvWhat = Cosa
        CsvEvents = Eventi
        CsvRows = Righe come mostrate
        ImageScale = Dimensione
        Scale1 = Normale
        Scale2 = Doppia
        ImageArea = Mostra
        WholePlan = Tutto il piano
        OnScreen = Ciò che è a schermo
        Preview = Anteprima
        Download = Scarica
        Paper = Carta
        Orientation = Orientamento
        Landscape = Orizzontale
        Portrait = Verticale
        PagesWide = Pagine in larghezza
        PageCount = {0} pagine
        PrintTitle = Titolo
        Print = Stampa
        PdfHint = Per un PDF scegli «Salva come PDF» nella finestra di stampa.
        Lines = {0} righe
        ChooseFile = Scegli un file
        PasteCalendar = Oppure incolla il testo del calendario
        ReadText = Leggi
        FoundEvents = {0} eventi trovati
        LeftOut = Esclusi
        AddEvents = Aggiungi {0} eventi
        AddedEvents = {0} eventi aggiunti
        NoEventsFound = Nessun evento trovato.
        OnRow = Riga
        Deleted = «{0}» eliminato
        LevelTip = Ritarda gli eventi finché nessuno si sovrappone a un altro sulla sua risorsa, rispettando ogni dipendenza e calendario; un annulla lo ripristina.
        EmptyState = Trascina su una riga per aggiungere il primo evento.
        NewEvent = Nuovo evento
        AddedEvent = Aggiunto «{0}»
        ShowAs = Mostra come
        TimelineView = Cronologia
        CalendarView = Calendario
        ViewDay = Giorno
        ViewWeek = Settimana
        ViewMonth = Mese
        CalendarViewLabel = Vista calendario
        PreviousPeriod = Precedente
        NextPeriod = Successivo
        GoToDate = Vai a una data
        AllResources = Tutte le risorse
        ResourcesShown = {0} di {1}
        ShowResources = Risorse visibili
        EventsOnDay = Eventi del {0}
        NoEventsDay = Nessun evento
        CalendarEmpty = Trascina sulle ore per aggiungere il primo evento.
        LoadingCalendar = Caricamento del calendario
        ViewList = Elenco
        ViewYear = Anno
        ViewDaysN = {0} giorni
        ViewWeeksN = {0} settimane
        ViewOptions = Opzioni di visualizzazione
        ListSpan = L’elenco mostra
        ShowEmptyDays = Mostra i giorni vuoti
        TintBy = Colora i giorni per
        TintHours = Ore prenotate
        TintCount = Numero di eventi
        LoadLess = Meno
        LoadMore = Più
        LoadLegend = I giorni più pieni sono più scuri
        ByPerson = Per persona
        ByPersonHint = Una colonna per persona nelle viste dei giorni
        PrintCalendar = Stampa il calendario
        PrintHint = Le pagine come verranno stampate, con data, numeri di pagina e legenda dei colori
        PaperLetter = Lettera
        PaperLegal = Legale
        PagesCount = {0} pagine
        PageOne = 1 pagina
        PrintPeriods = Quanti
        NoEventsList = Niente in programma per questi giorni
        SplitView = Diviso
        MovedAcross = {0} spostato a {1}
        RefusedAcross = {0} resta dov’era: {1}
        Legend = Legenda dei colori
        MoreOptions = Altre opzioni
        OpenFullEditor = Apri nell’editor completo
        FullEditorTitle = Evento
        SectionsLabel = Sezioni
        SecDetails = Dettagli
        SecTime = Orario
        SecPeople = Persone
        SecRules = Regole
        SecLinks = Collegamenti
        SecChecklist = Lista di controllo
        SecNotes = File e note
        SecActivity = Attività
        SecFields = Altri campi
        EventType = Tipo
        TypeTask = Attività
        TypeMeeting = Riunione
        TypeShift = Turno
        Colour = Colore
        ColourAuto = Automatico
        ColourN = Colore {0}
        Status = Stato
        StatusTodo = Non iniziato
        StatusDoing = In corso
        StatusDone = Fatto
        StatusBlocked = Bloccato
        PercentDone = Percentuale completata
        Priority = Priorità
        PriorityLow = Bassa
        PriorityNormal = Normale
        PriorityHigh = Alta
        PriorityUrgent = Urgente
        Location = Luogo
        LocationHint = Una sala, un indirizzo o un link di chiamata
        Description = Descrizione
        DescriptionPlaceholder = Note, ordine del giorno, link…
        Tags = Etichette
        TagsPlaceholder = Aggiungi etichetta
        CreateTag = Crea «{0}»
        StartLabel = Inizio
        EndLabel = Fine
        Duration = Durata
        DurationHint = Ore lavorative dall’inizio alla fine
        Effort = Impegno
        EffortHint = Ore-persona: durata × persone
        HoursValue = {0} h
        AllDay = Tutto il giorno
        EndsDayOff = Finisce {0} perché {1} non è lavorativo
        EndsPartOff = Finisce {0} perché {1} non è orario di lavoro
        EndsOvernight = Finisce {0}: il lavoro si ferma alle {1} e riprende il giorno lavorativo successivo
        StartsLater = Inizia {0}, il primo orario di lavoro dopo {1}
        PartMorning = {0} mattina
        PartAfternoon = {0} pomeriggio
        ConstraintLabel = Regola di pianificazione
        ConstraintAsap = Il prima possibile
        ConstraintAsapHint = Inizia appena collegamenti e persone lo consentono
        ConstraintMso = Deve iniziare il
        ConstraintMsoHint = Inizia esattamente allora, qualunque cosa si sposti
        ConstraintSnet = Non prima di
        ConstraintSnetHint = Inizia allora o più tardi
        ConstraintOther = Altra regola (mantenuta)
        DeadlineLabel = Scadenza
        DeadlineHint = Compare un avviso se finisce più tardi
        TimesIn = Orari mostrati in {0}
        AssignedPeople = Chi se ne occupa
        AddPerson = Aggiungi una persona
        FindPerson = Cerca una persona
        NoPersonMatch = Nessuno corrisponde.
        Units = Quota del loro tempo
        RemovePerson = Rimuovi {0}
        LoadOver = {0} è al {1} il {2}
        LoadFine = {0} ha spazio in quei giorni
        EffortDriven = Più persone finiscono prima
        FindFreeTime = Trova un orario libero
        FreeTimeHint = I prossimi orari in cui tutti sono liberi per {0}
        NoFreeTime = Nessun orario libero nelle prossime quattro settimane
        UseThisTime = Usa questo orario
        NeedPerson = Aggiungi prima qualcuno
        CanMove = Si può spostare
        CanResize = Durata modificabile
        CanReassign = Persona modificabile
        LockedLabel = Bloccato
        LockedHint = Nulla lo cambia finché non è sbloccato
        KeepWithin = Tenere tra
        KeepWithinHint = Non può uscire da queste date
        NoOverlapLabel = Nessuna sovrapposizione
        NoOverlapHint = Uno spostamento su un orario occupato è rifiutato
        SchedulingMode = Pianificazione
        Automatic = Automatica
        AutomaticHint = Segue collegamenti e persone
        Manual = Manuale
        ManualHint = Resta dove viene messo
        WaitsFor = Attende
        ThenComes = Poi viene
        LinkTypeLabel = Tipo di collegamento
        FinishToStart = Fine-inizio
        StartToStart = Inizio-inizio
        FinishToFinish = Fine-fine
        StartToFinish = Inizio-fine
        LagHours = Ritardo (h)
        AddLink = Aggiungi un collegamento
        FindEventToLink = Cerca un evento
        LinkCycle = Questo collegamento creerebbe un ciclo
        NoLinks = Ancora nessun collegamento
        AddItem = Aggiungi un elemento
        ItemPlaceholder = Cosa c’è da fare
        ChecklistDrives = Spuntare imposta la percentuale
        ChecklistCount = {0} di {1} fatti
        MoveUp = Sposta su
        MoveDown = Sposta giù
        NoItems = Ancora niente in lista
        ReorderHint = Trascina la maniglia, o premi Spazio e le frecce, per riordinare
        Files = File
        AttachFile = Allega un file
        AttachFailed = Impossibile allegare il file: {0}
        NoFiles = Ancora nessun file
        Comments = Commenti
        AddComment = Aggiungi un commento
        Post = Pubblica
        NoComments = Ancora nessun commento
        NoActivity = Ancora nessuna modifica
        ActivityChanged = {0} ha modificato {1}
        ActivityCreated = {0} l’ha creato
        PlanHistory = Ultime modifiche al piano
        FieldRequired = Obbligatorio
        FieldNumber = Inserisci un numero
        FieldMin = Almeno {0}
        FieldMax = Al massimo {0}
        FieldOption = Scegli una delle opzioni
        FieldDate = Inserisci una data
        FixThese = Correggi prima di salvare
        NameRequired = Dagli un nome
        EndBeforeStart = La fine deve essere dopo l’inizio
        PercentRange = Tra 0 e 100
        ErrorsCount = {0} cose da correggere
        Duplicate = Duplica
        SaveAsTemplate = Salva come modello
        TemplateName = Nome del modello
        NewFromTemplate = Nuovo da modello
        SavedTemplates = Modelli salvati
        TemplateSaved = «{0}» salvato come modello
        Duplicated = «{0}» duplicato
        MoreActions = Altre azioni
        DiscardTitle = Scartare le modifiche?
        DiscardText = Ciò che hai cambiato qui non è ancora salvato.
        Discard = Scarta
        KeepEditing = Continua a modificare
        You = Tu
        SaveKeys = Ctrl+Invio salva
        RepeatNewHint = Salvalo prima, poi imposta la ripetizione
        NewEventFrom = Nuovo: {0}
        Unchanged = Nessuna modifica
        Ask = Chiedi
        AskTitle = Chiedi al piano
        AskPlaceholder = Una domanda sul piano
        AskIntro = Chiedi del lavoro in ritardo, dei conflitti, del tempo libero o del carico, o fai spostare qualcosa. Nulla cambia finché non accetti.
        AskEnglishOnly = Qui le domande sono lette in inglese; i suggerimenti funzionano così come sono.
        AskRules = Risposte da regole in questa pagina: nessun modello, nulla viene inviato.
        AskModel = Risponde un modello; ogni modifica attende la tua accettazione.
        AskClear = Cancella la conversazione
        AskResize = Ridimensiona il pannello
        AskSuggestions = Suggerimenti
        AskNotUnderstood = Non sono riuscito a capirlo. Prova una di queste:
        AskSelectAll = Seleziona tutto
        AskShowOnly = Mostra solo questi
        AskShowingOnly = Mostrati solo {0} eventi
        AskShowAll = Mostra tutto
        AskUseSlot = Usa questo spazio
        AskSlotFor = Per «{0}»
        AskFreeTime = Tempo libero
        AskLoad = Carico
        AskOver = Oltre capacità
        AskBooked = {0} di {1} h
        AskConflicts = Conflitti
        AskShow = Mostra
        AskProposeFix = Proponi una soluzione
        AskCritical = Percorso critico
        AskSlack = {0} h di margine
        AskEnds = Finisce {0}
        AskChanges = Cosa è cambiato
        AskExplain = Perché è qui
        AskProposal = Modifica proposta
        AskAccept = Accetta
        AskReject = Rifiuta
        AskAccepted = Accettato
        AskRejected = Rifiutato
        AskDropped = Non più aperto
        AskClears = Risolve {0}
        AskMakes = Crea {0}
        AskEndMoves = Il piano finisce {0} (prima {1})
        AskMoreChanges = altre {0} modifiche
        AskWorking = Calcolo della modifica
        AskApplied = Applicato: {0}
        AskRefused = Non possibile: {0}
        AskNothing = Nessun risultato.
        AskMore = altri {0}
        AskRunning = In corso
        AskFailed = Non riuscito
        AskArguments = Argomenti
        AskResult = Risultato
        AskSend = Invia
        AskStop = Ferma
        AskThinking = Sto pensando
        AskEventsFound = {0} eventi
        AskKnockOn = si sposta con esso
        AskOverlaps = Sovrapposizioni
        AskBrokenLinks = Collegamenti violati
        AskMissedDeadlines = Scadenze mancate
        AskOtherProblems = Altri problemi
        AskWaitingForYou = In attesa della tua accettazione
        AskLate = In ritardo
        AskAtRisk = A rischio
        AskInProgress = In corso
        AskNotStarted = Non iniziato
        AskWas = prima {0}
        AskTools = Cosa è stato eseguito
        AskNoChanges = Nulla è cambiato.
        AskPanelLabel = Assistente
        AskYou = Tu
        MyRequests = Richieste
        MyBell = {0} modifiche dall'ultima volta
        MyNothingNew = Niente di nuovo dall'ultima volta
        MyStart = Inizia
        MyNote = Nota
        MyNoteHint = Una nota per chi pianifica
        MyAcknowledge = Ricevuto
        MyAskSwap = Chiedi uno scambio
        MySwapWith = Scambia con
        MyAnyone = Chiunque
        MySendRequest = Invia richiesta
        MyAddToCalendar = Aggiungi al calendario (.ics)
        MyTimeOff = Ferie
        MyAskTimeOff = Chiedi ferie
        MyFirstDay = Primo giorno
        MyLastDay = Ultimo giorno
        MyReason = Motivo
        MyReasonHint = Vacanza, appuntamento…
        MyWaiting = In attesa
        MyApproved = Approvato
        MyDeclined = Rifiutato
        MyNoRequests = Ancora nessuna richiesta
        MySwapOf = Scambio «{0}»
        MyTimeOffOf = Ferie {0}
        MyApprove = Approva
        MyDecline = Rifiuta
        MyReminder = «{0}» inizia tra {1} min
        MyRefresh = Aggiorna
        MyUpToDate = Aggiornato
        MyRequestSent = Richiesta inviata
        MyNoteSaved = Nota salvata
        MyInbox = Richieste da gestire
        MyInboxEmpty = Niente in attesa
        MyFrom = Da {0}
        MyPerson = Persona
        MyStarted = Iniziato
        MyMenu = Il mio piano
        MyNoteFor = Nota su «{0}»
        """;

    // Portuguese (pt).
    private const string Portuguese = """
        Today = Hoje
        GoToToday = Ir para hoje
        Earlier = Antes
        Later = Depois
        Zoom = Zoom
        ZoomIn = Aproximar
        ZoomOut = Afastar
        FitProject = Ajustar ao projeto
        FitSelection = Ajustar à seleção
        Custom = Personalizado
        Hours = Horas
        Days = Dias
        Weeks = Semanas
        Months = Meses
        Quarters = Trimestres
        FindEvent = Procurar um evento
        FindEventLabel = Procurar um evento pelo nome (Enter para o seguinte)
        NoMatch = Nenhum resultado
        FilterRows = Filtrar linhas
        FilterRowsLabel = Filtrar linhas pelo nome
        ClearFilter = Limpar o filtro de linhas
        Undo = Desfazer
        Redo = Refazer
        NothingToUndo = Nada para desfazer
        NothingToRedo = Nada para refazer
        UndoThis = Desfazer “{0}”
        RedoThis = Refazer “{0}”
        Level = Nivelar
        LevelOptions = Opções de nivelamento
        LevelOptionsHint = Datas, recursos, prioridade, divisões
        View = Exibição
        ViewHint = Linhas de ligação, linhas, rodapé, barras
        More = Mais
        MoreTools = Mais ferramentas
        TimelineTools = Ferramentas da linha do tempo
        DateGroup = Data
        History = Histórico
        Selected = {0} selecionados
        ClearSelection = Limpar a seleção
        Selection = Seleção
        Delete = Excluir
        Copy = Copiar
        Cut = Recortar
        Done = Concluído
        Cancel = Cancelar
        Save = Salvar
        Close = Fechar
        Apply = Aplicar
        Retry = Tentar de novo
        Remove = Remover
        None = Nenhum
        Off = Desligado
        Dependencies = Dependências
        Focus = Foco
        All = Todos
        TimeRanges = Intervalos
        FilteredEvents = Eventos filtrados
        Hide = Ocultar
        Dim = Esmaecer
        Rows = Linhas
        GroupBy = Agrupar por
        CollapseAll = Recolher tudo
        ExpandAll = Expandir tudo
        Layout = Disposição
        Stack = Empilhar
        Pack = Compactar
        Overlap = Sobrepor
        LayoutStackHint = Cada sobreposição ganha sua própria faixa e a linha cresce.
        LayoutPackHint = As linhas mantêm a altura; barras sobrepostas ganham faixas mais finas.
        LayoutOverlapHint = As linhas mantêm a altura; barras sobrepostas são desenhadas umas sobre as outras.
        Density = Densidade
        Compact = Compacta
        Default = Padrão
        Comfortable = Espaçosa
        ZebraRows = Linhas alternadas
        Footer = Rodapé
        Summary = Resumo
        Events = Eventos
        Minimap = Minimapa
        Histograms = Histogramas
        Bars = Barras
        Style = Estilo
        Soft = Suave
        Solid = Sólido
        CriticalPath = Caminho crítico
        Time = Tempo
        HideWeekends = Ocultar fins de semana
        WorkingHoursOnly = Só horário de trabalho
        From = De
        To = Até
        ToAfterFrom = “Até” deve ser depois de “De”.
        Language = Idioma
        TimeZone = Fuso horário
        SecondZone = Segundo fuso
        FindZone = Procurar um fuso
        CommonZones = Fusos comuns
        OtherZones = Outros fusos
        YourZone = Seu fuso
        NoZoneFound = Nenhum fuso corresponde
        EditMenu = Editar…
        Rename = Renomear
        MarkDone = Marcar como concluído
        MarkNotDone = Marcar como pendente
        PinHere = Fixar aqui
        Unpin = Soltar
        SplitHere = Dividir aqui
        AddDeadlineHere = Adicionar prazo aqui
        PreviousOnRow = Ir para o anterior deste recurso
        NextOnRow = Ir para o próximo deste recurso
        ZoomToSelection = Zoom na seleção
        ZoomToFit = Mostrar tudo
        PasteHere = Colar aqui
        NewEventHere = Novo evento aqui
        NewMilestoneHere = Novo marco aqui
        EditSeries = Editar a série…
        DetachFromSeries = Separar da série
        EditEvent = Editar evento
        General = Geral
        ScheduleTab = Planejamento
        ResourcesTab = Recursos
        LinksTab = Ligações
        EventDetails = Detalhes do evento
        Name = Nome
        Resource = Recurso
        WorkHours = Trabalho (horas)
        Milestone = Marco
        Progress = Progresso
        NeedsFix = (precisa de correção)
        RuleNotMetMark = (uma regra não é cumprida)
        SaveWaits = Salvar espera até que a aba com o ponto vermelho seja corrigida.
        Repeat = Repetir
        Repeats = Repete-se
        DoesNotRepeat = Não se repete
        Daily = Todo dia
        Weekly = Toda semana
        Monthly = Todo mês
        Yearly = Todo ano
        Every = A cada
        UnitDays = dias
        UnitWeeks = semanas
        UnitMonths = meses
        UnitYears = anos
        OnDays = Em
        OnDayOfMonth = No dia {0}
        OnWeekdayOfMonth = Na {0} {1}
        Ordinal1 = primeira
        Ordinal2 = segunda
        Ordinal3 = terceira
        Ordinal4 = quarta
        OrdinalLast = última
        Ends = Termina
        EndsNever = Nunca
        EndsOnDate = Numa data
        EndsAfter = Após um número de vezes
        Times = vezes
        SkipDates = Pular estas datas
        AddDate = Adicionar uma data
        NoSkips = Nenhuma pulada
        RepeatNeedsDay = Escolha pelo menos um dia.
        SumDaily = Todo dia
        SumEveryNDays = A cada {0} dias
        SumWeekly = Toda semana: {0}
        SumEveryNWeeks = A cada {0} semanas: {1}
        SumMonthlyDay = Todo mês no dia {0}
        SumEveryNMonthsDay = A cada {0} meses no dia {1}
        SumMonthlyWeekday = Todo mês na {0} {1}
        SumEveryNMonthsWeekday = A cada {0} meses na {1} {2}
        SumYearly = Todo ano em {0}
        SumEveryNYears = A cada {0} anos em {1}
        SumUntil = {0} até {1}
        SumCount = {0}, {1} vezes
        SumSkips = {0}, exceto {1}
        ListAnd = {0} e {1}
        ListJoin = {0}, {1}
        RecurringMove = Mover um evento recorrente
        RecurringResize = Alterar um evento recorrente
        RecurringRename = Renomear um evento recorrente
        RecurringDelete = Excluir um evento recorrente
        RecurringQuestion = “{0}” se repete. Quais isto altera?
        ThisOne = Este
        ThisOneHint = Só o de {0}; os outros ficam como estão.
        ThisAndFollowing = Este e os seguintes
        ThisAndFollowingHint = O de {0} e todos os posteriores; os anteriores ficam.
        AllOfThem = Todos
        AllHint = Todas as vezes de “{0}”, também as anteriores.
        Sources = Fontes
        SourcesTitle = De onde vêm os eventos
        Refetch = Recarregar
        RefetchAll = Recarregar tudo
        Loading = Carregando…
        HeldCount = {0} eventos carregados
        SourceFailed = {0} não carregou
        SourceFailedWhy = {0} não carregou: {1}
        SaveChanges = Salvar as alterações
        Unsaved = {0} não salvos
        Saving = Salvando…
        Saved = Salvo
        SaveFailed = Não foi possível salvar: {0}
        NothingToSave = Nada para salvar
        Unplanned = Não planejado
        ToPlan = {0} a planejar
        FindItem = Procurar um trabalho
        DragHint = Arraste um para uma linha, ou selecione-o e pressione Enter, depois as setas.
        DragHintTouch = Segure um até ele levantar e arraste-o para uma linha.
        NothingToPlan = Nada mais a planejar.
        NoItemMatch = Nada corresponde.
        CantGoHere = Não pode ir aqui: {0}
        DurationHours = {0} h
        ShowList = Mostrar a lista
        HideList = Ocultar a lista
        Planned = “{0}” planejado em {1}
        Export = Exportar
        ExportCsv = Planilha (CSV)
        ExportImage = Imagem (PNG)
        ExportPrint = Imprimir ou PDF
        ExportIcs = Arquivo de calendário (.ics)
        ImportIcs = Importar um arquivo de calendário
        CsvWhat = O quê
        CsvEvents = Eventos
        CsvRows = Linhas como exibidas
        ImageScale = Tamanho
        Scale1 = Normal
        Scale2 = Duplo
        ImageArea = Mostrar
        WholePlan = Plano inteiro
        OnScreen = O que está na tela
        Preview = Pré-visualização
        Download = Baixar
        Paper = Papel
        Orientation = Orientação
        Landscape = Paisagem
        Portrait = Retrato
        PagesWide = Páginas na largura
        PageCount = {0} páginas
        PrintTitle = Título
        Print = Imprimir
        PdfHint = Para um PDF, escolha “Salvar como PDF” na caixa de impressão.
        Lines = {0} linhas
        ChooseFile = Escolher um arquivo
        PasteCalendar = Ou cole o texto do calendário
        ReadText = Ler
        FoundEvents = {0} eventos encontrados
        LeftOut = Deixados de fora
        AddEvents = Adicionar {0} eventos
        AddedEvents = {0} eventos adicionados
        NoEventsFound = Nenhum evento encontrado.
        OnRow = Linha
        Deleted = “{0}” excluído
        LevelTip = Atrasa eventos até que nenhum se sobreponha a outro em seu recurso, respeitando cada dependência e calendário; um desfazer reverte.
        EmptyState = Arraste sobre uma linha para adicionar o primeiro evento.
        NewEvent = Novo evento
        AddedEvent = Adicionado “{0}”
        ShowAs = Mostrar como
        TimelineView = Linha do tempo
        CalendarView = Calendário
        ViewDay = Dia
        ViewWeek = Semana
        ViewMonth = Mês
        CalendarViewLabel = Vista do calendário
        PreviousPeriod = Anterior
        NextPeriod = Seguinte
        GoToDate = Ir para uma data
        AllResources = Todos os recursos
        ResourcesShown = {0} de {1}
        ShowResources = Recursos visíveis
        EventsOnDay = Eventos de {0}
        NoEventsDay = Sem eventos
        CalendarEmpty = Arraste sobre as horas para adicionar o primeiro evento.
        LoadingCalendar = A carregar o calendário
        ViewList = Lista
        ViewYear = Ano
        ViewDaysN = {0} dias
        ViewWeeksN = {0} semanas
        ViewOptions = Opções de visualização
        ListSpan = A lista mostra
        ShowEmptyDays = Mostrar dias vazios
        TintBy = Sombrear os dias por
        TintHours = Horas reservadas
        TintCount = Número de eventos
        LoadLess = Menos
        LoadMore = Mais
        LoadLegend = Dias mais ocupados são mais escuros
        ByPerson = Por pessoa
        ByPersonHint = Uma coluna por pessoa nas vistas de dias
        PrintCalendar = Imprimir o calendário
        PrintHint = As páginas como serão impressas, com a data, os números de página e a legenda das cores
        PaperLetter = Carta
        PaperLegal = Ofício
        PagesCount = {0} páginas
        PageOne = 1 página
        PrintPeriods = Quantos
        NoEventsList = Nada previsto para estes dias
        SplitView = Dividido
        MovedAcross = {0} movido para {1}
        RefusedAcross = {0} fica onde estava: {1}
        Legend = Legenda das cores
        MoreOptions = Mais opções
        OpenFullEditor = Abrir no editor completo
        FullEditorTitle = Evento
        SectionsLabel = Secções
        SecDetails = Detalhes
        SecTime = Horário
        SecPeople = Pessoas
        SecRules = Regras
        SecLinks = Ligações
        SecChecklist = Lista de verificação
        SecNotes = Ficheiros e notas
        SecActivity = Atividade
        SecFields = Mais campos
        EventType = Tipo
        TypeTask = Tarefa
        TypeMeeting = Reunião
        TypeShift = Turno
        Colour = Cor
        ColourAuto = Automática
        ColourN = Cor {0}
        Status = Estado
        StatusTodo = Não iniciado
        StatusDoing = Em curso
        StatusDone = Concluído
        StatusBlocked = Bloqueado
        PercentDone = Percentagem concluída
        Priority = Prioridade
        PriorityLow = Baixa
        PriorityNormal = Normal
        PriorityHigh = Alta
        PriorityUrgent = Urgente
        Location = Local
        LocationHint = Uma sala, uma morada ou um link de chamada
        Description = Descrição
        DescriptionPlaceholder = Notas, agenda, links…
        Tags = Etiquetas
        TagsPlaceholder = Adicionar etiqueta
        CreateTag = Criar «{0}»
        StartLabel = Início
        EndLabel = Fim
        Duration = Duração
        DurationHint = Horas úteis do início ao fim
        Effort = Esforço
        EffortHint = Horas-pessoa: duração × pessoas
        HoursValue = {0} h
        AllDay = Todo o dia
        EndsDayOff = Termina {0} porque {1} não é dia útil
        EndsPartOff = Termina {0} porque {1} não é horário de trabalho
        EndsOvernight = Termina {0}: o trabalho para às {1} e continua no dia útil seguinte
        StartsLater = Começa {0}, o primeiro horário útil depois de {1}
        PartMorning = {0} de manhã
        PartAfternoon = {0} à tarde
        ConstraintLabel = Regra de agendamento
        ConstraintAsap = O mais cedo possível
        ConstraintAsapHint = Começa assim que as ligações e as pessoas o permitem
        ConstraintMso = Tem de começar em
        ConstraintMsoHint = Começa exatamente nessa altura, aconteça o que acontecer
        ConstraintSnet = Não antes de
        ConstraintSnetHint = Começa nessa altura ou mais tarde
        ConstraintOther = Outra regra (mantida)
        DeadlineLabel = Prazo
        DeadlineHint = Aparece um aviso se terminar mais tarde
        TimesIn = Horas mostradas em {0}
        AssignedPeople = Quem está envolvido
        AddPerson = Adicionar uma pessoa
        FindPerson = Procurar uma pessoa
        NoPersonMatch = Ninguém corresponde.
        Units = Parte do seu tempo
        RemovePerson = Remover {0}
        LoadOver = {0} está a {1} em {2}
        LoadFine = {0} tem espaço nesses dias
        EffortDriven = Mais pessoas acabam mais cedo
        FindFreeTime = Encontrar um horário livre
        FreeTimeHint = Os próximos horários em que todos estão livres durante {0}
        NoFreeTime = Nenhum horário livre nas próximas quatro semanas
        UseThisTime = Usar este horário
        NeedPerson = Adicione alguém primeiro
        CanMove = Pode ser movido
        CanResize = Duração alterável
        CanReassign = Pessoa alterável
        LockedLabel = Bloqueado
        LockedHint = Nada o altera até ser desbloqueado
        KeepWithin = Manter entre
        KeepWithinHint = Não pode sair destas datas
        NoOverlapLabel = Sem sobreposição
        NoOverlapHint = Mover para um horário ocupado é recusado
        SchedulingMode = Agendamento
        Automatic = Automático
        AutomaticHint = Acompanha as ligações e as pessoas
        Manual = Manual
        ManualHint = Fica onde é colocado
        WaitsFor = Espera por
        ThenComes = Depois vem
        LinkTypeLabel = Tipo de ligação
        FinishToStart = Fim a início
        StartToStart = Início a início
        FinishToFinish = Fim a fim
        StartToFinish = Início a fim
        LagHours = Desfasamento (h)
        AddLink = Adicionar uma ligação
        FindEventToLink = Procurar um evento
        LinkCycle = Esta ligação criaria um ciclo
        NoLinks = Ainda sem ligações
        AddItem = Adicionar um item
        ItemPlaceholder = O que é preciso fazer
        ChecklistDrives = Marcar define a percentagem concluída
        ChecklistCount = {0} de {1} concluídos
        MoveUp = Mover para cima
        MoveDown = Mover para baixo
        NoItems = Ainda nada na lista
        ReorderHint = Arraste a pega, ou prima Espaço e as setas, para reordenar
        Files = Ficheiros
        AttachFile = Anexar um ficheiro
        AttachFailed = Não foi possível anexar o ficheiro: {0}
        NoFiles = Ainda sem ficheiros
        Comments = Comentários
        AddComment = Adicionar um comentário
        Post = Publicar
        NoComments = Ainda sem comentários
        NoActivity = Ainda sem alterações
        ActivityChanged = {0} alterou {1}
        ActivityCreated = {0} criou-o
        PlanHistory = Últimas alterações ao plano
        FieldRequired = Obrigatório
        FieldNumber = Introduza um número
        FieldMin = Pelo menos {0}
        FieldMax = No máximo {0}
        FieldOption = Escolha uma das opções
        FieldDate = Introduza uma data
        FixThese = Corrija antes de guardar
        NameRequired = Dê-lhe um nome
        EndBeforeStart = O fim tem de ser depois do início
        PercentRange = Entre 0 e 100
        ErrorsCount = {0} coisas a corrigir
        Duplicate = Duplicar
        SaveAsTemplate = Guardar como modelo
        TemplateName = Nome do modelo
        NewFromTemplate = Novo a partir de modelo
        SavedTemplates = Modelos guardados
        TemplateSaved = «{0}» guardado como modelo
        Duplicated = «{0}» duplicado
        MoreActions = Mais ações
        DiscardTitle = Descartar as alterações?
        DiscardText = O que alterou aqui ainda não está guardado.
        Discard = Descartar
        KeepEditing = Continuar a editar
        You = Você
        SaveKeys = Ctrl+Enter guarda
        RepeatNewHint = Guarde primeiro e depois defina a repetição
        NewEventFrom = Novo: {0}
        Unchanged = Sem alterações
        Ask = Perguntar
        AskTitle = Perguntar ao plano
        AskPlaceholder = Pergunte sobre o plano
        AskIntro = Pergunte por trabalho atrasado, conflitos, tempo livre ou carga, ou peça para mover algo. Nada muda até você aceitar.
        AskEnglishOnly = Aqui as perguntas são lidas em inglês; as sugestões funcionam como estão.
        AskRules = Respondido por regras nesta página: sem modelo, nada é enviado.
        AskModel = Responde um modelo; cada alteração espera o seu Aceitar.
        AskClear = Limpar a conversa
        AskResize = Redimensionar o painel
        AskSuggestions = Sugestões
        AskNotUnderstood = Não consegui entender. Experimente uma destas:
        AskSelectAll = Selecionar tudo
        AskShowOnly = Mostrar só estes
        AskShowingOnly = A mostrar só {0} eventos
        AskShowAll = Mostrar tudo
        AskUseSlot = Usar este horário
        AskSlotFor = Para «{0}»
        AskFreeTime = Tempo livre
        AskLoad = Carga
        AskOver = Acima da capacidade
        AskBooked = {0} de {1} h
        AskConflicts = Conflitos
        AskShow = Mostrar
        AskProposeFix = Propor uma solução
        AskCritical = Caminho crítico
        AskSlack = {0} h de folga
        AskEnds = Termina {0}
        AskChanges = O que mudou
        AskExplain = Porque está aqui
        AskProposal = Alteração proposta
        AskAccept = Aceitar
        AskReject = Rejeitar
        AskAccepted = Aceite
        AskRejected = Rejeitado
        AskDropped = Já não está aberto
        AskClears = Resolve {0}
        AskMakes = Cria {0}
        AskEndMoves = O plano termina {0} (antes {1})
        AskMoreChanges = mais {0} alterações
        AskWorking = A calcular a alteração
        AskApplied = Aplicado: {0}
        AskRefused = Não é possível: {0}
        AskNothing = Nada encontrado.
        AskMore = mais {0}
        AskRunning = A correr
        AskFailed = Falhou
        AskArguments = Argumentos
        AskResult = Resultado
        AskSend = Enviar
        AskStop = Parar
        AskThinking = A pensar
        AskEventsFound = {0} eventos
        AskKnockOn = move-se com ele
        AskOverlaps = Sobreposições
        AskBrokenLinks = Ligações quebradas
        AskMissedDeadlines = Prazos falhados
        AskOtherProblems = Outros problemas
        AskWaitingForYou = À espera que aceite
        AskLate = Atrasado
        AskAtRisk = Em risco
        AskInProgress = Em curso
        AskNotStarted = Não iniciado
        AskWas = antes {0}
        AskTools = O que foi executado
        AskNoChanges = Nada mudou.
        AskPanelLabel = Assistente
        AskYou = Você
        MyRequests = Pedidos
        MyBell = {0} alterações desde a última vez
        MyNothingNew = Nada de novo desde a última vez
        MyStart = Começar
        MyNote = Nota
        MyNoteHint = Uma nota para o planeamento
        MyAcknowledge = Entendido
        MyAskSwap = Pedir troca
        MySwapWith = Trocar com
        MyAnyone = Qualquer pessoa
        MySendRequest = Enviar pedido
        MyAddToCalendar = Adicionar ao calendário (.ics)
        MyTimeOff = Folgas
        MyAskTimeOff = Pedir folga
        MyFirstDay = Primeiro dia
        MyLastDay = Último dia
        MyReason = Motivo
        MyReasonHint = Férias, consulta…
        MyWaiting = Pendente
        MyApproved = Aprovado
        MyDeclined = Recusado
        MyNoRequests = Ainda sem pedidos
        MySwapOf = Troca «{0}»
        MyTimeOffOf = Folga {0}
        MyApprove = Aprovar
        MyDecline = Recusar
        MyReminder = «{0}» começa em {1} min
        MyRefresh = Atualizar
        MyUpToDate = Atualizado
        MyRequestSent = Pedido enviado
        MyNoteSaved = Nota guardada
        MyInbox = Pedidos por responder
        MyInboxEmpty = Nada pendente
        MyFrom = De {0}
        MyPerson = Pessoa
        MyStarted = Iniciado
        MyMenu = O meu horário
        MyNoteFor = Nota sobre «{0}»
        """;

    // Dutch (nl).
    private const string Dutch = """
        Today = Vandaag
        GoToToday = Naar vandaag
        Earlier = Eerder
        Later = Later
        Zoom = Zoom
        ZoomIn = Inzoomen
        ZoomOut = Uitzoomen
        FitProject = Project passend maken
        FitSelection = Selectie passend maken
        Custom = Aangepast
        Hours = Uren
        Days = Dagen
        Weeks = Weken
        Months = Maanden
        Quarters = Kwartalen
        FindEvent = Afspraak zoeken
        FindEventLabel = Afspraak op naam zoeken (Enter voor de volgende)
        NoMatch = Geen resultaat
        FilterRows = Rijen filteren
        FilterRowsLabel = Rijen op naam filteren
        ClearFilter = Rijfilter wissen
        Undo = Ongedaan maken
        Redo = Opnieuw
        NothingToUndo = Niets ongedaan te maken
        NothingToRedo = Niets opnieuw te doen
        UndoThis = “{0}” ongedaan maken
        RedoThis = “{0}” opnieuw
        Level = Egaliseren
        LevelOptions = Opties voor egaliseren
        LevelOptionsHint = Datums, resources, prioriteit, splitsingen
        View = Weergave
        ViewHint = Lijnen, rijen, voettekst, balken
        More = Meer
        MoreTools = Meer hulpmiddelen
        TimelineTools = Hulpmiddelen van de tijdlijn
        DateGroup = Datum
        History = Geschiedenis
        Selected = {0} geselecteerd
        ClearSelection = Selectie wissen
        Selection = Selectie
        Delete = Verwijderen
        Copy = Kopiëren
        Cut = Knippen
        Done = Klaar
        Cancel = Annuleren
        Save = Opslaan
        Close = Sluiten
        Apply = Toepassen
        Retry = Opnieuw proberen
        Remove = Weghalen
        None = Geen
        Off = Uit
        Dependencies = Afhankelijkheden
        Focus = Focus
        All = Alle
        TimeRanges = Tijdvakken
        FilteredEvents = Gefilterde afspraken
        Hide = Verbergen
        Dim = Dimmen
        Rows = Rijen
        GroupBy = Groeperen op
        CollapseAll = Alles inklappen
        ExpandAll = Alles uitklappen
        Layout = Indeling
        Stack = Stapelen
        Pack = Inpakken
        Overlap = Overlappen
        LayoutStackHint = Elke overlap krijgt een eigen baan en de rij groeit.
        LayoutPackHint = Rijen houden hun hoogte; overlappende balken krijgen smallere banen.
        LayoutOverlapHint = Rijen houden hun hoogte; overlappende balken liggen over elkaar.
        Density = Dichtheid
        Compact = Compact
        Default = Standaard
        Comfortable = Ruim
        ZebraRows = Zebrarijen
        Footer = Voettekst
        Summary = Samenvatting
        Events = Afspraken
        Minimap = Minikaart
        Histograms = Histogrammen
        Bars = Balken
        Style = Stijl
        Soft = Zacht
        Solid = Vol
        CriticalPath = Kritiek pad
        Time = Tijd
        HideWeekends = Weekenden verbergen
        WorkingHoursOnly = Alleen werktijd
        From = Van
        To = Tot
        ToAfterFrom = “Tot” moet na “Van” liggen.
        Language = Taal
        TimeZone = Tijdzone
        SecondZone = Tweede tijdzone
        FindZone = Tijdzone zoeken
        CommonZones = Veelgebruikte tijdzones
        OtherZones = Andere tijdzones
        YourZone = Uw tijdzone
        NoZoneFound = Geen tijdzone gevonden
        EditMenu = Bewerken…
        Rename = Hernoemen
        MarkDone = Markeren als klaar
        MarkNotDone = Markeren als niet klaar
        PinHere = Hier vastzetten
        Unpin = Losmaken
        SplitHere = Hier splitsen
        AddDeadlineHere = Deadline hier toevoegen
        PreviousOnRow = Naar de vorige van deze resource
        NextOnRow = Naar de volgende van deze resource
        ZoomToSelection = Inzoomen op selectie
        ZoomToFit = Alles tonen
        PasteHere = Hier plakken
        NewEventHere = Nieuwe afspraak hier
        NewMilestoneHere = Nieuwe mijlpaal hier
        EditSeries = Reeks bewerken…
        DetachFromSeries = Losmaken uit de reeks
        EditEvent = Afspraak bewerken
        General = Algemeen
        ScheduleTab = Planning
        ResourcesTab = Resources
        LinksTab = Koppelingen
        EventDetails = Details van de afspraak
        Name = Naam
        Resource = Resource
        WorkHours = Werk (uren)
        Milestone = Mijlpaal
        Progress = Voortgang
        NeedsFix = (moet worden verbeterd)
        RuleNotMetMark = (een regel wordt niet gehaald)
        SaveWaits = Opslaan wacht tot het tabblad met de rode stip is verbeterd.
        Repeat = Herhalen
        Repeats = Herhaalt zich
        DoesNotRepeat = Herhaalt niet
        Daily = Elke dag
        Weekly = Elke week
        Monthly = Elke maand
        Yearly = Elk jaar
        Every = Elke
        UnitDays = dagen
        UnitWeeks = weken
        UnitMonths = maanden
        UnitYears = jaar
        OnDays = Op
        OnDayOfMonth = Op dag {0}
        OnWeekdayOfMonth = Op de {0} {1}
        Ordinal1 = eerste
        Ordinal2 = tweede
        Ordinal3 = derde
        Ordinal4 = vierde
        OrdinalLast = laatste
        Ends = Eindigt
        EndsNever = Nooit
        EndsOnDate = Op een datum
        EndsAfter = Na een aantal keer
        Times = keer
        SkipDates = Deze datums overslaan
        AddDate = Datum toevoegen
        NoSkips = Geen overgeslagen
        RepeatNeedsDay = Kies minstens één dag.
        SumDaily = Elke dag
        SumEveryNDays = Elke {0} dagen
        SumWeekly = Elke week op {0}
        SumEveryNWeeks = Elke {0} weken op {1}
        SumMonthlyDay = Elke maand op dag {0}
        SumEveryNMonthsDay = Elke {0} maanden op dag {1}
        SumMonthlyWeekday = Elke maand op de {0} {1}
        SumEveryNMonthsWeekday = Elke {0} maanden op de {1} {2}
        SumYearly = Elk jaar op {0}
        SumEveryNYears = Elke {0} jaar op {1}
        SumUntil = {0} tot {1}
        SumCount = {0}, {1} keer
        SumSkips = {0}, behalve {1}
        ListAnd = {0} en {1}
        ListJoin = {0}, {1}
        RecurringMove = Een terugkerende afspraak verplaatsen
        RecurringResize = Een terugkerende afspraak wijzigen
        RecurringRename = Een terugkerende afspraak hernoemen
        RecurringDelete = Een terugkerende afspraak verwijderen
        RecurringQuestion = “{0}” herhaalt zich. Welke wijzigt dit?
        ThisOne = Deze
        ThisOneHint = Alleen die op {0}; de rest blijft zoals hij is.
        ThisAndFollowing = Deze en volgende
        ThisAndFollowingHint = Die op {0} en alle latere; de eerdere blijven.
        AllOfThem = Allemaal
        AllHint = Elke keer dat “{0}” plaatsvindt, ook eerdere.
        Sources = Bronnen
        SourcesTitle = Waar de afspraken vandaan komen
        Refetch = Opnieuw laden
        RefetchAll = Alles opnieuw laden
        Loading = Laden…
        HeldCount = {0} afspraken geladen
        SourceFailed = {0} is niet geladen
        SourceFailedWhy = {0} is niet geladen: {1}
        SaveChanges = Wijzigingen opslaan
        Unsaved = {0} niet opgeslagen
        Saving = Opslaan…
        Saved = Opgeslagen
        SaveFailed = Opslaan mislukt: {0}
        NothingToSave = Niets op te slaan
        Unplanned = Niet gepland
        ToPlan = {0} te plannen
        FindItem = Klus zoeken
        DragHint = Sleep er een naar een rij, of selecteer hem en druk op Enter, dan de pijltjestoetsen.
        DragHintTouch = Houd er een vast tot hij omhoog komt en sleep hem naar een rij.
        NothingToPlan = Niets meer te plannen.
        NoItemMatch = Niets gevonden.
        CantGoHere = Kan hier niet: {0}
        DurationHours = {0} u
        ShowList = Lijst tonen
        HideList = Lijst verbergen
        Planned = “{0}” gepland op {1}
        Export = Exporteren
        ExportCsv = Spreadsheet (CSV)
        ExportImage = Afbeelding (PNG)
        ExportPrint = Afdrukken of PDF
        ExportIcs = Agendabestand (.ics)
        ImportIcs = Agendabestand importeren
        CsvWhat = Wat
        CsvEvents = Afspraken
        CsvRows = Rijen zoals getoond
        ImageScale = Grootte
        Scale1 = Normaal
        Scale2 = Dubbel
        ImageArea = Tonen
        WholePlan = Hele planning
        OnScreen = Wat in beeld is
        Preview = Voorbeeld
        Download = Downloaden
        Paper = Papier
        Orientation = Stand
        Landscape = Liggend
        Portrait = Staand
        PagesWide = Pagina’s breed
        PageCount = {0} pagina’s
        PrintTitle = Titel
        Print = Afdrukken
        PdfHint = Kies voor een PDF “Opslaan als PDF” in het afdrukvenster.
        Lines = {0} regels
        ChooseFile = Bestand kiezen
        PasteCalendar = Of plak de agendatekst
        ReadText = Inlezen
        FoundEvents = {0} afspraken gevonden
        LeftOut = Weggelaten
        AddEvents = {0} afspraken toevoegen
        AddedEvents = {0} afspraken toegevoegd
        NoEventsFound = Geen afspraken gevonden.
        OnRow = Rij
        Deleted = “{0}” verwijderd
        LevelTip = Stelt afspraken uit tot er geen meer overlapt op hun resource, met behoud van elke afhankelijkheid en agenda; één keer ongedaan maken draait het terug.
        EmptyState = Sleep over een rij om de eerste afspraak toe te voegen.
        NewEvent = Nieuwe afspraak
        AddedEvent = ‘{0}’ toegevoegd
        ShowAs = Weergeven als
        TimelineView = Tijdlijn
        CalendarView = Agenda
        ViewDay = Dag
        ViewWeek = Week
        ViewMonth = Maand
        CalendarViewLabel = Agendaweergave
        PreviousPeriod = Vorige
        NextPeriod = Volgende
        GoToDate = Naar een datum
        AllResources = Alle resources
        ResourcesShown = {0} van {1}
        ShowResources = Getoonde resources
        EventsOnDay = Afspraken op {0}
        NoEventsDay = Geen afspraken
        CalendarEmpty = Sleep over de uren om de eerste afspraak toe te voegen.
        LoadingCalendar = Agenda wordt geladen
        ViewList = Lijst
        ViewYear = Jaar
        ViewDaysN = {0} dagen
        ViewWeeksN = {0} weken
        ViewOptions = Weergaveopties
        ListSpan = De lijst toont
        ShowEmptyDays = Lege dagen tonen
        TintBy = Dagen kleuren op
        TintHours = Geboekte uren
        TintCount = Aantal afspraken
        LoadLess = Minder
        LoadMore = Meer
        LoadLegend = Drukkere dagen zijn donkerder
        ByPerson = Per persoon
        ByPersonHint = Een kolom per persoon in de dagweergaven
        PrintCalendar = Agenda afdrukken
        PrintHint = Pagina’s zoals ze worden afgedrukt, met datum, paginanummers en kleurlegenda
        PaperLetter = Letter
        PaperLegal = Legal
        PagesCount = {0} pagina’s
        PageOne = 1 pagina
        PrintPeriods = Hoeveel
        NoEventsList = Niets gepland voor deze dagen
        SplitView = Gesplitst
        MovedAcross = {0} verplaatst naar {1}
        RefusedAcross = {0} blijft waar het was: {1}
        Legend = Kleurlegenda
        MoreOptions = Meer opties
        OpenFullEditor = Openen in de volledige editor
        FullEditorTitle = Afspraak
        SectionsLabel = Onderdelen
        SecDetails = Details
        SecTime = Tijd
        SecPeople = Personen
        SecRules = Regels
        SecLinks = Koppelingen
        SecChecklist = Checklist
        SecNotes = Bestanden en notities
        SecActivity = Activiteit
        SecFields = Meer velden
        EventType = Soort
        TypeTask = Taak
        TypeMeeting = Vergadering
        TypeShift = Dienst
        Colour = Kleur
        ColourAuto = Automatisch
        ColourN = Kleur {0}
        Status = Status
        StatusTodo = Niet begonnen
        StatusDoing = Bezig
        StatusDone = Klaar
        StatusBlocked = Geblokkeerd
        PercentDone = Percentage klaar
        Priority = Prioriteit
        PriorityLow = Laag
        PriorityNormal = Normaal
        PriorityHigh = Hoog
        PriorityUrgent = Dringend
        Location = Locatie
        LocationHint = Een ruimte, een adres of een beltoets-link
        Description = Beschrijving
        DescriptionPlaceholder = Notities, agenda, links…
        Tags = Labels
        TagsPlaceholder = Label toevoegen
        CreateTag = „{0}” maken
        StartLabel = Begin
        EndLabel = Einde
        Duration = Duur
        DurationHint = Werkuren van begin tot einde
        Effort = Inspanning
        EffortHint = Persoonsuren: duur × personen
        HoursValue = {0} u
        AllDay = Hele dag
        EndsDayOff = Eindigt {0} omdat {1} geen werkdag is
        EndsPartOff = Eindigt {0} omdat {1} geen werktijd is
        EndsOvernight = Eindigt {0}: het werk stopt om {1} en gaat de volgende werkdag verder
        StartsLater = Begint {0}, de eerste werktijd na {1}
        PartMorning = {0}ochtend
        PartAfternoon = {0}middag
        ConstraintLabel = Planningsregel
        ConstraintAsap = Zo snel mogelijk
        ConstraintAsapHint = Begint zodra koppelingen en personen het toelaten
        ConstraintMso = Moet beginnen op
        ConstraintMsoHint = Begint precies dan, wat er ook verschuift
        ConstraintSnet = Niet eerder dan
        ConstraintSnetHint = Begint dan of later
        ConstraintOther = Andere regel (blijft)
        DeadlineLabel = Deadline
        DeadlineHint = Er verschijnt een waarschuwing als het later eindigt
        TimesIn = Tijden in {0}
        AssignedPeople = Wie eraan werkt
        AddPerson = Persoon toevoegen
        FindPerson = Persoon zoeken
        NoPersonMatch = Niemand gevonden.
        Units = Deel van hun tijd
        RemovePerson = {0} verwijderen
        LoadOver = {0} zit op {1} op {2}
        LoadFine = {0} heeft op deze dagen ruimte
        EffortDriven = Meer mensen zijn sneller klaar
        FindFreeTime = Vrije tijd zoeken
        FreeTimeHint = De eerstvolgende momenten waarop iedereen {0} vrij is
        NoFreeTime = Geen vrije tijd in de komende vier weken
        UseThisTime = Deze tijd gebruiken
        NeedPerson = Voeg eerst iemand toe
        CanMove = Verplaatsbaar
        CanResize = Duur aanpasbaar
        CanReassign = Persoon wijzigbaar
        LockedLabel = Vergrendeld
        LockedHint = Niets wijzigt het tot het ontgrendeld is
        KeepWithin = Binnen houden
        KeepWithinHint = Het kan niet buiten deze data
        NoOverlapLabel = Geen overlap
        NoOverlapHint = Verplaatsen naar bezette tijd wordt geweigerd
        SchedulingMode = Planning
        Automatic = Automatisch
        AutomaticHint = Volgt koppelingen en personen
        Manual = Handmatig
        ManualHint = Blijft waar het staat
        WaitsFor = Wacht op
        ThenComes = Daarna komt
        LinkTypeLabel = Soort koppeling
        FinishToStart = Einde–begin
        StartToStart = Begin–begin
        FinishToFinish = Einde–einde
        StartToFinish = Begin–einde
        LagHours = Vertraging (u)
        AddLink = Koppeling toevoegen
        FindEventToLink = Afspraak zoeken
        LinkCycle = Deze koppeling zou een kring maken
        NoLinks = Nog geen koppelingen
        AddItem = Item toevoegen
        ItemPlaceholder = Wat er moet gebeuren
        ChecklistDrives = Afvinken zet het percentage klaar
        ChecklistCount = {0} van {1} klaar
        MoveUp = Omhoog
        MoveDown = Omlaag
        NoItems = Nog niets op de lijst
        ReorderHint = Sleep de greep, of druk op Spatie en de pijlen, om te ordenen
        Files = Bestanden
        AttachFile = Bestand bijvoegen
        AttachFailed = Bestand kon niet worden bijgevoegd: {0}
        NoFiles = Nog geen bestanden
        Comments = Opmerkingen
        AddComment = Opmerking toevoegen
        Post = Plaatsen
        NoComments = Nog geen opmerkingen
        NoActivity = Nog geen wijzigingen
        ActivityChanged = {0} wijzigde {1}
        ActivityCreated = {0} heeft het gemaakt
        PlanHistory = Recente wijzigingen in de planning
        FieldRequired = Verplicht
        FieldNumber = Voer een getal in
        FieldMin = Minstens {0}
        FieldMax = Hoogstens {0}
        FieldOption = Kies een van de opties
        FieldDate = Voer een datum in
        FixThese = Los dit op voor het opslaan
        NameRequired = Geef het een naam
        EndBeforeStart = Het einde moet na het begin liggen
        PercentRange = Tussen 0 en 100
        ErrorsCount = {0} punten op te lossen
        Duplicate = Dupliceren
        SaveAsTemplate = Opslaan als sjabloon
        TemplateName = Naam van het sjabloon
        NewFromTemplate = Nieuw uit sjabloon
        SavedTemplates = Opgeslagen sjablonen
        TemplateSaved = „{0}” opgeslagen als sjabloon
        Duplicated = „{0}” gedupliceerd
        MoreActions = Meer acties
        DiscardTitle = Wijzigingen weggooien?
        DiscardText = Wat je hier hebt gewijzigd, is nog niet opgeslagen.
        Discard = Weggooien
        KeepEditing = Verder bewerken
        You = Jij
        SaveKeys = Ctrl+Enter slaat op
        RepeatNewHint = Sla het eerst op, stel daarna de herhaling in
        NewEventFrom = Nieuw: {0}
        Unchanged = Geen wijzigingen
        Ask = Vragen
        AskTitle = Vraag het rooster
        AskPlaceholder = Vraag iets over het rooster
        AskIntro = Vraag naar werk dat te laat is, conflicten, vrije tijd of belasting, of laat iets verplaatsen. Er verandert niets tot je accepteert.
        AskEnglishOnly = Vragen worden hier in het Engels gelezen; de suggesties werken zoals ze zijn.
        AskRules = Beantwoord door regels op deze pagina: geen model, er wordt niets verstuurd.
        AskModel = Beantwoord door een model; elke wijziging wacht op jouw akkoord.
        AskClear = Gesprek wissen
        AskResize = Paneelgrootte wijzigen
        AskSuggestions = Suggesties
        AskNotUnderstood = Dat kon ik niet lezen. Probeer een van deze:
        AskSelectAll = Alles selecteren
        AskShowOnly = Alleen deze tonen
        AskShowingOnly = Alleen {0} items zichtbaar
        AskShowAll = Alles tonen
        AskUseSlot = Dit tijdslot gebruiken
        AskSlotFor = Voor ‘{0}’
        AskFreeTime = Vrije tijd
        AskLoad = Belasting
        AskOver = Overbelast
        AskBooked = {0} van {1} u
        AskConflicts = Conflicten
        AskShow = Tonen
        AskProposeFix = Oplossing voorstellen
        AskCritical = Kritiek pad
        AskSlack = {0} u speling
        AskEnds = Eindigt {0}
        AskChanges = Wat er veranderde
        AskExplain = Waarom het hier staat
        AskProposal = Voorgestelde wijziging
        AskAccept = Accepteren
        AskReject = Afwijzen
        AskAccepted = Geaccepteerd
        AskRejected = Afgewezen
        AskDropped = Niet meer open
        AskClears = Lost {0} op
        AskMakes = Maakt {0}
        AskEndMoves = Het plan eindigt {0} (was {1})
        AskMoreChanges = nog {0} wijzigingen
        AskWorking = Wijziging wordt berekend
        AskApplied = Toegepast: {0}
        AskRefused = Niet mogelijk: {0}
        AskNothing = Niets gevonden.
        AskMore = nog {0}
        AskRunning = Bezig
        AskFailed = Mislukt
        AskArguments = Argumenten
        AskResult = Resultaat
        AskSend = Versturen
        AskStop = Stoppen
        AskThinking = Denkt na
        AskEventsFound = {0} items
        AskKnockOn = schuift mee
        AskOverlaps = Overlappingen
        AskBrokenLinks = Geschonden koppelingen
        AskMissedDeadlines = Gemiste deadlines
        AskOtherProblems = Andere problemen
        AskWaitingForYou = Wacht op jouw akkoord
        AskLate = Te laat
        AskAtRisk = Risico
        AskInProgress = Bezig
        AskNotStarted = Niet begonnen
        AskWas = was {0}
        AskTools = Wat er draaide
        AskNoChanges = Er is niets veranderd.
        AskPanelLabel = Assistent
        AskYou = Jij
        MyRequests = Verzoeken
        MyBell = {0} wijzigingen sinds je laatste blik
        MyNothingNew = Niets nieuws sinds je laatste blik
        MyStart = Beginnen
        MyNote = Notitie
        MyNoteHint = Een notitie voor de planner
        MyAcknowledge = Begrepen
        MyAskSwap = Ruil aanvragen
        MySwapWith = Ruilen met
        MyAnyone = Iedereen
        MySendRequest = Verzoek versturen
        MyAddToCalendar = Aan agenda toevoegen (.ics)
        MyTimeOff = Vrij
        MyAskTimeOff = Vrij aanvragen
        MyFirstDay = Eerste dag
        MyLastDay = Laatste dag
        MyReason = Reden
        MyReasonHint = Vakantie, afspraak…
        MyWaiting = In afwachting
        MyApproved = Goedgekeurd
        MyDeclined = Afgewezen
        MyNoRequests = Nog geen verzoeken
        MySwapOf = Ruil ‘{0}’
        MyTimeOffOf = Vrij {0}
        MyApprove = Goedkeuren
        MyDecline = Afwijzen
        MyReminder = ‘{0}’ begint over {1} min
        MyRefresh = Vernieuwen
        MyUpToDate = Bijgewerkt
        MyRequestSent = Verzoek verstuurd
        MyNoteSaved = Notitie opgeslagen
        MyInbox = Te beantwoorden verzoeken
        MyInboxEmpty = Niets in afwachting
        MyFrom = Van {0}
        MyPerson = Persoon
        MyStarted = Begonnen
        MyMenu = Mijn rooster
        MyNoteFor = Notitie bij ‘{0}’
        """;

    // Swedish (sv).
    private const string Swedish = """
        Today = Idag
        GoToToday = Gå till idag
        Earlier = Tidigare
        Later = Senare
        Zoom = Zoom
        ZoomIn = Zooma in
        ZoomOut = Zooma ut
        FitProject = Anpassa till projektet
        FitSelection = Anpassa till markeringen
        Custom = Anpassad
        Hours = Timmar
        Days = Dagar
        Weeks = Veckor
        Months = Månader
        Quarters = Kvartal
        FindEvent = Sök en händelse
        FindEventLabel = Sök en händelse på namn (Enter för nästa)
        NoMatch = Ingen träff
        FilterRows = Filtrera rader
        FilterRowsLabel = Filtrera rader på namn
        ClearFilter = Rensa radfiltret
        Undo = Ångra
        Redo = Gör om
        NothingToUndo = Inget att ångra
        NothingToRedo = Inget att göra om
        UndoThis = Ångra ”{0}”
        RedoThis = Gör om ”{0}”
        Level = Utjämna
        LevelOptions = Alternativ för utjämning
        LevelOptionsHint = Datum, resurser, prioritet, delningar
        View = Visa
        ViewHint = Linjer, rader, sidfot, staplar
        More = Mer
        MoreTools = Fler verktyg
        TimelineTools = Tidslinjens verktyg
        DateGroup = Datum
        History = Historik
        Selected = {0} markerade
        ClearSelection = Rensa markeringen
        Selection = Markering
        Delete = Ta bort
        Copy = Kopiera
        Cut = Klipp ut
        Done = Klar
        Cancel = Avbryt
        Save = Spara
        Close = Stäng
        Apply = Använd
        Retry = Försök igen
        Remove = Ta bort
        None = Ingen
        Off = Av
        Dependencies = Beroenden
        Focus = Fokus
        All = Alla
        TimeRanges = Tidsintervall
        FilteredEvents = Filtrerade händelser
        Hide = Dölj
        Dim = Dämpa
        Rows = Rader
        GroupBy = Gruppera efter
        CollapseAll = Fäll ihop alla
        ExpandAll = Fäll ut alla
        Layout = Layout
        Stack = Stapla
        Pack = Packa
        Overlap = Överlappa
        LayoutStackHint = Varje överlapp får ett eget spår och raden växer.
        LayoutPackHint = Raderna behåller sin höjd; överlappande staplar får smalare spår.
        LayoutOverlapHint = Raderna behåller sin höjd; överlappande staplar ritas ovanpå varandra.
        Density = Täthet
        Compact = Kompakt
        Default = Standard
        Comfortable = Luftig
        ZebraRows = Randiga rader
        Footer = Sidfot
        Summary = Sammanfattning
        Events = Händelser
        Minimap = Minikarta
        Histograms = Histogram
        Bars = Staplar
        Style = Stil
        Soft = Mjuk
        Solid = Fylld
        CriticalPath = Kritisk linje
        Time = Tid
        HideWeekends = Dölj helger
        WorkingHoursOnly = Bara arbetstid
        From = Från
        To = Till
        ToAfterFrom = ”Till” måste vara efter ”Från”.
        Language = Språk
        TimeZone = Tidszon
        SecondZone = Andra tidszon
        FindZone = Sök en tidszon
        CommonZones = Vanliga tidszoner
        OtherZones = Andra tidszoner
        YourZone = Din tidszon
        NoZoneFound = Ingen tidszon matchar
        EditMenu = Redigera…
        Rename = Byt namn
        MarkDone = Markera som klar
        MarkNotDone = Markera som ej klar
        PinHere = Fäst här
        Unpin = Lossa
        SplitHere = Dela här
        AddDeadlineHere = Lägg till deadline här
        PreviousOnRow = Gå till föregående på resursen
        NextOnRow = Gå till nästa på resursen
        ZoomToSelection = Zooma till markeringen
        ZoomToFit = Visa allt
        PasteHere = Klistra in här
        NewEventHere = Ny händelse här
        NewMilestoneHere = Ny milstolpe här
        EditSeries = Redigera serien…
        DetachFromSeries = Lösgör från serien
        EditEvent = Redigera händelse
        General = Allmänt
        ScheduleTab = Planering
        ResourcesTab = Resurser
        LinksTab = Länkar
        EventDetails = Händelsens detaljer
        Name = Namn
        Resource = Resurs
        WorkHours = Arbete (timmar)
        Milestone = Milstolpe
        Progress = Förlopp
        NeedsFix = (behöver rättas)
        RuleNotMetMark = (en regel uppfylls inte)
        SaveWaits = Spara väntar tills fliken med den röda pricken är rättad.
        Repeat = Upprepa
        Repeats = Upprepas
        DoesNotRepeat = Upprepas inte
        Daily = Varje dag
        Weekly = Varje vecka
        Monthly = Varje månad
        Yearly = Varje år
        Every = Var
        UnitDays = dag
        UnitWeeks = vecka
        UnitMonths = månad
        UnitYears = år
        OnDays = På
        OnDayOfMonth = Den {0}:e
        OnWeekdayOfMonth = Den {0} {1}
        Ordinal1 = första
        Ordinal2 = andra
        Ordinal3 = tredje
        Ordinal4 = fjärde
        OrdinalLast = sista
        Ends = Slutar
        EndsNever = Aldrig
        EndsOnDate = Ett visst datum
        EndsAfter = Efter ett antal gånger
        Times = gånger
        SkipDates = Hoppa över dessa datum
        AddDate = Lägg till ett datum
        NoSkips = Inga överhoppade
        RepeatNeedsDay = Välj minst en dag.
        SumDaily = Varje dag
        SumEveryNDays = Var {0}:e dag
        SumWeekly = Varje vecka på {0}
        SumEveryNWeeks = Var {0}:e vecka på {1}
        SumMonthlyDay = Varje månad den {0}:e
        SumEveryNMonthsDay = Var {0}:e månad den {1}:e
        SumMonthlyWeekday = Varje månad den {0} {1}
        SumEveryNMonthsWeekday = Var {0}:e månad den {1} {2}
        SumYearly = Varje år den {0}
        SumEveryNYears = Vart {0}:e år den {1}
        SumUntil = {0} till och med {1}
        SumCount = {0}, {1} gånger
        SumSkips = {0}, utom {1}
        ListAnd = {0} och {1}
        ListJoin = {0}, {1}
        RecurringMove = Flytta en återkommande händelse
        RecurringResize = Ändra en återkommande händelse
        RecurringRename = Byt namn på en återkommande händelse
        RecurringDelete = Ta bort en återkommande händelse
        RecurringQuestion = ”{0}” upprepas. Vilka ändrar detta?
        ThisOne = Den här
        ThisOneHint = Bara den {0}; de andra förblir som de är.
        ThisAndFollowing = Den här och följande
        ThisAndFollowingHint = Den {0} och alla senare; de tidigare förblir.
        AllOfThem = Alla
        AllHint = Varje gång ”{0}” inträffar, även tidigare.
        Sources = Källor
        SourcesTitle = Var händelserna kommer ifrån
        Refetch = Läs in igen
        RefetchAll = Läs in allt igen
        Loading = Läser in…
        HeldCount = {0} händelser inlästa
        SourceFailed = {0} lästes inte in
        SourceFailedWhy = {0} lästes inte in: {1}
        SaveChanges = Spara ändringarna
        Unsaved = {0} osparade
        Saving = Sparar…
        Saved = Sparat
        SaveFailed = Kunde inte spara: {0}
        NothingToSave = Inget att spara
        Unplanned = Oplanerat
        ToPlan = {0} att planera
        FindItem = Sök ett jobb
        DragHint = Dra ett till en rad, eller markera det och tryck Enter, sedan piltangenterna.
        DragHintTouch = Håll ett tills det lyfter och dra det sedan till en rad.
        NothingToPlan = Inget kvar att planera.
        NoItemMatch = Inget matchar.
        CantGoHere = Kan inte placeras här: {0}
        DurationHours = {0} h
        ShowList = Visa listan
        HideList = Dölj listan
        Planned = ”{0}” planerat på {1}
        Export = Exportera
        ExportCsv = Kalkylblad (CSV)
        ExportImage = Bild (PNG)
        ExportPrint = Skriv ut eller PDF
        ExportIcs = Kalenderfil (.ics)
        ImportIcs = Importera en kalenderfil
        CsvWhat = Vad
        CsvEvents = Händelser
        CsvRows = Rader som de visas
        ImageScale = Storlek
        Scale1 = Normal
        Scale2 = Dubbel
        ImageArea = Visa
        WholePlan = Hela planen
        OnScreen = Det som syns
        Preview = Förhandsvisning
        Download = Ladda ned
        Paper = Papper
        Orientation = Riktning
        Landscape = Liggande
        Portrait = Stående
        PagesWide = Sidor i bredd
        PageCount = {0} sidor
        PrintTitle = Rubrik
        Print = Skriv ut
        PdfHint = För en PDF väljer du ”Spara som PDF” i utskriftsrutan.
        Lines = {0} rader
        ChooseFile = Välj en fil
        PasteCalendar = Eller klistra in kalendertexten
        ReadText = Läs in
        FoundEvents = {0} händelser hittade
        LeftOut = Utelämnade
        AddEvents = Lägg till {0} händelser
        AddedEvents = {0} händelser tillagda
        NoEventsFound = Inga händelser hittades.
        OnRow = Rad
        Deleted = ”{0}” borttagen
        LevelTip = Skjuter upp händelser tills ingen överlappar en annan på sin resurs, med varje beroende och kalender kvar; en ångring tar tillbaka det.
        EmptyState = Dra på en rad för att lägga till den första händelsen.
        NewEvent = Ny händelse
        AddedEvent = Lade till ”{0}”
        ShowAs = Visa som
        TimelineView = Tidslinje
        CalendarView = Kalender
        ViewDay = Dag
        ViewWeek = Vecka
        ViewMonth = Månad
        CalendarViewLabel = Kalendervy
        PreviousPeriod = Föregående
        NextPeriod = Nästa
        GoToDate = Gå till ett datum
        AllResources = Alla resurser
        ResourcesShown = {0} av {1}
        ShowResources = Visade resurser
        EventsOnDay = Händelser {0}
        NoEventsDay = Inga händelser
        CalendarEmpty = Dra över timmarna för att lägga till den första händelsen.
        LoadingCalendar = Kalendern laddas
        ViewList = Lista
        ViewYear = År
        ViewDaysN = {0} dagar
        ViewWeeksN = {0} veckor
        ViewOptions = Visningsalternativ
        ListSpan = Listan visar
        ShowEmptyDays = Visa tomma dagar
        TintBy = Färga dagar efter
        TintHours = Bokade timmar
        TintCount = Antal händelser
        LoadLess = Mindre
        LoadMore = Mer
        LoadLegend = Fullare dagar är mörkare
        ByPerson = Per person
        ByPersonHint = En kolumn per person i dagvyerna
        PrintCalendar = Skriv ut kalendern
        PrintHint = Sidorna som de skrivs ut, med datum, sidnummer och färgförklaring
        PaperLetter = Letter
        PaperLegal = Legal
        PagesCount = {0} sidor
        PageOne = 1 sida
        PrintPeriods = Hur många
        NoEventsList = Inget planerat för de här dagarna
        SplitView = Delad
        MovedAcross = {0} flyttad till {1}
        RefusedAcross = {0} stannar kvar: {1}
        Legend = Färgförklaring
        MoreOptions = Fler alternativ
        OpenFullEditor = Öppna i den fullständiga redigeraren
        FullEditorTitle = Händelse
        SectionsLabel = Avsnitt
        SecDetails = Detaljer
        SecTime = Tid
        SecPeople = Personer
        SecRules = Regler
        SecLinks = Länkar
        SecChecklist = Checklista
        SecNotes = Filer och anteckningar
        SecActivity = Aktivitet
        SecFields = Fler fält
        EventType = Typ
        TypeTask = Uppgift
        TypeMeeting = Möte
        TypeShift = Pass
        Colour = Färg
        ColourAuto = Automatisk
        ColourN = Färg {0}
        Status = Status
        StatusTodo = Inte påbörjad
        StatusDoing = Pågår
        StatusDone = Klar
        StatusBlocked = Blockerad
        PercentDone = Procent klart
        Priority = Prioritet
        PriorityLow = Låg
        PriorityNormal = Normal
        PriorityHigh = Hög
        PriorityUrgent = Brådskande
        Location = Plats
        LocationHint = Ett rum, en adress eller en samtalslänk
        Description = Beskrivning
        DescriptionPlaceholder = Anteckningar, dagordning, länkar …
        Tags = Taggar
        TagsPlaceholder = Lägg till tagg
        CreateTag = Skapa ”{0}”
        StartLabel = Start
        EndLabel = Slut
        Duration = Varaktighet
        DurationHint = Arbetstimmar från start till slut
        Effort = Arbetsinsats
        EffortHint = Persontimmar: varaktighet × personer
        HoursValue = {0} h
        AllDay = Heldag
        EndsDayOff = Slutar {0} eftersom {1} inte är en arbetsdag
        EndsPartOff = Slutar {0} eftersom {1} inte är arbetstid
        EndsOvernight = Slutar {0}: arbetet stannar {1} och fortsätter nästa arbetsdag
        StartsLater = Börjar {0}, första arbetstiden efter {1}
        PartMorning = {0} förmiddag
        PartAfternoon = {0} eftermiddag
        ConstraintLabel = Planeringsregel
        ConstraintAsap = Så snart som möjligt
        ConstraintAsapHint = Börjar så snart länkar och personer tillåter
        ConstraintMso = Måste börja
        ConstraintMsoHint = Börjar exakt då, vad som än flyttas
        ConstraintSnet = Inte tidigare än
        ConstraintSnetHint = Börjar då eller senare
        ConstraintOther = Annan regel (behålls)
        DeadlineLabel = Deadline
        DeadlineHint = En varning visas om den slutar senare
        TimesIn = Tider visas i {0}
        AssignedPeople = Vem som arbetar med det
        AddPerson = Lägg till en person
        FindPerson = Hitta en person
        NoPersonMatch = Ingen matchar.
        Units = Andel av deras tid
        RemovePerson = Ta bort {0}
        LoadOver = {0} är på {1} {2}
        LoadFine = {0} har tid de här dagarna
        EffortDriven = Fler personer blir klara fortare
        FindFreeTime = Hitta en ledig tid
        FreeTimeHint = Nästa tider då alla här är lediga i {0}
        NoFreeTime = Ingen ledig tid de kommande fyra veckorna
        UseThisTime = Använd den här tiden
        NeedPerson = Lägg till någon först
        CanMove = Kan flyttas
        CanResize = Längd kan ändras
        CanReassign = Person kan ändras
        LockedLabel = Låst
        LockedHint = Inget ändrar det förrän det låses upp
        KeepWithin = Håll inom
        KeepWithinHint = Det kan inte flyttas utanför datumen
        NoOverlapLabel = Ingen överlappning
        NoOverlapHint = En flytt till upptagen tid nekas
        SchedulingMode = Planering
        Automatic = Automatisk
        AutomaticHint = Följer länkar och personer
        Manual = Manuell
        ManualHint = Stannar där det läggs
        WaitsFor = Väntar på
        ThenComes = Sedan kommer
        LinkTypeLabel = Länktyp
        FinishToStart = Slut till start
        StartToStart = Start till start
        FinishToFinish = Slut till slut
        StartToFinish = Start till slut
        LagHours = Fördröjning (h)
        AddLink = Lägg till en länk
        FindEventToLink = Hitta en händelse
        LinkCycle = Länken skulle skapa en slinga
        NoLinks = Inga länkar än
        AddItem = Lägg till en punkt
        ItemPlaceholder = Vad som behöver göras
        ChecklistDrives = Bockar sätter procent klart
        ChecklistCount = {0} av {1} klara
        MoveUp = Flytta upp
        MoveDown = Flytta ned
        NoItems = Inget på listan än
        ReorderHint = Dra i greppet, eller tryck Blanksteg och pilarna, för att ordna om
        Files = Filer
        AttachFile = Bifoga en fil
        AttachFailed = Det gick inte att bifoga filen: {0}
        NoFiles = Inga filer än
        Comments = Kommentarer
        AddComment = Skriv en kommentar
        Post = Skicka
        NoComments = Inga kommentarer än
        NoActivity = Inga ändringar än
        ActivityChanged = {0} ändrade {1}
        ActivityCreated = {0} skapade det
        PlanHistory = Senaste ändringarna i planen
        FieldRequired = Obligatoriskt
        FieldNumber = Ange ett tal
        FieldMin = Minst {0}
        FieldMax = Högst {0}
        FieldOption = Välj ett av alternativen
        FieldDate = Ange ett datum
        FixThese = Åtgärda innan du sparar
        NameRequired = Ge det ett namn
        EndBeforeStart = Slutet måste vara efter starten
        PercentRange = Mellan 0 och 100
        ErrorsCount = {0} saker att åtgärda
        Duplicate = Duplicera
        SaveAsTemplate = Spara som mall
        TemplateName = Mallens namn
        NewFromTemplate = Ny från mall
        SavedTemplates = Sparade mallar
        TemplateSaved = ”{0}” sparad som mall
        Duplicated = ”{0}” duplicerad
        MoreActions = Fler åtgärder
        DiscardTitle = Kasta ändringarna?
        DiscardText = Det du ändrade här är inte sparat än.
        Discard = Kasta
        KeepEditing = Fortsätt redigera
        You = Du
        SaveKeys = Ctrl+Enter sparar
        RepeatNewHint = Spara först, ställ sedan in upprepningen
        NewEventFrom = Ny: {0}
        Unchanged = Inga ändringar
        Ask = Fråga
        AskTitle = Fråga schemat
        AskPlaceholder = Fråga om schemat
        AskIntro = Fråga om försenat arbete, konflikter, ledig tid eller belastning, eller be att flytta något. Inget ändras förrän du godkänner.
        AskEnglishOnly = Frågor läses på engelska här; förslagen fungerar som de är.
        AskRules = Besvaras av regler på sidan: ingen modell, inget skickas.
        AskModel = Besvaras av en modell; varje ändring väntar på att du godkänner.
        AskClear = Rensa konversationen
        AskResize = Ändra panelens storlek
        AskSuggestions = Förslag
        AskNotUnderstood = Det kunde jag inte läsa. Prova någon av dessa:
        AskSelectAll = Markera alla
        AskShowOnly = Visa bara dessa
        AskShowingOnly = Visar bara {0} händelser
        AskShowAll = Visa alla
        AskUseSlot = Använd den här tiden
        AskSlotFor = För ”{0}”
        AskFreeTime = Ledig tid
        AskLoad = Belastning
        AskOver = Överbelastad
        AskBooked = {0} av {1} h
        AskConflicts = Konflikter
        AskShow = Visa
        AskProposeFix = Föreslå en lösning
        AskCritical = Kritisk linje
        AskSlack = {0} h marginal
        AskEnds = Slutar {0}
        AskChanges = Vad som ändrats
        AskExplain = Varför den ligger här
        AskProposal = Föreslagen ändring
        AskAccept = Godkänn
        AskReject = Avvisa
        AskAccepted = Godkänd
        AskRejected = Avvisad
        AskDropped = Inte längre öppen
        AskClears = Löser {0}
        AskMakes = Skapar {0}
        AskEndMoves = Planen slutar {0} (var {1})
        AskMoreChanges = {0} ändringar till
        AskWorking = Räknar ut ändringen
        AskApplied = Tillämpat: {0}
        AskRefused = Inte möjligt: {0}
        AskNothing = Inget hittades.
        AskMore = {0} till
        AskRunning = Körs
        AskFailed = Misslyckades
        AskArguments = Argument
        AskResult = Resultat
        AskSend = Skicka
        AskStop = Stoppa
        AskThinking = Tänker
        AskEventsFound = {0} händelser
        AskKnockOn = flyttas med
        AskOverlaps = Överlappningar
        AskBrokenLinks = Brutna länkar
        AskMissedDeadlines = Missade deadlines
        AskOtherProblems = Andra problem
        AskWaitingForYou = Väntar på att du godkänner
        AskLate = Försenad
        AskAtRisk = I riskzonen
        AskInProgress = Pågår
        AskNotStarted = Inte påbörjad
        AskWas = var {0}
        AskTools = Vad som kördes
        AskNoChanges = Inget har ändrats.
        AskPanelLabel = Assistent
        AskYou = Du
        MyRequests = Förfrågningar
        MyBell = {0} ändringar sedan du tittade senast
        MyNothingNew = Inget nytt sedan du tittade senast
        MyStart = Starta
        MyNote = Anteckning
        MyNoteHint = En anteckning till planeraren
        MyAcknowledge = Uppfattat
        MyAskSwap = Be om byte
        MySwapWith = Byt med
        MyAnyone = Vem som helst
        MySendRequest = Skicka förfrågan
        MyAddToCalendar = Lägg till i kalendern (.ics)
        MyTimeOff = Ledighet
        MyAskTimeOff = Ansök om ledighet
        MyFirstDay = Första dagen
        MyLastDay = Sista dagen
        MyReason = Anledning
        MyReasonHint = Semester, besök…
        MyWaiting = Väntar
        MyApproved = Godkänd
        MyDeclined = Avslagen
        MyNoRequests = Inga förfrågningar än
        MySwapOf = Byte ”{0}”
        MyTimeOffOf = Ledigt {0}
        MyApprove = Godkänn
        MyDecline = Avslå
        MyReminder = ”{0}” börjar om {1} min
        MyRefresh = Uppdatera
        MyUpToDate = Uppdaterad
        MyRequestSent = Förfrågan skickad
        MyNoteSaved = Anteckningen sparad
        MyInbox = Förfrågningar att besvara
        MyInboxEmpty = Inget väntar
        MyFrom = Från {0}
        MyPerson = Person
        MyStarted = Påbörjad
        MyMenu = Mitt schema
        MyNoteFor = Anteckning om ”{0}”
        """;

    // Chinese, Simplified (zh-Hans).
    private const string ChineseSimplified = """
        Today = 今天
        GoToToday = 转到今天
        Earlier = 更早
        Later = 更晚
        Zoom = 缩放
        ZoomIn = 放大
        ZoomOut = 缩小
        FitProject = 适应项目
        FitSelection = 适应所选
        Custom = 自定义
        Hours = 小时
        Days = 天
        Weeks = 周
        Months = 月
        Quarters = 季度
        FindEvent = 查找事件
        FindEventLabel = 按名称查找事件（按 Enter 查找下一个）
        NoMatch = 无匹配
        FilterRows = 筛选行
        FilterRowsLabel = 按名称筛选行
        ClearFilter = 清除行筛选
        Undo = 撤销
        Redo = 重做
        NothingToUndo = 没有可撤销的操作
        NothingToRedo = 没有可重做的操作
        UndoThis = 撤销“{0}”
        RedoThis = 重做“{0}”
        Level = 平衡
        LevelOptions = 平衡选项
        LevelOptionsHint = 日期、资源、优先级、拆分
        View = 视图
        ViewHint = 连线、行、页脚、条形
        More = 更多
        MoreTools = 更多工具
        TimelineTools = 时间线工具
        DateGroup = 日期
        History = 历史
        Selected = 已选 {0} 个
        ClearSelection = 清除所选
        Selection = 所选
        Delete = 删除
        Copy = 复制
        Cut = 剪切
        Done = 完成
        Cancel = 取消
        Save = 保存
        Close = 关闭
        Apply = 应用
        Retry = 重试
        Remove = 移除
        None = 无
        Off = 关
        Dependencies = 依赖关系
        Focus = 聚焦
        All = 全部
        TimeRanges = 时间段
        FilteredEvents = 被筛选的事件
        Hide = 隐藏
        Dim = 变暗
        Rows = 行
        GroupBy = 分组依据
        CollapseAll = 全部折叠
        ExpandAll = 全部展开
        Layout = 布局
        Stack = 堆叠
        Pack = 紧凑
        Overlap = 重叠
        LayoutStackHint = 每个重叠都有自己的通道，行会变高。
        LayoutPackHint = 行保持高度；重叠的条形使用更细的通道。
        LayoutOverlapHint = 行保持高度；重叠的条形相互覆盖绘制。
        Density = 密度
        Compact = 紧凑
        Default = 默认
        Comfortable = 宽松
        ZebraRows = 斑马行
        Footer = 页脚
        Summary = 汇总
        Events = 事件
        Minimap = 缩略图
        Histograms = 直方图
        Bars = 条形
        Style = 样式
        Soft = 柔和
        Solid = 实心
        CriticalPath = 关键路径
        Time = 时间
        HideWeekends = 隐藏周末
        WorkingHoursOnly = 仅工作时间
        From = 从
        To = 到
        ToAfterFrom = “到”必须晚于“从”。
        Language = 语言
        TimeZone = 时区
        SecondZone = 第二时区
        FindZone = 查找时区
        CommonZones = 常用时区
        OtherZones = 其他时区
        YourZone = 你的时区
        NoZoneFound = 没有匹配的时区
        EditMenu = 编辑…
        Rename = 重命名
        MarkDone = 标记为完成
        MarkNotDone = 标记为未完成
        PinHere = 固定在此
        Unpin = 取消固定
        SplitHere = 在此拆分
        AddDeadlineHere = 在此添加截止时间
        PreviousOnRow = 转到此资源的上一个
        NextOnRow = 转到此资源的下一个
        ZoomToSelection = 缩放到所选
        ZoomToFit = 显示全部
        PasteHere = 粘贴到此
        NewEventHere = 在此新建事件
        NewMilestoneHere = 在此新建里程碑
        EditSeries = 编辑系列…
        DetachFromSeries = 从系列中分离
        EditEvent = 编辑事件
        General = 常规
        ScheduleTab = 计划
        ResourcesTab = 资源
        LinksTab = 链接
        EventDetails = 事件详情
        Name = 名称
        Resource = 资源
        WorkHours = 工作量（小时）
        Milestone = 里程碑
        Progress = 进度
        NeedsFix = （需要修正）
        RuleNotMetMark = （有规则未满足）
        SaveWaits = 带红点的选项卡修正后才能保存。
        Repeat = 重复
        Repeats = 重复
        DoesNotRepeat = 不重复
        Daily = 每天
        Weekly = 每周
        Monthly = 每月
        Yearly = 每年
        Every = 每
        UnitDays = 天
        UnitWeeks = 周
        UnitMonths = 个月
        UnitYears = 年
        OnDays = 在
        OnDayOfMonth = 每月 {0} 日
        OnWeekdayOfMonth = {0}个{1}
        Ordinal1 = 第一
        Ordinal2 = 第二
        Ordinal3 = 第三
        Ordinal4 = 第四
        OrdinalLast = 最后一
        Ends = 结束
        EndsNever = 永不
        EndsOnDate = 在某日期
        EndsAfter = 重复若干次后
        Times = 次
        SkipDates = 跳过这些日期
        AddDate = 添加日期
        NoSkips = 未跳过任何日期
        RepeatNeedsDay = 请至少选择一天。
        SumDaily = 每天
        SumEveryNDays = 每 {0} 天
        SumWeekly = 每周{0}
        SumEveryNWeeks = 每 {0} 周的{1}
        SumMonthlyDay = 每月 {0} 日
        SumEveryNMonthsDay = 每 {0} 个月的 {1} 日
        SumMonthlyWeekday = 每月{0}个{1}
        SumEveryNMonthsWeekday = 每 {0} 个月的{1}个{2}
        SumYearly = 每年{0}
        SumEveryNYears = 每 {0} 年的{1}
        SumUntil = {0}，直到{1}
        SumCount = {0}，共 {1} 次
        SumSkips = {0}，跳过{1}
        ListAnd = {0}和{1}
        ListJoin = {0}、{1}
        RecurringMove = 移动重复事件
        RecurringResize = 更改重复事件
        RecurringRename = 重命名重复事件
        RecurringDelete = 删除重复事件
        RecurringQuestion = “{0}”会重复。此更改适用于哪些？
        ThisOne = 仅此一个
        ThisOneHint = 只改 {0} 的这一个；其余保持不变。
        ThisAndFollowing = 此个及以后
        ThisAndFollowingHint = {0} 的这一个及之后的全部；之前的保持不变。
        AllOfThem = 全部
        AllHint = “{0}”的每一次，包括之前的。
        Sources = 数据源
        SourcesTitle = 事件来自哪里
        Refetch = 重新加载
        RefetchAll = 全部重新加载
        Loading = 正在加载…
        HeldCount = 已加载 {0} 个事件
        SourceFailed = {0} 加载失败
        SourceFailedWhy = {0} 加载失败：{1}
        SaveChanges = 保存更改
        Unsaved = {0} 项未保存
        Saving = 正在保存…
        Saved = 已保存
        SaveFailed = 无法保存：{0}
        NothingToSave = 没有要保存的内容
        Unplanned = 未安排
        ToPlan = 待安排 {0} 项
        FindItem = 查找任务
        DragHint = 将任务拖到某一行，或选中后按 Enter，再用方向键。
        DragHintTouch = 按住任务直到它浮起，然后拖到某一行。
        NothingToPlan = 没有待安排的了。
        NoItemMatch = 没有匹配项。
        CantGoHere = 不能放在这里：{0}
        DurationHours = {0} 小时
        ShowList = 显示列表
        HideList = 隐藏列表
        Planned = “{0}”已安排到 {1}
        Export = 导出
        ExportCsv = 表格（CSV）
        ExportImage = 图片（PNG）
        ExportPrint = 打印或 PDF
        ExportIcs = 日历文件（.ics）
        ImportIcs = 导入日历文件
        CsvWhat = 内容
        CsvEvents = 事件
        CsvRows = 显示的行
        ImageScale = 大小
        Scale1 = 正常
        Scale2 = 两倍
        ImageArea = 范围
        WholePlan = 整个计划
        OnScreen = 屏幕上的内容
        Preview = 预览
        Download = 下载
        Paper = 纸张
        Orientation = 方向
        Landscape = 横向
        Portrait = 纵向
        PagesWide = 横向页数
        PageCount = {0} 页
        PrintTitle = 标题
        Print = 打印
        PdfHint = 要保存为 PDF，请在打印对话框中选择“另存为 PDF”。
        Lines = {0} 行
        ChooseFile = 选择文件
        PasteCalendar = 或粘贴日历文本
        ReadText = 读取
        FoundEvents = 找到 {0} 个事件
        LeftOut = 已略过
        AddEvents = 添加 {0} 个事件
        AddedEvents = 已添加 {0} 个事件
        NoEventsFound = 其中没有找到事件。
        OnRow = 行
        Deleted = 已删除“{0}”
        LevelTip = 推迟事件，直到每个资源上都没有重叠，并保留所有依赖关系和日历；一次撤销即可还原。
        EmptyState = 在某一行上拖动以添加第一个事件。
        NewEvent = 新事件
        AddedEvent = 已添加“{0}”
        ShowAs = 显示为
        TimelineView = 时间线
        CalendarView = 日历
        ViewDay = 日
        ViewWeek = 周
        ViewMonth = 月
        CalendarViewLabel = 日历视图
        PreviousPeriod = 上一个
        NextPeriod = 下一个
        GoToDate = 转到日期
        AllResources = 所有资源
        ResourcesShown = {0}/{1}
        ShowResources = 显示的资源
        EventsOnDay = {0} 的事件
        NoEventsDay = 没有事件
        CalendarEmpty = 在时间上拖动以添加第一个事件。
        LoadingCalendar = 正在加载日历
        ViewList = 列表
        ViewYear = 年
        ViewDaysN = {0} 天
        ViewWeeksN = {0} 周
        ViewOptions = 视图选项
        ListSpan = 列表显示
        ShowEmptyDays = 显示空白日
        TintBy = 日期着色依据
        TintHours = 已安排小时
        TintCount = 事件数量
        LoadLess = 较少
        LoadMore = 较多
        LoadLegend = 越忙的日子颜色越深
        ByPerson = 按人员
        ByPersonHint = 在日视图中每人一列
        PrintCalendar = 打印日历
        PrintHint = 按打印效果显示页面，含日期、页码和颜色图例
        PaperLetter = 信纸
        PaperLegal = 法律用纸
        PagesCount = {0} 页
        PageOne = 1 页
        PrintPeriods = 数量
        NoEventsList = 这些日子没有安排
        SplitView = 分屏
        MovedAcross = {0} 已移到 {1}
        RefusedAcross = {0} 保持原位：{1}
        Legend = 颜色图例
        MoreOptions = 更多选项
        OpenFullEditor = 在完整编辑器中打开
        FullEditorTitle = 事件
        SectionsLabel = 分区
        SecDetails = 详情
        SecTime = 时间
        SecPeople = 人员
        SecRules = 规则
        SecLinks = 依赖
        SecChecklist = 清单
        SecNotes = 文件和备注
        SecActivity = 动态
        SecFields = 更多字段
        EventType = 类型
        TypeTask = 任务
        TypeMeeting = 会议
        TypeShift = 班次
        Colour = 颜色
        ColourAuto = 自动
        ColourN = 颜色 {0}
        Status = 状态
        StatusTodo = 未开始
        StatusDoing = 进行中
        StatusDone = 已完成
        StatusBlocked = 受阻
        PercentDone = 完成百分比
        Priority = 优先级
        PriorityLow = 低
        PriorityNormal = 普通
        PriorityHigh = 高
        PriorityUrgent = 紧急
        Location = 地点
        LocationHint = 房间、地址或通话链接
        Description = 描述
        DescriptionPlaceholder = 备注、议程、链接…
        Tags = 标签
        TagsPlaceholder = 添加标签
        CreateTag = 创建“{0}”
        StartLabel = 开始
        EndLabel = 结束
        Duration = 工期
        DurationHint = 从开始到结束的工作小时数
        Effort = 工作量
        EffortHint = 人时：工期 × 人数
        HoursValue = {0} 小时
        AllDay = 全天
        EndsDayOff = 于 {0} 结束，因为 {1} 不是工作日
        EndsPartOff = 于 {0} 结束，因为 {1} 不是工作时间
        EndsOvernight = 于 {0} 结束：工作在 {1} 停止，下一个工作日继续
        StartsLater = 于 {0} 开始，即 {1} 之后的第一个工作时间
        PartMorning = {0}上午
        PartAfternoon = {0}下午
        ConstraintLabel = 排程规则
        ConstraintAsap = 尽早
        ConstraintAsapHint = 在依赖和人员允许时立即开始
        ConstraintMso = 必须开始于
        ConstraintMsoHint = 无论其他如何变化，都在此时开始
        ConstraintSnet = 不早于
        ConstraintSnetHint = 在此时或之后开始
        ConstraintOther = 其他规则（保留）
        DeadlineLabel = 截止日期
        DeadlineHint = 如果晚于此结束会显示警告
        TimesIn = 时间以 {0} 显示
        AssignedPeople = 负责人
        AddPerson = 添加人员
        FindPerson = 查找人员
        NoPersonMatch = 没有匹配的人员。
        Units = 投入比例
        RemovePerson = 移除 {0}
        LoadOver = {0} 在 {2} 的负荷为 {1}
        LoadFine = {0} 这几天有空
        EffortDriven = 人越多完成越快
        FindFreeTime = 查找空闲时间
        FreeTimeHint = 下一次所有人都有 {0} 空闲的时间
        NoFreeTime = 未来四周内没有空闲时间
        UseThisTime = 使用此时间
        NeedPerson = 请先添加人员
        CanMove = 可移动
        CanResize = 可改时长
        CanReassign = 可改人员
        LockedLabel = 已锁定
        LockedHint = 解锁前无法更改
        KeepWithin = 限定在
        KeepWithinHint = 不能移到这些日期之外
        NoOverlapLabel = 不允许重叠
        NoOverlapHint = 不能移到他人已占用的时间
        SchedulingMode = 排程方式
        Automatic = 自动
        AutomaticHint = 随依赖和人员移动
        Manual = 手动
        ManualHint = 固定在放置的位置
        WaitsFor = 等待
        ThenComes = 之后
        LinkTypeLabel = 依赖类型
        FinishToStart = 完成-开始
        StartToStart = 开始-开始
        FinishToFinish = 完成-完成
        StartToFinish = 开始-完成
        LagHours = 延迟（小时）
        AddLink = 添加依赖
        FindEventToLink = 查找事件
        LinkCycle = 这样链接会形成循环
        NoLinks = 尚无依赖
        AddItem = 添加条目
        ItemPlaceholder = 需要做什么
        ChecklistDrives = 勾选决定完成百分比
        ChecklistCount = 已完成 {0}/{1}
        MoveUp = 上移
        MoveDown = 下移
        NoItems = 清单还是空的
        ReorderHint = 拖动手柄，或按空格键后用方向键，来调整顺序
        Files = 文件
        AttachFile = 添加附件
        AttachFailed = 无法添加附件：{0}
        NoFiles = 尚无文件
        Comments = 评论
        AddComment = 添加评论
        Post = 发布
        NoComments = 尚无评论
        NoActivity = 尚无更改
        ActivityChanged = {0} 更改了 {1}
        ActivityCreated = {0} 创建了它
        PlanHistory = 计划的最近编辑
        FieldRequired = 必填
        FieldNumber = 请输入数字
        FieldMin = 至少 {0}
        FieldMax = 最多 {0}
        FieldOption = 请选择一个选项
        FieldDate = 请输入日期
        FixThese = 保存前请修正
        NameRequired = 请填写名称
        EndBeforeStart = 结束必须晚于开始
        PercentRange = 介于 0 到 100 之间
        ErrorsCount = {0} 处需要修正
        Duplicate = 复制
        SaveAsTemplate = 另存为模板
        TemplateName = 模板名称
        NewFromTemplate = 从模板新建
        SavedTemplates = 已保存的模板
        TemplateSaved = 已将“{0}”另存为模板
        Duplicated = 已复制“{0}”
        MoreActions = 更多操作
        DiscardTitle = 放弃更改？
        DiscardText = 这里的更改尚未保存。
        Discard = 放弃
        KeepEditing = 继续编辑
        You = 你
        SaveKeys = Ctrl+Enter 保存
        RepeatNewHint = 请先保存，再设置重复
        NewEventFrom = 新建：{0}
        Unchanged = 无更改
        Ask = 提问
        AskTitle = 询问日程
        AskPlaceholder = 询问日程相关问题
        AskIntro = 询问延误的工作、冲突、空闲时间或负荷，或要求移动某项。在你接受之前不会有任何更改。
        AskEnglishOnly = 此处按英语理解问题；下面的建议可直接使用。
        AskRules = 由本页规则回答：不使用模型，不发送任何内容。
        AskModel = 由模型回答；每项更改都等待你接受。
        AskClear = 清除对话
        AskResize = 调整面板大小
        AskSuggestions = 建议
        AskNotUnderstood = 我没能理解。试试这些：
        AskSelectAll = 全选
        AskShowOnly = 仅显示这些
        AskShowingOnly = 仅显示 {0} 个事件
        AskShowAll = 显示全部
        AskUseSlot = 使用此时段
        AskSlotFor = 用于“{0}”
        AskFreeTime = 空闲时间
        AskLoad = 负荷
        AskOver = 超出容量
        AskBooked = {0} / {1} 小时
        AskConflicts = 冲突
        AskShow = 显示
        AskProposeFix = 提出修复
        AskCritical = 关键路径
        AskSlack = {0} 小时余量
        AskEnds = 结束于 {0}
        AskChanges = 有哪些变化
        AskExplain = 为何在此
        AskProposal = 建议的更改
        AskAccept = 接受
        AskReject = 拒绝
        AskAccepted = 已接受
        AskRejected = 已拒绝
        AskDropped = 已不再开放
        AskClears = 消除 {0} 个
        AskMakes = 新增 {0} 个
        AskEndMoves = 计划结束于 {0}（原为 {1}）
        AskMoreChanges = 另有 {0} 项更改
        AskWorking = 正在计算更改
        AskApplied = 已应用：{0}
        AskRefused = 无法执行：{0}
        AskNothing = 未找到任何内容。
        AskMore = 另有 {0} 个
        AskRunning = 运行中
        AskFailed = 失败
        AskArguments = 参数
        AskResult = 结果
        AskSend = 发送
        AskStop = 停止
        AskThinking = 思考中
        AskEventsFound = {0} 个事件
        AskKnockOn = 随之移动
        AskOverlaps = 重叠
        AskBrokenLinks = 依赖被破坏
        AskMissedDeadlines = 错过截止日期
        AskOtherProblems = 其他问题
        AskWaitingForYou = 等待你接受
        AskLate = 延误
        AskAtRisk = 有风险
        AskInProgress = 进行中
        AskNotStarted = 未开始
        AskWas = 原为 {0}
        AskTools = 运行了什么
        AskNoChanges = 没有变化。
        AskPanelLabel = 助手
        AskYou = 你
        MyRequests = 申请
        MyBell = 自你上次查看以来有 {0} 项变化
        MyNothingNew = 自你上次查看以来没有新变化
        MyStart = 开始
        MyNote = 备注
        MyNoteHint = 给计划人员的备注
        MyAcknowledge = 知道了
        MyAskSwap = 申请调换
        MySwapWith = 与谁调换
        MyAnyone = 任何人
        MySendRequest = 发送申请
        MyAddToCalendar = 添加到日历 (.ics)
        MyTimeOff = 休假
        MyAskTimeOff = 申请休假
        MyFirstDay = 第一天
        MyLastDay = 最后一天
        MyReason = 原因
        MyReasonHint = 度假、预约……
        MyWaiting = 待处理
        MyApproved = 已批准
        MyDeclined = 已拒绝
        MyNoRequests = 暂无申请
        MySwapOf = 调换“{0}”
        MyTimeOffOf = 休假 {0}
        MyApprove = 批准
        MyDecline = 拒绝
        MyReminder = “{0}”将在 {1} 分钟后开始
        MyRefresh = 刷新
        MyUpToDate = 已是最新
        MyRequestSent = 申请已发送
        MyNoteSaved = 备注已保存
        MyInbox = 待处理的申请
        MyInboxEmpty = 没有待处理的
        MyFrom = 来自 {0}
        MyPerson = 人员
        MyStarted = 已开始
        MyMenu = 我的日程
        MyNoteFor = 关于“{0}”的备注
        """;

    // Japanese (ja).
    private const string Japanese = """
        Today = 今日
        GoToToday = 今日へ移動
        Earlier = 前へ
        Later = 次へ
        Zoom = ズーム
        ZoomIn = 拡大
        ZoomOut = 縮小
        FitProject = プロジェクト全体
        FitSelection = 選択範囲に合わせる
        Custom = カスタム
        Hours = 時間
        Days = 日
        Weeks = 週
        Months = 月
        Quarters = 四半期
        FindEvent = 予定を検索
        FindEventLabel = 名前で予定を検索（Enter で次へ）
        NoMatch = 一致なし
        FilterRows = 行を絞り込む
        FilterRowsLabel = 名前で行を絞り込む
        ClearFilter = 行の絞り込みを解除
        Undo = 元に戻す
        Redo = やり直す
        NothingToUndo = 元に戻す操作はありません
        NothingToRedo = やり直す操作はありません
        UndoThis = 「{0}」を元に戻す
        RedoThis = 「{0}」をやり直す
        Level = 平準化
        LevelOptions = 平準化のオプション
        LevelOptionsHint = 日付、リソース、優先度、分割
        View = 表示
        ViewHint = 線、行、フッター、バー
        More = その他
        MoreTools = その他のツール
        TimelineTools = タイムラインのツール
        DateGroup = 日付
        History = 履歴
        Selected = {0} 件を選択中
        ClearSelection = 選択を解除
        Selection = 選択
        Delete = 削除
        Copy = コピー
        Cut = 切り取り
        Done = 完了
        Cancel = キャンセル
        Save = 保存
        Close = 閉じる
        Apply = 適用
        Retry = 再試行
        Remove = 外す
        None = なし
        Off = オフ
        Dependencies = 依存関係
        Focus = フォーカス
        All = すべて
        TimeRanges = 期間
        FilteredEvents = 絞り込まれた予定
        Hide = 隠す
        Dim = 薄く表示
        Rows = 行
        GroupBy = グループ化
        CollapseAll = すべて折りたたむ
        ExpandAll = すべて展開
        Layout = レイアウト
        Stack = 積み重ね
        Pack = 詰める
        Overlap = 重ねる
        LayoutStackHint = 重なるごとに専用のレーンができ、行が高くなります。
        LayoutPackHint = 行の高さは変わらず、重なるバーは細いレーンになります。
        LayoutOverlapHint = 行の高さは変わらず、重なるバーは上に重ねて描かれます。
        Density = 密度
        Compact = コンパクト
        Default = 標準
        Comfortable = ゆったり
        ZebraRows = 縞模様の行
        Footer = フッター
        Summary = 集計
        Events = 予定
        Minimap = ミニマップ
        Histograms = ヒストグラム
        Bars = バー
        Style = スタイル
        Soft = ソフト
        Solid = ソリッド
        CriticalPath = クリティカルパス
        Time = 時間
        HideWeekends = 週末を隠す
        WorkingHoursOnly = 勤務時間のみ
        From = 開始
        To = 終了
        ToAfterFrom = 「終了」は「開始」より後にしてください。
        Language = 言語
        TimeZone = タイムゾーン
        SecondZone = 2つ目のタイムゾーン
        FindZone = タイムゾーンを検索
        CommonZones = よく使うタイムゾーン
        OtherZones = その他のタイムゾーン
        YourZone = あなたのタイムゾーン
        NoZoneFound = 一致するタイムゾーンはありません
        EditMenu = 編集…
        Rename = 名前を変更
        MarkDone = 完了にする
        MarkNotDone = 未完了にする
        PinHere = ここに固定
        Unpin = 固定を解除
        SplitHere = ここで分割
        AddDeadlineHere = ここに期限を追加
        PreviousOnRow = このリソースの前の予定へ
        NextOnRow = このリソースの次の予定へ
        ZoomToSelection = 選択範囲にズーム
        ZoomToFit = 全体を表示
        PasteHere = ここに貼り付け
        NewEventHere = ここに新しい予定
        NewMilestoneHere = ここに新しいマイルストーン
        EditSeries = シリーズを編集…
        DetachFromSeries = シリーズから切り離す
        EditEvent = 予定を編集
        General = 全般
        ScheduleTab = スケジュール
        ResourcesTab = リソース
        LinksTab = リンク
        EventDetails = 予定の詳細
        Name = 名前
        Resource = リソース
        WorkHours = 作業量（時間）
        Milestone = マイルストーン
        Progress = 進捗
        NeedsFix = （修正が必要）
        RuleNotMetMark = （満たされていないルールがあります）
        SaveWaits = 赤い点のタブを直すまで保存できません。
        Repeat = 繰り返し
        Repeats = 繰り返し
        DoesNotRepeat = 繰り返さない
        Daily = 毎日
        Weekly = 毎週
        Monthly = 毎月
        Yearly = 毎年
        Every = 間隔
        UnitDays = 日ごと
        UnitWeeks = 週ごと
        UnitMonths = か月ごと
        UnitYears = 年ごと
        OnDays = 曜日
        OnDayOfMonth = {0} 日
        OnWeekdayOfMonth = {0}{1}
        Ordinal1 = 第1
        Ordinal2 = 第2
        Ordinal3 = 第3
        Ordinal4 = 第4
        OrdinalLast = 最終
        Ends = 終了
        EndsNever = なし
        EndsOnDate = 日付を指定
        EndsAfter = 回数を指定
        Times = 回
        SkipDates = 除外する日
        AddDate = 日付を追加
        NoSkips = 除外なし
        RepeatNeedsDay = 曜日を1つ以上選んでください。
        SumDaily = 毎日
        SumEveryNDays = {0} 日ごと
        SumWeekly = 毎週 {0}
        SumEveryNWeeks = {0} 週ごとの {1}
        SumMonthlyDay = 毎月 {0} 日
        SumEveryNMonthsDay = {0} か月ごとの {1} 日
        SumMonthlyWeekday = 毎月{0}{1}
        SumEveryNMonthsWeekday = {0} か月ごとの{1}{2}
        SumYearly = 毎年 {0}
        SumEveryNYears = {0} 年ごとの {1}
        SumUntil = {0}（{1} まで）
        SumCount = {0}（{1} 回）
        SumSkips = {0}（{1} を除く）
        ListAnd = {0}と{1}
        ListJoin = {0}、{1}
        RecurringMove = 繰り返しの予定を移動
        RecurringResize = 繰り返しの予定を変更
        RecurringRename = 繰り返しの予定の名前を変更
        RecurringDelete = 繰り返しの予定を削除
        RecurringQuestion = 「{0}」は繰り返します。どれを変更しますか？
        ThisOne = この予定のみ
        ThisOneHint = {0} の予定だけを変更し、ほかはそのままです。
        ThisAndFollowing = これ以降すべて
        ThisAndFollowingHint = {0} の予定とそれ以降すべて。それより前はそのままです。
        AllOfThem = すべて
        AllHint = 「{0}」のすべての回（過去の回も含む）。
        Sources = データソース
        SourcesTitle = 予定の取得元
        Refetch = 再読み込み
        RefetchAll = すべて再読み込み
        Loading = 読み込み中…
        HeldCount = {0} 件の予定を読み込み済み
        SourceFailed = {0} を読み込めませんでした
        SourceFailedWhy = {0} を読み込めませんでした：{1}
        SaveChanges = 変更を保存
        Unsaved = 未保存 {0} 件
        Saving = 保存中…
        Saved = 保存しました
        SaveFailed = 保存できませんでした：{0}
        NothingToSave = 保存するものはありません
        Unplanned = 未計画
        ToPlan = 未計画 {0} 件
        FindItem = 作業を検索
        DragHint = 行へドラッグするか、選んで Enter を押し、矢印キーで動かします。
        DragHintTouch = 浮き上がるまで長押しし、行へドラッグします。
        NothingToPlan = 計画するものは残っていません。
        NoItemMatch = 一致するものはありません。
        CantGoHere = ここには置けません：{0}
        DurationHours = {0} 時間
        ShowList = 一覧を表示
        HideList = 一覧を隠す
        Planned = 「{0}」を {1} に計画しました
        Export = 書き出し
        ExportCsv = 表計算（CSV）
        ExportImage = 画像（PNG）
        ExportPrint = 印刷または PDF
        ExportIcs = カレンダーファイル（.ics）
        ImportIcs = カレンダーファイルを読み込む
        CsvWhat = 内容
        CsvEvents = 予定
        CsvRows = 表示中の行
        ImageScale = サイズ
        Scale1 = 標準
        Scale2 = 2 倍
        ImageArea = 範囲
        WholePlan = 計画全体
        OnScreen = 画面に表示中の部分
        Preview = プレビュー
        Download = ダウンロード
        Paper = 用紙
        Orientation = 向き
        Landscape = 横
        Portrait = 縦
        PagesWide = 横のページ数
        PageCount = {0} ページ
        PrintTitle = タイトル
        Print = 印刷
        PdfHint = PDF にするには、印刷ダイアログで「PDF に保存」を選びます。
        Lines = {0} 行
        ChooseFile = ファイルを選択
        PasteCalendar = またはカレンダーのテキストを貼り付け
        ReadText = 読み取る
        FoundEvents = {0} 件の予定が見つかりました
        LeftOut = 除外したもの
        AddEvents = {0} 件の予定を追加
        AddedEvents = {0} 件の予定を追加しました
        NoEventsFound = 予定は見つかりませんでした。
        OnRow = 行
        Deleted = 「{0}」を削除しました
        LevelTip = リソース上で予定が重ならなくなるまで後ろへずらします。依存関係とカレンダーは守られ、1 回の元に戻すで戻せます。
        EmptyState = 行の上をドラッグして最初の予定を追加します。
        NewEvent = 新しい予定
        AddedEvent = 「{0}」を追加しました
        ShowAs = 表示形式
        TimelineView = タイムライン
        CalendarView = カレンダー
        ViewDay = 日
        ViewWeek = 週
        ViewMonth = 月
        CalendarViewLabel = カレンダーの表示
        PreviousPeriod = 前へ
        NextPeriod = 次へ
        GoToDate = 日付へ移動
        AllResources = すべてのリソース
        ResourcesShown = {0}/{1}
        ShowResources = 表示するリソース
        EventsOnDay = {0} の予定
        NoEventsDay = 予定はありません
        CalendarEmpty = 時間の上をドラッグして最初の予定を追加します。
        LoadingCalendar = カレンダーを読み込み中
        ViewList = リスト
        ViewYear = 年
        ViewDaysN = {0}日間
        ViewWeeksN = {0}週間
        ViewOptions = 表示オプション
        ListSpan = リストの期間
        ShowEmptyDays = 予定のない日も表示
        TintBy = 日の色分け
        TintHours = 予定の時間
        TintCount = 予定の数
        LoadLess = 少ない
        LoadMore = 多い
        LoadLegend = 忙しい日ほど濃い色
        ByPerson = 担当者別
        ByPersonHint = 日の表示で担当者ごとに列を分ける
        PrintCalendar = カレンダーを印刷
        PrintHint = 印刷されるとおりのページ（日付、ページ番号、色の凡例つき）
        PaperLetter = レター
        PaperLegal = リーガル
        PagesCount = {0} ページ
        PageOne = 1 ページ
        PrintPeriods = 期間の数
        NoEventsList = この期間の予定はありません
        SplitView = 分割
        MovedAcross = {0} を {1} に移動しました
        RefusedAcross = {0} は元の位置のままです: {1}
        Legend = 色の凡例
        MoreOptions = その他のオプション
        OpenFullEditor = 詳細エディターで開く
        FullEditorTitle = 予定
        SectionsLabel = セクション
        SecDetails = 詳細
        SecTime = 日時
        SecPeople = 担当者
        SecRules = ルール
        SecLinks = リンク
        SecChecklist = チェックリスト
        SecNotes = ファイルとメモ
        SecActivity = アクティビティ
        SecFields = その他の項目
        EventType = 種類
        TypeTask = タスク
        TypeMeeting = 会議
        TypeShift = シフト
        Colour = 色
        ColourAuto = 自動
        ColourN = 色 {0}
        Status = 状態
        StatusTodo = 未着手
        StatusDoing = 進行中
        StatusDone = 完了
        StatusBlocked = 保留中
        PercentDone = 進捗率
        Priority = 優先度
        PriorityLow = 低
        PriorityNormal = 普通
        PriorityHigh = 高
        PriorityUrgent = 緊急
        Location = 場所
        LocationHint = 会議室、住所、通話リンクなど
        Description = 説明
        DescriptionPlaceholder = メモ、議題、リンクなど
        Tags = タグ
        TagsPlaceholder = タグを追加
        CreateTag = 「{0}」を作成
        StartLabel = 開始
        EndLabel = 終了
        Duration = 期間
        DurationHint = 開始から終了までの稼働時間
        Effort = 工数
        EffortHint = 人時：期間 × 人数
        HoursValue = {0} 時間
        AllDay = 終日
        EndsDayOff = {1} は稼働日ではないため、終了は {0}
        EndsPartOff = {1} は稼働時間外のため、終了は {0}
        EndsOvernight = 終了は {0}：作業は {1} に止まり、次の稼働日に続きます
        StartsLater = 開始は {0}（{1} 以降の最初の稼働時間）
        PartMorning = {0}の午前
        PartAfternoon = {0}の午後
        ConstraintLabel = スケジュールの規則
        ConstraintAsap = できるだけ早く
        ConstraintAsapHint = リンクと担当者が許せばすぐ開始
        ConstraintMso = 開始日を固定
        ConstraintMsoHint = 他が動いても、この日時に開始
        ConstraintSnet = これより前には開始しない
        ConstraintSnetHint = この日時かそれ以降に開始
        ConstraintOther = その他の規則（維持）
        DeadlineLabel = 期限
        DeadlineHint = これより遅く終わると警告
        TimesIn = 時刻は {0} で表示
        AssignedPeople = 担当者
        AddPerson = 担当者を追加
        FindPerson = 担当者を検索
        NoPersonMatch = 該当する担当者はいません。
        Units = 稼働割合
        RemovePerson = {0} を外す
        LoadOver = {0} は {2} に {1} の稼働です
        LoadFine = {0} はこの期間に余裕があります
        EffortDriven = 人数が多いほど早く終わる
        FindFreeTime = 空き時間を探す
        FreeTimeHint = 全員が {0} 空いている次の時間
        NoFreeTime = 今後4週間に空き時間はありません
        UseThisTime = この時間にする
        NeedPerson = 先に担当者を追加してください
        CanMove = 移動可
        CanResize = 長さ変更可
        CanReassign = 担当者変更可
        LockedLabel = ロック
        LockedHint = ロックを解除するまで変更できません
        KeepWithin = この期間内に限る
        KeepWithinHint = この期間外へは移動できません
        NoOverlapLabel = 重複なし
        NoOverlapHint = 埋まっている時間への移動は拒否
        SchedulingMode = スケジューリング
        Automatic = 自動
        AutomaticHint = リンクと担当者に合わせて動く
        Manual = 手動
        ManualHint = 置いた位置に留まる
        WaitsFor = 先行
        ThenComes = 後続
        LinkTypeLabel = リンクの種類
        FinishToStart = 終了→開始
        StartToStart = 開始→開始
        FinishToFinish = 終了→終了
        StartToFinish = 開始→終了
        LagHours = ラグ（時間）
        AddLink = リンクを追加
        FindEventToLink = 予定を検索
        LinkCycle = このリンクは循環になります
        NoLinks = リンクはまだありません
        AddItem = 項目を追加
        ItemPlaceholder = やること
        ChecklistDrives = チェックで進捗率を設定
        ChecklistCount = {1} 件中 {0} 件完了
        MoveUp = 上へ
        MoveDown = 下へ
        NoItems = リストはまだ空です
        ReorderHint = ハンドルをドラッグ、または Space と矢印キーで並べ替え
        Files = ファイル
        AttachFile = ファイルを添付
        AttachFailed = ファイルを添付できませんでした: {0}
        NoFiles = ファイルはまだありません
        Comments = コメント
        AddComment = コメントを追加
        Post = 投稿
        NoComments = コメントはまだありません
        NoActivity = 変更はまだありません
        ActivityChanged = {0} が {1} を変更
        ActivityCreated = {0} が作成
        PlanHistory = 計画の最近の編集
        FieldRequired = 必須
        FieldNumber = 数値を入力してください
        FieldMin = {0} 以上
        FieldMax = {0} 以下
        FieldOption = 選択肢から選んでください
        FieldDate = 日付を入力してください
        FixThese = 保存する前に修正してください
        NameRequired = 名前を入力してください
        EndBeforeStart = 終了は開始より後にしてください
        PercentRange = 0〜100 の範囲
        ErrorsCount = 修正が必要な項目: {0}
        Duplicate = 複製
        SaveAsTemplate = テンプレートとして保存
        TemplateName = テンプレート名
        NewFromTemplate = テンプレートから作成
        SavedTemplates = 保存したテンプレート
        TemplateSaved = 「{0}」をテンプレートとして保存しました
        Duplicated = 「{0}」を複製しました
        MoreActions = その他の操作
        DiscardTitle = 変更を破棄しますか？
        DiscardText = ここでの変更はまだ保存されていません。
        Discard = 破棄
        KeepEditing = 編集を続ける
        You = あなた
        SaveKeys = Ctrl+Enter で保存
        RepeatNewHint = 先に保存してから繰り返しを設定してください
        NewEventFrom = 新規: {0}
        Unchanged = 変更なし
        Ask = 質問
        AskTitle = スケジュールに質問
        AskPlaceholder = スケジュールについて質問
        AskIntro = 遅れている作業、競合、空き時間、負荷について質問したり、移動を頼んだりできます。承認するまで何も変わりません。
        AskEnglishOnly = ここでは質問を英語で読み取ります。候補はそのまま使えます。
        AskRules = このページのルールで回答：モデルなし、送信なし。
        AskModel = モデルが回答します。変更はすべて承認を待ちます。
        AskClear = 会話を消去
        AskResize = パネルのサイズを変更
        AskSuggestions = 候補
        AskNotUnderstood = 読み取れませんでした。次のどれかを試してください：
        AskSelectAll = すべて選択
        AskShowOnly = これだけ表示
        AskShowingOnly = {0} 件のみ表示中
        AskShowAll = すべて表示
        AskUseSlot = この枠を使う
        AskSlotFor = 「{0}」用
        AskFreeTime = 空き時間
        AskLoad = 負荷
        AskOver = 容量超過
        AskBooked = {0} / {1} 時間
        AskConflicts = 競合
        AskShow = 表示
        AskProposeFix = 修正を提案
        AskCritical = クリティカルパス
        AskSlack = 余裕 {0} 時間
        AskEnds = 終了 {0}
        AskChanges = 変更点
        AskExplain = ここにある理由
        AskProposal = 提案された変更
        AskAccept = 承認
        AskReject = 却下
        AskAccepted = 承認済み
        AskRejected = 却下済み
        AskDropped = もう開いていません
        AskClears = {0} 件を解消
        AskMakes = {0} 件が発生
        AskEndMoves = 計画の終了 {0}（以前 {1}）
        AskMoreChanges = ほか {0} 件の変更
        AskWorking = 変更を計算中
        AskApplied = 適用しました：{0}
        AskRefused = できません：{0}
        AskNothing = 見つかりませんでした。
        AskMore = ほか {0} 件
        AskRunning = 実行中
        AskFailed = 失敗
        AskArguments = 引数
        AskResult = 結果
        AskSend = 送信
        AskStop = 停止
        AskThinking = 考え中
        AskEventsFound = {0} 件
        AskKnockOn = 連動して移動
        AskOverlaps = 重なり
        AskBrokenLinks = 依存関係の違反
        AskMissedDeadlines = 期限超過
        AskOtherProblems = その他の問題
        AskWaitingForYou = 承認待ち
        AskLate = 遅延
        AskAtRisk = リスクあり
        AskInProgress = 進行中
        AskNotStarted = 未着手
        AskWas = 以前 {0}
        AskTools = 実行した処理
        AskNoChanges = 変更はありません。
        AskPanelLabel = アシスタント
        AskYou = あなた
        MyRequests = 申請
        MyBell = 前回から {0} 件の変更
        MyNothingNew = 前回から変更はありません
        MyStart = 開始
        MyNote = メモ
        MyNoteHint = 計画担当へのメモ
        MyAcknowledge = 了解
        MyAskSwap = 交代を依頼
        MySwapWith = 交代相手
        MyAnyone = 誰でも
        MySendRequest = 申請を送信
        MyAddToCalendar = カレンダーに追加 (.ics)
        MyTimeOff = 休暇
        MyAskTimeOff = 休暇を申請
        MyFirstDay = 初日
        MyLastDay = 最終日
        MyReason = 理由
        MyReasonHint = 休暇、予定など
        MyWaiting = 保留中
        MyApproved = 承認済み
        MyDeclined = 却下
        MyNoRequests = 申請はまだありません
        MySwapOf = 「{0}」の交代
        MyTimeOffOf = 休暇 {0}
        MyApprove = 承認
        MyDecline = 却下
        MyReminder = 「{0}」まであと {1} 分
        MyRefresh = 更新
        MyUpToDate = 最新です
        MyRequestSent = 申請を送信しました
        MyNoteSaved = メモを保存しました
        MyInbox = 対応待ちの申請
        MyInboxEmpty = 保留中なし
        MyFrom = {0} から
        MyPerson = 担当者
        MyStarted = 開始済み
        MyMenu = マイスケジュール
        MyNoteFor = 「{0}」へのメモ
        """;

    // Arabic (ar).
    private const string Arabic = """
        Today = اليوم
        GoToToday = الانتقال إلى اليوم
        Earlier = أبكر
        Later = لاحقًا
        Zoom = التكبير
        ZoomIn = تكبير
        ZoomOut = تصغير
        FitProject = ملاءمة المشروع
        FitSelection = ملاءمة التحديد
        Custom = مخصص
        Hours = ساعات
        Days = أيام
        Weeks = أسابيع
        Months = أشهر
        Quarters = أرباع
        FindEvent = البحث عن حدث
        FindEventLabel = البحث عن حدث بالاسم (Enter للتالي)
        NoMatch = لا نتائج
        FilterRows = تصفية الصفوف
        FilterRowsLabel = تصفية الصفوف بالاسم
        ClearFilter = مسح تصفية الصفوف
        Undo = تراجع
        Redo = إعادة
        NothingToUndo = لا شيء للتراجع عنه
        NothingToRedo = لا شيء لإعادته
        UndoThis = التراجع عن «{0}»
        RedoThis = إعادة «{0}»
        Level = موازنة
        LevelOptions = خيارات الموازنة
        LevelOptionsHint = التواريخ، الموارد، الأولوية، التقسيم
        View = العرض
        ViewHint = الخطوط، الصفوف، التذييل، الأشرطة
        More = المزيد
        MoreTools = أدوات أخرى
        TimelineTools = أدوات المخطط الزمني
        DateGroup = التاريخ
        History = السجل
        Selected = تم تحديد {0}
        ClearSelection = مسح التحديد
        Selection = التحديد
        Delete = حذف
        Copy = نسخ
        Cut = قص
        Done = تم
        Cancel = إلغاء
        Save = حفظ
        Close = إغلاق
        Apply = تطبيق
        Retry = إعادة المحاولة
        Remove = إزالة
        None = لا شيء
        Off = إيقاف
        Dependencies = التبعيات
        Focus = التركيز
        All = الكل
        TimeRanges = الفترات الزمنية
        FilteredEvents = الأحداث المصفّاة
        Hide = إخفاء
        Dim = تعتيم
        Rows = الصفوف
        GroupBy = التجميع حسب
        CollapseAll = طي الكل
        ExpandAll = توسيع الكل
        Layout = التخطيط
        Stack = تكديس
        Pack = ضغط
        Overlap = تراكب
        LayoutStackHint = لكل تداخل مسار خاص به ويزداد ارتفاع الصف.
        LayoutPackHint = تحتفظ الصفوف بارتفاعها؛ وتحصل الأشرطة المتداخلة على مسارات أرفع.
        LayoutOverlapHint = تحتفظ الصفوف بارتفاعها؛ وتُرسم الأشرطة المتداخلة فوق بعضها.
        Density = الكثافة
        Compact = مضغوط
        Default = افتراضي
        Comfortable = مريح
        ZebraRows = صفوف متناوبة
        Footer = التذييل
        Summary = الملخص
        Events = الأحداث
        Minimap = الخريطة المصغرة
        Histograms = المدرجات التكرارية
        Bars = الأشرطة
        Style = النمط
        Soft = ناعم
        Solid = مصمت
        CriticalPath = المسار الحرج
        Time = الوقت
        HideWeekends = إخفاء عطلات نهاية الأسبوع
        WorkingHoursOnly = ساعات العمل فقط
        From = من
        To = إلى
        ToAfterFrom = يجب أن يكون «إلى» بعد «من».
        Language = اللغة
        TimeZone = المنطقة الزمنية
        SecondZone = منطقة زمنية ثانية
        FindZone = البحث عن منطقة زمنية
        CommonZones = مناطق شائعة
        OtherZones = مناطق أخرى
        YourZone = منطقتك الزمنية
        NoZoneFound = لا توجد منطقة مطابقة
        EditMenu = تحرير…
        Rename = إعادة التسمية
        MarkDone = وضع علامة منجز
        MarkNotDone = وضع علامة غير منجز
        PinHere = التثبيت هنا
        Unpin = إلغاء التثبيت
        SplitHere = التقسيم هنا
        AddDeadlineHere = إضافة موعد نهائي هنا
        PreviousOnRow = الانتقال إلى السابق على هذا المورد
        NextOnRow = الانتقال إلى التالي على هذا المورد
        ZoomToSelection = التكبير إلى التحديد
        ZoomToFit = إظهار الكل
        PasteHere = اللصق هنا
        NewEventHere = حدث جديد هنا
        NewMilestoneHere = معلم جديد هنا
        EditSeries = تحرير السلسلة…
        DetachFromSeries = الفصل عن السلسلة
        EditEvent = تحرير الحدث
        General = عام
        ScheduleTab = الجدولة
        ResourcesTab = الموارد
        LinksTab = الروابط
        EventDetails = تفاصيل الحدث
        Name = الاسم
        Resource = المورد
        WorkHours = العمل (ساعات)
        Milestone = معلم
        Progress = التقدم
        NeedsFix = (يحتاج إلى تصحيح)
        RuleNotMetMark = (قاعدة غير مستوفاة)
        SaveWaits = ينتظر الحفظ حتى تُصحَّح علامة التبويب ذات النقطة الحمراء.
        Repeat = التكرار
        Repeats = يتكرر
        DoesNotRepeat = لا يتكرر
        Daily = كل يوم
        Weekly = كل أسبوع
        Monthly = كل شهر
        Yearly = كل سنة
        Every = كل
        UnitDays = أيام
        UnitWeeks = أسابيع
        UnitMonths = أشهر
        UnitYears = سنوات
        OnDays = في
        OnDayOfMonth = في اليوم {0}
        OnWeekdayOfMonth = في {1} {0}
        Ordinal1 = الأول
        Ordinal2 = الثاني
        Ordinal3 = الثالث
        Ordinal4 = الرابع
        OrdinalLast = الأخير
        Ends = ينتهي
        EndsNever = أبدًا
        EndsOnDate = في تاريخ
        EndsAfter = بعد عدد من المرات
        Times = مرات
        SkipDates = تخطي هذه التواريخ
        AddDate = إضافة تاريخ
        NoSkips = لا تواريخ متخطاة
        RepeatNeedsDay = اختر يومًا واحدًا على الأقل.
        SumDaily = كل يوم
        SumEveryNDays = كل {0} أيام
        SumWeekly = كل أسبوع يوم {0}
        SumEveryNWeeks = كل {0} أسابيع يوم {1}
        SumMonthlyDay = كل شهر في اليوم {0}
        SumEveryNMonthsDay = كل {0} أشهر في اليوم {1}
        SumMonthlyWeekday = كل شهر في {1} {0}
        SumEveryNMonthsWeekday = كل {0} أشهر في {2} {1}
        SumYearly = كل سنة في {0}
        SumEveryNYears = كل {0} سنوات في {1}
        SumUntil = {0} حتى {1}
        SumCount = {0}، {1} مرات
        SumSkips = {0}، ما عدا {1}
        ListAnd = {0} و{1}
        ListJoin = {0}، {1}
        RecurringMove = نقل حدث متكرر
        RecurringResize = تغيير حدث متكرر
        RecurringRename = إعادة تسمية حدث متكرر
        RecurringDelete = حذف حدث متكرر
        RecurringQuestion = «{0}» يتكرر. أيّها يشمل هذا التغيير؟
        ThisOne = هذا فقط
        ThisOneHint = فقط الذي في {0}؛ ويبقى الباقي كما هو.
        ThisAndFollowing = هذا وما يليه
        ThisAndFollowingHint = الذي في {0} وكل ما بعده؛ ويبقى ما قبله.
        AllOfThem = الكل
        AllHint = كل مرة يحدث فيها «{0}»، بما في ذلك السابقة.
        Sources = المصادر
        SourcesTitle = من أين تأتي الأحداث
        Refetch = إعادة التحميل
        RefetchAll = إعادة تحميل الكل
        Loading = جارٍ التحميل…
        HeldCount = تم تحميل {0} حدث
        SourceFailed = تعذّر تحميل {0}
        SourceFailedWhy = تعذّر تحميل {0}: {1}
        SaveChanges = حفظ التغييرات
        Unsaved = {0} غير محفوظ
        Saving = جارٍ الحفظ…
        Saved = تم الحفظ
        SaveFailed = تعذّر الحفظ: {0}
        NothingToSave = لا شيء للحفظ
        Unplanned = غير مخطط
        ToPlan = {0} للتخطيط
        FindItem = البحث عن مهمة
        DragHint = اسحب واحدة إلى صف، أو حددها واضغط Enter ثم مفاتيح الأسهم.
        DragHintTouch = اضغط مطولًا على واحدة حتى ترتفع، ثم اسحبها إلى صف.
        NothingToPlan = لم يتبقَّ شيء للتخطيط.
        NoItemMatch = لا شيء مطابق.
        CantGoHere = لا يمكن وضعها هنا: {0}
        DurationHours = {0} س
        ShowList = إظهار القائمة
        HideList = إخفاء القائمة
        Planned = تم تخطيط «{0}» على {1}
        Export = تصدير
        ExportCsv = جدول بيانات (CSV)
        ExportImage = صورة (PNG)
        ExportPrint = طباعة أو PDF
        ExportIcs = ملف تقويم (.ics)
        ImportIcs = استيراد ملف تقويم
        CsvWhat = المحتوى
        CsvEvents = الأحداث
        CsvRows = الصفوف كما تظهر
        ImageScale = الحجم
        Scale1 = عادي
        Scale2 = مضاعف
        ImageArea = إظهار
        WholePlan = الخطة كاملة
        OnScreen = ما يظهر على الشاشة
        Preview = معاينة
        Download = تنزيل
        Paper = الورق
        Orientation = الاتجاه
        Landscape = أفقي
        Portrait = عمودي
        PagesWide = عدد الصفحات عرضًا
        PageCount = {0} صفحات
        PrintTitle = العنوان
        Print = طباعة
        PdfHint = لحفظ PDF اختر «حفظ بتنسيق PDF» في نافذة الطباعة.
        Lines = {0} سطر
        ChooseFile = اختيار ملف
        PasteCalendar = أو الصق نص التقويم
        ReadText = قراءة
        FoundEvents = تم العثور على {0} حدث
        LeftOut = ما تم استبعاده
        AddEvents = إضافة {0} حدث
        AddedEvents = تمت إضافة {0} حدث
        NoEventsFound = لم يُعثر على أي حدث.
        OnRow = الصف
        Deleted = تم حذف «{0}»
        LevelTip = يؤخر الأحداث حتى لا يتداخل أي منها مع غيره على مورده، مع الحفاظ على كل تبعية وتقويم؛ وتراجع واحد يعيده.
        EmptyState = اسحب على صف لإضافة الحدث الأول.
        NewEvent = حدث جديد
        AddedEvent = تمت إضافة «{0}»
        ShowAs = عرض كـ
        TimelineView = المخطط الزمني
        CalendarView = التقويم
        ViewDay = يوم
        ViewWeek = أسبوع
        ViewMonth = شهر
        CalendarViewLabel = عرض التقويم
        PreviousPeriod = السابق
        NextPeriod = التالي
        GoToDate = الانتقال إلى تاريخ
        AllResources = كل الموارد
        ResourcesShown = {0} من {1}
        ShowResources = الموارد المعروضة
        EventsOnDay = أحداث {0}
        NoEventsDay = لا أحداث
        CalendarEmpty = اسحب على الساعات لإضافة الحدث الأول.
        LoadingCalendar = جارٍ تحميل التقويم
        ViewList = قائمة
        ViewYear = سنة
        ViewDaysN = {0} أيام
        ViewWeeksN = {0} أسابيع
        ViewOptions = خيارات العرض
        ListSpan = تعرض القائمة
        ShowEmptyDays = إظهار الأيام الفارغة
        TintBy = تظليل الأيام حسب
        TintHours = الساعات المحجوزة
        TintCount = عدد الأحداث
        LoadLess = أقل
        LoadMore = أكثر
        LoadLegend = الأيام الأكثر انشغالًا أغمق
        ByPerson = حسب الشخص
        ByPersonHint = عمود لكل شخص في عروض الأيام
        PrintCalendar = طباعة التقويم
        PrintHint = الصفحات كما ستُطبع، مع التاريخ وأرقام الصفحات ومفتاح الألوان
        PaperLetter = رسالة
        PaperLegal = قانوني
        PagesCount = {0} صفحات
        PageOne = صفحة واحدة
        PrintPeriods = كم عددها
        NoEventsList = لا شيء مخطط لهذه الأيام
        SplitView = مقسوم
        MovedAcross = نُقل {0} إلى {1}
        RefusedAcross = يبقى {0} في مكانه: {1}
        Legend = مفتاح الألوان
        MoreOptions = خيارات أخرى
        OpenFullEditor = فتح في المحرر الكامل
        FullEditorTitle = حدث
        SectionsLabel = الأقسام
        SecDetails = التفاصيل
        SecTime = الوقت
        SecPeople = الأشخاص
        SecRules = القواعد
        SecLinks = الروابط
        SecChecklist = قائمة المهام
        SecNotes = الملفات والملاحظات
        SecActivity = النشاط
        SecFields = حقول أخرى
        EventType = النوع
        TypeTask = مهمة
        TypeMeeting = اجتماع
        TypeShift = نوبة
        Colour = اللون
        ColourAuto = تلقائي
        ColourN = اللون {0}
        Status = الحالة
        StatusTodo = لم يبدأ
        StatusDoing = قيد التنفيذ
        StatusDone = منجز
        StatusBlocked = محظور
        PercentDone = نسبة الإنجاز
        Priority = الأولوية
        PriorityLow = منخفضة
        PriorityNormal = عادية
        PriorityHigh = عالية
        PriorityUrgent = عاجلة
        Location = المكان
        LocationHint = غرفة أو عنوان أو رابط مكالمة
        Description = الوصف
        DescriptionPlaceholder = ملاحظات، جدول أعمال، روابط…
        Tags = الوسوم
        TagsPlaceholder = أضف وسمًا
        CreateTag = إنشاء «{0}»
        StartLabel = البداية
        EndLabel = النهاية
        Duration = المدة
        DurationHint = ساعات العمل من البداية إلى النهاية
        Effort = الجهد
        EffortHint = ساعات العمل للأشخاص: المدة × الأشخاص
        HoursValue = {0} س
        AllDay = طوال اليوم
        EndsDayOff = ينتهي {0} لأن {1} ليس يوم عمل
        EndsPartOff = ينتهي {0} لأن {1} ليس وقت عمل
        EndsOvernight = ينتهي {0}: يتوقف العمل عند {1} ويستأنف في يوم العمل التالي
        StartsLater = يبدأ {0}، أول وقت عمل بعد {1}
        PartMorning = صباح {0}
        PartAfternoon = ظهيرة {0}
        ConstraintLabel = قاعدة الجدولة
        ConstraintAsap = في أقرب وقت ممكن
        ConstraintAsapHint = يبدأ بمجرد أن تسمح روابطه والأشخاص
        ConstraintMso = يجب أن يبدأ في
        ConstraintMsoHint = يبدأ في هذا الوقت تمامًا مهما تحرك غيره
        ConstraintSnet = ليس قبل
        ConstraintSnetHint = يبدأ في هذا الوقت أو بعده
        ConstraintOther = قاعدة أخرى (محفوظة)
        DeadlineLabel = الموعد النهائي
        DeadlineHint = يظهر تحذير إذا انتهى لاحقًا
        TimesIn = تُعرض الأوقات بتوقيت {0}
        AssignedPeople = من يعمل عليه
        AddPerson = أضف شخصًا
        FindPerson = ابحث عن شخص
        NoPersonMatch = لا أحد يطابق.
        Units = حصة من وقته
        RemovePerson = إزالة {0}
        LoadOver = {0} عند {1} يوم {2}
        LoadFine = لدى {0} متسع في هذه الأيام
        EffortDriven = المزيد من الأشخاص ينهون أسرع
        FindFreeTime = ابحث عن وقت فراغ
        FreeTimeHint = الأوقات التالية التي يكون فيها الجميع متفرغين لمدة {0}
        NoFreeTime = لا يوجد وقت فراغ في الأسابيع الأربعة القادمة
        UseThisTime = استخدم هذا الوقت
        NeedPerson = أضف شخصًا أولًا
        CanMove = قابل للنقل
        CanResize = يمكن تغيير المدة
        CanReassign = يمكن تغيير الشخص
        LockedLabel = مقفل
        LockedHint = لا يتغير شيء حتى يُلغى القفل
        KeepWithin = ضمن الفترة
        KeepWithinHint = لا يمكن نقله خارج هذه التواريخ
        NoOverlapLabel = بلا تداخل
        NoOverlapHint = يُرفض النقل إلى وقت مشغول
        SchedulingMode = الجدولة
        Automatic = تلقائية
        AutomaticHint = يتحرك مع روابطه والأشخاص
        Manual = يدوية
        ManualHint = يبقى حيث يوضع
        WaitsFor = ينتظر
        ThenComes = يليه
        LinkTypeLabel = نوع الربط
        FinishToStart = نهاية إلى بداية
        StartToStart = بداية إلى بداية
        FinishToFinish = نهاية إلى نهاية
        StartToFinish = بداية إلى نهاية
        LagHours = التأخير (ساعات)
        AddLink = أضف رابطًا
        FindEventToLink = ابحث عن حدث
        LinkCycle = هذا الربط سيصنع حلقة
        NoLinks = لا روابط بعد
        AddItem = أضف بندًا
        ItemPlaceholder = ما يجب فعله
        ChecklistDrives = التأشير يحدد نسبة الإنجاز
        ChecklistCount = أُنجز {0} من {1}
        MoveUp = تحريك لأعلى
        MoveDown = تحريك لأسفل
        NoItems = لا شيء في القائمة بعد
        ReorderHint = اسحب المقبض، أو اضغط المسافة ثم الأسهم، لإعادة الترتيب
        Files = الملفات
        AttachFile = أرفق ملفًا
        AttachFailed = تعذّر إرفاق الملف: {0}
        NoFiles = لا ملفات بعد
        Comments = التعليقات
        AddComment = أضف تعليقًا
        Post = نشر
        NoComments = لا تعليقات بعد
        NoActivity = لا تغييرات بعد
        ActivityChanged = غيّر {0} {1}
        ActivityCreated = أنشأه {0}
        PlanHistory = أحدث التعديلات على الخطة
        FieldRequired = مطلوب
        FieldNumber = أدخل رقمًا
        FieldMin = على الأقل {0}
        FieldMax = على الأكثر {0}
        FieldOption = اختر أحد الخيارات
        FieldDate = أدخل تاريخًا
        FixThese = أصلح هذه قبل الحفظ
        NameRequired = أعطه اسمًا
        EndBeforeStart = يجب أن تكون النهاية بعد البداية
        PercentRange = بين 0 و100
        ErrorsCount = {0} أمور للإصلاح
        Duplicate = تكرار
        SaveAsTemplate = حفظ كقالب
        TemplateName = اسم القالب
        NewFromTemplate = جديد من قالب
        SavedTemplates = القوالب المحفوظة
        TemplateSaved = حُفظ «{0}» كقالب
        Duplicated = كُرر «{0}»
        MoreActions = إجراءات أخرى
        DiscardTitle = تجاهل التغييرات؟
        DiscardText = ما غيّرته هنا لم يُحفظ بعد.
        Discard = تجاهل
        KeepEditing = متابعة التحرير
        You = أنت
        SaveKeys = Ctrl+Enter للحفظ
        RepeatNewHint = احفظه أولًا ثم اضبط التكرار
        NewEventFrom = جديد: {0}
        Unchanged = لا تغييرات
        Ask = اسأل
        AskTitle = اسأل الجدول
        AskPlaceholder = اسأل عن الجدول
        AskIntro = اسأل عن العمل المتأخر أو التعارضات أو الوقت المتاح أو الحِمل، أو اطلب نقل شيء. لا يتغير شيء حتى تقبل.
        AskEnglishOnly = تُقرأ الأسئلة هنا بالإنجليزية؛ الاقتراحات تعمل كما هي.
        AskRules = تجيب قواعد في هذه الصفحة: لا نموذج ولا يُرسَل شيء.
        AskModel = يجيب نموذج؛ كل تغيير ينتظر قبولك.
        AskClear = مسح المحادثة
        AskResize = تغيير حجم اللوحة
        AskSuggestions = اقتراحات
        AskNotUnderstood = لم أفهم ذلك. جرّب أحد هذه:
        AskSelectAll = تحديد الكل
        AskShowOnly = إظهار هذه فقط
        AskShowingOnly = عرض {0} أحداث فقط
        AskShowAll = إظهار الكل
        AskUseSlot = استخدم هذه الفترة
        AskSlotFor = لـ «{0}»
        AskFreeTime = الوقت المتاح
        AskLoad = الحِمل
        AskOver = فوق السعة
        AskBooked = {0} من {1} س
        AskConflicts = التعارضات
        AskShow = إظهار
        AskProposeFix = اقترح حلًا
        AskCritical = المسار الحرج
        AskSlack = هامش {0} س
        AskEnds = ينتهي {0}
        AskChanges = ما الذي تغيّر
        AskExplain = لماذا هو هنا
        AskProposal = تغيير مقترح
        AskAccept = قبول
        AskReject = رفض
        AskAccepted = تم القبول
        AskRejected = تم الرفض
        AskDropped = لم يعد مفتوحًا
        AskClears = يحل {0}
        AskMakes = يُنشئ {0}
        AskEndMoves = تنتهي الخطة {0} (كانت {1})
        AskMoreChanges = {0} تغييرات أخرى
        AskWorking = جارٍ حساب التغيير
        AskApplied = تم التطبيق: {0}
        AskRefused = غير ممكن: {0}
        AskNothing = لم يُعثر على شيء.
        AskMore = {0} أخرى
        AskRunning = قيد التشغيل
        AskFailed = فشل
        AskArguments = المُدخلات
        AskResult = النتيجة
        AskSend = إرسال
        AskStop = إيقاف
        AskThinking = يفكّر
        AskEventsFound = {0} أحداث
        AskKnockOn = يتحرك معه
        AskOverlaps = تداخلات
        AskBrokenLinks = روابط مكسورة
        AskMissedDeadlines = مواعيد نهائية فائتة
        AskOtherProblems = مشكلات أخرى
        AskWaitingForYou = بانتظار قبولك
        AskLate = متأخر
        AskAtRisk = معرّض للخطر
        AskInProgress = قيد التنفيذ
        AskNotStarted = لم يبدأ
        AskWas = كان {0}
        AskTools = ما الذي جرى تشغيله
        AskNoChanges = لم يتغير شيء.
        AskPanelLabel = المساعد
        AskYou = أنت
        MyRequests = الطلبات
        MyBell = {0} تغييرات منذ آخر مرة
        MyNothingNew = لا جديد منذ آخر مرة
        MyStart = ابدأ
        MyNote = ملاحظة
        MyNoteHint = ملاحظة للمخطِّط
        MyAcknowledge = فهمت
        MyAskSwap = اطلب تبديلًا
        MySwapWith = التبديل مع
        MyAnyone = أي شخص
        MySendRequest = إرسال الطلب
        MyAddToCalendar = أضف إلى التقويم (.ics)
        MyTimeOff = إجازة
        MyAskTimeOff = اطلب إجازة
        MyFirstDay = اليوم الأول
        MyLastDay = اليوم الأخير
        MyReason = السبب
        MyReasonHint = عطلة، موعد…
        MyWaiting = قيد الانتظار
        MyApproved = تمت الموافقة
        MyDeclined = مرفوض
        MyNoRequests = لا طلبات بعد
        MySwapOf = تبديل «{0}»
        MyTimeOffOf = إجازة {0}
        MyApprove = موافقة
        MyDecline = رفض
        MyReminder = «{0}» يبدأ بعد {1} دقيقة
        MyRefresh = تحديث
        MyUpToDate = محدَّث
        MyRequestSent = تم إرسال الطلب
        MyNoteSaved = تم حفظ الملاحظة
        MyInbox = طلبات بانتظار الرد
        MyInboxEmpty = لا شيء بانتظار الرد
        MyFrom = من {0}
        MyPerson = الشخص
        MyStarted = بدأ
        MyMenu = جدولي
        MyNoteFor = ملاحظة على «{0}»
        """;
}
