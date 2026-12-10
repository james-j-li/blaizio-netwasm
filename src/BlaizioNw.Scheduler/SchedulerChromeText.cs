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
    ];

    private static readonly Dictionary<string, string[]> Tables = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Dictionary<int, string>> Overrides = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, int>? _index;

    /// <summary>The word for <paramref name="key"/> in <paramref name="language"/> (a host's own first, then the table, then English).</summary>
    public static string Get(string? language, ChromeText key)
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

    /// <summary>The word with {0}, {1} and {2} filled in.</summary>
    public static string Format(string? language, ChromeText key, string a, string b = "", string c = "") =>
        Get(language, key).Replace("{0}", a).Replace("{1}", b).Replace("{2}", c);

    /// <summary>Changes one word in one language (a language of the host's own is fine: the rest of it reads in English).</summary>
    public static void Set(string language, ChromeText key, string text)
    {
        if (!Overrides.TryGetValue(language, out var own))
        {
            Overrides[language] = own = new Dictionary<int, string>();
        }

        own[(int)key] = text;
    }

    /// <summary>The keys a shipped language has a word for (for its completeness check).</summary>
    public static IReadOnlyList<string> KeysIn(string language)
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

    /// <summary>Lines of a table that name no key (a typo), for the completeness check.</summary>
    public static IReadOnlyList<string> UnknownIn(string language)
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
        """;
}
