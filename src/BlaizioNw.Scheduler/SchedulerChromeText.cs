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
        """;

    // German (de).
    private const string German = "";

    // French (fr).
    private const string French = "";

    // Spanish (es).
    private const string Spanish = "";

    // Italian (it).
    private const string Italian = "";

    // Portuguese (pt).
    private const string Portuguese = "";

    // Dutch (nl).
    private const string Dutch = "";

    // Swedish (sv).
    private const string Swedish = "";

    // Chinese, Simplified (zh-Hans).
    private const string ChineseSimplified = "";

    // Japanese (ja).
    private const string Japanese = "";

    // Arabic (ar).
    private const string Arabic = "";
}
